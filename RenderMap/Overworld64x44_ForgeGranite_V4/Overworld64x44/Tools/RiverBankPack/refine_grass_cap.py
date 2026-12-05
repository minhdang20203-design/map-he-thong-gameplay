"""Trim the existing H1 grass cap using the baked bank art and original river mask.

Writes the H1 canopy mask, short edge accents, and tall-blade trim mask. Run from
the project root with the previous project ZIP as the stable source.
"""
import argparse
import io
from pathlib import Path
from zipfile import ZipFile

import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, gaussian_filter1d, maximum_filter, median_filter

import approved_clusters as bank

PACK = Path("Assets/Overworld/RiverBankPack")
WATER = Path("Tools/RiverBankPack/Sources/02_PilotWater.png")
BLADE_TRIM = PACK / "H1_BladeTrim.png"
MAP_W, MAP_H = bank.W, bank.H
X0, X1 = 22 * 32, 44 * 32
TILE_SIZE = 32
ZIP_ROOT = "Overworld64x44/"


def read(archive, path, mode):
    return Image.open(io.BytesIO(archive.read(ZIP_ROOT + path.as_posix()))).convert(mode)


def tiles(archive, layer):
    folder = PACK / "Full_River" / layer
    prefix = ZIP_ROOT + folder.as_posix() + "/"
    raster = Image.new("RGBA", (MAP_W, MAP_H))
    cells = []
    for name in sorted(n for n in archive.namelist() if n.startswith(prefix) and n.endswith(".png")):
        path = Path(name.removeprefix(ZIP_ROOT))
        cell_x, cell_y = map(int, path.stem.rsplit("_", 2)[1:])
        x, y = cell_x * TILE_SIZE, MAP_H - (cell_y + 1) * TILE_SIZE
        box = (x, y, x+TILE_SIZE, y+TILE_SIZE)
        raster.paste(read(archive, path, "RGBA"), (x, y))
        cells.append((path, box))
    return np.asarray(raster), cells


def smooth(value):
    return bank.smooth(value)


def color_texture(shape):
    # Three independent spatial scales keep the cap irregular at 32 PPU.
    # All values are stable per source pixel, including across tile boundaries.
    yy, xx = np.indices(shape, dtype=np.float32)
    fine = np.sin(xx*1.27 + yy*.86) * np.cos(yy*1.68 - xx*.64)
    blade = np.sin(xx*.67 + yy*1.14 + fine*.67) * np.cos(yy*.49 - xx*.29)
    tuft = np.sin(yy*.18 - xx*.16) * np.cos(yy*.085 + xx*.145)
    return fine, blade, tuft


