"""Materials for the characters, and how they are baked into the textures of the game's own material."""
import math

import bpy

CHANNELS = ("color", "metal", "rough", "glow", "height", "open", "skin", "hair")


class Surface:
    """A material whose channels can be looked at together, or one at a time to bake them."""

    def __init__(self, name):
        self.material = bpy.data.materials.new(name)
        self.material.use_nodes = True
        self.tree = self.material.node_tree
        self.tree.nodes.clear()
        self.out = self.node("ShaderNodeOutputMaterial")
        self.sockets = {}

    def node(self, kind, **settings):
        node = self.tree.nodes.new(kind)
        for key, value in settings.items():
            setattr(node, key, value)
        return node

    def link(self, a, b):
        self.tree.links.new(a, b)

    def value(self, number):
        node = self.node("ShaderNodeValue")
        node.outputs[0].default_value = number
        return node.outputs[0]

    def rgb(self, color):
        node = self.node("ShaderNodeRGB")
        node.outputs[0].default_value = (*color, 1)
        return node.outputs[0]

    def mix(self, factor, a, b):
        node = self.node("ShaderNodeMix", data_type="RGBA")
        self.link(factor, node.inputs[0])
        self.link(a, node.inputs[6])
        self.link(b, node.inputs[7])
        return node.outputs[2]

    def math(self, operation, a, b=None, clamp=False):
        node = self.node("ShaderNodeMath", operation=operation, use_clamp=clamp)
        for i, x in enumerate((a, b)):
            if x is None:
                continue
            if isinstance(x, (int, float)):
                node.inputs[i].default_value = x
            else:
                self.link(x, node.inputs[i])
        return node.outputs[0]

    def noise(self, scale, detail=6.0, roughness=0.6, stretch=(1, 1, 1)):
        place = self.node("ShaderNodeTexCoord")
        turn = self.node("ShaderNodeMapping")
        turn.inputs["Scale"].default_value = stretch
        self.link(place.outputs["Object"], turn.inputs["Vector"])
        node = self.node("ShaderNodeTexNoise")
        node.inputs["Scale"].default_value, node.inputs["Detail"].default_value, node.inputs["Roughness"].default_value = scale, detail, roughness
        self.link(turn.outputs[0], node.inputs["Vector"])
        return node.outputs[0]

    def ramp(self, x, low, high):
        node = self.node("ShaderNodeMapRange", clamp=True)
        self.link(x, node.inputs[0])
        node.inputs[1].default_value, node.inputs[2].default_value = low, high
        return node.outputs[0]

    def _times(self, color, by):
        node = self.node("ShaderNodeVectorMath", operation="SCALE")
        self.link(color, node.inputs[0])
        node.inputs[3].default_value = by
        return node.outputs[0]

    def edges(self, width=0.006):
        """1 on sharp edges and 0 on flat places."""
        bevel = self.node("ShaderNodeBevel", samples=8)
        bevel.inputs["Radius"].default_value = width
        flat = self.node("ShaderNodeNewGeometry")
        dot = self.node("ShaderNodeVectorMath", operation="DOT_PRODUCT")
        self.link(bevel.outputs[0], dot.inputs[0])
        self.link(flat.outputs["Normal"], dot.inputs[1])
        return self.ramp(self.math("SUBTRACT", 1.0, dot.outputs["Value"]), 0.004, 0.06)

    def corners(self, distance=0.05):
        """1 in the open and less in corners, where dirt gathers."""
        node = self.node("ShaderNodeAmbientOcclusion", samples=16)
        node.inputs["Distance"].default_value = distance
        return node.outputs["AO"]

    def finish(self, color, metal=0.0, rough=0.5, glow=None, height=None, kind=None, lit=0.35, shaped=1.0, relief=1.0):
        """lit: how much lighter the ridges are painted, and the folds darker, as a painter of figures does. shaped: how much light and shadow is painted on the whole of it. relief: how deep the folds are in its normals."""
        as_socket = lambda x: self.value(x) if isinstance(x, (int, float)) else self.rgb(x) if isinstance(x, tuple) else x
        near = self.corners()
        # What is wholly covered by other clothes comes into sight when the figure moves, so that is not dirty.
        clean = self.math("MAXIMUM", self.ramp(near, 0.25, 0.95), self.math("MULTIPLY", self.math("SUBTRACT", 1.0, self.ramp(near, 0.05, 0.18)), 0.8))
        neck = 0.0
        if kind == "skin":  # a neck goes into a collar, and comes out of it when the head moves: no dirt there
            place = self.node("ShaderNodeSeparateXYZ")
            self.link(self.node("ShaderNodeAttribute", attribute_name="drawn").outputs["Vector"], place.inputs[0])
            below = self.ramp(self.math("SUBTRACT", 1.5, place.outputs[2]), 0.30, 0.36)
            neck = self.math("MULTIPLY", self.math("MULTIPLY", below, self.ramp(place.outputs[1], 1.5 - 0.21, 1.5 - 0.15)), self.math("GREATER_THAN", place.outputs[0], 0.5))
            clean = self.math("MAXIMUM", clean, neck)
        color = self.mix(clean, self._times(as_socket(color), 0.60 if kind == "skin" else 0.28), as_socket(color))
        if lit:
            bent = self.node("ShaderNodeNewGeometry").outputs["Pointiness"]
            color = self.mix(self.math("MULTIPLY", self.ramp(bent, 0.505, 0.60), lit * 0.55), color, self._times(color, 1.9))
            color = self.mix(self.math("MULTIPLY", self.ramp(self.math("SUBTRACT", 1.0, bent), 0.505, 0.60), lit), color, self._times(color, 0.35))
        if kind is None:
            color, deep = self._folds(color)
            relief = self.math("MULTIPLY", deep, relief)
            height = relief if height is None else self.math("ADD", as_socket(height), relief)
        # Painted as if there was always a little light from above, and shadow below everything that sticks out: the stage has light of all colors, and that hides the shape
        if shaped:
            facing = self.node("ShaderNodeSeparateXYZ")
            self.link(self.node("ShaderNodeNewGeometry").outputs["Normal"], facing.inputs[0])
            shade = self.math("ADD", self.math("MULTIPLY", self.ramp(facing.outputs[2], -0.85, 0.55), 0.42 * shaped), 1.12 - 0.42 * shaped)  # people look at a boss from below, so that must not get dark
            wide = self.math("ADD", self.math("MULTIPLY", self.math("MAXIMUM", self.ramp(self.corners(0.16), 0.25, 0.85), neck), 0.34 * shaped), 1.0 - 0.34 * shaped)
            node = self.node("ShaderNodeVectorMath", operation="SCALE")
            self.link(color, node.inputs[0]), self.link(self.math("MULTIPLY", shade, wide), node.inputs[3])
            color = node.outputs[0]
        self.sockets = {"color": color, "metal": as_socket(metal), "rough": as_socket(rough), "glow": as_socket(glow or (0.0, 0.0, 0.0)), "height": as_socket(height or 0.0),
                        "open": self.math("MAXIMUM", self.math("MAXIMUM", self.corners(0.12), neck), 0.72 if kind == "skin" else 0.45), "skin": self.value(float(kind == "skin")), "hair": self.value(float(kind == "hair"))}
        self.bump = None
        if height is not None:
            bump = self.node("ShaderNodeBump")
            bump.inputs["Strength"].default_value, bump.inputs["Distance"].default_value = 0.8, 0.006
            self.link(self.sockets["height"], bump.inputs["Height"])
            self.bump = bump.outputs[0]
        self.show()
        return self.material

    def _folds(self, color):
        """A dark line in each fold that clothes.paint_folds knows of, and light on the cloth beside it."""
        deep, light, relief = 0.0, 0.0, 0.0
        broken = self.ramp(self.noise(11, 3), 0.36, 0.56)
        for name in ("fold0a", "fold0b", "fold1a", "fold1b"):
            place = self.node("ShaderNodeSeparateXYZ")
            self.link(self.node("ShaderNodeAttribute", attribute_name=name).outputs["Vector"], place.inputs[0])
            off = self.math("ABSOLUTE", self.math("SUBTRACT", place.outputs[0], self.math("ROUND", place.outputs[0])))
            much = self.math("MULTIPLY", self.ramp(place.outputs[1], 0.10, 0.75), broken)
            # Round between two folds, and sharp in them: this is for the normals, and up to 4 mm deep
            round_ = self.math("SUBTRACT", self.math("SINE", self.math("MULTIPLY", off, math.pi)), 1.0)
            relief = self.math("ADD", self.math("MULTIPLY", self.math("MULTIPLY", round_, self.ramp(place.outputs[1], 0.05, 0.80)), 0.80), relief)
            deep = self.math("MAXIMUM", self.math("MULTIPLY", self.math("SUBTRACT", 1.0, self.ramp(off, 0.015, 0.17)), much), deep)
            light = self.math("MAXIMUM", self.math("MULTIPLY", self.math("MULTIPLY", self.ramp(off, 0.14, 0.26), self.math("SUBTRACT", 1.0, self.ramp(off, 0.28, 0.48))), much), light)
        color = self.mix(self.math("MULTIPLY", light, 0.42), color, self._times(color, 1.7))
        return self.mix(self.math("MULTIPLY", deep, 0.85), color, self._times(color, 0.22)), relief

    def show(self, channel=None):
        """All of it, or one channel as light."""
        for node in [n for n in self.tree.nodes if n.type in ("BSDF_PRINCIPLED", "EMISSION")]:
            self.tree.nodes.remove(node)
        if channel:
            light = self.node("ShaderNodeEmission")
            self.link(self.sockets[channel], light.inputs["Color"])
            self.link(light.outputs[0], self.out.inputs[0])
            return
        body = self.node("ShaderNodeBsdfPrincipled")
        self.link(self.sockets["color"], body.inputs["Base Color"])
        self.link(self.sockets["metal"], body.inputs["Metallic"])
        self.link(self.sockets["rough"], body.inputs["Roughness"])
        self.link(self.sockets["glow"], body.inputs["Emission Color"])
        body.inputs["Emission Strength"].default_value = 3.0
        if self.bump:
            self.link(self.bump, body.inputs["Normal"])
        self.link(body.outputs[0], self.out.inputs[0])


