"""Place rigid rock clusters along the original two shorelines."""
from pathlib import Path
import argparse
import numpy as np
from PIL import Image
from scipy.ndimage import maximum_filter

import approved_clusters as pack
from upright_turf import apply as place_upright_turf

ROOT = Path(__file__).resolve().parent
SOURCES = ROOT / "Sources"
pack.APPROVED = SOURCES
W, H = pack.W, pack.H

# Individually placed assemblies from the approved cliffs. Dark variants reuse
# smaller contact faces, so large sunlit ledges do not recur at even intervals.
pack.CLUSTERS.update({
    "shoulder": ((837, 857, 874, 892), (854, 879), (-.91, .41)),
    "sliver": ((873, 841, 899, 872), (891, 853), (-.48, .88)),
    "bulwark": ((790, 867, 850, 900), (820, 888), (-.98, .19)),
})

# (source cluster, pixel Y, waterward offset, rotation adjustment). Each shore
# is traced from the unchanged water alpha and the angle is local to the stamp.
NEW_REACHES = [
    ("West", -30, 400, [
        ("step", -4, 3, -9), ("sliver", 12, 2, 6), ("knuckles", 27, 4, 4),
        ("toe", 45, 1, -4), ("shoulder", 67, 5, -7), ("rib", 86, 1, 4),
        ("sliver", 102, 2, 9), ("bulwark", 121, 6, -4), ("knuckles", 137, 3, 3),
        ("step", 156, 5, 9), ("toe", 176, 1, 3), ("rib", 191, 4, -4),
        ("knuckles", 207, 3, -9), ("shoulder", 224, 4, 3), ("sliver", 240, 2, 7),
        ("step", 254, 3, 8), ("ledge", 273, 7, -9), ("toe", 287, 2, 2),
        ("knuckles", 300, 4, 7), ("rib", 316, 3, -5), ("step", 335, 3, 3),
        ("shoulder", 351, 2, 0), ("bulwark", 370, 5, 5), ("rib", 386, 1, 1),
    ]),
    ("East", -30, 400, [
        ("rib", 1, 2, -4), ("shoulder", 19, 3, 6), ("toe", 34, 0, -5),
        ("step", 54, 6, -7), ("knuckles", 70, 2, 1), ("sliver", 87, 1, 6),
        ("step", 104, 3, -5), ("shoulder", 123, 3, -6), ("ledge", 141, 4, 2),
        ("toe", 155, -1, -6), ("rib", 174, 3, 8), ("knuckles", 190, 2, -8),
        ("bulwark", 213, 6, 8), ("toe", 230, 0, 3), ("step", 245, 2, -2),
        ("sliver", 259, 2, 6), ("shoulder", 273, 4, -5), ("toe", 287, 1, -6),
        ("step", 308, 4, 7), ("rib", 327, 1, 0), ("shoulder", 343, 2, -2),
        ("knuckles", 359, 4, -4), ("sliver", 375, 0, 5), ("step", 388, 3, -1),
    ]),
    ("West", 421, 632, [
        ("sliver", 431, 1, 6), ("step", 443, 3, -7), ("knuckles", 461, 1, 2),
        ("ledge", 482, 7, -8), ("toe", 502, 1, -1), ("shoulder", 516, 4, -4),
        ("rib", 530, 2, 8), ("knuckles", 550, 5, -3), ("step", 570, 4, 2),
        ("bulwark", 589, 6, 10), ("sliver", 605, 1, -3), ("shoulder", 616, 2, 6),
    ]),
    ("East", 421, 723, [
        ("toe", 430, 0, 6), ("shoulder", 443, 3, -7), ("step", 459, 3, 3),
        ("rib", 479, 2, 5), ("knuckles", 494, 3, -3), ("ledge", 515, 6, -3),
        ("toe", 533, -2, 1), ("step", 548, 5, 10), ("rib", 565, 4, -4),
        ("shoulder", 582, 3, 2), ("sliver", 598, 2, -8), ("knuckles", 616, 2, 7),
        ("step", 632, 4, -4), ("bulwark", 651, 6, 5), ("toe", 669, -1, 6),
        ("shoulder", 678, 3, 6), ("sliver", 690, 1, 8), ("knuckles", 701, 5, -3), ("shoulder", 711, 2, 3),
    ]),
    ("West", 981, 1440, [
        ("knuckles", 1003, 2, -8), ("sliver", 1018, 1, 6), ("step", 1035, 3, -2),
        ("shoulder", 1052, 3, 5), ("ledge", 1071, 7, -8), ("toe", 1085, 1, 6),
        ("knuckles", 1100, 2, 3), ("step", 1115, 4, -8), ("rib", 1131, 3, 2),
        ("shoulder", 1147, 4, 5), ("bulwark", 1169, 7, -10), ("toe", 1188, 1, 6),
        ("sliver", 1205, 2, -3), ("step", 1222, 5, -5), ("knuckles", 1236, 3, 1),
        ("rib", 1250, 3, 6), ("ledge", 1271, 7, -2), ("toe", 1289, 1, 0),
        ("shoulder", 1307, 3, 5), ("rib", 1324, 4, -4), ("knuckles", 1341, 2, 6),
        ("step", 1357, 3, 3), ("bulwark", 1376, 6, -6), ("sliver", 1394, 2, 7),
        ("rib", 1410, 2, 5), ("toe", 1426, 2, 0),
    ]),
    ("East", 981, 1440, [
        ("shoulder", 1004, 3, 4), ("knuckles", 1021, 2, -5), ("toe", 1038, -1, 3),
        ("rib", 1053, 4, -2), ("step", 1068, 3, 4), ("shoulder", 1084, 4, -4),
        ("sliver", 1101, 1, 4), ("knuckles", 1115, 4, 3), ("ledge", 1135, 6, -5),
        ("toe", 1151, 0, -6), ("rib", 1166, 3, 5), ("step", 1183, 5, -6),
        ("shoulder", 1204, 3, 3), ("sliver", 1220, 1, -5), ("knuckles", 1237, 4, 4),
        ("rib", 1253, 3, 8), ("toe", 1271, 0, -2), ("bulwark", 1287, 6, -9),
        ("step", 1306, 3, 3), ("knuckles", 1323, 4, 2), ("sliver", 1340, 1, 4),
        ("shoulder", 1355, 3, 5), ("ledge", 1374, 4, -6), ("toe", 1389, 0, -2),
        ("step", 1404, 4, 6), ("rib", 1421, 2, 5),
    ]),
]

