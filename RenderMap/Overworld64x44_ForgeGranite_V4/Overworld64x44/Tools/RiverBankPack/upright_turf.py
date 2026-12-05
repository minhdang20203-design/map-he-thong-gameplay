"""Attach upright cutouts from the approved grass to each rock shoulder."""
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, maximum_filter

import approved_clusters as pack

# Coordinates within Pilot_Turf.png. Every swatch retains its source pixel
# size, color and upward blade direction. Mirroring reverses the bank only.
SWATCHES = (
    ((795, 864, 831, 890), (814, 883)),
    ((823, 858, 857, 887), (841, 879)),
    ((844, 855, 878, 883), (862, 875)),
    ((773, 878, 804, 901), (788, 891)),
    ((756, 888, 781, 909), (768, 899)),
)
PICKS = {
    "rib": (2, 0), "step": (1, 3), "ledge": (1, 0), "knuckles": (0, 3),
    "toe": (4, 3), "shoulder": (0, 2), "sliver": (2, 4), "bulwark": (1, 0),
}

def apply(face, previous_turf, coasts, reaches, blend_for_reach):
    width, height = face.size
    field = np.asarray(face)[:,:,3]
    # Sample actual rock pixels down-screen from the blade tips. The mask
    # fades behind the lip, where the painted meadow and wind already render.
    shoulders = maximum_filter(field, size=(3,3))
    shifted = np.concatenate((shoulders[3:], np.zeros((3,width), dtype=shoulders.dtype)))
    distance = distance_transform_edt(shifted < 105)
    supported = 1 - pack.smooth((distance - 1) / 7)
    source = pack.rgba("Pilot_Turf")
    path = pack.rgba("Paths")[:,:,3]
    bridge = pack.rgba("Bridges")[:,:,3]
    road_clear = 1 - np.maximum(path,bridge)/255
    out = Image.new("RGBA", (width,height))
    seen = set()

    for side, start, end, items in reaches:
        sign = 1 if side == "West" else -1
        flip = np.diag((sign,1))
        boundary=coasts[side]
        for name, y, protrusion, _ in items:
            if (side,y) in seen:
                continue
            seen.add((side,y))
            index=int(np.clip(y,0,height-1))
            distance_from_land = (-.5 if side=="West" else -2) + np.clip(protrusion,0,8)*.36
            turn_x = float(boundary[index]) + sign*distance_from_land
            rect,pivot = SWATCHES[PICKS[name][(y//9)%2]]
            def shoulder(points):
                row,col=points[:,:,1].astype(int),points[:,:,0].astype(int)
                yy,delta=pack.get_delta(points,boundary,side)
                width_out=8 if side=="West" else 5
                coverage=pack.smooth((delta+9)/6)*pack.smooth((width_out-delta)/5)
                return coverage * supported[row,col] * road_clear[row,col] * blend_for_reach(yy,side,start,end)
            pack.stamp(out,source,rect,pivot,(turn_x,y-3),flip,shoulder,5)

    # Use the existing tile grid references. At the outermost edge where a
    # broad halo once spread into an adjacent tile, that sprite stays clear.
    old = np.asarray(previous_turf)[:,:,3]
    keep=set()
    for row in range(height//32):
        for col in range(width//32):
            if old[row*32:(row+1)*32,col*32:(col+1)*32].any():
                keep.add((col,row))
    mask=np.zeros((height,width), dtype=bool)
    for col,row in keep:
        mask[row*32:(row+1)*32,col*32:(col+1)*32]=True
    result=np.asarray(out).copy()
    result[~mask]=0
    return Image.fromarray(result),keep