SURFACES = {}


def keep(name, build):
    surface = Surface(name)
    build(surface)
    SURFACES[name] = surface
    return surface.material


def paint(name, color, wear=0.55, under=(0.32, 0.31, 0.30), rough=0.42):
    """Painted metal that has seen many shows: the paint is off at the edges, and in some spots."""
    def build(s):
        spots = s.noise(9, 8, 0.65)
        chips = s.math("GREATER_THAN", s.math("ADD", s.math("MULTIPLY", s.edges(), 0.34), s.math("MULTIPLY", spots, 1.0)), 0.95 - wear * 0.5)
        tint = s.ramp(s.noise(3, 3), 0.3, 0.75)
        painted = s.mix(tint, s.rgb(tuple(c * 0.72 for c in color)), s.rgb(color))
        s.finish(s.mix(chips, painted, s.rgb(under)), s.math("MULTIPLY", chips, 0.9), s.mix(chips, s.rgb((rough,) * 3), s.rgb((0.35,) * 3)), height=s.math("SUBTRACT", s.math("MULTIPLY", s.noise(60, 2), 0.15), s.math("MULTIPLY", chips, 0.5)))
    return keep(name, build)


def metal(name, color, rough=0.32, brushed=(1, 1, 14)):
    def build(s):
        lines = s.noise(30, 4, 0.7, brushed)
        s.finish(s.mix(s.ramp(lines, 0.3, 0.7), s.rgb(tuple(c * 0.7 for c in color)), s.rgb(color)), 0.95, s.math("ADD", s.math("MULTIPLY", lines, 0.25), rough - 0.12), height=s.math("MULTIPLY", lines, 0.05))
    return keep(name, build)