# Sparse clusters in H0, with separate placements on either bank. Large slabs
# sit in wider reaches. Short tongues of shallows remain open between them.
NEW_BEDS = [
    ("West","rib",13,16,8), ("West","low",50,17,-13), ("West","shards",86,14,-12),
    ("West","rib",117,13,11), ("West","slab",161,27,11), ("West","shards",204,13,-4),
    ("West","low",229,18,8), ("West","rib",260,15,-8), ("West","low",295,16,-8),
    ("West","shards",326,17,9), ("West","rib",362,17,-9),
    ("East","shards",23,12,-6), ("East","slab",78,26,-13), ("East","rib",113,15,12),
    ("East","low",152,16,7), ("East","rib",186,15,7), ("East","shards",215,15,-14),
    ("East","slab",253,24,-9), ("East","rib",282,16,10), ("East","shards",313,13,-8),
    ("East","low",346,17,-13), ("East","rib",377,16,9),
    ("West","shards",440,17,-5), ("West","low",465,17,-8), ("West","slab",507,29,8),
    ("West","rib",542,13,3), ("West","shards",570,17,-10), ("West","low",600,18,7),
    ("East","rib",450,16,13), ("East","shards",482,15,4), ("East","low",505,19,-16),
    ("East","slab",552,30,-7), ("East","rib",588,15,6), ("East","shards",622,16,-14),
    ("East","low",663,17,9), ("East","rib",694,13,4),
    ("West","rib",1029,16,6), ("West","low",1063,19,-9), ("West","shards",1094,15,13),
    ("West","slab",1124,28,-8), ("West","rib",1155,13,2), ("West","low",1183,16,6),
    ("West","shards",1227,15,-8), ("West","rib",1261,16,8), ("West","slab",1303,27,-2),
    ("West","low",1350,22,11), ("West","rib",1395,15,13),
    ("East","shards",1021,17,9), ("East","rib",1052,14,-7), ("East","slab",1099,25,10),
    ("East","rib",1138,14,-12), ("East","low",1172,16,5), ("East","shards",1232,17,7),
    ("East","slab",1275,27,-8), ("East","rib",1318,16,-7), ("East","low",1358,16,-7),
    ("East","shards",1391,15,18),
]

