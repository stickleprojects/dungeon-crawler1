"""Run: python3 -m unittest discover -s tools -p 'test_new_map.py'"""
import collections
import importlib.util
import pathlib
import unittest

spec = importlib.util.spec_from_file_location("new_map", pathlib.Path(__file__).with_name("new-map.py"))
new_map = importlib.util.module_from_spec(spec)
spec.loader.exec_module(new_map)


def reachable(walls, start):
    seen, queue = {start}, collections.deque([start])
    while queue:
        x, z = queue.popleft()
        for n in ((x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1)):
            if n not in seen and not walls[n[1]][n[0]]:
                seen.add(n)
                queue.append(n)
    return seen


class BuildTests(unittest.TestCase):
    def test_every_floor_tile_and_object_is_reachable(self):
        for size, rooms in ((9, 2), (14, 2), (20, 3), (33, 5)):
            for seed in range(50):
                walls, objects = new_map.build(size, rooms, monsters=4, chests=2, torches=3, seed=seed)
                hero = next((x, z) for kind, x, z, _ in objects if kind == "hero_start")
                seen = reachable(walls, hero)
                self.assertEqual(len(seen), sum(not g for row in walls for g in row), (size, seed))
                for kind, x, z, _ in objects:
                    self.assertEqual(kind == "torch", bool(walls[z][x]), (kind, size, seed))

    def test_counts_and_one_object_a_tile(self):
        _, objects = new_map.build(monsters=11, chests=5, torches=6)
        self.assertEqual(collections.Counter(o[0] for o in objects),
                         {"hero_start": 1, "banshee": 11, "chest": 5, "torch": 6})
        self.assertEqual(len({(x, z) for _, x, z, _ in objects}), len(objects))

    def test_same_seed_gives_the_same_map(self):
        self.assertEqual(new_map.build(seed=7), new_map.build(seed=7))
        self.assertNotEqual(new_map.build(seed=7), new_map.build(seed=8))

    def test_the_map_allows_the_monsters_it_places(self):
        # breaks if the game would refuse a generated map, or allow monsters the map does not have
        for monsters, allowed in ((3, "banshee"), (0, "")):
            walls, objects = new_map.build(monsters=monsters)
            properties = {p["name"]: p["value"] for p in new_map.to_tmj(walls, objects, "note")["properties"]}
            self.assertEqual(properties["allowed_monsters"], allowed)

    def test_bad_input_is_rejected(self):
        for args in (dict(size=8, rooms=3), dict(rooms=0), dict(torches=8), dict(chests=-1), dict(size=9, rooms=2, monsters=500)):
            with self.assertRaises(ValueError, msg=args):
                new_map.build(**args)


if __name__ == "__main__":
    unittest.main()