def leather(name, color, rough=0.5, bumps=0.5, worn=0.6):
    """Leather and rubber: grained, with creases, scuffs, and pale edges where it was rubbed."""
    def make(s):
        cells = s.node("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE")
        s.link(s.node("ShaderNodeTexCoord").outputs["Object"], cells.inputs["Vector"])
        cells.inputs["Scale"].default_value = 260
        grain = s.ramp(cells.outputs["Distance"], 0.0, 0.16)
        crease = s.ramp(s.math("ABSOLUTE", s.math("SUBTRACT", s.noise(16, 4, 0.6), 0.5)), 0.0, 0.045)
        base = s.mix(s.ramp(s.noise(7, 4), 0.3, 0.7), s.rgb(tuple(c * 0.55 for c in color)), s.rgb(color))
        crease = s.math("MAXIMUM", crease, s.ramp(s.noise(9, 2), 0.42, 0.56))  # not everywhere
        base = s.mix(s.math("MULTIPLY", s.math("SUBTRACT", 1.0, crease), 0.6), base, s.rgb(tuple(c * 0.3 for c in color)))
        base = s.mix(s.math("MULTIPLY", s.math("SUBTRACT", 1.0, grain), 0.35), base, s.rgb(tuple(c * 0.4 for c in color)))
        pale = s.rgb(tuple(min(1.0, c * 2.4 + 0.02) for c in color))
        base = s.mix(s.math("MULTIPLY", s.ramp(s.noise(38, 5, 0.75, (1, 1, 0.4)), 0.57, 0.68), 0.55 * worn), base, pale)
        bent = s.node("ShaderNodeNewGeometry").outputs["Pointiness"]
        base = s.mix(s.math("MULTIPLY", s.math("MULTIPLY", s.ramp(bent, 0.51, 0.57), s.ramp(s.noise(25, 4), 0.35, 0.6)), worn), base, pale)
        s.finish(base, 0.0, s.math("ADD", s.math("MULTIPLY", s.noise(38, 5, 0.75), 0.3), rough - 0.15), height=s.math("ADD", s.math("MULTIPLY", grain, 0.10 * bumps), s.math("MULTIPLY", crease, 0.22 * bumps)), lit=0.5)
    return keep(name, make)


