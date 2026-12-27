#!/usr/bin/env python3
"""Generate a room-grid dungeon as a Tiled map in data/levels, and a PNG preview drawn by Tiled.

    tools/new-map.py NAME [--size 20] [--rooms 3] [--monsters 11] [--chests 5] [--torches 6] [--seed 1]

The same arguments give the same map. An existing map is not replaced without --force.
"""
import argparse
import collections
import json
import pathlib
import random
import shutil
import subprocess
import sys
import tempfile

LEVELS = pathlib.Path(__file__).resolve().parent.parent / "data" / "levels"

# Global tile ids: dungeon-tiles.tsx starts at 1, dungeon-objects.tsx at 10.
FLOOR_GIDS = (1, 2, 3, 4)
WALL_FRONT, WALL_INNER, WALL_BACK = 6, 7, 8  # 1, 2 and 3 units high
TYPE_GIDS = {"hero_start": 10, "banshee": 11, "chest": 12, "torch": 13}
MONSTERS = ("banshee",)  # the monsters this generator places
ALLOWED_MONSTERS = "allowed_monsters"  # the map property the game checks them against (TiledMap.AllowedMonstersProperty)
TILE_PIXELS = 10  # the map's tileheight: object pixels per tile
MIN_ROOM = 3      # floor tiles across the smallest room
MAX_TORCHES = 7   # the shader takes 8 lights and drops the rest; one is left for a fireball
PREVIEW_PADDING = 5  # empty tiles round the preview, or Tiled crops the tall back walls
PREVIEW_SCALE = 4


