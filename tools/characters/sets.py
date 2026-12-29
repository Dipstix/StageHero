"""What each boss brings on stage. The boss stands at 0 and looks along -Y at the crowd, so +Y is behind them.

Everything stays behind them and low enough in the middle, because they walk around, and the cameras stand in front.
"""
import math
import random

import bmesh
from mathutils import Matrix

import people
import surface
from kit import V, Figure

S = "Stage"
UP = V(0, 0, 1)
STANDING = Matrix.Rotation(math.pi / 2, 4, "X")  # for texts that the crowd can read


def turned(angle):
    return Matrix.Rotation(angle, 4, "Z")


def usual():
    return {
        "wood": surface.plain("wood", (0.30, 0.15, 0.065), rough=0.55, grain=14, bumps=0.6, vary=0.5, stretch=(1, 1, 9)),
        "plank": surface.plain("plank", (0.42, 0.27, 0.14), rough=0.6, grain=14, bumps=0.5, vary=0.6, stretch=(9, 1, 1)),
        "black": surface.plain("black", (0.018, 0.018, 0.021), rough=0.45, grain=30, bumps=0.2),
        "steel": surface.metal("steel", (0.50, 0.51, 0.54), rough=0.3),
        "gold": surface.metal("gold", (0.88, 0.58, 0.16), rough=0.2),
        "stone": surface.plain("stone", (0.27, 0.26, 0.27), rough=0.85, grain=9, bumps=1.6, vary=0.55),
        "white": surface.plain("white", (0.78, 0.77, 0.73), rough=0.45, grain=20, bumps=0.1),
    }


def sign(f, at, size, words, face, letters, frame="black", height=0.12, angle=0.0, post=None):
    """A board with a text of one or more lines."""
    turn = turned(angle)
    out = turn.to_3x3() @ V(0, -1, 0)
    f.box(at, (size[0] + 0.05, 0.05, size[1] + 0.05), frame, S, bevel=0.012, turn=turn)
    f.box(at + out * 0.018, (size[0], 0.05, size[1]), face, S, bevel=0.008, turn=turn)
    lines = words.split("\n")
    for i, line in enumerate(lines):
        f.text(line, at + out * 0.046 + UP * ((len(lines) - 1) / 2 - i) * height * 1.12, height, letters, S, turn @ STANDING, depth=0.006)
    if post:
        f.rod(V(at.x, at.y + 0.05, 0), V(at.x, at.y + 0.05, at.z + size[1] / 2), 0.026, post, S)
        f.lathe(V(at.x, at.y + 0.05, 0), UP, [(0, 0.20), (0.03, 0.19), (0.05, 0.05), (0.05, 0)], post, S, sides=28)


def board(f, points, front, back, material, place=Matrix.Identity(4), bevel=0.012):
    """A piece with this outline, seen from the crowd."""
    bm = bmesh.new()
    a = [bm.verts.new((x, front, z)) for x, z in points]
    b = [bm.verts.new((x, back, z)) for x, z in points]
    bm.faces.new(a)
    bm.faces.new(b[::-1])
    for i in range(len(points)):
        k = (i + 1) % len(points)
        bm.faces.new((a[i], b[i], b[k], a[k]))
    bm.transform(place)
    f.add(bm, material, S, bevel=bevel, segments=3)


def cone(f, x, y, color, band):
    f.box(V(x, y, 0.015), (0.36, 0.36, 0.03), color, S, bevel=0.008)
    f.lathe(V(x, y, 0.03), UP, [(0, 0.125), (0.17, 0.088)], color, S, sides=24, closed=False)
    f.lathe(V(x, y, 0.20), UP, [(0, 0.084), (0.10, 0.062)], band, S, sides=24, closed=False)
    f.lathe(V(x, y, 0.30), UP, [(0, 0.062), (0.17, 0.027), (0.18, 0.018), (0.18, 0)], color, S, sides=24)


def candle(f, at, high, wax, flame, radius=0.028):
    f.lathe(at, UP, [(0, radius), (high, radius * 0.94), (high, 0)], wax, S, sides=14)
    for k in range(3):
        a = 2.1 * k + at.x * 7
        f.rod(at + V(math.cos(a) * radius, math.sin(a) * radius, high * (0.55 + 0.12 * k)), at + V(math.cos(a) * radius, math.sin(a) * radius, high), radius * 0.24, wax, S, sides=8)
    f.lathe(at + UP * (high + 0.012), UP, [(0, 0), (0.012, 0.012), (0.030, 0.014), (0.060, 0.006), (0.082, 0)], flame, S, sides=12)


def tyre(f, at, radius, thick, axis=UP):
    f.lathe(at, axis, [(0, radius * 0.62), (0, radius * 0.92), (thick * 0.25, radius), (thick * 0.75, radius), (thick, radius * 0.92), (thick, radius * 0.62), (0, radius * 0.62)], "black", S, sides=30, closed=False)


