"""The Foreman, who has never taken a shortcut, or a day off."""
import math

import numpy as np
from mathutils import Matrix

import clothes
import guitars
import hairs
import people
import surface
from kit import Figure, V


SKIN = (0.47, 0.235, 0.155)


def build(bones):
    f = Figure("foreman", bones)
    f.head_size = (1.27, 0.060)
    f.materials = {
        "skin": people.skin(SKIN, bumps=0.5),
        "hair": people.hair((0.36, 0.125, 0.035), light=1.8),
        "helmet": surface.paint("helmet", (0.85, 0.50, 0.02), wear=0.30, under=(0.62, 0.55, 0.42), rough=0.30),
        "vest": people.cloth("vest", (0.92, 0.24, 0.02), bumps=0.6),
        "stripe": surface.glow("stripe", (0.30, 0.32, 0.30), base=(0.68, 0.70, 0.66)),
        "shirt": _checks("shirt", (bones["Shoulder_L"], bones["Wrist_L"])),
        "trousers": people.cloth("trousers", (0.18, 0.125, 0.07), bumps=0.9, vary=0.6),
        "leather": surface.leather("leather", (0.20, 0.085, 0.030), rough=0.5, worn=0.8),
        "gloves": surface.leather("gloves", (0.075, 0.060, 0.050), rough=0.7, worn=0.5),
        "boots": surface.leather("boots", (0.105, 0.050, 0.020), rough=0.50, worn=0.9),
        "rubber": surface.leather("rubber", (0.030, 0.030, 0.034), rough=0.55, worn=0.5),
        "thread": people.cloth("thread", (0.40, 0.29, 0.15), bumps=0.0, wear=0, grain=0),
        "sole": surface.plain("sole", (0.02, 0.018, 0.016), rough=0.7),
        "kerchief": people.cloth("kerchief", (0.030, 0.085, 0.22), bumps=0.8),
        "steel": surface.metal("steel", (0.55, 0.55, 0.57)),
        **people.eyes(iris=(0.07, 0.17, 0.30)),
    }
    head = people.Head(f)
    at = head.at
    head.face(lines=0.85, contour=0.7, seed=21, soft=25, wide=1.08, nose=1.22, nostrils=1.22, hook=1.5, cheeks=1.08, bones=1.15, chin=1.15, jaw=1.16, neck=54, brow=1.35, ears=1.05, age=0.75, smile=-2.5, mouth=22, lips=0.85, upper=5.8, lower=4.4, angry=0.95, slant=0.2,
              lip_color=(0.40, 0.15, 0.11), tone=SKIN, stubble=(0.12, 0.035, 0.010), blush=1.3)
    head.look()
    head.brows("hair", thick=1.75, angry=0.95, high=3.0, wild=0.4, count=18)

    # A beard in locks, from ear to ear
    for i in range(118):
        a = ((i * 0.618034) % 1 * 2 - 1) * 1.52
        down = (i / 118) ** 0.9
        odd, other = math.sin(i * 6.3), math.sin(i * 2.9 + 1)
        a *= 1 - 0.30 * down
        place, normal = head.close(82 * math.sin(a), 4 - 86 * math.cos(a), -50 - 44 * down + (30 + 12 * down) * (abs(a) / 1.5) ** 2.2)
        long = (40 + 34 * down) * (1 - 0.45 * abs(a) / 1.5) + 11 * odd
        way = V(-0.16 * math.sin(a) + 0.20 * other, -0.24 * math.cos(a), -1).normalized()
        aside = V(math.cos(a), math.sin(a), 0) * 4.5 * odd
        points = [(place, normal)] + [(place + (normal * lift + way * long * t + aside * math.sin(t * 5)) / 1000, V(math.sin(a), -math.cos(a), 0.25).normalized()) for t, lift in ((0.18, 3.5), (0.42, 7.5 + other), (0.72, 8 + 3.0 * other), (1.0, 4 + 4 * other))]
        hairs.lock(f, points, 0.0066 + 0.0022 * other, 0.0040, "hair", "Head_M", seed=i + 2, around=7, rows=8, taper=(0.55, 1.0, 0.06), twist=0.7 * odd)
    for s in (-1, 1):  # up to the helmet
        for row in range(4):
            for k in range(3):
                head.tuft((s * 80, -20 + 11 * k, 40 - row * 16), (s * 0.05, -0.12, -1), 34, 5.2, 2.6, lift=(1.0, 3.5, 3.5, 2.0), seed=150 + row * 3 + k, around=7, rows=6)
    for row in range(4):
        for i in range(19):  # and what comes out of it at the back
            a = 1.65 + (2 * math.pi - 3.3) * (i + 0.5 * (row % 2)) / 18.5
            head.tuft((84 * math.sin(a), 15 - 100 * math.cos(a), 40 - row * 17), (0.1 * math.sin(i * 3), 0.05, -1), 36, 6.6, 2.8, lift=(1.0, 3.5, 4.0, 1.5), seed=180 + row * 19 + i, around=7, rows=6)
    head.moustache("hair", long=42, drop=0.8, thick=1.45, count=10)

    # Safety first
    tilt = Matrix.Rotation(-0.07, 3, "X")
    base = at(0, 0.012, 0.050)
    dome = []
    for i in range(10):
        up = i / 9 * math.pi / 2 * 0.99
        dome.append([base + tilt @ V(math.sin(a) * 0.106 * math.cos(up) ** 0.85, -math.cos(a) * 0.122 * math.cos(up) ** 0.85, math.sin(up) * 0.090) for a in [2 * math.pi * k / 40 for k in range(41)]])
    f.sheet(dome, "helmet", "Head_M", thickness=0)
    brim = [[base + tilt @ V(math.sin(a) * 0.106 * r, -math.cos(a) * (0.122 * r + (0.050 * (r - 1) / 0.14 if math.cos(a) > 0 else 0) * math.cos(a) ** 1.5 if math.cos(a) > 0 else 0.122 * r), -0.016 * (r - 1) / 0.14 * (1 if math.cos(a) > 0 else 0.4)) for a in [2 * math.pi * k / 40 for k in range(41)]] for r in (0.98, 1.05, 1.10, 1.14)]
    f.sheet(brim, "helmet", "Head_M", thickness=0.006)
    for x in (-0.034, 0, 0.034):
        ridge = [base + tilt @ V(x, math.cos(a) * 0.122 * 0.98, math.sin(a) * 0.090 * math.sqrt(1 - (x / 0.106) ** 2) + 0.003) for a in [0.45 + (math.pi - 0.75) * k / 14 for k in range(15)]]
        f.tube(ridge, [(0.009, 0.005)] * 15, "helmet", "Head_M", sides=10, up=V(1, 0, 0))

    front = people.torso(f, None, big=1.20, belly=0.045, shoulders=1.12, collar=-0.01)
    shirt, own, _ = clothes.top(f, "shirt", people.shape(f, big=1.20, belly=0.045, shoulders=1.06, collar=-0.01), wide=(0.088, 0.080, 0.062, 0.046), folds=1.85, faces=8600)
    body = people.spine(f)
    chest, neck, root, shoulder = (bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))
    clothes.collar(f, "shirt", chest, neck, wide=0.040, tip=0.020, up=-0.006)
    layers, gap = [], []
    for z, open_, wide, deep, lean in ((root.z - 0.030, 0.24, 0.208, 0.172, 0.018), (root.z + 0.04, 0.23, 0.206, 0.174, 0.022), (root.z + 0.12, 0.24, 0.200, 0.166, 0.022), (chest.z - 0.07, 0.26, 0.200, 0.158, 0.014), (chest.z + 0.03, 0.28, 0.206, 0.154, 0.004), (shoulder.z - 0.03, 0.34, 0.206, 0.148, 0), (shoulder.z + 0.036, 0.44, 0.186, 0.126, 0), (shoulder.z + 0.076, 0.58, 0.140, 0.104, 0), (shoulder.z + 0.094, 0.72, 0.100, 0.088, 0)):
        layers.append((z, wide, deep, chest.y + 0.008 - lean))
        gap.append((z, open_))
    vest, weights_, on = clothes.top(f, "vest", layers, folds=1.2, gap=gap, sleeves=False, faces=5500, wide=(0.090, 0.083, 0.068, 0.052), holes=0.103, stiff=0.45)
    clothes.under(f, shirt, own, vest, weights_, hole=0.103)
    clothes.armholes(f, vest, "leather", weights_, 0.103)
    around = lambda z, a, out=0.0: on(V(0, chest.y - 0.01, z) + V(math.sin(a), -math.cos(a), 0) * 0.5, V(-math.sin(a), math.cos(a), 0), out)[0]
    edge = lambda z: np.interp(z, [g[0] for g in gap], [g[1] for g in gap])
    for low, high in ((root.z - 0.012, root.z + 0.034), (chest.z - 0.105, chest.z - 0.055)):
        f.sheet([[around(low + (high - low) * v, edge(low) + 0.06 + (2 * math.pi - 2 * edge(low) - 0.12) * k / 90, 0.0045) for k in range(91)] for v in (0, 0.25, 0.5, 0.75, 1)], "stripe", weights_, thickness=0.002, subdivide=0)
    for s in (-1, 1):
        f.sheet([[around(z, s * (0.80 + d), 0.0045) for d in (-0.10, -0.05, 0, 0.05, 0.10)] for z in [chest.z - 0.050 + (shoulder.z + 0.030 - chest.z + 0.050) * k / 16 for k in range(17)]], "stripe", weights_, thickness=0.002, subdivide=0)
        rim = [around(z, s * (edge(z) + 0.035), 0.0015) for z in [root.z - 0.026 + (shoulder.z + 0.08 - root.z + 0.026) * k / 22 for k in range(23)]]
        f.tube(rim, [(0.0065, 0.0030)] * 23, "leather", weights_, sides=8, up=V(0, -1, 0))  # a bound edge

    # A pocket with pens on one side, and on the other one what he shouts into
    for a, z in ((-0.545, chest.z + 0.022),):
        lie = Matrix.Rotation(a, 4, "Z")
        flat = lambda d, up, out: around(z + up, a + d, out)
        f.sheet([[flat(d, up, 0.0050) for d in (-0.135, -0.07, 0, 0.07, 0.135)] for up in (-0.036, -0.012, 0.012, 0.030)], "vest", weights_, thickness=0.005, subdivide=0)
        for line in ([(-0.12, 0.026), (-0.12, -0.031), (0.0, -0.033), (0.12, -0.031), (0.12, 0.026)], [(-0.13, 0.020), (0, 0.020), (0.13, 0.020)]):
            f.tube([flat(d, up, 0.0082) for d, up in line], [0.0014] * len(line), "thread", weights_, sides=5)
        for d, material, high in ((-0.075, "steel", 0.052), (-0.030, "kerchief", 0.047), (0.050, "helmet", 0.060)):
            foot, tip = flat(d, 0.010, 0.0045), flat(d, 0.010, 0.0075) + V(0.004 * d / 0.05, 0, high - 0.010)
            f.rod(foot, tip, 0.0042, material, "Chest_M", sides=8)
            f.box(tip + lie.to_3x3() @ V(0, -0.0050, -0.012), (0.0026, 0.0020, 0.022), "steel", "Chest_M", bevel=0, turn=lie)
    a, z = 0.545, chest.z + 0.020
    lie = Matrix.Rotation(a, 4, "Z")
    set_ = around(z, a, 0.0120)
    f.box(set_, (0.044, 0.022, 0.074), "rubber", "Chest_M", bevel=0.005, turn=lie)
    stick = lambda x, y, up: set_ + lie.to_3x3() @ V(x, y, up)
    for i in range(5):
        f.box(stick(0, -0.0115, -0.026 + 0.0065 * i), (0.030, 0.0022, 0.0028), "steel", "Chest_M", bevel=0, turn=lie)
    f.box(stick(0, -0.0110, 0.021), (0.028, 0.0030, 0.016), "stripe", "Chest_M", bevel=0.001, turn=lie)
    f.rod(stick(0.013, 0, 0.034), stick(0.015, 0, 0.105), 0.0042, "rubber", "Chest_M", sides=8)
    f.lathe(stick(-0.010, 0, 0.036), V(0, 0, 1), [(0, 0.0075), (0.009, 0.0070), (0.010, 0)], "helmet", "Chest_M", sides=12)
    cord = [stick(0.004 * math.sin(i * 1.9) - 0.020 * (i / 26) + 0.0, -0.004 + 0.004 * math.cos(i * 1.9), -0.036 - 0.0034 * i) for i in range(27)]
    f.tube([around(p.z, math.atan2(p.x, -(p.y - chest.y + 0.01)), 0.0045 + 0.003 * (i % 2)) for i, p in enumerate(cord)], [0.0022] * 27, "rubber", weights_, sides=5)

    # A neckerchief against the dust
    clothes.kerchief(f, "kerchief", neck)

    # Everything he needs hangs on his belt
    people.band(f, front, root.z - 0.040, 0.196, 0.044, "leather", out=0.023)
    f.box(front(0, root.z - 0.040, 0.033), (0.062, 0.012, 0.050), "steel", "Root_M", bevel=0.004)
    # With the thighs, or they would hang below a leg that is lifted
    pouch = V(0.178, chest.y - 0.095, root.z - 0.085)
    f.box(pouch, (0.075, 0.060, 0.105), "leather", "Hip_L", bevel=0.012, turn=Matrix.Rotation(0.8, 4, "Z"), taper=(1.12, 1.25))
    for i, (material, high) in enumerate((("steel", 0.100), ("helmet", 0.085), ("steel", 0.075))):
        f.rod(pouch + V(-0.018 + i * 0.016, -0.004 + i * 0.012, 0.02), pouch + V(-0.020 + i * 0.018, -0.006 + i * 0.012, high), 0.0055, material, "Hip_L", sides=10)
    grip = V(-0.205, chest.y - 0.040, root.z - 0.045)
    f.rod(grip + V(0, 0, 0.02), grip + V(-0.012, 0, -0.150), 0.0115, "leather", "Hip_R", sides=12)
    f.box(grip + V(0, 0, 0.034), (0.030, 0.095, 0.030), "steel", "Hip_R", bevel=0.006)
    f.lathe(grip + V(0, -0.045, 0.034), V(0, -1, 0), [(0, 0.012), (0.006, 0.019), (0.020, 0.019), (0.022, 0)], "steel", "Hip_R", sides=18)

    for side in "LR":
        shoulder_, elbow, wrist = (bones.side(n, side) for n in ("Shoulder", "Elbow", "Wrist"))
        weights = f.bend(f"Scapula_{side}", f"Shoulder_{side}", f"Elbow_{side}", f"Wrist_{side}")
        f.lathe(elbow.lerp(wrist, 0.74), wrist - elbow, [(0, 0.070), (0.002, 0.079), (0.008, 0.083), (0.034, 0.078), (0.074, 0.062), (0.078, 0.052), (0.072, 0.026)], "gloves", f"Elbow_{side}", sides=20, closed=False)
        f.lathe(elbow.lerp(wrist, 0.745), wrist - elbow, [(0, 0.0800), (0.003, 0.0850), (0.009, 0.0862), (0.012, 0.0830)], "helmet", f"Elbow_{side}", sides=20, closed=False)
        clothes.hand(f, side, "gloves", thick=0.0126, fingers="skin")
        # What falls on his knuckles falls on this
        knuckles = [bones[f"{n}Finger1_{side}"] for n in ("Index", "Middle", "Ring", "Pinky")]
        inward = (bones[f"MiddleFinger3_{side}"] - bones[f"MiddleFinger2_{side}"]).normalized() - (knuckles[1] - wrist).normalized()
        along = (knuckles[1] - wrist).normalized()
        back = -(inward - along * inward.dot(along)).normalized()
        across = (knuckles[0] - knuckles[3]).normalized()
        f.tube([knuckles[0] + across * 0.009 + back * 0.0065 - along * 0.009] + [k + back * 0.0150 - along * 0.009 for k in knuckles] + [knuckles[3] - across * 0.009 + back * 0.0065 - along * 0.009], [(0.0030, 0.0065)] * 6, "helmet", f"Wrist_{side}", sides=8, up=back, smooth_path=2)
        clothes.trousers(f, side, "trousers", thread="thread", folds=1.4, wide=(0.102, 0.078, 0.075, 0.080, 0.084))
        knee = bones.side("Knee", side)
        # Knee pads of rubber: a shell with ribs, and two straps
        bent = f.bend(f"Hip_{side}", f"Knee_{side}", f"Ankle_{side}")
        f.pillow(knee + V(0, -0.080, 0.0), (0.056, 0.026, 0.070), "rubber", bent, corner=3.5, detail=(24, 12))
        for up in (-0.030, 0.0, 0.030):
            f.box(knee + V(0, -0.1055, up), (0.066 - 0.5 * abs(up), 0.008, 0.011), "helmet", bent, bevel=0.003)
        for up in (-0.044, 0.044):
            f.tube([knee + V(math.sin(a) * 0.089, 0.004 - math.cos(a) * 0.089, up) for a in [2 * math.pi * k / 24 for k in range(25)]], [(0.0035, 0.0095)] * 25, "rubber", bent, sides=6, up=V(0, 0, 1), closed=False)
        clothes.boot(f, side, "boots", "sole", "leather", high=0.34, buckles=0, heel=0.034, toe="work", cap="rubber", stitch="thread", thick=0.030)
    guitars.give(f, guitars.shovel, ahead=0.008, blade="steel", sign="helmet")
    return f