def plain(name, color, rough=0.7, grain=40.0, bumps=0.4, vary=0.75, stretch=(1, 1, 1), kind=None):
    """Rubber, leather, cloth or skin, by its numbers."""
    def build(s):
        fine = s.noise(grain, 5, 0.6, stretch)
        s.finish(s.mix(s.ramp(s.noise(6, 4), 0.3, 0.7), s.rgb(tuple(c * vary for c in color)), s.rgb(color)), 0.0, s.math("ADD", s.math("MULTIPLY", fine, 0.2), rough - 0.1), height=s.math("MULTIPLY", fine, bumps), kind=kind)
    return keep(name, build)


def grille(name, color, gap=(0.01, 0.01, 0.012), scale=170.0):
    """Woven speaker cloth."""
    def build(s):
        place = s.node("ShaderNodeTexCoord")
        weave = s.node("ShaderNodeTexChecker")
        weave.inputs["Scale"].default_value = scale
        s.link(place.outputs["Object"], weave.inputs["Vector"])
        s.finish(s.mix(weave.outputs[1], s.rgb(gap), s.rgb(color)), 0.0, 0.8, height=weave.outputs[1])
    return keep(name, build)


def glow(name, color, base=(0.01, 0.01, 0.012)):
    return keep(name, lambda s: s.finish(base, 0.0, 0.25, glow=color))


def fire(name, low, high):
    """Yellow at the bottom, and dark red at the tips."""
    def make(s):
        place, parts = s.node("ShaderNodeTexCoord"), s.node("ShaderNodeSeparateXYZ")
        s.link(place.outputs["Object"], parts.inputs[0])
        up = s.math("ADD", parts.outputs[2], s.math("MULTIPLY", s.math("SUBTRACT", s.noise(9, 3), 0.5), 0.22))
        half = (low + high) / 2
        color = s.mix(s.ramp(up, half, high), s.mix(s.ramp(up, low, half), s.rgb((0.62, 0.30, 0.035)), s.rgb((0.32, 0.060, 0.002))), s.rgb((0.070, 0.003, 0.0)))
        s.finish((0.06, 0.012, 0.0), 0.0, 0.6, glow=color)
    return keep(name, make)