def keith(f):
    """He brought his front door. He would like you to go home."""
    f.materials.update({"door": surface.paint("door", (0.022, 0.095, 0.058), wear=0.35, under=(0.25, 0.16, 0.08)), "brick": _bricks("brick"), "white": surface.plain("white", (0.40, 0.385, 0.35), rough=0.55, grain=20, bumps=0.2), "sign": surface.paint("sign", (0.60, 0.40, 0.02), wear=0.35),
                        "red": surface.paint("red", (0.62, 0.03, 0.02), wear=0.2), "cone": surface.plain("cone", (0.85, 0.19, 0.02), rough=0.5), "lamp": surface.glow("lamp", (1.0, 0.62, 0.22)),
                        "glass": surface.glow("glass", (0.36, 0.16, 0.03), base=(0.3, 0.2, 0.1)), "mat": people.cloth("mat", (0.46, 0.27, 0.11), bumps=2.0), "pink": surface.plain("pink", (0.90, 0.20, 0.36), rough=0.35)})
    x, y = 0.15, 1.9
    for s in (-1, 1):
        f.box(V(x + s * 0.78, y, 1.18), (0.42, 0.26, 2.36), "brick", S, bevel=0.01)
        f.box(V(x + s * 0.53, y - 0.03, 1.08), (0.09, 0.26, 2.16), "white", S, bevel=0.01)
    f.box(V(x, y, 2.29), (1.14, 0.262, 0.27), "brick", S, bevel=0.01)
    f.box(V(x, y - 0.03, 2.12), (1.14, 0.26, 0.09), "white", S, bevel=0.01)
    f.box(V(x, y - 0.18, 2.47), (2.2, 0.72, 0.07), "black", S, bevel=0.02, turn=Matrix.Rotation(0.16, 4, "X"))
    f.box(V(x, y, 1.04), (0.96, 0.08, 2.06), "door", S, bevel=0.01)
    for px in (-0.22, 0.22):
        for z, high in ((0.45, 0.62), (1.12, 0.42)):
            f.box(V(x + px, y - 0.045, z), (0.32, 0.03, high), "door", S, bevel=0.012)
        f.box(V(x + px, y - 0.045, 1.68), (0.32, 0.03, 0.42), "glass", S, bevel=0.012)
    f.ball(V(x + 0.40, y - 0.09, 1.00), 0.038, "gold", S)
    f.box(V(x, y - 0.055, 0.86), (0.26, 0.02, 0.06), "gold", S, bevel=0.006)
    f.text("42", V(x, y - 0.07, 1.42), 0.13, "gold", S, STANDING, depth=0.008)
    f.box(V(x, y - 0.62, 0.02), (1.16, 0.62, 0.04), "mat", S, bevel=0.012)
    f.text("GO AWAY", V(x, y - 0.62, 0.043), 0.225, "black", S, Matrix.Identity(4), depth=0.003)
    f.lathe(V(x + 0.80, y - 0.24, 1.72), UP, [(0, 0.03), (0.02, 0.075), (0.20, 0.09), (0.21, 0.02), (0.25, 0)], "lamp", S, sides=16)
    f.box(V(x + 0.80, y - 0.16, 1.98), (0.09, 0.14, 0.03), "black", S, bevel=0.006)
    sign(f, V(-1.45, 1.75, 1.62), (0.86, 0.58), "QUIET\nZONE", "sign", "black", height=0.20, angle=-0.22, post="steel")
    sign(f, V(-1.45, 1.75, 1.15), (0.70, 0.18), "24 HOURS", "white", "red", height=0.115, angle=-0.22)
    cone(f, -0.85, 1.35, "cone", "white")
    cone(f, 1.35, 1.25, "cone", "white")
    # A flamingo for the lawn that is not here.
    f.organic(lambda blob, limb: (blob(V(1.72, 1.75, 0.62), (0.10, 0.17, 0.10)), limb(V(1.72, 1.62, 0.66), V(1.72, 1.50, 0.84), 0.035, 0.024), limb(V(1.72, 1.50, 0.84), V(1.72, 1.55, 1.00), 0.024, 0.022), limb(V(1.72, 1.55, 1.00), V(1.72, 1.46, 1.02), 0.036, 0.030)), "pink", S, voxel=0.012, smooth=3, faces=1600)
    f.lathe(V(1.72, 1.43, 1.015), V(0, -1, -0.7), [(0, 0.022), (0.06, 0.012), (0.09, 0)], "black", S, sides=10)
    for s in (-1, 1):
        f.rod(V(1.72 + s * 0.03, 1.76, 0), V(1.72 + s * 0.03, 1.76, 0.56), 0.009, "steel", S, sides=8)


def kickflip(f):
    """A quarter pipe and a rail. Not allowed here, which is the point."""
    f.materials.update({"ply": surface.plain("ply", (0.55, 0.37, 0.19), rough=0.5, grain=10, bumps=0.3, vary=0.65, stretch=(1, 8, 1)), "green": surface.plain("green", (0.20, 0.75, 0.05), rough=0.5), "pink": surface.plain("pink", (0.85, 0.06, 0.28), rough=0.45),
                        "neon": surface.glow("neon", (0.10, 0.80, 0.01)), "blue": surface.paint("blue", (0.05, 0.22, 0.62), wear=0.6), "cone": surface.plain("cone", (0.85, 0.19, 0.02), rough=0.5)})
    wide, high, deep = 2.5, 1.25, 1.25
    curve = [V(0, 1.15 + deep * math.sin(a), high * (1 - math.cos(a))) for a in [math.pi / 2 * k / 14 for k in range(15)]]
    f.sheet([[p + V(x, 0, 0.012) for p in curve] for x in (-wide / 2, -wide / 6, wide / 6, wide / 2)], "ply", S, thickness=0.024, subdivide=0)
    for x in (-wide / 2 + 0.02, 0, wide / 2 - 0.02):
        for a, b in zip(curve, curve[1:]):
            f.box(V(x, (a.y + b.y) / 2, a.z / 2), (0.04, abs(b.y - a.y) + 0.004, max(0.01, a.z)), "plank", S, bevel=0)
    f.box(V(0, 1.15 + deep + 0.32, high - 0.02), (wide, 0.62, 0.05), "ply", S, bevel=0.006)
    for x in (-1.2, 1.2):
        f.box(V(x, 1.15 + deep + 0.58, high / 2), (0.08, 0.08, high), "plank", S, bevel=0.006)
        f.rod(V(x, 1.15 + deep + 0.58, high), V(x, 1.15 + deep + 0.58, high + 0.85), 0.024, "blue", S)
    for z in (0.45, 0.85):
        f.rod(V(-1.2, 1.15 + deep + 0.58, high + z), V(1.2, 1.15 + deep + 0.58, high + z), 0.022, "blue", S)
    f.rod(V(-wide / 2, 1.15 + deep, high + 0.02), V(wide / 2, 1.15 + deep, high + 0.02), 0.030, "steel", S)
    sign(f, V(0, 1.15 + deep + 0.52, high + 0.48), (1.9, 0.62), "NO SKATING", "white", "black", height=0.26)
    f.text("YES", V(0.02, 1.15 + deep + 0.46, high + 0.44), 0.62, "neon", S, Matrix.Rotation(-0.16, 4, "Y") @ STANDING, depth=0.012)
    for s in (-1, 1):
        f.rod(V(1.62 + s * 0.0, 1.45 + s * 0.55, 0), V(1.62, 1.45 + s * 0.55, 0.46), 0.024, "blue", S)
    f.rod(V(1.62, 0.75, 0.47), V(1.62, 2.15, 0.47), 0.030, "blue", S)
    deck = V(0.62, 0.98, 0.105)
    f.box(deck, (0.24, 0.84, 0.018), "pink", S, bevel=0.008, turn=turned(1.35))
    for t in (-0.27, 0.27):
        across = turned(1.35).to_3x3()
        for s in (-1, 1):
            f.lathe(deck + across @ V(s * 0.10 - 0.016, t, -0.065), across @ V(1, 0, 0), [(0, 0.03), (0.006, 0.036), (0.028, 0.036), (0.034, 0.03)], "white", S, sides=16)
    cone(f, -1.10, 0.95, "cone", "white")
    cone(f, 1.98, 1.05, "cone", "white")
    for i, (x, color) in enumerate(((1.36, "green"), (1.24, "pink"), (1.33, "blue"))):
        f.lathe(V(x, 0.92 + 0.07 * i, 0.055), UP, [(0, 0.0342), (0.075, 0.0342)], "white", S, sides=16, closed=False)
        f.lathe(V(x, 0.92 + 0.07 * i, 0), UP, [(0, 0.033), (0.17, 0.033), (0.19, 0.018), (0.215, 0.014), (0.22, 0)], color, S, sides=16)


