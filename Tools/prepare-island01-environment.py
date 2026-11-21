"""Extract Island01 layers from the original art. Requires Pillow, NumPy, SciPy and OpenCV."""

import argparse
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import distance_transform_edt, gaussian_filter, label

ROOT = Path(__file__).resolve().parents[1] / 'Assets/Resources/IslandPrototype'
LAYOUT = (1280, 720)
TREE = (755, 34, 1154, 223)
BOAT = (737, 458, 837, 580)
HORIZON_CROP = 240
HORIZON_Y = 178
HORIZON_SUPPORT = [
    (139,121),(155,92),(191,60),(225,46),(278,46),(309,59),(352,47),
    (394,39),(429,28),(472,35),(524,28),(566,40),(622,41),(663,46),
    (706,63),(749,81),(786,116),(820,138),(865,150),(914,173),
    (951,192),(983,202),(1030,223),(1080,252),(142,252),(153,207),(137,190)
]
HORIZON_SOLID = [
    (188,237),(326,175),(347,130),(369,119),(404,97),(447,91),(486,79),
    (548,82),(612,93),(668,112),(715,132),(753,149),(793,164),
    (837,181),(881,202),(926,224),(991,240),(185,242)
]

TREE_EDGE = [
    (756,136),(788,109),(835,92),(861,69),(907,64),(930,52),(966,34),(994,43),
    (1025,62),(1048,72),(1099,95),(1090,116),(1111,120),(1140,139),(1155,171),
    (1149,187),(1121,183),(1111,178),(1108,205),(1090,202),(1078,193),(1077,222),
    (1045,221),(1030,197),(1006,191),(997,204),(976,223),(914,223),(878,209),
    (866,199),(843,207),(815,172),(795,162),(774,156),(756,153)
]
BOAT_LAYERS = [
    [(768,462),(773,463),(773,468),(771,472),(771,535),(770,554),(765,554),(766,529),
     (767,469),(766,466),(767,463)],
    [(770,468),(778,467),(786,471),(795,478),(801,477),(805,473),(812,473),(816,477),
     (809,476),(806,481),(800,482),(794,481),(781,476),(771,474)],
    [(772,477),(785,483),(800,492),(810,504),(821,527),(826,543),(820,544),
     (812,541),(792,542),(772,546),(766,551),(766,542),(779,527),(783,514),
     (782,504),(777,489)],
    [(764,498),(772,498),(775,505),(774,518),(769,521),(761,518),(761,506)],
    [(740,544),(747,544),(757,547),(766,547),(777,545),(786,540),(797,542),(803,545),
     (814,545),(822,541),(825,535),(829,535),(833,539),(832,546),(827,549),(825,558),
     (821,565),(814,572),(803,576),(774,577),(758,573),(746,566),(741,560)]
]
DETACHED_LEAVES = [
    (834,162),(835,180),(868,179),(901,187),(911,184),(925,180),
    (1010,198),(1026,204),(1002,208),(1000,222),(1018,220),(1032,218),
    (1039,232),(1028,238),(1053,242),(1082,206),(1090,220),(1090,230),
    (1106,238),(1076,260),(1097,260),(1062,270),(1088,270),(1122,196),(1129,200)
]

def polygon(points, size=LAYOUT):
    scale_x, scale_y = np.divide(size, LAYOUT)
    image = Image.new('L', size)
    ImageDraw.Draw(image).polygon([(round(x * scale_x), round(y * scale_y)) for x, y in points], fill=255)
    return np.asarray(image) > 0

def ramp(x, lo, hi):
    return np.clip((x - lo) / (hi - lo), 0, 1)

def smooth(x, lo, hi):
    a = ramp(x, lo, hi)
    return a * a * (3 - 2 * a)

def save_map(value, path):
    Image.fromarray(np.uint8(np.rint(np.clip(value, 0, 1) * 255))).save(path, optimize=True)

def resize_map(value, size):
    return np.asarray(Image.fromarray(value.astype(np.float32)).resize(size, Image.Resampling.BILINEAR))

