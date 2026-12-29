"""
What is on each character sheet. Plain data, no drawing and no Pillow.

The hero's and the banshee's numbers are today's, read from the balance file (data/levels/balance.cfg) and, for the clock and
the body shapes, from src/Game.Core/GameConfig.cs when the sheets are made. The three
new enemies' numbers are proposals, copied from docs/enemy-designs.md: change both together.
"""
import math
import os
import re
from dataclasses import dataclass

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
GAME_CONFIG = os.path.join(ROOT, "src", "Game.Core", "GameConfig.cs")
BALANCE = os.path.join(ROOT, "data", "levels", "balance.cfg")


# The balance file's settings that are words, not numbers: the difficulty (BalanceKeys.DefaultDifficulty) and each creature's
# element (BalanceKeys.ElementOf). No sheet shows them.
WORD_SETTING, WORD_SUFFIX = "difficulty", ".element"


class GameValues:
    """The numeric constants of GameConfig.cs and the settings of the balance file, by name."""

    def __init__(self, source, balance=""):
        self._values = {}
        for line in balance.splitlines():
            name, separator, value = line.split("#")[0].partition("=")
            if separator and name.strip() != WORD_SETTING and not name.strip().endswith(WORD_SUFFIX):
                self._values[name.strip()] = float(value)
        for declaration in re.findall(r"const\s+(?:int|float)\s+([^;]+);", source):
            for name, value in re.findall(r"(\w+)\s*=\s*(-?[\d.]+)f?\s*(?:,|$)", declaration):
                self._values[name] = float(value)

    def __getitem__(self, name):
        if name not in self._values:
            raise KeyError(f"neither GameConfig nor the balance file has '{name}'")
        return self._values[name]


def read_game_values(config=GAME_CONFIG, balance=BALANCE):
    with open(config, encoding="utf-8") as config_file, open(balance, encoding="utf-8") as balance_file:
        return GameValues(config_file.read(), balance_file.read())


def number(value):
    """4.0 -> '4', 1.25 -> '1.25'."""
    return f"{value:.2f}".rstrip("0").rstrip(".")


@dataclass(frozen=True)
class Timing:
    tick_rate: float

    def ticks(self, ticks):
        return f"{number(ticks)} ticks ({number(ticks / self.tick_rate)} s)"

    def per_second(self, low, high, cooldown):
        """Average damage a second of an attack made every `cooldown` ticks."""
        if cooldown <= 0:
            raise ValueError(f"cooldown must be above 0 ticks, not {cooldown}")
        tenths = math.floor((low + high) / 2 / (cooldown / self.tick_rate) * 10 + 0.5)      # half up, as docs/enemy-designs.md
        return f"{tenths / 10:.1f}"


def hits_to_kill(hit_points, low, high):
    """How many hits of average damage it takes."""
    if low + high <= 0:
        raise ValueError(f"damage {low} to {high} never kills")
    return math.ceil(hit_points / ((low + high) / 2))


def damage(values, owner):
    """The least and the most a hit of this owner does, as the balance file gives them."""
    return int(values[f"{owner}.damage_min"]), int(values[f"{owner}.damage_max"])


# ---- what a sheet holds ----

@dataclass(frozen=True)
class Shot:
    """One rendered pose of one subject of enemy_designs.py, with its label."""
    label: str
    pose: str
    direction: int
    subject: str = ""           # empty = the sheet's own subject


@dataclass(frozen=True)
class CloseUp:
    caption: str
    pose: str
    direction: int
    subject: str = ""
    crop: tuple = (0.0, 0.0, 1.0, 1.0)      # left, top, right, bottom as shares of the drawn picture


@dataclass(frozen=True)
class RangeScene:
    caption: str
    actor: Shot
    target: Shot                # None: a reach ring round the actor alone (at arm's length two figures hide each other)
    distance: float             # units
    rings: tuple = ()           # (on_target, radius in units, kind): kind is "range", "splash" or "wake"
    ball: tuple = ()            # (ramp name, start height, end height), or empty
    width: int = 150            # game px