def lorraine(f):
    """Her bar, and the bell that ends the night."""
    f.materials.update({"top": surface.plain("top", (0.16, 0.055, 0.022), rough=0.16, grain=12, bumps=0.2, vary=0.5, stretch=(9, 1, 1)), "panel": surface.plain("panel", (0.24, 0.085, 0.035), rough=0.4, grain=12, bumps=0.4, vary=0.55, stretch=(1, 1, 9)),
                        "seat": surface.plain("seat", (0.50, 0.02, 0.02), rough=0.3, grain=40, bumps=0.3), "neon": surface.glow("neon", (0.95, 0.02, 0.07)), "blue": surface.glow("blue", (0.05, 0.62, 0.9)),
                        "green glass": surface.glow("green glass", (0.02, 0.10, 0.03), base=(0.03, 0.18, 0.06)), "brown glass": surface.glow("brown glass", (0.12, 0.045, 0.01), base=(0.2, 0.08, 0.02)), "clear glass": surface.glow("clear glass", (0.10, 0.12, 0.13), base=(0.5, 0.55, 0.58))})
    y = 1.75
    f.box(V(0, y, 0.52), (2.7, 0.55, 1.04), "panel", S, bevel=0.012)
    f.box(V(0, y - 0.04, 1.08), (2.95, 0.80, 0.075), "top", S, bevel=0.026, segments=4)
    for i in range(6):
        x = -1.125 + 0.45 * i
        f.box(V(x, y - 0.285, 0.55), (0.36, 0.03, 0.70), "top", S, bevel=0.012)
    f.rod(V(-1.35, y - 0.46, 0.17), V(1.35, y - 0.46, 0.17), 0.028, "gold", S)
    for x in (-1.2, 0, 1.2):
        f.rod(V(x, y - 0.46, 0.17), V(x, y - 0.26, 0.17), 0.016, "gold", S, sides=10)
    # The taps
    for i, x in enumerate((0.62, 0.78, 0.94)):
        f.rod(V(x, y, 1.1), V(x, y, 1.36), 0.022, "gold", S, sides=12)
        f.rod(V(x, y, 1.33), V(x, y - 0.12, 1.30), 0.013, "gold", S, sides=10)
        f.lathe(V(x, y, 1.36), UP, [(0, 0.013), (0.05, 0.024), (0.16, 0.030), (0.19, 0.012), (0.19, 0)], ("seat", "black", "white")[i], S, sides=14)
    f.box(V(0.78, y, 1.33), (0.44, 0.05, 0.05), "gold", S, bevel=0.014)
    rng = random.Random(4)
    for i in range(9):  # what is left of the night
        x = -1.25 + 0.155 * i + rng.uniform(-0.02, 0.02)
        kind = ("green glass", "brown glass", "clear glass")[rng.randrange(3)]
        h = rng.uniform(0.86, 1.1)
        at = V(x, y + rng.uniform(0.02, 0.18), 1.115)
        f.lathe(at + UP * 0.035, UP, [(0, 0.0408), (0.004, 0.0414), (0.078, 0.0414), (0.082, 0.0408)], "white", S, sides=16, closed=False)
        f.lathe(at + UP * 0.060, UP, [(0, 0.0418), (0.026, 0.0418)], ("seat", "black", "gold")[i % 3], S, sides=16, closed=False)
        f.lathe(at, UP, [(0, 0.040), (0.15 * h, 0.040), (0.20 * h, 0.016), (0.27 * h, 0.014), (0.28 * h, 0.017), (0.29 * h, 0)], kind, S, sides=16)
    # The bell, on a frame that nobody can miss
    for s in (-1, 1):
        f.rod(V(1.28 + s * 0.17, y + 0.05, 1.1), V(1.28 + s * 0.17, y + 0.05, 1.72), 0.018, "wood", S)
    f.rod(V(1.05, y + 0.05, 1.72), V(1.51, y + 0.05, 1.72), 0.024, "wood", S)
    f.lathe(V(1.28, y + 0.05, 1.66), V(0, 0, -1), [(0, 0.02), (0.02, 0.055), (0.10, 0.080), (0.20, 0.100), (0.25, 0.145), (0.265, 0.145), (0.25, 0.125), (0.20, 0)], "gold", S, sides=30)
    f.ball(V(1.28, y + 0.05, 1.385), 0.032, "gold", S)
    # Neon behind it
    for s in (-1, 1):
        f.rod(V(s * 1.15 - 0.1, y + 0.42, 0), V(s * 1.15 - 0.1, y + 0.42, 2.62), 0.026, "black", S)
    f.box(V(-0.1, y + 0.42, 2.26), (2.36, 0.06, 0.74), "black", S, bevel=0.02)
    f.text("LAST CALL", V(-0.1, y + 0.375, 2.29), 0.40, "neon", S, STANDING, depth=0.012)
    f.tube([V(-0.1 + math.copysign(abs(math.cos(a)) ** 0.35, math.cos(a)) * 1.10, y + 0.375, 2.26 + math.copysign(abs(math.sin(a)) ** 0.5, math.sin(a)) * 0.30) for a in [2 * math.pi * k / 48 + 0.03 for k in range(49)]], [0.012] * 49, "blue", S, sides=8)
    for x, back in ((-1.75, 1.35), (-1.12, 1.08)):  # a flight case stands on the right
        f.lathe(V(x, back, 0), UP, [(0, 0.20), (0.02, 0.20), (0.04, 0.03), (0.70, 0.03), (0.70, 0.17), (0.72, 0.185), (0.79, 0.185), (0.81, 0.16), (0.81, 0)], "seat", S, sides=26)
        f.lathe(V(x, back, 0.715), UP, [(0, 0.190), (0.028, 0.190)], "gold", S, sides=26, closed=False)