def crop_object(source, alpha, rect, path):
    # Bleed edge colors into nearby transparent texels for straight-alpha sampling.
    _, donor = distance_transform_edt(alpha < .48, return_indices=True)
    pixels = np.asarray(source).copy()
    transparent = alpha < .48
    pixels[transparent] = pixels[donor[0][transparent], donor[1][transparent]]
    scale = np.divide(source.size, LAYOUT)
    x1, y1, x2, y2 = np.rint(np.array(rect) * np.tile(scale, 2)).astype(int)
    sprite = np.dstack((pixels, np.uint8(np.rint(alpha * 255))))
    Image.fromarray(sprite[y1:y2,x1:x2]).save(path, optimize=True)

def extract_decor(atlas, shared):
    source = Image.open(atlas).convert('RGBA')
    cells = [
        (0,0,515,515), (520,0,990,515), (999,0,1536,515),
        (0,520,510,1024), (525,520,1024,1024), (1030,520,1536,1024)
    ]
    sizes = [(330,190),(250,120),(430,210),(360,155),(64,64),(64,64)]
    names = ['FarIslandWest','FarIslandEast','CloudBank','CloudTuft','LeafBroad','LeafNarrow']
    for name, cell, size in zip(names, cells, sizes, strict=True):
        sprite = source.crop(cell)
        alpha = sprite.getchannel('A')
        sprite.putalpha(alpha.point(lambda n: round(min(255,max(0,(n-14)*1.07)))))
        sprite = sprite.crop(sprite.getbbox(alpha_only=True))
        sprite.thumbnail(size, Image.Resampling.LANCZOS)
        sprite.save(shared / (name + '.png'), optimize=True)