def trim(archive, output):
    original = np.zeros((MAP_H, MAP_W), dtype=np.float32)
    mask_path = PACK / "H1_CanopyMask.png"
    original[:, X0:X1] = np.asarray(read(archive, mask_path, "L"), dtype=np.float32)/255
    face, _ = tiles(archive, "Face")
    accents, accent_tiles = tiles(archive, "Turf")
    water = np.asarray(read(archive, WATER, "RGBA"))
    road = np.asarray(read(archive, WATER.with_name("Paths.png"), "RGBA"))[:, :, 3]/255
    bridge = maximum_filter(np.asarray(read(archive, WATER.with_name("Bridges.png"), "RGBA"))[:, :, 3], size=3)/255
    cors = (1-bridge)*(1-smooth((road-.06)/.62))
    rock = face[:, :, 3].astype(np.float32)/255
    fine, blade, tuft = color_texture((MAP_H, MAP_W))

    # Cells are taken from the baseline mask, which already drives the canopy
    # Tilemap. The edit can reuse its sprites, positions and materials exactly.
    cells = original.reshape(MAP_H//32,32,MAP_W//32,32).max(axis=(1,3)) > 0
    placed = np.repeat(np.repeat(cells,32,axis=0),32,axis=1)
    tile_room = distance_transform_edt(placed)
    tile_taper = smooth((tile_room-1)/3.5)
    clear = original.copy()
    response = np.zeros_like(original)
    trim_blades = np.zeros_like(original)
    droop_shade = np.zeros_like(original)
    rows = np.arange(MAP_H)
    x = np.arange(MAP_W)[None,:] + .5

    for side, sign in (("West",1),("East",-1)):
        shoreline = bank.coast(water, side)
        distance = sign*(x-shoreline[:, None])
        bank_band = (distance > -27) & (distance < 23)
        dry_cap = (original > .55) & bank_band
        edge = np.max(np.where(dry_cap, distance, -26), axis=1)
        active = dry_cap.any(axis=1)
        cap = edge[:, None]
        visible_face = (rock > .60) & (distance > cap) & (distance < cap+23) & bank_band
        toe = np.max(np.where(visible_face, distance, cap), axis=1)
        visible_width = gaussian_filter1d(median_filter(toe-edge,size=3),1.25)
        gradient = abs(gaussian_filter1d(edge+sign*shoreline,2.3,order=1))
        normal = np.hypot(1, gradient)
        width = visible_width/normal
        # Solid lobes follow the top of the existing rock, so the overhang
        # reads at the game's native camera size. Break up their length.
        group = .5+.5*np.sin(rows*.104 + 1.7*np.sin(rows*.035) + sign)
        reach = np.clip((width-1.6)*(.67+.20*group) + 1.45*smooth((width-4)/3),0,9.8)
        # The old dark rock toe carries the vertical step. Only the upper
        # shoulder can gain grass. Short tips break its edge inside the rock.
        growth = np.clip(reach[:,None] + .83*blade + 1.07*tuft + .34*fine,0,10.4)
        valid = active[:,None] & placed & bank_band & (rock > .58)
        if side == "West":
            # Preserve the painted pilot below the south bridge, including all accents.
            pilot = smooth((rows-814)/12)*smooth((946-rows)/12)
        else:
            pilot = np.zeros(MAP_H)
        allowed = cors*(1-pilot[:,None])
        # Ease the tall animated field away from the crest. The base
        # meadow remains visible and the wind shader retains flower heads.
        lip_distance = (distance-cap)/normal[:, None]
        tall_blades = (smooth((lip_distance+13)/8) *
                       smooth((16-lip_distance)/9) *
                       active[:, None]*allowed)
        trim_blades = np.maximum(trim_blades, tall_blades)
        distance_to_cap = distance_transform_edt(~dry_cap)
        distance_to_toe = (toe[:,None]-distance)/normal[:,None]
        leaving_face = smooth((distance_to_toe-.58)/.90)
        addition = smooth((growth+.68-distance_to_cap)/.81)
        addition *= leaving_face * valid * allowed * tile_taper * smooth((rock-.58)/.22)
        clear = np.maximum(clear,addition)
        # Shade only the hanging part. The connected H1 surface still reads
        # the same grass material as the meadow.
        at_droop = smooth((distance_to_cap-.8)/2.8)*addition
        darken = at_droop*(.51+.22*blade+.13*tuft)
        droop_shade = np.maximum(droop_shade,darken)
        near_edge = smooth((distance-cap+5.7)/3.7)*smooth((cap+13.5-distance)/7.5)
        response = np.maximum(response, near_edge*allowed*valid)
        added = ((clear > original + .045) & bank_band).any(axis=1)
        bands = [int(np.count_nonzero(added[a:b])) for a,b in ((0,370),(440,795),(865,MAP_H))]
        print(f"{side}: rows with added cover (north, middle, south): {bands}")
        assert all(count > 110 for count in bands), (side,bands)

    result = np.rint(clear*255).astype(np.uint8)
    old = np.rint(original*255).astype(np.uint8)
    assert np.all(result >= old)
    assert np.all(rock[result > old] > .58)
    assert not (result[~placed] > 0).any()
    assert np.array_equal(result[826:934,:896],old[826:934,:896])
    assert result[:,:X0].max() == 0 and result[:,X1:].max() == 0
    shade = np.rint(droop_shade*255).astype(np.uint8)
    packed = np.stack((result,shade,np.zeros_like(result)),axis=-1)
    Image.fromarray(packed[:,X0:X1]).save(output/mask_path)
    fully_draped = (result>230) & (old<100)
    print(f"Opaque overhang at {np.count_nonzero(fully_draped)} new shoulder pixels")
    assert np.count_nonzero(fully_draped) > 12000
    max_res = (MAP_W//2, MAP_H//2)
    Image.fromarray(np.rint(trim_blades*255).astype(np.uint8)).resize(
        max_res,Image.Resampling.BOX
    ).save(output/BLADE_TRIM)

    # The original painted accents sit over the cap. Recede the brighter
    # individual blades wherever the same-color grass surface now covers them.
    trimmed = accents.copy()
    cap_cover = smooth(clear/.78)
    yellow = smooth((accents[:,:,0].astype(np.float32)-75)/75)
    attenuation = response*(.36 + .54*cap_cover + .08*yellow)
    trimmed[:,:,3] = np.rint(accents[:,:,3]*(1-attenuation)).astype(np.uint8)
    trimmed[trimmed[:,:,3]==0] = 0
    changed_tiles = 0
    for path,(x0,y0,x1,y1) in accent_tiles:
        tile = trimmed[y0:y1,x0:x1]
        original_tile = accents[y0:y1,x0:x1]
        if not np.array_equal(tile,original_tile):
            Image.fromarray(tile).save(output/path)
            changed_tiles += 1
    print(f"{np.count_nonzero(result>old)} grass cap pixels, {changed_tiles} detail tiles")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("baseline", type=Path)
    parser.add_argument("--project", type=Path, default=Path("."))
    args = parser.parse_args()
    with ZipFile(args.baseline) as source:
        trim(source, args.project)