def foreman(f):
    """Danger: men at work."""
    f.materials.update({"orange": surface.paint("orange", (0.85, 0.22, 0.02), wear=0.35), "yellow": surface.paint("yellow", (0.88, 0.56, 0.02), wear=0.4), "red": surface.paint("red", (0.60, 0.03, 0.02), wear=0.3), "rust": surface.paint("rust", (0.36, 0.09, 0.03), wear=0.45, under=(0.2, 0.08, 0.04)),
                        "lamp": surface.glow("lamp", (1.0, 0.17, 0.006)), "flood": surface.glow("flood", (0.20, 0.135, 0.06), base=(0.10, 0.08, 0.05)), "cone": surface.plain("cone", (0.85, 0.19, 0.02), rough=0.5)})
    y = 1.8
    for x, angle in ((-1.05, 0.10), (1.05, -0.10)):  # barriers
        turn = turned(angle)
        r = turn.to_3x3()
        for z in (0.95, 0.60):
            f.box(V(x, y, z), (1.5, 0.045, 0.23), "white", S, bevel=0.006, turn=turn)
            for k in range(5):
                f.box(V(x, y, z) + r @ V(-0.6 + 0.3 * k, -0.006, 0), (0.13, 0.046, 0.232), "orange", S, bevel=0.003, turn=turn)
        for s in (-1, 1):
            foot = V(x, y, 0) + r @ V(s * 0.62, 0, 0)
            f.rod(foot + r @ V(0, -0.30, 0), foot + UP * 1.12, 0.020, "yellow", S, sides=10)
            f.rod(foot + r @ V(0, 0.30, 0), foot + UP * 1.12, 0.020, "yellow", S, sides=10)
            f.box(foot + UP * 1.13, (0.10, 0.08, 0.05), "black", S, bevel=0.01)
            f.ball(foot + UP * 1.24, (0.075, 0.045, 0.085), "lamp", S)
    for i, (x, z) in enumerate(((-0.24, 0.13), (0.10, 0.13), (-0.07, 0.40))):  # girders
        for dz in (-0.115, 0.115):
            f.box(V(x + 0.05, y + 0.85, z + dz), (2.9, 0.20, 0.022), "rust", S, bevel=0.003, turn=turned(0.05 * (i - 1)))
        f.box(V(x + 0.05, y + 0.85, z), (2.9, 0.022, 0.21), "rust", S, bevel=0.002, turn=turned(0.05 * (i - 1)))
    sign(f, V(0, y + 0.70, 1.95), (1.75, 0.80), "DANGER\nMEN AT WORK\nLOUDLY", "yellow", "black", height=0.19)
    for s in (-1, 1):
        f.rod(V(s * 0.80, y + 0.76, 0), V(s * 0.80, y + 0.76, 2.36), 0.030, "steel", S)
    for x, look in ((-1.95, 0.5), (1.95, -0.5)):  # lights on legs
        for k in range(3):
            a = 2 * math.pi * k / 3 + 0.4
            f.rod(V(x + math.cos(a) * 0.36, 1.7 + math.sin(a) * 0.36, 0), V(x, 1.7, 0.85), 0.015, "yellow", S, sides=8)
        f.rod(V(x, 1.7, 0.75), V(x, 1.7, 1.62), 0.020, "yellow", S, sides=10)
        turn = turned(look) @ Matrix.Rotation(0.12, 4, "X")
        f.box(V(x, 1.7, 1.72), (0.44, 0.12, 0.30), "yellow", S, bevel=0.02, turn=turn)
        f.box(V(x, 1.7, 1.72) + turn.to_3x3() @ V(0, -0.055, 0), (0.38, 0.03, 0.24), "flood", S, bevel=0.01, turn=turn)
        for k in range(5):
            f.box(V(x, 1.7, 1.72) + turn.to_3x3() @ V(-0.14 + 0.07 * k, -0.082, 0), (0.007, 0.007, 0.25), "black", S, bevel=0, turn=turn)
        for k in range(3):
            f.box(V(x, 1.7, 1.72) + turn.to_3x3() @ V(0, -0.080, -0.07 + 0.07 * k), (0.39, 0.007, 0.007), "black", S, bevel=0, turn=turn)
    cone(f, -1.35, 1.20, "cone", "white")
    cone(f, 1.86, 1.10, "cone", "white")
    f.lathe(V(1.45, 1.25, 0), UP, [(0, 0.15), (0.32, 0.17), (0.34, 0.18), (0.34, 0.15), (0.28, 0)], "steel", S, sides=24)


def choirmaster(f):
    """The window of a chapel, and enough candles to worry the insurance."""
    f.materials.update({"violet": surface.glow("violet", (0.17, 0.02, 0.60)), "rose": surface.glow("rose", (0.62, 0.015, 0.09)), "sky": surface.glow("sky", (0.01, 0.12, 0.60)), "amber": surface.glow("amber", (0.80, 0.22, 0.012)), "wax": surface.plain("wax", (0.80, 0.74, 0.60), rough=0.35, grain=12, bumps=0.3),
                        "flame": surface.glow("flame", (1.0, 0.32, 0.03)), "carpet": people.cloth("carpet", (0.30, 0.02, 0.05), bumps=1.2), "page": surface.plain("page", (0.80, 0.75, 0.62), rough=0.8)})
    y = 2.15
    rng = random.Random(2)

    def arch(x, wide, high, spring, thick, material, rim):
        way = [V(x - wide / 2, y, 0.55)] + [V(x - wide / 2, y, spring * t) for t in (0.6, 1.0)]
        way += [V(x - wide / 2 + wide / 2 * (1 - math.cos(a)) , y, spring + (high - spring) * math.sin(a)) for a in [math.pi / 2 * k / 8 for k in range(1, 9)]]
        way += [V(2 * x - p.x, p.y, p.z) for p in way[-2::-1]]
        f.tube(way, [(rim, thick)] * len(way), material, S, sides=8, up=V(0, -1, 0))
        return way

    arch(0, 1.9, 3.05, 1.75, 0.10, "stone", 0.105)
    f.box(V(0, y, 0.29), (2.3, 0.42, 0.58), "stone", S, bevel=0.03)
    f.box(V(0, y - 0.05, 0.60), (2.45, 0.50, 0.09), "stone", S, bevel=0.02)
    colors = ("violet", "rose", "sky", "amber")
    inside = lambda px, pz: abs(px) < 0.84 and (pz < 1.75 or math.hypot(px / 0.86, (pz - 1.75) / 1.20) < 1)
    for i in range(7):
        for k in range(9):
            px, pz = -0.75 + 0.25 * i, 0.80 + 0.27 * k
            if inside(px + math.copysign(0.09, px) if px else px, pz + 0.10):
                f.box(V(px, y, pz), (0.222, 0.03, 0.242), colors[(i * 3 + k * 5 + rng.randrange(2)) % 4], S, bevel=0.004)
    board(f, [(-0.93, 0.6), (0.93, 0.6)] + [(0.93 * math.cos(a), 1.75 + 1.28 * math.sin(a)) for a in [math.pi * k / 16 for k in range(17)]], y + 0.02, y + 0.05, "black", bevel=0.002)
    f.lathe(V(0, y - 0.03, 2.05), V(0, -1, 0), [(0, 0.34), (0.03, 0.34), (0.03, 0.29), (0, 0.29)], "stone", S, sides=36, closed=False)
    f.lathe(V(0, y - 0.03, 2.05), V(0, -1, 0), [(0, 0.29), (0.012, 0.29), (0.012, 0)], "amber", S, sides=36)
    for x in (-1.45, 1.22):  # stands with candles, clear of the rail
        f.lathe(V(x, 1.75, 0), UP, [(0, 0.24), (0.03, 0.24), (0.07, 0.09), (0.12, 0.035), (0.60, 0.026), (0.64, 0.055), (0.68, 0.026), (1.25, 0.026), (1.27, 0.0)], "gold", S, sides=22)
        f.tube([V(x + math.cos(a) * 0.40, 1.75, 1.42 - math.sin(a) * 0.24) for a in [math.pi * k / 12 for k in range(13)]], [0.017] * 13, "gold", S, sides=10)
        for i in range(5):
            px = x - 0.40 + 0.20 * i
            z = 1.42 - math.sqrt(max(0, 1 - ((px - x) / 0.40) ** 2)) * 0.24
            f.rod(V(px, 1.75, z), V(px, 1.75, 1.47), 0.012, "gold", S, sides=8)
            f.lathe(V(px, 1.75, 1.47), UP, [(0, 0.02), (0.02, 0.052), (0.028, 0.052), (0.028, 0)], "gold", S, sides=16)
            candle(f, V(px, 1.75, 1.49), 0.17 + 0.05 * ((i * 3) % 4) / 3 + (0.08 if i == 2 else 0), "wax", "flame")
    for i in range(11):  # and the rest on the floor
        x = -1.18 + 0.215 * i + rng.uniform(-0.04, 0.04)
        candle(f, V(x, 1.45 + rng.uniform(-0.12, 0.10), 0), rng.uniform(0.10, 0.34), "wax", "flame", radius=rng.uniform(0.030, 0.046))


