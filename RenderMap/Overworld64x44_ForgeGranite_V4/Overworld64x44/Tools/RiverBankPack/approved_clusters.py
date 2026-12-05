from pathlib import Path
from PIL import Image
from scipy.ndimage import gaussian_filter1d, median_filter
import numpy as np

ROOT = Path(__file__).resolve().parent
APPROVED = ROOT / "Sources"
OUT = ROOT / "Overworld64x44/Assets/Overworld/RiverBankPack/Bridge_Clusters"
W, H = 2048, 1408

# A cutout contains one dominant rock or a few small interlocked rocks.
# Positions are reference pixels within the approved west bend.
CLUSTERS = {
    "rib": ((866, 836, 902, 879), (886, 859), (-.51, .86)),
    "step": ((843, 851, 884, 899), (866, 879), (-.79, .61)),
    "ledge": ((807, 860, 854, 902), (833, 885), (-.98, .20)),
    "knuckles": ((775, 871, 820, 909), (797, 893), (-.94, .35)),
    "toe": ((742, 886, 782, 922), (761, 906), (-.83, .56)),
}
# Shore band, then discrete placements (prefab, world Y in the artwork,
# offset toward water, angle offset).  No whole-reach texture transform.
REACHES = [
    ("West", 607, 803, [
        ("rib", 612, 3, 3), ("knuckles", 630, 4, 0), ("step", 651, 7, -12),
        ("rib", 670, 3, -2), ("ledge", 689, 9, 6), ("toe", 704, 4, -2),
        ("step", 720, 3, 3), ("knuckles", 738, 2, -6), ("ledge", 755, 10, 12),
        ("toe", 771, 3, 5), ("rib", 784, 2, 0), ("knuckles", 795, 3, -6),
    ]),
    ("West", 918, 1015, [
        ("toe", 924, 3, -10), ("step", 939, 3, -3), ("knuckles", 953, 3, 7),
        ("ledge", 971, 5, 2), ("rib", 987, 2, -3), ("toe", 1002, 3, 2),
    ]),
    ("East", 695, 803, [
        ("rib", 710, 3, 11), ("toe", 726, 3, 7), ("knuckles", 742, 3, -4),
        ("step", 758, 3, -6), ("toe", 776, 0, 6), ("step", 791, 3, -7),
    ]),
    ("East", 841, 1015, [
        ("step", 850, 3, -2), ("rib", 865, 3, 8), ("toe", 881, -2, -4),
        ("ledge", 898, 6, 5), ("knuckles", 917, 0, 2), ("rib", 931, 4, 0),
        ("step", 947, 5, -4), ("toe", 965, -2, -8), ("knuckles", 981, 4, 4),
        ("rib", 997, 1, 7),
    ]),
]

# Intact underwater groups.  Face/cap and bed are placed independently.
BEDS = {
    "rib": ((885, 850, 913, 877), (899, 863)),
    "shards": ((858, 874, 890, 896), (876, 885)),
    "low": ((758, 898, 798, 922), (780, 910)),
    "slab": ((790, 902, 846, 930), (818, 916)),
}
STONE_PLACEMENTS = [
    ("West", "rib", 641, 11, 12), ("West", "low", 675, 15, 12),
    ("West", "slab", 715, 20, -10), ("West", "shards", 749, 14, 7),
    ("West", "rib", 779, 10, 8), ("West", "rib", 945, 13, 10),
    ("West", "slab", 976, 18, 5), ("West", "rib", 997, 13, -8),
    ("East", "rib", 750, 15, 7), ("East", "slab", 782, 22, -12),
    ("East", "rib", 865, 13, -15), ("East", "slab", 914, 30, 5),
    ("East", "low", 946, 16, 11), ("East", "rib", 984, 14, -2),
]

def rgba(key):
    return np.asarray(Image.open(APPROVED / f"{key}.png").convert("RGBA"))

def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)

def coast(water, side):
    edge = []
    for y, row in enumerate(water[:, :, 3]):
        xs = np.flatnonzero(row > 127)
        if not len(xs):
            raise ValueError(f"River mask has no water at pixel row {y}; provide a channel spanning the layout.")
        edge.append(float(xs[0] if side == "West" else xs[-1] + 1))
    return gaussian_filter1d(median_filter(edge, size=5), 2.3)

def turn(deg):
    theta = np.deg2rad(deg)
    c, s = np.cos(theta), np.sin(theta)
    return np.array([[c, -s], [s, c]])

def angle(v):
    return np.rad2deg(np.arctan2(v[1], v[0]))

def band_fade(y, start, end, side):
    # Keep the approved left patch's own pixels where the sample joins it.
    head = 12 if not (side == "West" and start == 918) else 8
    fade = smooth((y - start) / head) * smooth((end - y) / 12)
    if side == "West":
        fade *= 1 - smooth((y - 826) / 6) * smooth((924 - y) / 6)
    return fade

