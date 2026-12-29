"""Hal Fyre, who owns the small print: a horned skull on fire, in a coat that should have burnt up long ago."""
import math
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

import clothes
import drawn
import guitars
import hairs
import people
import sculpt
import surface
from kit import Figure, V, rounder

BONE = (0.56, 0.43, 0.26)
FIRE = ((0.76, 0.33, 0.028), (0.50, 0.112, 0.003), (0.21, 0.017, 0.0), (0.040, 0.0012, 0.0))  # from its heart to its tips


def build(bones):
    f = Figure("fyre", bones)
    f.head_size = (1.20, 0.016)
    f.materials = {
        "skull": _bone("eye", BONE, drawn_on=True),  # export.py gives a face more room in the picture, and knows it by this name
        "bone": _bone("bone", tuple(c * 0.88 for c in BONE)),
        "teeth": _bone("teeth", (0.66, 0.51, 0.29), cracks=0.4),
        "knuckle": _bone("knuckle", tuple(c * 0.86 for c in BONE), fine=2.6),
        "horn": _horn("horn"),
        "leather": _hide("leather", (0.066, 0.031, 0.022)),
        "lapel": _hide("lapel", (0.215, 0.012, 0.010), rough=0.40),
        "lining": _hide("lining", (0.27, 0.012, 0.008), rough=0.62, grain=0.3),
        "thread": people.cloth("thread", (0.30, 0.155, 0.050), bumps=0.0, wear=0, grain=0),
        "suit": _pinstripe("suit", (0.036, 0.033, 0.040), (0.30, 0.225, 0.155)),
        "boots": surface.leather("boots", (0.020, 0.014, 0.013), rough=0.44, bumps=0.8, worn=0.75),
        "soot": surface.leather("soot", (0.026, 0.021, 0.020), rough=0.62, bumps=0.8, worn=0.7),
        "iron": surface.metal("iron", (0.135, 0.120, 0.118), rough=0.42, brushed=(3, 3, 3)),
        "steel": surface.metal("steel", (0.46, 0.44, 0.44), rough=0.28),
        "gold": surface.metal("gold", (0.78, 0.47, 0.11), rough=0.26),
        "parchment": people.cloth("parchment", (0.56, 0.41, 0.22), bumps=0.2, vary=0.6, grain=0.1),
        "wax": surface.plain("wax", (0.38, 0.008, 0.008), rough=0.25, grain=30, bumps=0.2),
        "flame": _flame("flame"),
        "coal": _coal("coal"),
        "ember": _ember("ember"),
        "crust": _crust("crust"),
    }
    head = people.Head(f, up=0.100)
    _skull(f, head)
    _horns(f, head)
    _fire(f, head)
    _chest(f, bones)
    _waist(f, bones)
    _coat(f, bones)
    for side in "LR":
        first = len(f.parts)
        clothes.trousers(f, side, "suit", wide=(0.096, 0.080, 0.064, 0.058, 0.056), tucked=True, folds=1.35)
        clothes.boot(f, side, "boots", "soot", "gold", buckles=2, heel=0.045, toe="point", stitch="thread", thick=0.024)
        for part in f.parts[first + 1:]:
            if len(part.data.polygons) > 2000:
                _instep(f, side, part)
            elif len(part.data.polygons) > 150:
                _fewer(part, 0.62)
        _sole(f, side)
        _hand(f, side)
        _shoulder(f, side)
        _forearm(f, side)
    guitars.give(f, _guitar, body="crust", fire="flame", metal="gold")
    for part in f.parts:
        kind, many = part.data.materials[0].name.split(".")[0], len(part.data.polygons)
        if kind == "crust":
            _fewer(part, 0.45)
        elif kind == "suit":
            _fewer(part, 0.72)
        elif many > 90 and kind in ("gold", "soot", "steel", "iron", "wax", "parchment") and "Guitar" not in part.vertex_groups and "Head_M" not in part.vertex_groups:
            _fewer(part, 0.68)
    # The head keeps what it has, and all the rest gives what is too much
    count = lambda part: sum(len(p.vertices) - 2 for p in part.data.polygons)
    much = {"leather": 0.35, "lapel": 0.4, "suit": 0.35, "coal": 1.3, "bone": 0.55, "knuckle": 0.25, "flame": 0.4, "boots": 0.35}
    rest = [(part, count(part), much.get(part.data.materials[0].name.split(".")[0], 1.0)) for part in f.parts if count(part) > 70 and "strip" not in part.data.uv_layers and part.data.materials[0].name.split(".")[0] not in ("eye", "ember", "thread", "lining", "horn") and not (("Guitar" in part.vertex_groups or "Head_M" in part.vertex_groups) and part.data.materials[0].name.startswith("gold"))]
    rest = [(part, many, how * (0.6 if "Head_M" in part.vertex_groups else 1.0)) for part, many, how in rest]
    keep, share = sum(map(count, f.parts)) - sum(many for _, many, _ in rest), 1.0
    while keep + sum(many * share ** how for _, many, how in rest) > 74_000:
        share -= 0.01
    for part, many, how in rest if share < 1 else ():
        _fewer(part, share ** how)
    print(f"RESULT {f.name}: the rest keeps {share:.2f}")
    return f


def _fewer(part, share):
    tool = part.modifiers.new("fewer", "DECIMATE")
    tool.ratio = share
    with bpy.context.temp_override(object=part, active_object=part, selected_objects=[part]):
        bpy.ops.object.modifier_apply(modifier=tool.name)


# What he is made of. "burn" on a part says how charred it is, how much it glimmers, and how much light of the fire falls on it.

def _burn(s):
    parts = s.node("ShaderNodeSeparateXYZ")
    s.link(s.node("ShaderNodeAttribute", attribute_name="burn").outputs["Vector"], parts.inputs[0])
    return parts.outputs


