"""Build displacement atlases from the approved Fire Motion Recovery sheets."""
import argparse
import json
import math
from pathlib import Path

import cv2
import numpy as np
from PIL import Image

# The same normalized displacement range is used in PoseInterpolation.shader.
RANGE = .45
SIZE = 160
PAD = 1

# Near-wing landmarks in the eight original Adult flight poses, in a 222 px review grid.
# The chest, head, claws and tail anchors keep this guidance local to the wing.
FLIGHT_WING = (
    ((110, 82), (205, 45), (179, 70), (150, 101)),
    ((111, 78), (193, 97), (182, 101), (163, 110)),
    ((113, 91), (165, 142), (151, 165), (124, 178)),
    ((114, 96), (171, 151), (154, 168), (118, 192)),
    ((112, 100), (166, 151), (152, 174), (112, 187)),
    ((112, 85), (204, 73), (177, 98), (141, 107)),
    ((112, 79), (205, 46), (178, 67), (151, 92)),
    ((112, 78), (205, 44), (181, 67), (153, 94)),
)
STABLE = ((34, 69), (67, 58), (84, 111), (105, 125), (112, 153), (195, 125), (213, 186))


def cell(index, columns, width, height, padding):
    x = index % columns * (width + 2 * padding) + padding
    y = index // columns * (height + 2 * padding) + padding
    return (x, y, x + width, y + height)


def image_features(image):
    rgb = image[:, :, :3]
    alpha = image[:, :, 3].astype(np.float32) / 255
    value = cv2.cvtColor(rgb, cv2.COLOR_RGB2GRAY)
    return np.uint8((value * .7 + 70) * alpha)


def flight_seed(first_index, second_index):
    points = np.float32(FLIGHT_WING[first_index] + STABLE)
    target = np.float32(FLIGHT_WING[second_index] + STABLE)
    grid = np.moveaxis(np.mgrid[:SIZE, :SIZE].astype(np.float32), 0, -1)[..., ::-1]
    relative = grid[..., None, :] * (221 / (SIZE - 1)) - points
    influence = 1 / (np.sum(relative ** 2, axis=-1) + 20) ** 2
    seed = (influence[..., None] * (target - points)).sum(axis=-2) / influence.sum(axis=-1)[..., None]
    return np.ascontiguousarray(seed * ((SIZE - 1) / 221), dtype=np.float32)


def displacement(first, second, tracker, seed=None):
    field = tracker.calc(first, second, seed) / (SIZE - 1)
    return np.round((np.clip(field / RANGE, -1, 1) * .5 + .5) * 255).astype(np.uint8)


def pack(art, clip, tracker):
    with Image.open(art / (clip["name"] + ".png")) as sheet:
        frames = [np.array(sheet.crop(cell(i, clip["columns"], clip["width"], clip["height"], 2)).convert("RGBA"))
                  for i in range(clip["count"])]
    features = [image_features(cv2.resize(frame, (SIZE, SIZE), interpolation=cv2.INTER_AREA)) for frame in frames]
    order = clip["order"]
    transitions = len(order) if clip["loop"] else len(order) - 1
    columns = 4
    page = Image.new("RGBA", (columns * (SIZE + 2 * PAD), math.ceil(transitions / columns) * (SIZE + 2 * PAD)))
    for i in range(transitions):
        j = (i + 1) % len(order)
        first, second = features[order[i]], features[order[j]]
        guided = clip["name"] == "adult_fly"
        forward_seed = flight_seed(order[i], order[j]) if guided else None
        backward_seed = flight_seed(order[j], order[i]) if guided else None
        flow = np.dstack((displacement(first, second, tracker, forward_seed),
                          displacement(second, first, tracker, backward_seed)))
        page.paste(Image.fromarray(flow), cell(i, columns, SIZE, SIZE, PAD)[:2])
    return frames, page


