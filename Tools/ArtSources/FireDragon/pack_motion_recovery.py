"""Pack the owner-supplied Motion Demo into lossless Unity sheets and offline QA evidence."""
import argparse
import hashlib
import json
import math
import re
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageChops, ImageDraw


BABY_PADDING = 20


def rgba(path):
    with Image.open(path) as bitmap:
        return bitmap.convert("RGBA")


# Opaque fill between the neck contour and the near wing in each drawn Hungry pose.
# These contours use the original 448x400 canvas, before atlas padding.
HUNGRY_NAPE_CUTOUTS = (
    ((217, 124), (211, 134), (205, 141), (209, 150), (210, 160), (206, 177),
     (199, 192), (189, 201), (183, 205), (180, 199), (181, 185), (187, 170),
     (194, 153), (198, 137), (200, 125)),
    ((216, 131), (213, 144), (208, 154), (211, 165), (207, 178), (198, 193),
     (188, 206), (181, 209), (180, 203), (183, 188), (189, 172), (195, 156),
     (197, 145), (198, 135)),
    ((226, 116), (221, 128), (213, 139), (216, 151), (214, 165), (207, 183),
     (196, 197), (182, 206), (178, 203), (179, 187), (184, 171), (191, 154),
     (198, 138), (203, 125), (207, 116)),
    ((218, 125), (214, 137), (206, 145), (210, 156), (210, 168), (205, 179),
     (195, 193), (182, 205), (179, 201), (181, 187), (187, 171), (194, 154),
     (198, 138), (201, 126)),
)


def clean_adult_pose(frame, action, index):
    pixels = np.array(frame)
    alpha = pixels[..., 3]
    # Original poses carry small isolated matte fragments. Include their very faint fringes.
    _, labels, metrics, _ = cv2.connectedComponentsWithStats((alpha >= 12).astype(np.uint8), 8)
    tiny = (metrics[:, cv2.CC_STAT_AREA] <= 24)
    tiny[0] = False
    removed = cv2.dilate(tiny[labels].astype(np.uint8), np.ones((3, 3), np.uint8)) != 0
    removed &= tiny[labels] | (alpha < 12)
    alpha[removed] = 0

    # Paint-sheet residue between Adult's nape spikes and near wing used a shared mauve matte.
    # Constrain the key to the nape in the affected drawn sequences so shadows elsewhere stay opaque.
    if action in ("idle", "walk", "eat", "fly", "sleep"):
        nape = pixels[92:209, 149:228]
        delta = nape[..., :3].astype(np.int32) - (150, 57, 63)
        distance = np.sqrt(np.sum(delta * delta, axis=-1))
        # Mauve has at least as much blue as green. The warm red/orange neck and wing do not.
        mauve = nape[..., 2].astype(np.int32) >= nape[..., 1].astype(np.int32) - 5
        likely_matte = ((distance < 40) & mauve & (nape[..., 3] >= 12)).astype(np.uint8)
        at_matte = (cv2.dilate(likely_matte, np.ones((5, 5), np.uint8)) != 0) & mauve
        keep = np.clip((distance - 40) / 16, 0, 1)
        nape[..., 3] = np.where(at_matte, np.round(keep * nape[..., 3]), nape[..., 3])
    if action == "hungry":
        # Supersample the cutout to preserve the antialiased neck and wing edges.
        mask = np.zeros((frame.height * 4, frame.width * 4), dtype=np.uint8)
        cv2.fillPoly(mask, [np.asarray(HUNGRY_NAPE_CUTOUTS[index], dtype=np.int32) * 4], 255)
        coverage = cv2.resize(mask, frame.size, interpolation=cv2.INTER_AREA)
        alpha[:] = (alpha.astype(np.uint16) * (255 - coverage) + 127) // 255
    return Image.fromarray(pixels)


