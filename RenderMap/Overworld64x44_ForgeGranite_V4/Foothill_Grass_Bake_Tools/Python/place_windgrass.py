"""Generate WindGrass placement JSON for a resized or repainted Tiled map."""
import argparse
import json
import math
from pathlib import Path

import numpy as np
from scipy.ndimage import distance_transform_edt, zoom

from tiled_masks import load_layout


def bake(map_file, config_file, seed):
    path,water,bridge,rocks=load_layout(map_file)
    height,width=path.shape
    config=json.loads(config_file.read_text(encoding="utf-8-sig")) if config_file else {}
    rng=np.random.default_rng(seed)
    dry=(path<44)&(water<36)&(bridge<26)&(rocks<65)
    road_dist=distance_transform_edt(path<55) if (path>=55).any() else np.full(path.shape,np.inf)
    river_dist=distance_transform_edt(water<55) if (water>=55).any() else np.full(path.shape,np.inf)
    bridge_dist=distance_transform_edt(bridge<55) if (bridge>=55).any() else np.full(path.shape,np.inf)

    def noise(dx,dy):
        a=rng.random((math.ceil(height/dy)+1,math.ceil(width/dx)+1),dtype=np.float32)
        return zoom(a,(dy,dx),order=3)[:height,:width].clip(0,1)

    patches=.62*noise(103,73)+.28*noise(44,31)+.10*noise(23,63)
    shore_patch=.65*noise(82,76)+.35*noise(34,40)
    grass_stands=np.zeros_like(patches)
    rows,columns=np.indices((height,width),dtype=np.float32)
    for x,y,sx,sy in config.get("grass_stands",[]):
        if sx<=0 or sy<=0:
            raise ValueError("Grass stand radii must be positive.")
        profile=np.exp(-1.62*(((columns-x)/sx)**2+((rows-y)/sy)**2))
        np.maximum(grass_stands,profile,out=grass_stands)

    stems=[]
    for y in range(7,height-10,7):
        for x in range(7,width-10,7):
            tx,ty=x+int(rng.integers(-3,4)),y+int(rng.integers(-3,4))
            if not dry[ty,tx] or bridge_dist[ty,tx]<10:
                continue
            shore=max(0.,1.-abs(river_dist[ty,tx]-15)/26)*shore_patch[ty,tx]
            verge=max(0.,1.-abs(road_dist[ty,tx]-11)/20)
            field=max(0.,(patches[ty,tx]-.32)/.56)
            local=grass_stands[ty,tx]
            if rng.random()>.06+.56*field**1.4+shore*.27+verge*.12+.26*local:
                continue
            count=1+int(rng.random()<(.17+.18*field))
            for _ in range(count):
                bx,by=tx+int(rng.integers(-3,4)),ty+int(rng.integers(-2,3))
                if not dry[by,bx] or bridge_dist[by,bx]<9:
                    continue
                h=float(rng.uniform(5.2,11.4)+5.9*field+7*shore+7.1*local)
                stems.append(stem(rng,bx,by,h,0,h>10.5 and local>.55 and rng.random()<.29))
    occupied=np.zeros_like(dry)
    for x,y,sx,sy,angle,kind,count in config.get("flower_patches",[]):
        if kind not in (1,2,3,4) or not isinstance(count,int) or count<0 or sx<=0 or sy<=0:
            raise ValueError("A flower patch needs positive radii, kind 1–4 and a nonnegative integer count.")
        c,s=math.cos(angle),math.sin(angle)
        for _ in range(count):
            along,across=rng.normal(0,sx*.5),rng.normal(0,sy*.49)
            bx,by=round(x+along*c-across*s),round(y+along*s+across*c)
            if not (2<=bx<width-2 and 2<=by<height-2 and dry[by,bx] and not occupied[by,bx]
                    and road_dist[by,bx]>2 and river_dist[by,bx]>3 and bridge_dist[by,bx]>15):
                continue
            occupied[by-1:by+2,bx-1:bx+2]=True
            lo,hi=((10,15),(14,22),(8.6,14),(9.5,16))[kind-1]
            stems.append(stem(rng,bx,by,float(rng.uniform(lo,hi)),kind,False))
    stems.sort(key=lambda item:(item["y"],item["x"]))
    return dict(widthPx=width,heightPx=height,stems=stems)


def stem(rng,x,y,height,kind,gold):
    return dict(x=x,y=y,height=round(height,2),lean=round(height*float(rng.uniform(-.33,.50)),2),
                width=round(float(rng.uniform(.93,1.82)),2),shade=round(float(rng.random()),3),kind=kind,gold=bool(gold))


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--map",type=Path,required=True)
    parser.add_argument("--out",type=Path,required=True)
    parser.add_argument("--patches",type=Path)
    parser.add_argument("--seed",type=int,default=652044)
    args=parser.parse_args()
    result=bake(args.map,args.patches,args.seed)
    args.out.parent.mkdir(parents=True,exist_ok=True)
    payload=json.dumps(result,separators=(",",":"))
    with args.out.open("x",encoding="utf-8") as f:
        f.write(payload)
    print(f"{len(result['stems']):,} stems at {result['widthPx']}×{result['heightPx']} pixels.")


if __name__=="__main__":
    main()