def warp_preview(first, second, data, progress):
    height, width = first.shape[:2]
    y, x = np.mgrid[:height, :width].astype(np.float32)
    uv = np.stack((x / (width - 1), y / (height - 1)), axis=-1)
    raw = (data.astype(np.float32) / 255 * 2 - 1) * RANGE

    def lookup(field, location):
        return cv2.remap(field, location[..., 0] * (SIZE - 1), location[..., 1] * (SIZE - 1),
                         cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)

    image, field, reverse, fraction = (first, raw[..., :2], raw[..., 2:], progress) if progress < .5 else (
        second, raw[..., 2:], raw[..., :2], 1-progress)
    source = uv - fraction * lookup(field, uv)
    motion = lookup(field, source)
    residual = np.linalg.norm(motion + lookup(reverse, source + motion), axis=-1)
    mismatch = np.clip((residual - .025) / (.095 - .025), 0, 1)
    weight = 1 - mismatch*mismatch*(3-2*mismatch)
    mapped = uv - fraction * motion * weight[..., None]
    rgba = image.astype(np.float32) / 255
    rgba[..., :3] *= rgba[..., 3:]
    output = cv2.remap(rgba, mapped[..., 0] * (width - 1), mapped[..., 1] * (height - 1), cv2.INTER_LINEAR)
    output[..., :3] /= np.maximum(output[..., 3:], 1e-6)
    return Image.fromarray(np.uint8(np.round(output.clip(0, 1) * 255)))


def proof(path, frames, page, clip):
    from PIL import ImageDraw
    images = []
    # 25 frames/s at 0.35x for inspection. The Unity shader is sampled every rendered frame.
    for index in range(math.ceil(clip["ends"][-1] * 25 / .35)):
        elapsed = index * .35 / 25
        segment = next(i for i, end in enumerate(clip["ends"]) if elapsed < end)
        order = clip["order"]
        original = frames[order[segment]]
        start = clip["ends"][segment-1] if segment else 0
        end = clip["ends"][segment]
        locomotion = clip["name"].endswith(("_walk", "_fly"))
        wing_turn = clip["name"] == "adult_fly" and order[segment] in (1, 4)
        window = .035 if wing_turn else .22 if locomotion else .16
        begin = max(start, end - window)
        if clip["name"] == "adult_attack" and order[segment] == 3:
            begin = max(begin, .60)
        q = max(0, (elapsed - begin) / (end - begin))
        if q > 0 and (clip["loop"] or segment + 1 < len(order)):
            data = np.array(page.crop(cell(segment, 4, SIZE, SIZE, PAD)))
            smooth = warp_preview(original, frames[order[(segment + 1) % len(order)]], data, q if locomotion else q*q*(3-2*q))
        else:
            smooth = Image.fromarray(original)
        demo = Image.new("RGB", (590, 315), "#15303c")
        draw = ImageDraw.Draw(demo)
        draw.text((14, 8), "Original timing (stepped)", fill="white")
        draw.text((310, 8), "Single-pose warp", fill="white")
        for left, frame in ((4, Image.fromarray(original)), (299, smooth)):
            frame.thumbnail((285, 282), Image.Resampling.LANCZOS)
            demo.paste(frame, (left, 29), frame)
        images.append(demo.quantize(colors=192))
    images[0].save(path, save_all=True, append_images=images[1:], loop=0, duration=40, optimize=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("art", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--proof", type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    if args.proof:
        args.proof.mkdir(parents=True, exist_ok=True)

    cv2.setNumThreads(1)
    tracker = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM)
    for clip in json.loads((args.art / "catalog.json").read_text())["clips"]:
        if clip["name"].startswith("fx_") or clip["name"] == "baby_blink":
            continue
        frames, page = pack(args.art, clip, tracker)
        page.save(args.output / ("flow_" + clip["name"] + ".png"), optimize=True)
        if args.proof and clip["name"] in ("adult_walk", "adult_fly", "baby_fly", "adult_attack"):
            proof(args.proof / (clip["name"] + "-comparison.gif"), frames, page, clip)


if __name__ == "__main__":
    main()