def build(size=20, rooms=3, monsters=11, chests=5, torches=6, seed=1):
    """Return the walls as rows of gids (0 is floor) and the objects as (type, x, z, facing)."""
    if rooms < 1 or (size - 1) // rooms < MIN_ROOM + 1:
        raise ValueError(f"{rooms} rooms a side do not fit in size {size}")
    if not 0 <= torches <= MAX_TORCHES:
        raise ValueError(f"torches must be 0 to {MAX_TORCHES}")
    if monsters < 0 or chests < 0:
        raise ValueError("monsters and chests cannot be negative")
    rng = random.Random(seed)
    last = size - 1
    cuts = [round(i * last / rooms) for i in range(rooms + 1)]
    walls = [[0] * size for _ in range(size)]
    for i in range(size):
        for cut in cuts[1:-1]:
            walls[i][cut] = walls[cut][i] = WALL_INNER
    for i in range(size):
        walls[last][i] = walls[i][last] = WALL_FRONT
    for i in range(size):
        walls[0][i] = walls[i][0] = WALL_BACK

    _open_doors(walls, cuts, rooms, rng)

    start = (0, rooms - 1)  # the room at the left corner of the screen
    floors = {
        (col, row): [(x, z) for z in range(cuts[row] + 1, cuts[row + 1]) for x in range(cuts[col] + 1, cuts[col + 1])]
        for row in range(rooms) for col in range(rooms)
    }
    hero = floors[start][len(floors[start]) // 2]
    objects = [("hero_start", *hero, None)]
    taken = {hero} | _doorway_tiles(walls, cuts)

    others = [r for r in floors if r != start] or [start]
    rng.shuffle(others)

    def place(kind, count):
        for n in range(count):
            # Room by room in turn, so monsters and chests spread out.
            free = [t for t in floors[others[n % len(others)]] if t not in taken]
            if not free:
                free = [t for r in others for t in floors[r] if t not in taken]
            if not free:
                raise ValueError(f"no room left for {count} {kind} objects")
            tile = rng.choice(free)
            taken.add(tile)
            objects.append((kind, *tile, None))

    place("banshee", monsters)
    rng.shuffle(others)
    place("chest", chests)

    # A torch sits on a wall tile and faces the floor south or east of it.
    mounts = []
    for row in range(rooms):
        for col in range(rooms):
            mid_x, mid_z = (cuts[col] + cuts[col + 1]) // 2, (cuts[row] + cuts[row + 1]) // 2
            for x, z, facing, ahead in ((mid_x, cuts[row], "S", (mid_x, cuts[row] + 1)),
                                        (cuts[col], mid_z, "E", (cuts[col] + 1, mid_z))):
                if walls[z][x] and not walls[ahead[1]][ahead[0]]:
                    mounts.append((x, z, facing, (col, row)))
    rng.shuffle(mounts)
    lit = collections.Counter()
    for _ in range(min(torches, len(mounts))):
        mount = min(mounts, key=lambda m: (lit[m[3]], m[3] != start))  # the start room first
        mounts.remove(mount)
        lit[mount[3]] += 1
        objects.append(("torch", mount[0], mount[1], mount[2]))
    return walls, objects


def _open_doors(walls, cuts, rooms, rng):
    """Join every room (a random spanning tree), plus a few loops."""
    edges = [((c, r), (c + 1, r)) for r in range(rooms) for c in range(rooms - 1)]
    edges += [((c, r), (c, r + 1)) for r in range(rooms - 1) for c in range(rooms)]
    rng.shuffle(edges)
    group = {(c, r): (c, r) for r in range(rooms) for c in range(rooms)}

    def root(room):
        while group[room] != room:
            room = group[room]
        return room

    spare, doors = [], []
    for a, b in edges:
        if root(a) == root(b):
            spare.append((a, b))
        else:
            group[root(a)] = root(b)
            doors.append((a, b))
    for (col, row), (next_col, _) in doors + spare[:rooms - 1]:
        across = next_col != col  # a door in a north-south wall
        span = row if across else col
        at = rng.randint(cuts[span] + 1, cuts[span + 1] - 2)
        for i in (at, at + 1):  # two tiles wide, so it shows in the isometric view
            x, z = (cuts[col + 1], i) if across else (i, cuts[row + 1])
            walls[z][x] = 0


def _doorway_tiles(walls, cuts):
    """The tiles in and beside each door, kept clear of objects."""
    size = len(walls)
    tiles = set()
    for z in range(1, size - 1):
        for x in range(1, size - 1):
            if not walls[z][x] and (x in cuts or z in cuts):
                tiles |= {(x, z), (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1)}
    return tiles


def to_tmj(walls, objects, note, padding=0):
    size = len(walls) + 2 * padding
    rows = [[0] * size for _ in range(size)]
    floor = [0] * (size * size)
    for z, row in enumerate(walls):
        rows[z + padding][padding:padding + len(row)] = row
        for x in range(len(row)):
            if 0 < x < len(row) - 1 and 0 < z < len(walls) - 1:
                floor[(z + padding) * size + x + padding] = FLOOR_GIDS[(x + z) % len(FLOOR_GIDS)]
    placed = []
    for n, (kind, x, z, facing) in enumerate(objects, 1):
        half = TILE_PIXELS // 2
        o = dict(id=n, name=kind, type=kind, gid=TYPE_GIDS[kind], width=24, height=34, rotation=0, visible=True,
                 x=(x + padding) * TILE_PIXELS + half, y=(z + padding) * TILE_PIXELS + half)
        if facing:
            o["properties"] = [dict(name="facing", type="string", propertytype="Facing", value=facing)]
        placed.append(o)

    def layer(n, name, data):
        return dict(id=n, name=name, type="tilelayer", width=size, height=size, x=0, y=0, opacity=1, visible=True, data=data)

    return dict(
        type="map", version="1.10", tiledversion="1.12.2", orientation="isometric", renderorder="right-down",
        infinite=False, width=size, height=size, tilewidth=2 * TILE_PIXELS, tileheight=TILE_PIXELS,
        nextlayerid=4, nextobjectid=len(placed) + 1,
        properties=[dict(name=ALLOWED_MONSTERS, type="string", value=",".join(sorted({kind for kind, *_ in objects if kind in MONSTERS}))),
                    dict(name="note", type="string", value=note)],
        tilesets=[dict(firstgid=1, source="dungeon-tiles.tsx"), dict(firstgid=10, source="dungeon-objects.tsx")],
        layers=[layer(1, "floor", floor), layer(2, "walls", [g for row in rows for g in row]),
                dict(id=3, name="objects", type="objectgroup", x=0, y=0, opacity=1, visible=True,
                     draworder="topdown", objects=placed)])


def render(tmj, out):
    """Draw the map with Tiled's own renderer, without opening a window."""
    snap_home = pathlib.Path.home() / "snap" / "tiled" / "common"  # the snap cannot read the repo
    if not snap_home.is_dir():
        sys.exit("No preview: the Tiled snap is not installed. The map itself was written.")
    with tempfile.TemporaryDirectory(dir=snap_home) as work:
        work = pathlib.Path(work)
        for asset in [*LEVELS.glob("*.tsx"), *LEVELS.glob("*.png")]:
            shutil.copy(asset, work)
        (work / "map.tmj").write_text(json.dumps(tmj))
        subprocess.run(
            ["snap", "run", "--shell", "tiled.tiled", "-c",
             f'QT_QPA_PLATFORM=offscreen "$SNAP/usr/bin/tmxrasterizer" --scale {PREVIEW_SCALE} "$0" "$1"',
             str(work / "map.tmj"), str(work / "out.png")],
            check=True)
        shutil.copy(work / "out.png", out)


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("name", help="map name: writes data/levels/NAME.tmj")
    for flag, default in (("size", 20), ("rooms", 3), ("monsters", 11), ("chests", 5), ("torches", 6), ("seed", 1)):
        p.add_argument("--" + flag, type=int, default=default, help=f"default {default}")
    p.add_argument("--preview", help="PNG to write (default: a file in the temporary folder)")
    p.add_argument("--force", action="store_true", help="replace an existing map")
    a = p.parse_args(argv)
    path = LEVELS / f"{a.name}.tmj"
    if path.exists() and not a.force:
        p.error(f"{path} exists; use --force to replace it (hand edits in Tiled are lost)")
    try:
        walls, objects = build(a.size, a.rooms, a.monsters, a.chests, a.torches, a.seed)
    except ValueError as e:
        p.error(str(e))
    note = " ".join(f"--{k} {getattr(a, k)}" for k in ("size", "rooms", "monsters", "chests", "torches", "seed"))
    note = f"Made by tools/new-map.py {a.name} {note}"
    path.write_text(json.dumps(to_tmj(walls, objects, note), indent=1) + "\n")
    print(f"map: {path}")
    preview = pathlib.Path(a.preview or pathlib.Path(tempfile.gettempdir()) / f"{a.name}.png")
    render(to_tmj(walls, objects, note, PREVIEW_PADDING), preview)
    print(f"preview: {preview}")


if __name__ == "__main__":
    main()