def goldie(f):
    """Success, in case you missed it."""
    f.materials.update({"gold": surface.metal("gold", (0.92, 0.49, 0.10), rough=0.2), "velvet": people.cloth("velvet", (0.36, 0.01, 0.05), bumps=0.6), "marble": surface.plain("marble", (0.80, 0.78, 0.74), rough=0.12, grain=5, bumps=0.05, vary=0.7), "bulb": surface.glow("bulb", (1.0, 0.48, 0.12)), "note": people.cloth("note", (0.20, 0.46, 0.20), bumps=0.3), "ruby": surface.glow("ruby", (0.8, 0.02, 0.10))})
    y = 2.0
    f.box(V(0, y, 0.10), (2.8, 0.75, 0.20), "marble", S, bevel=0.02)
    f.box(V(0, y + 0.04, 0.29), (2.56, 0.55, 0.18), "marble", S, bevel=0.02)
    for z, wide, front in ((0.185, 2.8, 0.376), (0.365, 2.56, 0.236)):
        f.box(V(0, y - front, z), (wide - 0.03, 0.012, 0.020), "gold", S, bevel=0.003)
    f.text("GOLDIE", V(0, y + 0.03, 0.93), 0.68, "gold", S, STANDING @ Matrix.Diagonal((1, 1.75, 1, 1)), depth=0.07)  # as tall as they are
    for i in range(27):
        a = i / 26
        x = -1.22 + 2.44 * a
        z = 1.72 + 0.34 * math.sin(math.pi * a)
        f.ball(V(x, y - 0.02, z), 0.036, "bulb", S, detail=(12, 8))
    f.tube([V(-1.22 + 2.44 * k / 26, y + 0.02, 1.72 + 0.34 * math.sin(math.pi * k / 26)) for k in range(27)], [(0.055, 0.03)] * 27, "gold", S, sides=8, up=V(0, -1, 0))
    for s in (-1, 1):
        f.rod(V(s * 1.22, y + 0.02, 0.2), V(s * 1.22, y + 0.02, 1.74), 0.045, "gold", S)
        f.lathe(V(s * 1.22, y + 0.02, 1.74), UP, [(0, 0.05), (0.03, 0.09), (0.10, 0.10), (0.19, 0.05), (0.22, 0)], "ruby", S, sides=20)
        # A pile of bars, and money on top
        px, py = (1.68, 1.42) if s > 0 else (1.36, 0.98)  # not on the steps to the drums
        for row in range(4):
            for k in range(4 - row):
                f.box(V(px + (k - (3 - row) / 2) * 0.155, py, 0.045 + 0.088 * row), (0.145, 0.32, 0.084), "gold", S, bevel=0.010, taper=(0.76, 0.88))
        f.box(V(px, py, 0.41), (0.17, 0.09, 0.07), "note", S, bevel=0.004, turn=turned(0.4 * s + 1.2))
    for x in (-0.80, 0.80):  # and a rope, so that nobody comes near
        f.lathe(V(x, 1.35, 0), UP, [(0, 0.16), (0.03, 0.15), (0.05, 0.028), (0.86, 0.024), (0.88, 0.04), (0.92, 0.05), (0.96, 0.04), (0.98, 0)], "gold", S, sides=22)
    f.tube([V(-0.80 + 1.6 * t, 1.35, 0.86 - 0.34 * math.sin(math.pi * t)) for t in [k / 16 for k in range(17)]], [0.028] * 17, "velvet", S, sides=12)