@dataclass(frozen=True)
class Power:
    name: str
    art: tuple
    rows: tuple
    note: str


@dataclass(frozen=True)
class Character:
    key: str                    # the sheet is sheet-<key>.png
    subject: str
    name: str
    line: str
    proposed: bool
    portrait: CloseUp
    views: tuple
    poses: tuple
    stats: tuple
    powers: tuple
    advice_title: str
    advice: tuple
    strip: tuple


THREE_QUARTER, RIGHT, LEFT, FRONT, BACK = 7, 2, 6, 0, 4     # directions of enemy_designs.py
HERO_RULER = Shot("hero", "idle", THREE_QUARTER, "hero")


def views(pose, side=RIGHT):
    return (Shot("front", pose, FRONT), Shot("front, turned", pose, THREE_QUARTER), Shot("side", pose, side), Shot("back", pose, BACK))


def hero(v, time):
    sword = damage(v, "sword")
    fire = damage(v, "fire_staff")
    banshee = damage(v, "banshee")
    target_height = v["BansheeFloatHeight"] + v["BansheeAimHeight"]
    return Character(
        "hero", "hero", "The knight (hero)", "Dark-armoured knight with a one-handed sword and fire in his other hand.", False,
        CloseUp("", "idle", THREE_QUARTER), views("idle"),
        (Shot("walk", "walk", THREE_QUARTER), Shot("sword swing", "attack", THREE_QUARTER), Shot("casting", "cast", THREE_QUARTER),
         Shot("hurt", "hurt", THREE_QUARTER), Shot("dead", "dead", THREE_QUARTER)),
        (("Hit points", number(v["hero.hp"])), ("Speed", f"{number(v['hero.speed'])} units a second"),
         ("Sword", f"{sword[0]} to {sword[1]} damage, {time.per_second(*sword, v['sword.cooldown_ticks'])} a second"),
         ("Fireball", f"{fire[0]} to {fire[1]} damage, {time.per_second(*fire, v['fire_staff.cooldown_ticks'])} a second on one enemy"),
         ("Height", "1.8 units"), ("Opens chests from", f"{number(v['hero.chest_range'])} units"),
         ("Carried torch", "a light he can switch on; no damage"),
         ("Banshee touches to kill him", str(hits_to_kill(v["hero.hp"], *banshee)))),
        (Power("Sword",
               (CloseUp("his one-handed sword", "hero", 0, "blades"),
                RangeScene(f"reach: {number(v['sword.range'])} units", Shot("", "attack", RIGHT), None,
                           v["sword.range"], ((False, v["sword.range"], "range"),))),
               (("Damage", f"{sword[0]} to {sword[1]}"), ("Range", f"{number(v['sword.range'])} units, one enemy"),
                ("Warning", "none: it lands the moment he swings"), ("Cooldown", time.ticks(v["sword.cooldown_ticks"])),
                ("Banshee", f"{hits_to_kill(v['banshee.hp'], *sword)} hits on average")),
               "Needs an enemy as its target; he walks into reach first. The sword and the fireball share one cooldown."),
         Power("Fireball",
               (RangeScene(f"splash {number(v['fire_staff.splash'])} units, drawn at 4 units away", Shot("", "cast", RIGHT),
                           Shot("", "idle", LEFT, "banshee"), 4.0, ((True, v["fire_staff.splash"], "splash"),),
                           ("fire", v["FireballLaunchHeight"], target_height), 170),),
               (("Damage", f"{fire[0]} to {fire[1]} to every enemy in the splash"), ("Range", f"{number(v['fire_staff.range'])} units"),
                ("Splash", f"{number(v['fire_staff.splash'])} units around where it lands"), ("Flight", f"{number(v['fire_staff.ball_speed'])} units a second, in an arc"),
                ("Warning", "none: it leaves at once"), ("Cooldown", time.ticks(v["fire_staff.cooldown_ticks"])),
                ("Banshee", f"{hits_to_kill(v['banshee.hp'], *fire)} hits on average")),
               "Aimed at an enemy or at a spot on the floor. Walls stop it. It never hurts the hero.")),
        "How to play him",
        ("Tap the floor to walk, tap an enemy to attack it. Hold to run (sword) or to aim (fireball).",
         "Open with a fireball at a bunch of enemies: the splash hits all of them.",
         "Finish with the sword: it strikes almost four times as often as the fireball.",
         "A banshee is slower than you. Step away when you are low, and throw from range."),
        (Shot("idle", "idle", THREE_QUARTER), Shot("walk", "walk", THREE_QUARTER), Shot("swing", "attack", THREE_QUARTER),
         Shot("cast", "cast", THREE_QUARTER), Shot("hurt", "hurt", THREE_QUARTER), Shot("dead", "dead", THREE_QUARTER)))