def stamp(paint, source, rect, pivot, target, matrix, mask, feather=5):
    x0, y0 = np.maximum(0, np.floor(np.asarray(target) - 72)).astype(int)
    x1, y1 = np.minimum((W, H), np.ceil(np.asarray(target) + 72)).astype(int)
    y, x = np.mgrid[y0:y1, x0:x1]
    points = np.stack((x + .5, y + .5), axis=-1)
    uv = (points - target) @ matrix + pivot
    u, v = uv.transpose(2, 0, 1)
    l, t, r, b = rect
    boundary = np.minimum.reduce([u - l, r - u, v - t, b - v])
    weights = smooth(boundary / feather) * mask(points)
    values = source[v.astype(int).clip(0,H-1), u.astype(int).clip(0,W-1)].copy()
    values[:, :, 3] = np.rint(values[:, :, 3] * weights).astype(np.uint8)
    values[values[:, :, 3] == 0] = 0
    paint.alpha_composite(Image.fromarray(values), (x0, y0))

def get_delta(points, boundary, side):
    y = points[:, :, 1]
    x = points[:, :, 0]
    signed = (x - np.interp(y - .5, np.arange(H), boundary)) * (1 if side == "West" else -1)
    return y, signed

def edge_art(water):
    layers = {name: Image.new("RGBA", (W, H)) for name in ("Turf", "Face", "Bed")}
    cliff, turf, bed = [rgba(key) for key in ("Pilot_Cliff", "Pilot_Turf", "Pilot_Stones")]
    coasts = {name: coast(water, name) for name in ("West", "East")}
    for side, start, end, placements in REACHES:
        boundary = coasts[side]
        sign = 1 if side == "West" else -1
        flip = np.diag((sign, 1))
        for name, y, offset, variation in placements:
            rect, pivot, source_tangent = CLUSTERS[name]
            dx = (boundary[y+9] - boundary[y-9]) / 18
            target_tangent = np.array((dx, 1))
            correction = angle(target_tangent) - angle(flip @ source_tangent)
            matrix = turn(correction + variation) @ flip
            target = (boundary[y] + sign * offset, y)
            def face_mask(points):
                yy, d = get_delta(points, boundary, side)
                outer = (22 if side == "West" else 15) + min(3, offset)
                return band_fade(yy, start, end, side) * smooth((outer - d) / 9) * smooth((d+18)/9)
            stamp(layers["Face"], cliff, rect, pivot, target, matrix, face_mask)
            # The approved cap uses the same cluster crop and dresses its shoulder.
            # The landward side fades into the existing meadow.
            grass_rect = (rect[0]-3, rect[1]-14, rect[2]+4, rect[3]+3)
            def grass_mask(points):
                yy, d = get_delta(points, boundary, side)
                limit = 10 if side == "West" else 6
                return band_fade(yy, start, end, side) * smooth((limit - d)/7)
            stamp(layers["Turf"], turf, grass_rect, pivot, target, matrix, grass_mask, 7)

    for side, name, y, depth, degrees in STONE_PLACEMENTS:
        boundary = coasts[side]
        sign = 1 if side == "West" else -1
        rect, pivot = BEDS[name]
        target = (boundary[y] + sign * depth, y)
        bounds = next((a,b) for bank,a,b,_ in REACHES if bank == side and a <= y < b)
        def submerged(points):
            yy, d = get_delta(points, boundary, side)
            xx = points[:, :, 0]
            wet = water[yy.astype(int), xx.astype(int), 3] / 255
            return wet * smooth((d-3)/7) * band_fade(yy, *bounds, side)
        stamp(layers["Bed"], bed, rect, pivot, target, turn(degrees) @ np.diag((sign,1)), submerged, 7)
    return layers, coasts

def hide_old_sprites(legacy, coasts):
    out = legacy.copy()
    yy, xx = np.mgrid[:H, :W]
    for side, start, end, _ in REACHES:
        dx = abs(xx - coasts[side][:, None])
        mask = band_fade(yy + .5, start, end, side) * smooth((24-dx)/7)
        out[:,:,3] = np.rint(out[:,:,3] * (1-mask)).astype(np.uint8)
    out[out[:,:,3]==0] = 0
    return out

def exports(layers, before, after, keep_turf_tiles=()):
    for name, im in [*layers.items(), ("Legacy", Image.fromarray(after))]:
        folder = OUT / name
        folder.mkdir(parents=True, exist_ok=True)
        for j in range(H//32):
            for i in range(W//32):
                x,y = i*32,j*32
                tile = im.crop((x,y,x+32,y+32))
                if name == "Legacy":
                    if np.array_equal(before[y:y+32,x:x+32], after[y:y+32,x:x+32]):
                        continue
                elif not tile.getbbox() and not (name == 'Turf' and (i,j) in keep_turf_tiles):
                    continue
                tile.save(folder / f"{name}_{i}_{H//32-j-1}.png")

