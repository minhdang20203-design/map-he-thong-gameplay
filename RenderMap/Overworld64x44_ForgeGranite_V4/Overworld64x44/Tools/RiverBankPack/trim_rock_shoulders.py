"""Place individual faces and overhangs cut from the approved south-bridge ledge."""
import numpy as np
from PIL import Image
from scipy.ndimage import maximum_filter

import approved_clusters as pack

# These rectangles keep a real broad face, a corner, or a split pair of rocks
# intact. Their tuft and stone sprites use the same pivot, scale, and rotation.
SHOULDERS = {
    "shelf": ((804, 862, 858, 901), (830, 883)),
    "pocket": ((772, 876, 817, 911), (797, 894)),
    "corner": ((838, 856, 879, 896), (859, 878)),
    "rib": ((859, 844, 893, 883), (879, 866)),
    "short": ((779, 879, 808, 907), (796, 896)),
}

# The long face goes on a few outward shoulders. The opposite bank is staggered.
# Coordinates are from the map's top row, with offsets measured toward the river.
# A negative offset recesses a cluster into the meadow.
PLACEMENTS = {
    "West": [
        ("short", 38, 2, 16, False),
        ("corner", 89, 1, 18, True),
        ("shelf", 141, 0, 26, True),
        ("rib", 160, 1, 8, True),
        ("pocket", 206, 2, 22, True),
        ("short", 242, -1, 24, True),
        ("shelf", 274, 1, 30, True),
        ("corner", 298, 2, 14, True),
        ("pocket", 332, 2, 22, True),
        ("shelf", 365, 0, 28, True),
        ("corner", 447, 0, 14, False),
        ("shelf", 484, 1, 18, True),
        ("pocket", 528, 1, 7, False),
        ("corner", 581, 3, -18, False),
        ("shelf", 621, 1, -24, False),
        ("rib", 643, 1, -15, False),
        ("shelf", 693, 0, -17, False),
        ("pocket", 722, 0, -23, False),
        ("corner", 764, 0, -12, False),
        ("short", 943, 1, -6, True),
        ("shelf", 979, 0, -15, False),
        ("pocket", 1031, 1, 10, False),
        ("corner", 1069, 3, 24, True),
        ("shelf", 1132, 0, 19, True),
        ("short", 1150, 2, 12, True),
        ("shelf", 1212, 1, 16, True),
        ("pocket", 1251, 2, 28, True),
        ("corner", 1294, 1, 20, True),
        ("shelf", 1352, 0, 12, True),
        ("short", 1389, 1, -9, False),
    ],
    "East": [
        ("pocket", 18, 2, -12, True),
        ("corner", 56, 2, 14, True),
        ("short", 118, -1, 6, True),
        ("shelf", 179, 1, 20, True),
        ("rib", 196, 2, 9, True),
        ("pocket", 229, 0, 16, True),
        ("corner", 285, 2, 24, True),
        ("shelf", 321, 0, 30, True),
        ("short", 356, 0, 21, True),
        ("pocket", 461, 0, 20, True),
        ("shelf", 516, 1, 16, True),
        ("corner", 558, 1, -3, True),
        ("short", 599, 0, -18, False),
        ("pocket", 654, 1, -23, False),
        ("rib", 685, 2, -15, False),
        ("shelf", 722, 1, -28, False),
        ("short", 756, -1, -26, False),
        ("pocket", 881, 0, -13, False),
        ("shelf", 931, 1, -7, False),
        ("corner", 969, 0, 9, True),
        ("short", 1021, 1, 4, True),
        ("shelf", 1072, 0, 14, True),
        ("pocket", 1111, 1, 10, True),
        ("corner", 1167, 2, 14, True),
        ("shelf", 1221, 1, 23, True),
        ("rib", 1244, 0, 13, True),
        ("pocket", 1289, 2, 17, True),
        ("corner", 1343, 1, 8, True),
        ("shelf", 1383, 0, 3, True),
    ],
}

def finish(rock, turf, coasts, road, bridge):
    h,w=rock.shape[:2]
    rock_image=Image.fromarray(rock)
    detail=Image.new("RGBA",(w,h))
    height=np.zeros((h,w),dtype=np.float32)
    source_rock=pack.rgba("Pilot_Cliff")
    source_turf=pack.rgba("Pilot_Turf")
    dry_road=1-np.maximum(road,bridge)
    for side, entries in PLACEMENTS.items():
        coast=coasts[side]
        sign=1 if side=="West" else -1
        for name,y,offset,degrees,mirror in entries:
            rect,pivot=SHOULDERS[name]
            dominant=name=="shelf"
            # Keep the broad standing stone on the dry shoulder. Its
            # visible height comes from the cut cap, not from pushing its
            # toe farther out into the channel.
            seat=offset-(2.25 if dominant else 0)
            placement=(float(coast[y])+sign*seat,y)
            flip=np.diag((-1 if mirror else 1,1))
            turn=pack.turn(degrees)@flip
            def pilot_clear(yy):
                if side=="East":
                    return 1.
                return 1-pack.smooth((yy-825)/7)*pack.smooth((934-yy)/6)
            def support(points):
                r,c=points[:,:,1].astype(int),points[:,:,0].astype(int)
                yy,d=pack.get_delta(points,coast,side)
                return (pack.smooth((d+21)/8)
                        *pack.smooth(((22 if side=="West" else 19)-d)/8)
                        *dry_road[r,c]*pilot_clear(yy))
            pack.stamp(rock_image,source_rock,rect,pivot,placement,turn,support,6)
            # Keep the grass joined to its own shoulder. Its broad painted root
            # is retained over the cap only where this particular cluster holds it.
            r=(rect[0]-1,rect[1]-4,rect[2]+1,rect[3]+1)
            def trim(points):
                r,c=points[:,:,1].astype(int),points[:,:,0].astype(int)
                yy,d=pack.get_delta(points,coast,side)
                return (pack.smooth((d+10)/8)
                        *pack.smooth(((12 if side=="West" else 9)-d)/6)
                        *dry_road[r,c]*pilot_clear(yy))
            pack.stamp(detail,source_turf,r,pivot,placement,turn,trim,7)

            if dominant or name=="corner":
                yy=np.arange(max(0,y-25),min(h,y+26))
                for row in yy:
                    x0=max(0,int(coast[row])-28)
                    x1=min(w,int(coast[row])+29)
                    reach=22 if dominant else 15
                    falloff=pack.smooth((reach-abs(row-y))/(11 if dominant else 9))
                    falloff*=pilot_clear(row)
                    rise=8.75 if dominant else 4.65
                    height[row,x0:x1]=np.maximum(height[row,x0:x1],rise*falloff)
    # Keep only tuft pixels supported by a current face, extended two pixels
    # up-screen so a cut tip can cross the top of the rock.
    faces=np.asarray(rock_image)[:,:,3]
    support=maximum_filter(faces,size=(7,7))
    new_tuft=np.asarray(detail).copy()
    new_tuft[:,:,3]=np.rint(new_tuft[:,:,3]*pack.smooth(support/180)*.94).astype(np.uint8)
    accents=Image.fromarray(turf)
    accents.alpha_composite(Image.fromarray(new_tuft))
    return np.asarray(rock_image),np.asarray(accents).copy(),height