def banshee(v, time):
    touch = damage(v, "banshee")
    sword = damage(v, "sword")
    fire = damage(v, "fire_staff")
    reach = v["banshee.attack_range"]
    return Character(
        "banshee", "banshee", "Banshee", "A floating ghost of a woman that drifts to the hero and touches him.", False,
        CloseUp("", "idle", THREE_QUARTER), views("idle"),
        (Shot("drifting", "drift", THREE_QUARTER), Shot("touch", "touch", THREE_QUARTER), Shot("hurt", "hurt", THREE_QUARTER),
         Shot("dead", "dead", THREE_QUARTER)),
        (("Hit points", number(v["banshee.hp"])), ("Speed", f"{number(v['banshee.speed'])} units a second"),
         ("Notices the hero at", f"{number(v['banshee.aggro_range'])} units"), ("Attack range", f"{number(reach)} units"),
         ("Damage a second", time.per_second(*touch, v["banshee.attack_cooldown_ticks"])),
         ("Body", f"floats {number(v['BansheeFloatHeight'])} units up; keeps {number(v['banshee.spacing'])} unit from other banshees"),
         ("Sword hits to kill", f"{hits_to_kill(v['banshee.hp'], *sword)} on average"),
         ("Fireballs to kill", f"{hits_to_kill(v['banshee.hp'], *fire)} on average")),
        (Power("Touch",
               (CloseUp("arms raised to touch", "touch", THREE_QUARTER, crop=(0.0, 0.0, 1.0, 0.7)),
                RangeScene(f"reach {number(reach)} units", Shot("", "touch", RIGHT), None, reach,
                           ((False, reach, "range"),))),
               (("Damage", f"{touch[0]} to {touch[1]}"), ("Range", f"{number(reach)} units"),
                ("Warning", "none: she strikes as soon as she is in reach"), ("Cooldown", time.ticks(v["banshee.attack_cooldown_ticks"])),
                ("Special", f"once attacking, she follows only after he is {number(reach * v['banshee.leash_factor'])} units away")),
               "Her only attack. She has no ranged power."),),
        "How to beat her",
        ("Hit her before she reaches you: a fireball takes at least half of her hit points.",
         "Two fireballs, or three or four sword hits, finish her.",
         "She is slower than the hero, so you can always back off.",
         "Do not stand still in a crowd of them."),
        (HERO_RULER, Shot("idle", "idle", THREE_QUARTER), Shot("drift", "drift", THREE_QUARTER), Shot("touch", "touch", THREE_QUARTER),
         Shot("hurt", "hurt", THREE_QUARTER), Shot("dead", "dead", THREE_QUARTER)))