def between_map_bounds(boundary, y):
    return boundary[int(np.clip(y, 0, H-1))]

def blend_to_sample(yy, side, start, end):
    amount = pack.smooth((yy-start)/12) * pack.smooth((end-yy)/14)
    if end in (632, 723):
        protected = 628 if side == "West" else 718
        amount *= pack.smooth((protected-yy)/9)
    if start == 981:
        amount *= pack.smooth((yy-988)/16)
    return amount

def draw_extension(water, coasts):
    rock, grass, bed = [pack.rgba(k) for k in ("Pilot_Cliff","Pilot_Turf","Pilot_Stones")]
    paths = pack.rgba("Paths")[:,:,3]
    bridge = pack.rgba("Bridges")[:,:,3]
    exposed_rocks = maximum_filter(pack.rgba("Emergent")[:,:,3], size=11)
    layers = {name: Image.new("RGBA",(W,H)) for name in ("Turf","Face","Bed")}

    def indices(points):
        return points[:,:,1].astype(int), points[:,:,0].astype(int)

    for side, start, end, placements in NEW_REACHES:
        boundary = coasts[side]
        sign = 1 if side == "West" else -1
        flip = np.diag((sign,1))
        for name, y, offset, adjust in placements:
            rect,pivot,tangent = pack.CLUSTERS[name]
            dx = (between_map_bounds(boundary,y+10)-between_map_bounds(boundary,y-10))/20
            matrix = pack.turn(pack.angle((dx,1))-pack.angle(flip@tangent)+adjust) @ flip
            target = (between_map_bounds(boundary,y) + sign*offset, y)
            def face_mask(points):
                yy,d = pack.get_delta(points,boundary,side)
                rows,cols = indices(points)
                dry_path = 1 - paths[rows,cols]/255
                cover = (1 - bridge[rows,cols]/255)
                width = (23 if side == "West" else 16) + min(4,offset)
                return (blend_to_sample(yy,side,start,end) * pack.smooth((width-d)/10)
                        * pack.smooth((d+19)/10) * dry_path * cover)
            pack.stamp(layers["Face"],rock,rect,pivot,target,matrix,face_mask)
            cap = (rect[0]-3,rect[1]-14,rect[2]+4,rect[3]+3)
            def turf_mask(points):
                yy,d = pack.get_delta(points,boundary,side)
                rows,cols = indices(points)
                width = 10 if side == "West" else 7
                road = 1 - np.maximum(paths[rows,cols],bridge[rows,cols]) / 255
                return blend_to_sample(yy,side,start,end) * pack.smooth((width-d)/7) * road
            pack.stamp(layers["Turf"],grass,cap,pivot,target,matrix,turf_mask,7)

    for side,name,y,depth,angle in NEW_BEDS:
        start,end = next((a,b) for bank,a,b,_ in NEW_REACHES if bank==side and a<=y<b)
        sign = 1 if side == "West" else -1
        boundary = coasts[side]
        rect,pivot = pack.BEDS[name]
        target = boundary[y]+sign*depth,y
        def bed_mask(points):
            yy,d = pack.get_delta(points,boundary,side)
            rows,cols = indices(points)
            water_alpha = water[rows,cols,3]/255
            avoid = 1 - np.maximum(exposed_rocks[rows,cols],bridge[rows,cols])/255
            return blend_to_sample(yy,side,start,end) * water_alpha * pack.smooth((d-4)/8) * avoid
        pack.stamp(layers["Bed"],bed,rect,pivot,target,pack.turn(angle)@np.diag((sign,1)),bed_mask,7)
    return layers

