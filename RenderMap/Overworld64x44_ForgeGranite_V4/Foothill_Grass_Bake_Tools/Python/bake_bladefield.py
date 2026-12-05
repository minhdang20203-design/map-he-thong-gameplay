"""Bake the original painterly grass brush into 32-PPU PNG chunks."""

import argparse
from pathlib import Path
import json
import math
import random

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import distance_transform_edt, zoom

from tiled_masks import load_layout

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--map",type=Path,required=True)
    parser.add_argument("--out",type=Path,required=True)
    parser.add_argument("--seed",type=int,default=92244)
    args=parser.parse_args()
    output=args.out
    output.mkdir(parents=True,exist_ok=True)
    if any(output.glob("BladeField_*.png")) or (output/"Chunks.json").exists() or (output/"MeadowVariations.png").exists():
        parser.error("Choose a new output folder to keep the previous bake intact.")
    rng=np.random.default_rng(args.seed)
    stroke_rng=random.Random(59985 if args.seed==92244 else args.seed)
    res=2
    def noise(spacing_x, spacing_y):
        small = rng.random((math.ceil(height / spacing_y) + 1, math.ceil(width / spacing_x) + 1), dtype=np.float32)
        return zoom(small, (spacing_y, spacing_x), order=3)[:height,:width].clip(0, 1)

    def pigment(rgb, mix):
        return tuple(round(component * mix) for component in rgb)

    path, water, bridge, rocks = load_layout(args.map)
    height,width = path.shape
    dry = (path < 35) & (water < 35) & (bridge < 25) & (rocks < 60)
    def distance_from(layer):
        if (layer >= 75).any():
            return distance_transform_edt(layer < 75).astype(np.float32)
        return np.full(layer.shape,max(width,height)+64,dtype=np.float32)

    distance_path = distance_from(path)
    distance_water = distance_from(water)
    distance_deck = distance_from(bridge)
    water_y, water_x = np.gradient(distance_water)
    path_y, path_x = np.gradient(distance_path)
    bands = noise(122,35)*.58 + noise(42,18)*.24 + noise(217,102)*.18
    density = np.clip((bands-.30)/.37, 0, 1)
    shore = np.clip((28-distance_water)/25, 0, 1)
    verge = np.clip((21-distance_path)/18, 0, 1)
    wet_grass = shore * (distance_deck > 13)
    eligible = dry & (distance_deck > 5)
    flowers = noise(60,54)*.64 + noise(30,36)*.36
    tall = rng.random((height,width), dtype=np.float32) < (.003 + .085*density**2 + .05*wet_grass + .028*verge)
    fine = rng.random((height,width), dtype=np.float32) < (.062 + .128*density + .04*verge)
    ys, xs = np.nonzero(eligible & (tall | fine))
    canvas = Image.new("RGBA", (width*res, height*res))
    pen = ImageDraw.Draw(canvas)
    # Dark green roots and slightly olive tips share the meadow's existing diffuse palette.
    blade_colors = (
        ((42,66,41), (72,100,55)),
        ((52,80,46), (94,120,62)),
        ((65,89,49), (112,129,66)),
        ((58,85,47), (119,130,69)),
        ((49,77,49), (85,113,61)),
        ((48,79,49), (126,137,72)),
    )
    flower_colors = ((222,216,155), (207,208,155), (235,228,180), (183,193,151))
    purple = ((122,135,160), (164,164,184), (133,147,177))

    for yy, xx in zip(ys, xs):
        y,x = int(yy), int(xx)
        high = tall[y,x]
        local_density = float(density[y,x])
        at_water, at_path = float(wet_grass[y,x]), float(verge[y,x])
        h = (stroke_rng.uniform(4,13) + 4.9*at_water + 1.65*at_path + 3.0*local_density
             if high else stroke_rng.uniform(2.0,5.3) + 1.2*local_density)
        if at_water > .15:
            bend_x = -float(water_x[y,x]) * h * .27
            bend_y = -float(water_y[y,x]) * h * .19
        else:
            bend_x = -float(path_x[y,x]) * h * .19 * at_path
            bend_y = -float(path_y[y,x]) * h * .16 * at_path
        lean = h*(.44 + .18*math.sin(x*.009+y*.007)) + stroke_rng.uniform(-2.1,2.0) + bend_x
        color_a, color_b = blade_colors[stroke_rng.randrange(6)]
        x0 = x*res + stroke_rng.randrange(2)
        y0 = y*res + stroke_rng.randrange(2)
        h = (h-bend_y)*res
        dx = lean*res
        b1 = (round(x0+dx*.16),round(y0-h*.43))
        b2 = (round(x0+dx*.51),round(y0-h*.79))
        b3 = (round(x0+dx),round(y0-h))
        root_alpha = (104 + int(local_density*43)) if high else 86
        tip_alpha = (169 + int(local_density*34)) if high else 93
        pen.line(((x0,y0),b1), fill=color_a+(root_alpha,), width=2)
        pen.line((b1,b2), fill=color_b+(tip_alpha-27,), width=2 if high else 1)
        pen.line((b2,b3), fill=color_b+(tip_alpha,), width=1)
        flower = float(flowers[y,x])
        if high and stroke_rng.random()<.14 and .34<flower<.58 and local_density > .56:
            # Several tiny grains around one straw. Leave gaps between the groups.
            gold = pigment((171,140,63),stroke_rng.uniform(.86,1.11))
            tail = (b3[0]+2,b3[1]-4)
            pen.line((b3,tail),fill=gold+(187,),width=2)
            pen.point((tail[0]-1,tail[1]-1),fill=(193,169,91,188))
        if not high or flower<.68:
            continue
        choose = stroke_rng.random()
        if choose < .065:
            white = flower_colors[stroke_rng.randrange(4)]
            px,py = b3
            pen.ellipse((px-2,py-1,px+2,py+1),fill=white+(207,))
            pen.ellipse((px-1,py-2,px+1,py+2),fill=white+(218,))
            pen.point((px,py),fill=(185,154,63,215))
        elif flower>.76 and choose<.16:
            for part in range(3):
                px,py = b3[0] + part%2, b3[1] - part*2
                pen.ellipse((px-1,py-1,px+1,py+1),fill=purple[part]+(205,))

    # Keep the 1:1 rendering at 32 PPU while feathering the thinnest strands.
    overlay = canvas.resize((width,height), Image.Resampling.LANCZOS)
    alpha = overlay.getchannel("A").point(lambda value:value if value >= 10 else 0)
    overlay.putalpha(alpha)
    del canvas
    chunks = []
    for top in range(0,height,512):
        for left in range(0,width,512):
            name = f"BladeField_{left//512}_{top//512}.png"
            tile = overlay.crop((left,top,min(left+512,width),min(top+512,height)))
            tile.save(output / name)
            chunks.append(dict(file=name,left=left,top=top,width=tile.width,height=tile.height))
    ground = np.empty((height,width,3), dtype=np.uint8)
    ground[:,:,0] = np.rint(density*255).astype(np.uint8)
    ground[:,:,1] = np.rint(np.maximum(.70*verge,wet_grass)*255).astype(np.uint8)
    ground[:,:,2] = np.rint(noise(173,94)*255).astype(np.uint8)
    Image.fromarray(ground).resize((width//2,height//2),Image.Resampling.BILINEAR).save(output/"MeadowVariations.png")
    (output/"Chunks.json").write_text(json.dumps(dict(chunks=chunks)),encoding="utf-8")

    print(f"Baked {len(xs):,} painted stems into {len(chunks)} sprite chunks.")


if __name__=="__main__":
    main()
