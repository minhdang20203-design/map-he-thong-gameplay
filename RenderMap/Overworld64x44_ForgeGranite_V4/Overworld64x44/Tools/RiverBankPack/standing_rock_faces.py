"""Author separate standing rock groups against the original river's wet edge.

Uses the approved pilot's stone pigment. Coordinates are source pixels at 32 PPU.
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import distance_transform_edt, gaussian_filter1d, maximum_filter

import approved_clusters as pilot

W, H = pilot.W, pilot.H

# Local outlines and their discontinuous shoulder ridges. The second coordinate
# is depth measured back into land. Each group has a squat, split or peaked face.
SHAPES = {
    "ledge": (
        [(-1,.42),(-.88,.12),(-.65,.06),(-.33,.13),(-.18,.04),(.38,0),(.74,.13),(.94,.34),
         (.93,.57),(.74,.82),(.34,1),(-.12,.92),(-.49,.98),(-.84,.79)],
        [(-.94,.54),(-.59,.62),(-.18,.58),(.23,.67),(.56,.56),(.91,.50)]),
    "step": (
        [(-1,.48),(-.82,.18),(-.54,.08),(-.31,.10),(-.10,.02),(.16,0),(.51,.16),(.81,.11),
         (1,.45),(.77,.76),(.41,.79),(.15,1),(-.25,.94),(-.53,.80),(-.85,.71)],
        [(-.94,.52),(-.56,.56),(-.11,.49),(.14,.69),(.43,.63),(.92,.52)]),
    "rib": (
        [(-1,.38),(-.73,.11),(-.47,.04),(.09,.12),(.30,0),(.68,.15),(.92,.39),
         (1,.58),(.65,.76),(.39,.86),(.19,1),(-.19,.87),(-.51,.76),(-.81,.70)],
        [(-.93,.48),(-.52,.51),(-.22,.57),(.15,.69),(.47,.46),(.92,.44)]),
    "pocket": (
        [(-1,.51),(-.87,.21),(-.65,.10),(-.45,.02),(-.12,.16),(.09,.14),(.39,.06),(.71,.02),
         (.90,.23),(1,.50),(.82,.74),(.55,.87),(.25,.75),(-.05,1),(-.34,.91),(-.68,.72)],
        [(-.93,.50),(-.60,.55),(-.30,.61),(.02,.46),(.29,.60),(.61,.62),(.92,.51)]),
    "chip": (
        [(-1,.43),(-.75,.16),(-.31,.07),(.29,.06),(.64,.16),(1,.41),
         (.83,.69),(.44,.85),(.13,1),(-.34,.86),(-.78,.70)],
        [(-.94,.45),(-.5,.57),(.05,.63),(.43,.61),(.90,.49)]),
}

# Authored rhythms by section. Each entry picks the center of a separate
# rock group, then the group outline, length and standing height in pixels.
WEST = (
    (7,"rib",31,11),(31,"chip",26,7),(59,"step",41,13),(86,"pocket",27,9),
    (116,"ledge",47,14),(145,"rib",29,9),(170,"step",39,12),(197,"chip",26,7),
    (224,"pocket",40,11),(252,"rib",37,10),(282,"ledge",47,15),(307,"chip",24,7),
    (328,"pocket",33,11),(357,"step",44,14),(385,"rib",35,9),(412,"chip",25,8),
    (439,"pocket",43,11),(468,"ledge",45,14),(494,"chip",28,8),(519,"rib",40,12),
    (550,"step",38,13),(573,"chip",26,7),(593,"ledge",41,14),(619,"pocket",44,10),
    (649,"rib",41,12),(676,"step",39,13),(702,"ledge",45,15),(730,"chip",35,8),
    (755,"pocket",43,12),(781,"rib",37,10),(810,"step",38,12),
    (947,"pocket",28,10),(962,"ledge",36,14),(989,"step",40,12),(1011,"chip",30,7),
    (1031,"rib",37,12),(1054,"ledge",46,16),(1079,"chip",25,8),(1102,"pocket",38,12),
    (1128,"step",36,14),(1155,"rib",40,11),(1182,"ledge",43,15),(1203,"chip",21,7),
    (1225,"step",39,13),(1252,"pocket",41,10),(1274,"chip",25,7),
    (1302,"ledge",44,16),(1324,"rib",30,9),(1352,"step",46,14),(1375,"pocket",35,11),
    (1399,"rib",39,11),
)
EAST = (
    (7,"chip",22,7),(28,"pocket",40,11),(56,"rib",39,12),(84,"ledge",48,15),
    (110,"step",32,11),(135,"chip",30,8),(159,"ledge",41,15),(188,"step",43,12),
    (216,"pocket",36,11),(242,"rib",37,12),(269,"chip",30,8),(293,"ledge",44,15),
    (319,"step",37,14),(345,"chip",31,7),(366,"rib",42,12),(395,"pocket",45,10),
    (421,"chip",29,8),(448,"ledge",42,15),(473,"rib",34,10),(502,"step",43,13),
    (526,"chip",29,7),(550,"pocket",39,11),(575,"ledge",46,14),(602,"rib",30,10),
    (625,"step",37,12),(651,"chip",31,7),(678,"ledge",41,15),(700,"pocket",36,12),
    (720,"rib",36,10),(748,"step",46,13),(776,"chip",30,8),(802,"pocket",43,11),
    (834,"rib",43,11),(859,"step",36,12),(881,"chip",31,7),(906,"ledge",42,15),
    (935,"pocket",43,11),(962,"rib",35,10),(985,"step",38,13),(1010,"chip",32,7),
    (1033,"ledge",44,15),(1059,"rib",36,12),(1083,"pocket",37,11),(1107,"step",40,13),
    (1133,"chip",29,8),(1159,"ledge",44,14),(1185,"rib",32,10),(1206,"pocket",38,11),
    (1234,"step",47,13),(1256,"chip",25,8),(1280,"ledge",46,16),(1308,"rib",34,10),
    (1336,"pocket",45,13),(1364,"step",40,12),(1388,"chip",30,8),(1410,"ledge",40,14),
)

def rock_pigment():
    source = pilot.rgba("Pilot_Cliff")[834:924,741:904]
    _, nearest = distance_transform_edt(source[:,:,3]<200, return_indices=True)
    return source[tuple(nearest)][:,:,:3].astype(np.float32)


def silhouette(u, v, outline):
    # Point in an individually shaped piece. Evaluate at sprite pixel centers.
    inside = np.zeros(u.shape, dtype=bool)
    x0, y0 = outline[-1]
    for x1,y1 in outline:
        if y0 != y1:
            inside ^= ((v>y0) != (v>y1)) & (u < (x1-x0)*(v-y0)/(y1-y0)+x0)
        x0,y0=x1,y1
    return inside


def compose_rock(canvas, x0, y0, px, py, along, depth, center, kind,
                 length, height, setback, rng, pigment, dry, side, muted=False):
    if px.shape[0] == 0 or px.shape[1] == 0:
        return
    # Off-center chips break the contour while the exact water mask clips toes.
    lean = rng.uniform(-.21,.21)
    grain = np.sin(px*1.81+py*1.63)*np.cos(py*.83-px*.73)
    u=(along-center)/(length/2)-(depth/max(height,1)-.45)*lean
    v=(depth-setback)/height
    u+=grain*.021
    v+=grain*.027+np.sin(along*.41+center)*.024
    points,ridge=SHAPES[kind]
    if not muted and rng.random()<.51:
        u=-u
    face= silhouette(u,v,points)
    rx,ry=np.asarray(ridge).T
    crest=np.interp(u,rx,ry)
    cap=pilot.smooth((v-crest+.055)/.16)
    underslope=pilot.smooth((v-.04)/.46)
    tex_x,tex_y = [(92,51),(109,40),(124,27),(62,58),(41,65),(25,71)][rng.integers(0,6)]
    material=pigment[(np.floor(-v*13)+tex_y+6).astype(int).clip(0,pigment.shape[0]-1),
                     (np.floor(u*12)+tex_x).astype(int).clip(0,pigment.shape[1]-1)]
    iron=rng.uniform(.84,1.14)
    skew=rng.uniform(-.30,.25)
    split=.11+skew-.32*v+.095*np.sin(v*8+center)
    split_dist=abs(u-split)
    fissure=(1-pilot.smooth((split_dist-.026)/.074))*pilot.smooth((.91-v)/.27)
    if kind in ("ledge","pocket","step"):
        fissure=np.maximum(fissure,
            (1-pilot.smooth((abs(u+.51-.22*v)-.026)/.056))*pilot.smooth((.77-v)/.24)*.81)
    left=pilot.smooth((split-u+.06)/.17)
    face_light=(.31+.58*underslope)*(1-.63*fissure)
    face_light *= .77+.26*left
    ridge_edge=(1-pilot.smooth(abs(v-crest-.075)/.19))*pilot.smooth((.81-abs(u))/.31)
    ridge_edge*=.63+.37*np.cos(u*4.1+skew)
    top_fade=pilot.smooth((1.03-v)/.15)
    colors=np.array([97.,91.,59.])[None,None,:]*iron+(material-np.array([76,70,45]))*.83
    colors=colors*face_light[:,:,None]+np.array([26.,20.,9.])*cap[:,:,None]
    colors+=ridge_edge[:,:,None]*np.array([57.,42.,19.])*(.73 if side=="East" else 1.)
    moss=pilot.smooth((np.sin(u*7+v*4+center)+.56*np.sin(u*12+center*.19)-.33)/.94)
    colors+=cap[:,:,None]*moss[:,:,None]*np.array([-13,0,-10])
    colors+=(1-underslope)[:,:,None]*np.array([-4,8,10])
    colors+=grain[:,:,None]*4.2
    if muted:
        colors*=.79
    alpha=face*dry*(.78+.22*top_fade)
    tile=np.zeros((*face.shape,4),dtype=np.uint8)
    tile[:,:,:3]=np.round(np.clip(colors,0,255)).astype(np.uint8)
    tile[:,:,3]=np.rint(alpha*255).astype(np.uint8)
    tile[tile[:,:,3]==0]=0
    canvas.alpha_composite(Image.fromarray(tile),(x0,y0))


# Whole small shoulders clipped from the approved ledge. Each inset keeps
# native lit facets, cracks and moss together rather than filtering a strip.
NATURAL_STONES = {
    "ledge": ((811,873,853,897),(833,886),(-.98,.20)),
    "step": ((784,879,815,902),(801,891),(-.94,.35)),
    "rib": ((847,870,879,895),(865,880),(-.79,.61)),
    "pocket": ((766,885,795,910),(782,897),(-.92,.39)),
}


def inset_stone(canvas, source, wet, road, deck, emergent, path, slope,
                row, kind, height, side, rng):
    rect,pivot,tangent=NATURAL_STONES[kind]
    mirror=np.diag((-side,1))
    direction=np.array((slope[row],1.))
    degrees=pilot.angle(direction)-pilot.angle(mirror@tangent)
    scale=rng.uniform(.67,.86)
    transform=(pilot.turn(degrees+rng.uniform(-10,10))@mirror)/scale
    normal=np.array((side,-side*slope[row]))/max(1.,np.hypot(1,slope[row]))
    target=np.array((path[row],row)) + normal*height*rng.uniform(.41,.53)

    def support(points):
        x,y=points[:,:,0],points[:,:,1]
        ix,iy=x.astype(int),y.astype(int)
        center=np.interp(y-.5,np.arange(H),path)
        depth=(x-center)*side
        away=pilot.smooth((height*1.16+2-depth)/4.5)
        pilot_join=(1-pilot.smooth((y-807)/17)*pilot.smooth((944-y)/19)) if side<0 else 1
        return ((~wet[iy,ix])*away*pilot_join*(1-deck[iy,ix])*(1-emergent[iy,ix])
                *(1-pilot.smooth((road[iy,ix]-.12)/.6))*.95)

    pilot.stamp(canvas,source,rect,pivot,target,transform,support,4)


def build():
    water=pilot.rgba("02_PilotWater")[:,:,3]
    road=pilot.rgba("Paths")[:,:,3]/255
    deck=maximum_filter(pilot.rgba("Bridges")[:,:,3],size=5)/255
    flowers_clear=maximum_filter(pilot.rgba("Emergent")[:,:,3],size=5)/255
    wet=water>127
    banks=[np.flatnonzero(row) for row in wet]
    material=rock_pigment()
    stone_source=pilot.rgba("Pilot_Cliff").copy()
    canvas=Image.new("RGBA",(W,H))
    for tag, side, groups, seed in (("West",-1,WEST,556),("East",1,EAST,903)):
        edge=np.array([xs[0] if side<0 else xs[-1]+1 for xs in banks])
        path=gaussian_filter1d(edge.astype(float),2.0)
        slope=np.gradient(path)
        tangent=np.hypot(1,slope)
        arc=np.r_[0,np.cumsum((tangent[1:]+tangent[:-1])*.5)]
        rng=np.random.default_rng(seed)
        for y,kind,length,height in groups:
            row=int(np.clip(y,0,H-1))
            ya,yb=max(0,y-36),min(H,y+37)
            xa=max(0,int(np.floor(path[ya:yb].min()))-29)
            xb=min(W,int(np.ceil(path[ya:yb].max()))+29)
            iy,ix=np.mgrid[ya:yb,xa:xb]
            px,py=ix+.5,iy+.5
            # Shore projection uses the surveyed coast only for placement.
            # Clip against the actual original water sprite below.
            shift=(px-path[ya:yb,None])*side
            depth=shift/tangent[ya:yb,None]
            along=arc[ya:yb,None]+shift*side*slope[ya:yb,None]/tangent[ya:yb,None]
            dry=(~wet[iy,ix])*(1-pilot.smooth((road[iy,ix]-.16)/.58))*(1-deck[iy,ix])*(1-flowers_clear[iy,ix])
            if tag=="West":
                dry*=1-pilot.smooth((py-807)/17)*pilot.smooth((944-py)/19)
            middle=float(arc[row]+y-row)
            # Small footing stone and one asymmetrical flank sit under the main
            # face. Their offsets vary with the individual shoulder.
            gap=rng.uniform(.28,.45)
            compose_rock(canvas,xa,ya,px,py,along,depth,middle-length*gap,
                         "chip",length*rng.uniform(.23,.42),height*.77,-.65,rng,material,dry,tag,True)
            compose_rock(canvas,xa,ya,px,py,along,depth,middle+length*rng.uniform(.22,.37),
                         "pocket" if kind=="ledge" else "rib",length*rng.uniform(.27,.46),
                         height*rng.uniform(.57,.89),-.38,rng,material,dry,tag,True)
            compose_rock(canvas,xa,ya,px,py,along,depth,middle,
                         kind,length*rng.uniform(.86,1.0),height*rng.uniform(.91,1.14),rng.uniform(-.40,.95),rng,material,dry,tag)
            if kind in NATURAL_STONES and height>=10 and 0<=y<H:
                inset_stone(canvas,stone_source,wet,road,deck,flowers_clear,path,slope,row,
                            kind,height,side,rng)
    rgba=np.asarray(canvas)
    assert not rgba[wet,3].any(), "Standing stones cross the original high-water edge"
    return rgba


def write(project):
    art=build()
    pack=project/"Assets/Overworld/RiverBankPack"
    output=pack/"Full_River/Face"
    count=0
    for j in range(H//32):
        for i in range(W//32):
            tile=art[j*32:(j+1)*32,i*32:(i+1)*32]
            path=output/f"Face_{i}_{H//32-j-1}.png"
            if tile[:,:,3].any() or path.exists():
                Image.fromarray(tile).save(path)
                count+=1
    mask_file=pack/"H1_BladeTrim.png"
    old=np.asarray(Image.open(mask_file).convert("L"))
    over_rock=maximum_filter(art[:,:,3],size=7)
    coverage=Image.fromarray(over_rock).resize((W//2,H//2),Image.Resampling.BOX)
    Image.fromarray(np.maximum(np.asarray(coverage),old)).save(mask_file)
    print(f"{len(WEST)+len(EAST)} groups, {int(np.count_nonzero(art[:,:,3]))} dry face pixels, {count} tile textures")


if __name__=="__main__":
    args=argparse.ArgumentParser()
    args.add_argument("project",type=Path)
    write(args.parse_args().project)

