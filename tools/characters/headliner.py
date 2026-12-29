"""The Headliner. Nobody has seen what is behind the glass, only that every world it played has gone silent."""
import math

import numpy as np
from mathutils import Matrix

import clothes
import guitars
import people
import sculpt
import surface
from kit import Figure, V


def build(bones):
    f = Figure("headliner", bones)
    f.head_size = (1.24, 0.030)
    f.most_triangles = 75_400  # its many plates have more points than others for as many triangles
    f.materials = {
        "skin": surface.plain("skin", (0.010, 0.012, 0.022), rough=0.26, grain=140, bumps=0.12),
        "shell": surface.plain("shell", (0.010, 0.012, 0.024), rough=0.20, grain=30, bumps=0.02),
        "suit": surface.leather("suit", (0.012, 0.014, 0.026), rough=0.50, bumps=0.9, worn=0.60),
        "plates": surface.leather("plates", (0.024, 0.028, 0.050), rough=0.46, bumps=0.6, worn=0.9),
        "boots": surface.leather("boots", (0.006, 0.007, 0.012), rough=0.86, bumps=0.7, worn=0.30),
        "toe": surface.leather("toe", (0.013, 0.015, 0.025), rough=0.74, bumps=0.5, worn=0.8),
        "coat": people.cloth("coat", (0.016, 0.018, 0.034), bumps=0.6, vary=0.6, rough=0.55),
        "lining": _stars("lining"),
        "glass": surface.plain("glass", (0.004, 0.006, 0.014), rough=0.05, grain=20, bumps=0.0),
        "chrome": surface.metal("chrome", (0.62, 0.66, 0.74), rough=0.14),
        "signal": surface.glow("signal", (0.05, 0.62, 1.0)),
        "alarm": surface.glow("alarm", (1.0, 0.24, 0.01)),
    }
    head = people.Head(f)
    at = head.at
    chest, neck, root, shoulder = (bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))

    # A helmet of black glass
    f.tube([neck + V(0, 0.010, -0.04), neck + V(0, 0.012, 0.03), at(0, 0.020, -0.060)], [0.046, 0.043, 0.050], "skin", head.nod, sides=20, smooth_path=1)
    def helmet(more):
        c = sculpt.Clay((-125, -135, -125), (125, 145, 150), voxel=1.8)
        c.ball((0, 8, 20), (92 + more, 110 + more, 100 + more))
        c.ball((0, -26, -34), (60 + more, 74 + more, 62 + more), k=46)
        return c

    glass = f.add(helmet(0).mesh(head.middle, 7000), "glass", "Head_M", sharp=100)
    head.surface = sculpt.tree(glass)
    # Around the glass lies a shell, open at the front, with a seam over the top and one along each side
    c = helmet(4.5)
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    c.far += 1.3 * np.exp(-((y - 22) / 2.0) ** 2) + 1.3 * np.exp(-((z + 26 - 0.25 * y) / 2.0) ** 2) * (y > 22)
    wide = lambda z: np.interp(z, (-90, -60, -10, 40, 80, 110), (34, 50, 74, 80, 66, 30))
    c.cut_field((-120, -140, -100), (120, 60, 120), lambda x, y, z: np.maximum(np.maximum(np.abs(x) - wide(z) - 0.10 * np.clip(-20 - y, -60, 60), np.maximum(z - 82, -74 - z)) * 0.8, y - 14), k=5)
    shell = f.add(c.mesh(head.middle, 7000), "shell", "Head_M", sharp=100)
    rim = [(wide(z) + 2.5, z) for z in np.linspace(-66, 74, 16)]
    rim = rim + [(x, 84.0 - 6 * (x / 48) ** 4) for x in (54, 36, 18, 0)]
    edge = [(x, z) for x, z in rim] + [(-x, z) for x, z in rim[-2::-1]] + [(x, -73) for x in (-24, 0, 24)]
    edge.append(edge[0])
    edge = [head.on(x, z, 3.6)[0] for x, z in edge]
    for _ in range(3):
        edge = [(a + b * 2 + c) / 4 for a, b, c in zip([edge[-2]] + edge, edge, edge[1:] + [edge[1]])]
    edge[-1] = edge[0]
    f.tube(edge, [0.0042] * len(edge), "chrome", "Head_M", sides=8, smooth_path=1, closed=False)
    for s in (-1, 1):  # what it hears with
        f.lathe(at(s * 0.090, 0.020, 0.000), V(s, 0, 0), [(0, 0.040), (0.008, 0.040), (0.011, 0.036), (0.013, 0.036), (0.016, 0.031), (0.016, 0.024), (0.012, 0.022), (0.012, 0.010), (0.020, 0.008), (0.021, 0)], "chrome", "Head_M", sides=36)
        f.lathe(at(s * 0.103, 0.020, 0.000), V(s, 0, 0), [(0, 0.0225), (0.0015, 0.0215), (0.0015, 0.0115), (0, 0.0105)], "signal", "Head_M", sides=32, closed=False)
    for i in range(3):
        f.lathe(at(0, 0.012, -0.092 - 0.012 * i), V(0, 0, 1), [(0, 0.060 - 0.004 * i), (0.003, 0.067 - 0.004 * i), (0.008, 0.067 - 0.004 * i), (0.011, 0.060 - 0.004 * i)], "chrome" if i % 2 == 0 else "signal", "Head_M", sides=36, closed=False)

    # Its face is a signal. This is what a loud one looks like.
    def on_glass(x, z, out=0.0006):
        return head.on(x * 1000, z * 1000, out * 1000)[0]

    line = []
    for k in range(121):
        x = (k / 120 - 0.5) * 0.134
        swell = math.exp(-(x / 0.032) ** 2)
        line.append(on_glass(x, -0.018 + swell * (0.030 * math.sin(x * 400) + 0.010 * math.sin(x * 930))))
    f.tube(line, [0.0008 + 0.0016 * math.sin(math.pi * k / 120) ** 0.5 for k in range(121)], "signal", "Head_M", sides=6)
    for s in (-1, 1):  # two narrow eyes above it
        rows = []
        for i in range(13):
            t = i / 12
            x, z = 0.015 + 0.050 * t, 0.026 + 0.021 * t - 0.004 * math.sin(math.pi * t)
            high = 0.0095 * math.sin(math.pi * min(1, 0.12 + t * 0.88)) ** 0.8
            rows.append([on_glass(s * x, z + high * v, 0.0009) for v in (-0.55, 0, 0.45)])
        f.sheet(rows, "alarm", "Head_M", thickness=0.0018, subdivide=0)

    # A crown of aerials
    for i in range(-4, 5):
        a = i * 0.34
        lean = V(math.sin(a) * 0.62, 0.16 + 0.10 * abs(i) / 4, 1.0 - 0.10 * abs(i)).normalized()
        start = at(math.sin(a) * 0.086, 0.030, 0.014 + 0.108 * math.cos(a) ** 0.8)
        long = 0.165 - 0.020 * abs(i) + (0.05 if i == 0 else 0)
        f.lathe(start - lean * 0.012, lean, [(0, 0.0120), (0.014, 0.0115), (0.020, 0.0062), (long * 0.55, 0.0050), (long * 0.56, 0.0034), (long, 0.0024)], "chrome", "Head_M", sides=12)
        f.ball(start + lean * (long - 0.006), 0.0076 if i else 0.0100, "alarm" if i == 0 else "signal", "Head_M", detail=(12, 8))
        if i % 2 == 0:
            f.rod(start + lean * long * 0.60 - V(0.018, 0, 0), start + lean * long * 0.60 + V(0.018, 0, 0), 0.0020, "chrome", "Head_M", sides=8)
    f.tube([at(math.sin(a) * 0.098, 0.030, 0.018 + 0.107 * math.cos(a)) for a in [-1.62 + 3.24 * k / 44 for k in range(45)]], [(0.010, 0.0055)] * 45, "chrome", "Head_M", sides=10, up=V(0, 1, 0))

    front = people.torso(f, "suit", big=0.98, shoulders=1.06, hem=-0.04)
    body = people.spine(f)

    # A meter on the chest that is always full
    for i in range(7):
        z, wide = chest.z + 0.060 - i * 0.032, 0.074 - 0.006 * abs(i - 2)
        for s in (-1, 1):
            f.sheet([[front(s * (0.012 + wide * k / 6), z + d + 0.010 * k / 6, 0.0045) for k in range(7)] for d in (-0.009, 0.009)], "alarm" if i == 0 else "signal", body, thickness=0.003, subdivide=0)
    f.tube([front(0, z, 0.004) for z in [root.z + 0.02 + (neck.z - 0.05 - root.z) * k / 12 for k in range(13)]], [0.0040] * 13, "chrome", body, sides=8)

    for s in (-1, 1):  # the suit is padded, and sewn in panels
        seams = [[(0.088, chest.z + 0.085), (0.094, chest.z + 0.02), (0.084, chest.z - 0.06), (0.070, chest.z - 0.13), (0.066, root.z + 0.06), (0.072, root.z + 0.0)]]
        seams += [[(0.012, z), (0.040, z - 0.006), (0.069, z - 0.018)] for z in (chest.z - 0.158, chest.z - 0.184, chest.z - 0.210, chest.z - 0.236)]
        seams += [[(0.010, chest.z + 0.082), (0.040, chest.z + 0.090), (0.088, chest.z + 0.085)]]
        for seam in seams:
            f.tube([front(s * x, z, 0.0025) for x, z in seam], [(0.0042, 0.0030)] * len(seam), "plates", body, sides=6, smooth_path=2)
        for x, z in ((0.088, chest.z + 0.085), (0.080, chest.z - 0.075), (0.068, root.z + 0.055)):
            f.ball(front(s * x, z, 0.004), (0.0062, 0.0040, 0.0062), "chrome", body, detail=(10, 6))
    # The coat
    waist = root.z + 0.052  # where the skirt is sewn on
    layers = ((waist - 0.016, 0.80, 0.174, 0.138), (root.z + 0.095, 0.80, 0.166, 0.132), (chest.z - 0.09, 0.82, 0.168, 0.132), (chest.z + 0.03, 0.86, 0.186, 0.134), (shoulder.z - 0.02, 0.88, 0.194, 0.124), (shoulder.z + 0.036, 0.94, 0.166, 0.102), (neck.z - 0.020, 1.05, 0.094, 0.084))
    coat, weights, sewn = clothes.top(f, "coat", [(z, wide, deep, chest.y + 0.006) for z, _, wide, deep in layers], wide=(0.080, 0.067, 0.060, 0.052), folds=1.9, gap=[(z, gap) for z, gap, _, _ in layers], faces=11500)
    for s in (-1, 1):
        rim = []
        for k in range(25):
            z = waist + (shoulder.z + 0.010 - waist) * k / 24
            a = np.interp(z, [l[0] for l in layers], [l[1] for l in layers]) + 0.05
            out = V(s * math.sin(a), -math.cos(a), 0)
            rim.append(sewn(V(0, chest.y, z) + out * 0.5, -out, 0.001)[0])
        for _ in range(4):  # a straight edge, whatever the folds do
            rim = [rim[0]] + [(a + b * 2 + c) / 4 for a, b, c in zip(rim, rim[1:], rim[2:])] + [rim[-1]]
        f.tube([p + V(0, -0.003, 0) for p in rim], [0.0050] * 25, "signal", weights, sides=8)
    low = bones["Ankle_L"].z + 0.05
    # A belt covers where the skirt of the coat is sewn on, and a roll of cloth where the collar is
    belt = []
    for k in range(49):
        a = 0.86 + (2 * math.pi - 1.72) * k / 48
        out = V(math.sin(a), -math.cos(a), 0)
        belt.append(sewn(V(0, chest.y + 0.006, waist) + out * 0.5, -out, 0.0015)[0])
    for _ in range(6):  # it is stiff, and does not go into the folds
        belt = [belt[0]] + [(a + b * 2 + c) / 4 for a, b, c in zip(belt, belt[1:], belt[2:])] + [belt[-1]]
    f.tube(belt, [(0.0075, 0.0200)] * 49, "suit", weights, sides=10, up=V(0, 0, 1))
    away = lambda p: (p - V(0, chest.y + 0.006, p.z)).normalized()
    for up, more in ((-0.0195, 0.0055), (0.0195, 0.0010)):  # the skirt gets wider below it
        f.tube([p + V(0, 0, up) + away(p) * more for p in belt], [0.0028] * 49, "chrome", weights, sides=6)
    for k in (4, 12, 20, 28, 36, 44):
        a = 0.86 + (2 * math.pi - 1.72) * k / 48
        out = V(math.sin(a), -math.cos(a), 0)
        f.box(belt[k] + out * 0.0065, (0.022, 0.007, 0.028), "chrome", weights, bevel=0.003, turn=Matrix.Rotation(a, 4, "Z"))
    roll = [V(math.sin(a) * 0.092, neck.y + 0.012 - math.cos(a) * 0.080, neck.z - 0.040 - 0.030 * math.exp(-((min(a, 2 * math.pi - a) - 0.62) / 0.28) ** 2)) for a in [0.62 + (2 * math.pi - 1.24) * k / 40 for k in range(41)]]
    f.tube(roll, [0.0175 * min(1.0, 0.45 + 0.14 * min(k, 40 - k)) for k in range(41)], "coat", "Chest_M", sides=12)
    follow = people.skirt(f, "coat", waist, low, 0.174, 0.138, flare=1.88, gap=0.84, folds=9, lining="lining", legs=0.45, fold=0.10, opens=0.57)
    for s in (-1, 1):
        edge = []
        for i in range(11):
            t = i / 10
            size = (1 + 0.88 * t) * (1 + 0.10 * t)
            side = 0.84 + 0.57 * t ** 0.5  # as the coat, beside the leg and not on it
            edge.append(V(s * math.sin(side) * 0.174 * size, chest.y + 0.012 - math.cos(side) * 0.138 * size - 0.003, waist + (low - waist) * t))
        f.tube(edge, [0.0046] * 11, "signal", follow, sides=8)

    # The collar is a dish, to hear the next world.
    dish = []
    for r in (0.0, 0.33, 0.66, 1.0):
        dish.append([V(math.sin(a) * (0.088 + 0.150 * r), neck.y + 0.014 - math.cos(a) * (0.074 + 0.105 * r), neck.z - 0.045 + 0.030 * r + 0.170 * r ** 1.6 * (0.5 - 0.5 * math.cos(a)) ) for a in [1.02 + (2 * math.pi - 2.04) * k / 36 for k in range(37)]])
    f.sheet(dish, "coat", "Chest_M", thickness=0.008)
    f.sheet([[p + (V(0, neck.y, p.z + 0.02) - p).normalized() * 0.009 for p in row] for row in dish], "lining", "Chest_M", thickness=0)
    f.tube(dish[-1], [0.0060] * 37, "chrome", "Chest_M", sides=8)
    for k in range(3, 37, 5):
        f.tube([row[k] + (V(0, neck.y, row[k].z + 0.02) - row[k]).normalized() * 0.010 for row in dish], [0.0030] * 4, "signal", "Chest_M", sides=6)

    for side in "LR":
        shoulder_, elbow, wrist = (bones.side(n, side) for n in ("Shoulder", "Elbow", "Wrist"))
        clothes.cuff(f, side, "chrome", 0.054, start=0.84, long=0.10)
        down = (elbow - shoulder_).normalized()
        over = (V(0, 0, 1) - down * down.z).normalized()
        ahead = down.cross(over)
        for i in reversed(range(3)):  # plates over the shoulder, each of them over the next one
            rows = []
            for t, r in ((0.0, 0.0), (0.02, 0.004), (0.10, 0.0075), (0.112, 0.0060)):
                r += 0.1010 - 0.0050 * i
                turn = 1.35 - 0.10 * i
                rows.append([shoulder_ + down * ((0.05 + 0.082 * i + t) * (elbow - shoulder_).length) + (over * math.cos(a) + ahead * math.sin(a)) * r for a in [turn * (2 * k / 16 - 1) for k in range(17)]])
            f.sheet(rows, "plates", f"Shoulder_{side}", thickness=0.005)
            f.tube(rows[2], [0.0026] * 17, "chrome", f"Shoulder_{side}", sides=6)
            for k in (2, 14):
                f.ball(rows[1][k], 0.0046, "chrome", f"Shoulder_{side}", detail=(8, 5))
        for t in (0.42, 0.56, 0.70):
            f.lathe(shoulder_.lerp(elbow, t), elbow - shoulder_, [(0, 0.070), (0.002, 0.086 - 0.012 * t), (0.007, 0.086 - 0.012 * t), (0.009, 0.068)], "signal", f"Shoulder_{side}", sides=24, closed=False)
        clothes.hand(f, side, "skin", thick=0.0098, claws="signal")
        clothes.trousers(f, side, "suit", wide=(0.094, 0.078, 0.058, 0.052, 0.050), tucked=True, folds=1.35)
        _armour(f, side)
        clothes.boot(f, side, "boots", "plates", "chrome", high=0.72, buckles=0, heel=0.044, toe="square", cap="toe", stitch="signal", thick=0.026)
        _shin(f, side)
        _foot(f, side)
        knee, ankle = bones.side("Knee", side), bones.side("Ankle", side)
        f.tube([knee.lerp(ankle, t) + V(0, -0.0785 + 0.012 * t, 0) for t in (0.34, 0.5, 0.66, 0.82)], [0.0040] * 4, "signal", f"Knee_{side}", sides=8)
    guitars.give(f, guitars.dish, body="shell", light="signal", metal="chrome", alarm="alarm")
    return f