def replace_legacy(legacy, coasts):
    out = pack.hide_old_sprites(legacy,coasts)
    yy,xx = np.mgrid[:H,:W]
    for side,start,end,_ in NEW_REACHES:
        distance = abs(xx-coasts[side][:,None])
        keep = 1 - blend_to_sample(yy+.5,side,start,end)*pack.smooth((25-distance)/7)
        out[:,:,3] = np.rint(out[:,:,3]*keep).astype(np.uint8)
    out[out[:,:,3]==0] = 0
    return out

def make_overview(layers, legacy):
    image = Image.new("RGBA",(W,H),(54,89,49,255))
    for name in ("02_PilotWater","Paths"):
        image.alpha_composite(Image.fromarray(pack.rgba(name)))
    image.alpha_composite(Image.fromarray(legacy))
    for name, approved in [("Bed","Pilot_Stones"),("Face","Pilot_Cliff"),("Turf","Pilot_Turf")]:
        image.alpha_composite(Image.fromarray(pack.rgba(approved)))
        image.alpha_composite(layers[name])
    for name in ("Emergent","Bridges"):
        image.alpha_composite(Image.fromarray(pack.rgba(name)))
    image.resize((1024,704),Image.Resampling.NEAREST).save(ROOT/"Layout_Check.png")
    for name,box in [
        ("North",(850,0,1280,440)),("Middle",(960,392,1410,773)),("South",(727,980,1150,1408))
    ]:
        image.crop(box).save(ROOT/f"Layout_{name}.png")

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--layout-preview",action="store_true")
    args = parser.parse_args()
    if args.output.exists() and any(args.output.iterdir()):
        raise FileExistsError(args.output)
    pack.OUT = args.output
    for name in ("02_PilotWater", "03_PilotLegacyBank", "Pilot_Cliff", "Pilot_Turf",
                 "Pilot_Stones", "Paths", "Bridges", "Emergent"):
        with Image.open(SOURCES / f"{name}.png") as raster:
            if raster.size != (W, H):
                raise ValueError(f"{name}.png has size {raster.size}; layout expects {W}×{H}.")
    water, legacy = pack.rgba("02_PilotWater"),pack.rgba("03_PilotLegacyBank")
    sample,coasts = pack.edge_art(water)
    full = draw_extension(water, coasts)
    for name,image in sample.items():
        full[name].alpha_composite(image)
    def blend_cap(yy, side, start, end):
        if (side,start,end) in approved_bands:
            return pack.band_fade(yy,start,end,side)
        return blend_to_sample(yy,side,start,end)

    approved_bands = {(side,start,end) for side,start,end,_ in pack.REACHES}
    full["Turf"], turf_tiles = place_upright_turf(
        full["Face"], full["Turf"], coasts, pack.REACHES + NEW_REACHES, blend_cap)
    after = replace_legacy(legacy,coasts)
    pack.exports(full,legacy,after,keep_turf_tiles=turf_tiles)
    if args.layout_preview:
        make_overview(full,after)
    print(f"Placed {sum(len(items) for _,_,_,items in pack.REACHES + NEW_REACHES)} rigid face/cap clusters and {len(pack.STONE_PLACEMENTS + NEW_BEDS)} bed stamps.")

if __name__ == "__main__":
    main()