def headliner(f):
    """The other end of the signal."""
    f.materials.update({"hull": surface.plain("hull", (0.005, 0.006, 0.013), rough=0.62, grain=20, bumps=0.4), "signal": surface.glow("signal", (0.05, 0.62, 1.0)), "alarm": surface.glow("alarm", (1.0, 0.24, 0.01)), "chrome": surface.metal("chrome", (0.55, 0.60, 0.70), rough=0.16)})
    y = 2.2
    middle, look = V(0, y, 2.15), V(0, -0.86, 0.50).normalized()
    f.lathe(middle - look * 0.42, look, [(0, 0.05), (0.02, 0.40), (0.10, 0.80), (0.24, 1.14), (0.40, 1.36), (0.42, 1.36), (0.27, 1.12), (0.14, 0.78), (0.06, 0.40), (0.04, 0)], "hull", S, sides=56)
    for r, along in ((0.44, 0.075), (0.80, 0.155), (1.12, 0.283), (1.36, 0.425)):
        around = turned_to_axis(look)
        f.tube([middle - look * (0.42 - along) + around @ V(math.cos(a) * r, math.sin(a) * r, 0) for a in [2 * math.pi * k / 56 for k in range(57)]], [0.014] * 57, "signal", S, sides=8)
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.5
        f.rod(middle - look * 0.02 + turned_to_axis(look) @ V(math.cos(a) * 1.32, math.sin(a) * 1.32, 0), middle + look * 0.75, 0.014, "chrome", S, sides=8)
    f.ball(middle + look * 0.78, 0.085, "alarm", S)
    for s in (-1, 1):  # the tower
        for d in (-0.32, 0.32):
            f.rod(V(s * 0.62, y + 0.35 + d, 0), V(s * 0.16, y + 0.35 + d * 0.4, 1.85), 0.030, "chrome", S, sides=10)
        for z in (0.35, 0.80, 1.25):
            w = 0.62 - 0.46 * z / 1.85
            f.rod(V(-w, y + 0.10, z), V(w, y + 0.10, z), 0.016, "chrome", S, sides=8)
    f.box(V(0, y + 0.35, 1.80), (0.44, 0.34, 0.24), "hull", S, bevel=0.03)
    rng = random.Random(9)
    for x, high in ((1.08, 0.66), (1.42, 1.02), (1.80, 1.55), (2.16, 1.20)):  # and what it says
        f.box(V(x, 1.85, high / 2), (0.28, 0.28, high), "hull", S, bevel=0.015)
        for k in range(int(high / 0.09) - 1):
            w = rng.uniform(0.05, 0.22)
            f.box(V(x, 1.705, 0.10 + 0.09 * k), (w, 0.012, 0.035), "alarm" if k == int(high / 0.09) - 2 else "signal", S, bevel=0.003)
    for i in range(4):
        s = (-1) ** i
        f.tube([V(s * (1.4 + 0.1 * i), 1.75, 0.03), V(s * (0.95 + 0.05 * i), 1.50 - 0.05 * i, 0.03), V(s * 0.5, 1.85, 0.03), V(s * 0.3, 2.3, 0.03)], [0.022] * 4, "black", S, sides=8, smooth_path=3)


def protello(f):
    """His family: a wall of televisions and amplifiers."""
    f.materials.update({"paint": surface.paint("paint", (0.80, 0.16, 0.02)), "cream": surface.paint("cream", (0.72, 0.62, 0.42), wear=0.45), "teal": surface.paint("teal", (0.05, 0.30, 0.32), wear=0.45), "grille": surface.grille("grille", (0.16, 0.13, 0.09), scale=60), "screen": surface.glow("screen", (0.004, 0.05, 0.07), base=(0.005, 0.02, 0.025)),
                        "face": surface.glow("face", (0.05, 0.85, 1.0)), "lamp": surface.glow("lamp", (1.0, 0.30, 0.03))})

    def television(at, wide, high, material, mood, angle=0.0):
        turn = turned(angle)
        r = turn.to_3x3()
        f.box(at, (wide, 0.46, high), material, S, bevel=0.035, segments=4, turn=turn)
        f.pillow(at + r @ V(-wide * 0.09, -0.215, 0), (wide * 0.36, 0.05, high * 0.39), "screen", S, turn=turn)
        for k in range(2):
            f.lathe(at + r @ V(wide * 0.39, -0.23, high * (0.26 - 0.20 * k)), r @ V(0, -1, 0), [(0, 0.034), (0.03, 0.028), (0.03, 0)], "steel", S, sides=16)
        for k in range(4):
            f.box(at + r @ V(wide * 0.39, -0.232, -high * (0.10 + 0.07 * k)), (wide * 0.12, 0.01, 0.012), "black", S, bevel=0, turn=turn)
        front = lambda x, z: at + r @ V(-wide * 0.09 + x * wide * 0.36, -0.268 + 0.03 * (x * x + z * z), z * high * 0.39)
        for s in (-1, 1):
            if mood == "asleep":
                f.tube([front(s * 0.42 + 0.17 * t, 0.12 - 0.08 * (1 - t * t)) for t in (-1, -0.5, 0, 0.5, 1)], [0.010] * 5, "face", S, sides=8)
            elif mood == "angry":
                f.tube([front(s * 0.62, 0.42), front(s * 0.20, 0.14)], [0.014] * 2, "face", S, sides=8)
            else:
                f.ball(front(s * 0.40, 0.20), (0.030, 0.008, 0.045), "face", S, turn=turn)
        smile = {"happy": 0.24, "angry": 0.16, "asleep": 0.0}[mood]
        f.tube([front(0.5 * t, -0.34 + smile * t * t) for t in (-1, -0.6, -0.2, 0.2, 0.6, 1)], [0.011] * 6, "face", S, sides=8)

    def amplifier(at, wide, high, angle=0.0):
        turn = turned(angle)
        r = turn.to_3x3()
        f.box(at, (wide, 0.42, high), "paint", S, bevel=0.03, segments=3, turn=turn)
        f.box(at + r @ V(0, -0.20, -high * 0.10), (wide * 0.90, 0.04, high * 0.70), "grille", S, bevel=0.01, turn=turn)
        f.box(at + r @ V(0, -0.20, high * 0.37), (wide * 0.90, 0.04, high * 0.14), "cream", S, bevel=0.008, turn=turn)
        for k in range(5):
            f.lathe(at + r @ V(wide * (-0.34 + 0.13 * k), -0.22, high * 0.37), r @ V(0, -1, 0), [(0, 0.022), (0.025, 0.018), (0.025, 0)], "black", S, sides=14)
        f.ball(at + r @ V(wide * 0.36, -0.222, high * 0.37), 0.018, "lamp", S, detail=(12, 8))

    y = 1.95
    amplifier(V(-1.30, y, 0.50), 1.0, 1.0, 0.12)
    amplifier(V(1.30, y, 0.50), 1.0, 1.0, -0.12)
    television(V(-0.34, y + 0.05, 0.31), 0.78, 0.62, "cream", "asleep")
    television(V(0.42, y + 0.05, 0.27), 0.68, 0.54, "teal", "happy", -0.05)
    television(V(-1.38, y, 1.30), 0.76, 0.60, "teal", "angry", 0.16)
    television(V(1.28, y, 1.32), 0.82, 0.64, "cream", "happy", -0.16)
    television(V(-0.48, y + 0.08, 0.92), 0.70, 0.58, "paint", "happy", 0.06)
    television(V(0.34, y + 0.08, 0.86), 0.80, 0.62, "cream", "angry", -0.04)
    television(V(-0.05, y + 0.10, 1.52), 0.86, 0.68, "teal", "asleep", 0.03)
    television(V(-1.26, y + 0.02, 1.81), 0.52, 0.42, "cream", "happy", 0.10)
    television(V(1.10, y + 0.02, 1.86), 0.56, 0.44, "paint", "angry", -0.12)
    for x, z in ((-0.05, 1.86), (1.10, 2.08), (-1.26, 2.02)):
        for s in (-1, 1):
            f.rod(V(x, y + 0.1, z), V(x + s * 0.24, y + 0.1, z + 0.42), 0.007, "steel", S, sides=6)
            f.ball(V(x + s * 0.24, y + 0.1, z + 0.42), 0.016, "steel", S, detail=(10, 6))