def _armour(f, side):
    """Seams, panels and a plate over the knee, so that the suit is made of pieces."""
    hip, knee, ankle = (f.bones.side(n, side) for n in ("Hip", "Knee", "Ankle"))
    leg, s = sculpt.tree(f.parts[-1]), 1 if side == "L" else -1
    weights = f.bend(f"Hip_{side}", f"Knee_{side}", f"Ankle_{side}")
    middle = lambda t: hip.lerp(knee, t) if t < 1 else knee.lerp(ankle, t - 1)

    def on(t, a, out=0.0):
        """A point on the leg. t is 0 at the hip and 1 at the knee, and a is 0 at the front and a right angle on the outside."""
        way = V(s * math.sin(a), -math.cos(a), 0)
        hit = leg.ray_cast(middle(t) + way * 0.4, -way)[0]
        return (hit or middle(t) + way * 0.08) + way * out

    def line(places, thick, material, out=0.0008):
        way = [on(t, a, out) for t, a in places]
        f.tube([way[0]] + [(a + b * 2 + c) / 4 for a, b, c in zip(way, way[1:], way[2:])] + [way[-1]], [thick] * len(way), material, weights, sides=6, closed=False)

    for a in (0.95, 1.75):  # a stripe down the outside, with a light in it
        line([(0.16 + 0.60 * k / 14, a) for k in range(15)], 0.0024, "shell")
    line([(0.22 + 0.46 * k / 12, 1.35) for k in range(13)], 0.0030, "signal")
    for t, dip in ((0.44, 0.05), (0.76, -0.04)):  # and around
        line([(t + dip * math.cos(a), a) for a in [2 * math.pi * k / 28 for k in range(29)]], 0.0026, "shell")
    line([(0.20 + 0.52 * k / 12, -0.50 + 0.25 * k / 12) for k in range(13)], 0.0022, "shell")
    for rows, material, out in (((0.86, 0.90, 0.955, 1.01, 1.065, 1.11, 1.14), "plates", 0.007), ):
        plate = []
        for i, t in enumerate(rows):
            wide = (0.42, 0.66, 0.80, 0.84, 0.78, 0.60, 0.34)[i]
            plate.append([on(t, wide * (k / 8 - 1), out + 0.007 * (1 - (k / 8 - 1) ** 2) * (1 - abs(i - 3) / 4)) for k in range(17)])
        f.sheet(plate, material, weights, thickness=0.006, subdivide=1)
        rim = plate[0] + [row[-1] for row in plate[1:]] + plate[-1][-2::-1] + [row[0] for row in plate[-2::-1]]
        f.tube(rim, [0.0028] * len(rim), "chrome", weights, sides=6, smooth_path=1, closed=False)
        for row in (1, 2, 4, 5):  # ribs, and a bolt at each end of them
            rib = [p + V(0, -0.004, 0) for p in plate[row][3:14]]
            f.tube(rib, [(0.0034, 0.0020)] * len(rib), "plates", weights, sides=6)
            for p in (rib[0], rib[-1]):
                f.ball(p + V(0, -0.001, 0), 0.0036, "chrome", weights, detail=(6, 5))
        line_ = [p + V(0, -0.005, 0) for p in plate[3][3:14]]
        f.tube(line_, [0.0026] * len(line_), "signal", weights, sides=6)
    line([(0.985 + 0.02 * math.cos(a), a) for a in [0.8 + (2 * math.pi - 1.6) * k / 24 for k in range(25)]], 0.0060, "shell")


