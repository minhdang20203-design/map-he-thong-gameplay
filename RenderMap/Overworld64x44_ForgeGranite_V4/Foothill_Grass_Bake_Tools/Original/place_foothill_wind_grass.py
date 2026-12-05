import bisect
import json
import math
import os
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, zoom

layout_path = Path("Foothill_Overworld_Stone_Revision/Overworld_64x44_Da_Moi.tmj")
layout = json.loads(layout_path.read_text(encoding="utf-8"))
width,height = 2048,1408
rng = np.random.default_rng(652044)
output = Path(os.environ["TEMP"]) / "Codex_FoothillWindGrass_20261205/Overworld64x44/WindGrassPlacement.json"

def coverage():
    entries = sorted(layout["tilesets"], key=lambda item: item["firstgid"])
    starts = [sheet["firstgid"] for sheet in entries]
    alpha = [np.asarray(Image.open(layout_path.parent / sheet["image"]).convert("RGBA"))[:, :, 3] for sheet in entries]
    masks = []
    for layer in layout["layers"]:
        pixels = np.zeros((height, width), dtype=np.uint8)
        for i, gid in enumerate(layer["data"]):
            if not gid:
                continue
            sheet = bisect.bisect_right(starts, gid) - 1
            x, y = (gid - starts[sheet]) % entries[sheet]["columns"] * 32, (gid - starts[sheet]) // entries[sheet]["columns"] * 32
            left, top = i % 64 * 32, i // 64 * 32
            pixels[top:top+32,left:left+32] = alpha[sheet][y:y+32,x:x+32]
        masks.append(pixels)
    return masks

def noise(spacing_x, spacing_y):
    small = rng.random((math.ceil(height / spacing_y) + 1, math.ceil(width / spacing_x) + 1), dtype=np.float32)
    return zoom(small, (spacing_y, spacing_x), order=3)[:height,:width].clip(0, 1)

_,path,water,_,bridge,rocks,_,_ = coverage()
dry = (path<44) & (water<36) & (bridge<26) & (rocks<65)
road_dist = distance_transform_edt(path<55)
river_dist = distance_transform_edt(water<55)
bridge_dist = distance_transform_edt(bridge<55)
patches = .62*noise(103,73)+.28*noise(44,31)+.10*noise(23,63)
shore_patch = .65*noise(82,76)+.35*noise(34,40)
color_patches = .66*noise(77,66)+.34*noise(35,34)
rows,columns=np.indices((height,width),dtype=np.float32)
stand=np.zeros((height,width),dtype=np.float32)
for x,y,wide,tall in ((530,690,67,32),(885,734,83,43),(653,805,42,22),
                      (730,890,66,32),(838,941,45,25),(1030,896,48,30)):
    profile=np.exp(-1.62*(((columns-x)/wide)**2+((rows-y)/tall)**2))
    np.maximum(stand,profile,out=stand)
stems=[]
for y in range(7,height-10,7):
    for x in range(5,width-10,7):
        tx,ty=x+int(rng.integers(-3,4)),y+int(rng.integers(-3,4))
        if not dry[ty,tx] or bridge_dist[ty,tx]<10:
            continue
        shore = max(0.,1.-abs(river_dist[ty,tx]-15)/26) * shore_patch[ty,tx]
        verge = max(0.,1.-abs(road_dist[ty,tx]-11)/20)
        field = max(0.,(patches[ty,tx]-.32)/.56)
        stand_weight=float(stand[ty,tx])
        occupancy = .06 + .56 * field**1.4 + shore*.27 + verge*.12 + .26*stand_weight
        if rng.random()>occupancy:
            continue
        cluster = 2 if rng.random()<(.17+.18*field) else 1
        if field>.70 and rng.random()<.15:
            cluster+=1
        family=float(color_patches[ty,tx])
        for i in range(cluster):
            bx,by=tx+int(rng.integers(-3,4)),ty+int(rng.integers(-2,3))
            if not dry[by,bx] or bridge_dist[by,bx]<9:
                continue
            h = float(rng.uniform(5.2,11.4)+5.9*field+7.0*shore+7.1*stand_weight)
            lean = h*float(rng.uniform(-.37,.55))
            w = float(rng.uniform(.96,1.82)+.26*stand_weight)
            tone = float(rng.uniform(0,1))
            gold = h>10.5 and (family>.63 or stand_weight>.55) and rng.random()<.29
            stems.append(dict(x=bx,y=by,height=round(h,2),lean=round(lean,2),width=round(w,2),
                shade=round(tone,3),gold=bool(gold)))
stems.sort(key=lambda stem: (stem["y"],stem["x"]))
output.write_text(json.dumps(dict(stems=stems),separators=(",",":")),encoding="utf-8")
frame=[s for s in stems if 432<s["x"]<1072 and 629<s["y"]<989]
print(f"{len(stems)} anchored blades on the map, {len(frame)} in the review view, {sum(s['gold'] for s in frame)} moving seed heads.")