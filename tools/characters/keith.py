"""Noise-Complaint Keith, straight out of bed, with his decibel meter."""
import math
import random

from mathutils import Matrix

import clothes
import guitars
import people
import surface
from kit import Figure, V


SKIN = (0.534, 0.284, 0.203)


def build(bones):
    f = Figure("keith", bones)
    f.materials = {
        "skin": people.skin(SKIN, rough=0.74, bumps=0.4),
        "hair": people.hair((0.46, 0.43, 0.40), dark=0.48),
        "robe": people.cloth("robe", (0.034, 0.140, 0.170), bumps=1.0, grain=0.45),
        "thread": people.cloth("thread", (0.008, 0.036, 0.046), bumps=0.0, wear=0, grain=0),
        "trim": people.cloth("trim", (0.42, 0.33, 0.20), bumps=0.7),
        "pyjamas": _stripes("pyjamas", (0.55, 0.60, 0.70), (0.13, 0.20, 0.42)),
        "slippers": _tartan("slippers"),
        "sole": surface.plain("sole", (0.05, 0.045, 0.04), rough=0.8),
        "muffs": surface.plain("muffs", (0.80, 0.19, 0.02), rough=0.35, grain=20, bumps=0.1),
        "black": surface.leather("black", (0.02, 0.02, 0.022), rough=0.45, bumps=0.3, worn=0.35),
        "steel": surface.metal("steel", (0.55, 0.55, 0.57)),
        "screen": surface.glow("screen", (0.90, 0.06, 0.02)),
        **people.eyes(iris=(0.16, 0.24, 0.26)),
    }
    f.head_size = (1.27, 0.062)
    head = people.Head(f)
    head.face(soft=40, creases=0.6, full=0.60, cords=0.3, modelled=0.6, lines=1.0, contour=0.65, bald=1.0, seed=8, wide=1.05, nose=1.20, nostrils=1.10, hook=2.0, cheeks=1.10, chin=0.95, jaw=0.98, neck=43, brow=1.1, age=0.75, smile=-4.5, mouth=22, lips=0.75, upper=4.6, lower=4.2, angry=0.9, slant=0.4, lip_color=(0.40, 0.16, 0.13), tone=SKIN, stubble=(0.30, 0.20, 0.17))
    head.look()
    head.brows("hair", thick=1.55, angry=0.9, high=5.5, wild=0.25, count=18)
    at = head.at
    head.moustache("hair", long=36, drop=0.9, thick=1.15)

    # What is left of his hair, and it did not sleep well
    any_ = random.Random(3)
    for s in (-1, 1):
        for row in range(5):
            for i in range(14):
                a = 1.22 + i * 0.146 + any_.uniform(-0.05, 0.05)
                wild = any_.random() ** 3  # most of it lies close to the head, and some of it stands up
                aside = any_.uniform(-0.45, 0.45)
                head.tuft((s * 90 * math.sin(a), 15 - 100 * math.cos(a), 32 - row * 12 + any_.uniform(-4, 4)), (s * 0.35 * math.cos(a), 0.75, -0.75 + aside), any_.uniform(26, 48), any_.choice((1.8, 2.6, 3.4, 4.6)), any_.uniform(1.3, 2.2),
                          lift=(0.8, 2.6 + 0.5 * row, 3.6 + 5 * wild, 3.0 + 15 * wild), bend=(0, 0.2, aside + 1.6 * wild), seed=i + row * 17 + 2, around=5, rows=7, taper=(0.8, 1.0, 0.0), ridges=0)
    for i in range(11):  # what grows on the left has to cover the right too
        y = -46 + 9.5 * i
        head.tuft((74 - 0.004 * (y - 10) ** 2, y, 66), (-1, 0.10 + 0.05 * math.sin(i * 2.3), 0.4), 138 + 14 * math.sin(i * 1.9), 3.0 + 0.7 * math.sin(i * 3.3), 1.2, lift=(0.4, 2.2, 2.6, 2.2, 2.0 + 2.5 * abs(math.sin(i * 1.3))), bend=(0, 0.35 * math.sin(i * 1.7 + 1), 0), seed=80 + i, around=6, rows=12, steps=10, taper=(0.8, 1.0, 0.05), ridges=1)

    head.glasses("black", size=0.0225, square=True, thick=0.0025, high=-0.004)

    # Ear defenders. They do not help.
    for s in (-1, 1):
        f.lathe(at(s * 0.086, 0.010, -0.004), V(s, 0, 0), [(0, 0.033), (0.003, 0.0365), (0.010, 0.0375), (0.014, 0.0365), (0.016, 0.034)], "black", "Head_M", sides=40, squash=1.0)
        f.lathe(at(s * 0.101, 0.010, -0.004), V(s, 0, 0), [(0, 0.0345), (0.002, 0.0365), (0.012, 0.0365), (0.016, 0.0355), (0.0185, 0.0325), (0.0192, 0.0300), (0.0180, 0.0285), (0.0200, 0.0270), (0.0255, 0.0225), (0.0290, 0.0150), (0.0305, 0.0070), (0.0308, 0)], "muffs", "Head_M", sides=40)
        f.lathe(at(s * 0.1318, 0.010, -0.004), V(s, 0, 0), [(0, 0.0085), (0.0016, 0.0080), (0.0020, 0.0060), (0.0014, 0.0040), (0.0014, 0)], "black", "Head_M", sides=20)
    f.tube([at(math.cos(a) * 0.110, 0.012, 0.008 + math.sin(a) * 0.122) for a in [math.pi * k / 32 for k in range(33)]], [(0.0045, 0.014)] * 33, "black", "Head_M", sides=10, up=V(0, 1, 0))

    front = people.torso(f, "pyjamas", big=1.06, belly=0.075)
    chest, neck, root, shoulder = (bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))
    body = people.spine(f)
    for i in range(5):
        f.ball(front(0, root.z + 0.03 + i * 0.062, 0.003), (0.0085, 0.005, 0.0085), "trim", body, detail=(12, 8))

    # The dressing gown is open, because nobody ties it at two in the morning.
    gap = [(root.z - 0.018, 1.30), (root.z + 0.05, 1.26), (root.z + 0.14, 1.12), (chest.z - 0.06, 0.74), (chest.z + 0.05, 0.48), (shoulder.z - 0.02, 0.42), (shoulder.z + 0.035, 0.50), (neck.z - 0.030, 0.80), (neck.z, 1.0)]
    robe, weights, on = clothes.top(f, "robe", people.shape(f, big=1.06, belly=0.075, hem=-0.030, collar=-0.012, out=0.020), wide=(0.088, 0.077, 0.071, 0.062), folds=2.0, gap=gap, faces=11500)
    clothes.seams(f, "thread", weights, on, root.z, arm=0.088)
    middle = chest.y + 0.008
    for s in (-1, 1):  # a shawl collar, from the hem to behind the neck
        edge = []
        for z, a in gap[:-1]:
            out = V(s * math.sin(a + 0.10), -math.cos(a + 0.10), 0)
            edge.append(on(V(0, middle, z) + out * 0.45, -out, 0.006)[0])
        edge += [V(s * 0.072, neck.y - 0.012, neck.z + 0.008), V(s * 0.060, neck.y + 0.050, neck.z + 0.020), V(0, neck.y + 0.078, neck.z + 0.022)]
        wide = [0.022, 0.023, 0.025, 0.027, 0.029, 0.030, 0.029, 0.026, 0.024, 0.023, 0.022]
        f.tube(edge, [(w, 0.0075) for w in wide], "trim", weights, sides=12, up=V(0, -1, 0), smooth_path=1)
    # A pocket on the chest, with a handkerchief
    lay = lambda a, z, out: on(V(0, middle, z) + V(math.sin(a), -math.cos(a), 0) * 0.45, V(-math.sin(a), math.cos(a), 0), out)[0]
    a_, z_ = -0.92, chest.z + 0.005
    f.sheet([[lay(a_ + d, z_ + up - 0.006 * (1 - abs(d) / 0.17) * (up < -0.03), 0.0060) for d in (-0.17, -0.085, 0, 0.085, 0.17)] for up in (-0.040, -0.015, 0.010, 0.030)], "robe", weights, thickness=0.005, subdivide=0)
    f.tube([lay(a_ + d, z_ + 0.030, 0.0090) for d in (-0.18, -0.09, 0, 0.09, 0.18)], [(0.0036, 0.0075)] * 5, "trim", weights, sides=8, up=V(0, 0, 1))
    for d, high in ((-0.075, 0.026), (0.075, 0.024), (0.0, 0.036)):
        near = 0.0100 if d == 0 else 0.0070
        f.sheet([[lay(a_ + d + w * wide, z_ + 0.026 + high * up, near - 0.002 * abs(w)) for w in (-1, -0.5, 0, 0.5, 1)] for up, wide in ((0, 0.085), (0.5, 0.058), (0.85, 0.022), (1.0, 0.006))], "pyjamas", weights, thickness=0.0035, subdivide=0)
    close = lambda a, z, out: on(V(0, middle, z) + V(math.sin(a), -math.cos(a), 0) * 0.45, V(-math.sin(a), math.cos(a), 0), out)[0]
    follow = people.skirt(f, "robe", root.z - 0.012, bones["Knee_L"].z - 0.10, 0.202, 0.184, flare=1.30, gap=1.36, folds=9, fit=lambda a: close(a, root.z - 0.012, 0.004))  # behind the guitar
    belt = [close(1.33 + (2 * math.pi - 2.66) * k / 40, root.z + 0.004, 0.008) for k in range(41)]
    for _ in range(3):  # it is tight, and lies over the folds
        belt = belt[:1] + [(p + q * 2 + r) / 4 for p, q, r in zip(belt, belt[1:], belt[2:])] + belt[-1:]
    f.tube([p + (p - V(0, middle, p.z)).normalized() * 0.003 for p in belt], [(0.006, 0.026)] * 41, "trim", weights, sides=10, up=V(0, 0, 1))
    for s in (-1, 1):
        end = belt[0 if s > 0 else -1]  # what is left of it hangs down there
        f.tube([end + V(s * (0.008 + 0.010 * t), -0.004, 0.004 - 0.17 * t) for t in (0, 0.3, 0.6, 1)], [0.0085] * 4, "trim", follow, sides=8, smooth_path=1)
    for side in "LR":
        clothes.cuff(f, side, "trim", 0.064)
        clothes.trousers(f, side, "pyjamas", wide=(0.080, 0.080, 0.074, 0.070, 0.070), folds=1.4)
        clothes.hand(f, side, "skin", thick=0.0116)
        people.shoe(f, side, "slippers", "sole", big=1.10, low=True)

    # The decibel meter hangs from his neck, and it is in the red.
    meter = front(0.020, chest.z - 0.015, 0.024)
    turn = Matrix.Rotation(0.10, 4, "Y")
    f.box(meter, (0.078, 0.028, 0.125), "muffs", "Chest_M", bevel=0.009, segments=4, turn=turn)
    f.box(meter + turn.to_3x3() @ V(0, -0.0135, 0.026), (0.060, 0.006, 0.044), "black", "Chest_M", bevel=0.003, turn=turn)
    f.text("120", meter + turn.to_3x3() @ V(0, -0.0172, 0.026), 0.026, "screen", "Chest_M", turn @ Matrix.Rotation(math.pi / 2, 4, "X"))
    for i in range(3):
        f.ball(meter + turn.to_3x3() @ V(-0.020 + i * 0.020, -0.014, -0.020), (0.0068, 0.004, 0.0068), "black", "Chest_M", detail=(12, 8))
    f.ball(meter + V(0.008, 0, 0.076), 0.018, "black", "Chest_M", detail=(18, 12))
    f.tube([meter + V(0, 0.004, 0.066), front(0.036, shoulder.z - 0.020, 0.004), V(0.078, chest.y - 0.030, neck.z - 0.012), V(0, neck.y + 0.074, neck.z + 0.012), V(-0.078, chest.y - 0.030, neck.z - 0.012), front(-0.036, shoulder.z - 0.020, 0.004), meter + V(0, 0.004, 0.066)], [0.0034] * 7, "black", "Chest_M", sides=8, smooth_path=2, closed=False)
    guitars.give(f, guitars.muffs, shell="muffs", soft="black", screen="screen")
    return f


