#!/usr/bin/env python3
"""Writes the game's sound effects (data/audio/effects/*.wav) from scratch: sines and seeded noise, no outside material.

Usage: python3 tools/audio/make_effects.py
Nothing is played. The same Python gives the same files. The sounds are ported from the sample clips Kieron was given
(docs/plan-audio.md, L0); the fireball's wall crack and the potion are new.
"""
import math
import os
import random
import struct
import wave

RATE_HZ = 22050  # mono, 16 bit: a phone speaker plays nothing that needs more
# hollow_warden.wind_up_ticks of data/levels/balance.cfg (13 at 30 a second). If that changes, the scrape ends early or late.
WARDEN_WIND_UP_S = 13 / 30
POTION_GULP_S = 0.12
FADE_OUT_S = 0.02  # every sound ends in silence, so that it does not click
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "data", "audio", "effects")
TAU = 2 * math.pi


class Voice:
    """The running state of one sound: seeded noise, one-pole low-pass filters and oscillator phases."""

    def __init__(self, seed):
        self.random = random.Random(seed)
        self.memory = [0.0] * 8

    def noise(self):
        return self.random.random() * 2 - 1

    def low_pass(self, slot, value, hz):
        self.memory[slot] += min(0.9, hz / RATE_HZ * TAU) * (value - self.memory[slot])
        return self.memory[slot]

    def sine(self, slot, hz):
        self.memory[slot] += hz / RATE_HZ
        return math.sin(TAU * self.memory[slot])


def swing(t, v):
    white = v.noise()
    arc = math.sin(math.pi * min(1, t / 0.2))
    hz = 700 + 2600 * arc
    return (v.low_pass(0, white, hz) - v.low_pass(1, white, hz * 0.4)) * arc * 1.4


def hit(t, v):
    thud = v.sine(3, 60 + 130 * math.exp(-t * 35)) * math.exp(-t * 16) * 0.9
    return v.low_pass(2, v.noise(), 1800) * math.exp(-t * 38) * 1.6 + thud


def fireball_thrown(t, v):
    envelope = min(1, t / 0.05) * math.exp(-t * 5)
    hz = 500 + 2200 * t
    return v.low_pass(1, v.low_pass(0, v.noise(), hz), hz) * envelope * 3 + v.sine(3, 90 + 160 * t) * envelope * 0.3


def fireball_burst(t, v):
    hz = 200 + 3500 * math.exp(-t * 6)
    roar = v.low_pass(1, v.low_pass(0, v.noise(), hz), hz) * math.exp(-t * 3.6) * 2.6
    return roar + v.sine(3, 38 + 90 * math.exp(-t * 14)) * math.exp(-t * 5) * 0.9


def fireball_wall(t, v):
    white = v.noise()
    crack = (white - v.low_pass(0, white, 900)) * math.exp(-t * 45)
    return crack + v.sine(3, 140) * math.exp(-t * 30) * 0.5


def warden_warning(t, v):
    """A rising scrape that lasts the Hollow Warden's wind-up."""
    k = t / WARDEN_WIND_UP_S
    scrape = v.sine(0, 310 + 260 * k) * v.sine(1, 447 + 390 * k) * 0.5
    grit = v.low_pass(2, v.noise(), 900 + 2500 * k) * 0.25
    return (scrape + grit + v.sine(3, 70 + 30 * k) * 0.5) * (0.15 + 0.85 * k)


def potion_drunk(t, v):
    """Three rising gulps: good news."""
    gulp, within = divmod(t, POTION_GULP_S)
    return v.sine(3, 280 + 120 * gulp + 900 * within) * math.sin(math.pi * within / POTION_GULP_S) ** 2


# file name: (seconds, peak of full scale, seed, the sound)
SOUNDS = {
    "sword-swing": (0.22, 0.5, 9, swing),
    "monster-hit": (0.30, 0.7, 10, hit),
    "fireball-thrown": (0.70, 0.6, 11, fireball_thrown),
    "fireball-burst": (1.20, 0.85, 12, fireball_burst),
    "fireball-wall": (0.20, 0.55, 13, fireball_wall),
    "warden-warning": (WARDEN_WIND_UP_S, 0.8, 14, warden_warning),
    "potion-drunk": (3 * POTION_GULP_S, 0.5, 15, potion_drunk),
}


def render(seconds, peak, seed, sound):
    voice = Voice(seed)
    count = int(seconds * RATE_HZ)
    samples = [sound(i / RATE_HZ, voice) * min(1, (count - 1 - i) / (FADE_OUT_S * RATE_HZ)) for i in range(count)]
    gain = peak / max(abs(x) for x in samples)
    return b"".join(struct.pack("<h", int(round(x * gain * 32767))) for x in samples)


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, spec in SOUNDS.items():
        with wave.open(os.path.join(OUT, name + ".wav"), "wb") as out:
            out.setnchannels(1)
            out.setsampwidth(2)
            out.setframerate(RATE_HZ)
            out.writeframes(render(*spec))


if __name__ == "__main__":
    main()