def chopula(f):
    """Home, wherever he opens it."""
    f.materials.update({"casket": surface.plain("casket", (0.060, 0.020, 0.012), rough=0.2, grain=10, bumps=0.25, vary=0.5, stretch=(1, 1, 7)), "satin": people.cloth("satin", (0.42, 0.01, 0.03), bumps=0.5, rough=0.4), "wax": surface.plain("wax", (0.36, 0.02, 0.02), rough=0.35, grain=12, bumps=0.3), "flame": surface.glow("flame", (1.0, 0.30, 0.03)), "moss": surface.plain("moss", (0.10, 0.16, 0.05), rough=0.95, grain=30, bumps=2.0),
                        "eye": surface.glow("eye", (1.0, 0.03, 0.02))})
    y = 2.0
    shape = [(-0.30, 0.0), (0.30, 0.0), (0.58, 1.75), (0.32, 2.45), (-0.32, 2.45), (-0.58, 1.75)]
    lean = Matrix.Translation(V(0, y, 0)) @ Matrix.Rotation(-0.10, 4, "X")

    grow = lambda by: [((x * by), 1.2 + (z - 1.2) * (1 + (by - 1) * 0.5)) for x, z in shape]
    board(f, shape, 0.16, 0.22, "casket", lean)
    for i in range(6):  # the sides
        (ax, az), (bx, bz) = shape[i], shape[(i + 1) % 6]
        length = math.hypot(bx - ax, bz - az)
        turn = Matrix.Rotation(-math.atan2(bz - az, bx - ax), 4, "Y")
        f.box(lean @ V((ax + bx) / 2, 0, (az + bz) / 2), (length + 0.05, 0.42, 0.06), "casket", S, bevel=0.012, turn=lean.to_3x3().to_4x4() @ turn)
        f.box(lean @ V((ax + bx) / 2, -0.205, (az + bz) / 2), (length + 0.03, 0.02, 0.03), "gold", S, bevel=0.004, turn=lean.to_3x3().to_4x4() @ turn)
    for row in range(8):  # a padded lining
        for k in range(4):
            z = 0.22 + 0.285 * row
            wide = 0.30 + 0.28 * min(1, z / 1.75) if z < 1.75 else 0.58 - 0.26 * (z - 1.75) / 0.7
            f.ball(lean @ V((k - 1.5) / 2 * wide * 0.98, 0.15, z), (wide * 0.31, 0.055, 0.185), "satin", S, detail=(16, 10), turn=lean.to_3x3().to_4x4())
    lid = Matrix.Translation(V(1.12, y + 0.18, 0)) @ Matrix.Rotation(-0.55, 4, "Z") @ Matrix.Rotation(-0.16, 4, "X")
    board(f, shape, -0.04, 0.03, "casket", lid)
    board(f, [(x * 0.86, 1.2 + (z - 1.2) * 0.92) for x, z in shape], -0.055, -0.03, "gold", lid, bevel=0.006)
    board(f, [(x * 0.82, 1.2 + (z - 1.2) * 0.90) for x, z in shape], -0.062, -0.03, "casket", lid, bevel=0.006)
    f.text("DO NOT\nDISTURB", lid @ V(0, -0.066, 1.62), 0.135, "gold", S, lid.to_3x3().to_4x4() @ STANDING, depth=0.005)

    def grave(x, back, high, words, angle):
        turn = turned(angle)
        r = turn.to_3x3()
        place = Matrix.Translation(V(x, back, 0)) @ turn
        w = 0.29
        board(f, [(-w, 0), (w, 0), (w, high - w)] + [(w * math.cos(a), high - w + w * math.sin(a)) for a in [math.pi * k / 12 for k in range(1, 12)]] + [(-w, high - w)], -0.075, 0.075, "stone", place, bevel=0.018)
        for i, line in enumerate(words):
            f.text(line, V(x, back, high - 0.32 - 0.13 * i) + r @ V(0, -0.080, 0), 0.105, "black", S, turn @ STANDING, depth=0.004)
        for k in range(5):
            f.ball(V(x, back, 0.0) + r @ V(-0.28 + 0.14 * k, -0.10, 0), (0.10, 0.07, 0.045), "moss", S, detail=(12, 8))

    grave(-1.22, 1.75, 0.95, ("R.I.P.", "MY LAST", "RIVAL"), 0.22)
    grave(-1.90, 1.95, 0.78, ("R.I.P.", "YOU?"), 0.35)
    rng = random.Random(8)
    for i in range(12):
        x = (-0.98 + 0.13 * i) if i < 4 else (0.40 + 0.17 * (i - 4))
        candle(f, V(x + rng.uniform(-0.03, 0.03), 1.42 + rng.uniform(-0.12, 0.10), 0), rng.uniform(0.10, 0.36), "wax", "flame", radius=rng.uniform(0.028, 0.044))
    # A friend on top of the lid
    top = lid @ V(0.0, 0, 2.40)
    f.organic(lambda blob, limb: (blob(top + UP * 0.10, (0.055, 0.045, 0.085)), blob(top + V(0, -0.02, 0.20), 0.050), limb(top + V(-0.03, -0.02, 0.23), top + V(-0.045, -0.02, 0.30), 0.018, 0.004), limb(top + V(0.03, -0.02, 0.23), top + V(0.045, -0.02, 0.30), 0.018, 0.004)), "black", S, voxel=0.008, smooth=2, faces=900)
    for s in (-1, 1):
        f.sheet([[top + V(s * a, 0.03, b) for a, b in ((0.04, 0.17), (0.17, 0.26), (0.34, 0.20))], [top + V(s * a, 0.03, b) for a, b in ((0.04, 0.05), (0.15, 0.10), (0.30, 0.04))]], "black", S, thickness=0.006, subdivide=1)
        f.ball(top + V(s * 0.019, -0.066, 0.21), 0.009, "eye", S, detail=(8, 6))


