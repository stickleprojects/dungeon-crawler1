"""Run: python3 -m unittest discover -s tools -p 'test_character_data.py' (standard library only)"""
import pathlib
import random
import sys
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).with_name("sprites")))
import character_data as data


class GameValuesTest(unittest.TestCase):
    def test_reads_every_constant_of_a_declaration(self):
        # breaks if a second name on one "const" line is skipped, or a trailing f is not stripped
        low, spread, speed = random.randint(1, 9), random.randint(1, 9), random.randint(1, 9) + 0.5
        values = data.GameValues(f"public const int Low = {low}, Spread = {spread};   // x\npublic const float Speed = {speed}f;")

        self.assertEqual((low, spread, speed), (values["Low"], values["Spread"], values["Speed"]))

    def test_reads_the_settings_of_the_balance_file_without_their_comments(self):
        # breaks if a comment is read into a value, or a setting is missed
        hp = random.randint(1, 99)
        values = data.GameValues("", f"# hero.hp = 0\n\nhero.hp = {hp}   # hit points")

        self.assertEqual(hp, values["hero.hp"])

    def test_an_unknown_name_is_an_error_that_names_it(self):
        # breaks if a renamed constant silently becomes 0 on a sheet
        with self.assertRaisesRegex(KeyError, "NoSuchSpeed"):
            data.GameValues("public const int A = 1;")["NoSuchSpeed"]

    def test_the_games_own_config_has_every_value_the_sheets_use(self):
        # breaks if GameConfig or the balance file renames a value that a sheet reads
        sheets = data.characters(data.read_game_values())

        self.assertEqual(5, len({sheet.key for sheet in sheets}))


class NumbersTest(unittest.TestCase):
    def test_damage_is_the_owners_least_and_most(self):
        # breaks if another owner's numbers are read, or the two are swapped
        low, high = random.randint(1, 9), random.randint(10, 19)
        values = data.GameValues("", f"sword.damage_min = {low}\nsword.damage_max = {high}")

        self.assertEqual((low, high), data.damage(values, "sword"))

    def test_hits_to_kill_rounds_up_from_average_damage(self):
        # breaks if it rounds down, or uses the best roll
        self.assertEqual(5, data.hits_to_kill(36, 6, 9))

    def test_damage_a_second_counts_the_cooldown_in_seconds(self):
        # breaks if ticks are taken for seconds
        self.assertEqual("3.4", data.Timing(30).per_second(7, 10, 75))

    def test_a_cooldown_of_nothing_is_an_error_that_names_it(self):
        # breaks if it divides by zero instead
        with self.assertRaisesRegex(ValueError, "not 0"):
            data.Timing(30).per_second(1, 2, 0)

    def test_damage_that_never_kills_is_an_error(self):
        # breaks if it divides by zero instead
        with self.assertRaisesRegex(ValueError, "0 to 0"):
            data.hits_to_kill(10, 0, 0)


if __name__ == "__main__":
    unittest.main()