def hollow_warden(v, time):
    blow, cooldown, warning, reach = (7, 10), 75, int(v["hollow_warden.wind_up_ticks"]), 1.6
    return Character(
        "hollow-warden", "hollow-warden", "Hollow Warden", "Empty walking armour. Slow, tough, hits hard, never overlaps anyone.", True,
        CloseUp("", "idle", 1), views("idle"),
        (Shot("walk", "walk 1", THREE_QUARTER), Shot("wind-up", "wind-up", THREE_QUARTER), Shot("strike", "strike", THREE_QUARTER),
         Shot("hurt", "hurt", THREE_QUARTER), Shot("dead", "dead", THREE_QUARTER)),
        (("Hit points", "36"), ("Speed", "1.4 units a second"), ("Notices the hero at", "6 units"), ("Attack range", f"{number(reach)} units"),
         ("Damage a second", time.per_second(*blow, cooldown)), ("Body", "2.15 units tall; never overlaps"),
         ("Sword hits to kill", "9 on average"), ("Fireballs to kill", "5 on average")),
        (Power("Great blade",
               (CloseUp("hero's sword", "hero", 0, "blades"), CloseUp("the great blade, 1.8 times as long", "warden", 0, "blades"),
                CloseUp("wind-up: the warning", "wind-up", THREE_QUARTER),
                RangeScene(f"reach {number(reach)} units", Shot("", "strike", RIGHT), None, reach,
                           ((False, reach, "range"),), width=130)),
               (("Damage", f"{blow[0]} to {blow[1]}"), ("Range", f"{number(reach)} units, in front only"),
                ("Warning", time.ticks(warning)), ("Cooldown", f"{time.ticks(cooldown)}, warning included"),
                ("Special", "being hit does not interrupt the wind-up")),
               "It stops, fixes its facing and lifts the blade. It hits only if the hero is still in reach and in front."),),
        "How to beat it",
        ("Blade up means move: step out of reach during the wind-up.",
         "Go in while it recovers, then step out again.",
         "Fireballs work, but five of them take 6 seconds, and it walks 8 units in that time. Give ground.",
         "Do not let several fill a corridor: they never overlap."),
        (HERO_RULER, Shot("idle", "idle", 1), Shot("walk", "walk 1", THREE_QUARTER), Shot("wind-up", "wind-up", THREE_QUARTER),
         Shot("strike", "strike", THREE_QUARTER), Shot("dead", "dead", THREE_QUARTER)))


def gnashing_coffer(v, time):
    bite, cooldown, warning, reach, wake = (4, 6), 45, 9, 1.1, 1.5
    hp = v["gnashing_coffer.hp"]
    hop, rest = v["gnashing_coffer.hop_ticks"], v["gnashing_coffer.rest_ticks"]
    average_speed = v["gnashing_coffer.speed"] * hop / (hop + rest)
    return Character(
        "gnashing-coffer", "gnashing-coffer", "Gnashing Coffer", "A chest until the hero comes near. Then it hops and bites.", True,
        CloseUp("", "awake", THREE_QUARTER), views("awake"),
        (Shot("disguised", "disguised", THREE_QUARTER), Shot("hop", "hop", THREE_QUARTER), Shot("gape", "gape", THREE_QUARTER),
         Shot("bite", "bite", THREE_QUARTER), Shot("dead", "dead", THREE_QUARTER)),
        (("Hit points", number(hp)), ("Speed", f"{number(average_speed)} units a second, in hops"), ("Notices the hero at", f"{number(wake)} units"),
         ("Attack range", f"{number(reach)} units"), ("Damage a second", time.per_second(*bite, cooldown)),
         ("Body", "0.85 units wide shut, about 1.1 awake; never overlaps"),
         ("Sword hits to kill", f"{hits_to_kill(hp, *damage(v, 'sword'))} on average"),
         ("Fireballs to kill", f"{hits_to_kill(hp, *damage(v, 'fire_staff'))} on average")),
        (Power("Chest disguise",
               (CloseUp("shut: like any chest", "disguised", THREE_QUARTER), CloseUp("the tell: the lid lifts", "tell", THREE_QUARTER),
                RangeScene(f"wakes within {number(wake)} units", Shot("", "disguised", RIGHT), Shot("", "idle", LEFT, "hero"), wake,
                           ((False, wake, "wake"),))),
               (("Wakes", f"hero within {number(wake)} units, tries to open it, or hurts it"),
                ("Warning", f"the lid flies up for {time.ticks(15)}; no bite yet"), ("Disguise", "same picture and tap area as a chest, no health bar")),
               "It does not go back to sleep."),
         Power("Bite",
               (CloseUp("gape: the warning", "gape", THREE_QUARTER), CloseUp("bite", "bite", THREE_QUARTER),
                RangeScene(f"reach {number(reach)} units", Shot("", "bite", RIGHT), None, reach,
                           ((False, reach, "range"),))),
               (("Damage", f"{bite[0]} to {bite[1]}"), ("Range", f"{number(reach)} units"), ("Warning", time.ticks(warning)),
                ("Cooldown", f"{time.ticks(cooldown)}, warning included")),
               "It gapes, then snaps shut on the hero.")),
        "How to beat it",
        ("Watch a chest before you walk up to it: a real one never moves its lid.",
         "A fireball at the floor beside a chest tests it safely.",
         f"Awake it is quick but weak: {hits_to_kill(hp, *damage(v, 'sword'))} sword hits on average."),
        (HERO_RULER, Shot("shut", "disguised", THREE_QUARTER), Shot("awake", "awake", THREE_QUARTER), Shot("hop", "hop", THREE_QUARTER),
         Shot("bite", "bite", THREE_QUARTER), Shot("dead", "dead", THREE_QUARTER)))


