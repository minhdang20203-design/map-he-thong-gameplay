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
with output.open(encoding="utf-8") as original:
    stems=json.load(original)["stems"]
output=Path(os.environ["TEMP"])/"Codex_FoothillWindMeadow_20261205/Overworld64x44/WindGrassPlacement.json"
base_count=len(stems)
before_view=sum(432<s["x"]<1072 and 629<s["y"]<989 for s in stems)

occupied=np.zeros((height,width),dtype=bool)
for stem in stems:
    occupied[stem["y"],stem["x"]]=True
gap=distance_transform_edt(~occupied)
rng=np.random.default_rng(701225)
row_grid,col_grid=np.mgrid[8:height-9:5,8:width-9:5]
yy=(row_grid+rng.integers(-2,3,row_grid.shape)).ravel()
xx=(col_grid+rng.integers(-2,3,col_grid.shape)).ravel()
suitable=dry[yy,xx] & (gap[yy,xx]>=2.2) & (bridge_dist[yy,xx]>=11)
yy,xx=yy[suitable],xx[suitable]
near_path=np.exp(-((road_dist[yy,xx]-13)/22)**2)
near_water=np.exp(-((river_dist[yy,xx]-14)/23)**2)*shore_patch[yy,xx]
coherent=np.clip((patches[yy,xx]-.25)/.65,0,1)
local=stand[yy,xx]
weights=.14+.50*coherent+.68*near_path+1.12*near_water+.77*local
indices=rng.choice(len(yy),size=round(base_count*.60),replace=False,p=weights/weights.sum())
for index in indices:
    x,y=int(xx[index]),int(yy[index])
    h=float(rng.uniform(4.8,10.7)+5.7*coherent[index]+6.1*near_water[index]+5.2*local[index])
    stems.append(dict(x=x,y=y,height=round(h,2),lean=round(h*float(rng.uniform(-.34,.50)),2),
                     width=round(float(rng.uniform(.93,1.8)),2),shade=round(float(rng.random()),3),
                     gold=bool(h>11 and local[index]>.43 and rng.random()<.18)))
    occupied[y,x]=True

grass_count=len(stems)
# The bridge camera sees four colors at different heights and in separate stands.
flower_patches=[
    (486,674,27,15,-.30,3,20),(548,690,41,15,-.37,1,30),
    (633,744,26,17,.74,2,24),(560,779,33,19,-.38,4,21),
    (553,912,29,19,-.58,3,25),(652,899,43,23,-.54,1,33),
    (737,939,26,17,-.38,2,22),(801,890,30,20,-.60,4,24),
    (835,745,47,23,-.47,4,31),(903,696,32,19,-.38,3,23),
    (926,759,27,15,-.14,1,26),(1003,706,24,20,.70,2,23),
    (1026,901,35,15,-.15,3,19),(819,979,34,20,-.43,2,19)
]
for _ in range(102):
    y=int(rng.integers(60,height-25))
    x=int(rng.integers(25,width-25))
    if not dry[y,x] or patches[y,x]<.34:
        continue
    flower_patches.append((x,y,float(rng.uniform(18,44)),float(rng.uniform(11,23)),float(rng.uniform(-1.3,.7)),
                          int(rng.integers(1,5)),int(rng.integers(8,18))))
for x,y,spread,depth,angle,kind,count in flower_patches:
    sine,cosine=math.sin(angle),math.cos(angle)
    reserved=[]
    for i in range(count):
        along,across=rng.normal(0,spread*.55),rng.normal(0,depth*.49)
        bx,by=round(x+along*cosine-across*sine),round(y+along*sine+across*cosine)
        if not (12<bx<width-12 and 24<by<height-12 and dry[by,bx] and bridge_dist[by,bx]>16
                and road_dist[by,bx]>3 and river_dist[by,bx]>3):
            continue
        if any((bx-px)**2+(by-py)**2<14 for px,py in reserved):
            continue
        reserved.append((bx,by))
        variant=kind if rng.random()<.94 else int(rng.integers(1,5))
        low,high=((9,16),(13,22),(7.5,14),(8.5,16))[variant-1]
        h=float(rng.uniform(low,high))
        stems.append(dict(x=bx,y=by,height=round(h,2),lean=round(h*float(rng.uniform(-.24,.37)),2),
                          width=round(float(rng.uniform(.91,1.36)),2),shade=round(float(rng.random()),3),
                          kind=variant,gold=False))

stems.sort(key=lambda stem: (stem["y"],stem["x"]))
output.write_text(json.dumps(dict(stems=stems),separators=(",",":")),encoding="utf-8")
frame=[s for s in stems if 432<s["x"]<1072 and 629<s["y"]<989]
colors=[sum(s.get("kind",0)==kind for s in frame) for kind in range(1,5)]
after_view=sum(s.get("kind",0)==0 for s in frame)
assert grass_count==base_count+round(base_count*.60)
assert min(colors)>=10
print(f"Moving grasses {base_count:,} -> {grass_count:,}; view {before_view:,} -> {after_view:,}.")
print(f"Moving flower stems: {len(stems)-grass_count:,}; flower color counts in view: {colors}.")