def _tartan(name):
    """Slippers from the shop where he has bought them since 1974."""
    def make(s):
        place = s.node("ShaderNodeTexCoord").outputs["Object"]
        parts = s.node("ShaderNodeSeparateXYZ")
        s.link(place, parts.inputs[0])
        far = lambda i, broad, low: s.ramp(s.math("PINGPONG", parts.outputs[i], broad), broad * low, broad * low + 0.0012)
        color = s.rgb((0.150, 0.012, 0.014))
        for i in (0, 1):
            color = s.mix(s.math("MULTIPLY", far(i, 0.021, 0.52), 0.72), color, s.rgb((0.008, 0.026, 0.022)))
        for i in (0, 1):
            color = s.mix(s.math("MULTIPLY", far(i, 0.021, 0.93), 0.8), color, s.rgb((0.48, 0.34, 0.09)))
        s.finish(color, 0.0, 0.85, height=s.math("MULTIPLY", s.noise(160, 4), 0.5))
    return surface.keep(name, make)


def _stripes(name, light, dark):
    def make(s):
        place = s.node("ShaderNodeTexCoord")
        wave = s.node("ShaderNodeTexWave", wave_type="BANDS", bands_direction="X")
        wave.inputs["Scale"].default_value = 9.0
        s.link(place.outputs["Object"], wave.inputs["Vector"])
        leg = s.node("ShaderNodeSeparateXYZ")  # on a leg they go around it at even distances, and so all the way down
        s.link(s.node("ShaderNodeAttribute", attribute_name="leg").outputs["Vector"], leg.inputs[0])
        around = s.math("ADD", s.math("MULTIPLY", s.math("SINE", s.math("MULTIPLY", s.math("ARCTAN2", leg.outputs[0], leg.outputs[1]), 14.0)), 0.5), 0.5)
        lines = s.mix(s.math("GREATER_THAN", leg.outputs[2], 0.5), wave.outputs[1], around)
        s.finish(s.mix(s.ramp(lines, 0.52, 0.62), s.rgb(light), s.rgb(dark)), 0.0, 0.8, height=s.math("MULTIPLY", s.noise(140, 4), 0.4))
    return surface.keep(name, make)