def _checks(name, arm):
    """Checks as a front has them, and along the arms from where they begin: arm is the shoulder and the wrist."""
    def make(s):
        place = s.node("ShaderNodeTexCoord").outputs["Object"]
        start, end = arm
        along = (end - start).normalized()
        up = along.cross(V(0, 1, 0)).normalized()
        back = up.cross(along)
        parts, both = s.node("ShaderNodeSeparateXYZ"), s.node("ShaderNodeCombineXYZ")
        s.link(place, parts.inputs[0])
        for i, value in enumerate((s.math("ABSOLUTE", parts.outputs[0]), parts.outputs[1], parts.outputs[2])):  # the right arm is like the left one
            s.link(value, both.inputs[i])

        def far(way):
            dot = s.node("ShaderNodeVectorMath", operation="DOT_PRODUCT")
            s.link(both.outputs[0], dot.inputs[0])
            dot.inputs[1].default_value = way
            return s.math("SUBTRACT", dot.outputs["Value"], start.dot(way))

        def dark(way):
            return s.ramp(s.math("ADD", s.math("MULTIPLY", s.math("SINE", way), 0.5), 0.5), 0.48, 0.56)

        on_arm = s.math("GREATER_THAN", far(along), -0.012)
        sleeve = s.math("ADD", dark(s.math("MULTIPLY", far(along), 100.0)), dark(s.math("MULTIPLY", s.math("ARCTAN2", far(back), far(up)), 8.0)))
        front = s.math("ADD", dark(s.math("MULTIPLY", parts.outputs[0], 100.0)), dark(s.math("MULTIPLY", parts.outputs[2], 100.0)))
        checks = s.math("ADD", s.math("MULTIPLY", sleeve, on_arm), s.math("MULTIPLY", front, s.math("SUBTRACT", 1.0, on_arm)))
        color = s.mix(s.math("MULTIPLY", checks, 0.5), s.rgb((0.34, 0.025, 0.022)), s.rgb((0.035, 0.022, 0.026)))
        s.finish(color, 0.0, 0.8, height=s.math("MULTIPLY", s.noise(260, 4), 0.35))
    return surface.keep(name, make)
