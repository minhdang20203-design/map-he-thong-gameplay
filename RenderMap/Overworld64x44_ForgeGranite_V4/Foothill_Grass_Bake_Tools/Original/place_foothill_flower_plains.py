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
root=Path(os.environ["TEMP"])
last=root/"Codex_FoothillWindMeadow_20261205/Overworld64x44/WindGrassPlacement.json"
target=root/"Codex_FoothillFlowerPlains_20261205/Overworld64x44"
previous=json.loads(last.read_text(encoding="utf-8"))["stems"]
stems=[s for s in previous if not s.get("kind")]
rng=np.random.default_rng(428055)

# Remove ridge cells from the stone tilemap. Freestanding land and river rocks are outside these extents.
mountain=np.zeros((height,width),dtype=bool)
mountain[:384,:576]=True
mountain[:416,1440:]=True
mountain[1056:,1760:]=True
stone_rows=np.asarray(layout["layers"][5]["data"]).reshape(44,64)
slots=[]
for row,column in zip(*np.nonzero(stone_rows)):
    if mountain[row*32,column*32]:
        slots.append(dict(x=int(column),y=int(43-row)))
target.joinpath("RidgeTiles.json").write_text(json.dumps(dict(cells=slots)),encoding="utf-8")
freed=mountain & (rocks>39)
dry=(path<44) & (water<36) & (bridge<26) & ((rocks<65)|mountain)
plains_grass=0
for row in range(6,height-9,7):
    for column in range(5,width-9,7):
        x,y=column+int(rng.integers(-3,4)),row+int(rng.integers(-3,4))
        if not (freed[y,x] and dry[y,x]) or rng.random()>.21+.32*patches[y,x]:
            continue
        h=float(rng.uniform(4,11)+6*patches[y,x])
        stems.append(dict(x=x,y=y,height=round(h,2),lean=round(h*float(rng.uniform(-.30,.48)),2),
                          width=round(float(rng.uniform(.93,1.71)),2),shade=round(float(rng.random()),3),
                          gold=bool(h>9 and rng.random()<.08)))
        plains_grass+=1

flower_patches=[
    (472,662,43,18,-.30,3,58),(537,685,46,20,-.43,1,70),
    (612,728,30,23,.87,2,64),(585,771,45,19,-.25,4,62),
    (507,897,41,23,-.61,3,66),(653,894,50,21,-.57,1,78),
    (715,951,41,22,-.37,2,69),(791,896,45,19,-.57,4,65),
    (817,739,50,25,-.48,4,78),(891,699,43,25,-.44,3,65),
    (926,757,39,19,-.12,1,70),(1005,718,37,21,.72,2,69),
    (838,949,40,18,-.51,3,65),(726,757,26,14,-.10,1,45),
]
for y,side,kind,count in ((658,-1,2,51),(761,-1,1,52),(887,-1,4,57),
                         (926,-1,2,49),(955,1,3,65),(705,1,1,46),
                         (399,-1,3,58),(476,1,2,58),(1131,-1,1,49),(1265,1,4,39)):
    waterline=np.flatnonzero(water[y]>94)
    if waterline.size:
        x=int(waterline.min()-17 if side<0 else waterline.max()+18)
        direction=(waterline[0]-np.flatnonzero(water[y-11]>94)[0]) / 11
        flower_patches.append((x,y,35,11,math.atan2(1,direction),kind,count))

others=[]
for _ in range(130):
    y,x=int(rng.integers(52,height-28)),int(rng.integers(27,width-28))
    if dry[y,x] and ((patches[y,x]>.40) or (road_dist[y,x]<30 or river_dist[y,x]<31)) and not (440<x<1068 and 635<y<989):
        others.append((x,y,float(rng.uniform(23,54)),float(rng.uniform(12,27)),float(rng.uniform(-1.1,.65)),
                       int(rng.integers(1,5)),int(rng.integers(18,40))))
flower_patches+=others

# Thin scattered seedlings around compact, predominantly single-color cores.
reserved=np.zeros((height,width),dtype=bool)
for x,y,wide,deep,angle,kind,count in flower_patches:
    s,c=math.sin(angle),math.cos(angle)
    for _ in range(count):
        along,across=rng.normal(0,wide*.50),rng.normal(0,deep*.49)
        bx,by=round(x+along*c-across*s),round(y+along*s+across*c)
        if not (12<bx<width-12 and 28<by<height-12 and dry[by,bx]
                and road_dist[by,bx]>2 and river_dist[by,bx]>3 and bridge_dist[by,bx]>15):
            continue
        if reserved[by,bx]:
            continue
        reserved[by-1:by+2,bx-1:bx+2]=True
        variant=kind if rng.random()<.977 else int(rng.integers(1,5))
        low,high=((10,15),(14,22),(8.6,14),(9.5,16))[variant-1]
        h=float(rng.uniform(low,high))
        stems.append(dict(x=bx,y=by,height=round(h,2),lean=round(h*float(rng.uniform(-.33,.37)),2),
                          width=round(float(rng.uniform(1.02,1.50)),2),shade=round(float(rng.random()),3),
                          kind=variant,gold=False))

stems.sort(key=lambda stem:(stem["y"],stem["x"]))
target.joinpath("WindGrassPlacement.json").write_text(json.dumps(dict(stems=stems),separators=(",",":")),encoding="utf-8")
frame=[item for item in stems if 432<item["x"]<1072 and 630<item["y"]<989]
colors=[sum(item.get("kind",0)==kind for item in frame) for kind in range(1,5)]
assert 270<len(slots)<450 and min(colors)>65
print(f"{len(slots)} ridge cells to clear, {plains_grass} new blades across former ridges.")
print(f"{sum(s.get('kind',0)>0 for s in stems)} flowers; camera counts by palette {colors}.")