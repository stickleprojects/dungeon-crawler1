"""Reads a Tiled .tmj and prints the wall-height grid in the TileMap.FromRows legend, plus the objects in world units.

    python3 tools/tiled/check_map.py data/levels/proving-hall.tmj

Heights come from each tile's `height` property in the .tsx; the legend comes from tools/tiled/tileset.json.
"""
import json
import os
import sys
import xml.etree.ElementTree as ET

HERE = os.path.dirname(os.path.abspath(__file__))


def main(path):
    m = json.load(open(path))
    legend = {t["height"]: t["legend"] for t in json.load(open(os.path.join(HERE, "tileset.json")))["tiles"] if t.get("legend")}
    legend[0.0] = "."
    props, names = {}, {}
    for ts in m["tilesets"]:
        # our own tileset file, not untrusted input, so no defusedxml dependency
        root = ET.parse(os.path.join(os.path.dirname(path), ts["source"])).getroot()  # noqa: S314
        for tile in root.findall("tile"):
            gid = ts["firstgid"] + int(tile.get("id"))
            names[gid] = tile.get("type")
            props[gid] = {p.get("name"): p.get("value") for p in tile.findall("properties/property")}
    layer = next(l for l in m["layers"] if l["name"] == "walls")
    w, d = layer["width"], layer["height"]
    rows = []
    for z in range(d):
        row = ""
        for x in range(w):
            gid = layer["data"][z * w + x]
            h = float(props[gid]["height"]) if gid else 0.0
            row += legend[h]
        rows.append(row)
    print("\n".join(rows))
    th = m["tileheight"]
    print()
    for l in (l for l in m["layers"] if l["type"] == "objectgroup"):
        for o in l["objects"]:
            p = dict(props.get(o["gid"], {}))
            p.update({q["name"]: q["value"] for q in o.get("properties", [])})
            print(f'{o["type"]:<11} x={o["x"] / th:5.2f} z={o["y"] / th:5.2f} {p or ""}')


main(sys.argv[1])