def set_burn(part, char=0.0, ember=0.0, lit=0.0):
    count = len(part.data.vertices)
    values = np.stack([np.broadcast_to(np.asarray(v, np.float32), count) for v in (char, ember, lit)], 1)
    part.data.attributes.new("burn", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", values.ravel())


def places(part):
    return np.array([v.co for v in part.data.vertices], np.float32)


def _less(s, x):
    return s.math("SUBTRACT", 1.0, x)


def _cracks(s, scale, wide, bend=0.35):
    """1 in the lines between the cells of a crust."""
    place = s.node("ShaderNodeTexCoord").outputs["Object"]
    off = s.node("ShaderNodeTexNoise")
    off.inputs["Scale"].default_value, off.inputs["Detail"].default_value = scale * 1.6, 3
    s.link(place, off.inputs["Vector"])
    push = s.node("ShaderNodeVectorMath", operation="SCALE")
    s.link(off.outputs["Color"], push.inputs[0])
    push.inputs[3].default_value = bend / scale
    moved = s.node("ShaderNodeVectorMath", operation="ADD")
    s.link(place, moved.inputs[0]), s.link(push.outputs[0], moved.inputs[1])
    cells = s.node("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE")
    cells.inputs["Scale"].default_value = scale
    s.link(moved.outputs[0], cells.inputs["Vector"])
    return _less(s, s.ramp(cells.outputs["Distance"], 0.0, wide))


def _bone(name, color, cracks=1.0, drawn_on=False, fine=1.0):
    """Old bone: stained, pitted, cracked, black where the fire licks it, and lit by it from within."""
    def build(s):
        char, ember, lit = _burn(s)
        s.tone = color
        tint = lambda *k: s.rgb(tuple(min(1.0, c * m) for c, m in zip(color, k)))
        base = s.mix(s.ramp(s.noise(24 * fine, 7, 0.68), 0.36, 0.62), tint(0.62, 0.50, 0.36), tint(1.12, 1.12, 1.10))
        base = s.mix(s.math("MULTIPLY", s.ramp(s.noise(11 * fine, 5, 0.6), 0.45, 0.61), 0.85), base, tint(0.36, 0.21, 0.11))
        base = s.mix(s.math("MULTIPLY", s.ramp(s.noise(75 * fine, 4, 0.7, (1, 1, 0.35)), 0.52, 0.68), 0.75), base, tint(0.36, 0.25, 0.16))
        base = s.mix(s.math("MULTIPLY", _less(s, s.ramp(s.corners(0.022), 0.45, 0.92)), 0.80), base, tint(0.22, 0.12, 0.06))
        pits = s.ramp(s.noise(210, 3, 0.7), 0.60, 0.72)
        base = s.mix(s.math("MULTIPLY", pits, 0.55), base, tint(0.22, 0.14, 0.09))
        lines = s.math("MULTIPLY", s.math("MULTIPLY", _cracks(s, 17.0 * fine, 0.022 * fine ** 0.7), s.ramp(s.noise(7 * fine, 2), 0.47, 0.60)), cracks)
        base = s.mix(s.math("MULTIPLY", lines, 0.85), base, tint(0.10, 0.06, 0.04))
        high = s.math("ADD", s.math("MULTIPLY", s.noise(60, 5, 0.65), 0.20), s.math("ADD", s.math("MULTIPLY", lines, -0.40), s.math("MULTIPLY", pits, -0.10)))
        glow = s.rgb((0.0, 0.0, 0.0))
        base = people.painted(s, base)
        if drawn_on:
            s.drawing, s.burning = drawn.Drawing(s), drawn.Drawing(s)
            base = s.drawing.over(s, base)
            high = s.math("ADD", high, s.drawing.height(s))
        black = s.ramp(s.math("ADD", char, s.math("MULTIPLY", s.math("SUBTRACT", s.noise(30, 6, 0.7), 0.5), 0.9)), 0.30, 0.78)
        base = s.mix(s.math("MULTIPLY", black, 0.93), base, s.rgb((0.022, 0.015, 0.012)))
        glow = s.mix(s.math("MULTIPLY", lit, s.ramp(s.noise(26, 4), 0.15, 0.60)), glow, s.rgb((0.21, 0.023, 0.001)))
        glow = s.mix(s.math("MULTIPLY", s.math("MULTIPLY", s.math("MAXIMUM", s.math("MULTIPLY", _cracks(s, 60.0, 0.10), s.ramp(s.noise(16, 3), 0.56, 0.70)), s.math("MULTIPLY", _cracks(s, 15.0, 0.050, 0.6), s.ramp(s.noise(12, 3), 0.36, 0.52))), black), ember), glow, s.rgb(FIRE[1]))
        if drawn_on:
            glow = s.burning.over(s, glow)
        s.finish(base, 0.0, s.math("ADD", s.math("MULTIPLY", s.noise(60, 4), 0.25), 0.42), height=high, kind="bone", glow=glow, lit=0.55, shaped=0.8)
    return surface.keep(name, build)


def _singed(s, base, rough_scale=20.0):
    """What the fire has done to cloth or leather: black at the edge, and a line that still glimmers. Gives its color and its light."""
    char, ember, lit = _burn(s)
    near = s.math("ADD", char, s.math("MULTIPLY", s.math("SUBTRACT", s.noise(rough_scale, 6, 0.65), 0.5), 0.85))
    black = s.math("MULTIPLY", s.ramp(near, 0.22, 0.62), s.math("GREATER_THAN", char, 0.01))
    base = s.mix(s.math("MULTIPLY", s.math("MULTIPLY", s.ramp(near, 0.05, 0.28), _less(s, s.ramp(near, 0.28, 0.5))), s.math("GREATER_THAN", char, 0.01)), base, s.rgb((0.11, 0.040, 0.016)))
    base = s.mix(black, base, s.rgb((0.009, 0.007, 0.007)))
    edge = s.math("MULTIPLY", s.math("MULTIPLY", s.ramp(near, 0.93, 1.05), _less(s, s.math("MULTIPLY", s.ramp(near, 1.12, 1.24), 0.75))), s.ramp(s.noise(34, 4, 0.7), 0.36, 0.56))
    spots = s.math("MULTIPLY", s.ramp(s.noise(120, 3, 0.7), 0.64, 0.74), s.ramp(near, 0.55, 0.80))
    much = s.math("MULTIPLY", s.math("MAXIMUM", edge, spots), ember)
    glow = s.mix(s.ramp(much, 0.35, 1.0), s.rgb((0.20, 0.016, 0.0)), s.rgb((0.52, 0.105, 0.004)))
    glow = s.mix(s.ramp(much, 0.05, 0.35), s.rgb((0.0, 0.0, 0.0)), glow)
    node = s.node("ShaderNodeVectorMath", operation="ADD")
    s.link(glow, node.inputs[0]), s.link(s.mix(lit, s.rgb((0.0, 0.0, 0.0)), s.rgb((0.20, 0.024, 0.001))), node.inputs[1])
    return base, node.outputs[0]


def _hide(name, color, rough=0.46, grain=1.0):
    """Heavy leather: grain, creases, scuffs that go pale, and singed edges."""
    def build(s):
        times = lambda k, plus=0.0: s.rgb(tuple(min(1.0, c * k + plus) for c in color))
        cells = s.node("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE")
        s.link(s.node("ShaderNodeTexCoord").outputs["Object"], cells.inputs["Vector"])
        cells.inputs["Scale"].default_value = 230
        fine = s.ramp(cells.outputs["Distance"], 0.0, 0.17)
        base = s.mix(s.ramp(s.noise(6, 5), 0.32, 0.68), times(0.50), times(1.05))
        crease = s.ramp(s.math("ABSOLUTE", s.math("SUBTRACT", s.noise(13, 4, 0.6, (1, 1, 1.5)), 0.5)), 0.0, 0.040)
        crease = s.math("MAXIMUM", crease, s.ramp(s.noise(8, 2), 0.42, 0.56))
        base = s.mix(s.math("MULTIPLY", _less(s, crease), 0.50), base, times(0.25))
        base = s.mix(s.math("MULTIPLY", _less(s, fine), 0.42 * grain), base, times(0.35))
        rubbed = s.math("MULTIPLY", s.ramp(s.noise(26, 6, 0.78, (1, 1, 0.35)), 0.54, 0.68), s.ramp(s.noise(5, 2), 0.40, 0.62))
        base = s.mix(s.math("MULTIPLY", rubbed, 0.60), base, times(2.3, 0.020))
        bent = s.node("ShaderNodeNewGeometry").outputs["Pointiness"]
        base = s.mix(s.math("MULTIPLY", s.math("MULTIPLY", s.ramp(bent, 0.51, 0.58), s.ramp(s.noise(22, 4), 0.32, 0.58)), 0.75), base, times(2.6, 0.024))
        base, glow = _singed(s, base)
        s.finish(base, 0.0, s.math("ADD", s.math("MULTIPLY", s.noise(38, 5, 0.75), 0.34), rough - 0.08), glow=glow,
                 height=s.math("ADD", s.math("MULTIPLY", fine, 0.075 * grain), s.math("MULTIPLY", crease, 0.11)), lit=0.5)
    return surface.keep(name, build)


def _pinstripe(name, color, stripe):
    """The cloth of a manager, that has been through some things. The stripes know their way from "leg"."""
    def build(s):
        way = s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeAttribute", attribute_name="leg").outputs["Vector"], way.inputs[0])
        around = s.math("MULTIPLY", s.math("MULTIPLY", s.math("ARCTAN2", way.outputs[0], way.outputs[1]), 26 / 2 / math.pi), way.outputs[2])
        off = s.math("ABSOLUTE", s.math("SUBTRACT", around, s.math("ROUND", around)))
        line = s.math("MULTIPLY", s.math("MULTIPLY", _less(s, s.ramp(off, 0.050, 0.085)), s.math("GREATER_THAN", way.outputs[2], 0.5)), s.ramp(s.noise(45, 4, 0.7), 0.30, 0.50))
        times = lambda k: s.rgb(tuple(c * k for c in color))
        base = s.mix(s.ramp(s.noise(7, 5), 0.32, 0.68), times(0.55), times(1.1))
        weave = s.noise(240, 2, 0.5, (1, 1, 0.35))
        base = s.mix(s.math("MULTIPLY", s.ramp(weave, 0.42, 0.62), 0.45), base, times(2.0))
        base = s.mix(s.math("MULTIPLY", line, 0.75), base, s.rgb(stripe))
        base = s.mix(s.math("MULTIPLY", s.ramp(s.noise(10, 6, 0.7), 0.54, 0.70), 0.65), base, s.rgb((0.020, 0.014, 0.012)))
        base, glow = _singed(s, base, 26.0)
        s.finish(base, 0.0, 0.82, glow=glow, height=s.math("ADD", s.math("MULTIPLY", weave, 0.16), s.math("MULTIPLY", line, 0.05)), lit=0.5)
    return surface.keep(name, build)


RINGS, CLOSER = 15, 0.62  # how many ridges a horn has, and how much closer they are at its base


def _horn(name):
    """Dull horn that grew ring by ring, with lines along it, and worn pale at the tip. "grown" says where on a horn it is."""
    def build(s):
        grown = s.node("ShaderNodeAttribute", attribute_name="grown").outputs["Vector"]
        place = s.node("ShaderNodeSeparateXYZ")
        s.link(grown, place.inputs[0])
        far = place.outputs[2]
        ringed = s.math("GREATER_THAN", s.math("ADD", s.math("ABSOLUTE", place.outputs[0]), s.math("ABSOLUTE", place.outputs[1])), 0.3)
        phase = s.math("ADD", s.math("MULTIPLY", s.math("POWER", far, CLOSER), RINGS), s.math("MULTIPLY", s.math("SUBTRACT", s.noise(22, 3), 0.5), 0.5))
        ring = s.math("FRACT", phase)
        groove = s.math("MULTIPLY", s.math("MAXIMUM", s.ramp(ring, 0.70, 0.97), _less(s, s.ramp(ring, 0.0, 0.07))), ringed)
        ridge = s.math("MULTIPLY", s.math("MULTIPLY", s.ramp(ring, 0.05, 0.14), _less(s, s.ramp(ring, 0.16, 0.50))), ringed)
        stretch = s.node("ShaderNodeVectorMath", operation="MULTIPLY")
        s.link(grown, stretch.inputs[0])
        stretch.inputs[1].default_value = (9.0, 9.0, 5.0)
        along = s.node("ShaderNodeTexNoise")
        along.inputs["Scale"].default_value, along.inputs["Detail"].default_value, along.inputs["Roughness"].default_value = 1.6, 4, 0.65
        s.link(stretch.outputs[0], along.inputs["Vector"])
        lines = s.math("MULTIPLY", s.ramp(along.outputs[0], 0.50, 0.66), ringed)
        fine = s.noise(60, 6, 0.7)
        base = s.mix(s.ramp(fine, 0.32, 0.68), s.rgb((0.020, 0.014, 0.012)), s.rgb((0.056, 0.036, 0.026)))
        worn = s.math("MULTIPLY", s.ramp(s.math("ADD", far, s.math("MULTIPLY", s.math("SUBTRACT", fine, 0.5), 0.35)), 0.62, 0.98), ringed)
        base = s.mix(s.math("MULTIPLY", worn, 0.85), base, s.rgb((0.27, 0.185, 0.110)))
        base = s.mix(s.math("MULTIPLY", s.math("MULTIPLY", ridge, s.ramp(fine, 0.30, 0.60)), 0.55), base, s.rgb((0.21, 0.145, 0.092)))
        base = s.mix(s.math("MULTIPLY", lines, 0.55), base, s.rgb((0.012, 0.008, 0.007)))
        base = s.mix(s.math("MULTIPLY", groove, 0.85), base, s.rgb((0.006, 0.004, 0.004)))
        _, _, lit = _burn(s)
        high = s.math("SUBTRACT", s.math("MULTIPLY", ridge, 0.35), s.math("ADD", s.math("MULTIPLY", groove, 0.55), s.math("MULTIPLY", lines, 0.22)))
        s.finish(base, 0.0, s.math("ADD", s.math("MULTIPLY", fine, 0.22), 0.52), height=high, kind="horn", lit=0.4, glow=s.mix(lit, s.rgb((0.0, 0.0, 0.0)), s.rgb((0.12, 0.011, 0.0))))
    return surface.keep(name, build)


def _heat(s, x, colors=FIRE):
    """From the heart of a fire at 0 to its tips at 1. (Blender keeps the name "heat" for smoke, so on the parts it is "fiery".)"""
    color = s.mix(s.ramp(x, 0.02, 0.30), s.rgb(colors[0]), s.rgb(colors[1]))
    color = s.mix(s.ramp(x, 0.28, 0.64), color, s.rgb(colors[2]))
    return s.mix(s.ramp(x, 0.62, 1.0), color, s.rgb(colors[3]))


def _flame(name):
    """Fire with depth: what lies deep between two tongues is hotter than what stands out, and every tongue cools to its tip."""
    def build(s):
        heat = s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeAttribute", attribute_name="fiery").outputs["Vector"], heat.inputs[0])
        bent = s.node("ShaderNodeNewGeometry").outputs["Pointiness"]
        flow = s.noise(34, 4, 0.55, (1, 1, 0.22))
        x = s.math("ADD", heat.outputs[0], s.math("MULTIPLY", s.math("SUBTRACT", flow, 0.5), 0.62))
        x = s.math("SUBTRACT", x, s.math("MULTIPLY", s.ramp(_less(s, bent), 0.50, 0.58), 0.30))
        x = s.math("ADD", x, s.math("MULTIPLY", s.ramp(bent, 0.52, 0.62), 0.14))
        s.finish(_heat(s, x, ((0.62, 0.30, 0.055), (0.50, 0.125, 0.012), (0.32, 0.032, 0.004), (0.12, 0.008, 0.003))), 0.0, 0.7, glow=_heat(s, x), kind="flame", lit=0, shaped=0.3)
    return surface.keep(name, build)


def _coal(name):
    """Black crust, and what is below it shines through its cracks."""
    def build(s):
        heat = s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeAttribute", attribute_name="fiery").outputs["Vector"], heat.inputs[0])
        lines = s.math("MAXIMUM", _cracks(s, 26.0, 0.16, 0.5), s.math("MULTIPLY", _cracks(s, 60.0, 0.14, 0.5), 0.7))
        lines = s.math("ADD", lines, s.math("MULTIPLY", heat.outputs[0], s.ramp(s.noise(24, 4), 0.25, 0.60)))
        glow = _heat(s, _less(s, s.ramp(lines, 0.10, 1.15)))
        glow = s.mix(s.ramp(lines, 0.0, 0.30), s.rgb((0.030, 0.001, 0.0)), glow)
        s.finish(s.mix(s.ramp(lines, 0.05, 0.7), s.rgb((0.018, 0.013, 0.012)), s.rgb((0.50, 0.075, 0.008))), 0.0, 0.8, glow=glow, kind="coal", height=s.math("MULTIPLY", lines, -0.6), lit=0.3, shaped=0.4)
    return surface.keep(name, build)


def _ember(name):
    """An eye that is no eye: a piece of glowing coal, white hot in the middle."""
    def build(s):
        place = s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeAttribute", attribute_name="fiery").outputs["Vector"], place.inputs[0])
        far = s.math("ADD", place.outputs[0], s.math("MULTIPLY", s.math("SUBTRACT", s.noise(130, 4, 0.7), 0.5), 0.50))
        s.finish(_heat(s, s.ramp(far, 0.20, 1.05), ((1.0, 0.60, 0.16), (0.90, 0.24, 0.02), (0.42, 0.04, 0.004), (0.06, 0.004, 0.002))), 0.0, 0.6, glow=_heat(s, s.ramp(far, 0.05, 0.95), ((1.0, 0.66, 0.110), (0.85, 0.210, 0.004), (0.40, 0.030, 0.0), (0.060, 0.001, 0.0))), kind="ember", lit=0, shaped=0)
    return surface.keep(name, build)


def _crust(name):
    """The body of his guitar: burnt black, and not cold yet."""
    def build(s):
        lines = s.math("MULTIPLY", _cracks(s, 15.0, 0.075, 0.6), s.ramp(s.noise(9, 3), 0.40, 0.56))
        fine = s.noise(70, 5, 0.65)
        base = s.mix(s.ramp(fine, 0.35, 0.65), s.rgb((0.008, 0.007, 0.007)), s.rgb((0.026, 0.021, 0.020)))
        base = s.mix(s.math("MULTIPLY", s.edges(0.004), 0.6), base, s.rgb((0.17, 0.13, 0.11)))
        glow = s.mix(s.ramp(lines, 0.15, 0.55), s.rgb((0.0, 0.0, 0.0)), s.mix(s.ramp(lines, 0.55, 0.95), s.rgb((0.20, 0.016, 0.0)), s.rgb((0.58, 0.130, 0.005))))
        s.finish(s.mix(s.ramp(lines, 0.2, 0.8), base, s.rgb((0.55, 0.09, 0.008))), 0.0, s.math("ADD", s.math("MULTIPLY", fine, 0.3), 0.30), glow=glow, height=s.math("SUBTRACT", s.math("MULTIPLY", fine, 0.25), s.math("MULTIPLY", lines, 0.6)), kind="crust")
    return surface.keep(name, build)


# The head

def _arc(i, wide, deep, middle=-46.0, step=0.222):
    a = i * step
    return math.sin(a) * wide, middle - math.cos(a) * deep, a


def _skull(f, head):
    middle, both = head.middle, (-1, 1)
    grin = lambda a: 3.4 * a * a
    c = sculpt.Clay((-112, -128, -92), (112, 128, 126), voxel=1.35)
    c.ball((0, 20, 38), (71, 91, 73))
    c.ball((0, -26, 44), (56, 58, 46), k=18)
    c.ball((0, 8, -2), (52, 74, 40), k=16)
    for s in both:
        c.ball((s * 27, -66, 58), (20, 14, 15), k=16)  # the two bumps of a forehead
        c.ball((s * 60, 34, 34), (17, 40, 30), k=16)
    for s in both:
        c.ball((s * 89, -36, 16), (30, 38, 40), k=12, carve=True)  # the temples
    c.path([(0, -52, -20), (0, -58, -46)], [30, 27], k=10)  # the upper jaw
    c.path([(x, y + 7, -52 + grin(a)) for x, y, a in (_arc(i, 35, 39) for i in np.linspace(-6.4, 6.4, 19))], 8.5, k=6)
    for s in both:
        c.path([(s * 4, -82, 17), (s * 26, -88, 25), (s * 50, -72, 33), (s * 60, -54, 26)], [8.5, 10.5, 9.0, 6.5], k=5)  # angry brows
        c.path([(s * 59, -56, 28), (s * 58, -60, 8), (s * 49, -68, -14)], [6.5, 6.0, 8.5], k=5)  # beside the eyes
        c.path([(s * 24, -74, -20), (s * 40, -70, -19), (s * 54, -60, -16)], [8.5, 11.0, 9.0], k=7)  # the cheeks
        c.path([(s * 52, -60, -17), (s * 65, -40, -16), (s * 71, -14, -12), (s * 69, 8, -7), (s * 60, 16, -4)], [8.0, 6.2, 5.4, 6.0, 7.5], k=4)  # an arch from there to the ear
        c.path([(s * 60, 18, -8), (s * 56, 24, -30)], [9.0, 6.0], k=6)
        c.path([(s * 34, -66, -26), (s * 32, -62, -44)], [7.0, 6.0], k=8)
    c.path([(0, -82, 19), (0, -91, 7), (0, -98, -6)], [7.0, 6.0, 4.6], k=6)
    c.path([(0, -78, -36), (0, -87, -42)], [5.0, 3.6], k=5)

    def socket(s):
        def make(x, y, z):
            u, v = s * x - 30.5, z - 3.5
            v = v - 0.34 * u
            deep = np.clip((y + 88) / 44, 0, 1)
            less = 1 - 0.42 * deep ** 1.5
            shape = (np.abs(u / (20.5 * less)) ** 2.7 + np.abs(v / (15.5 * less)) ** 2.7) ** (1 / 2.7)
            return np.maximum(np.maximum((shape - 1) * 14, v - 11.0), y + 42)
        return make
    for s in both:
        c.cut_field((s * 30.5 - 34, -125, -34), (s * 30.5 + 34, -30, 42), socket(s), k=3.5)
        c.ball((s * 7.2, -90, -25), (6.6, 26, 9.5), k=2.0, carve=True, turn=Matrix.Rotation(-s * 0.30, 3, "Y"))
        c.ball((s * 3.6, -94, -13), (4.2, 24, 9.0), k=2.0, carve=True)
        c.ball((s * 47, -52, -42), (15, 24, 17), k=8, carve=True)  # hollow below the cheeks
        c.ball((s * 24, -86, -33), (2.6, 8, 2.6), k=2, carve=True)
    for i in np.arange(-6.5, 7):  # the roots of the teeth show in the bone
        x, y, a = _arc(i, 35, 39)
        c.path([(x * 0.97, y + 1.0, -58 + grin(a)), (x * 0.90, y + 3.5, -44 + grin(a))], [4.0, 2.2], k=2.5)
    jag = lambda points, seed: [(x + 2.6 * math.sin(i * 2.4 + seed), z + 1.6 * math.sin(i * 1.7 + seed * 2)) for i, (x, z) in enumerate(points)]
    splits = [jag([(16 + 1.5 * i, 104 - 6.4 * i) for i in range(11)], 1.0), jag([(24, 66), (15, 60), (9, 53), (2, 49)], 2.0), jag([(-46 + 2.0 * i, 84 - 5.5 * i) for i in range(6)], 3.0), jag([(-40, -6 - 1.5), (-44, -14), (-38, -22), (-41, -30)], 0.5)]
    for split in splits[:1] + splits[2:3]:
        c.groove(split, 1.5, k=1.2, deep=0.30)
    # Every plane of it a little uneven, as with everything that has been buried
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    c.far += 0.9 * clothes.wander(x, y, z, 15.0) * np.clip((np.abs(x) + np.abs(z)) / 40, 0, 1)
    skull = f.add(c.mesh(middle, 7200), "skull", "Head_M", sharp=100)
    head.surface = sculpt.tree(skull)
    head.skull = skull

    p = (places(skull) - np.array(tuple(middle), np.float32)) * 1000
    x, y, z = p.T
    side = np.abs(x)
    spot = lambda sx, sy, sz, size: np.exp(-((side - sx) ** 2 + (y - sy) ** 2 + (z - sz) ** 2) / (2 * size * size))
    in_socket = sculpt.soft(y, -76, -56) * (side > 9) * (side < 53) * (z > -16) * (z < 24) * (y < -36)
    in_nose = sculpt.soft(y, -84, -72) * (side < 16) * (z > -38) * (z < 2) * (y < -40)
    under = sculpt.soft(-z, 48, 60) * (side < 40) * sculpt.soft(y, -78, -66)
    hair = sculpt.soft(z + 0.42 * (y + 20) + 3 * np.sin(x * 0.21) + 3 * np.sin(x * 0.09 + 1), 78, 108)
    char = np.maximum.reduce([1.0 * in_socket, 0.80 * in_nose, 1.0 * hair, 0.55 * spot(62, 14, -10, 12)])
    lit = np.maximum.reduce([0.38 * in_socket * sculpt.soft(y, -58, -44), 0.7 * under, 0.40 * sculpt.soft(z + 0.42 * (y + 20), 66, 92) * (1 - hair), 0.8 * in_nose * sculpt.soft(y, -76, -60)])
    set_burn(skull, char, np.maximum(0.9 * hair, 0.12 * in_socket), lit)
    look = surface.SURFACES["eye"]
    look.drawing.lies_on(skull, p)
    _draw(look.drawing.sheets["front"], look.burning.sheets["front"], splits)

    # The lower jaw, with its hinges below the arches
    j = sculpt.Clay((-92, -122, -150), (92, 40, 4), voxel=1.35)
    for s in both:
        j.ball((s * 61, 8, -20), (9, 8, 7), k=3)
        j.path([(s * 61, 7, -24), (s * 60, 3, -56), (s * 56, -4, -90)], [6.5, 8.0, 10.0], k=8)
        j.path([(s * 59, -20, -26), (s * 59, -14, -44), (s * 57, -14, -72)], [3.6, 6.5, 9.5], k=8)
        j.path([(s * 59, -8, -38), (s * 58.5, -5, -70)], [5.0, 8.0], k=8)
        j.path([(s * 58, 0, -92), (s * 47, -34, -106), (s * 30, -66, -116), (s * 13, -84, -121)], [11.0, 10.5, 11.0, 11.5], k=9)
        j.ball((s * 13, -91, -124), (10, 8, 9), k=9)
        j.ball((s * 70, -8, -62), (7.0, 13, 18), k=6, carve=True)
        j.ball((s * 27, -91, -110), (2.4, 9, 2.4), k=2, carve=True)
    j.path([(-13, -86, -120), (13, -86, -120)], 11.0, k=8)
    drop = lambda a: -103 + 2.6 * a * a
    j.path([(x, y + 7, drop(a)) for x, y, a in (_arc(i, 33, 37) for i in np.linspace(-6.0, 6.0, 19))], 7.5, k=7)
    for i in np.arange(-5.5, 6):
        x_, y_, a = _arc(i, 33, 37)
        j.path([(x_ * 0.98, y_ + 1.0, drop(a) + 4), (x_ * 0.96, y_ + 3.0, drop(a) - 9)], [3.8, 2.2], k=2.5)
    x, y, z = j.axes[0][:, None, None], j.axes[1][None, :, None], j.axes[2][None, None, :]
    j.far += 0.8 * clothes.wander(x, y, z, 14.0)
    jaw = f.add(j.mesh(middle, 2900), "skull", "Head_M", sharp=100)
    p = (places(jaw) - np.array(tuple(middle), np.float32)) * 1000
    x, y, z = p.T
    ways = np.array([v.normal for v in jaw.data.vertices], np.float32)
    inward = np.clip(ways[:, 1] * 0.7 + ways[:, 2] * 0.6 - ways[:, 0] * np.sign(x) * 0.8, 0, 1)
    set_burn(jaw, 0.62 * np.exp(-((np.hypot(y - 6, z + 22)) / 22) ** 2) + 0.35 * sculpt.soft(-z, 118, 134), 0.3, 0.75 * inward * sculpt.soft(z, -122, -96) * (np.abs(x) < 60))
    look.drawing.lies_on(jaw, p)
    for part in (skull, jaw):
        sculpt.Paint(len(part.data.vertices)).put_on(part)

    # Teeth, each with its own root, and not one like the other
    dice = random.Random(5)
    for upper in (True, False):
        wide, deep, count = (35, 39, 7) if upper else (33, 37, 6)
        for i in np.arange(0.5 - count, count):
            x, y, a = _arc(i, wide, deep)
            k = int(abs(i))
            out = V(math.sin(a), -math.cos(a), 0)
            root = (-52 + grin(a)) if upper else drop(a)
            fang = k == 2
            long = (27, 25, 35, 24, 22, 20, 18)[k] if upper else (24, 23, 28, 22, 20, 18)[k]
            long += dice.uniform(-1.6, 1.0)
            size = ((4.6, 4.2, 4.6, 4.3, 5.0, 5.0, 4.6)[k] if upper else (3.5, 3.7, 4.3, 4.2, 4.8, 4.8)[k]) * 0.97
            if (upper, i) in ((True, 3.5), (False, -1.5)):
                long *= 0.72  # broken off
            down = -1 if upper else 1
            lean = V(dice.uniform(-0.05, 0.05), 0, 0)
            way = (V(0, 0, down) + lean + out * 0.10).normalized()
            start = V(x, y - 0.5, root)
            shape = ((0.0, 0.55, 0.50), (0.30, 0.74, 0.70), (0.42, 0.86, 0.95), (0.60, 1.0, 1.0), (0.80, 0.90 if not fang else 0.66, 0.78 if not fang else 0.60), (0.95, 0.78 if not fang else 0.26, 0.42 if not fang else 0.26), (1.0, 0.62 if not fang else 0.06, 0.22 if not fang else 0.06))
            curve = lambda t: out * 1.6 * math.sin(math.pi * t) - (out * 2.4 * t * t if fang else V(0, 0, 0))
            tooth = f.tube([middle + (start + way * long * t + curve(t)) / 1000 for t, _, _ in shape], [(size * w / 1000, size * 0.84 * d / 1000) for _, w, d in shape], "teeth", "Head_M", sides=8, up=out)
            t = np.abs(places(tooth)[:, 2] - (middle.z + root / 1000)) / (long / 1000)
            paint = sculpt.Paint(len(t))
            paint.add((0.16, 0.085, 0.035), 0.85 * (1 - sculpt.soft(t, 0.28, 0.60)))
            paint.add((0.20, 0.12, 0.06), dice.uniform(0.0, 0.5))
            paint.put_on(tooth)

    # What burns behind it
    for s in both:
        turn = Matrix.Rotation(-s * 0.42, 4, "Y")
        at = V(s * 28.5, -63, 2.0)
        coal = f.ball(middle + at / 1000, (0.0112, 0.0080, 0.0062), "ember", "Head_M", turn=turn, detail=(16, 10))
        off = (places(coal) - np.array(tuple(middle + at / 1000), np.float32)) * 1000
        flat = np.hypot(off[:, 0] / 11.2, off[:, 2] / 8.0)
        coal.data.attributes.new("fiery", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.stack([flat, flat * 0, flat * 0], 1).ravel())
    throat = sculpt.Clay((-60, -76, -118), (60, 40, -20), voxel=2.0)
    throat.ball((0, -20, -80), (44, 34, 22))
    ways_ = [[(x_, y_, -84), (x_ * 1.05 + 3 * math.sin(x_), y_ - 2, -66), (x_ * 0.95, y_ + 2, -48 + h)] for x_, y_, h in ((-30, -40, 3), (-17, -53, 9), (-4, -57, 2), (10, -56, 10), (24, -47, 5), (36, -38, 8), (-38, -30, 7), (42, -20, 14), (-43, -14, 13), (40, -2, 9), (-40, 2, 10))]
    for way in ways_:
        throat.path(sculpt.rounded(way), [10, 8, 5, 1.4], k=3)
    part = f.add(throat.mesh(middle, 1000), "flame", "Head_M", sharp=100)
    p = (places(part) - np.array(tuple(middle), np.float32)) * 1000
    _set_heat(part, np.clip((p[:, 2] + 88) / 46, 0, 1) * 0.75 + 0.25 * sculpt.soft(np.abs(p[:, 0]), 14, 40))


def _set_heat(part, heat):
    heat = np.asarray(heat, np.float32)
    part.data.attributes.new("fiery", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.stack([heat, heat * 0, heat * 0], 1).ravel())


def _draw(sheet, fire, splits):
    """Cracks, stains and shadows on the front of the skull, and the fire that shows through the largest cracks."""
    dark, stain, pale = (0.035, 0.020, 0.012), (0.17, 0.085, 0.032), (0.80, 0.68, 0.48)
    odd = np.random.default_rng(4)
    for i in range(46):
        sheet.spot(odd.uniform(-66, 66), odd.uniform(-120, 92), odd.uniform(4, 13), (stain, pale, stain)[i % 3], odd.uniform(0.10, 0.34), seed=i)
    for s in (-1, 1):
        sheet.line([(s * 62, 60), (s * 60, 36), (s * 66, 10)], 9, stain, 0.50)  # the edge of the temple
        sheet.line([(s * 22, -31), (s * 36, -33), (s * 50, -28), (s * 62, -22)], 9, dark, 0.75)
        sheet.line([(s * 8, 14), (s * 26, 21), (s * 52, 30)], 5, dark, 0.60)  # below the brows
        sheet.line([(s * 20, 62), (s * 40, 55), (s * 54, 44)], 11, stain, 0.45)  # below the cheek
        sheet.line([(s * 30, -11), (s * 44, -11), (s * 56, -9)], 4, pale, 0.45)
        sheet.line([(s * 6, 28), (s * 24, 36), (s * 46, 43)], 5, pale, 0.40)
        sheet.line([(s * 5, 14), (s * 8, 24), (s * 6, 36)], 3.0, dark, 0.60, 0.05)  # a frown, in bone
        sheet.line([(s * 11, -4), (s * 16, -20), (s * 21, -33)], 1.6, dark, 0.55, 0.05)
        sheet.line([(s * 16, -112), (s * 22, -126)], 6, stain, 0.45)
        for k in range(3):  # hair cracks out of the corners
            a = 0.3 + 0.5 * k
            start = (s * (50 + 2 * k), 16 - 9 * k)
            sheet.line([start, (start[0] + s * 5 * math.cos(a), start[1] + 6 - 4 * k), (start[0] + s * 9, start[1] + 6 - 6 * k)], 1.1, dark, 0.7, 0.04)
    sheet.line([(0, 10), (1, 24), (-1, 40), (1, 58)], 1.2, dark, 0.45, 0.03)
    sheet.line([(1, -104), (-1, -114), (1, -126)], 1.8, dark, 0.65, 0.06)
    for i, split in enumerate(splits):
        sheet.line(split, 7.0, stain, 0.55, ends=0.2)
        sheet.line(split, 3.4 if i in (0, 2) else 1.8, dark, 1.0, 0.16, ends=0.2)
        for k in range(2, len(split) - 1, 3):  # side branches
            (x, z), side = split[k], 1 if k % 2 else -1
            sheet.line([(x, z), (x + side * 7, z - 4), (x + side * 11, z - 12)], 1.3, dark, 0.85, 0.06)
    fire.line(splits[0], 2.3, (0.50, 0.095, 0.003), 1.0, ends=0.25)
    fire.line(splits[2], 1.8, (0.38, 0.050, 0.001), 1.0, ends=0.3)
    sheet_done = surface.SURFACES["eye"]
    sheet_done.drawing.done(), sheet_done.burning.done()


def _horns(f, head):
    way = ((0.044, -0.034, 0.066), (0.082, -0.046, 0.094), (0.130, -0.040, 0.108), (0.176, -0.008, 0.128), (0.198, 0.026, 0.176), (0.188, 0.034, 0.236), (0.156, 0.012, 0.286), (0.128, -0.016, 0.312))
    for s in (-1, 1):
        points, size = [head.at(s * x, y, z) for x, y, z in way], [(r, r) for r in (0.030, 0.029, 0.0265, 0.0235, 0.0195, 0.0145, 0.0085, 0.0020)]
        for _ in range(3):
            points, size = rounder(points, size)
        count = len(points)
        rows = [(k // 3 + (0.02, 0.36, 0.86)[k % 3]) / RINGS for k in range(3 * RINGS)] + [1.0]
        path, radii = [], []
        for k, u in enumerate(rows):
            t = u ** (1 / CLOSER) * (count - 1)
            i = min(int(t), count - 2)
            path.append(points[i].lerp(points[i + 1], t - i))
            r = size[i][0] + (size[i + 1][0] - size[i][0]) * (t - i)
            grow = 1 + (0.085, 0.035, -0.055)[k % 3] * min(1, (1 - t / (count - 1)) * 4)  # one ring over the other
            radii.append((r * grow, r * grow * 0.92))
        horn = f.tube(path, radii, "horn", "Head_M", sides=13)
        p = places(horn)
        at = np.array([tuple(q) for q in path], np.float32)
        nearest = np.linalg.norm(p[:, None] - at[None], axis=2).argmin(1)
        grown = np.zeros((len(p), 3), np.float32)
        for k, i in enumerate(nearest):
            on = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
            one = V(0, 1, 0).cross(on).normalized()
            off = (Vector(p[k]) - path[i]).normalized() if i < len(path) - 1 else one
            grown[k] = off.dot(one), off.dot(on.cross(one)), (rows[i]) ** (1 / CLOSER)
        horn.data.attributes.new("grown", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", grown.ravel())
        near = np.linalg.norm(p - np.array(tuple(points[0]), np.float32), axis=1)
        set_burn(horn, 0, 0, 0.8 * (1 - sculpt.soft(near, 0.02, 0.085)) * (np.sign(p[:, 0]) * s > 0))
        base = sculpt.Clay((-60, -60, -60), (60, 60, 60), voxel=2.0)  # the bone has grown around it
        a = (points[4] - points[0]).normalized()
        turn = a.to_track_quat("Z", "Y").to_matrix()
        ring = [turn @ V(math.cos(q) * 31, math.sin(q) * 29, 7 + 3 * math.sin(3 * q)) for q in [2 * math.pi * k / 24 for k in range(25)]]
        base.path([tuple(q) for q in ring], [7.0 + 1.6 * math.sin(k * 2.1) for k in range(25)])
        rim = f.add(base.mesh(points[0], 420), "bone", "Head_M", sharp=100)
        set_burn(rim, 0.62, 0.5, 0.25)
        if s > 0:  # a souvenir
            i = round((count - 1) * 0.42)
            r = size[i][0] * 1.10
            f.lathe(points[i], points[i + 1] - points[i - 1], [(-0.0085, r * 0.8), (-0.0085, r + 0.002), (-0.006, r + 0.0042), (0.006, r + 0.0038), (0.0085, r + 0.0015), (0.0085, r * 0.8)], "gold", "Head_M", sides=20, closed=False)


def _fire(f, head):
    """His hair: tongues that grow out of one bed of fire, long ones behind short ones, and loose licks around them."""
    dice = random.Random(11)
    c = sculpt.Clay((-128, -92, -30), (128, 215, 372), voxel=2.1)
    ways, veins = [], []
    bone = (places(head.skull) - np.array(tuple(head.middle), np.float32)) * 1000
    crown = V(0, 0.50, 0.87)
    for i in range(46):
        t = (i + 0.5) / 46
        polar = math.acos(1 - t * 1.22)  # from the crown down
        around = i * 2.39996
        n = V(math.sin(polar) * math.sin(around), math.sin(polar) * math.cos(around), math.cos(polar))
        if n.y < -0.42 or (n.y < 0.15 and n.z < 0.42):
            continue  # his forehead and his temples
        root = V(n.x * 66, 20 + n.y * 84, 38 + n.z * 68)
        front = max(0.0, 0.45 - n.y)
        long = dice.uniform(120, 190) * (1.25 if n.z > 0.75 and n.y > -0.2 else 0.80) * (1 - 0.55 * front)
        lean = (n * 0.55 + V(n.x * 0.1, 0.42, 1.05)).normalized()
        across = lean.cross(V(0, 1, 0.2)).normalized()
        phase, sway = dice.uniform(0, 6.28), long * dice.uniform(0.09, 0.15)
        way = [root + lean * long * u + (across * math.sin(phase + u * 5.0) + V(0, 1, 0) * math.cos(phase * 1.7 + u * 4.0)) * sway * u ** 0.8 for u in np.linspace(0, 1, 9)]
        big = dice.uniform(0.85, 1.2) * (0.7 + 0.3 * long / 140)
        edge = polar > 1.30 or n.y < 0.05
        if edge:  # at the edge of the fire its roots creep over the bone, and end in points
            down = -(crown - n * n.dot(crown)).normalized()
            for k in range(2 if n.y > 0.05 else 1):
                turn, reach, vein = dice.uniform(-0.75, 0.75), dice.uniform(0.30, 0.75) if n.y > 0.05 else dice.uniform(0.12, 0.26), []
                aside = n.cross(down) * turn
                for u in np.linspace(0, 1, 7):
                    q = (n + (down + aside + n.cross(down) * 0.22 * math.sin(u * 6 + phase + k)) * reach * u).normalized()
                    q = np.array((q.x * 71, 20 + q.y * 91, 38 + q.z * 73), np.float32)
                    vein.append(tuple(float(x) for x in bone[np.linalg.norm(bone - q, axis=1).argmin()]))
                veins.append((vein, [10.0, 8.6, 7.0, 5.4, 4.2, 3.2, 2.2], 150))
                c.path(veins[-1][0], veins[-1][1], k=3.0)
        ways.append(([tuple(p) for p in way], [(8 if edge else 15) * big, 16.5 * big, 15.5 * big, 13 * big, 10.5 * big, 7.8 * big, 5.2 * big, 3.0 * big, 1.1], long))
        c.path(ways[-1][0], ways[-1][1], k=5.0)
    c.ball((0, 24, 44), (62, 82, 66), k=10)
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    part = f.add(c.mesh(head.middle, 5600, smooth=0), "flame", "Head_M", sharp=100)
    p = (places(part) - np.array(tuple(head.middle), np.float32)) * 1000
    _set_heat(part, np.where(_reach(p, veins) < _reach(p, ways), 0.10 + 0.85 * _along(p, veins), _along(p, ways)))
    inside = head.surface
    # Around it the bone is scorched, and glows in its cracks
    tree = sculpt.tree(part)
    far = np.array([tree.find_nearest(v.co)[3] for v in head.skull.data.vertices], np.float32) * 1000
    burn = np.zeros(len(far) * 3, np.float32)
    head.skull.data.attributes["burn"].data.foreach_get("vector", burn)
    burn = burn.reshape(-1, 3)
    uneven = 9 * np.sin(bone[:, 0] * 0.13 + 2 * np.sin(bone[:, 2] * 0.09)) + 5 * np.sin(bone[:, 1] * 0.21)
    near = 1 - sculpt.soft(far + uneven, 6, 44)
    burn[:, 0], burn[:, 1] = np.maximum(burn[:, 0], near), np.maximum(burn[:, 1], 1 - sculpt.soft(far + uneven, 10, 36))
    burn[:, 2] = np.maximum(burn[:, 2], 0.55 * (1 - sculpt.soft(far, 0, 9)))
    head.skull.data.attributes["burn"].data.foreach_set("vector", burn.ravel())
    # What lies inside the other one is never seen
    _without(head.skull, tree, 0.004)
    _without(part, inside, 0.004)
    for i in range(24):  # licks that break away from it
        way, _, long = ways[dice.randrange(len(ways))]
        k = dice.randrange(1, 4)
        start = V(*way[k])
        out = V(start.x * 0.9, (start.y - 40) * 0.6, 25).normalized()
        start += out * 9
        lean = (out * dice.uniform(0.25, 0.65) + V(0, 0.25, 1.0)).normalized()
        side = lean.cross(out).normalized() * dice.choice((-1, 1))
        long = dice.uniform(42, 82)
        points = [(head.middle + (start + lean * long * u + side * long * 0.17 * math.sin(u * 4.4) + out * long * 0.10 * math.sin(u * 3.0)) / 1000, (out + side * 0.4).normalized()) for u in np.linspace(0, 1, 6)]
        lick = hairs.lock(f, points, dice.uniform(0.0075, 0.0115), dice.uniform(0.0050, 0.0075), "flame", "Head_M", seed=i, around=7, rows=8, taper=(0.55, 1.0, 0.0), ridges=1, twist=dice.uniform(-1.2, 1.2))
        a, b = np.array(tuple(points[0][0]), np.float32), np.array(tuple(points[-1][0]), np.float32)
        t = np.clip((places(lick) - a) @ (b - a) / float((b - a) @ (b - a)), 0, 1)
        _set_heat(lick, 0.25 + 0.75 * t)


# The body

def _chest(f, bones):
    chest, neck, head = bones["Chest_M"], bones["Neck_M"], bones["Head_M"]
    top = neck.z * 1000
    # The spine, from below the ribs up into the skull
    way = [bones[n] + V(0, y, 0) for n, y in (("Spine3_M", 0.046), ("Chest_M", 0.050))] + [neck + V(0, 0.020, 0), head + V(0, 0.016, 0.034)]
    lengths = np.concatenate([[0], np.cumsum([(b - a).length for a, b in zip(way, way[1:])])])
    c = sculpt.Clay((-56, -30, way[0].z * 1000 - 20), (56, 130, way[-1].z * 1000 + 24), voxel=1.9)
    count = 17
    for i in range(count):
        d = lengths[-1] * i / (count - 1)
        p = np.array([np.interp(d, lengths, [w[k] for w in way]) for k in range(3)]) * 1000
        w = 1.0 if p[2] < top - 40 else 0.86
        c.ball(tuple(p + (0, 0, 7)), (22 * w, 18 * w, 5.0), k=3)
        c.ball(tuple(p - (0, 0, 7)), (22 * w, 18 * w, 5.0), k=3)
        c.ball(tuple(p), (17 * w, 14 * w, 11), k=4)
        for s in (-1, 1):
            c.path([tuple(p + (s * 12 * w, 8, 0)), tuple(p + (s * 34 * w, 14, 4 - 7 * (w < 1)))], [6.5, 4.6], k=4)
        c.path([tuple(p + (0, 12, 0)), tuple(p + (0, 34, -12))], [6, 4], k=4)
    part = f.add(c.mesh(V(0, 0, 0), 2300), "bone", f.along("Root_M", "Spine1_M", "Spine2_M", "Spine3_M", "Chest_M", "Neck_M", "Head_M"), sharp=100)
    p = places(part)
    set_burn(part, 0.42 * (1 - sculpt.soft(p[:, 2], neck.z - 0.05, neck.z + 0.04)) + 0.35 * sculpt.soft(p[:, 2], head.z - 0.03, head.z), 0.2, 0.8 * (1 - sculpt.soft(p[:, 2], neck.z - 0.06, neck.z + 0.02)) + 0.4 * sculpt.soft(p[:, 2], head.z - 0.04, head.z + 0.01))

    # Ribs: around from the spine and down, and then up again to the breastbone
    c = sculpt.Clay((-152, -100, top - 372), (152, 150, top - 24), voxel=2.0)
    cy = chest.y * 1000 + 2
    wides, deeps = (66, 90, 106, 117, 125, 130, 132, 131, 126, 116), (58, 72, 84, 92, 98, 102, 104, 103, 98, 90)
    bone = lambda i: top - 74 - 24.5 * i  # where each of them meets the breastbone
    for i in range(10):
        high = top - 40 - 25.5 * i
        end = 0.44 if i < 7 else 0.62 + 0.24 * (i - 7)
        for s in (-1, 1):
            rib = []
            for k in range(11):
                u = k / 10
                a = math.pi * 0.955 - (math.pi * 0.955 - end) * u
                rib.append((s * math.sin(a) * wides[i], cy - math.cos(a) * (deeps[i] if math.cos(a) > 0 else 70), high - 44 * u ** 1.3 - 4 * math.sin(math.pi * u)))
            thick = np.interp(np.linspace(0, 1, 11), (0, 0.5, 1), (5.0, 5.6, 6.4))
            for up in (-3.4, 3.4):
                c.path([(x, y, z + up) for x, y, z in rib], thick * 0.82, k=7)
            x, y, z = rib[-1]
            c.ball((x, y, z), (7.5, 7.5, 8.5), k=5)
            if i < 7:
                goal = (s * 13, cy - deeps[i] - 1 + 2 * (i > 3), max(bone(i), top - 218))
                c.path([(x, y, z), ((x + goal[0]) / 2, (y + goal[1]) / 2 - 3, (z + goal[2]) / 2 - 5), goal], [5.4, 5.0, 5.2], k=5)
            else:  # the last ones hang on the one above
                a = 0.44 if i == 7 else 0.62 + 0.24 * (i - 8)
                goal = (s * math.sin(a) * wides[i - 1] * 0.88, cy - math.cos(a) * deeps[i - 1], top - 40 - 25.5 * (i - 1) - 40)
                c.path([(x, y, z), goal], [5.0, 4.4], k=6)
    front = lambda i: cy - deeps[min(i, 6)] - 2
    c.path([(0, front(0) + 2, top - 62), (0, front(1), top - 88)], [13, 11], k=6)
    for x in (-13, -7, 0, 7, 13):
        c.path([(x * 1.25, front(0) + 2, top - 60), (x * 0.9, front(1), top - 92), (x * 0.65, front(3), top - 140), (x * 0.95, front(5), top - 196), (x * 0.5, front(6) + 1, top - 216)], [7, 6.2, 5.6, 6.2, 4], k=5)
    c.path([(0, front(6) + 1, top - 212), (0, front(6) + 3, top - 238)], [7, 3.2], k=4)
    for i in range(1, 6):  # it has grown together from pieces
        c.path([(-16, front(i) - 6, bone(i) - 12), (16, front(i) - 6, bone(i) - 12)], 1.6, k=2.5, carve=True)
    for s in (-1, 1):
        c.path([(s * 13, front(0) - 1, top - 50), (s * 52, front(0) + 6, top - 46), (s * 96, cy - 14, top - 40), (s * 132, cy + 14, top - 54)], [8.5, 6.5, 6.2, 8], k=4)
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    c.far += 0.8 * clothes.wander(x, y, z, 17.0)
    ribs = f.add(c.mesh(V(0, 0, 0), 5800), "bone", "Chest_M", sharp=100)
    p, ways = places(ribs), np.array([v.normal for v in ribs.data.vertices], np.float32)
    toward = np.stack([-p[:, 0], chest.y - p[:, 1], (top / 1000 - 0.17) - p[:, 2]], 1)
    toward /= np.maximum(1e-6, np.linalg.norm(toward, axis=1, keepdims=True))
    inside = sculpt.soft((toward * ways).sum(1), -0.10, 0.75)
    set_burn(ribs, 0.50 * inside + 0.24 + 0.25 * sculpt.soft(-p[:, 2], 0.24 - top / 1000, 0.34 - top / 1000), 0.8 * inside, inside)

    # The furnace: a bed of coals, and flames that rise from it
    c = sculpt.Clay((-104, cy - 82, top - 330), (104, cy + 74, top - 40), voxel=2.4)
    dice = random.Random(3)
    c.ball((0, cy + 6, top - 246), (86, 58, 56))
    for i in range(44):
        a, r = i * 2.39996, math.sqrt((i + 0.5) / 44)
        size = dice.uniform(13, 21)
        c.ball((math.sin(a) * r * 82, cy + 4 - math.cos(a) * r * 58, top - 206 - 34 * r * r + dice.uniform(-8, 8)), (size, size * 0.85, size * 0.75), k=2.0)
    for i in range(16):
        a = -1.5 + 3.0 * i / 15
        size = dice.uniform(14, 20)
        c.ball((math.sin(a) * 84, cy + 4 - math.cos(a) * 60, top - 246 + dice.uniform(-16, 12)), (size, size * 0.8, size * 0.8), k=2.0)
    coals = f.add(c.mesh(V(0, 0, 0), 1500), "coal", "Chest_M", sharp=100)
    p = places(coals)
    _set_heat(coals, sculpt.soft(p[:, 2] * 1000, top - 290, top - 196) * 0.75)
    c = sculpt.Clay((-104, cy - 86, top - 260), (104, cy + 74, top - 30), voxel=2.2)
    ways = []
    for i in range(19):
        a, r = i * 2.39996 + 0.4, math.sqrt((i + 0.5) / 19)
        x, y = math.sin(a) * r * 74, cy + 2 - math.cos(a) * r * 54
        long = (165 - 85 * r) * dice.uniform(0.8, 1.1)
        phase = dice.uniform(0, 6.28)
        way = [(x * (1 - 0.35 * u) + 11 * u * math.sin(phase + u * 5), y * (1 - 0.3 * u) + cy * 0.3 * u + 7 * u * math.cos(phase + 4 * u), top - 222 + long * u) for u in np.linspace(0, 1, 7)]
        ways.append((way, long))
        c.path(way, [17, 17.5, 15, 11.5, 8, 4.5, 1.2], k=4)
    flames = f.add(c.mesh(V(0, 0, 0), 1900), "flame", "Chest_M", sharp=100)
    p = places(flames) * 1000
    far = np.hypot(p[:, 0] / 78, (p[:, 1] - cy) / 90)
    _set_heat(flames, np.clip((p[:, 2] - top + 225) / (170 - 70 * np.clip(far, 0, 1)), 0, 1.0) * 0.90 + 0.16 * far)


def _waist(f, bones):
    """What is left of his waistcoat, a belt that has seen many souls, and the contract."""
    root, chest = bones["Root_M"], bones["Chest_M"]
    body = people.spine(f)
    middle = chest.y
    # The seat of his trousers
    f.tube([V(0, middle + 0.004, root.z + z) for z in (-0.066, -0.040, 0.010, 0.050, 0.075)], [(0.110, 0.085), (0.156, 0.118), (0.155, 0.117), (0.146, 0.110), (0.130, 0.10)], "suit", "Root_M", sides=36, smooth_path=1, up=V(0, 1, 0))
    _stripes_on(f.parts[-1], middle)
    f.tube([V(0, middle - 0.115, root.z + 0.02), V(0.002, middle - 0.119, root.z - 0.015), V(0, middle - 0.112, root.z - 0.050)], [0.0022] * 3, "suit", "Root_M", sides=6, smooth_path=1)
    low = root.z + 0.030
    heights, wides, deeps = (root.z + 0.02, root.z + 0.10, root.z + 0.17, root.z + 0.26, root.z + 0.38), (0.152, 0.138, 0.139, 0.149, 0.152), (0.117, 0.108, 0.110, 0.119, 0.122)
    dice = np.random.default_rng(8)
    rag = np.convolve(np.pad(dice.uniform(-1, 1, 73), 1, "wrap"), (0.2, 0.6, 0.2), "valid")
    rag[-1] = rag[0]

    def on(a, z, out=0.0):
        z_ = z * 1000
        w, d = np.interp(z, heights, wides), np.interp(z, heights, deeps)
        turn = math.sin(a)
        fold = 0.0026 * math.sin((z_ + 26 * math.cos(a * 2) + 9 * math.sin(a * 5)) / 5.2) * math.exp(-((z - root.z - 0.11) / 0.055) ** 2) * (0.35 + 0.65 * abs(turn))
        point = V(0.0040 * math.sin(a), -0.0040 * math.cos(a), 0)
        return V(math.sin(a) * (w + fold + out), middle - math.cos(a) * (d + fold + out), z) + point

    def high(a, k):
        away = abs((a + math.pi) % (2 * math.pi) - math.pi)
        return root.z + 0.252 + 0.075 * float(sculpt.soft(away, 0.35, 1.5)) + 0.020 * rag[k % 73]
    rows = []
    for i in range(17):
        t = min(1.0, i / 15)
        rows.append([on(a, low + (high(a, k) - low) * t - 0.002 * (i > 15), -0.006 if i > 15 else 0.0) for k, a in enumerate([2 * math.pi * k / 72 for k in range(73)])])
    vest = f.sheet(rows, "suit", body, thickness=0, subdivide=0, sharp=80)
    p = places(vest)
    turn = np.arctan2(p[:, 0], middle - p[:, 1]) % (2 * math.pi)
    tops = np.array([high(float(a), int(round(float(a) / 2 / math.pi * 72))) for a in turn])
    char = 1 - sculpt.soft(tops - p[:, 2], 0.0, 0.075)
    set_burn(vest, np.maximum(char, 0.001), 1.0, 0.0)
    _stripes_on(vest, middle)
    clothes.paint_folds(vest, (p[:, 2] * 1000 + 26 * np.cos(turn * 2) + 9 * np.sin(turn * 5)) / 5.2 / 2 / math.pi + 0.25, 0.9 * np.exp(-((p[:, 2] - root.z - 0.11) / 0.055) ** 2) * (0.35 + 0.65 * np.abs(np.sin(turn))))
    line = lambda pairs, out: [on(a, z, out) for a, z in pairs]
    f.tube(line([(0.10, low + 0.195 * k / 12) for k in range(13)], 0.0022), [0.0024] * 13, "suit", body, sides=6)  # where it closes
    for k in range(4):
        at = on(0.02, root.z + 0.092 + 0.036 * k, 0.0035)
        f.lathe(at, V(0.02, -1, 0), [(0, 0.0072), (0.0024, 0.0080), (0.0040, 0.0066), (0.0034, 0.0044), (0.0040, 0.0022), (0.0044, 0)], "gold", body, sides=14)
    for s in (-1, 1):  # pockets
        f.sheet([line([(s * (0.44 + 0.36 * k / 6), root.z + 0.108 + 0.006 * k / 6 + up) for k in range(7)], out) for up, out in ((-0.007, 0.0030), (-0.0065, 0.0050), (0.0065, 0.0055), (0.007, 0.0030))], "suit", body, thickness=0.003, subdivide=0)
        _stripes_on(f.parts[-1], middle)
    chain = []
    for k in range(25):
        t = k / 24
        chain.append(on(0.03 + 0.60 * t, root.z + 0.128 - 0.014 * t - 0.034 * math.sin(math.pi * t), 0.0075))
    for k in range(24):
        a, b = chain[k], chain[k + 1]
        way = (b - a).normalized()
        flat = V(0, -1, 0) if k % 2 else way.cross(V(0, -1, 0)).normalized()
        across = way.cross(flat).normalized()
        f.tube([(a + b) / 2 + way * math.cos(q) * 0.0056 + across * math.sin(q) * 0.0034 for q in [2 * math.pi * j / 6 for j in range(7)]], [0.0013] * 7, "gold", body, sides=4, closed=False)

    # The belt
    ring = [2 * math.pi * k / 56 for k in range(57)]
    at = lambda a, z, out: V(math.sin(a) * (0.157 + out), middle - math.cos(a) * (0.121 + out), root.z + z)
    f.sheet([[at(a, z, out) for a in ring] for z, out in ((0.026, 0.0), (0.028, 0.005), (0.049, 0.0066), (0.070, 0.005), (0.072, 0.0))], "leather", "Root_M", thickness=0.004, subdivide=0, sharp=60)
    for z in (0.0325, 0.0655):
        f.tube([at(a, z, 0.0082) for a in ring], [0.0013] * 57, "thread", "Root_M", sides=4, closed=False)
    for k in range(-9, 10):
        if abs(k) > 1:
            a = k * 0.155
            f.ball(at(a, 0.049, 0.0080), (0.0058, 0.0050, 0.0058), "gold", "Root_M", detail=(8, 5))
    buckle = at(0, 0.049, 0.007)
    f.lathe(buckle, V(0, -1, 0), [(0, 0.036), (0.004, 0.038), (0.009, 0.036), (0.012, 0.031), (0.010, 0.026), (0.006, 0.024), (0.006, 0)], "gold", "Root_M", sides=36)
    f.lathe(buckle + V(0, -0.0060, 0), V(0, -1, 0), [(0, 0.0225), (0.004, 0.0205), (0.008, 0.013), (0.0095, 0)], "coal", "Root_M", sides=20)
    _set_heat(f.parts[-1], [0.12] * len(f.parts[-1].data.vertices))
    for k in range(10):
        a = 2 * math.pi * (k + 0.5) / 10
        f.ball(buckle + V(math.sin(a) * 0.0325, -0.0110, math.cos(a) * 0.0325), 0.0030, "gold", "Root_M", detail=(8, 6))
    for s in (-1, 1):  # horns, as everything of his has
        f.tube([buckle + V(s * x, y, z) for x, y, z in ((0.024, -0.006, 0.024), (0.036, -0.007, 0.032), (0.043, -0.007, 0.044), (0.040, -0.008, 0.056))], [0.0062, 0.0055, 0.0040, 0.0008], "gold", "Root_M", sides=10, smooth_path=1)

    # The contract is always with him, and signed already
    lean = V(0.30, -0.02, 1.0).normalized()
    side = lean.cross(V(0.60, -0.80, 0)).normalized()
    out = side.cross(lean).normalized()
    out = out if out.y < 0 else -out
    a, b = at(0.70, 0.020, 0.018), at(0.70, 0.020, 0.018) + lean * 0.150
    hold = lambda point: [("Root_M", 1.0)]
    for shift, start, size in ((V(0, 0, 0), 0.0, 0.0125), (side * 0.017 + out * 0.001, 1.2, 0.0085)):
        rows = []
        for t in (0.0, 0.5, 1.0):
            row = []
            for k in range(33):
                q = start + 2 * math.pi * 2.0 * k / 32
                r = size * (1 - 0.60 * k / 32) * (1 + 0.05 * math.sin(t * 9 + start))
                row.append(a.lerp(b, t) + shift + (side * math.cos(q) + out * math.sin(q)) * r)
            rows.append(row)
        f.sheet(rows, "parchment", hold, thickness=0.0014, subdivide=0, sharp=80)
    for t in (0.50, 0.56):
        f.tube([a.lerp(b, t) + side * 0.0075 + side * math.cos(q) * 0.0230 + out * math.sin(q) * 0.0150 for q in [2 * math.pi * k / 24 for k in range(25)]], [(0.0018, 0.0036)] * 25, "wax", hold, sides=6, up=lean, closed=False)
    seal = a.lerp(b, 0.53) + side * 0.006 + out * 0.0150
    f.lathe(seal, out, [(0, 0.0155), (0.003, 0.0165), (0.0055, 0.0145), (0.0045, 0.0105), (0.0040, 0.0100), (0.0040, 0)], "wax", hold, sides=18, squash=0.92)
    f.lathe(seal + out * 0.0035, out, [(0, 0.0052), (0.0022, 0.0040), (0.0030, 0)], "wax", hold, sides=5)
    for s, long in ((-1, 0.052), (1, 0.040)):
        f.sheet([[seal + side * (s * (0.004 + 0.010 * t) + w * 0.0052) - lean * long * t + out * (0.0008 + 0.002 * math.sin(t * 5)) for w in (-1, 1)] for t in (0, 0.33, 0.66, 1.0)], "wax", hold, thickness=0.0012, subdivide=0)


def _stripes_on(part, middle, many=2.0):
    p = places(part)
    part.data.attributes.new("leg", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.stack([p[:, 0], (p[:, 1] - middle) * 1.25, np.full(len(p), many, np.float32)], 1).astype(np.float32).ravel())


GAP, TAILS = 0.70, 0.88  # how far the coat is open at the front, above and below the belt


def _coat(f, bones):
    chest, neck, root, shoulder = (bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))
    waist, middle = root.z + 0.062, chest.y + 0.006
    layers = ((waist - 0.016, GAP + 0.02, 0.180, 0.144), (root.z + 0.110, GAP, 0.172, 0.138), (chest.z - 0.09, 0.70, 0.176, 0.140), (chest.z + 0.03, 0.70, 0.190, 0.140), (shoulder.z - 0.02, 0.70, 0.196, 0.128), (shoulder.z + 0.036, 0.80, 0.168, 0.104), (neck.z - 0.020, 1.02, 0.096, 0.086))
    coat, weights, sewn = clothes.top(f, "leather", [(z, wide, deep, middle) for z, _, wide, deep in layers], wide=(0.082, 0.069, 0.063, 0.056), folds=2.0, gap=[(z, gap) for z, gap, _, _ in layers], faces=6800)
    p, ways = places(coat), np.array([v.normal for v in coat.data.vertices], np.float32)
    inner = ((np.stack([-p[:, 0], middle - p[:, 1]], 1) * ways[:, :2]).sum(1) > 0.04) & (np.abs(p[:, 0]) < 0.17)
    set_burn(coat, 0.0, 0.0, 0.55 * inner * np.exp(-((p[:, 2] - chest.z - 0.01) / 0.10) ** 2))
    gap = lambda z: float(np.interp(z, [l[0] for l in layers], [l[1] for l in layers]))

    def lay(a, z, out):
        way = V(math.sin(a), -math.cos(a), 0)
        return sewn(V(0, middle, z) + way * 0.5, -way, out)[0]

    def even(line, times=2):
        for _ in range(times):
            line = line[:1] + [(a + b * 2 + c) / 4 for a, b, c in zip(line, line[1:], line[2:])] + line[-1:]
        return line
    # How it is cut: a yoke over the back, a seam down the middle and one on each side of it
    for d in (-0.0040, 0.0040):
        f.tube(even([lay(math.pi + u * 1.05, chest.z + 0.078 - 0.030 * math.cos(u * 3.0) + d, 0.0006) for u in np.linspace(-1, 1, 29)]), [0.0014] * 29, "thread", weights, sides=4)
        f.tube(even([lay(math.pi + d * 6, waist + 0.03 + (chest.z + 0.045 - waist - 0.03) * k / 14, 0.0006) for k in range(15)]), [0.0014] * 15, "thread", weights, sides=4)
    for s in (-1, 1):
        f.tube(even([lay(math.pi + s * (0.62 + 0.14 * math.sin(k / 14 * 3.1)), waist + 0.03 + (chest.z + 0.060 - waist - 0.03) * k / 14, 0.0006) for k in range(15)]), [0.0014] * 15, "thread", weights, sides=4)

    def over(a, z, out):
        """As lay, but it is stiff, and lies over the folds of the coat."""
        oval = lambda b: 1 / math.hypot(math.sin(b) / 0.190, math.cos(b) / 0.140)
        far = max(math.hypot(p.x, p.y - middle) / oval(b) for b, p in ((b, lay(b, h, 0.0)) for b in (a - 0.10, a - 0.05, a, a + 0.05, a + 0.10) for h in (z - 0.022, z, z + 0.022)))
        size = oval(a) * min(far, 1.10) + out
        return V(math.sin(a) * size, middle - math.cos(a) * size, z)

    # Its edges, and lapels that are folded back over it
    for s in (-1, 1):
        heights = np.linspace(waist, neck.z - 0.040, 30)
        rim = even([lay(s * (gap(z) + 0.035), z, 0.0005) for z in heights], 4)
        f.tube(rim, [(0.0060, 0.0050)] * 30, "leather", weights, sides=8)
        rows, inset = [], []
        #      inner z, outer z, how wide
        cut = ((waist + 0.060, waist + 0.060, 0.03), (waist + 0.120, waist + 0.126, 0.15), (waist + 0.190, waist + 0.202, 0.28), (waist + 0.260, waist + 0.284, 0.41), (waist + 0.318, waist + 0.366, 0.48), (waist + 0.345, waist + 0.378, 0.44),
               (waist + 0.362, waist + 0.366, 0.27), (waist + 0.374, waist + 0.372, 0.22), (waist + 0.386, waist + 0.392, 0.34), (waist + 0.412, waist + 0.424, 0.38), (waist + 0.440, waist + 0.450, 0.34))
        for z0, z1, wide in cut:
            row = []
            for u in np.linspace(0, 1, 8):
                z = z0 + (z1 - z0) * u
                lift = 0.0045 + 0.0065 * math.sin(math.pi * min(1, u * 0.95 + 0.05)) ** 0.8 * min(1.0, wide * 4)
                row.append(over(s * (gap(z0) + 0.005 + wide * u), min(z, neck.z - 0.022), lift))
            rows.append(row)
            inset.append(over(s * (gap(z0) + 0.005 + wide * 0.90), min(z0 + (z1 - z0) * 0.90, neck.z - 0.022) - 0.004, 0.0105))
        for k in range(8):
            for row, q in zip(rows, even([row[k] for row in rows], 1)):
                row[k].y = q.y - 0.001
        f.sheet(rows, "lapel", weights, thickness=0.0062, subdivide=0, sharp=60)
        f.tube(inset, [0.0015] * len(inset), "thread", weights, sides=4, smooth_path=1)

    # The tails: long, torn, and still glimmering at the hem
    low = bones["Ankle_L"].z + 0.115
    follow = people.skirt(f, "leather", waist, low, 0.182, 0.146, flare=1.72, gap=TAILS, folds=9, lining="lining", legs=0.48, fold=0.10, opens=0.44)
    dice = np.random.default_rng(12)
    knots = np.linspace(-math.pi, math.pi, 71)
    rag = dice.uniform(0, 1, 71) ** 1.6 * 0.055 + 0.018 * np.sin(knots * 5.0) + 0.012
    for at, much in ((-2.2, 0.085), (-1.55, 0.05), (2.6, 0.075), (1.75, 0.095), (0.4 + math.pi, 0.06)):
        at = (at + math.pi) % (2 * math.pi) - math.pi
        rag += much * np.clip(1 - np.abs(knots - at) / 0.13, 0, 1)
    centre = V(0, chest.y + 0.012, 0)
    for part in f.parts[-2:]:
        for v in part.data.vertices:
            t = (waist - v.co.z) / (waist - low)
            a = math.atan2(v.co.x, centre.y - v.co.y)
            edge = max(0.0, abs(a) - (TAILS + 0.44 * max(0.0, t) ** 0.5))
            v.co.z += float(np.interp(a, knots, rag)) * max(0.0, (t - 0.70) / 0.30) ** 1.4 + 0.085 * max(0.0, 1 - edge / 0.24) ** 2 * max(0.0, (t - 0.45) / 0.55) ** 2  # the front corners are burnt round
            if part is f.parts[-1]:  # the lining stays clear of the leather, and has folds of its own
                v.co += (V(0, centre.y, v.co.z) - v.co).normalized() * (0.004 + 0.016 * max(0.0, t) * (0.5 + 0.5 * math.sin(a * 15 + 1.5 * math.sin(a * 4) + t)))
        if part is f.parts[-1]:
            p = places(part)
            a, t = np.arctan2(p[:, 0], centre.y - p[:, 1]), np.clip((waist - p[:, 2]) / (waist - low), 0, 1)
            clothes.paint_folds(part, (a * 15 + 1.5 * np.sin(a * 4) + t) / (2 * math.pi) + 0.75, 0.8 * t ** 0.5)
        p = places(part)
        turn = np.arctan2(p[:, 0], centre.y - p[:, 1])
        hem = low + np.interp(turn, knots, rag)
        char = 1 - sculpt.soft(p[:, 2] - hem, 0.0, 0.17)
        beside = np.abs(turn) - (TAILS + 0.44 * np.clip((waist - p[:, 2]) / (waist - low), 0, 1) ** 0.5)
        char = np.maximum(char, 0.72 * (1 - sculpt.soft(beside, 0.0, 0.09)) * sculpt.soft(waist - p[:, 2], 0.22, 0.55))
        set_burn(part, np.maximum(char, 0.001), 1.0, 0.0)
        part.data.update()
    # A belt over where they are sewn on, open at the front
    belt = even([lay(GAP + 0.05 + (2 * math.pi - 2 * GAP - 0.10) * k / 48, waist, 0.002) for k in range(49)], 6)
    away = lambda q: (q - V(0, middle, q.z)).normalized()
    f.tube(belt, [(0.0078, 0.0215)] * 49, "soot", weights, sides=6, up=V(0, 0, 1))
    for up in (-0.0205, 0.0205):
        f.tube([q + V(0, 0, up) + away(q) * 0.0030 for q in belt], [0.0022] * 49, "gold", weights, sides=4)
    for k in range(3, 47, 6):
        q = belt[k]
        turn = Matrix.Rotation(math.atan2(away(q).x, -away(q).y), 4, "Z")
        if k in (3, 45):
            f.box(q + away(q) * 0.0080, (0.034, 0.007, 0.044), "gold", weights, bevel=0.003, turn=turn)
            f.box(q + away(q) * 0.0100, (0.020, 0.006, 0.028), "soot", weights, bevel=0.002, turn=turn)
            f.box(q + away(q) * 0.0122, (0.026, 0.004, 0.005), "gold", weights, bevel=0.0015, turn=turn)
        else:
            f.lathe(q + away(q) * 0.0060, away(q), [(0, 0.0100), (0.002, 0.0100), (0.012, 0.0)], "steel", weights, sides=4)

    # A collar that stands up behind the flames, burnt along its edge
    rows, count = [], 37
    rag = dice.uniform(-1, 1, count) * 0.0035
    for t in np.linspace(0, 1, 5):
        row = []
        for k in range(count):
            u = k / (count - 1) * 2 - 1
            a = 0.74 + (2 * math.pi - 1.48) * k / (count - 1)
            high = 0.150 - 0.030 * abs(u) ** 2 + 0.022 * max(0.0, abs(u) - 0.60) / 0.40 + rag[k] * (t > 0.9)
            bow = 0.008 * math.sin(math.pi * t)
            row.append(V(math.sin(a) * (0.084 + 0.056 * t ** 1.3 - bow), neck.y + 0.014 - math.cos(a) * (0.074 + 0.050 * t ** 1.3 - bow), neck.z - 0.034 + high * t))
        rows.append(row)
    inside = [[q + (V(0, neck.y + 0.014, q.z) - q).normalized() * 0.0075 for q in row] for row in rows]
    for where, material in ((rows, "leather"), (inside, "lapel")):
        part = f.sheet(where, material, "Chest_M", thickness=0.0060, subdivide=0, sharp=70)
        p = places(part)
        k = (np.arctan2(p[:, 0], neck.y + 0.014 - p[:, 1]) % (2 * math.pi) - 0.74) / (2 * math.pi - 1.48)
        tops = np.interp(k, np.linspace(0, 1, count), [q.z for q in rows[-1]])
        set_burn(part, np.maximum(0.001, 0.98 * (1 - sculpt.soft(tops - p[:, 2], 0.0, 0.060))), 1.0, 0.0)
    f.tube([q + V(0, 0, 0.002) for q in (a.lerp(b, 0.5) for a, b in zip(rows[1], rows[2]))], [0.0014] * count, "thread", "Chest_M", sides=5)
    for k in range(2, count, 5):
        out = (rows[-2][k] - V(0, neck.y + 0.014, rows[-2][k].z)).normalized()
        at = rows[-2][k] + out * 0.0025
        f.lathe(at, out + V(0, 0, 0.45), [(0, 0.0095), (0.003, 0.0095), (0.005, 0.0072), (0.034, 0.0)], "gold", "Chest_M", sides=10)


def _shoulder(f, side):
    """Three plates over the shoulder, one over the other, with thorns."""
    shoulder, elbow = f.bones.side("Shoulder", side), f.bones.side("Elbow", side)
    down = (elbow - shoulder).normalized()
    over = (V(0, 0, 1) - down * down.z).normalized()
    ahead = down.cross(over)
    long, name = (elbow - shoulder).length, f"Shoulder_{side}"
    for i in reversed(range(3)):
        rows, turn = [], 1.30 - 0.10 * i
        base = 0.1070 - 0.0050 * i
        for t, r in ((-0.10, -0.020), (-0.06, -0.006), (0.0, 0.000), (0.09, 0.0060), (0.165, 0.0085), (0.178, 0.0068)) if i == 0 else ((0.0, 0.0), (0.03, 0.003), (0.10, 0.0070), (0.150, 0.0080), (0.162, 0.0062)):
            row = []
            for k in range(21):
                a = turn * (k / 10 - 1)
                tip = 0.030 * (1 - abs(k / 10 - 1)) ** 1.6 * max(0.0, t) / 0.17  # it runs to a point
                row.append(shoulder + down * ((0.02 + 0.115 * i + t + tip) * long) + (over * math.cos(a) + ahead * math.sin(a)) * (base + r))
            rows.append(row)
        f.sheet(rows, "iron", name, thickness=0.0055, subdivide=0, sharp=50)
        f.tube(rows[-2], [0.0032] * 21, "gold", name, sides=6)
        for k in (1, 19):
            a = turn * (k / 10 - 1)
            f.ball(rows[-3][k] + (over * math.cos(a) + ahead * math.sin(a)) * 0.003, 0.0052, "gold", name, detail=(8, 5))
        for k, high in (((4, 0.044), (8, 0.062), (12, 0.062), (16, 0.044)), ((6, 0.036), (10, 0.050), (14, 0.036)), ())[i]:
            a = turn * (k / 10 - 1)
            out = over * math.cos(a) + ahead * math.sin(a)
            at = rows[2][k].lerp(rows[3][k], 0.5) + out * 0.002
            f.lathe(at, out - down * 0.10, [(0, 0.0165), (0.004, 0.0160), (0.006, 0.0115), (high * 0.5, 0.0068), (high, 0)], "steel", name, sides=9)


def _forearm(f, side):
    """A cuff that is turned back and singed, and two straps above it."""
    elbow, wrist = f.bones.side("Elbow", side), f.bones.side("Wrist", side)
    clothes.cuff(f, side, "leather", 0.060, start=0.76, long=0.19)
    cuff = f.parts[-1]
    way = np.array(tuple((wrist - elbow).normalized()), np.float32)
    far = (places(cuff) - np.array(tuple(elbow), np.float32)) @ way / (wrist - elbow).length
    set_burn(cuff, np.maximum(0.001, 0.95 * sculpt.soft(far, 0.83, 0.95)), 1.0, 0.0)
    along = (wrist - elbow).normalized()
    f.lathe(elbow.lerp(wrist, 0.79), along, [(0, 0.0700), (0.0012, 0.0724), (0.0024, 0.0700)], "thread", f"Elbow_{side}", sides=20, closed=False)
    up = (V(0, 0, 1) - along * along.z).normalized()
    out = (up * 0.75 + V(0, -1, 0) * 0.65)
    out = (out - along * out.dot(along)).normalized()
    turn = Matrix((along.cross(out), along, out)).transposed().to_4x4()
    for t, r in ((0.40, 0.0745), (0.56, 0.0715)):
        at = elbow.lerp(wrist, t)
        f.lathe(at, along, [(0, r - 0.006), (0.002, r), (0.020, r), (0.022, r - 0.006)], "soot", f"Elbow_{side}", sides=20, closed=False)
        f.box(at + along * 0.011 + out * (r + 0.001), (0.026, 0.032, 0.007), "gold", f"Elbow_{side}", bevel=0.0025, turn=turn)
        f.box(at + along * 0.011 + out * (r + 0.003), (0.014, 0.020, 0.0065), "soot", f"Elbow_{side}", bevel=0.0015, turn=turn)


def _hand(f, side, thick=0.0112):
    """The bones of a hand: eight in the wrist, one to each knuckle over a bed of burnt sinew, and fingers whose joints still glow."""
    elbow, wrist = f.bones.side("Elbow", side), f.bones.side("Wrist", side)
    names = ("Index", "Middle", "Ring", "Pinky")
    knuckles = [f.bones[f"{n}Finger1_{side}"] for n in names]
    thumb = [f.bones[f"ThumbFinger{i}_{side}"] for i in (1, 2)]
    along = (knuckles[1] - wrist).normalized()
    curl = (f.bones[f"MiddleFinger3_{side}"] - f.bones[f"MiddleFinger2_{side}"]).normalized() - along
    back = -(curl - along * curl.dot(along)).normalized()
    across = (knuckles[3] - knuckles[0]).normalized()
    mm = lambda p, out=0.0, aside=0.0: tuple((p - wrist + back * out / 1000 + across * aside / 1000) * 1000)
    points = [mm(p) for p in knuckles + thumb + [elbow.lerp(wrist, 0.76)]]
    c = sculpt.Clay([min(p[i] for p in points) - 28 for i in range(3)], [max(p[i] for p in points) + 28 for i in range(3)], voxel=1.6)
    for one, two in zip(knuckles, knuckles[1:]):  # between the bones, so that these stand out on both sides
        between = (one + two) / 2
        c.path([mm(wrist.lerp(between, 0.15), 0), mm(wrist.lerp(between, 0.55), 1), mm(wrist.lerp(between, 0.84), 0.5)], [7.0, 4.2, 2.6], k=4)
    c.path([mm(elbow.lerp(wrist, 0.76)), mm(wrist, 0)], [9, 9], k=4)
    c.path([mm(wrist.lerp(thumb[0], 0.5), -1), mm(wrist.lerp(knuckles[0], 0.50), 0)], [5, 3.5], k=5)
    bones = [([mm(elbow.lerp(wrist, 0.76), 3, s * 11), mm(elbow.lerp(wrist, 0.90), 3, s * 11), mm(wrist, 1, s * 12)], [7.5, 8.0, 11.0]) for s in (-1, 1)]
    for i, knuckle in enumerate(knuckles):
        big = (1.0, 1.0, 0.95, 0.88)[i]
        bones.append(([mm(wrist.lerp(knuckle, t), out) for t, out in ((0.30, 1), (0.40, 2), (0.62, 2.5), (0.80, 2), (0.93, 1), (1.0, 0.5))], [r * big for r in (8.6, 6.8, 5.4, 6.2, 8.6, 8.8)]))
    bones.append(([mm(wrist.lerp(thumb[0], 0.40), 0), mm(wrist.lerp(thumb[0], 0.62), 1), mm(thumb[0], 1), mm(thumb[0].lerp(thumb[1], 0.12))], [9.0, 7.0, 9.5, 8.0]))
    for way, radii in bones:
        c.path(way, radii, k=1.2)
    for i in range(8):  # the small bones of the wrist
        row, k = divmod(i, 4)
        c.ball(mm(wrist + along * (0.012 + 0.012 * row), 3 - abs(k - 1.5) * 1.6, (k - 1.5) * 10.5 + 2 * row), (6.6, 6.6, 9.0) if abs(back.z) > 0.7 else (8.0, 8.0, 8.0), k=1.0)
        bones.append(([mm(wrist + along * (0.012 + 0.012 * row), 3 - abs(k - 1.5) * 1.6, (k - 1.5) * 10.5 + 2 * row)] * 2, [8.0, 8.0]))
    part = f.add(c.mesh(wrist, 1500), "knuckle", f.along(f"Elbow_{side}", f"Wrist_{side}", f"MiddleFinger1_{side}"), sharp=100)
    p = np.array([mm(v.co) for v in part.data.vertices], np.float32)
    deep = sculpt.soft(_reach(p, [(way, radii, 1) for way, radii in bones]), 0.3, 2.6)
    set_burn(part, 0.80 * deep, 0.55 * deep, 0.12 * deep)

    # (which bone, how far along it, how wide, how thick, how much it glows): thin in the middle, thick at the joints, and dark between them
    plan = []
    for bone in range(3):
        big = (1.0, 0.92, 0.82)[bone]
        plan += [(bone, 0.0, 0.62 * big, 0.62 * big, 1.0), (bone, 0.07, 0.96 * big, 0.94 * big, 0.25), (bone, 0.20, 0.84 * big, 0.82 * big, 0.0), (bone, 0.36, 0.54 * big, 0.56 * big, 0.0)]
        plan += [(bone, 0.62, 0.48 * big, 0.52 * big, 0.0), (bone, 0.79, 0.72 * big, 0.68 * big, 0.0), (bone, 0.92, 0.94 * big, 0.88 * big, 0.25)] if bone < 2 else [(bone, 0.66, 0.42, 0.40, 0.0), (bone, 0.95, 0.20, 0.18, 0.0)]
    around = 9
    for finger in ("Thumb",) + names:
        chain = [f"{finger}Finger{i}_{side}" for i in (1, 2, 3)]
        joints = [f.bones[n] for n in chain]
        joints.append(joints[2] + (joints[2] - joints[1]) * (0.95 if finger != "Thumb" else 0.85))
        size = thick * {"Thumb": 1.12, "Index": 0.95, "Pinky": 0.84}.get(finger, 0.98)
        first = (joints[1] - joints[0]).normalized()
        bow = (joints[3] - joints[2]).normalized() - first
        up = -(bow - first * bow.dot(first))
        up = back if up.length < 0.02 or finger == "Thumb" and up.normalized().dot(back) < 0 else up.normalized()
        bm, rings, glows = bmesh.new(), [], []
        for bone, t, wide, high_, glow in plan:
            a, b = (joints[bone + 1] - joints[bone]).normalized(), (joints[min(bone + 2, 3)] - joints[min(bone + 1, 2)]).normalized()
            c_ = (joints[bone] - joints[bone - 1]).normalized() if bone else a
            way = (a + b * max(0, t - 0.6) + c_ * max(0, 0.4 - t) * 2).normalized()
            beside = way.cross(up).normalized()
            high = beside.cross(way).normalized()
            here = joints[bone].lerp(joints[bone + 1], t)
            # The joints are flatter below, where they lie on the strings
            rings.append([bm.verts.new(here + beside * math.cos(q) * wide * size + high * math.sin(q) * high_ * size * (1.06 if math.sin(q) > 0 else 0.90)) for q in [2 * math.pi * (k + 0.5) / around for k in range(around)]])
            glows += [glow] * around
        for one, two in zip(rings, rings[1:]):
            for k in range(around):
                bm.faces.new((one[k], one[(k + 1) % around], two[(k + 1) % around], two[k]))
        bm.faces.new(rings[0]), bm.faces.new(rings[-1])
        part = f.add(bm, "knuckle", f.bend(*chain, reach=0.013), sharp=100)
        glows = np.array(glows, np.float32)
        if len(glows) == len(part.data.vertices):
            set_burn(part, 0.85 * glows, 0.8 * glows, 0.75 * glows)
        last = (joints[3] - joints[2]).normalized()
        top = (up - last * up.dot(last)).normalized()
        claw = [joints[2].lerp(joints[3], t) + (last * ahead + top * lift) * size for t, ahead, lift in ((0.42, 0, 0.16), (0.66, 0, 0.18), (1.0, 0, 0.14), (1.0, 1.0, 0.0), (1.0, 1.9, -0.28))]
        f.tube(claw, [(size * w, size * h) for w, h in ((0.46, 0.44), (0.62, 0.54), (0.52, 0.42), (0.30, 0.25), (0.03, 0.03))], "horn", chain[2], sides=8, up=top)


def _instep(f, side, boot):
    """Rounds the boot off, and puts two straps over it where it bends."""
    tool = boot.modifiers.new("round", "SMOOTH")
    tool.factor, tool.iterations = 0.5, 7
    with bpy.context.temp_override(object=boot, active_object=boot, selected_objects=[boot]):
        bpy.ops.object.modifier_apply(modifier=tool.name)
    ankle, toes = f.bones.side("Ankle", side), f.bones.side("Toes", side)
    ahead = V(toes.x - ankle.x, toes.y - ankle.y, 0)
    length = ahead.length
    ahead.normalize()
    across, tree, bend = V(-ahead.y, ahead.x, 0), sculpt.tree(boot), f.foot(side)
    for d, wide in ((length * 0.50, 1.25), (length * 0.74, 1.30)):
        middle, band = V(ankle.x, ankle.y, 0.040) + ahead * d, []
        for a in np.linspace(-wide, wide, 15):
            way = (across * math.sin(a) + (V(0, 0, 1) + ahead * 0.25) * math.cos(a)).normalized()
            hit = tree.ray_cast(middle + way * 0.3, -way)[0]
            if hit:
                band.append(hit + way * 0.0022)
        f.tube(band, [(0.0032, 0.0105)] * len(band), "soot", bend, sides=8, up=ahead)
        for k in (3, len(band) - 4):
            f.ball(band[k] + (band[k] - middle).normalized() * 0.0030, 0.0046, "gold", bend, detail=(8, 5))


def _sole(f, side):
    """He kicks, so people see what is below his boots: a shoe of iron at the heel, nails and a tread."""
    ankle, toes = f.bones.side("Ankle", side), f.bones.side("Toes", side)
    ahead = V(toes.x - ankle.x, toes.y - ankle.y, 0)
    length = ahead.length
    ahead.normalize()
    across, ground, bend = V(-ahead.y, ahead.x, 0), V(ankle.x, ankle.y, 0), f.foot(side)
    turn = Matrix((across, ahead, V(0, 0, 1))).transposed().to_4x4()
    climb = lambda d: 0.041 * max(0.0, min(1.0, 1 - (d - 0.02) / (length - 0.02)))
    at = lambda d, w, z=0.0: ground + ahead * d + across * w + V(0, 0, climb(d) * (d > 0.01) + z)
    for i, (d, half) in enumerate(((0.128, 0.029), (0.150, 0.033), (0.172, 0.036), (0.194, 0.038), (0.216, 0.036), (0.238, 0.031), (0.258, 0.024))):
        for s in (-1, 1):
            f.tube([at(d + 0.010, s * 0.003, -0.0010), at(d, s * half * 0.55, -0.0010), at(d - 0.007, s * half, -0.0005)], [(0.0052, 0.0042)] * 3, "boots", bend, sides=6, up=V(0, 0, 1))
    shoe = [ground - ahead * 0.029 + across * math.sin(a) * 0.029 - ahead * math.cos(a) * 0.024 + V(0, 0, -0.0015) for a in np.linspace(-2.25, 2.25, 19)]
    f.tube(shoe, [(0.0085, 0.0034)] * 19, "steel", f"Ankle_{side}", sides=8, up=V(0, 0, 1))
    for a in (-1.7, -0.95, 0, 0.95, 1.7):
        f.ball(ground - ahead * 0.029 + across * math.sin(a) * 0.029 - ahead * math.cos(a) * 0.024 + V(0, 0, -0.0045), (0.0032, 0.0032, 0.0022), "gold", f"Ankle_{side}", detail=(8, 5))


def _guitar(g, body, fire, wood, board, metal, dark, marks):
    """A body that is burnt black, with tongues of fire all around it that are blown back from the neck."""
    c = sculpt.Clay((-330, -290, -24), (215, 290, 24), voxel=2.5)
    ways = []
    for s in (-1, 1):
        #  where it starts, which way, how long, how it bends, and before or behind the others
        for x, y, lean, long, bend, z in ((128, 50, 0.10, 78, 0.9, -4), (96, 74, 0.05, 128, 1.0, 4), (62, 92, 0.20, 112, 0.8, -5), (30, 96, 0.10, 158, 1.0, 4), (-6, 100, 0.35, 122, 0.9, -5), (-40, 104, 0.35, 158, 0.9, 4),
                                          (-76, 96, 0.60, 120, 0.8, -5), (-104, 84, 0.75, 162, 0.7, 4), (-124, 62, 1.00, 118, 0.6, -5), (-138, 40, 1.15, 150, 0.45, 4), (-138, 14, 1.45, 104, 0.3, -4)):
            p, way = np.array((x * 0.86, y * 0.80), np.float32), []
            for k in range(9):
                u = k / 8
                way.append((float(p[0]), float(s * p[1]), z * (1 - 0.5 * u)))
                a = lean + bend * (0.95 * math.sin(math.pi * u * 0.95) - 0.75 * u * u)
                p = p + np.array((-math.sin(a), math.cos(a)), np.float32) * long * 1.12 / 8
            size = 0.80 + 0.25 * long / 160
            ways.append((way, [15.5 * size, 17 * size, 15.5 * size, 13 * size, 10.3 * size, 7.6 * size, 5.0 * size, 2.8 * size, 1.1], long))
            c.path(way, ways[-1][1], k=3.5)
    c.far = np.maximum(c.far, np.abs(c.axes[2])[None, None, :] - 14.0)
    bm = c.mesh(V(0, 0, 0), 3900, smooth=0)
    p = np.array([v.co for v in bm.verts], np.float32) * 1000
    bm.transform(g.place)
    part = g.f.add(bm, fire, "Guitar", sharp=100)
    back = np.array(g.place.inverted(), np.float32)
    p = (places(part) @ back[:3, :3].T + back[:3, 3]) * 1000
    _set_heat(part, _along(p, ways) * 1.05)
    shape = [(0.180, -0.040), (0.120, -0.075), (0.075, -0.180), (0.040, -0.105), (-0.035, -0.225), (-0.050, -0.115), (-0.190, -0.200), (-0.125, -0.085), (-0.250, -0.075), (-0.085, 0.0),
             (-0.250, 0.075), (-0.125, 0.085), (-0.190, 0.200), (-0.050, 0.115), (-0.035, 0.225), (0.040, 0.105), (0.075, 0.180), (0.120, 0.075), (0.180, 0.040)]
    black = guitars.smooth([(x * (0.86 if x > 0 else 0.76) + 0.014, y * 0.66) for x, y in shape], 1)
    g.slab(black, 0.040, body, bevel=0.005)
    g.line(guitars.smaller(black, 0.0050), 0.0200, 0.0016, metal)
    g.neck(wood, board, metal, start=0.150, marks=marks)
    g.head(guitars.POINTED, body, metal)
    g.line([(guitars.NUT + x, y) for x, y in guitars.POINTED], 0.0070, 0.0018, metal)
    g.pickups(dark, metal)
    g.knobs(((-0.062, -0.046), (-0.026, -0.058)), metal, 0.019)
    for x, y in ((0.128, 0.040), (0.128, -0.040), (0.020, 0.070), (-0.080, 0.062), (-0.080, -0.062)):
        g.round(x, y, 0.0195, 0.0062, 0.0035, metal, sides=10)
    g.strings(metal)


def _without(part, tree, deep):
    """Takes away the faces of a part that lie deep inside another one, which is closed."""
    hidden = []
    for v in part.data.vertices:
        at, normal, _, far = tree.find_nearest(v.co)
        hidden.append(far > deep and (v.co - at).dot(normal) < 0)
    bm = bmesh.new()
    bm.from_mesh(part.data)
    bm.faces.ensure_lookup_table()
    gone = [face for face in bm.faces if all(hidden[v.index] for v in face.verts)]
    print("RESULT hidden", len(gone), "of", len(bm.faces))
    bmesh.ops.delete(bm, geom=gone, context="FACES")
    bm.to_mesh(part.data)
    bm.free()


def _reach(p, ways):
    """How far each point is from the nearest tongue."""
    best = np.full(len(p), 1e6, np.float32)
    for way, radii, _ in ways:
        for k in range(len(way) - 1):
            a, b = np.array(way[k], np.float32), np.array(way[k + 1], np.float32)
            t = np.clip((p - a) @ (b - a) / max(1e-6, float((b - a) @ (b - a))), 0, 1)
            best = np.minimum(best, np.linalg.norm(p - a - t[:, None] * (b - a), axis=1) - (radii[k] + (radii[k + 1] - radii[k]) * t))
    return best


def _along(p, ways):
    """How far along the nearest tongue of fire each point is, from 0 to 1."""
    best, heat = np.full(len(p), 1e6, np.float32), np.zeros(len(p), np.float32)
    for way, radii, long in ways:
        for k in range(len(way) - 1):
            a, b = np.array(way[k], np.float32), np.array(way[k + 1], np.float32)
            t = np.clip((p - a) @ (b - a) / max(1e-6, float((b - a) @ (b - a))), 0, 1)
            d = np.linalg.norm(p - a - t[:, None] * (b - a), axis=1) - (radii[k] + (radii[k + 1] - radii[k]) * t)
            nearer = d < best
            heat, best = np.where(nearer, (k + t) / (len(way) - 1) * (0.80 + 0.20 * long / 150), heat), np.where(nearer, d, best)
    return heat
