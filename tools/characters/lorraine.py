"""Last Call Lorraine, whose bell is louder than your amplifier."""
import math
import random

import numpy as np
from mathutils import Matrix

import clothes
import guitars
import hairs
import people
import surface
from kit import Figure, V


SKIN = (0.60, 0.33, 0.235)


def build(bones):
    f = Figure("lorraine", bones)
    f.head_size = (1.27, 0.076)
    f.materials = {
        "skin": people.skin(SKIN, rough=0.74, bumps=0.35, shine=0.13, above=bones["Neck_M"].z + 0.01),
        "nails": surface.plain("nails", (0.50, 0.015, 0.03), rough=0.18, grain=60, bumps=0.05),
        "hair": people.hair((0.50, 0.075, 0.022), light=1.9),
        "shade": people.cloth("shade", (0.04, 0.24, 0.30), bumps=0.0),
        "blouse": _leopard("blouse"),
        "vest": surface.leather("vest", (0.018, 0.016, 0.018), rough=0.36, worn=0.5),
        "thread": people.cloth("thread", (0.46, 0.27, 0.09), bumps=0.0, wear=0, grain=0),
        "apron": people.cloth("apron", (0.045, 0.045, 0.055), bumps=0.8),
        "jeans": people.cloth("jeans", (0.055, 0.095, 0.20), bumps=0.9, vary=0.55),
        "boots": surface.leather("boots", (0.020, 0.023, 0.032), rough=0.52, worn=0.55),
        "sole": surface.plain("sole", (0.02, 0.018, 0.016), rough=0.6),
        "brass": surface.metal("brass", (0.80, 0.50, 0.13), rough=0.20),
        "towel": people.cloth("towel", (0.72, 0.70, 0.64), bumps=1.0),
        "lacquer": surface.plain("lacquer", (0.03, 0.20, 0.27), rough=0.16, grain=9, bumps=0.03, vary=0.45, stretch=(1, 1, 6)),
        "under": people.hair((0.32, 0.046, 0.014), "under", light=1.6),
        "band": people.cloth("band", (0.04, 0.24, 0.30), bumps=0.4),
        **people.eyes(iris=(0.08, 0.26, 0.20), size=0.52),
    }
    head = people.Head(f)
    at = head.at
    head.face(modelled=1.5, lines=0.9, contour=1.15, freckles=26, seed=3, wide=0.91, long=0.90, nose=0.74, nostrils=0.86, cheeks=1.16, bones=0.72, full=0.80, creases=0.95, soft=45, traps=False, chin=0.90, jaw=0.90, neck=37, cords=0, brow=0.42, ears=0.85, apple=False, lips=0.92, mouth=25, smile=3.0, age=0.0, eye=18.0, upper=5.5, lower=4.7, angry=0.38, slant=2.2,
              lip_color=(0.50, 0.012, 0.028), tone=SKIN, shade=(0.03, 0.26, 0.33), liner=(0.008, 0.006, 0.008), line=1.0, blush=2.3, wing=True)
    head.look(aside=-0.05)
    head.lashes("vest", long=7.5)
    head.brows("hair", thick=0.85, angry=0.75, high=5.0, arch=6.0)
    f.ball(head.on(27, -46)[0], 0.0021, "vest", "Head_M", detail=(10, 8))

    # The higher the hair, the closer to closing time.
    def wide(t):
        return np.interp(t, (0, 0.10, 0.30, 0.55, 0.75, 0.90, 1.0), (85, 93, 96, 91, 78, 57, 24))
    high = lambda t: 52 + 142 * t
    lean = lambda t: 18 + 10 * t
    f.tube([at(0, lean(t) / 1000, high(t) / 1000) for t in (0, 0.10, 0.3, 0.55, 0.75, 0.9, 0.97)], [((wide(t) - 5) / 1000, (wide(t) - 5) * 1.06 / 1000) for t in (0, 0.10, 0.3, 0.55, 0.75, 0.9, 0.97)], "under", "Head_M", sides=24, up=V(0, 1, 0))
    f.ball(at(0, 0.036, 0.030), (0.0815, 0.0745, 0.0620), "under", "Head_M", detail=(20, 12))  # nobody sees her head between them
    any_ = random.Random(4)
    round_ = lambda b, t, r: at(math.sin(b) * r / 1000, (lean(t) - math.cos(b) * r * 1.06) / 1000, high(t) / 1000)
    count = 32
    for i in range(20):  # what is below them, so that nobody looks between them
        a = 2 * math.pi * i / 20
        points = []
        for t in (0.02, 0.16, 0.34, 0.52, 0.70, 0.86, 0.96):
            b = a + 0.12 + 0.95 * t ** 1.2 + 0.05 * math.sin(7 * t + i * 2.3)
            points.append((round_(b, t, wide(t) - 1.5 + 1.2 * math.sin(i * 1.9 + 5 * t)), V(math.sin(b), -math.cos(b), 0.25 + t).normalized()))
        hairs.lock(f, points, 0.0175, 0.0050, "hair", "Head_M", seed=320 + i, around=7, rows=11, taper=(0.8, 1.0, 0.4), ridges=2)
    for i in range(count):  # up from all around her head, wide and narrow ones, each with a wave of its own
        a = 2 * math.pi * (i + any_.uniform(-0.38, 0.38)) / count
        wide_, turn, wave, phase, out_ = any_.choice((7.0, 9.0, 11.5, 15.0, 18.0)), any_.uniform(0.55, 1.35), any_.uniform(0.03, 0.10), any_.uniform(0, 6.28), any_.uniform(-2.0, 3.5)
        line = np.interp(abs((a + math.pi) % (2 * math.pi) - math.pi), (0, 0.8, 1.35, 1.8, 2.4, 3.15), (66, 56, 20, -14, -44, -56))
        points = [head.close(math.sin(a) * 88, 14 - math.cos(a) * 100, line, 1.0)]
        middle = at(0, 0.016, (line + 0.55 * (high(0.06) - line)) / 1000)
        out = V(math.sin(a + 0.05), -math.cos(a + 0.05), 0)
        points.append((middle + V(out.x * 0.0885, out.y * 0.1000, 0), out))
        for t in (0.06, 0.16, 0.28, 0.40, 0.52, 0.64, 0.76, 0.87, 0.97):
            b = a + 0.10 + turn * t ** 1.2 + wave * math.sin(8 * t + phase) * min(1, 4 * t)
            points.append((round_(b, t, wide(t) + out_ + 2.6 * math.sin(6 * t + phase * 2)), V(math.sin(b), -math.cos(b), 0.25 + t).normalized()))
        hairs.lock(f, points, wide_ / 1000, 0.0052 + 0.00016 * wide_, "hair", "Head_M", seed=i + 2, around=8, rows=18, taper=(0.14, 1.0, 0.25), ridges=1 + (wide_ > 10), twist=any_.uniform(-0.35, 0.35))
    for i in range(20):  # thin ones that go their own way over the others
        a, turn, start = any_.uniform(0, 6.28), any_.uniform(-0.5, 1.9), any_.uniform(0.16, 0.45)
        points = []
        for k in range(6):
            t = start + (0.92 - start) * k / 5
            b = a + turn * (t - start) + 0.07 * math.sin(9 * t + i)
            points.append((round_(b, t, wide(t) + 6.5 + 1.2 * math.sin(3 * k + i)), V(math.sin(b), -math.cos(b), 0.25 + t).normalized()))
        hairs.lock(f, points, any_.uniform(0.0016, 0.0032), 0.0016, "hair", "Head_M", seed=200 + i, around=5, rows=11, taper=(0.1, 1.0, 0.0), ridges=0)
    for s in (-1, 1):  # above the ears, so that nobody looks between the others there
        for i in range(6):
            y = -34 + 13 * i
            points = [head.close(s * 88, y, 14 - 4.5 * i, 0.5), head.close(s * 90, y + 3, 34 - 2 * i, 3.5)]
            for t in (0.05, 0.16, 0.28):
                b = math.atan2(s * 88, -(y + 3 - 18) / 1.06)
                points.append((round_(b, t, wide(t) - 0.5), V(math.sin(b), -math.cos(b), 0.2).normalized()))
            hairs.lock(f, points, 0.0110, 0.0046, "hair", "Head_M", seed=350 + i + 10 * s, around=7, rows=9, taper=(0.45, 1.0, 0.6), ridges=2)
    # The top is rolled up and pinned: one curl in the middle, and others around it
    for i in range(12):
        a = 2 * math.pi * i / 6 + 0.35 if i < 6 else 2 * math.pi * i / 5 + 0.9
        out = V(math.sin(a), -math.cos(a), 0)
        far, size, t = (0.050 + 0.004 * math.sin(i * 2.2), 0.0175 + 0.003 * math.sin(i * 3.7), 0.84) if i < 6 else (0.024, 0.0165 + 0.002 * math.sin(i * 2.9), 0.93) if i < 11 else (0.0, 0.020, 0.97)
        middle = at(0, lean(0.95) / 1000, high(t) / 1000 + 0.004 * math.sin(i * 1.9)) + out * far
        side = V(0, 0, 1).cross(out)
        points = []
        for k in range(13):
            q, r = 2.6 - 2 * math.pi * 1.45 * k / 12, size * (1 - 0.60 * k / 12)
            way = out * math.cos(q) + V(0, 0, 1) * math.sin(q)
            points.append((middle + way * r + side * 0.012 * (k / 12 - 0.5), way))
        hairs.lock(f, points, 0.0165 + 0.003 * math.sin(i * 2.9), 0.0042, "hair", "Head_M", seed=260 + i, around=8, rows=20, taper=(0.75, 1.0, 0.45), ridges=2)
    for i in range(9):  # wisps in the neck
        a = math.pi + (i - 4) * 0.20
        head.tuft((84 * math.sin(a), 15 - 100 * math.cos(a), -44 + 3 * math.sin(i * 2.7)), (0.35 * math.sin(i * 3.3), 0, -1), 26 + 12 * abs(math.sin(i * 1.9)), 2.2 + abs(math.sin(i * 4.1)), 1.3, lift=(0.4, 2.5, 3.5, 7.0), bend=(0.5 * math.sin(i * 2.1), 0.3, 0.2), seed=280 + i, around=5, rows=7, taper=(1.0, 0.8, 0.0), ridges=0)
    for i in range(7):  # a wave over the forehead, each lock above the one before it
        points = [head.on(-31 + 1.5 * i, 61 + 2.4 * i, 4), head.on(-15 + 2 * i, 46 + 4.0 * i, 9 + 1.5 * math.sin(i * 2.1)), head.on(14 + 2 * i, 36 + 5.0 * i, 10 + 1.5 * math.sin(i * 1.7)), head.close(56, -58, 38 + 5.4 * i, 9), head.close(78, -26, 45 + 5.0 * i, 8)]
        hairs.lock(f, points, (0.0052, 0.0088, 0.0064, 0.0102, 0.0048, 0.0086, 0.0070)[i], 0.0056, "hair", "Head_M", seed=40 + i, around=9, rows=14, taper=(0.2, 1.0, 0.25 + 0.2 * abs(math.sin(i * 1.7))), ridges=2, twist=0.3 * math.sin(i * 2.6))
    for i in range(3):
        points = [head.on(-28 - 3 * i, 66, 5), head.on(-42 - 5 * i, 56 - 3 * i, 9), head.close(-66 - i, -46 + 9 * i, 44, 8), head.close(-80, -22 + 9 * i, 54, 8)]
        hairs.lock(f, points, 0.0088, 0.0055, "hair", "Head_M", seed=50 + i, around=9, rows=10, taper=(0.2, 1.0, 0.15))
    for s in (-1, 1):
        for k, (y, long) in enumerate(((-0.036, 0.095), (-0.022, 0.075))):
            hairs.curl(f, at(s * 0.077, y, 0.036), V(s * 0.10, -0.06, -1), 0.0085, 3.2, long, 0.0060, 0.0030, "hair", "Head_M", seed=70 + k + s, way=s)

    ring = [at(math.sin(a) * 0.1050, 0.0205 - math.cos(a) * 0.1125, 0.082 + 0.012 * math.cos(a)) for a in [2 * math.pi * k / 40 for k in range(41)]]
    for up in (-0.0045, 0.0045):
        f.tube([p + V(0, 0, up + 0.0012 * math.sin(2 * math.pi * k / 40 * 9 + up * 900)) for k, p in enumerate(ring)], [(0.0042, 0.0075)] * 41, "band", "Head_M", sides=8, up=V(0, 0, 1), closed=False)
    for s in (-1, 1):
        middle = at(s * 0.081, 0.004, -0.052)
        f.tube([middle + V(0, math.sin(a) * 0.022, math.cos(a) * 0.022) for a in [2 * math.pi * k / 20 for k in range(21)]], [0.0030] * 21, "brass", "Head_M", sides=8, closed=False, up=V(1, 0, 0))

    front = people.torso(f, None, big=0.96, shoulders=0.93, hem=-0.02)
    chest, neck, root, shoulder = (bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))

    def bust(c):  # one shape under the cloth, from the collarbones down to the waistcoat
        limb = lambda a, b, r, r_: c.path([tuple(a * 1000), tuple(b * 1000)], [r * 1000, r_ * 1000], k=24)
        for s in (-1, 1):
            limb(V(s * 0.050, chest.y - 0.070, chest.z + 0.010), V(s * 0.066, chest.y - 0.040, shoulder.z - 0.020), 0.054, 0.034)
            limb(V(s * 0.050, chest.y - 0.066, chest.z + 0.006), V(s * 0.050, chest.y - 0.048, chest.z - 0.070), 0.052, 0.042)
        for up in (-0.02, 0.012, 0.045):
            limb(V(-0.052, chest.y - 0.070, chest.z + up), V(0.052, chest.y - 0.070, chest.z + up), 0.050, 0.050)
    blouse, weights, on = clothes.top(f, "blouse", people.shape(f, big=0.96, shoulders=0.93, hem=-0.02), wide=(0.064, 0.062, 0.05, 0.05), short=0.80, folds=1.4, faces=10500, body_=bust)
    body = people.spine(f)
    before = lambda x, z, out: on(V(x, chest.y - 0.4, z), V(0, 1, 0), out)[0]
    for i in range(5):
        f.ball(before(0, neck.z - 0.066 - 0.038 * i, 0.003), (0.0088, 0.0050, 0.0088), "band", "Chest_M", detail=(10, 6))
    f.tube([V(math.sin(a) * 0.070, neck.y - math.cos(a) * 0.066, neck.z - 0.020 + 0.008 * abs(math.sin(a))) for a in [2 * math.pi * k / 24 for k in range(25)]], [(0.006, 0.014)] * 25, "blouse", "Chest_M", sides=10, up=V(0, 0, 1), closed=False)

    clothes.kerchief(f, "band", neck, wide=0.062, up=0.013)

    # Waistcoat
    layers = ((root.z - 0.050, 0.46, 0.206, 0.160), (root.z, 0.40, 0.194, 0.148), (root.z + 0.05, 0.36, 0.172, 0.132), (root.z + 0.13, 0.34, 0.142, 0.113), (chest.z - 0.06, 0.38, 0.150, 0.124), (chest.z + 0.02, 0.66, 0.164, 0.142), (shoulder.z - 0.03, 0.80, 0.170, 0.122), (shoulder.z + 0.030, 0.90, 0.140, 0.096))
    vest, weights_, sewn = clothes.top(f, "vest", [(z, wide, deep, chest.y + 0.008) for z, _, wide, deep in layers], folds=0.7, gap=[(z, gap) for z, gap, _, _ in layers], sleeves=False, wide=(0.064, 0.062, 0.05, 0.05), holes=0.074, thick=7.0, faces=6000)
    for s in (-1, 1):  # a bound edge
        rim = [sewn(V(0, chest.y, z) + V(s * math.sin(a), -math.cos(a), 0) * 0.5, V(-s * math.sin(a), math.cos(a), 0), 0.001)[0] for z, a in [(z, np.interp(z, [l[0] for l in layers], [l[1] for l in layers]) + 0.045) for z in [root.z - 0.044 + (shoulder.z + 0.02 - root.z + 0.044) * k / 24 for k in range(25)]]]
        for far in (0.055, 0.075):  # sewn along the edge, and shaped to the waist
            line = [sewn(V(0, chest.y, z) + V(s * math.sin(a), -math.cos(a), 0) * 0.5, V(-s * math.sin(a), math.cos(a), 0), 0.0004)[0] for z, a in [(z, np.interp(z, [l[0] for l in layers], [l[1] for l in layers]) + far * 1.6) for z in [root.z - 0.040 + (shoulder.z - 0.01 - root.z + 0.040) * k / 20 for k in range(21)]]]
            f.tube(line, [0.0014] * 21, "thread", weights_, sides=4)
        for back in (2.55, 2.61):
            line = [sewn(V(0, chest.y, z) + V(s * math.sin(back), -math.cos(back), 0) * 0.5, V(-s * math.sin(back), math.cos(back), 0), 0.0004)[0] for z in [root.z - 0.040 + (shoulder.z - 0.02 - root.z + 0.040) * k / 16 for k in range(17)]]
            f.tube(line, [0.0014] * 17, "thread", weights_, sides=4)
        f.tube(rim, [(0.0045, 0.0026)] * 25, "apron", weights_, sides=8, up=V(0, -1, 0))
    tag = -0.70  # her name, and the pencil for what they owe
    place, _ = sewn(V(0, chest.y, chest.z - 0.040) + V(math.sin(tag), -math.cos(tag), 0) * 0.5, V(-math.sin(tag), math.cos(tag), 0), 0.004)
    lie = Matrix.Rotation(tag, 4, "Z")
    f.box(place, (0.050, 0.005, 0.020), "brass", "Chest_M", bevel=0.0015, turn=lie)
    f.box(place + lie.to_3x3() @ V(0, -0.002, 0), (0.044, 0.004, 0.015), "towel", "Chest_M", bevel=0.0008, turn=lie)
    for k, (x, wide) in enumerate(((-0.014, 0.006), (-0.006, 0.004), (0.001, 0.006), (0.0085, 0.005), (0.015, 0.004))):
        f.box(place + lie.to_3x3() @ V(x, -0.0042, 0), (wide * 0.6, 0.0012, 0.0070 + 0.001 * (k % 2)), "vest", "Chest_M", bevel=0, turn=lie @ Matrix.Rotation(0.3 * (k % 2), 4, "Y"))
    for i in range(3):
        for s in (-1, 1):
            f.ball(V(s * 0.062, chest.y - 0.118 - 0.002 * i, root.z + 0.005 + i * 0.052), (0.0075, 0.005, 0.0075), "brass", body, detail=(10, 8))
    f.tube([V(-0.062, chest.y - 0.124, root.z + 0.057), V(0, chest.y - 0.132, root.z + 0.038), V(0.062, chest.y - 0.124, root.z + 0.057)], [0.0026] * 3, "brass", body, sides=6, smooth_path=2)

    # Apron with the bell on it
    people.band(f, front, root.z - 0.012, 0.156, 0.030, "apron", out=0.018)
    middle = chest.y + 0.012
    sheet = [[V(math.sin(a) * (0.172 + 0.012 * t), middle - math.cos(a) * (0.140 + 0.030 * t), root.z - 0.016 - 0.190 * t) for a in [1.05 * (k / 8 - 1) for k in range(17)]] for t in [i / 7 for i in range(8)]]
    def lies(p):  # on the thighs, and so it goes up with a leg
        fall = max(0.0, min(1.0, (root.z - 0.016 - p.z) / 0.100))
        left = max(0.0, min(1.0, 0.5 + p.x / 0.14))
        left = left * left * (3 - 2 * left)
        return [("Root_M", 1 - 0.96 * fall), ("Hip_L", 0.96 * fall * left), ("Hip_R", 0.96 * fall * (1 - left))]
    f.sheet(sheet, "apron", lies, thickness=0.005)
    bell = V(-0.150, chest.y - 0.090, root.z - 0.055)
    f.lathe(bell, V(0, 0, -1), [(0, 0), (0.002, 0.014), (0.010, 0.026), (0.030, 0.031), (0.048, 0.040), (0.056, 0.050), (0.060, 0.050), (0.056, 0.040), (0.02, 0.022)], "brass", "Hip_R", sides=28, closed=False)
    f.ball(bell - V(0, 0, 0.060), 0.012, "brass", "Hip_R", detail=(14, 10))
    f.tube([bell + V(0, 0, -0.002), bell + V(0.0, 0, 0.022), bell + V(0.004, 0.012, 0.045), bell + V(0.016, 0.040, 0.050)], [0.0045] * 4, "brass", "Hip_R", sides=8, smooth_path=1)
    for side in "LR":
        shoulder_, elbow, wrist = (bones.side(n, side) for n in ("Shoulder", "Elbow", "Wrist"))
        inside, deep = (bones.side("Scapula", side).lerp(shoulder_, t) for t in (0.55, 0.20))
        weights = f.bend(f"Scapula_{side}", f"Shoulder_{side}", f"Elbow_{side}", f"Wrist_{side}")
        f.lathe(shoulder_.lerp(elbow, 0.74), elbow - shoulder_, [(0, 0.060), (0.003, 0.070), (0.010, 0.0725), (0.028, 0.0725), (0.035, 0.069), (0.034, 0.061), (0.010, 0.042)], "blouse", f"Shoulder_{side}", sides=20, closed=False)
        f.tube([shoulder_.lerp(elbow, 0.75), elbow, elbow.lerp(wrist, 0.24), elbow.lerp(wrist, 0.6), wrist], [0.043, 0.036, 0.043, 0.034, 0.026], "skin", weights, sides=18, smooth_path=1)
        for i in range(4):
            f.lathe(elbow.lerp(wrist, 0.80 + 0.045 * i), wrist - elbow, [(0, 0.031), (0.003, 0.0355), (0.006, 0.0355), (0.009, 0.031)], "brass" if i != 1 else "band", weights, sides=20, closed=False)
        clothes.hand(f, side, "skin", thick=0.0094, claws="nails")
        clothes.trousers(f, side, "jeans", thread="thread", wide=(0.088, 0.082, 0.060, 0.052, 0.054), tucked=True, folds=1.3)
        clothes.boot(f, side, "boots", "sole", "brass", high=0.50, buckles=1, heel=0.050, toe="point", cap="brass", stitch="thread")
    guitars.give(f, guitars.acoustic, body="lacquer", side="vest", metal="brass")
    return f


def _leopard(name):
    def make(s):
        place = s.node("ShaderNodeTexCoord")
        spots = s.node("ShaderNodeTexVoronoi", feature="F1")
        spots.inputs["Scale"].default_value, spots.inputs["Randomness"].default_value = 30.0, 0.85
        s.link(place.outputs["Object"], spots.inputs["Vector"])
        far = s.math("ADD", spots.outputs["Distance"], s.math("MULTIPLY", s.noise(60, 2), 0.25))
        ring = s.math("MULTIPLY", s.ramp(far, 0.32, 0.36), s.math("SUBTRACT", 1.0, s.ramp(far, 0.50, 0.54)))
        inside = s.math("SUBTRACT", 1.0, s.ramp(far, 0.32, 0.36))
        color = s.mix(inside, s.rgb((0.62, 0.34, 0.11)), s.rgb((0.36, 0.15, 0.035)))
        s.finish(s.mix(ring, color, s.rgb((0.025, 0.014, 0.008))), 0.0, 0.55, height=s.math("MULTIPLY", s.noise(140, 4), 0.3))
    return surface.keep(name, make)