def baby_frame(parts, action, phase):
    width, height = parts["Body"].size
    padding = BABY_PADDING
    cycle = math.tau * phase
    wave = math.sin(cycle)
    walk = action == "walk"
    fly = action == "fly"
    resting = action == "rest" or action == "sleep"
    chew = (math.sin(cycle * 2) ** 2) if action == "eat" else 0
    nod = (math.sin(cycle) ** 2) if action in ("eat", "hungry") else 0
    head_x = (3 * wave if action == "hungry" else -4 * nod)
    head_y = 11 * nod + (16 if resting else 0) + (1.7 if resting else 2.6) * wave
    layer = Image.new("RGBA", (width, height))

    def pivot(key, xy, angle, dx=0, dy=0):
        rotated = parts[key] if angle == dx == dy == 0 else parts[key].rotate(
            angle, Image.Resampling.BICUBIC, center=(xy[0] + padding, xy[1] + padding), translate=(dx, dy))
        layer.alpha_composite(rotated)

    pivot("Tail", (267, 241), 7 * math.sin(cycle - .9) if fly else 3 * wave)
    pivot("Wing", (212, 217), 25 * wave if fly else 4 * wave, dy=-4 if fly else 0)
    for key, xy, sign in (("RearLeg", (224, 299), -1), ("FrontLeg", (153, 298), 1)):
        stride = sign * wave
        pivot(key, xy, (16 * stride if walk else (-12 * sign if fly else 0)),
              dy=(-round(10 * max(0, stride)) if walk else (-7 if fly else 0)))

    if head_x or head_y or chew:
        # Like the web fallback, keep the belly and planted legs in place while bending the head.
        def head_weight(row):
            u = max(0, min(1, (row - padding - 132) / 123))
            return 1 - u * u * (3 - 2 * u)

        mesh = []
        for y in range(0, height, 6):
            bottom = min(height, y + 6)
            quad = []
            for x, row in ((0, y), (0, bottom), (width, bottom), (width, y)):
                weight = head_weight(row)
                jaw = max(0, 1 - abs(row - padding - 174) / 30) * max(0, 1 - (x - padding) / 160)
                quad.extend((x - weight * head_x, row - weight * head_y - 4 * chew * jaw))
            mesh.append(((0, y, width, bottom), tuple(quad)))
        body = parts["Body"].transform((width, height), Image.Transform.MESH, mesh, Image.Resampling.BICUBIC)
    else:
        body = parts["Body"]
    layer.alpha_composite(body)
    blink = "Blink2" if resting or action == "blink" else ("Blink1" if action == "idle" and .7 <= phase < .86 else None)
    if blink:
        layer.alpha_composite(parts[blink], (round(head_x), round(head_y)))
    return layer


