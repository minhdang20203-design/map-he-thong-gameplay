"""Read alpha masks from the 32-pixel orthogonal tilemaps used by Foothill."""
import bisect
import json
from pathlib import Path

import numpy as np
from PIL import Image

TILE = 32


def load_layout(path):
    path = Path(path)
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    if (data.get("orientation") != "orthogonal" or data.get("infinite") or
            (data.get("tilewidth"), data.get("tileheight")) != (TILE,TILE)):
        raise ValueError("Use a finite orthogonal Tiled JSON map with 32×32 tiles.")

    width,height = data["width"],data["height"]
    if width < 1 or height < 1:
        raise ValueError("The map must have at least one tile.")
    sheets = []
    for entry in sorted(data["tilesets"],key=lambda entry: entry["firstgid"]):
        if "source" in entry:
            source=path.parent/entry["source"]
            sheet=json.loads(source.read_text(encoding="utf-8-sig"))
            folder=source.parent
        else:
            sheet,folder=entry,path.parent
        if (sheet.get("tilewidth"),sheet.get("tileheight"))!=(TILE,TILE) or not sheet.get("image"):
            raise ValueError("Every tileset must be a 32×32 image atlas.")
        if sheet["columns"] < 1:
            raise ValueError("A tileset atlas needs at least one column.")
        with Image.open(folder/sheet["image"]) as image:
            alpha=np.asarray(image.convert("RGBA").getchannel("A"))
        sheets.append((entry["firstgid"],sheet,alpha))
    starts=[first for first,_,_ in sheets]

    result={}
    for layer in data["layers"]:
        if layer["type"]!="tilelayer":
            continue
        key=layer["name"].split(maxsplit=1)[0]
        if key not in {"01","02","04","05"}:
            continue
        values=layer.get("data")
        if (key in result or not isinstance(values,list) or len(values)!=width*height
                or (layer.get("width"), layer.get("height")) != (width,height)
                or any(layer.get(k,0) for k in ("x","y","offsetx","offsety"))):
            raise ValueError(f"Layer {layer['name']} needs one uncompressed, unshifted tile array.")
        result[key]=mask=np.zeros((height*TILE,width*TILE),dtype=np.uint8)
        for pos,raw in enumerate(values):
            if not raw:
                continue
            if raw & 0xF0000000:
                raise ValueError("Use unflipped tile IDs in the four mask layers.")
            index=bisect.bisect_right(starts,raw)-1
            if index < 0:
                raise ValueError(f"No tileset for tile {raw}")
            first,sheet,alpha=sheets[index]
            n=raw-first
            row,col=divmod(n,sheet["columns"])
            stride=TILE+sheet.get("spacing",0)
            margin=sheet.get("margin",0)
            x,y=col*stride+margin,row*stride+margin
            tile=alpha[y:y+TILE,x:x+TILE]
            if tile.shape != (TILE,TILE) or n>=sheet.get("tilecount", n+1):
                raise ValueError(f"Tile {raw} lies beyond its tileset.")
            ty,tx=divmod(pos,width)
            mask[ty*TILE:(ty+1)*TILE,tx*TILE:(tx+1)*TILE]=tile
    if set(result)!={"01","02","04","05"}:
        raise ValueError("Give the path, water, bridge and stone layers the prefixes 01, 02, 04 and 05; empty layers are allowed.")
    return tuple(result[k] for k in ("01","02","04","05"))