def extract_clouds(source_path, destination):
    source = Image.open(source_path).convert('RGBA')
    width, height = source.size
    atlas = Image.new('RGBA', (1024, 512))
    for row in range(2):
        for column in range(2):
            cell = source.crop((column * width // 2, row * height // 2,
                                (column + 1) * width // 2, (row + 1) * height // 2))
            cell.putalpha(cell.getchannel('A').point(lambda value: round(smooth(value, 9, 246) * 255)))
            cell = cell.crop(cell.getbbox(alpha_only=True))
            cell = cell.resize((468, 225), Image.Resampling.LANCZOS)
            atlas.paste(cell, (column * 512 + 22, row * 256 + 15))
    atlas.save(destination, optimize=True)

def prepare_shore(rgb, sea, distance, local_coverage, destination):
    r, g, b = rgb.transpose(2, 0, 1)
    distance = gaussian_filter(distance, 2.3)
    water = smooth(sea, .19, .64) * smooth(g - r, 10, 38) * smooth(b - g, -9, 10)
    shallows = water * (1 - smooth(distance, 9, 72)) * local_coverage
    # The highlights use the source foam shape while their brightness changes with the waves.
    foam = smooth(r, 78, 170) * smooth(b, 168, 238) * water
    foam *= 1 - smooth(distance, 7, 32)
    contact = water * (1 - smooth(distance, 2, 16))
    light = .21 * r + .56 * g + .23 * b
    donors = distance_transform_edt(water < .55, return_distances=False, return_indices=True)
    padded = light[donors[0], donors[1]]
    detail = np.clip(.5 + (padded - gaussian_filter(padded, 2.6)) / 132, 0, 1)
    save_map(np.stack((shallows, foam, contact, detail), axis=-1), destination)

def prepare_horizon_island(foreground_path, destination):
    image = Image.open(foreground_path).convert('RGB')
    pixels = np.asarray(image, dtype=np.float32)
    r, g, b = pixels.transpose(2,0,1)
    sea = smooth(g-r, 20, 51) * smooth(b-r, 49, 94) * smooth(b-g, -17, 13)
    support = polygon(HORIZON_SUPPORT, image.size)
    inside = polygon(HORIZON_SOLID, image.size) | polygon(
        [(345,119),(375,121),(391,147),(412,178),(398,200),(353,194),(343,158)], image.size)
    alpha = gaussian_filter(np.maximum((1-sea)*support, inside), .51)
    alpha = smooth(alpha, .12, .96)
    height = round(image.height * HORIZON_CROP / LAYOUT[1])
    alpha = alpha[:height]
    pixels = pixels[:height]
    # Soften cyan spillage on fine tree, reed and rope edges against the lighter sky.
    _, nearest = distance_transform_edt(alpha < .92, return_indices=True)
    clean = pixels[nearest[0],nearest[1]]
    edge = (1-alpha) * smooth(alpha, .05, .48) * .73
    rgb = pixels + (clean - pixels) * edge[..., None]
    save_map(np.dstack((rgb/255, alpha)), destination)

def prepare_horizon_sky(source, waterline, destination):
    image = Image.open(source).convert('RGB')
    if not 1 < waterline < image.height:
        raise ValueError('The source waterline must be inside the image.')
    # Align the painted waterline to the same row of the game layout for every island.
    crop_top = round(waterline * .18)
    scale = HORIZON_Y / (waterline - crop_top)
    crop_bottom = min(image.height, crop_top + round(HORIZON_CROP / scale))
    sky = image.crop((0,crop_top,image.width,crop_bottom))
    sky = sky.resize((1280,round(sky.height * scale)), Image.Resampling.LANCZOS)
    if sky.height < HORIZON_CROP:
        padded = Image.new('RGB', (1280, HORIZON_CROP))
        padded.paste(sky, (0,0))
        padded.paste(sky.crop((0,sky.height-1,1280,sky.height))
                     .resize((1280, HORIZON_CROP-sky.height)), (0,sky.height))
        sky = padded
    sky.crop((0,0,1280,HORIZON_CROP)).save(destination, optimize=True)

def prepare_night_assets(moon_source, shared):
    source = Image.open(moon_source).convert('RGBA')
    source.putalpha(source.getchannel('A').point(lambda value: round(smooth(value, 13, 240) * 255)))
    disk = source.crop(source.getbbox(alpha_only=True))
    disk.thumbnail((144, 144), Image.Resampling.LANCZOS)
    tile = Image.new('RGBA', (152, 152))
    tile.paste(disk, ((tile.width - disk.width) // 2, (tile.height - disk.height) // 2))
    tile.save(shared / 'Moon.png', optimize=True)

    y, x = np.indices((64, 64), dtype=np.float32)
    radius_squared = ((x - 31.5) ** 2 + (y - 31.5) ** 2) / (31.5 ** 2)
    core = np.exp(-radius_squared * 46)
    halo = np.exp(-radius_squared * 5.6) * .37
    glow = np.clip(core + halo, 0, 1) * (1 - smooth(radius_squared, .42, 1))
    save_map(np.dstack((np.ones((64, 64, 3), dtype=np.float32), glow)), shared / 'Firefly.png')

def prepare(atlas, legacy_mask, cloud_source, sky_source, sky_waterline, moon_source):
    original = Image.open(ROOT / 'Island.png').convert('RGB')
    layout_source = original.resize(LAYOUT, Image.Resampling.LANCZOS)
    rgb = np.asarray(layout_source, dtype=np.float32)
    y, x = np.indices(rgb.shape[:2], dtype=np.float32)
    r, g, b = rgb.transpose(2, 0, 1)
    island_directory = ROOT / 'Environment/Island01'
    shared = ROOT / 'Environment/Shared'
    island_directory.mkdir(parents=True, exist_ok=True)
    shared.mkdir(parents=True, exist_ok=True)

    # Preserve painted water in open areas. Fill the hidden area using wave patches
    # from both outer strips with overlaps to retain the original horizon perspective.
    legacy = np.asarray(Image.open(legacy_mask), dtype=np.float32) / 255
    sea, depth, falls, pool = legacy.transpose(2, 0, 1)
    distance_from_land = distance_transform_edt(sea > .48)
    original_sea = smooth(sea, .44, .86) * smooth(distance_from_land, 44, 93)
    filled = np.zeros_like(rgb)
    total = np.zeros_like(x)
    for i, center in enumerate(range(-80, 1370, 105)):
        weight = np.maximum(0, 1 - abs(x - center) / 108) ** 2
        source_x = 12 + abs(((x - center + i * 19 + 50) % 188) - 94)
        if i % 2:
            source_x = 1279 - source_x
        offset = (i * 31 % 83) - 42
        source_y = np.clip(y + offset * (.40 + .60 * y / 720), 1, 718)
        filled += cv2.remap(rgb, source_x.astype(np.float32), source_y.astype(np.float32),
                           cv2.INTER_LINEAR) * weight[..., None]
        total += weight
    filled /= total[..., None]
    ocean = filled + (rgb - filled) * original_sea[..., None]
    detail = ocean - gaussian_filter(ocean, (2.5, 2.5, 0))
    save_map(ocean / 255, shared / 'Ocean.png')
    save_map((128 + detail * 512 / 255) / 255, shared / 'WaveDetail.png')

    tree_region = polygon(TREE_EDGE)
    warm = (r > b + 10) & (g > b + 5) & (r > g - 21)
    trunk = polygon([(882,207),(912,176),(944,163),(950,150),(972,135),(1031,136),
                     (1054,150),(1020,161),(993,175),(984,200),(961,218),(894,228)])
    bark = (r > b + 7) & (g > b + 1) & (r + 10 > g)
    cords = (
        polygon([(845,143),(856,144),(852,164),(845,181),(850,191),(843,196),(834,184),
                 (835,170),(841,155)]) |
        polygon([(869,141),(892,145),(897,159),(909,166),(932,159),(936,172),
                 (904,180),(887,172),(877,193),(864,196),(868,166)]) |
        polygon([(1011,153),(1055,157),(1075,152),(1080,174),(1078,204),(1084,227),
                 (1052,230),(1049,186),(1022,180)])
    )
    water_blue = (g > r + 23) & (b > r + 51) & (b > g - 14)
    fabric = (r > b - 4) & ((r > g + 7) | ((g > b + 3) & (r > g - 8) & (r > 148)))
    background_bank = (x < 915) & (y > 170)
    tree_shape = ((tree_region & (warm | (trunk & bark))) | (cords & fabric))
    tree_shape &= ~background_bank | (cords & fabric)
    components, count = label(tree_shape)
    sizes = np.bincount(components.ravel(), minlength=count+1)
    sizes[0] = 0
    detach_zone = (y > 115) & ((x > 1030) | (y > 155))
    attached = (components > 0) & (~detach_zone | (sizes[components] >= 54) | (cords & warm))
    ties = (r > g + 18) & (r > b + 20) & (r > 82) & (
        polygon([(881,141),(889,154),(881,170),(875,190),(866,191),(865,181),(872,163)]) |
        polygon([(1057,164),(1068,167),(1075,198),(1068,224),(1052,228),(1051,194)])
    )
    # Small detached warm clusters over water were painted as falling leaves.
    leaf_zone = polygon([(832,151),(1096,170),(1148,177),(1138,276),(1074,284),
                         (1043,267),(1026,225),(969,221),(887,215),(832,201)])
    loose, n = label(warm & leaf_zone)
    parts = np.bincount(loose.ravel(), minlength=n+1)
    parts[0] = 0
    painted_leaves = (loose > 0) & (parts[loose] <= 105) & ~attached
    for leaf_x, leaf_y in DETACHED_LEAVES:
        detached = warm & (((x-leaf_x)/5)**2 + ((y-leaf_y)/5.5)**2 < 1)
        painted_leaves |= detached
        attached &= ~detached
    painted_leaves &= ~ties
    attached |= ties
    # Remove navy/cyan pixels in the gaps between branches, including the
    # old painted water behind the hanging ribbons and inner trunk fork.
    attached &= ~water_blue
    cover = gaussian_filter(attached.astype(np.float32), .56)
    tree_alpha = ramp(cover, .12, .92)
    tree_alpha *= (1 - smooth(y, 205, 223)) * smooth(x, 756, 772)
    tree_hole = (tree_alpha > .13) & (y < 220)
    # Blend the static trunk and its original canvas into the active canopy.
    tree_restoration = 1 - smooth(y, 202, 224)
    leaves_repair = gaussian_filter(painted_leaves.astype(np.float32), 1.25)
    leaves_repair = smooth(leaves_repair, .025, .48)

    boat_cut = np.logical_or.reduce([polygon(shape, original.size) for shape in BOAT_LAYERS])
    blue_edge = (x > 807) & (y > 523) & (y < 544) & (b > r + 13) & (b > g - 11)
    boat_native = boat_cut & (resize_map(blue_edge, original.size) < .45)
    boat_alpha = gaussian_filter(boat_native.astype(np.float32), .60)
    boat_hole = resize_map(boat_cut, LAYOUT)
    restore = (tree_hole | (leaves_repair > .08) | (boat_hole > .05)).astype(np.uint8)
    restore = cv2.dilate(restore, np.ones((3,3), np.uint8))
    inpainted = cv2.inpaint(rgb.astype(np.uint8), restore, 5, cv2.INPAINT_TELEA).astype(np.float32)
    # Inpaint the coastline and trunk area. In water, use a new sample from the
    # same row beside the tree so the vacated pixels carry a normal wave texture.
    right_y = np.clip(y + 9, 1, 718)
    right_x = x / 5 + 1000
    sea_donor = cv2.remap(ocean, right_x.astype(np.float32), right_y.astype(np.float32), cv2.INTER_LINEAR)
    clean_tree_water = polygon([(756,129),(887,124),(870,168),(872,184),(904,189),
         (950,190),(976,210),(1009,236),(1068,258),(1111,290),(1190,285),
         (1190,4),(742,4)])
    water_blend = gaussian_filter(clean_tree_water.astype(np.float32), 4)
    tree_fill = inpainted + (sea_donor - inpainted) * water_blend[..., None]
    near_bay = cv2.remap(rgb, np.maximum(1, x - 208).astype(np.float32),
                        np.minimum(718, y + 12).astype(np.float32), cv2.INTER_LINEAR)
    boat_water = smooth(y, 540, 552)
    boat_fill = inpainted + (near_bay - inpainted) * boat_water[..., None]
    tree_edge_cleanup = cv2.dilate(tree_hole.astype(np.uint8), np.ones((5,5), np.uint8))
    tree_repair = tree_hole.astype(np.float32) + (tree_edge_cleanup - tree_hole) * water_blend
    tree_mix = np.maximum(gaussian_filter(tree_repair, .61) * tree_restoration, leaves_repair)
    boat_mix = gaussian_filter((boat_hole > .06).astype(np.float32), .72)
    reflection = np.exp(-((x-786)/30)**2-((y-579)/5)**2) * .48
    boat_mix = np.maximum(boat_mix, reflection)
    correction = (tree_fill-rgb) * tree_mix[..., None] + (boat_fill-rgb) * boat_mix[..., None]
    laid_native = np.asarray(original, dtype=np.float32) + np.stack(
        [resize_map(channel, original.size) for channel in correction.transpose(2,0,1)], axis=-1)
    save_map(laid_native / 255, island_directory / 'Foreground.png')
    crop_object(original, resize_map(tree_alpha, original.size), TREE, island_directory / 'GoldenTree.png')
    crop_object(original, boat_alpha, BOAT, island_directory / 'Boat.png')

    # Place the seam out in the water, beyond the original foam and small rocks.
    # The shallows spread farther toward the camera and share the ocean's color at the outer edge.
    water_distance = gaussian_filter(distance_from_land, 2.3)
    horizon = y / LAYOUT[1]
    foreground = 1 - smooth(water_distance, 18 + 9 * horizon, 71 + 23 * horizon)
    foreground *= 1 - tree_mix * water_blend
    foreground = np.maximum(foreground, np.maximum(falls, pool))
    sea = np.maximum(sea, tree_mix * water_blend)
    sea = np.maximum(sea, boat_mix * boat_water)
    depth *= 1 - boat_mix * (1 - boat_water)
    save_map(np.stack((sea, depth, falls, pool), axis=-1), island_directory / 'WaterMask.png')
    save_map(foreground, island_directory / 'ForegroundMask.png')
    clean_rgb = np.asarray(Image.fromarray(np.uint8(np.rint(np.clip(laid_native, 0, 255))))
                           .resize(LAYOUT, Image.Resampling.LANCZOS), dtype=np.float32)
    prepare_shore(clean_rgb, sea, distance_from_land, foreground, island_directory / 'ShoreData.png')
    extract_decor(atlas, shared)
    if cloud_source:
        extract_clouds(cloud_source, shared / 'WindClouds.png')
    if sky_source:
        prepare_horizon_sky(sky_source, sky_waterline, shared / 'SkyHorizon.png')
        prepare_horizon_island(island_directory / 'Foreground.png', island_directory / 'HorizonIsland.png')
    if moon_source:
        prepare_night_assets(moon_source, shared)

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('decor_atlas', type=Path)
    parser.add_argument('--cloud-source', type=Path)
    parser.add_argument('--sky-source', type=Path)
    parser.add_argument('--sky-waterline', type=int)
    parser.add_argument('--moon-source', type=Path)
    parser.add_argument('--legacy-mask', type=Path, default=ROOT / 'Environment/WaterMask.png')
    args = parser.parse_args()
    if args.sky_source is not None and (args.sky_waterline is None or args.sky_waterline <= 1):
        parser.error('--sky-waterline must be a positive image row with --sky-source')
    prepare(args.decor_atlas, args.legacy_mask, args.cloud_source, args.sky_source, args.sky_waterline,
            args.moon_source)
