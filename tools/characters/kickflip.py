"""Kid Kickflip, who lands every trick, and has the plasters to prove it."""
import math

import numpy as np
from mathutils import Matrix

import clothes
import guitars
import people
import sculpt
import surface
from kit import Figure, V


SKIN = (0.36, 0.175, 0.095)


def build(bones):
    f = Figure("kickflip", bones)
    f.head_size = (1.33, 0.090, True)
    f.materials = {
        "skin": people.skin(SKIN, rough=0.74, bumps=0.4),
        "hair": people.hair((0.025, 0.018, 0.014)),
        "hoodie": people.cloth("hoodie", (0.26, 0.62, 0.05), bumps=0.14, vary=0.94, grain=0.22, wear=0.20, relief=0.12, shaped=0.55),
        "rib": people.cloth("rib", (0.26, 0.62, 0.05), bumps=0.4, vary=0.92, ribs=150),
        "thread": people.cloth("thread", (0.10, 0.22, 0.02), bumps=0.0, wear=0, grain=0),
        "print": people.cloth("print", (0.015, 0.018, 0.02), bumps=0.3),
        "shorts": people.cloth("shorts", (0.07, 0.075, 0.10), bumps=0.6),
        "inside": people.cloth("inside", (0.004, 0.004, 0.006), bumps=0.3, rough=1.0, wear=0.3, shaped=0),  # the same cloth, where no light comes
        "cap": people.cloth("cap", (0.65, 0.05, 0.16), bumps=0.5),
        "cream": people.cloth("cream", (0.78, 0.74, 0.62), bumps=0.6),
        "shoes": people.cloth("shoes", (0.65, 0.05, 0.16), bumps=0.6),
        "plaster": people.cloth("plaster", (0.75, 0.48, 0.30), bumps=0.3),
        "deck": surface.paint("deck", (0.62, 0.05, 0.16), wear=0.35, under=(0.42, 0.27, 0.14)),
        "pads": surface.leather("pads", (0.03, 0.03, 0.035), rough=0.4, worn=0.6),
        "steel": surface.metal("steel", (0.55, 0.55, 0.57)),
        "tooth": surface.plain("tooth", (0.85, 0.83, 0.76), rough=0.25, grain=30, bumps=0.0),
        **people.eyes(iris=(0.17, 0.085, 0.030), size=0.42, white=(0.88, 0.86, 0.82)),
    }
    head = people.Head(f)
    at = head.at
    head.face(lines=0.7, contour=0.8, freckles=16, seed=31, wide=0.97, long=0.88, crown=0.97, nose=0.88, nostrils=1.08, cheeks=1.16, bones=0.80, full=0.85, creases=0.5, soft=40, chin=0.88, jaw=0.92, neck=42, cords=0, traps=False, brow=0.75, ears=1.05, apple=False, lips=1.15, mouth=23, smile=3.0, open_=3.0, eye=18.0, upper=7.4, lower=5.8, angry=0.35, slant=1.2,
              lip_color=(0.27, 0.085, 0.070), tone=SKIN, liner=(0.02, 0.01, 0.008), line=0.75)
    head.look(aside=0.10)
    head.brows("hair", thick=1.05, angry=0.45, high=2.0, arch=3.5)
    head.teeth("tooth", high=4.8)
    head.patch(0.5, -5, 34, 11.5, -0.10, "plaster")
    head.patch(0.5, -5, 11, 10.5, -0.10, "cream", thick=0.0022)
    head.patch(47, -35, 25, 9.5, 0.75, "plaster")
    head.patch(47, -35, 8, 8.5, 0.75, "cream", thick=0.0022)

    # Twists of hair from under the cap
    for i in range(30):
        a = 0.50 + (2 * math.pi - 1.0) * i / 29
        odd = math.sin(i * 7.7)
        side = abs(math.sin(a)) if math.cos(a) > 0 else 1.0
        for row in range(-1 if math.cos(a) < 0.72 else 0, 2 if math.cos(a) < 0.3 else 1):  # the highest ones come from below the cap
            root = (84 * math.sin(a), 14 - 98 * math.cos(a), 34 - row * 24 + (2 if math.cos(a) > 0.3 else 0))
            head.tuft(root, (0.35 * math.sin(a + odd), -0.35 * math.cos(a + odd), -1), (34 if math.cos(a) < 0.3 else 21) + 7 * odd, 6.6, 6.0, lift=(4.0, 8.0, 8.5 + 2 * odd, 6.0 + 3 * odd), bend=(0.5 * odd, 0.4 * math.cos(i), 0.2), seed=i + row * 40 + 2, around=8, rows=9, taper=(0.9, 1.0, 0.35), ridges=1, twist=5.0)
    ring = [0.75 + (2 * math.pi - 1.5) * k / 40 for k in range(41)]  # no skin between them and the cap
    f.tube([head.close(90 * math.sin(a), 14 - 104 * math.cos(a), 47, 0.6)[0] for a in ring], [(0.0026, 0.0200)] * 41, "hair", "Head_M", sides=8, up=V(0, 0, 1))
    for i in range(6):  # and some that fell over his forehead
        x = -34 + i * 13.5
        odd = math.sin(i * 4.1 + 1)
        head.tuft((x, -80, 35), (0.65 * odd, -0.1, -1), 25 + 6 * odd, 5.4, 4.4, lift=(1.0, 4.0, 5.5, 3.5), bend=(-0.9 * odd, 0, 0.1), seed=90 + i, around=8, rows=9, taper=(0.9, 1.0, 0.25), ridges=1, twist=4.0)

    # A cap, the wrong way round, as it should be.
    tilt = Matrix.Rotation(0.16, 3, "X")
    dome = []
    for i in range(9):
        up = i / 8 * math.pi / 2 * 0.99
        dome.append([at(0, 0.010, 0.059) + tilt @ V(math.sin(a) * 0.0945 * math.cos(up), -math.cos(a) * 0.106 * math.cos(up), math.sin(up) * 0.082) for a in [2 * math.pi * k / 36 for k in range(37)]])
    f.sheet(dome, "cap", "Head_M", thickness=0)
    f.ball(at(0, 0.010, 0.059) + tilt @ V(0, 0, 0.083), (0.009, 0.009, 0.006), "cream", "Head_M")
    f.tube([p + V(0, 0, 0.004) for p in dome[0]], [(0.0030, 0.0095)] * 37, "cap", "Head_M", sides=8, up=V(0, 0, 1), closed=False)
    f.tube([(p - at(0, 0.010, 0)) * 1.0 + at(0, 0.010, 0) + V(0, 0, -0.005) for p in dome[0]], [0.0036] * 37, "cream", "Head_M", sides=6, closed=False)
    for k in range(6):  # six pieces of cloth, and an eyelet in each
        a = 2 * math.pi * (k + 0.5) / 6
        side = lambda up, turn=0.0: at(0, 0.010, 0.059) + tilt @ V(math.sin(a + turn) * 0.0965 * math.cos(up), -math.cos(a + turn) * 0.108 * math.cos(up), math.sin(up) * 0.084)
        f.tube([side(math.pi / 2 * i / 10) for i in range(11)], [(0.0018, 0.0012)] * 11, "cap", "Head_M", sides=6)
        f.ball(side(0.95, 0.5), (0.0038, 0.0038, 0.0038), "cream", "Head_M", detail=(8, 6))
    peak = []
    for r in (0.95, 1.2, 1.45, 1.62):
        peak.append([at(0, 0.010, 0.055) + tilt @ V(math.sin(a) * 0.0945 * (1 + (r - 1) * 0.35), math.cos(a) * 0.106 * (0.45 + 0.55 * r) + (r - 1) * 0.050, -0.032 * (r - 0.95) - 0.012 * math.sin(a) ** 2 * (r - 0.9)) for a in [-1.15 + 2.3 * k / 16 for k in range(17)]])
    f.sheet(peak, "cap", "Head_M", thickness=0.006)

    front = people.torso(f, None, big=1.10, belly=0.012, hem=-0.050)
    rings = people.shape(f, big=1.10, belly=0.012)[1:]
    rings[0] = (bones["Root_M"].z + 0.040, rings[0][1] + 0.004, *rings[0][2:])  # the ribbed hem comes out of it below that
    hoodie, weights, on = clothes.top(f, "hoodie", rings, wide=(0.080, 0.071, 0.066, 0.056), folds=0.6, faces=10000)
    people._round_light(hoodie, 110, np.full(len(hoodie.data.vertices), 0.96))  # its folds are painted, and the light does not have to cut them out again
    body = people.spine(f)
    chest, neck, root, shoulder = (bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))
    clothes.seams(f, "thread", weights, on, root.z + 0.060, arm=0.080)
    # The shorts between their legs: behind they are plain, and in front and below they are flat and dark, and end soon under the hem, so that no low camera sees a separate piece there
    f.box(V(0, chest.y + 0.077, root.z + 0.006), (0.250, 0.020, 0.096), "shorts", "Root_M", bevel=0.008, segments=3)
    f.box(V(0, chest.y + 0.020, root.z + 0.004), (0.240, 0.126, 0.084), "inside", "Root_M", bevel=0.005, segments=2, turn=Matrix.Rotation(-0.14, 4, "X"))
    people.skirt(f, "rib", root.z + 0.072, root.z + 0.002, 0.154, 0.120, flare=1.10, folds=3, fold=0.012)  # over the shorts, and it comes out of the hoodie

    # The hood lies on his back, and its edge comes together under his chin
    c = sculpt.Clay((-165, -130, -150), (165, 215, 75), voxel=3.4)
    way, thick = [], []
    for k in range(41):
        a = -3.02 + 6.04 * k / 40
        far = (abs(a) / 3.02) ** 2
        way.append((math.sin(a) * (98 - 14 * far), 16 + math.cos(a) * (92 + 8 * far), -20 + 24 * math.cos(a) - 26 * far ** 2))
        thick.append(37 - 20 * far)
    c.path(way, thick)
    c.ball((0, (chest.y - neck.y) * 1000 + 118, -72), (82, 38, 74), k=22)
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    c.far -= clothes.ridges((np.arctan2(x, y - 16) * 60 + 0.8 * z + 16 * clothes.wander(x, y, z, 50)) / 36, 5.0)
    hood = f.add(c.mesh(neck, 4200), "hoodie", "Chest_M", sharp=100)
    people._round_light(hood, 30, np.full(len(hood.data.vertices), 0.85))
    for s in (-1, 1):
        f.tube([V(s * 0.040, chest.y - 0.076, neck.z - 0.052), front(s * 0.044, shoulder.z - 0.04, 0.010), front(s * 0.043, shoulder.z - 0.065, 0.010), front(s * 0.044, shoulder.z - 0.088, 0.010)], [0.0038] * 4, "cream", weights, sides=8, smooth_path=1)
    pocket = [[front(x * (0.110 - 0.030 * t), root.z + 0.058 + 0.080 * t, 0.013) for x in [k / 8 - 1 for k in range(17)]] for t in (0, 0.33, 0.66, 1)]
    f.sheet(pocket, "hoodie", body, thickness=0.010)

    for s in (-1, 1):  # the pocket is sewn on, and open at both sides
        for far in (0.92, 0.84):
            f.tube([front(s * far * (0.110 - 0.030 * t), root.z + 0.058 + 0.080 * t, 0.0190) for t in (0.04, 0.35, 0.65, 0.96)], [0.0013] * 4, "thread", body, sides=5)
        f.ball(front(s * 0.040, neck.z - 0.062, 0.018), (0.0062, 0.0040, 0.0062), "steel", "Chest_M", detail=(10, 6))  # an eyelet for the cord
        end = front(s * 0.044, shoulder.z - 0.088, 0.010)
        f.rod(end + V(0, 0, 0.004), end + V(0, 0, -0.014), 0.0046, "steel", weights, sides=8)
    f.tube([front(x, root.z + 0.130, 0.0190) for x in (-0.076, -0.04, 0, 0.04, 0.076)], [0.0013] * 5, "thread", body, sides=5)
    for side in "LR":  # stripes around the sleeves
        for low_, high_, cloth in ((0.40, 0.60, "cap"), (0.375, 0.415, "cream"), (0.585, 0.625, "cream")):
            clothes.around_arm(f, side, on, low_, high_, cloth, weights, out=0.0024 if cloth == "cream" else 0.0014)

    # A bolt on the chest
    bolt = [(-0.012, 0.060), (0.034, 0.060), (0.012, 0.018), (0.040, 0.018), (-0.028, -0.064), (-0.006, -0.008), (-0.036, -0.008)]
    middle = chest.z + 0.015
    rows = [[front(x * k * 1.25, middle + z * k * 1.25, 0.0075) for x, z in bolt + bolt[:1]] for k in (0.02, 0.5, 1.0)]
    f.sheet(rows, "cream", weights, thickness=0.003, subdivide=0)

    for side in "LR":
        clothes.cuff(f, side, "print", 0.055, start=0.86, long=0.11, turned=False)
        clothes.hand(f, side, "skin", thick=0.0102)
        hip, knee, ankle = (bones.side(n, side) for n in ("Hip", "Knee", "Ankle"))
        s = 1 if side == "L" else -1
        clothes.limb(f, [hip + V(-s * 0.014, 0.005, 0.030), hip + V(s * 0.004, 0, 0), hip.lerp(knee, 0.4) + V(s * 0.010, 0, 0), hip.lerp(knee, 0.8) + V(s * 0.010, 0, 0), knee + V(s * 0.008, 0, -0.020)], [0.070, 0.084, 0.096, 0.090, 0.090], "shorts", f.bend(f"Hip_{side}", f"Knee_{side}", f"Ankle_{side}", reach=0.05), (hip, knee + V(0, 0, 0.10), knee + V(0, 0, -0.03)), folds=1.3, faces=2600, shaped=0)
        clothes.leg(f, side, "skin")
        f.tube([knee.lerp(ankle, 0.52), knee.lerp(ankle, 0.56), knee.lerp(ankle, 0.75), knee.lerp(ankle, 0.98)], [0.0455, 0.0505, 0.0465, 0.045], "cream", f"Knee_{side}", sides=18, smooth_path=1, up=V(0, 1, 0))
        f.lathe(knee.lerp(ankle, 0.60), ankle - knee, [(0, 0.0495), (0.002, 0.0520), (0.014, 0.0515), (0.016, 0.0480)], "cap", f"Knee_{side}", sides=18, closed=False)
        people.shoe(f, side, "shoes", "cream", laces="cream", big=1.12, cap="cream", welt="shoes")
        elbow, wrist = bones.side("Elbow", side), bones.side("Wrist", side)
        out = V(0, 0.9, 0.35).normalized()
        f.ball(elbow + out * 0.052, (0.046, 0.034, 0.052), "pads", f.bend(f"Shoulder_{side}", f"Elbow_{side}", f"Wrist_{side}"), turn=out.to_track_quat("Y", "Z").to_matrix().to_4x4())

    # His board is on his back, because he plays with both hands.
    turn = Matrix.Rotation(0.62, 4, "Y")
    deck = V(0.0, chest.y + 0.176, chest.z - 0.045)
    rows = []
    for t in [i / 14 * 2 - 1 for i in range(15)]:
        end = max(0.0, abs(t) - 0.72) / 0.28
        wide = 0.074 * math.sqrt(max(0.004, 1 - end ** 2.2))
        rows.append([deck + turn.to_3x3() @ V(x * wide, 0.050 * end ** 1.6 * -1 + 0.007 * x * x * -1, t * 0.295) for x in [k / 5 - 1 for k in range(11)]])
    f.sheet(rows, "print", "Chest_M", thickness=0.011)
    f.sheet([[p + V(0, 0.0075, 0) for p in row] for row in rows], "cap", "Chest_M", thickness=0.001)
    for t in (-0.175, 0.175):
        axle = deck + turn.to_3x3() @ V(0, 0.030, t)
        side = turn.to_3x3() @ V(1, 0, 0)
        f.box(axle + V(0, -0.010, 0), (0.044, 0.030, 0.034), "steel", "Chest_M", bevel=0.005, turn=turn)
        f.rod(axle - side * 0.070, axle + side * 0.070, 0.006, "steel", "Chest_M", sides=10)
        for s in (-1, 1):
            f.lathe(axle + side * s * 0.050, side * s, [(0, 0.016), (0.003, 0.023), (0.021, 0.023), (0.024, 0.016)], "cream", "Chest_M", sides=20)
    guitars.give(f, guitars.board_, body="pads", under="deck", wheels="cream", sticker="shoes")
    return f