def pack(out, name, frames, order, ends, loop, anchor, ppu):
    width = max(frame.width for frame in frames)
    height = max(frame.height for frame in frames)
    cols = min(4, len(frames))
    rows = math.ceil(len(frames) / cols)
    stride_x, stride_y = width + 4, height + 4
    page = Image.new("RGBA", (cols * stride_x, rows * stride_y))
    assert max(page.size) <= 2048 and len(order) == len(ends)
    for index, frame in enumerate(frames):
        x, y = (index % cols) * stride_x + 2, (index // cols) * stride_y + 2
        page.paste(frame, (x, y))
        assert page.crop((x, y, x + frame.width, y + frame.height)).tobytes() == frame.tobytes()
    page.save(out / (name + ".png"), optimize=True)
    return dict(name=name, width=width, height=height, columns=cols, count=len(frames),
                anchorX=anchor[0], anchorY=anchor[1], ppu=ppu, loop=loop, order=order, ends=ends)


def comparison(reference, stored):
    width, height = reference.size
    reference = reference.convert("RGBA")
    stored = stored.crop((0, 0, width, height))
    result = Image.new("RGB", (width * 4, height + 27), "#132934")
    for index, (label, view) in enumerate((
        ("Reference", reference), ("Runtime sheet", stored),
        ("Overlay", Image.blend(reference, stored, .5)),
        ("Silhouette XOR", ImageChops.difference(reference.getchannel("A"), stored.getchannel("A")).convert("RGB"))
    )):
        result.paste(view, (index * width, 27), view.getchannel("A") if view.mode == "RGBA" else None)
        ImageDraw.Draw(result).text((index * width + 8, 7), label, fill="white")
    return result


def compare_motion(qa, adult_and_baby):
    for slow in (1, .35):
        rendered = []
        for label, adult, baby, ac, bc in adult_and_baby:
            duration = min(3.0, max(ac["ends"][-1], bc["ends"][-1] if bc else 0))
            for i in range(math.ceil(duration * 24 / slow)):
                time = i * slow / 24
                def sample(page, clip):
                    if page is None:
                        return None
                    phase = time % clip["ends"][-1] if clip["loop"] else min(time, clip["ends"][-1] - .001)
                    index = next(index for index, end in enumerate(clip["ends"]) if phase < end)
                    cell = clip["order"][index]
                    w, h = clip["width"], clip["height"]
                    x, y = cell % clip["columns"] * (w + 4) + 2, cell // clip["columns"] * (h + 4) + 2
                    return page.crop((x, y, x+w, y+h))
                image = Image.new("RGB", (1050, 345), "#132934")
                ImageDraw.Draw(image).text((14, 12), f"Source sheet playback | {label} | {slow}x", fill="white")
                for sprite, left, left2, scale in ((sample(adult, ac), 8, 535, .70), (sample(baby, bc), 337, 860, .45)):
                    if sprite is None:
                        continue
                    sprite.thumbnail((round(sprite.width * scale), round(sprite.height * scale)), Image.Resampling.LANCZOS)
                    top = 335 - sprite.height
                    image.paste(sprite, (left, top), sprite)
                    flipped = sprite.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
                    image.paste(flipped, (left2, top), flipped)
                rendered.append(image)
        rendered[0].save(qa / ("Fire-Motion-Sheets-" + ("Normal" if slow == 1 else "Slow") + ".gif"),
                         save_all=True, append_images=rendered[1:], duration=42, loop=0, optimize=True)


def bind_comparison(qa, rig, stage, imported, clip):
    """Project v8 rest quads from PartSpec. This is a bind-plane audit, not a Unity render."""
    scale = 1.50 if stage == "Adult" else .96
    ppu = 142
    base = (250, 452)
    panels = [Image.new("RGBA", (500, 495)) for _ in range(2)]
    source = (rig / "Editor/FireDragonRigBuilder.cs").read_text()
    pattern = (r'Name = "(\w+)",\s+TextureFile = "(' + stage + r'_[^"]+)",\s+'
               r'Center = new Vector2\(\s*(-?[\d.]+)f,\s*(-?[\d.]+)f\), Size = new Vector2\(0f,\s*([\d.]+)f\)'
               r'.*?SortingOrder =\s*(-?\d+)')
    parts = sorted(re.findall(pattern, source), key=lambda part: int(part[-1]))
    assert len(parts) == 15, "Unexpected v8 bind data"
    for name, texture, center_x, center_y, height, _ in parts:
        if name.startswith("Eyelid") or name in ("MouthBack", "JawLower", "Head", "HeadUpper"):
            continue
        part = rgba(rig / "Textures" / stage / texture)
        h = round(float(height) * ppu * scale)
        w = round(h * part.width / part.height)
        part = part.resize((w, h), Image.Resampling.LANCZOS)
        x = round(base[0] + float(center_x) * ppu * scale - w/2)
        y = round(base[1] - float(center_y) * ppu * scale - h/2)
        panels[0].alpha_composite(part, (x, y))

    factor = ppu * scale / clip["ppu"]
    imported = imported.resize((round(imported.width * factor), round(imported.height * factor)),
                               Image.Resampling.LANCZOS)
    panels[1].alpha_composite(imported,
        (round(base[0] - clip["anchorX"] * factor), round(base[1] - clip["anchorY"] * factor)))
    report = comparison(*panels)
    ImageDraw.Draw(report).rectangle((0, 0, 500, 26), fill="#132934")
    ImageDraw.Draw(report).text((8, 7), "v8 bind quads, same world camera", fill="white")
    report.save(qa / (stage.lower() + "-v8-bind-projection.png"))
    return [panel.getchannel("A").getbbox() for panel in panels]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="Extracted Rong-Lua-Motion-Demo")
    parser.add_argument("output", type=Path, help="Unity FireMotionRecovery Resources directory")
    parser.add_argument("--qa", type=Path, help="Optional offline evidence output folder")
    parser.add_argument("--rig", type=Path, help="Optional v8 Fire folder for the bind-plane comparison")
    args = parser.parse_args()
    src, out = args.source, args.output
    out.mkdir(parents=True, exist_ok=True)
    timing = json.loads((src / "docs/web-timing.json").read_text())
    assert timing["source"] == "848375a79ce47bf3177b5aedd6ceaabecafdd479"
    clips = []
    references = {}
    for name, data in timing["clips"].items():
        paths = data["frames"]
        originals = [rgba(src / "web/dist" / path) for path in paths]
        frames = [clean_adult_pose(frame, name, i) for i, frame in enumerate(originals)]
        is_air = name in ("fly", "attack")
        clips.append(pack(out, "adult_" + name, frames,
                          [paths.index(seg["frame"]) for seg in data["segments"]],
                          [seg["endsBeforeSeconds"] for seg in data["segments"]],
                          data["loop"], (240, 358) if is_air else (224, 360), 345))
        references[name] = originals[0]

    inputs = {name: rgba(src / "source-art/FireRig46" / ("FireBaby_" + name + ".png"))
             for name in ("Tail", "Wing", "RearLeg", "FrontLeg", "Body", "Blink1", "Blink2")}
    parts = {}
    for name, layer in inputs.items():
        padded = Image.new("RGBA", (layer.width + BABY_PADDING * 2, layer.height + BABY_PADDING * 2))
        padded.paste(layer, (BABY_PADDING, BABY_PADDING))
        parts[name] = padded
    neutral_area = (BABY_PADDING, BABY_PADDING, BABY_PADDING + 355, BABY_PADDING + 353)
    neutral = baby_frame(parts, "neutral", 0).crop(neutral_area)
    baby_reference = rgba(src / "source-art/composited-reference/Baby-FireRig46.png")
    assert neutral.tobytes() == baby_reference.tobytes(), "Baby neutral composite paint order changed"
    for name, duration in (("idle", 3.05), ("walk", .76), ("fly", .85), ("hungry", 2.88),
                           ("eat", 2.55), ("rest", 2.4), ("sleep", 3.5), ("blink", .16)):
        count = 4 if name == "blink" else 8
        frames = [baby_frame(parts, name if name != "blink" or i in (1, 2) else "neutral", i/count)
                  for i in range(count)]
        clips.append(pack(out, "baby_" + name, frames, list(range(count)),
                          [round(duration * (i+1) / count, 5) for i in range(count)],
                          name not in ("eat", "blink"), (184 + BABY_PADDING, 343 + BABY_PADDING), 330))

    for name, count, duration, ppu in (("hungry", 4, 2.88, 345), ("bolt", 4, .16, 178), ("hit", 8, .48, 178)):
        frames = [rgba(src / f"web/dist/fx/{name}-{i+1}.png") for i in range(count)]
        order = [0, 1, 2, 3, 2, 1, 0] if name == "hungry" else list(range(count))
        ends = [.56, .82, 1.62, 1.83, 2.15, 2.37, 2.88] if name == "hungry" else [
            round(duration * (i+1) / count, 3) for i in range(count)]
        clips.append(pack(out, "fx_" + name, frames, order, ends, name != "hit",
                          (frames[0].width // 2, frames[0].height // 2), ppu))

    (out / "catalog.json").write_text(json.dumps(dict(source=timing["source"], clips=clips,
                    release=timing["attack"]["releaseSeconds"], impact=timing["attack"]["impactSeconds"]),
                    indent=2) + "\n")
    if args.qa:
        args.qa.mkdir(parents=True, exist_ok=True)
        atlas = {clip["name"]: rgba(out / (clip["name"] + ".png")) for clip in clips}
        by_name = {clip["name"]: clip for clip in clips}
        for name, reference in (("adult_idle", references["idle"]), ("baby_idle", baby_reference)):
            page = atlas[name]
            clip = by_name[name]
            start = 2 + (BABY_PADDING if name == "baby_idle" else 0)
            stored = page.crop((start, start, start + reference.width, start + reference.height))
            expected = clean_adult_pose(reference, "idle", 0) if name == "adult_idle" else reference
            assert stored.tobytes() == expected.tobytes()
            comparison(reference, stored).save(args.qa / (name + "-art-compare.png"))
            if args.rig:
                full_frame = page.crop((2, 2, 2 + clip["width"], 2 + clip["height"]))
                print(name, "bind alpha bounds", bind_comparison(args.qa, args.rig, name.split("_")[0].title(), full_frame, clip))
        compare_motion(args.qa, [
            (state, atlas["adult_" + state], atlas.get("baby_" + state),
             by_name["adult_" + state], by_name.get("baby_" + state))
            for state in ("idle", "walk", "hungry", "eat", "sleep", "fly", "attack")
        ])


if __name__ == "__main__":
    main()