def fyre(f):
    """His office. Please sign at the bottom."""
    f.materials.update({"rock": surface.plain("rock", (0.075, 0.058, 0.052), rough=0.85, grain=7, bumps=2.2, vary=0.4), "lava": surface.glow("lava", (0.15, 0.008, 0.0), base=(0.1, 0.02, 0.0)), "flame": surface.fire("flame", 1.50, 2.12), "heart": surface.fire("heart", 1.62, 2.30), "paper": surface.plain("paper", (0.72, 0.60, 0.38), rough=0.8, grain=9, bumps=0.4, vary=0.7),
                        "ink": surface.plain("ink", (0.03, 0.012, 0.010), rough=0.5), "wax": surface.plain("wax", (0.55, 0.01, 0.015), rough=0.25), "horn": surface.plain("horn", (0.42, 0.34, 0.24), rough=0.4, grain=10, bumps=0.7, vary=0.4)})
    y = 2.1
    rng = random.Random(5)
    for s in (-1, 1):  # pillars with a fire on top
        x = s * 1.36
        for k in range(4):
            w = 0.42 - 0.045 * k
            f.box(V(x + rng.uniform(-0.03, 0.03), y, 0.17 + 0.34 * k), (w, w, 0.33), "rock", S, bevel=0.035, turn=turned(rng.uniform(-0.25, 0.25)))
            f.box(V(x, y, 0.34 * (k + 1)), (w * 0.86, w * 0.86, 0.05), "lava", S, bevel=0.005, turn=turned(0.1))
        f.lathe(V(x, y, 1.38), UP, [(0, 0.10), (0.05, 0.20), (0.16, 0.29), (0.19, 0.29), (0.15, 0.24), (0.12, 0)], "steel", S, sides=26)
        for k in range(11):
            a, r = 2.4 * k, 0.055 * math.sqrt(k)
            h = 0.52 * (1 - r / 0.26) + rng.uniform(0.06, 0.16)
            at = V(x + math.cos(a) * r, y + math.sin(a) * r, 1.50)
            f.tube([at, at + V(0.03 * math.sin(k), 0, h * 0.35), at + V(-0.03 * math.cos(k), 0, h * 0.70), at + V(0.02, 0, h)], [0.055, 0.050, 0.026, 0.003], "heart" if k < 4 else "flame", S, sides=10, smooth_path=2)
    # The contract, on a frame of horns
    rows = [[V(-0.62 + 1.24 * t, y + 0.10 + 0.05 * math.sin(3 * t + z), 0.42 + 1.95 * z) for t in [i / 8 for i in range(9)]] for z in [k / 10 for k in range(11)]]
    f.sheet(rows, "paper", S, thickness=0.016)
    for z in (0.40, 2.38):
        f.rod(V(-0.74, y + 0.10, z), V(0.74, y + 0.10, z), 0.050, "paper", S)
        for s in (-1, 1):
            f.ball(V(s * 0.78, y + 0.10, z), 0.062, "gold", S)
    for s in (-1, 1):
        f.tube([V(s * 0.86, y + 0.2, 0), V(s * 0.98, y + 0.2, 0.9), V(s * 0.95, y + 0.2, 1.9), V(s * 0.74, y + 0.18, 2.45), V(s * 0.90, y + 0.12, 2.95)], [0.10, 0.085, 0.072, 0.055, 0.008], "horn", S, sides=14, smooth_path=3)
    face = y + 0.062
    f.text("CONTRACT", V(0, face, 2.14), 0.185, "ink", S, STANDING, depth=0.012)
    for k in range(7):
        w = (0.98, 0.90, 1.0, 0.84, 0.96, 0.72, 0.92)[k]
        f.box(V((w - 1.0) / 2, face + 0.012, 1.90 - 0.105 * k), (w, 0.016, 0.026), "ink", S, bevel=0.002)
    f.text("1 SOUL", V(-0.22, face, 1.06), 0.13, "ink", S, STANDING, depth=0.012)
    f.text("SIGN HERE", V(-0.20, face, 0.66), 0.095, "wax", S, STANDING, depth=0.012)
    f.box(V(-0.10, face + 0.01, 0.77), (0.80, 0.016, 0.012), "ink", S, bevel=0.001)
    f.lathe(V(0.40, y + 0.075, 0.92), V(0, -1, 0), [(0, 0.115), (0.03, 0.105), (0.04, 0.075), (0.032, 0)], "wax", S, sides=22)
    for i in range(7):  # those who signed
        x = -0.95 + 0.30 * i + rng.uniform(-0.05, 0.05)
        a = rng.uniform(-0.9, 0.9)
        r = turned(a).to_3x3()
        at = V(x, 1.52 + rng.uniform(-0.12, 0.12), 0.045)
        f.rod(at - r @ V(0.17, 0, 0), at + r @ V(0.17, 0, 0), 0.042, "paper", S, sides=14)
        f.lathe(at - r @ V(0.012, 0, 0), r @ V(1, 0, 0), [(0, 0.046), (0.024, 0.046)], "wax", S, sides=14, closed=False)


def _bricks(name):
    def make(s):
        place = s.node("ShaderNodeTexCoord")
        turn = s.node("ShaderNodeMapping")
        turn.inputs["Rotation"].default_value = (math.pi / 2, 0, 0)
        s.link(place.outputs["Object"], turn.inputs["Vector"])
        wall = s.node("ShaderNodeTexBrick")
        for key, value in {"Color1": (0.150, 0.036, 0.022, 1), "Color2": (0.225, 0.060, 0.034, 1), "Mortar": (0.20, 0.185, 0.165, 1), "Scale": 4.6, "Mortar Size": 0.022, "Brick Width": 0.5, "Row Height": 0.25}.items():
            wall.inputs[key].default_value = value
        s.link(turn.outputs[0], wall.inputs["Vector"])
        s.finish(wall.outputs[0], 0.0, 0.85, height=s.math("ADD", s.math("MULTIPLY", s.math("SUBTRACT", 1.0, wall.outputs[1]), 0.8), s.math("MULTIPLY", s.noise(30, 5), 0.3)))
    return surface.keep(name, make)


def turned_to_axis(axis):
    return axis.to_track_quat("Z", "Y").to_matrix()


ASIDE = {"goldie": (0.86, 0), "headliner": (0.55, 0), "choirmaster": (-0.28, 0), "protello": (0.12, -0.32), "fyre": (-0.46, 0)}  # what the venue has there: steps, rails, lamps


def build(name, bones):
    f = Figure(f"{name}-set", bones)
    bones.add(S, Matrix.Identity(4))
    f.materials = usual()
    globals()[name](f)
    for part in f.parts:
        part.data.transform(Matrix.Translation(V(*ASIDE.get(name, (0, 0)), 0)))
    return f
