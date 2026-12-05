"""Bake H1 coverage from the original shoreline without stretching grass sprites."""
from pathlib import Path
import argparse

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter1d, maximum_filter, median_filter

import approved_clusters as pack
from trim_rock_shoulders import finish as trim_rock_shoulders

W, H = pack.W, pack.H
X0, X1 = 704, 1408

def raster(group, layer):
    result = Image.new("RGBA", (W, H))
    for path in (group/layer).glob("*.png"):
        x, y = map(int, path.stem.rsplit("_", 2)[1:])
        result.paste(Image.open(path).convert("RGBA"), (x*32, H-(y+1)*32))
    return np.asarray(result)

def bake(group, output):
    y,x=np.mgrid[:H,:W]
    water=pack.rgba("02_PilotWater")
    rocks=raster(group,"Face")
    details=raster(group,"Turf").copy()
    width=np.zeros((H,W),dtype=float)
    detail_support=np.zeros_like(width)
    bridge=maximum_filter(pack.rgba("Bridges")[:,:,3],size=3)/255
    road=pack.rgba("Paths")[:,:,3]/255
    blocked_road=pack.smooth((road-.10)/.75)
    corridors=(1-bridge)*(1-blocked_road)
    coasts={side:pack.coast(water,side) for side in ("West","East")}
    rocks,details,relief=trim_rock_shoulders(rocks,details,coasts,blocked_road,bridge)
    rock=rocks[:,:,3]
    for side in ("West","East"):
        coast=coasts[side]
        sign=1 if side=="West" else -1
        d=(x+.5-coast[:,None])*sign
        # Let rock shoulders guide the few pixels of overhang. The original
        # water edge is the reference where an individual face tapers out.
        toe=np.max(np.where((rock>102)&(d>-18)&(d<26),d,-12),axis=1)
        toe=gaussian_filter1d(median_filter(toe,size=5),1.3)
        grain=.8*np.sin((np.arange(H)+13*sign)*.42)+.45*np.sin((np.arange(H)+3)*1.21)
        lip=np.minimum(np.clip(toe-6,-2.2,4.5)+grain,toe-2)
        lip=np.maximum(lip,-3.7)[:,None]
        # Recess the top of a broad shelf to let its vertical plane show.
        # The ground stays connected behind every individually cut shoulder.
        lip=lip-relief
        profile=pack.smooth((d+23)/9)*pack.smooth((lip-d+.75)/1.65)
        if side=="West":
            # Keep the original painted pilot immediately below the south deck.
            approved=pack.smooth((y-828)/12)*pack.smooth((926-y)/10)
            profile*=1-approved
        width=np.maximum(width,profile)
        new_detail=pack.smooth((d-lip+7.0)/4.5)*pack.smooth((lip+9.0-d)/4.2)
        if side=="West":
            old_detail=pack.smooth((d-lip+5.5)/4.5)*pack.smooth((lip+6.5-d)/4.0)
            new_detail=(1-approved)*new_detail+approved*old_detail
        detail_support=np.maximum(detail_support,new_detail)
    width*=corridors
    mask=np.rint(width*255).astype(np.uint8)
    # Trim upright blade accents to the last few pixels of the cap, leaving
    # coverage to the meadow material underneath.
    details[:,:,3]=np.rint(details[:,:,3]*detail_support*corridors).astype(np.uint8)
    details[details[:,:,3]==0]=0
    output.mkdir(parents=True,exist_ok=True)
    assert mask[:,:X0].max()==0 and mask[:,X1:].max()==0
    Image.fromarray(mask[:,X0:X1]).save(output/"H1_CanopyMask.png")
    for name,art in (("Face",rocks),("Turf",details)):
        target=output/name
        target.mkdir(exist_ok=True)
        old={f.name for f in (group/name).glob("*.png")}
        for j in range(H//32):
            for i in range(W//32):
                filename=f"{name}_{i}_{H//32-j-1}.png"
                tile=art[j*32:(j+1)*32,i*32:(i+1)*32]
                if filename in old or tile[:,:,3].any():
                    Image.fromarray(tile).save(target/filename)
    for side in ("West","East"):
        coast=coasts[side]
        sign=1 if side=="West" else -1
        col=np.rint(coast-sign*15).astype(int)
        keep=np.ones(H,dtype=bool)
        keep[372:441]=False
        keep[793:858]=False
        if side=="West":
            keep[828:930]=False
        covered=np.count_nonzero(mask[np.arange(H)[keep],col[keep]]>128)
        total=int(np.count_nonzero(keep))
        print(f"{side} continuous H1 cross-sections: {covered}/{total}")
        assert covered==total

if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bank_tiles",type=Path)
    parser.add_argument("output",type=Path)
    args=parser.parse_args()
    bake(args.bank_tiles,args.output)
