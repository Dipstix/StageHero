"""Goldie Platinum, who could not buy talent, and so bought the arena."""
import math
import random

from mathutils import Matrix

import clothes
import guitars
import hairs
import people
import surface
from kit import Figure, V


SKIN = (0.62, 0.315, 0.165)


def build(bones):
    f = Figure("goldie", bones)
    f.head_size = (1.27, 0.060)
    f.materials = {
        "skin": people.skin(SKIN, rough=0.70, bumps=0.5),
        "hair": people.hair((0.66, 0.37, 0.085), light=1.45, dark=0.22),
        "under": people.hair((0.13, 0.060, 0.013), "under", light=1.3),
        "suit": _sequins("suit", (0.88, 0.46, 0.08)),
        "gold": surface.metal("gold", (0.92, 0.49, 0.10), rough=0.16),
        "satin": people.cloth("satin", (0.50, 0.40, 0.27), bumps=0.35, vary=0.80, rough=0.45, damask=(0.62, 0.36, 0.09), size=0.038),
        "collar": people.cloth("collar", (0.80, 0.74, 0.62), bumps=0.25, vary=0.90, rough=0.45),
        "fur": people.hair((0.80, 0.78, 0.74), "fur", light=1.10, dark=0.80),
        "glass": surface.plain("glass", (0.12, 0.02, 0.06), rough=0.06, grain=20, bumps=0.0),
        "ruby": surface.glow("ruby", (0.75, 0.01, 0.10), base=(0.2, 0.0, 0.02)),
        "diamond": surface.glow("diamond", (0.40, 0.50, 0.56), base=(0.6, 0.7, 0.75)),
        "patent": surface.leather("patent", (0.014, 0.012, 0.014), rough=0.30, bumps=0.3, worn=0.3),
        "shoes": surface.plain("shoes", (0.82, 0.80, 0.76), rough=0.18, grain=30, bumps=0.1),
        "tooth": surface.plain("tooth", (0.88, 0.87, 0.82), rough=0.15, grain=30, bumps=0.0),
        **people.eyes(iris=(0.10, 0.20, 0.34)),
    }
    head = people.Head(f)
    at = head.at
    head.face(lines=0.8, contour=0.75, seed=11, soft=30, creases=0.6, wide=0.96, long=0.99, nose=0.95, nostrils=0.95, cheeks=1.02, bones=1.18, chin=1.08, jaw=0.88, neck=42, brow=0.9, ears=0.95, age=0.35, lips=0.95, mouth=26, smile=2.6, open_=3.0, eye=16.5, upper=6.4, lower=4.8, angry=0.35, slant=1.0,
              lip_color=(0.46, 0.16, 0.13), tone=SKIN, line=0.7, blush=1.1)
    head.look()
    head.brows("hair", thick=1.15, angry=0.25, high=11.0, arch=5.0)
    head.teeth(lambda i: "gold" if i == 2 else "tooth", high=5.0)

    # Stars, so that nobody asks who is the star here
    for s in (-1, 1):
        middle, turn = at(s * 0.0385, min(-0.0925, head.on(0, 8)[0].y - head.middle.y + 0.004), 0.003), Matrix.Rotation(s * 0.18, 3, "Z") @ Matrix.Rotation(s * -0.12, 3, "Y")
        star = lambda r, y=0.0: [middle + turn @ V(math.sin(a) * r * (1.0 if k % 2 == 0 else 0.56), y, math.cos(a) * r * (1.0 if k % 2 == 0 else 0.56)) for k, a in enumerate([2 * math.pi * k / 10 for k in range(11)])]
        f.tube(star(0.0385), [(0.0030, 0.0046)] * 11, "gold", "Head_M", sides=8, closed=False)
        f.sheet([star(0.001, -0.003), star(0.020, -0.002), star(0.037)], "glass", "Head_M", thickness=0.002, subdivide=0)
        f.tube([middle + V(s * 0.034, 0.008, 0.008), at(s * 0.0765, -0.030, 0.011), at(s * 0.0835, 0.012, 0.013)], [0.0034] * 3, "gold", "Head_M", sides=6)
    f.tube([at(-0.013, middle.y - head.middle.y - 0.002, 0.009), at(0, middle.y - head.middle.y - 0.006, 0.013), at(0.013, middle.y - head.middle.y - 0.002, 0.009)], [0.0032] * 3, "gold", "Head_M", sides=6, smooth_path=1)

    # The hair alone cost more than your van.
    f.ball(at(0, 0.018, 0.046), (0.080, 0.096, 0.080), "under", "Head_M", detail=(18, 12))
    f.ball(at(0, 0.030, 0.070), (0.068, 0.070, 0.050), "under", "Head_M", detail=(14, 10))
    f.ball(at(0, -0.026, 0.108), (0.062, 0.050, 0.044), "under", "Head_M", detail=(14, 10))
    any_ = random.Random(9)
    clumps = (-0.95, -0.70, -0.40, -0.22, 0.08, 0.34, 0.66, 0.90)  # what goes together behind, and not at even distances
    each = [(any_.uniform(-18, 16), any_.uniform(-7, 9), any_.uniform(-9, 9)) for _ in clumps]  # how much longer, how far out, and aside
    for layer in range(3):
        n = (30, 25, 16)[layer]
        for i in range(n):  # from the forehead up, over and all the way back
            u = i / (n - 1) * 1.86 - 0.86  # the left side is combed up from the temple
            # They go together in a few waves, and each a little its own way
            odd, other = 0.75 * math.sin(u * 8.5 + layer * 1.3) + 0.30 * math.sin(i * 4.7 + layer * 2.1), 0.6 * math.sin(u * 5.0 + 1.0 + layer) + 0.4 * math.sin(i * 2.3)
            u = max(-1.0, min(1.0, u + 0.04 * other * (1 - abs(u))))
            up = 1.0 + 0.17 * odd + 0.10 * u - 0.10 * layer
            x = u * 62
            root, normal = head.on(x, 62 - 14 * u * u + 3.5 * other, 1)
            high = (72 - 44 * u * u) * up
            sweep = 16 + 11 * odd + 6 * other
            points = [(root, normal), (at((x * 1.10 + 2) / 1000, (-98 + 30 * u * u - 12 * (1 - layer) + 7 * odd) / 1000, (86 + high * 0.20) / 1000), V(u * 0.7, -1, 0.1)),
                      (at((x * 1.08 + sweep) / 1000, (-106 + 44 * u * u) / 1000, (100 + high * 0.72) / 1000), V(u * 0.8, -0.8, 0.6)), (at((x * 1.02 + sweep) / 1000, (-66 + 40 * u * u) / 1000, (104 + high) / 1000), V(u * 0.9, 0.0, 1)),
                      (at((x * 1.08 + sweep * 0.6) / 1000, (0 + 18 * u * u) / 1000, (104 + high * 0.68) / 1000), V(u, 0.2, 1)), (at(x * 1.10 / 1000, 66 / 1000, (98 + high * 0.15) / 1000), V(u, 0.7, 0.8)),
                      (at(x * 1.06 / 1000, (113 - 16 * u * u) / 1000, 48 / 1000), V(u * 0.7, 1, 0.2)), (at(x * 0.98 / 1000, (113 - 18 * u * u) / 1000, 2 / 1000), V(u * 0.7, 1, -0.1)), (at((x * 0.92 + 5 * odd) / 1000, (98 - 16 * u * u + 5 * odd) / 1000, (-46 - 9 * odd) / 1000), V(u * 0.6, 1, -0.3))]
            near = min(range(len(clumps)), key=lambda k: abs(clumps[k] - u - 0.06 * other))
            longer, out_, aside = each[near]
            thin = any_.choice((0.0034, 0.0046, 0.0060, 0.0078, 0.0094)) * (1 - 0.15 * layer)
            for k, pull in ((2, 0.10), (3, 0.34), (4, 0.58), (5, 0.72), (6, 0.78), (7, 0.82), (8, 0.92)):
                p, way_ = points[k]
                p.x += (clumps[near] - u) * 0.062 * pull + aside / 1000 * pull + 0.0040 * math.sin(k * 1.1 + i * 2.4)
                p += way_.normalized() * (out_ * pull + 2.4 * math.sin(i * 3.7 + k * 0.9)) / 1000
                p.z += (longer + 6 * other) / 1000 * max(0, pull - 0.7) * 4
            points[4:7] = [(p + n.normalized() * 0.005, n) for p, n in points[4:7]]
            hairs.lock(f, points, thin, 0.0030 + 0.22 * thin, "hair", "Head_M", seed=i + layer * 20 + 2, around=7, rows=27 if layer == 0 else 19, taper=(0.60, 1.0, 0.06), ridges=1, twist=0.45 * other)
    for i in range(26):  # single ones that would not lie down, for all the spray
        x, start = any_.uniform(-62, 62), any_.uniform(-70, 60)
        aside, up, long = any_.uniform(-0.5, 0.5), any_.uniform(6, 15), any_.uniform(0.040, 0.075)
        from_top = lambda y: 104 + 34 * (1 - (x / 80) ** 2) * math.exp(-((y + 30) / 60) ** 2) - max(0, y - 20) * 0.55
        points = [(at((x + aside * long * 700 * t) / 1000, (start + long * 1000 * t) / 1000, (from_top(start + long * 1000 * t) + up * (0.2 + 1.2 * t * t)) / 1000), V(x / 120, 0.2, 1)) for t in (0, 0.33, 0.66, 1)]
        hairs.lock(f, points, any_.uniform(0.0014, 0.0024), 0.0012, "hair", "Head_M", seed=300 + i, around=5, rows=8, taper=(0.6, 1.0, 0.0), ridges=0)
    for row in range(3):  # the back of the head
        for i in range(11):
            a = 1.72 + 2.84 * (i + 0.5 * (row % 2)) / 10.5
            odd = math.sin(i * 5.7 + row * 3.1)
            head.tuft((84 * math.sin(a), 15 - 100 * math.cos(a), 62 - row * 26), (0.30 * odd, 0, -1), 62 + any_.uniform(-14, 18), any_.choice((4.0, 5.5, 7.5, 9.5)), 3.4, lift=(1.0, 6.0, 7.0, any_.uniform(1, 12)), bend=(any_.uniform(-0.5, 0.5), 0, 0), seed=120 + i + row * 13, around=7, rows=6, taper=(0.6, 1.0, 0.10))
    for s in (-1, 1):
        for k in range(6):  # up from the temples, to fill the wave
            u = k / 5
            root, normal = head.close(s * (72 + 6 * u), -58 + 60 * u, 56 - 8 * u, 1)
            near = 0.012 if s < 0 else 0.0  # the wave goes away from this side, and there may be no hole
            hairs.lock(f, [(root, normal), (at(s * (0.080 + 0.004 * u), -0.052 + 0.062 * u, 0.080), V(s, 0, 0.1)), (at(s * (0.078 - near * 0.7), -0.028 + 0.064 * u, 0.112 - 0.012 * u), V(s, 0, 0.4)), (at(s * (0.066 - near * 1.5), 0.016 + 0.056 * u, 0.128 - 0.026 * u), V(s * 0.8, 0.1, 0.7)), (at(s * (0.056 - near * 1.3), 0.070 + 0.036 * u, 0.100 - 0.040 * u), V(s * 0.6, 0.6, 0.5))],
                       (0.0070, 0.0118, 0.0088, 0.0130, 0.0076, 0.0110)[k], 0.0060, "hair", "Head_M", seed=90 + k, around=9, rows=12, taper=(0.6, 1.0, 0.30))
        for k in range(8):  # what lies below the wave, so that nobody looks into it
            up, x, odd = 0.062 + 0.0085 * k, 0.0835 - 0.0042 * k, math.sin(k * 2.7 + s)
            points = [(at(s * x * 0.93, -0.060 + 0.002 * k, up - 0.004), V(s, -0.5, 0.1)), (at(s * x * 1.03, -0.018, up + 0.012 + 0.003 * odd), V(s, 0, 0.2)), (at(s * x * 1.03, 0.030, up + 0.012 - 0.002 * odd), V(s, 0.1, 0.3)), (at(s * x * 0.90, 0.078, up - 0.006 + 0.004 * odd), V(s, 0.6, 0.2)), (at(s * x * 0.66, 0.108, up - 0.042 + 0.006 * odd), V(s * 0.6, 1, 0))]
            hairs.lock(f, points, (0.0052, 0.0080, 0.0062, 0.0094)[k % 4], 0.0040, "hair", "Head_M", seed=330 + k, around=7, rows=11, taper=(0.5, 1.0, 0.12), ridges=1, twist=0.3 * odd)
        for row in range(5):  # the sides are combed back
            for k in range(2):
                y = -30 + 34 * k
                head.tuft((s * 82, y + 3 * row, 60 - row * 13), (0, 1, -0.10 - 0.09 * row), 62, 8.6, 4.4, lift=(1.0, 5.5, 7.0, 8.0), bend=(0, 0, -0.35), seed=50 + row * 2 + k, around=7, rows=7, steps=6, taper=(0.6, 1.0, 0.08))
        for k in range(4):
            head.tuft((s * 76, -30 + 6 * k, 34 - 2 * k), (0, 0.25, -1), 34 + 3 * k, 4.6, 2.6, lift=(1.0, 3.5, 3.5, 1.5), seed=70 + k, around=7, rows=6)

    # The crown, with a parting in what was combed back
    people.parting(f, "hair", 0.024, at(0, 0, 0).y - 0.085, at(0, 0, 0).y + 0.10, at(0, 0.015, 0.060), (0.13, 0.055, 0.012))
    people.one_mass(f, "hair", at(0, 0.015, 0.060), 0.24)

    for s in (-1, 1):
        f.ball(at(s * 0.0815, 0.000, -0.029), 0.0056, "diamond", "Head_M", detail=(8, 6))

    front = people.torso(f, None, big=1.00, belly=0.018, collar=-0.03, hem=-0.04)
    _, sewn, on = clothes.top(f, "satin", people.shape(f, big=1.00, belly=0.018, collar=-0.03, hem=-0.04), folds=0.8, sleeves=False, faces=3600)
    def flat(x, z, out=0.0):
        """On the front of the shirt. Above it the neck begins, and there the highest place counts."""
        for down in range(12):
            place = on(V(x, -0.6, z - 0.006 * down), V(0, 1, 0), out)[0]
            if place.y > -0.59:
                return V(place.x, place.y, z)
        return V(x, neck.y - 0.06, z)
    body = people.spine(f)
    chest, neck, root, shoulder = (bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))
    # A placket with buttons, and a collar with long points, so that it is a shirt and not a chest
    low, high = root.z - 0.030, neck.z - 0.052
    f.sheet([[flat(x, z, 0.0030 if abs(x) < 0.015 else 0.0005) for x in (-0.0165, -0.0145, 0, 0.0145, 0.0165)] for z in [low + (high - low) * k / 22 for k in range(23)]], "collar", sewn, thickness=0.002, subdivide=0)
    for k in range(6):
        z = low + 0.030 + 0.066 * k
        if abs(z - (neck.z - 0.215)) > 0.05:
            f.lathe(flat(0, z, 0.0035), V(0, -1, 0.05), [(0, 0.0074), (0.0020, 0.0078), (0.0032, 0.0062), (0.0026, 0.0040), (0.0026, 0)], "gold", sewn, sides=14)
    f.tube([V(math.sin(a) * 0.064, neck.y + 0.004 - math.cos(a) * 0.062, neck.z - 0.012 + 0.012 * (1 - math.cos(a)) * 0.5) for a in [0.14 + (2 * math.pi - 0.28) * k / 28 for k in range(29)]], [(0.0045, 0.021)] * 29, "collar", "Chest_M", sides=8, up=V(0, 0, 1))
    for s in (-1, 1):
        inner, side_, tip = (0.007, neck.z - 0.034), (0.071, neck.z + 0.000), (0.080, neck.z - 0.128)
        rows = []
        for i in range(9):
            t = i / 8
            row = []
            for k in range(9):
                u = k / 8
                x, z = (inner[j] + (side_[j] - inner[j]) * u for j in (0, 1))
                x, z = x + (tip[0] - x) * t, z + (tip[1] - z) * t
                p = flat(s * x, z, 0.0055 + 0.008 * math.sin(math.pi * min(1, t * 1.2)) * (1 - t) + 0.004 * u)
                if t < 0.30:  # it rolls over the band around the neck
                    p = p.lerp(V(s * x * 0.98, neck.y + 0.004 - math.sqrt(max(0.0002, 0.072 ** 2 - min(x, 0.070) ** 2)), z + 0.014 * (1 - t / 0.30)), (1 - t / 0.30) ** 1.2)
                row.append(p)
            rows.append(row)
        f.sheet(rows, "collar", "Chest_M", thickness=0.0035, subdivide=0, sharp=60)
    layers = ((root.z - 0.055, 0.40, 0.196, 0.155), (root.z + 0.03, 0.30, 0.182, 0.144), (root.z + 0.11, 0.26, 0.168, 0.134), (chest.z - 0.07, 0.38, 0.172, 0.134), (chest.z + 0.03, 0.56, 0.186, 0.136), (shoulder.z - 0.02, 0.66, 0.192, 0.126), (shoulder.z + 0.036, 0.80, 0.160, 0.102), (neck.z - 0.022, 0.95, 0.092, 0.082))
    clothes.top(f, "suit", [(z, wide, deep, chest.y + 0.006) for z, _, wide, deep in layers], wide=(0.084, 0.070, 0.062, 0.054), folds=1.8, gap=[(z, gap) for z, gap, _, _ in layers], faces=9000)
    people.skirt(f, "suit", root.z - 0.035, root.z - 0.21, 0.182, 0.141, flare=1.38, gap=0.42, folds=6, legs=0.75)
    f.ball(front(0, root.z + 0.075, 0.034), (0.011, 0.007, 0.011), "ruby", body, detail=(14, 10))

    # White fur down the front of the jacket
    for s in (-1, 1):
        way = [V(0, chest.y + 0.100, neck.z + 0.006), V(s * 0.055, chest.y + 0.090, neck.z + 0.002), V(s * 0.096, chest.y + 0.040, neck.z - 0.006), V(s * 0.112, chest.y - 0.040, neck.z - 0.038), V(s * 0.108, chest.y - 0.110, shoulder.z - 0.035), V(s * 0.094, chest.y - 0.140, chest.z + 0.020), V(s * 0.062, chest.y - 0.146, chest.z - 0.075), V(s * 0.040, chest.y - 0.146, root.z + 0.115)]
        axis = V(0, chest.y + 0.01, 0)
        f.tube(way, [(0.020, 0.013)] * len(way), "fur", "Chest_M", sides=10, up=V(0, -1, 0), smooth_path=1)
        far = 0
        for part_, (a, b) in enumerate(zip(way, way[1:])):
            along = (b - a).normalized()
            for k in range(max(3, int((b - a).length / 0.0165))):
                p = a.lerp(b, k / max(3, int((b - a).length / 0.0165)))
                out = (V(p.x, p.y - axis.y, 0).normalized() + V(0, 0, 0.8 if part_ < 3 else 0.05)).normalized()
                side_ = along.cross(out).normalized()
                far += 1
                for j in range(2):
                    lean = (j - 0.5) * 1.1 + 0.55 * math.sin(far * 2.7 + j * 1.9)
                    aim = (out * math.cos(lean) + side_ * math.sin(lean)).normalized()
                    long = 0.029 + 0.006 * math.sin(far * 4.3 + j * 2)
                    hairs.lock(f, [(p + aim * 0.008, along * -1), (p + aim * long * 0.68 + along * 0.010, along * -1), (p + aim * long * 0.80 + along * (0.030 + 0.012 * math.sin(far * 1.7 + j * 2.3)) + side_ * 0.006 * math.sin(far * 3.1 + j), aim)], 0.0092, 0.0056, "fur", "Chest_M", seed=far * 5 + j + 2, around=6, rows=5, taper=(0.8, 1.0, 0.03), ridges=0)

    # The chain with the dollar
    ring = []
    for k in range(27):
        a = -2.5 + 5.0 * k / 26
        drop = (0.5 + 0.5 * math.cos(a)) ** 2
        ring.append(V(math.sin(a) * (0.070 - 0.012 * drop), chest.y + 0.012 - math.cos(a) * (0.092 + 0.054 * drop), neck.z - 0.020 - 0.150 * drop))
        if abs(a) < 1.6:
            ring[-1].y = min(ring[-1].y, flat(ring[-1].x, ring[-1].z, 0.017).y)
    for k, (a, b) in enumerate(zip(ring, ring[1:])):
        way = (b - a).normalized()
        long = (b - a).length * 1.02
        f.lathe(a, way, [(0, 0.0034), (long * 0.25, 0.0064), (long * 0.75, 0.0064), (long, 0.0034)], "gold", "Chest_M", sides=7, squash=0.6 if k % 2 else 1.0)
    coin = V(0, flat(0, neck.z - 0.215, 0.012).y, neck.z - 0.215)
    f.lathe(coin + V(0, 0.007, 0), V(0, -1, 0), [(0, 0), (0, 0.040), (0.003, 0.044), (0.011, 0.044), (0.014, 0.040), (0.011, 0.036), (0.011, 0)], "gold", "Chest_M", sides=36)
    f.text("$", coin + V(0, -0.0045, 0), 0.056, "ruby", "Chest_M", Matrix.Rotation(math.pi / 2, 4, "X"), depth=0.004)

    for side in "LR":
        elbow, wrist = bones.side("Elbow", side), bones.side("Wrist", side)
        way = (wrist - elbow).normalized()
        for k in range(60):  # fur around the cuff
            a = 2 * math.pi * k / 20 + 0.11 * (k // 20)
            across = way.orthogonal().normalized()
            out = across * math.cos(a) + way.cross(across) * math.sin(a)
            root = elbow.lerp(wrist, 0.80 + 0.035 * (k // 20)) + out * 0.052
            hairs.lock(f, [(root, out), (root + out * 0.016 + way * 0.010, out), (root + out * 0.013 + way * (0.026 + 0.010 * math.sin(k * 2.3)) + across * 0.007 * math.sin(k * 1.7), out)], 0.0070, 0.0056, "fur", f"Elbow_{side}", seed=k + 400, around=6, rows=4, taper=(0.8, 1.0, 0.05))
        clothes.cuff(f, side, "suit", 0.050, start=0.83, long=0.09)
        along = (wrist - elbow).normalized()
        f.lathe(wrist - along * 0.026, along, [(0, 0.036), (0.002, 0.040), (0.016, 0.040), (0.018, 0.036)], "gold", f"Elbow_{side}", sides=20, closed=False)
        clothes.hand(f, side, "skin", thick=0.0104)
        for finger, stone in (("Index", "diamond"), ("Ring", "ruby")):
            a, b = bones[f"{finger}Finger1_{side}"], bones[f"{finger}Finger2_{side}"]
            way = (b - a).normalized()
            f.lathe(a.lerp(b, 0.40), way, [(0, 0.0105), (0.001, 0.0130), (0.006, 0.0130), (0.007, 0.0105)], "gold", f"{finger}Finger1_{side}", sides=14, closed=False)
            up = way.cross(bones[f"PinkyFinger1_{side}"] - bones[f"IndexFinger1_{side}"]).normalized()
            up = up if up.z > 0 else -up
            f.ball(a.lerp(b, 0.48) + up * 0.0145, 0.0068, stone, f"{finger}Finger1_{side}", detail=(8, 6))
        clothes.trousers(f, side, "suit", wide=(0.094, 0.086, 0.066, 0.066, 0.086), folds=1.4)
        clothes.boot(f, side, "shoes", "patent", None, high=0.13, buckles=0, heel=0.040, toe="point", cap="patent")
    guitars.give(f, guitars.star, body="shoes", trim="gold", metal="gold", stones="diamond")
    return f


def _sequins(name, color):
    def make(s):
        place = s.node("ShaderNodeTexCoord")
        cells = s.node("ShaderNodeTexVoronoi", feature="F1")
        cells.inputs["Scale"].default_value, cells.inputs["Randomness"].default_value = 190.0, 0.30
        s.link(place.outputs["Object"], cells.inputs["Vector"])
        tone = s.node("ShaderNodeSeparateColor")
        s.link(cells.outputs["Color"], tone.inputs[0])
        s.finish(s.mix(tone.outputs[0], s.rgb(tuple(c * 0.50 for c in color)), s.rgb(tuple(min(1, c * 1.12) for c in color))), 0.85, s.math("ADD", 0.18, s.math("MULTIPLY", tone.outputs[1], 0.30)), height=s.math("SUBTRACT", 1.0, s.math("MULTIPLY", cells.outputs["Distance"], 0.9)))
    return surface.keep(name, make)