def _shin(f, side):
    """Rings of armour around the boot, one above the other as on a lobster, and a plate over the instep."""
    knee, ankle = f.bones.side("Knee", side), f.bones.side("Ankle", side)
    for i, t in enumerate((0.40, 0.52, 0.64, 0.76)):
        r = 0.0700 - 0.0125 * (t - 0.28) / 0.72
        f.lathe(knee.lerp(ankle, t), ankle - knee, [(0, r - 0.004), (0.003, r + 0.0028), (0.012, r + 0.0036), (0.034, r + 0.0048), (0.038, r + 0.0030), (0.039, r - 0.004)], "plates", f"Knee_{side}", sides=26, closed=False)
        for a in (-0.75, 0.75):
            way = V(math.sin(a), -math.cos(a), 0)
            f.ball(knee.lerp(ankle, t) + (ankle - knee).normalized() * 0.022 + way * (r + 0.0045), 0.0036, "chrome", f"Knee_{side}", detail=(6, 5))


def _foot(f, side):
    """Plates over the instep, one over the other up to the one over the toes, and the seam of the shin goes on between them."""
    ankle, toes = f.bones.side("Ankle", side), f.bones.side("Toes", side)
    ahead = V(toes.x - ankle.x, toes.y - ankle.y, 0)
    length = ahead.length
    ahead.normalize()
    across, bend = V(-ahead.y, ahead.x, 0), f.foot(side)
    shapes = [sculpt.tree(part) for part in f.parts if part.data.materials and part.data.materials[0].name.split(".")[0] in ("boots", "toe")][-2:]

    def on(d, a, out):
        """d: how far ahead of the ankle. a: 0 is above, and 1.57 beside the foot."""
        middle = V(ankle.x, ankle.y, 0.045) + ahead * d
        way = across * math.sin(a) + V(0, 0, 1) * math.cos(a)
        hits = [hit for hit in (tree.ray_cast(middle + way * 0.3, -way)[0] for tree in shapes) if hit and hit.z < ankle.z + 0.030]
        return max(hits, key=lambda p: (p - middle).length) + way * out if hits else None

    for d, wide in ((length * 0.56, 1.10), (length * 0.76, 1.15), (length * 0.96, 1.20)):
        band = [p for p in (on(d, wide * (k / 8 - 1), 0.0022) for k in range(17)) if p]
        f.tube(band, [(0.0030, 0.0125)] * len(band), "toe", bend, sides=8, up=ahead)
        for a in (-0.8, 0.8):
            place = on(d, a * wide, 0.0052)
            if place:
                f.ball(place, 0.0034, "chrome", bend, detail=(6, 5))
    seam = [p for p in (on(d, 0.0, 0.0058) for d in np.linspace(length * 0.44, length + 0.036, 12)) if p]
    f.tube(seam, [0.0034] * len(seam), "signal", bend, sides=6)
    edge = [p for p in (on(length + 0.040, 1.25 * (k / 8 - 1), 0.0024) for k in range(17)) if p]
    f.tube(edge, [0.0028] * len(edge), "signal", bend, sides=6)


def _stars(name):
    """The night between the worlds."""
    def make(s):
        place = s.node("ShaderNodeTexCoord")
        points = s.node("ShaderNodeTexVoronoi", feature="F1")
        points.inputs["Scale"].default_value = 46.0
        s.link(place.outputs["Object"], points.inputs["Vector"])
        star = s.math("LESS_THAN", points.outputs["Distance"], 0.13)
        cloud = s.math("MULTIPLY", s.ramp(s.noise(5, 6), 0.45, 0.85), 0.55)
        s.finish((0.010, 0.012, 0.045), 0.0, 0.5, glow=s.mix(star, s.mix(cloud, s.rgb((0.004, 0.006, 0.035)), s.rgb((0.10, 0.05, 0.55))), s.rgb((0.55, 0.80, 1.0))))
    return surface.keep(name, make)
