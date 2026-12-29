"""The Choirmaster, who carries his organ with him."""
import math

from mathutils import Matrix

import clothes
import guitars
import people
import surface
from kit import Figure, V


SKIN = (0.603, 0.348, 0.273)


def build(bones):
    f = Figure("choirmaster", bones)
    f.head_size = (1.26, 0.056)
    f.most_triangles = 77_200  # or the file is too large
    f.materials = {
        "skin": people.skin(SKIN, rough=0.74, bumps=0.35),
        "hair": people.hair((0.20, 0.18, 0.20), light=2.2),
        "robe": people.cloth("robe", (0.115, 0.018, 0.16), bumps=0.6, vary=0.6, damask=(0.30, 0.10, 0.28), wear=0.55),
        "linen": people.cloth("linen", (0.54, 0.62, 0.76), bumps=0.8, vary=0.85),
        "shoes": surface.leather("shoes", (0.055, 0.026, 0.016), rough=0.55, worn=0.7),
        "sash": people.cloth("sash", (0.50, 0.30, 0.07), bumps=0.8, vary=0.7),
        "gold": surface.metal("gold", (0.80, 0.52, 0.15), rough=0.22),
        "pipe": surface.metal("pipe", (0.72, 0.66, 0.54), rough=0.20),
        "dark": surface.plain("dark", (0.006, 0.005, 0.008), rough=0.8),
        "wood": surface.plain("wood", (0.13, 0.05, 0.022), rough=0.4, grain=40, bumps=0.6, stretch=(1, 1, 9)),
        "holy": surface.glow("holy", (0.55, 0.20, 1.0)),
        "boots": surface.leather("boots", (0.016, 0.015, 0.018), rough=0.28),
        **people.eyes(iris=(0.30, 0.10, 0.60), size=0.50, glow=(0.42, 0.13, 0.85)),
    }
    head = people.Head(f)
    at = head.at
    head.face(soft=40, creases=0.45, full=0.45, modelled=0.85, lines=1.0, contour=0.75, bald=1.0, seed=5, wide=0.93, long=1.12, crown=1.03, nose=1.10, nostrils=0.95, hook=4.5, cheeks=0.88, bones=1.00, chin=0.95, jaw=0.86, neck=37, cords=0.6, brow=1.10, ears=1.08, age=0.6, smile=-5.5, mouth=26, lips=0.40, eye=16.5, upper=6.0, lower=4.6, angry=0.85, slant=0.8,
              lip_color=(0.30, 0.10, 0.10), tone=SKIN, stubble=(0.26, 0.19, 0.20), blush=0.8)
    head.look()
    head.brows("hair", thick=1.25, angry=1.05, high=2.0, arch=3.5, long=1.05, wild=0.7)

    for row in range(3):  # a bald top, and a neat ring around it
        n = 21
        for i in range(n):
            a = 1.90 + (2 * math.pi - 3.80) * (i + 0.5 * (row % 2)) / (n - 0.5)
            odd = math.sin(i * 7.1 + row * 3.3)
            head.tuft((82 * math.sin(a), 15 - 100 * math.cos(a), 46 - row * 14 + 4 * odd), (0.45 * math.cos(a) * math.copysign(1, math.sin(a)), 0.55 * abs(math.sin(a)), -1), 50 - 5 * row + 7 * odd, 5.4, 2.5, lift=(0.5, 3.0 + 1.5 * row, 4.0 + 1.5 * row, 3.0 + 3 * odd), bend=(0.2 * odd, 0.2 * math.cos(i), 0.25), seed=i + row * n + 2, around=8, rows=9, steps=6, taper=(0.9, 1.0, 0.12))

    for i in range(15):  # and the last ones, combed back with care
        x, odd = -38 + 5.4 * i, math.sin(i * 2.1)
        head.tuft((x, -34 + 0.012 * x * x + 9 * odd, 104), (0.16 * math.sin(i * 1.7), 1, 0), 84 + 16 * math.sin(i * 3.1), 1.25, 0.6, lift=(0.1, 0.9, 1.2, 0.8), bend=(0.35 * math.sin(i * 1.3), 0, 0), seed=130 + i, around=5, rows=9, steps=8, taper=(0.5, 1.0, 0.0), ridges=0)
    for s in (-1, 1):  # and a little in front of the ears
        for i in range(5):
            head.tuft((s * 80, -22 + 6.5 * i, 46 - 3 * (i % 2)), (0, 0.15 + 0.05 * i, -1), 44 - 6 * i, 4.6, 2.2, lift=(0.5, 2.8, 3.0, 1.0), seed=90 + i, around=7, rows=8, steps=6, taper=(0.9, 1.0, 0.1))
        for i in range(4):  # over the ears
            head.tuft((s * 81, 6 + 9 * i, 50 - 2 * i), (0, 1, -0.35), 46, 5.4, 2.6, lift=(0.5, 3.5, 5.0, 5.0), bend=(0, 0, -0.5), seed=100 + i, around=7, rows=8, steps=6, taper=(0.9, 1.0, 0.1))

    front = people.torso(f, None, big=1.04, hem=-0.02)
    body = people.spine(f)
    chest, neck, root, shoulder = (bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))
    follow = people.skirt(f, "robe", root.z + 0.02, 0.055, 0.160, 0.126, flare=1.66, folds=15, legs=0.85, fold=0.085, behind=0.45)

    # The surplice, with a lace edge
    _, sewn, on = clothes.top(f, "linen", people.shape(f, big=1.12, hem=0.02, shoulders=1.00, collar=0.0), wide=(0.080, 0.076, 0.066, 0.046), folds=2.15, faces=11500)
    people.skirt(f, "linen", root.z + 0.06, root.z - 0.17, 0.160, 0.127, flare=1.32, folds=14, legs=0.35, fold=0.06, hem=0.022)
    # A sash where the surplice is sewn together
    for k, up in enumerate((-0.010, 0.004, 0.017)):
        way = []
        for k_ in range(48):
            a = 2 * math.pi * k_ / 48
            out = V(math.sin(a), -math.cos(a), 0)
            way.append(on(V(0, chest.y + 0.012, root.z + 0.066 + up + 0.003 * math.sin(2 * a + 1.7 * k)) + out * 0.4, -out)[0])
        for _ in range(3):  # it is tight, and lies over the folds
            way = [(way[i - 1] + way[i] * 2 + way[(i + 1) % 48]) / 4 for i in range(48)]
        f.tube([p + (p - V(0, chest.y + 0.012, p.z)).normalized() * 0.0035 for p in way + way[:1]], [(0.0052, 0.0088)] * 49, "sash", sewn, sides=8, up=V(0, 0, 1), closed=False)
    # A stole of gold and purple
    for s in (-1, 1):
        way = [V(s * 0.062, chest.y + 0.060, neck.z - 0.012), V(s * 0.080, chest.y - 0.020, neck.z - 0.004)]
        way += [front(s * x, z, out) for x, z, out in ((0.078, shoulder.z - 0.005, 0.020), (0.066, chest.z + 0.02, 0.026), (0.062, root.z + 0.12, 0.026), (0.062, root.z + 0.03, 0.036))]
        way += [V(s * 0.066, chest.y - 0.186, root.z - 0.10), V(s * 0.070, chest.y - 0.205, root.z - 0.26)]
        weights = lambda p: follow(p) if p.z < root.z else body(p)
        f.tube(way, [(0.032, 0.0055)] * len(way), "robe", weights, sides=12, smooth_path=2, up=V(0, -1, 0))
        for edge in (-1, 1):
            f.tube([p + V(edge * 0.029, -0.003, 0.010 if p == way[-1] else 0) for p in way], [0.0042] * len(way), "gold", weights, sides=8, smooth_path=2)
        end = way[-1] + V(0, -0.008, 0.045)
        f.ball(end + V(-0.008, 0, -0.016), (0.0105, 0.004, 0.0080), "gold", weights, detail=(14, 8))  # a note
        f.box(end + V(0.001, 0, 0.006), (0.0040, 0.005, 0.048), "gold", weights, bevel=0.001)
        f.box(end + V(0.009, 0, 0.022), (0.0190, 0.005, 0.0085), "gold", weights, bevel=0.002, turn=Matrix.Rotation(0.5, 4, "Y"))

    # A band of the same cloth around each sleeve, with gold along it, and a clasp that holds the stole
    for side in "LR":
        for edge in clothes.around_arm(f, side, on, 0.50, 0.74, "robe", sewn, out=0.0048, count=44, rows=9):
            f.tube(edge, [0.0034] * len(edge), "gold", sewn, sides=6, closed=False)
    for i in range(7):  # buttons down the front
        z = chest.z + 0.085 - 0.036 * i
        f.ball(on(V(0, chest.y - 0.4, z), V(0, 1, 0), 0.0015)[0], (0.0062, 0.0046, 0.0062), "gold", sewn, detail=(10, 6))
    for s in (-1, 1):  # and the cloth beside them is in pleats
        for x in (0.013, 0.022, 0.031):
            f.tube([on(V(s * x, chest.y - 0.4, z), V(0, 1, 0), 0.0006)[0] for z in [root.z + 0.095 + (chest.z + 0.095 - root.z - 0.095) * k / 12 for k in range(13)]], [0.0019] * 13, "linen", sewn, sides=5)
    chain = [on(V(0.052 * u, chest.y - 0.4, chest.z + 0.050 - 0.020 * (1 - u * u)), V(0, 1, 0), 0.012)[0] for u in [k / 6 - 1 for k in range(13)]]
    for k, p in enumerate(chain):
        f.ball(p, (0.0052, 0.0036, 0.0036) if k % 2 else (0.0036, 0.0036, 0.0052), "gold", sewn, detail=(8, 5))
    for s in (-1, 1):
        f.lathe(chain[0 if s < 0 else -1] + V(s * 0.006, 0.002, 0), V(0, -1, 0), [(0, 0.0150), (0.004, 0.0150), (0.006, 0.0115), (0.007, 0.0090), (0.0075, 0)], "gold", sewn, sides=16)
        f.ball(chain[0 if s < 0 else -1] + V(s * 0.006, -0.0055, 0), (0.0066, 0.0040, 0.0066), "sash", sewn, detail=(10, 6))

    # The ruff: the higher the note, the wider the collar.
    waves = 17
    rows = []
    for r, amp in ((0.058, 0.002), (0.080, 0.011), (0.108, 0.016), (0.128, 0.018)):
        rows.append([V(math.sin(a) * r, neck.y + 0.002 - math.cos(a) * r * 0.98, neck.z + 0.004 + amp * math.sin(a * waves) + (r - 0.058) * 0.12) for a in [2 * math.pi * k / 136 for k in range(137)]])
    f.sheet(rows, "linen", "Chest_M", thickness=0.004, subdivide=0)
    f.tube([p + V(0, 0, 0.001) for p in rows[-1]], [0.0024] * 137, "gold", "Chest_M", sides=4, closed=False)
    f.lathe(V(0, neck.y + 0.002, neck.z - 0.028), V(0, 0, 1), [(0, 0.078), (0.004, 0.084), (0.018, 0.076), (0.022, 0.066)], "gold", "Chest_M", sides=28, closed=False)

    # Eleven organ pipes behind his head, like a halo
    foot = V(0, chest.y + 0.172, chest.z + 0.050)
    f.box(foot + V(0, 0, -0.030), (0.400, 0.090, 0.060), "wood", "Chest_M", bevel=0.012, taper=(1.05, 1.0))
    f.box(foot + V(0, 0, 0.004), (0.420, 0.100, 0.014), "gold", "Chest_M", bevel=0.004)
    f.box(foot + V(0, -0.045, -0.105), (0.14, 0.060, 0.12), "wood", "Chest_M", bevel=0.012)
    for i in range(-5, 6):
        lean = i * 0.088
        way = V(math.sin(lean), 0.05, math.cos(lean)).normalized()
        start = foot + V(i * 0.0360, 0.012 * (i % 2), 0.008)
        long = 0.640 - 0.020 * abs(i) - 0.0062 * i * i
        r = 0.0180 - 0.0005 * abs(i)
        f.lathe(start, way, [(0, 0.005), (0.006, 0.0065), (0.046, r), (long, r), (long, r * 0.82), (long - 0.03, r * 0.80)], "pipe", "Chest_M", sides=20, closed=False)
        f.lathe(start + way * (long - 0.028), way, [(0, r * 0.81), (0.001, 0)], "holy", "Chest_M", sides=16)
        f.box(start + way * 0.066 + V(0, -r * 0.93, 0), (r * 1.15, 0.006, 0.017), "dark", "Chest_M", bevel=0.003, turn=way.to_track_quat("Z", "Y").to_matrix().to_4x4())
        f.lathe(start + way * 0.052, way, [(0, r), (0.002, r * 1.14), (0.006, r * 1.14), (0.008, r)], "gold", "Chest_M", sides=20, closed=False)

    for side in "LR":
        shoulder_, elbow, wrist = (bones.side(n, side) for n in ("Shoulder", "Elbow", "Wrist"))
        weights = f.bend(f"Shoulder_{side}", f"Elbow_{side}", f"Wrist_{side}")
        along = wrist - elbow
        f.lathe(elbow.lerp(wrist, 0.30), along, [(0, 0.080), (0.004, 0.086), (along.length * 0.30, 0.086), (along.length * 0.60, 0.090), (along.length * 0.62, 0.086), (along.length * 0.612, 0.070), (along.length * 0.608, 0.034)], "robe", f"Elbow_{side}", sides=24, closed=False)
        f.lathe(elbow.lerp(wrist, 0.89), along, [(0, 0.086), (0.002, 0.092), (0.012, 0.093), (0.014, 0.087)], "gold", f"Elbow_{side}", sides=24, closed=False)
        f.tube([elbow, elbow.lerp(wrist, 0.5), wrist], [0.042, 0.038, 0.028], "robe", weights, sides=14)
        clothes.hand(f, side, "skin", thick=0.0096)
        clothes.boot(f, side, "shoes", "boots", "shoes", high=0.34, buckles=0, heel=0.036, stitch="gold")
        # A stocking of the same cloth as the skirt. It begins below the knee, because that comes through the skirt when he kneels
        knee, ankle = bones.side("Knee", side), bones.side("Ankle", side)
        f.tube([knee.lerp(ankle, t) for t in (0.36, 0.39, 0.48, 0.62, 0.80)], [0.026, 0.042, 0.049, 0.048, 0.044], "linen", f"Knee_{side}", sides=16, smooth_path=1)
    guitars.give(f, guitars.harp, body="gold", inlay="wood", metal="gold")
    return f