def cinder_shade(v, time):
    burst, cooldown, gather, splash, throw_range = (3, 5), 75, 20, 0.8, 7.0
    speed = number(v["cinder_shade.ball_speed"])
    hp = v["cinder_shade.hp"]
    return Character(
        "cinder-shade", "cinder-shade", "Cinder Shade", "A ghost of embers. Keeps its distance and lobs fire.", True,
        CloseUp("", "idle", THREE_QUARTER), views("idle"),
        (Shot("drifting", "drift", THREE_QUARTER), Shot("gather", "gather", THREE_QUARTER), Shot("throw", "throw", THREE_QUARTER),
         Shot("hurt", "hurt", THREE_QUARTER), Shot("dead", "dead", THREE_QUARTER)),
        (("Hit points", number(hp)), ("Speed", "2.6 units a second"), ("Notices the hero at", "7 units"),
         ("Attack range", f"{number(throw_range)} units; stays 4 to 6 away"), ("Damage a second", time.per_second(*burst, cooldown)),
         ("Body", "floats; overlaps softly, like the banshee"),
         ("Sword hits to kill", f"{hits_to_kill(hp, *damage(v, 'sword'))} on average"),
         ("Fireballs to kill", f"{hits_to_kill(hp, *damage(v, 'fire_staff'))} on average")),
        (Power("Fire bolt",
               (CloseUp("gather: the warning", "gather", THREE_QUARTER),
                RangeScene(f"splash {number(splash)} units, drawn at 5 units away", Shot("", "throw", RIGHT), Shot("", "idle", LEFT, "hero"),
                           5.0, ((True, splash, "splash"),), ("ember", 1.2, 0.0), 170)),
               (("Damage", f"{burst[0]} to {burst[1]}"), ("Range", f"{number(throw_range)} units, needs a clear shot"),
                ("Splash", f"{number(splash)} units around the spot"), ("Flight", f"{speed} units a second (the hero's: {number(v['fire_staff.ball_speed'])})"),
                ("Warning", f"{time.ticks(gather)}, then the flight"), ("Cooldown", f"{time.ticks(cooldown)}, warning included")),
               "It aims at the spot where the hero stands, and does not follow him. Walls stop it."),),
        "How to beat it",
        ("Keep moving: from 5 units you have about 1.3 seconds between the first glow and the landing.",
         "It is slower than you and backs into walls and corners: chase it.",
         "Three or four sword hits finish it."),
        (HERO_RULER, Shot("idle", "idle", THREE_QUARTER), Shot("gather", "gather", THREE_QUARTER), Shot("throw", "throw", THREE_QUARTER),
         Shot("hurt", "hurt", THREE_QUARTER), Shot("dead", "dead", THREE_QUARTER)))


def characters(values):
    time = Timing(values["TickRate"])
    return tuple(make(values, time) for make in (hollow_warden, gnashing_coffer, cinder_shade, hero, banshee))
