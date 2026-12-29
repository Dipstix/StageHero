"""Jon Protello, the prototype: a guitarist who was built in a garage from a guitar amp and an old television."""
import math
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import guitars
import surface
from kit import Figure, V, _turn_outwards, turned_to

FRONT = Matrix.Rotation(math.radians(90), 4, "X")  # what lies flat now faces the crowd: x stays, y is up, z comes to them
BEHIND = Matrix.Rotation(math.pi, 4, "Z") @ FRONT  # and the same for who stands behind him
ORANGE, CREAM = (0.70, 0.105, 0.006), (0.74, 0.655, 0.485)

# The tube of the television: where its middle is from the bone of the head, and half of its width and height
GLASS, HALF = V(-0.034, 0, 0.092), (0.110, 0.094)




class _Machine(Figure):
    """He has some two thousand parts, so they are kept back and become one piece for each material: Blender gets slow with many things in a scene."""

    def __init__(self, name, skeleton):
        super().__init__(name, skeleton)
        self.kept, self.groups = {}, {}
        self.off = 0.00064

    def add(self, bm, material, bones, smooth=True, bevel=0.0, segments=2, subdivide=0, sharp=38):
        _turn_outwards(bm)
        segments = 1 if bevel < 0.004 else min(segments, 2)  # nobody sees more on something so small
        if bevel:
            edges = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(35)]
            bmesh.ops.bevel(bm, geom=edges + list({v for e in edges for v in e.verts}), offset=bevel, segments=segments, profile=0.5, affect="EDGES", clamp_overlap=True)
        bm.normal_update()
        for face in bm.faces:
            face.smooth = smooth
        for edge in bm.edges:
            edge.smooth = len(edge.link_faces) == 2 and edge.calc_face_angle(0) < math.radians(sharp)
        layer = bm.verts.layers.deform.verify()
        for v in bm.verts:
            each = {}
            for bone, weight in [(bones, 1.0)] if isinstance(bones, str) else bones(v.co):
                if weight > 0.001:
                    self.bones[bone]
                    each[bone] = each.get(bone, 0.0) + weight
            total = sum(each.values())
            for bone, weight in each.items():
                v[layer][self.groups.setdefault(bone, len(self.groups))] = weight / total
        mesh = bpy.data.meshes.new("piece")
        bm.to_mesh(mesh)
        bm.free()
        self.kept.setdefault(material, []).append(mesh)

    def _enough(self, r, sides):
        """As many sides as it takes for the corners to be not much more than half a millimetre off."""
        return min(sides, max(6, math.ceil(math.pi / math.acos(1 - min(0.5, self.off / r)))))

    def lathe(self, center, axis, outline, material, bones, sides=24, **more):
        super().lathe(center, axis, outline, material, bones, sides=self._enough(max(r for _, r in outline), sides), **more)

    def ball(self, center, size, material, bones, turn=None, detail=(24, 16)):
        around = self._enough(size if isinstance(size, (int, float)) else max(size), detail[0])
        super().ball(center, size, material, bones, turn=turn, detail=(around, max(5, round(around * 0.6))))

    def count(self, what):
        print("RESULT", what, sum(len(p.vertices) - 2 for all_ in self.kept.values() for mesh in all_ for p in mesh.polygons))

    def _drop_hidden(self):
        """Takes away what lies inside something else that moves with it, such as the lower end of a screw. From there one sees nothing but the back of things."""
        spots, faces, owner, holds = [], [], [], []
        for material, pieces in self.kept.items():
            for k, mesh in enumerate(pieces):
                first = len(spots)
                spots += [v.co.copy() for v in mesh.vertices]
                bone = [v.groups[0].group if len(v.groups) == 1 else -1 for v in mesh.vertices]
                for p in mesh.polygons:
                    faces.append([first + i for i in p.vertices])
                    owner.append((material, k, p.index))
                    kinds = {bone[i] for i in p.vertices}
                    holds.append(kinds.pop() if len(kinds) == 1 else -1)
        tree = BVHTree.FromPolygons(spots, faces)
        around = [Vector((math.cos(i * 2.39996) * math.sqrt(1 - z * z), math.sin(i * 2.39996) * math.sqrt(1 - z * z), z)) for i, z in enumerate(np.linspace(-0.95, 0.95, 32).tolist())]
        gone = {}
        for i, corners in enumerate(faces):
            if holds[i] < 0:
                continue
            points = [spots[c] for c in corners]
            middle = sum(points, Vector()) / len(points)
            way = (points[1] - points[0]).cross(points[2] - points[0])
            if way.length < 1e-12:
                continue
            way.normalize()
            seen = [way] + [a for a in around if a.dot(way) > 0.12]

            def inside(spot):
                for a in seen:
                    _, normal, hit, _ = tree.ray_cast(spot + way * 0.0001, a, 1.0)
                    if hit is None or holds[hit] != holds[i] or normal.dot(a) < 0:
                        return False
                return True

            if inside(middle) and all(inside(p.lerp(middle, 0.06)) for p in points):
                material, k, index = owner[i]
                gone.setdefault((material, k), []).append(index)
        for (material, k), some in gone.items():
            bm = bmesh.new()
            bm.from_mesh(self.kept[material][k])
            bm.faces.ensure_lookup_table()
            bmesh.ops.delete(bm, geom=[bm.faces[i] for i in some], context="FACES")
            bm.to_mesh(self.kept[material][k])
            bm.free()

    def put_together(self):
        self._drop_hidden()
        self.count("what can be seen")
        for material, pieces in self.kept.items():
            bm = bmesh.new()
            bm.verts.layers.deform.verify()
            for piece in pieces:
                bm.from_mesh(piece)
            mesh = bpy.data.meshes.new(f"{self.name} {material}")
            bm.to_mesh(mesh)
            bm.free()
            part = bpy.data.objects.new(mesh.name, mesh)
            bpy.context.collection.objects.link(part)
            mesh.materials.append(self.materials[material])
            for name in self.groups:
                part.vertex_groups.new(name=name)
            # What is flat must look flat up to the round edge beside it, so the largest faces decide which way a corner looks.
            tool = part.modifiers.new("normals", "WEIGHTED_NORMAL")
            tool.keep_sharp, tool.weight = True, 60
            with bpy.context.temp_override(object=part, active_object=part, selected_objects=[part]):
                bpy.ops.object.modifier_apply(modifier=tool.name)
            if material == "eye":  # with this the export gives the most room in the picture to what people look at, as it does for a head with hair
                mesh.uv_layers.new(name="strip").data.foreach_set("uv", np.zeros(len(mesh.loops) * 2, np.float32))
            self.parts.append(part)
        print("RESULT triangles", {m: sum(len(p.vertices) - 2 for mesh in all_ for p in mesh.polygons) for m, all_ in self.kept.items()})


def build(bones):
    f = _Machine("protello", bones)
    head = bones["Head_M"]
    f.materials = {
        "paint": _enamel("paint", ORANGE),
        "cream": _enamel("cream", CREAM, dirt=0.8, primer=(0.42, 0.13, 0.05)),
        "tolex": _tolex("tolex", ORANGE),
        "steel": _iron("steel", (0.30, 0.30, 0.315), edge=(0.66, 0.66, 0.67)),
        "dark": _iron("dark", (0.050, 0.053, 0.060), edge=(0.34, 0.33, 0.32), rough=0.46),
        "brass": _iron("brass", (0.74, 0.47, 0.13), edge=(0.95, 0.72, 0.30), rough=0.30),
        "finger": _iron("finger", (0.44, 0.43, 0.42), edge=(0.75, 0.73, 0.70)),
        "tip": surface.plain("tip", (0.075, 0.064, 0.055), rough=0.72, grain=80),
        "letters": surface.plain("letters", (0.90, 0.74, 0.42), rough=0.45, grain=60, bumps=0.1, vary=0.9),
        "sole": _sole("sole"),
        "rubber": surface.plain("rubber", (0.024, 0.024, 0.027), rough=0.70, grain=80),
        "paper": surface.plain("paper", (0.040, 0.037, 0.034), rough=0.85, grain=60, bumps=0.5),
        "grille": surface.grille("grille", (0.42, 0.35, 0.23), gap=(0.035, 0.026, 0.018), scale=235),
        "eye": _screen("eye", V(GLASS.x, 0, head.z + GLASS.z)),  # the name gives it the room in the picture that eyes get
        "lamp": _lamp("lamp"),
        "dial": surface.glow("dial", (0.62, 0.34, 0.08), base=(0.50, 0.36, 0.16)),
        "wire": surface.plain("wire", (0.60, 0.11, 0.012), rough=0.5, grain=60, bumps=0.1),
    }
    random.seed(4)
    _chest(f, bones), f.count("chest")
    _middle(f, bones), f.count("middle")
    _head(f, head), f.count("head")
    for side in "LR":
        _arm(f, bones, side), f.count("arm")
        _hand(f, bones, side), f.count("hand")
        _leg(f, bones, side), f.count("leg")
        _foot(f, bones, side), f.count("foot")
    guitars.give(f, guitars.machine, body="paint", panel="cream", light="lamp", metal="steel", dark="rubber", edge="dark")
    f.count("guitar")
    f.put_together()
    return f


# Materials

def _near(s, middle, size):
    """1 at a place on him, and on the other side of him, and 0 from this far away."""
    place, away = s.node("ShaderNodeSeparateXYZ"), 0.0
    s.link(s.node("ShaderNodeTexCoord").outputs["Object"], place.inputs[0])
    for i in range(3):
        at = s.math("ABSOLUTE", place.outputs[0]) if i == 0 else place.outputs[i]
        off = s.math("DIVIDE", s.math("SUBTRACT", at, middle[i]), size[i])
        away = s.math("ADD", s.math("MULTIPLY", off, off), away)
    return s.math("SUBTRACT", 1.0, s.ramp(away, 0.25, 1.0))


def _sole(name):
    """Rubber with a light line around it, so that one sees where he ends."""
    def make(s):
        place = s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeTexCoord").outputs["Object"], place.inputs[0])
        line = s.math("MULTIPLY", s.math("GREATER_THAN", place.outputs[2], 0.0138), s.math("SUBTRACT", 1.0, s.math("MULTIPLY", s.ramp(s.noise(14, 6, 0.7), 0.52, 0.66), 0.75)))
        s.finish(s.mix(line, s.rgb((0.030, 0.029, 0.031)), s.rgb((0.60, 0.52, 0.38))), 0.0, 0.7, height=s.math("MULTIPLY", s.noise(80, 5), 0.3), lit=0)
    return surface.keep(name, make)


def _enamel(name, color, dirt=1.0, primer=(0.55, 0.50, 0.42)):
    """Paint on sheet metal that has been taken apart and put together many times: chips with a ring of primer around the bare metal, scratches, and dirt that ran down."""
    def make(s):
        wear = s.math("ADD", s.math("MULTIPLY", s.edges(0.012), 0.24), s.math("ADD", s.math("MULTIPLY", s.noise(13, 8, 0.68), 0.80), s.math("MULTIPLY", s.noise(70, 4, 0.6), 0.20)))
        # The hems hit every step of every stage, and the guitar rubs on the hips
        for middle, size, much in ((V(0.12, 0.06, 0.115), V(0.17, 0.17, 0.055), 0.105), (V(0, -0.06, 0.80), V(0.15, 0.07, 0.06), 0.085)):
            wear = s.math("ADD", wear, s.math("MULTIPLY", _near(s, middle, size), much))
        chips, ring = s.ramp(wear, 0.662, 0.670), s.ramp(wear, 0.630, 0.638)
        thin = lambda noise, wide: s.math("SUBTRACT", 1.0, s.ramp(s.math("ABSOLUTE", s.math("SUBTRACT", noise, 0.5)), wide * 0.4, wide))
        scratches = s.math("MAXIMUM", s.math("MULTIPLY", thin(s.noise(7, 2, 0.4, (1.0, 0.8, 0.22)), 0.0045), s.ramp(s.noise(8, 2), 0.53, 0.58)),
                           s.math("MULTIPLY", thin(s.noise(6, 2, 0.4, (0.25, 0.7, 1.1)), 0.0040), s.ramp(s.noise(6.1, 2), 0.54, 0.59)))
        paint = s.mix(s.ramp(s.noise(4, 4), 0.32, 0.70), s.rgb(tuple(c * 0.70 for c in color)), s.rgb(tuple(min(1, c * 1.06) for c in color)))
        paint = s.mix(s.math("MULTIPLY", s.ramp(s.noise(24, 5, 0.7), 0.50, 0.75), 0.30), paint, s.rgb(tuple(min(1, c * 1.15 + 0.05) for c in color)))
        ran = s.math("MULTIPLY", s.ramp(s.noise(34, 5, 0.65, (1, 1, 0.07)), 0.54, 0.74), s.ramp(s.noise(5, 3), 0.42, 0.62))
        smudge = s.ramp(s.noise(10, 7, 0.72), 0.56, 0.78)
        tight = s.math("MULTIPLY", s.math("SUBTRACT", 1.0, s.ramp(s.corners(0.022), 0.45, 0.95)), s.ramp(s.noise(30, 4), 0.25, 0.6))
        filth = s.math("MINIMUM", s.math("ADD", s.math("MULTIPLY", tight, 0.90), s.math("MULTIPLY", s.math("MAXIMUM", ran, smudge), 0.68 * dirt)), 0.92)
        paint = s.mix(filth, paint, s.rgb((0.060, 0.034, 0.018)))
        # Soot above the valves, and shadow where the shoulders go behind the amp
        for middle, size, much in ((V(0, 0.18, 1.300), V(0.125, 0.05, 0.080), 0.80), (V(0.170, 0.06, 1.33), V(0.050, 0.20, 0.17), 0.85)):
            black = s.math("MULTIPLY", _near(s, middle, size), s.math("ADD", s.math("MULTIPLY", s.ramp(s.noise(16, 6, 0.7), 0.3, 0.6), 0.35), 0.65))
            paint = s.mix(s.math("MULTIPLY", black, much), paint, s.rgb((0.030, 0.018, 0.012)))
        metal = s.mix(s.ramp(s.noise(38, 5, 0.7), 0.42, 0.62), s.rgb((0.30, 0.29, 0.28)), s.rgb((0.16, 0.065, 0.028)))
        paint = s.mix(s.math("MULTIPLY", s.edges(0.005), 0.20), paint, s.rgb(tuple(min(1, c * 1.25 + 0.10) for c in color)))
        paint = s.mix(s.math("MULTIPLY", scratches, 0.75), paint, s.rgb(primer))
        paint = s.mix(chips, s.mix(ring, paint, s.rgb(primer)), metal)
        rough = s.math("ADD", s.math("MULTIPLY", filth, 0.34), s.math("ADD", s.math("MULTIPLY", s.noise(26, 5, 0.7), 0.16), 0.24))
        high = s.math("SUBTRACT", s.math("MULTIPLY", s.noise(52, 2), 0.10), s.math("ADD", s.math("MULTIPLY", s.math("ADD", chips, ring), 0.22), s.math("MULTIPLY", scratches, 0.12)))
        # Its parts have few points, so what finish() finds out about ridges from the points would show as triangles
        s.finish(paint, s.math("MULTIPLY", chips, 0.85), rough, height=high, lit=0, shaped=0.8)
    return surface.keep(name, make)


def _tolex(name, color):
    """The cloth of vinyl around an amp: pebbles, and the wood below it where it was carried through too many doors."""
    def make(s):
        cells = s.node("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE")
        s.link(s.node("ShaderNodeTexCoord").outputs["Object"], cells.inputs["Vector"])
        cells.inputs["Scale"].default_value = 250
        pebble = s.ramp(cells.outputs["Distance"], 0.0, 0.22)
        wear = s.math("ADD", s.math("MULTIPLY", s.edges(0.014), 0.27), s.math("ADD", s.math("MULTIPLY", s.noise(12, 8, 0.7), 0.78), s.math("MULTIPLY", s.noise(75, 4), 0.20)))
        torn, frayed = s.ramp(wear, 0.705, 0.715), s.ramp(wear, 0.655, 0.700)
        base = s.mix(s.ramp(s.noise(4, 4), 0.3, 0.7), s.rgb(tuple(c * 0.68 for c in color)), s.rgb(color))
        base = s.mix(s.math("MULTIPLY", s.math("SUBTRACT", 1.0, pebble), 0.55), base, s.rgb(tuple(c * 0.30 for c in color)))
        stain = s.math("MULTIPLY", s.ramp(s.noise(8, 7, 0.72), 0.53, 0.75), 0.45)
        base = s.mix(stain, base, s.rgb((0.070, 0.030, 0.014)))
        base = s.mix(s.math("MULTIPLY", frayed, 0.55), base, s.rgb((0.62, 0.30, 0.13)))
        base = s.mix(s.math("MULTIPLY", _near(s, V(0.200, 0.05, 1.325), V(0.040, 0.15, 0.13)), 0.80), base, s.rgb((0.030, 0.015, 0.010)))
        wood = s.mix(s.ramp(s.noise(30, 4, 0.6, (0.15, 1, 1)), 0.35, 0.65), s.rgb((0.20, 0.10, 0.045)), s.rgb((0.40, 0.23, 0.11)))
        s.finish(s.mix(torn, base, wood), 0.0, s.math("ADD", s.math("MULTIPLY", stain, 0.4), 0.42), height=s.math("SUBTRACT", s.math("MULTIPLY", pebble, 0.13), s.math("MULTIPLY", torn, 0.35)), lit=0, shaped=0.8)
    return surface.keep(name, make)


def _iron(name, color, edge=None, rough=0.34):
    """Metal from the scrap box: bright where it is touched, and brown where it is not."""
    def make(s):
        lines = s.noise(34, 4, 0.7, (1, 1, 9))
        base = s.mix(s.ramp(lines, 0.3, 0.7), s.rgb(tuple(c * 0.62 for c in color)), s.rgb(color))
        spots = s.ramp(s.noise(21, 7, 0.7), 0.54, 0.70)
        tight = s.math("SUBTRACT", 1.0, s.ramp(s.corners(0.015), 0.35, 0.90))
        old = s.math("MINIMUM", s.math("ADD", s.math("MULTIPLY", spots, 0.42), s.math("MULTIPLY", tight, 0.55)), 0.85)
        base = s.mix(old, base, s.rgb((0.085, 0.042, 0.022)))
        bright = s.math("MULTIPLY", s.edges(0.006), s.ramp(s.noise(40, 5, 0.7), 0.36, 0.56))
        base = s.mix(s.math("MULTIPLY", bright, 0.85), base, s.rgb(edge or tuple(min(1, c * 1.7) for c in color)))
        s.finish(base, s.math("SUBTRACT", 0.95, s.math("MULTIPLY", old, 0.6)), s.math("ADD", s.math("MULTIPLY", old, 0.30), s.math("ADD", s.math("MULTIPLY", lines, 0.22), rough - 0.12)), height=s.math("MULTIPLY", s.math("ADD", lines, spots), 0.05), lit=0)
    return surface.keep(name, make)


def _lamp(name):
    """Cut glass with a bulb behind it: not every piece of it is as bright."""
    def make(s):
        cells = s.node("ShaderNodeTexVoronoi")
        s.link(s.node("ShaderNodeTexCoord").outputs["Object"], cells.inputs["Vector"])
        cells.inputs["Scale"].default_value = 190
        s.finish((0.62, 0.11, 0.008), 0.0, 0.2, glow=s.mix(s.ramp(cells.outputs["Distance"], 0.1, 0.8), s.rgb((1.0, 0.34, 0.04)), s.rgb((0.42, 0.055, 0.003))), shaped=0)
    return surface.keep(name, make)


def _screen(name, middle):
    """What is on his screen: eyes that mean it, and a wave for a mouth, drawn in lines as a tube does."""
    wide, high = 960, 820
    x, z = np.meshgrid(((np.arange(wide) + 0.5) / wide * 2 - 1) * HALF[0] * 1000, ((np.arange(high) + 0.5) / high * 2 - 1) * HALF[1] * 1000)
    soft = lambda d: np.clip(0.5 - d / 0.5, 0, 1)  # from a distance to how much is covered

    def bar(points, thick):
        best = np.full(x.shape, 1e3)
        for (ax, az, at), (bx, bz, bt) in zip([(*p, t) for p, t in zip(points, thick)], [(*p, t) for p, t in zip(points[1:], thick[1:])]):
            dx, dz = bx - ax, bz - az
            t = np.clip(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz), 0, 1)
            best = np.minimum(best, np.hypot(x - ax - t * dx, z - az - t * dz) - (at + (bt - at) * t))
        return best

    lit = np.zeros(x.shape)
    for s in (-1, 1):
        lit = np.maximum(lit, soft(bar([(s * 11, 25), (s * 44, 44), (s * 88, 63)], [4.5, 8.0, 5.0])))
        lid = (z - 9) * 0.86 - (s * x - 43) * 0.50 - 9.5  # the brow presses on the eye
        eye = np.maximum(np.hypot((x - s * 47) / 1.22, z - 7) - 20, lid)
        pupil = np.hypot(x - s * 42, z - 5) - 7.0
        lit = np.maximum(lit, soft(eye) * (1 - soft(pupil)))
    teeth = 13
    wave = [(-82, -30)] + [(-74 + 148 * i / (teeth - 1), -48 + (19 if i % 2 else -17) * (0.55 + 0.45 * math.sin(math.pi * i / (teeth - 1)))) for i in range(teeth)] + [(82, -30)]
    lit = np.maximum(lit, soft(bar(wave, [2.0] + [3.6] * teeth + [2.0])))

    def blurred(picture, by):
        fx, fz = np.meshgrid(np.fft.fftfreq(wide), np.fft.fftfreq(high))
        return np.clip(np.fft.ifft2(np.fft.fft2(picture) * np.exp(-2 * (math.pi * by) ** 2 * (fx ** 2 + fz ** 2))).real, 0, 1)

    halo, core = blurred(lit, 34), blurred(lit, 7)
    lines = 0.74 + 0.26 * np.cos(z * 2 * math.pi / 4.7)
    away = np.clip(1.12 - 0.55 * ((x / 110) ** 4 + (z / 94) ** 4), 0, 1)
    odd = np.random.default_rng(3)
    snow = np.repeat(np.repeat(odd.uniform(0, 1, (high // 10, wide // 20)), 10, 0), 20, 1)
    grid = np.maximum(np.abs((x / 27.5 + 0.5) % 1 - 0.5) < 0.018, np.abs((z / 23.5 + 0.5) % 1 - 0.5) < 0.021) * 0.030
    light = np.zeros((high, wide, 3))
    for i, (line, near, far, dark) in enumerate(((0.10, 0.10, 0.004, 0.000), (0.92, 0.30, 0.13, 0.022), (1.00, 0.36, 0.17, 0.038))):
        light[..., i] = (lit * line * (0.55 + 0.75 * core) + near * core * (1 - lit) * 0.55 + far * halo + (dark + grid * (i > 0)) * (0.55 + 0.75 * snow)) * lines * away
    light[..., 0] += lit * np.clip(core - 0.62, 0, 1) * 0.55 * lines
    color = light * 0.55 + 0.004
    pictures = []
    for what, pixels in (("light", light), ("color", color)):
        full = np.ones((high, wide, 4), np.float32)
        full[..., :3] = np.clip(pixels, 0, 1)
        picture = bpy.data.images.new(f"{name} {what}", wide, high, float_buffer=True, is_data=True)
        picture.pixels.foreach_set(full.ravel())
        pictures.append(picture)

    def make(s):
        place, at = s.node("ShaderNodeSeparateXYZ"), s.node("ShaderNodeCombineXYZ")
        s.link(s.node("ShaderNodeTexCoord").outputs["Object"], place.inputs[0])
        for i, (axis, half) in enumerate(((0, HALF[0]), (2, HALF[1]))):
            s.link(s.math("ADD", s.math("MULTIPLY", s.math("SUBTRACT", place.outputs[axis], middle[axis]), 0.5 / half), 0.5), at.inputs[i])
        nodes = [s.node("ShaderNodeTexImage", extension="EXTEND") for _ in pictures]
        for node, picture in zip(nodes, pictures):
            node.image = picture
            s.link(at.outputs[0], node.inputs[0])
        # As a metal, because then what is dark on it stays dark when a lamp of the hall shines on it
        s.finish(nodes[1].outputs[0], 0.9, 0.22, glow=nodes[0].outputs[0], lit=0, shaped=0)
    return surface.keep(name, make)


# Shapes

def _rect(along, half_x, half_y, r, x=0.0, y=0.0, n=5):
    """A rectangle with round corners, at this height."""
    r = min(r, half_x * 0.999, half_y * 0.999)
    out = []
    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for j in range(n + 1):
            a = math.pi / 2 * (k + j / n)
            out.append(V(x + sx * (half_x - r) + r * math.cos(a), y + sy * (half_y - r) + r * math.sin(a), along))
    return out


def _round(along, r, x=0.0, y=0.0, n=5):
    """A circle with as many points as a rectangle, each on the same side of the middle."""
    count = 4 * (n + 1)
    return [V(x + r * math.cos(a), y + r * math.sin(a), along) for a in [math.pi / 4 + (i - n / 2) * 2 * math.pi / count for i in range(count)]]


def _case(low, high, half_x, half_y, r, edge, n=5, steps=3, seams=(), taper=1.0, deep=0.0022):
    """The rings of a box whose corners and edges are all round. seams: heights where two halves meet. taper: how wide the high end is."""
    at = lambda z: 1 + (taper - 1) * (z - low) / (high - low)
    rows = [(low + edge * (1 - math.cos(math.pi / 2 * i / steps)), edge * (1 - math.sin(math.pi / 2 * i / steps))) for i in range(steps + 1)]
    for z in seams:
        rows += [(z - 0.0020, 0), (z, deep), (z + 0.0020, 0)]
    rows += [(low + high - z, into) for z, into in rows[steps::-1]]
    return [_rect(z, half_x * at(z) - into, half_y * at(z) - into, max(0.002, r - into), n=n) for z, into in rows]


def _hull(f, place, rings, material, bones, ends=(True, True), sharp=38):
    """Skin over rings of points, from the low end to the high one."""
    bm = bmesh.new()
    rows = [[bm.verts.new(place @ p) for p in ring] for ring in rings]
    for a, b in zip(rows, rows[1:]):
        for i in range(len(a)):
            k = (i + 1) % len(a)
            bm.faces.new((a[i], a[k], b[k], b[i]))
    for row, wanted in zip((rows[0], rows[-1]), ends):
        if wanted:
            bm.faces.new(row)
    return f.add(bm, material, bones, sharp=sharp)


def _plate(f, place, size, material, bones, r=0.006, edge=0.0014, n=3):
    """A flat piece that lies on something: size is (wide, high, thick)."""
    x, y, z = size
    _hull(f, place, [_rect(-0.002, x / 2, y / 2, r, n=n), _rect(z - edge, x / 2, y / 2, r, n=n), _rect(z, x / 2 - edge, y / 2 - edge, r, n=n)], material, bones, ends=(False, True))


def _at(center, turn):
    return Matrix.Translation(center) @ turn


def _screw(f, at, way, r=0.0055, material="steel", bones="Chest_M"):
    """With a slot, which never points where the one next to it does."""
    way = way.normalized()
    f.lathe(at - way * 0.001, way, [(0, r), (r * 0.46, r * 0.92), (r * 0.72, 0)], material, bones, sides=6, closed=False)
    turn = _at(at + way * (r * 0.72 - 0.0006), turned_to(way) @ Matrix.Rotation(random.uniform(0, math.pi), 4, "Z"))
    bm = bmesh.new()
    bm.faces.new([bm.verts.new(turn @ V(x * r * 0.66, y * r * 0.15, 0)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    f.add(bm, "rubber", bones)


def _bolt(f, at, way, r, material, bones, washer="steel"):
    way = way.normalized()
    f.lathe(at, way, [(-0.002, r * 1.38), (r * 0.16, r * 1.38), (r * 0.22, r * 1.28), (r * 0.22, r * 0.8)], washer, bones, sides=12, closed=False)
    f.lathe(at + way * r * 0.2, turned_to(way).to_3x3() @ V(0, 0, 1), [(0, r), (r * 0.55, r), (r * 0.72, r * 0.82), (r * 0.72, 0)], material, bones, sides=6, closed=False)


def _knob(f, at, way, r, bones, turned, skirt="rubber", top="steel", mark="cream"):
    turn = turned_to(way) @ Matrix.Rotation(turned, 4, "Z")
    f.lathe(at, way, [(0, r), (r * 0.18, r), (r * 0.36, r * 0.80), (r * 1.02, r * 0.70), (r * 1.16, r * 0.60)], skirt, bones, sides=12, closed=False)
    f.lathe(at + way * r * 1.10, way, [(0, r * 0.62), (r * 0.10, r * 0.60), (r * 0.14, r * 0.50), (r * 0.14, 0)], top, bones, sides=12, closed=False)
    f.box(at + turn.to_3x3() @ V(0, r * 0.74, r * 0.62), (r * 0.16, r * 0.34, r * 0.95), mark, bones, bevel=0, turn=turn)


def _jewel(f, at, way, r, bones):
    """A lamp behind cut glass, in a ring."""
    f.lathe(at, way, [(0, r * 1.45), (r * 0.35, r * 1.40), (r * 0.55, r * 1.12), (r * 0.40, r * 0.95)], "brass", bones, sides=14, closed=False)
    f.lathe(at, way, [(r * 0.30, r), (r * 0.60, r * 0.92), (r * 0.95, r * 0.55), (r * 1.0, 0)], "lamp", bones, sides=8, closed=False)


def _spring(f, start, end, r, wire, turns, material, bones, around=11):
    turn = turned_to(end - start).to_3x3()
    long, count = (end - start).length, int(turns * around)
    way = [start + turn @ V(r * math.cos(2 * math.pi * i / around), r * math.sin(2 * math.pi * i / around), long * i / count) for i in range(count + 1)]
    f.tube(way, [wire] * len(way), material, bones, sides=5, up=turn @ V(0, 0, 1))


def _piston(f, start, end, r, bones):
    """A shock absorber: a tube, the rod that comes out of it, and an eye at each end."""
    way, long = (end - start).normalized(), (end - start).length
    f.lathe(start, way, [(0.004, r * 0.7), (0.008, r), (long * 0.50, r), (long * 0.50 + 0.002, r * 1.22), (long * 0.50 + 0.009, r * 1.22), (long * 0.50 + 0.011, r * 0.6)], "brass", bones, sides=14)
    f.rod(start + way * long * 0.5, end, r * 0.52, "steel", bones, sides=10, bevel=0)
    for at in (start, end):
        f.ball(at, r * 1.05, "dark", bones, detail=(8, 5))


class _Barrel:
    """Something round, on which other things lie."""

    def __init__(self, f, center, axis, outline, bones, front, out):
        self.f, self.center, self.axis, self.outline, self.bones = f, center, axis.normalized(), outline, bones
        self.x = (front - self.axis * front.dot(self.axis)).normalized()
        self.y = self.axis.cross(self.x)
        if self.y.dot(out) < 0:
            self.y = -self.y

    def skin(self, material, sides=40):
        self.f.lathe(self.center, self.axis, self.outline, material, self.bones, sides=sides)
        return self

    def on(self, along, a, up=0.0):
        """a: 0 is in front, and a right angle on the outside."""
        pairs = [p for p in zip(self.outline, self.outline[1:]) if p[1][0] > p[0][0]]
        (z0, r0), (z1, r1) = next((p for p in pairs if p[0][0] <= along <= p[1][0]), pairs[-1])
        r = r0 + (r1 - r0) * max(0, min(1, (along - z0) / (z1 - z0)))
        return self.center + self.axis * along + (self.x * math.cos(a) + self.y * math.sin(a)) * (r + up)

    def way(self, along, a):
        out = self.x * math.cos(a) + self.y * math.sin(a)
        up = self.on(along + 0.006, a) - self.on(along - 0.006, a)
        return (out - up * out.dot(up) / up.length_squared).normalized()

    def ring(self, along, high, up, material, sides=40, round_=0.0015):
        r = lambda z: (self.on(z, 0) - self.center - self.axis * z).length
        z0, z1 = along - high / 2, along + high / 2
        self.f.lathe(self.center, self.axis, [(z0 - round_ * 0.5, r(z0) - 0.001), (z0 + round_ * 0.5, r(z0) + up), (z1 - round_ * 0.5, r(z1) + up), (z1 + round_ * 0.5, r(z1) - 0.001)], material, self.bones, sides=sides, closed=False)

    def panel(self, z0, z1, a0, a1, up, material, n=7, rows=3, bones=None):
        """A piece of sheet metal that was bent around it."""
        grid = []
        step, turn = 0.0016, 0.0016 / max(0.02, (self.on((z0 + z1) / 2, 0) - self.center - self.axis * (z0 + z1) / 2).length)
        for i, z in enumerate([z0, z0 + step] + [z0 + (z1 - z0) * k / rows for k in range(1, rows)] + [z1 - step, z1]):
            angles = [a0, a0 + turn] + [a0 + (a1 - a0) * k / n for k in range(1, n)] + [a1 - turn, a1]
            grid.append([self.on(z, a, -0.0015 if i in (0, rows + 2) or j in (0, len(angles) - 1) else up) for j, a in enumerate(angles)])
        self.f.sheet(grid, material, self.bones, thickness=0, subdivide=0)

    def screw(self, along, a, r=0.0050, up=0.0, material="steel"):
        _screw(self.f, self.on(along, a, up), self.way(along, a), r, material, self.bones)

    def slots(self, z0, z1, a, count, long, material="rubber", high=0.0052):
        """Louvres: a lip of the metal above each dark gap."""
        for i in range(count):
            z = z0 + (z1 - z0) * i / max(1, count - 1)
            w = self.way(z, a)
            across = self.axis.cross(w).normalized()
            turn = Matrix((across, w.cross(across), w)).transposed().to_4x4()
            self.f.box(self.on(z, a, 0.0004), (long, high, 0.0030), material, self.bones, bevel=0, turn=turn)
            self.f.box(self.on(z - high * 0.62, a, 0.0014), (long * 1.06, high * 0.55, 0.0052), "steel", self.bones, bevel=0, turn=turn)

    def seam(self, a, z0, z1, steps=8):
        """Where the sheet meets itself."""
        way = [self.on(z0 + (z1 - z0) * i / steps, a, 0.0002) for i in range(steps + 1)]
        self.f.tube(way, [(0.0014, 0.0007)] * len(way), "rubber", self.bones, sides=4, up=self.y * math.cos(a) - self.x * math.sin(a))


# The body

def _corner(f, middle, half, r, sign, long, material):
    """A metal cap on the corner of a box, which is cut off straight."""
    bm = bmesh.new()
    out = 0.0024
    rings = [[Vector((p.x, p.y, p.z)) for p in ring] for ring in _case(-half[2] - out, half[2] + out, half[0] + out, half[1] + out, r + out, r + out, n=4, steps=4)]
    rows = [[bm.verts.new(p) for p in ring] for ring in rings]
    for a, b in zip(rows, rows[1:]):
        for i in range(len(a)):
            bm.faces.new((a[i], a[(i + 1) % len(a)], b[(i + 1) % len(a)], b[i]))
    bm.faces.new(rows[0]), bm.faces.new(rows[-1])
    way = Vector(sign).normalized()
    tip = Vector((sign[0] * half[0], sign[1] * half[1], sign[2] * half[2]))
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=tip - way * long, plane_no=way, clear_inner=True)
    rim = bmesh.ops.extrude_edge_only(bm, edges=[e for e in bm.edges if len(e.link_faces) == 1])["geom"]
    for v in rim:
        if isinstance(v, bmesh.types.BMVert):
            v.co -= Vector((sign[0], sign[1], sign[2])) * 0.0032
    bm.transform(_at(middle, FRONT))
    f.add(bm, material, "Chest_M")


def _chest(f, bones):
    """An amp, with its knobs over the speaker, and open at the back."""
    chest, shoulder, spine3 = bones["Chest_M"], bones["Shoulder_L"], bones["Spine3_M"]
    top, bottom = shoulder.z + 0.045, spine3.z - 0.05
    half = V(0.184, (top - bottom) / 2, 0.137)  # wide, high, deep
    middle = V(0, chest.y - 0.005, (top + bottom) / 2)
    place, C = _at(middle, FRONT), "Chest_M"
    at = lambda x, z, out=0.0: place @ V(x, z, out)
    n, r, edge = 11, 0.024, 0.020
    front = half.z
    hole_x, hole_z = half.x - 0.021, half.y - 0.020
    rows = _case(-front, front, half.x, half.y, r, edge, n=n, steps=4)
    rows += [_rect(front, hole_x, hole_z, 0.010, n=n), _rect(front - 0.020, hole_x, hole_z, 0.010, n=n)]
    _hull(f, place, rows, "tolex", C, ends=(True, False))
    piping = [place @ p for p in _rect(front + 0.0005, hole_x + 0.0025, hole_z + 0.0025, 0.012, n=4)]
    f.tube(piping + piping[:1], [0.0036] * (len(piping) + 1), "cream", C, sides=8, closed=False)
    for sx in (-1, 1):
        for sz in (-1, 1):
            for sy in (-1, 1):
                _corner(f, middle, (half.x, half.y, half.z), r, (sx, sz, sy), 0.036, "steel")
                for dx, dz, dy, way in ((0.030, 0.012, 0, V(0, 0, sy)), (0.012, 0.030, 0, V(0, 0, sy))):
                    _screw(f, at(sx * (half.x - dx), sz * (half.y - dz), sy * (front + 0.0024)), place.to_3x3() @ way, 0.0034, "brass", C)

    # The cloth, and the speaker that shakes behind a guard
    low, floor = 0.082, front - 0.013
    cloth = (low - hole_z) / 2, (low + hole_z) / 2
    speaker, big = V(0, cloth[0] + 0.006, floor), 0.102
    _hull(f, place, [_rect(floor, hole_x, cloth[1], 0.008, y=cloth[0], n=n), _round(floor, big - 0.004, y=speaker.y, n=n)], "grille", C, ends=(False, False))
    f.lathe(place @ speaker, V(0, -1, 0), [(-0.004, big + 0.002), (0.004, big + 0.002), (0.0065, big - 0.001), (0.0065, big - 0.010), (0.003, big - 0.013), (-0.004, big - 0.013)], "steel", C, sides=56, closed=False)
    f.lathe(place @ speaker, V(0, -1, 0), [(-0.002, big - 0.012), (0.003, big - 0.016), (0.0055, big - 0.021), (0.003, big - 0.026), (-0.003, big - 0.029), (-0.010, 0.064), (-0.011, 0.062), (-0.0105, 0.060), (-0.020, 0.046), (-0.021, 0.044), (-0.0205, 0.042), (-0.028, 0.030)], "paper", C, sides=48, closed=False)
    f.lathe(place @ speaker, V(0, -1, 0), [(-0.028, 0.033), (-0.021, 0.031), (-0.012, 0.025), (-0.006, 0.014), (-0.0045, 0.0)], "brass", C, sides=32, closed=False)
    for i in range(8):
        a = 2 * math.pi * (i + 0.5) / 8
        _screw(f, at(math.sin(a) * (big - 0.0055), speaker.y + math.cos(a) * (big - 0.0055), floor + 0.006), V(0, -1, 0), 0.0042, "dark", C)
    for radius, lift in ((0.030, 0.0145), (0.054, 0.0135), (0.077, 0.0115)):
        loop = [at(radius * math.cos(a), speaker.y + radius * math.sin(a), floor + lift) for a in [2 * math.pi * k / 28 for k in range(29)]]
        f.tube(loop, [0.0017] * 29, "steel", C, sides=5, closed=False)
    for a in (math.pi / 4, 3 * math.pi / 4):
        arm = [at(d * math.cos(a), speaker.y + d * math.sin(a), floor + 0.0155 - 0.009 * (abs(d) / 0.092) ** 2) for d in (-0.094, -0.06, -0.03, 0, 0.03, 0.06, 0.094)]
        f.tube(arm, [(0.0038, 0.0014)] * 7, "steel", C, sides=6)

    # Knobs, a lamp, a switch and a socket on a plate of steel
    panel = V(0, 0.119, floor + 0.004)
    _plate(f, _at(place @ panel, FRONT), (hole_x * 2 - 0.004, 0.062, 0.004), "steel", C, r=0.004)
    f.box(at(0, low + 0.002, floor + 0.004), (hole_x * 2, 0.014, 0.007), "cream", C, bevel=0.002)
    for i in range(5):
        x = -0.106 + 0.043 * i
        for k in range(7):
            a = -2.2 + 4.4 * k / 6
            f.box(at(x + 0.0185 * math.sin(a), 0.119 + 0.0185 * math.cos(a), panel.z + 0.0042), (0.0018, 0.0008, 0.0052), "rubber", C, bevel=0, turn=Matrix.Rotation(a, 4, "Y"))
        _knob(f, at(x, 0.119, panel.z + 0.004), V(0, -1, 0), 0.0145, C, (1.9, -0.6, -1.1, -2.1, 0.4)[i])
    _jewel(f, at(0.117, 0.127, panel.z + 0.004), V(0, -1, 0), 0.0105, C)
    f.lathe(at(-0.146, 0.119, panel.z + 0.004), V(0, -1, 0), [(0, 0.0085), (0.005, 0.0085), (0.006, 0.0070), (0.006, 0.0042), (0.001, 0.0040), (0.001, 0)], "brass", C, sides=6, closed=False)
    f.lathe(at(0.146, 0.119, panel.z + 0.004), V(0, -1, 0), [(0, 0.0075), (0.004, 0.0075), (0.005, 0.005)], "brass", C, sides=6, closed=False)
    f.rod(at(0.146, 0.119, panel.z + 0.006), at(0.146, 0.130, panel.z + 0.021), 0.0022, "steel", C, sides=8, end_radius=0.0038)
    for x in (-0.156, 0.156):
        for z in (0.096, 0.142):
            _screw(f, at(x, z, panel.z + 0.004), V(0, -1, 0), 0.0036, "dark", C)

    # His name, on a plate that sits over the lower edge
    plate = _at(at(0, -hole_z + 0.001, front + 0.002), FRONT)
    _plate(f, plate, (0.158, 0.041, 0.0050), "rubber", C, r=0.005)
    rim = [plate @ p for p in _rect(0.0052, 0.0745, 0.0165, 0.004, n=2)]
    f.tube(rim + rim[:1], [0.0011] * (len(rim) + 1), "brass", C, sides=5, closed=False)
    f.text("PROTO 01", plate @ V(0, -0.0005, 0.0058), 0.0300, "letters", C, FRONT, depth=0.0014)
    for x in (-0.0685, 0.0685):
        _screw(f, plate @ V(x, 0, 0.005), V(0, -1, 0), 0.0034, "steel", C)

    # A handle on each side
    for s in (-1, 1):
        turn = Matrix.Rotation(s * math.pi / 2, 4, "Z") @ FRONT
        side = lambda x, z, out: V(s * (half.x + out), middle.y + x, middle.z + z)
        _plate(f, _at(side(0, -0.080, 0), turn), (0.130, 0.056, 0.003), "dark", C, r=0.008)
        f.tube([side(-0.046, -0.080, 0.002), side(-0.043, -0.080, 0.013), side(0.043, -0.080, 0.013), side(0.046, -0.080, 0.002)], [(0.0085, 0.0055)] * 4, "rubber", C, sides=6, smooth_path=2, up=V(0, 0, 1))
        for x in (-0.057, 0.057):
            for z in (-0.060, -0.100):
                _screw(f, side(x, z, 0.003), V(s, 0, 0), 0.0036, "steel", C)

    # Behind: a board with a window in it, valves in a cage, a transformer, and sockets
    back = _at(middle + V(0, half.z, 0), BEHIND)
    rear = lambda x, z, out=0.0: back @ V(x, z, out)
    away = V(0, 1, 0)
    _plate(f, _at(rear(0, 0.108), BEHIND), (0.306, 0.066, 0.006), "cream", C, r=0.004)
    _plate(f, _at(rear(0, -0.104), BEHIND), (0.306, 0.076, 0.006), "cream", C, r=0.004)
    _plate(f, _at(rear(0, 0.008), BEHIND), (0.306, 0.132, 0.003), "rubber", C, r=0.004)
    for x in (-0.143, 0, 0.143):
        for z in (0.131, -0.133):
            _screw(f, rear(x, z, 0.006), away, 0.0046, "steel", C)
    for i in range(9):
        f.box(rear(-0.096 + 0.024 * i, 0.108, 0.006), (0.010, 0.0025, 0.034), "rubber", C, bevel=0)
    _hull(f, _at(rear(0.018, -0.052, 0.034), Matrix.Identity(4)), _case(-0.013, 0.013, 0.118, 0.032, 0.006, 0.003, n=3, steps=2), "steel", C)
    for x in (-0.066, -0.012, 0.042):
        foot = rear(x, -0.038, 0.034)
        f.lathe(foot, V(0, 0, 1), [(0, 0.0215), (0.014, 0.0215), (0.016, 0.0185)], "brass", C, sides=20)
        f.lathe(foot + V(0, 0, 0.015), V(0, 0, 1), [(0, 0.0160), (0.006, 0.0190), (0.014, 0.0195), (0.060, 0.0195)], "lamp", C, sides=18, closed=False)
        f.lathe(foot + V(0, 0, 0.026), V(0, 0, 1), [(0, 0.0200), (0.001, 0.0215), (0.031, 0.0215), (0.032, 0.0200)], "dark", C, sides=18, closed=False)
        f.lathe(foot + V(0, 0, 0.072), V(0, 0, 1), [(0, 0.0196), (0.010, 0.0180), (0.018, 0.0125), (0.022, 0.0050), (0.028, 0.0030), (0.029, 0)], "steel", C, sides=18, closed=False)
        for k in range(4):  # the plates have ribs
            a = math.pi / 4 + k * math.pi / 2
            f.rod(foot + V(math.cos(a) * 0.0215, math.sin(a) * 0.0215, 0.022), foot + V(math.cos(a) * 0.0215, math.sin(a) * 0.0215, 0.062), 0.0022, "steel", C, sides=6, bevel=0)
    f.box(rear(0.104, 0.000, 0.032), (0.050, 0.046, 0.066), "dark", C, bevel=0.003)
    for z in (-0.021, 0.021):
        f.box(rear(0.104, z, 0.032), (0.060, 0.054, 0.012), "steel", C, bevel=0.002)
    f.text("230 V", rear(0.104, 0.0, 0.0555), 0.017, "brass", C, BEHIND, depth=0.0010)
    for x in (-0.126, -0.093, -0.039, 0.015, 0.069):
        way = [rear(x, -0.054, 0.050), rear(x, -0.048, 0.074), rear(x, 0.070, 0.074), rear(x, 0.076, 0.004)]
        f.tube(way, [0.0030] * 4, "steel", C, sides=5, smooth_path=1, up=V(1, 0, 0))
    for z in (-0.030, 0.045):
        way = [rear(-0.126, z, 0.004), rear(-0.126, z, 0.0745), rear(0.069, z, 0.0745), rear(0.069, z, 0.004)]
        f.tube(way, [0.0026] * 4, "steel", C, sides=6, smooth_path=1, up=V(0, 0, 1))
    for i, x in enumerate((-0.118, -0.086, -0.054)):
        f.lathe(rear(x, -0.104, 0.005), away, [(0, 0.0120), (0.003, 0.0120), (0.003, 0.0085), (0.009, 0.0085), (0.010, 0.0070), (0.010, 0.0042), (0.004, 0.0040), (0.004, 0)], "brass" if i else "steel", C, sides=12, closed=False)
    f.text("HIGH VOLTAGE", rear(0.055, -0.104, 0.0065), 0.0215, "dark", C, BEHIND, depth=0.0008)


def _middle(f, bones):
    """Bellows for a belly, a belt with a buckle, and the hose that is his neck."""
    root, chest, spine3, neck, head, hip, shoulder = (bones[n] for n in ("Root_M", "Chest_M", "Spine3_M", "Neck_M", "Head_M", "Hip_L", "Shoulder_L"))
    bottom, top = spine3.z - 0.05, shoulder.z + 0.045
    low, high = root.z + 0.035, bottom + 0.012
    folds, outline = 6, []
    for i in range(folds):
        for part, r in ((0.00, 0.099), (0.34, 0.120), (0.52, 0.1225), (0.70, 0.120)):
            t = (i + part) / folds
            outline.append(((high - low) * t, r + 0.016 * (2 * t - 1) ** 2))
    outline.append((high - low, 0.114))
    spine = f.along("Root_M", "Spine1_M", "Spine2_M", "Spine3_M", "Chest_M")
    middle = V(0, (root.y + chest.y) / 2, low)
    f.lathe(middle, V(0, 0, 1), outline, "rubber", spine, sides=40, squash=0.82)
    for z, bone, r in ((high - 0.014, "Chest_M", 0.119), (low + 0.012, "Root_M", 0.121)):  # hose clamps
        f.lathe(V(0, middle.y, z), V(0, 0, 1), [(-0.007, r - 0.004), (-0.007, r + 0.003), (0.007, r + 0.003), (0.007, r - 0.004)], "steel", bone, sides=40, squash=0.84, closed=False)
        f.box(V(0.058, middle.y - r * 0.745, z), (0.030, 0.016, 0.014), "dark", bone, bevel=0.002, turn=Matrix.Rotation(0.42, 4, "Z"))
        _screw(f, V(0.075, middle.y - r * 0.705, z), V(1, 0.35, 0), 0.0055, "brass", bone)
    for s in (-1, 1):  # cables from the amp to the hips, which hang with some slack
        for k, material in enumerate(("wire", "rubber")):
            y = middle.y + 0.050 + 0.016 * k
            way = [V(s * 0.092, y, high + 0.02), V(s * 0.120, y + 0.012, high - 0.02), V(s * (0.150 - 0.010 * k), y + 0.020, (high + low) / 2 + 0.01), V(s * 0.128, y + 0.010, low + 0.03), V(s * 0.108, y, low)]
            f.tube(way, [0.0060 - 0.001 * k] * 5, material, spine, sides=6, smooth_path=2, up=V(0, 1, 0))

    # Hips
    R = "Root_M"
    pelvis = V(0, root.y, root.z - 0.015)
    wide, deep = hip.x + 0.066, 0.097
    _hull(f, _at(pelvis, Matrix.Identity(4)), _case(-0.058, 0.040, wide * 0.90, deep * 0.93, 0.030, 0.018, n=5, steps=3, taper=1.10, seams=(-0.012,)), "paint", R)
    _hull(f, _at(pelvis, Matrix.Identity(4)), _case(0.036, 0.071, wide + 0.012, deep + 0.006, 0.034, 0.006, n=5, steps=2), "dark", R)
    belt = pelvis + V(0, -deep - 0.006, 0.0535)
    for i, x in enumerate((-0.140, -0.105, -0.070, 0.070, 0.105, 0.140)):
        f.lathe(belt + V(x if abs(x) < 0.12 else math.copysign(0.128, x), 0, 0), V(0, -1, 0), [(0, 0.0095), (0.0025, 0.0095), (0.0035, 0.008), (0.0035, 0.0052), (0.0005, 0.005), (0.0005, 0)], "steel", R, sides=14, closed=False)
    f.lathe(belt, V(0, -1, 0), [(0, 0.044), (0.007, 0.044), (0.010, 0.041), (0.010, 0.034), (0.007, 0.031), (0.007, 0)], "brass", R, sides=8, closed=False)
    f.lathe(belt + V(0, -0.006, 0), V(0, -1, 0), [(0, 0.022), (0.006, 0.021), (0.008, 0.017), (0.008, 0.0085), (0.002, 0.008), (0.002, 0)], "steel", R, sides=6, closed=False)  # the largest nut that he could find
    for i in range(8):
        a = 2 * math.pi * (i + 0.5) / 8
        f.ball(belt + V(0.0365 * math.sin(a), -0.010, 0.0365 * math.cos(a)), 0.0026, "steel", R, detail=(6, 5))
    front = pelvis.y - deep * 0.955
    for s in (-1, 1):
        for k in range(4):
            x = s * (0.062 + 0.017 * k)
            f.box(V(x, front - 0.0010, pelvis.z + 0.010), (0.0075, 0.006, 0.028), "rubber", R, bevel=0.0008, segments=1)
        _screw(f, V(s * 0.040, front + 0.004, pelvis.z - 0.030), V(0, -1, -0.15), 0.0050, "steel", R)
        _screw(f, V(s * 0.115, front + 0.004, pelvis.z - 0.030), V(0, -1, -0.15), 0.0050, "steel", R)
        side = V(s * (wide * 0.985), pelvis.y, pelvis.z - 0.004)
        _bolt(f, side, V(s, 0, 0), 0.018, "brass", R)
        rear = pelvis + V(s * 0.075, deep * 0.95, 0.006)
        _plate(f, _at(rear, BEHIND), (0.080, 0.050, 0.005), "steel", R, r=0.005)
        for x in (-0.032, 0.032):
            _screw(f, rear + V(x, 0.005, 0.017), V(0, 1, 0), 0.0036, "brass", R)
    _hull(f, _at(pelvis + V(0, -0.012, 0), Matrix.Identity(4)), _case(-0.098, -0.040, 0.044, 0.068, 0.020, 0.016, n=4, steps=3, taper=1.18), "dark", R)
    _bolt(f, pelvis + V(0, -0.0815, -0.066), V(0, -1, -0.12), 0.011, "steel", R, washer="brass")

    # Neck
    base = V(0, neck.y, top - 0.004)
    lean = V(0, head.y - 0.012 - neck.y, 0.138)
    long, turn, up = 0.136, f.along("Chest_M", "Neck_M", "Head_M"), lean.normalized()
    f.lathe(base, V(0, 0, 1), [(0, 0.078), (0.007, 0.078), (0.010, 0.074), (0.010, 0.064), (0.016, 0.062), (0.026, 0.060), (0.028, 0.056)], "dark", "Chest_M", sides=40, closed=False)
    for i in range(6):
        a = 2 * math.pi * (i + 0.5) / 6
        _screw(f, base + V(math.sin(a) * 0.070, -math.cos(a) * 0.070, 0.0095), V(0, 0, 1), 0.0048, "steel", "Chest_M")
    outline, ribs = [], 7
    for i in range(ribs):
        outline += [(long * (i + part) / ribs, r) for part, r in ((0.0, 0.0425), (0.32, 0.0530), (0.52, 0.0548), (0.72, 0.0530))]
    f.lathe(base + V(0, 0, 0.012), up, outline, "rubber", turn, sides=32)
    f.lathe(base + V(0, 0, 0.026), up, [(0, 0.050), (0, 0.058), (0.013, 0.058), (0.013, 0.050)], "steel", "Chest_M", sides=32, closed=False)
    f.box(base + V(0.030, -0.053, 0.034), (0.026, 0.013, 0.012), "dark", "Chest_M", bevel=0.002, turn=Matrix.Rotation(0.5, 4, "Z"))
    for s, material in ((-1, "wire"), (1, "cream"), (0.55, "wire")):
        way = [base + V(s * 0.052, 0.030, 0.006), base + V(s * 0.075, 0.040, 0.040), base + V(s * 0.078, 0.034, 0.085), base + V(s * 0.055, 0.020, 0.135)]
        f.tube(way, [0.0048] * 4, material, turn, sides=6, smooth_path=2, up=V(0, 1, 0))


def _head(f, head):
    """An old television. The tube lies deep in a frame, and bulges."""
    H = "Head_M"
    middle = V(0, head.y - 0.018, head.z + 0.086)
    place = _at(middle, FRONT)
    half, deep, n = (0.174, 0.139), 0.122, 6
    at = lambda x, z, out=0.0: place @ V(x, z, deep + out)
    gx, gz = GLASS.x, GLASS.z - 0.086
    rows = _case(-deep, deep, *half, 0.034, 0.016, n=n, steps=4, seams=(-0.020, 0.074), deep=0.0030)
    hole = (HALF[0] + 0.016, HALF[1] + 0.015)
    rows += [_rect(deep, *hole, 0.032, gx, gz, n=n), _rect(deep - 0.030, *hole, 0.032, gx, gz, n=n)]
    _hull(f, place, rows, "cream", H, ends=(True, False))
    trim = lambda z, more, r: _rect(deep + z, HALF[0] + more, HALF[1] + more * 0.95, r, gx, gz, n=n)
    _hull(f, place, [trim(-0.002, 0.0205, 0.036), trim(0.004, 0.0205, 0.036), trim(0.0062, 0.0180, 0.034), trim(0.0050, 0.0148, 0.032), trim(0.001, 0.0140, 0.031)], "brass", H, ends=(False, False))
    _hull(f, place, [trim(-0.002, 0.0150, 0.032), trim(0.0030, 0.0135, 0.031), trim(0.0030, 0.0095, 0.028), trim(-0.004, 0.0040, 0.026), trim(-0.017, -0.0015, 0.024)], "dark", H, ends=(False, False))
    grid = []
    for i in range(15):
        v, row = i / 7 - 1, []
        for j in range(17):
            u = j / 8 - 1
            x, z = u * math.sqrt(1 - 0.085 * v * v), v * math.sqrt(1 - 0.085 * u * u)  # the sides of a tube are round too
            row.append(at(gx + x * HALF[0] * 1.035, gz + z * HALF[1] * 1.035, 0.004 - 0.0105 * (x * x + z * z)))
        grid.append(row)
    f.sheet(grid, "eye", H, thickness=0, subdivide=0, sharp=80)

    # The controls: a channel, a volume that goes to eleven, a speaker and a lamp
    right = gx + HALF[0] + 0.0205
    x = (right + half[0]) / 2 - 0.002
    for z, turned in ((0.082, 0.7), (0.030, -1.2)):
        spot = at(x, z)
        f.lathe(spot, V(0, -1, 0), [(0, 0.0255), (0.003, 0.0255), (0.004, 0.0240), (0.004, 0.0190)], "dark", H, sides=28, closed=False)
        f.lathe(spot, V(0, -1, 0), [(0.003, 0.0185), (0.010, 0.0185), (0.011, 0.0165), (0.019, 0.0155), (0.021, 0.0135), (0.021, 0)], "brass", H, sides=28, closed=False)
        turn = Matrix.Rotation(turned, 4, "Y")
        f.box(spot + V(0, -0.0225, 0), (0.0065, 0.008, 0.029), "dark", H, bevel=0.0015, segments=1, turn=turn)
        f.box(spot + turn.to_3x3() @ V(0, -0.0268, 0.0085), (0.0022, 0.0012, 0.0090), "cream", H, bevel=0, turn=turn)
        for k in range(10):
            a = -2.5 + 5.0 * k / 9
            f.box(spot + V(0.0218 * math.sin(a), -0.0042, 0.0218 * math.cos(a)), (0.0015, 0.0008, 0.0038), "cream", H, bevel=0, turn=Matrix.Rotation(a, 4, "Y"))
    _plate(f, _at(at(x, -0.052), FRONT), (0.047, 0.076, 0.0020), "dark", H, r=0.005)
    for i in range(7):
        f.box(at(x, -0.080 + 0.0094 * i, 0.0030), (0.037, 0.0040, 0.0044), "steel", H, bevel=0.0008, segments=1)
    _jewel(f, at(x, -0.111, 0.0), V(0, -1, 0), 0.0062, H)
    f.box(at(gx, -0.1235, -0.0020), (0.116, 0.0090, 0.0175), "rubber", H, bevel=0.002)
    f.text("PROTELLO", at(gx, -0.1235, 0.0028), 0.0165, "letters", H, FRONT, depth=0.0008)
    for sx, sz in ((-1, -1), (-1, 1), (1, 1), (1, -1)):
        _screw(f, at(sx * (half[0] - 0.0135), sz * (half[1] - 0.0115), -0.0005), V(0, -1, 0), 0.0046, "steel", H)

    # On the sides: ears that are knobs, gaps for the heat, and a plate where something once went through
    for s in (-1, 1):
        out, side = V(s, 0, 0), lambda y, z: V(s * half[0], middle.y + y, middle.z + z)
        ear = _Barrel(f, side(0.040, 0.0), out, [(-0.004, 0.050), (0.006, 0.050), (0.010, 0.046), (0.010, 0.040), (0.007, 0.039), (0.007, 0.036), (0.018, 0.034), (0.022, 0.030), (0.022, 0.018), (0.018, 0.016)], H, V(0, -1, 0), V(0, 0, 1)).skin("paint", 36)
        _bolt(f, side(0.040, 0.0) + out * 0.019, out, 0.0125, "brass", H)
        for k in range(6):
            a = 2 * math.pi * (k + 0.5) / 6
            _screw(f, side(0.040 + 0.0445 * math.cos(a), 0.0445 * math.sin(a)) + out * 0.0072, out, 0.0036, "steel", H)
        for k in range(6):
            f.box(side(0.040, 0.078 + 0.0075 * k), (0.004, 0.084, 0.0036), "rubber", H, bevel=0)
        turn = Matrix.Rotation(s * math.pi / 2, 4, "Z") @ FRONT
        _plate(f, _at(side(-0.055, -0.078 if s > 0 else 0.062), turn @ Matrix.Rotation(0.06 * s, 4, "Z")), (0.058, 0.066, 0.0024), "steel", H, r=0.003)
        for dy in (-0.023, 0.023):
            for dz in (-0.027, 0.027):
                _screw(f, side(-0.055 + dy, (-0.078 if s > 0 else 0.062) + dz) + out * 0.0024, out, 0.0036, "brass", H)

    # Behind: the hump of the tube, with gaps, screws and the cable
    back = _at(middle + V(0, deep, 0), BEHIND)
    _hull(f, back, [_rect(-0.004, 0.142, 0.112, 0.022), _rect(0.004, 0.142, 0.112, 0.022), _rect(0.008, 0.138, 0.108, 0.022), _rect(0.030, 0.112, 0.088, 0.024), _rect(0.034, 0.108, 0.084, 0.024), _rect(0.036, 0.104, 0.080, 0.022), _rect(0.062, 0.070, 0.058, 0.020), _rect(0.068, 0.064, 0.052, 0.018)], "dark", H, ends=(False, True))
    for s in (-1, 1):
        for z in (-0.098, 0.098):
            _screw(f, back @ V(s * 0.128, z, 0.006), V(0, 1, 0), 0.0052, "steel", H)
    for i in range(6):
        f.box(back @ V(0, -0.034 + 0.0135 * i, 0.068), (0.094, 0.004, 0.0060), "rubber", H, bevel=0)
        f.box(back @ V(0, -0.0285 + 0.0135 * i, 0.069), (0.098, 0.006, 0.0036), "steel", H, bevel=0.001, segments=1)
    f.lathe(back @ V(0.086, -0.070, 0.016), V(0, 1, 0), [(0, 0.013), (0.016, 0.012), (0.022, 0.007)], "rubber", H, sides=14)
    neck, chest = f.bones["Neck_M"], f.bones["Chest_M"]
    way = [back @ V(0.086, -0.070, 0.030), back @ V(0.088, -0.085, 0.062), back @ V(0.074, -0.150, 0.070), V(-0.070, chest.y + 0.165, neck.z + 0.030), V(-0.078, chest.y + 0.150, neck.z - 0.050), V(-0.078, chest.y + 0.130, neck.z - 0.085)]
    f.tube(way, [0.0068] * 6, "rubber", f.along("Chest_M", "Neck_M", H), sides=6, smooth_path=2, up=V(1, 0, 0))

    # Rabbit ears, one of them bent and mended.
    foot = middle + V(0, 0.030, half[1] - 0.003)
    f.lathe(foot, V(0, 0, 1), [(0, 0.056), (0.006, 0.056), (0.010, 0.052), (0.014, 0.046), (0.028, 0.032), (0.034, 0.016), (0.036, 0)], "dark", H, sides=32, closed=False)
    f.lathe(foot + V(0, 0, 0.0145), V(0, 0, 1), [(0, 0.0465), (0.003, 0.0465), (0.0035, 0.0420)], "brass", H, sides=32, closed=False)
    for i in range(5):
        for s in (-1, 1):
            f.box(middle + V(s * (0.076 + 0.013 * i), 0.020, half[1] + 0.0002), (0.0055, 0.110, 0.003), "rubber", H, bevel=0)
    for s, points in ((1, [V(0.014, 0, 0.024), V(0.075, 0.010, 0.120), V(0.145, 0.020, 0.235)]), (-1, [V(-0.014, 0, 0.024), V(-0.066, 0.010, 0.118), V(-0.074, 0.002, 0.146), V(-0.160, -0.020, 0.192)])):
        points = [foot + p for p in points]
        f.ball(points[0], 0.0115, "brass", H, detail=(14, 10))
        for i, (a, b) in enumerate(zip(points, points[1:])):
            f.rod(a, b, 0.0056 - 0.0012 * i, "steel", H, sides=10, bevel=0)
            f.lathe(b, b - a, [(-0.007, 0.0052 - 0.001 * i), (-0.006, 0.0070 - 0.001 * i), (0.001, 0.0070 - 0.001 * i), (0.002, 0.0040)], "brass", H, sides=10)
        f.lathe(points[-1] - (points[-1] - points[-2]).normalized() * 0.004, points[-1] - points[-2], [(0, 0.006), (0.004, 0.0120), (0.012, 0.0150), (0.020, 0.0125), (0.026, 0.0060), (0.027, 0)], "lamp", H, sides=12)
    f.tube([foot + V(-0.052, 0.008, 0.094), foot + V(-0.066, 0.010, 0.118), foot + V(-0.0745, 0.002, 0.146), foot + V(-0.100, -0.005, 0.160)], [0.0072] * 4, "wire", H, sides=8, smooth_path=1)  # tape


# The limbs

def _arm(f, bones, side):
    shoulder, elbow, wrist = (bones.side(n, side) for n in ("Shoulder", "Elbow", "Wrist"))
    upper, lower = f"Shoulder_{side}", f"Elbow_{side}"
    down, along = (elbow - shoulder).normalized(), (wrist - elbow).normalized()
    s = 1 if side == "L" else -1
    out, front, long = V(s, 0, 0), V(0, -1, 0), (elbow - shoulder).length
    chest = "Chest_M"
    f.lathe(shoulder - out * 0.030, out, [(0, 0.058), (0.010, 0.058), (0.014, 0.052), (0.014, 0.040)], "steel", chest, sides=28, closed=False)
    f.ball(shoulder, 0.060, "rubber", upper, detail=(15, 10))

    # Half a shell hangs over the shoulder.
    axis = out * 0.75 + V(0, 0, 1)
    dome = _Barrel(f, shoulder + out * 0.004 - down * 0.012, axis, [(-0.018, 0.088), (-0.022, 0.092), (-0.020, 0.0975), (0.000, 0.1010), (0.008, 0.1010), (0.0102, 0.0982), (0.0124, 0.1000), (0.030, 0.0945), (0.044, 0.0850), (0.058, 0.0710), (0.068, 0.0560), (0.076, 0.0380), (0.079, 0.0260), (0.080, 0)], upper, front, out).skin("paint", 48)
    dome.ring(-0.0125, 0.011, 0.0022, "steel", sides=48)
    dome.ring(0.0400, 0.0085, 0.0012, "cream", sides=48, round_=0.0007)
    for i in range(10):
        dome.screw(0.0245, 2 * math.pi * (i + 0.5) / 10, 0.0044)
    _bolt(f, dome.center + dome.axis * 0.0785, axis, 0.0135, "brass", upper)
    dome.panel(0.049, 0.066, -0.55, 0.35, 0.0016, "steel", n=6, rows=2)

    # The arm is a sleeve, and the shock absorber of a motorcycle that comes out of it.
    f.rod(shoulder + down * 0.03, elbow - down * 0.03, 0.0185, "steel", upper, sides=20)
    a, b = long * 0.25, long * 0.585
    sleeve = _Barrel(f, shoulder, down, [(a, 0.040), (a, 0.0475), (a + 0.004, 0.0510), (a + 0.024, 0.0550), (a + 0.0263, 0.0525), (a + 0.0286, 0.0555), (b - 0.022, 0.0545), (b - 0.004, 0.0510), (b, 0.0475), (b, 0.030)], upper, front, out).skin("paint", 36)
    sleeve.ring(b - 0.012, 0.010, 0.0025, "steel", sides=36)
    for angle in (0.5, 2.1, 3.6, 5.2):
        sleeve.screw(a + 0.013, angle, 0.0040)
    sleeve.panel(a + 0.034, b - 0.022, 0.35, 1.45, 0.0018, "dark", n=5, rows=2)
    sleeve.slots(a + 0.041, b - 0.028, 0.90, 3, 0.036, high=0.0042)
    c, d = long * 0.60, long * 0.835
    f.lathe(shoulder, down, [(d - 0.004, 0.024), (d - 0.004, 0.0385), (d + 0.003, 0.0385), (d + 0.006, 0.030)], "dark", upper, sides=28, closed=False)
    _spring(f, shoulder + down * c, shoulder + down * (d - 0.006), 0.0305, 0.0052, 4.0, "brass", upper)

    # The elbow bends to the front, so its pin stands across both.
    pin = down.cross(front).normalized()
    fork = Matrix((pin.cross(down).normalized(), pin, down)).transposed().to_4x4()
    f.lathe(elbow - pin * 0.030, pin, [(0, 0.030), (0.004, 0.0355), (0.026, 0.0365), (0.028, 0.0340), (0.032, 0.0340), (0.034, 0.0365), (0.056, 0.0355), (0.060, 0.030)], "rubber", lower, sides=28)
    for t in (-1, 1):
        cheek = [_rect(z, w, 0.0055, 0.003, n=2) for z, w in ((-0.052, 0.018), (-0.040, 0.0225), (-0.005, 0.0235), (0.010, 0.0215), (0.020, 0.0140), (0.0235, 0.0060))]
        _hull(f, _at(elbow + pin * t * 0.0365, fork), cheek, "paint", upper)
        _bolt(f, elbow + pin * t * 0.042, pin * t, 0.0125, "brass", upper)
    f.lathe(shoulder, down, [(long - 0.056, 0.030), (long - 0.056, 0.0415), (long - 0.048, 0.0425), (long - 0.044, 0.030)], "dark", upper, sides=24)

    # Two cables go past the elbow on the outside of the bend.
    bend = f.bend(upper, lower, f"Wrist_{side}", reach=0.07)
    behind = -front
    for k, material in enumerate(("wire", "rubber")):
        off = pin * (0.012 - 0.024 * k)
        way = [shoulder + down * (b - 0.006) + behind * 0.046 + off, shoulder + down * (b + 0.030) + behind * 0.062 + off, elbow - down * 0.03 + behind * 0.066 + off, elbow + along * 0.030 + behind * 0.064 + off, elbow + along * 0.075 + behind * 0.054 + off]
        f.tube(way, [0.0058 - 0.0008 * k] * 5, material, bend, sides=6, smooth_path=2, up=pin)

    # The forearm was a flask for coffee.
    reach = (wrist - elbow).length
    a, b = 0.044, reach * 0.735
    flask = _Barrel(f, elbow, along, [(a + 0.004, 0.030), (a, 0.036), (a, 0.0440), (a + 0.004, 0.0500), (a + 0.018, 0.0580), (a + 0.0203, 0.0562), (a + 0.0226, 0.0605), (a + 0.050, 0.0675), (a + 0.066, 0.0690), (a + 0.090, 0.0665), (b - 0.028, 0.0600), (b - 0.0257, 0.0565), (b - 0.0234, 0.0585), (b - 0.006, 0.0525), (b, 0.0475), (b, 0.034), (b - 0.006, 0.030)], lower, front, out).skin("cream", 44)
    flask.ring(a + 0.0365, 0.013, 0.0024, "paint", sides=44)
    flask.ring(b - 0.012, 0.008, 0.0020, "steel", sides=44)
    for i in range(6):
        flask.screw(a + 0.010, 2 * math.pi * (i + 0.5) / 6, 0.0040)
    flask.seam(-2.5, a + 0.045, b - 0.030)
    flask.slots(a + 0.058, a + 0.092, -1.35, 4, 0.034)
    a0, a1, z0, z1 = 0.55, 1.75, a + 0.052, b - 0.036
    flask.panel(z0, z1, a0, a1, 0.0028, "dark", n=7, rows=2)
    for z in (z0 + 0.006, z1 - 0.006):
        for angle in (a0 + 0.09, a1 - 0.09):
            flask.screw(z, angle, 0.0032, up=0.0028)
    z, angle = (z0 + z1) / 2, (a0 + a1) / 2
    way = flask.way(z, angle)
    if side == "L":  # how loud he is
        spot = flask.on(z, angle, 0.002)
        turn = turned_to(way).to_3x3()
        f.lathe(spot, way, [(0, 0.0235), (0.006, 0.0235), (0.008, 0.0215), (0.0065, 0.0190)], "brass", lower, sides=28, closed=False)
        f.lathe(spot, way, [(0.0050, 0.0200), (0.0052, 0)], "dial", lower, sides=24, closed=False)
        for k in range(7):
            q = -1.2 + 2.4 * k / 6
            f.box(spot + turn @ V(0.0150 * math.sin(q), 0.0150 * math.cos(q), 0.0056), (0.0014, 0.0045, 0.0008), "rubber", lower, bevel=0, turn=(turn.to_4x4() @ Matrix.Rotation(-q, 4, "Z")))
        f.box(spot + turn @ V(0.0045, 0.0045, 0.0062), (0.0016, 0.0190, 0.0010), "wire", lower, bevel=0, turn=(turn.to_4x4() @ Matrix.Rotation(-0.8, 4, "Z")))
        f.ball(spot + way * 0.0058, 0.0030, "dark", lower, detail=(8, 6))
    else:  # and sockets, two of them joined by a short cable
        spots = [flask.on(z + dz, angle + da, 0.0028) for dz in (-0.010, 0.010) for da in (-0.32, 0.0, 0.32)]
        for spot in spots:
            f.lathe(spot, way, [(0, 0.0072), (0.003, 0.0072), (0.004, 0.0060), (0.004, 0.0035), (0.001, 0.0032), (0.001, 0)], "brass", lower, sides=10, closed=False)
        ends = spots[0], spots[5]
        for spot in ends:
            f.rod(spot, spot + way * 0.018, 0.0055, "rubber", lower, sides=10)
        f.tube([ends[0] + way * 0.017, ends[0] + way * 0.032, (ends[0] + ends[1]) / 2 + way * 0.040, ends[1] + way * 0.032, ends[1] + way * 0.017], [0.0034] * 5, "wire", lower, sides=6, smooth_path=2)

    # A sleeve of rubber, and the ring that his hand is screwed on with
    outline = []
    for i in range(4):
        outline += [((i + part) * 0.0125, r) for part, r in ((0.0, 0.0265), (0.30, 0.0325), (0.62, 0.0325))]
    f.lathe(elbow + along * (b - 0.004), along, outline + [(0.050, 0.0265)], "rubber", f.bend(lower, f"Wrist_{side}"), sides=22)
    f.lathe(wrist - along * 0.026, along, [(0, 0.028), (0.002, 0.0375), (0.007, 0.0385), (0.008, 0.0360), (0.012, 0.0360), (0.013, 0.0385), (0.019, 0.0375), (0.022, 0.028)], "steel", lower, sides=28)


def _hand(f, bones, side):
    """A machine's hand: boxes on pins, with a plate over the back of it."""
    hand, wrist = f"Wrist_{side}", bones.side("Wrist", side)
    fingers = {n: [bones[f"{n}Finger{i}_{side}"] for i in (1, 2, 3)] for n in ("Index", "Middle", "Ring", "Pinky", "Thumb")}
    knuckles = [fingers[n][0] for n in ("Index", "Middle", "Ring", "Pinky")]
    middle = sum(knuckles, Vector()) / 4
    ahead = (middle - wrist).normalized()
    curl = (fingers["Middle"][2] - fingers["Middle"][1]).normalized() - (fingers["Middle"][1] - fingers["Middle"][0]).normalized()
    across = knuckles[0] - knuckles[3]
    across = (across - ahead * across.dot(ahead)).normalized()
    up = ahead.cross(across)
    if up.dot(curl + (fingers["Middle"][1] - fingers["Middle"][0]).normalized() - ahead) > 0:
        up = -up
    frame = lambda x, y, z: Matrix((x, y, z)).transposed().to_4x4()
    long, wide = (middle - wrist).length, (knuckles[0] - knuckles[3]).length / 2 + 0.0145
    right = up.cross(ahead)
    palm = _at(wrist, frame(right, up, ahead))
    _hull(f, palm, [_rect(z, w, h, 0.009, n=3) for z, w, h in ((-0.002, 0.026, 0.0165), (0.003, 0.031, 0.0195), (0.020, wide * 0.86, 0.0205), (long * 0.60, wide, 0.0195), (long - 0.017, wide, 0.0175), (long - 0.012, wide - 0.003, 0.0145))], "finger", hand)
    # The plate over the back, with the rods that pull his fingers
    plate = palm @ Matrix.Translation(V(0, 0.0195, long * 0.44)) @ Matrix.Rotation(-math.pi / 2, 4, "X")
    _plate(f, plate, (wide * 1.62, long * 0.60, 0.0055), "paint", hand, r=0.007, edge=0.0022)
    for x in (-0.6, 0.6):
        for y in (-0.23, 0.23):
            _screw(f, plate @ V(x * wide, y * long, 0.0055), up, 0.0042, "steel", hand)
    for i, k in enumerate(knuckles):
        root = palm @ V((i - 1.5) * -0.010 * (1 if right.dot(across) > 0 else -1), 0.0235, 0.004)
        f.rod(root, k + up * 0.0125 - ahead * 0.006, 0.0027, "steel" if i % 2 else "brass", hand, sides=7, bevel=0)
    f.rod(knuckles[0] + across * 0.0150, knuckles[3] - across * 0.0150, 0.0088, "steel", hand, sides=16, bevel=0.002)
    pad = palm @ Matrix.Translation(V(0, -0.0185, long * 0.42)) @ Matrix.Rotation(math.pi / 2, 4, "X")
    _plate(f, pad, (wide * 1.45, long * 0.56, 0.0040), "tip", hand, r=0.008, edge=0.0020)
    base = fingers["Thumb"][0]
    f.rod(palm @ V(0, -0.004, long * 0.20), base, 0.0150, "finger", hand, sides=14)

    for finger, points in fingers.items():
        thumb = finger == "Thumb"
        points = points + [points[2] + (points[2] - points[1]) * (1.0 if thumb else 1.05)]
        w = 0.0142 if thumb else 0.0108 if finger == "Pinky" else 0.0122
        for i in range(3):
            name = f"{finger}Finger{i + 1}_{side}"
            a, b = points[i], points[i + 1]
            way, reach = (b - a).normalized(), (b - a).length
            x = (up.cross(way) if not thumb else ahead.cross(way)).normalized()
            y = way.cross(x)
            lean = 1 - 0.08 * i
            hw, hh = w * lean, w * lean * 0.98
            place = _at(a, frame(x, y, way))
            last = i == 2
            f.lathe(a - x * (hw + 0.0012), x, [(0, hh * 0.66), (0.0012, hh * 0.80), (hw * 2 + 0.0012, hh * 0.80), (hw * 2 + 0.0024, hh * 0.66)], "brass", name, sides=9)
            if not last:
                _hull(f, place, [_rect(z, u * hw, v * hh, 0.0045, n=2) for z, u, v in ((hh * 0.45, 0.64, 0.64), (hh * 0.80, 1.0, 1.0), (reach - hh * 0.55, 0.96, 0.95), (reach - hh * 0.12, 0.62, 0.62))], "finger", name)
                f.box(place @ V(0, hh * (0.99 if y.dot(up) > 0 or thumb else -0.99), reach * 0.52), (hw * 1.15, 0.0040, max(0.006, reach - hh * 1.6)), "paint" if i == 0 else "cream", name, bevel=0.0012, segments=1, turn=frame(x, y, way))
            else:
                _hull(f, place, [_rect(z, u * hw, v * hh, 0.0045, n=2) for z, u, v in ((hh * 0.45, 0.64, 0.64), (hh * 0.80, 1.0, 1.0), (reach * 0.44, 1.0, 1.0))], "finger", name)
                _hull(f, place, [_rect(z, u * hw, v * hh, 0.0065, n=3) for z, u, v in ((reach * 0.42, 1.0, 1.0), (reach * 0.45, 1.09, 1.09), (reach * 0.82, 1.02, 1.02), (reach * 1.03, 0.62, 0.62))], "tip", name)


def _leg(f, bones, side):
    hip, knee, ankle = (bones.side(n, side) for n in ("Hip", "Knee", "Ankle"))
    thigh, shin, foot = f"Hip_{side}", f"Knee_{side}", f"Ankle_{side}"
    s = 1 if side == "L" else -1
    out, front, X = V(s, 0, 0), V(0, -1, 0), V(1, 0, 0)
    down, low = (knee - hip).normalized(), (ankle - knee).normalized()
    long, reach = (knee - hip).length, (ankle - knee).length
    f.ball(hip + down * 0.02, 0.066, "rubber", thigh, detail=(15, 10))
    f.lathe(hip + down * 0.02, down, [(0.038, 0.050), (0.040, 0.060), (0.050, 0.060), (0.054, 0.052)], "steel", thigh, sides=28, closed=False)

    a, b = 0.076, 0.076 + long * 0.56
    leg = _Barrel(f, hip, down, [(a + 0.004, 0.040), (a, 0.046), (a, 0.0600), (a + 0.005, 0.0680), (a + 0.012, 0.0705), (a + 0.036, 0.0745), (a + 0.0385, 0.0716), (a + 0.0410, 0.0750), (a + 0.070, 0.0780), (a + 0.100, 0.0775), (a + 0.150, 0.0715), (a + 0.1525, 0.0683), (a + 0.1550, 0.0708), (b - 0.010, 0.0655), (b - 0.002, 0.0610), (b, 0.0570), (b, 0.044), (b - 0.005, 0.040)], thigh, front, out).skin("paint", 48)
    leg.ring(a + 0.0215, 0.0125, 0.0026, "steel", sides=48)
    leg.ring(b - 0.018, 0.010, 0.0020, "cream", sides=48)
    for i in range(8):
        leg.screw(a + 0.0215, 2 * math.pi * (i + 0.5) / 8, 0.0038, up=0.0026, material="brass")
    a0, a1, z0, z1 = 0.92, 2.05, a + 0.050, a + 0.142  # a door on the outside, with gaps for the heat
    leg.panel(z0, z1, a0, a1, 0.0030, "cream", n=8, rows=4)
    leg.slots(z0 + 0.024, z1 - 0.018, (a0 + a1) / 2, 5, 0.050)
    for z in (z0 + 0.008, z1 - 0.007):
        for angle in (a0 + 0.09, a1 - 0.09):
            leg.screw(z, angle, 0.0040, up=0.0030)
    leg.panel(a + 0.056, a + 0.108, -0.42, 0.42, 0.0022, "steel", n=6, rows=3)  # a patch in front
    for z in (a + 0.063, a + 0.101):
        for angle in (-0.34, 0.34):
            leg.screw(z, angle, 0.0040, up=0.0022, material="dark")
    leg.seam(math.pi, a + 0.044, a + 0.148)
    leg.seam(-math.pi / 2, a + 0.044, a + 0.148)
    for z in (a + 0.060, a + 0.095, a + 0.130):
        leg.screw(z, math.pi - 0.16, 0.0036), leg.screw(z, math.pi + 0.16, 0.0036)

    # A cable from the hip, beside the joint, where nothing moves much
    way = [hip + V(s * 0.046, 0.070, 0.004), hip + V(s * 0.072, 0.082, -0.030), hip + V(s * 0.078, 0.066, -0.078), hip + down * (a + 0.060) + (out * 0.70 + V(0, 0.72, 0)) * 0.077]
    f.tube(way, [0.0060] * 4, "rubber", lambda p: [(thigh, min(1, max(0, (hip.z - p.z) / 0.06))), ("Root_M", 1 - min(1, max(0, (hip.z - p.z) / 0.06)))], sides=6, smooth_path=2, up=X)

    # The knee: a pin between two cheeks, a spring above it, and a cap
    f.rod(hip + down * long * 0.6, knee - down * 0.030, 0.0270, "steel", thigh, sides=22)
    _spring(f, hip + down * (b - 0.004), knee - down * 0.058, 0.0385, 0.0058, 2.6, "brass", thigh, around=12)
    f.lathe(knee, -down, [(0.044, 0.030), (0.044, 0.0500), (0.052, 0.0520), (0.058, 0.0500), (0.060, 0.030)], "dark", thigh, sides=28)
    f.lathe(knee - X * 0.043, X, [(0, 0.036), (0.004, 0.0450), (0.036, 0.0475), (0.038, 0.0440), (0.048, 0.0440), (0.050, 0.0475), (0.082, 0.0450), (0.086, 0.036)], "rubber", shin, sides=32)
    turn = Matrix((X.cross(down).normalized(), X, down)).transposed().to_4x4()
    for t in (-1, 1):
        cheek = [_rect(z, w, 0.0060, 0.003, n=2) for z, w in ((-0.066, 0.022), (-0.050, 0.0285), (-0.006, 0.0300), (0.014, 0.0265), (0.026, 0.0170), (0.0305, 0.0070))]
        _hull(f, _at(knee + X * t * 0.0505, turn), cheek, "paint", thigh)
        _bolt(f, knee + X * t * 0.0565, X * t, 0.0155, "brass", thigh)
    cap = _at(knee + V(0, -0.046, 0.002), FRONT)
    _hull(f, cap, [_rect(z, w, h, r, n=3) for z, w, h, r in ((-0.010, 0.036, 0.050, 0.020), (0.004, 0.036, 0.050, 0.020), (0.010, 0.0325, 0.0465, 0.018), (0.013, 0.027, 0.041, 0.016), (0.0115, 0.0255, 0.0395, 0.015), (0.0115, 0.0195, 0.0335, 0.012), (0.016, 0.016, 0.030, 0.010))], "cream", shin, ends=(False, True))
    _bolt(f, cap @ V(0, 0, 0.0155), V(0, -1, 0), 0.0085, "brass", shin)
    for t in (-1, 1):
        _screw(f, cap @ V(0, t * 0.0365, 0.0115), V(0, -1, 0), 0.0036, "steel", shin)

    # The shins get wider to the floor, as good trousers should. They were the horns of a public address.
    a, b = 0.058, 0.055 + reach * 0.815
    horn = _Barrel(f, knee, low, [(a + 0.004, 0.032), (a, 0.038), (a, 0.0460), (a + 0.005, 0.0520), (a + 0.020, 0.0555), (a + 0.0224, 0.0530), (a + 0.0248, 0.0565), (a + 0.060, 0.0605), (a + 0.110, 0.0650), (a + 0.150, 0.0715), (a + 0.180, 0.0790), (a + 0.1824, 0.0766), (a + 0.1848, 0.0805), (a + 0.215, 0.0900), (b - 0.010, 0.0975), (b - 0.003, 0.1000), (b, 0.0985), (b, 0.0940), (b - 0.030, 0.080), (b - 0.090, 0.052), (b - 0.090, 0)], shin, front, out).skin("cream", 52)
    horn.ring(b - 0.016, 0.016, 0.0030, "paint", sides=52)
    horn.ring(b - 0.0285, 0.0045, 0.0016, "steel", sides=52)
    for i in range(6):
        horn.screw(a + 0.0125, 2 * math.pi * (i + 0.5) / 6, 0.0038)
    for i in range(10):
        horn.screw(b - 0.044, 2 * math.pi * (i + 0.5) / 10, 0.0038)
    for angle in (math.pi / 2, -math.pi / 2):
        horn.seam(angle, a + 0.028, a + 0.176)
        for z in (a + 0.045, a + 0.095, a + 0.145):
            horn.screw(z, angle - 0.15, 0.0034), horn.screw(z, angle + 0.15, 0.0034)
    horn.panel(a + 0.046, a + 0.128, -0.36, 0.36, 0.0024, "paint", n=6, rows=5)
    horn.slots(a + 0.062, a + 0.113, 0.0, 5, 0.026, high=0.0046)
    for t in (-1, 1):
        _piston(f, knee + low * 0.034 + V(t * 0.030, 0.034, 0), knee + low * (a + 0.172) + V(t * 0.034, 0.078, 0), 0.0088, shin)
    f.rod(knee + low * reach * 0.6, ankle, 0.036, "dark", shin, sides=22)

    # A hose of steel around the ankle
    outline = []
    for i in range(3):
        outline += [((i + part) * 0.018, r - 0.003 * i) for part, r in ((0.0, 0.053), (0.3, 0.061), (0.6, 0.061))]
    f.lathe(ankle + V(0, 0, 0.034), V(0, 0, -1), outline + [(0.058, 0.046)], "finger", foot, sides=28)


def _foot(f, bones, side):
    """A pedal for each foot, with everything on it that a pedal has, on a sole of rubber."""
    ankle, toes = bones.side("Ankle", side), bones.side("Toes", side)
    foot, ball = f"Ankle_{side}", f"Toes_{side}"
    ahead = V(toes.x - ankle.x, toes.y - ankle.y, 0)
    long = ahead.length
    ahead.normalize()
    across = ahead.cross(V(0, 0, 1))
    # x to the side, y ahead, z up, from the floor below the ankle
    place = _at(V(ankle.x, ankle.y, 0), Matrix((across, ahead, V(0, 0, 1))).transposed().to_4x4())
    I = Matrix.Identity(4)
    part = lambda y, z: place @ Matrix.Translation(V(0, y, z))
    split = long - 0.018  # where his foot bends

    def block(y0, y1, z0, z1, wide, r, edge, material, bone, taper=1.0, seams=()):
        _hull(f, part((y0 + y1) / 2, 0), _case(z0, z1, wide, (y1 - y0) / 2, r, edge, n=2, steps=2, taper=taper, seams=seams), material, bone)

    block(-0.076, split + 0.004, 0.006, 0.022, 0.0575, 0.024, 0.004, "sole", foot, seams=(0.013,))
    block(split - 0.004, long + 0.104, 0.006, 0.022, 0.0605, 0.028, 0.004, "sole", ball, seams=(0.013,))
    for s in (-1, 1):  # what he stands on
        for k in range(9):
            y = -0.058 + 0.033 * k
            front = y > split
            f.box(place @ V(s * (0.0585 if not front else 0.0610), y if not front else y + 0.004, 0.0075), (0.006, 0.017, 0.011), "rubber", ball if front else foot, bevel=0, turn=place.to_3x3().to_4x4())
    for k in range(8):  # and the pattern below it, for who gets a kick
        y = -0.052 + 0.0425 * k
        front = y > split - 0.01
        for s in (-1, 1):
            f.box(place @ V(s * 0.0255, y + (0.010 if front else 0), 0.004), (0.046, 0.019, 0.008), "rubber" if 0 < k < 7 else "steel", ball if front else foot, bevel=0, turn=place.to_3x3().to_4x4() @ Matrix.Rotation(s * -0.38, 4, "Z"))
    block(-0.068, split - 0.002, 0.021, 0.060, 0.0510, 0.022, 0.010, "finger", foot, taper=0.90, seams=(0.036,))
    block(-0.044, 0.040, 0.054, 0.080, 0.0470, 0.020, 0.008, "cream", foot, taper=0.92)
    turn = place.to_3x3().to_4x4()
    for s in (-1, 1):  # the ankle hangs between two ears
        ear = [_rect(z, w, 0.0050, 0.003, n=2) for z, w in ((0.050, 0.030), (0.080, 0.026), (0.104, 0.021), (0.116, 0.014), (0.121, 0.006))]
        _hull(f, place @ Matrix.Translation(V(s * 0.0555, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, "Z"), ear, "steel", foot)
        _bolt(f, place @ V(s * 0.060, 0, 0.099), across * s, 0.0100, "brass", foot)
        for y in (-0.045, 0.060, 0.120):
            _screw(f, place @ V(s * 0.0490, y, 0.044), across * s + V(0, 0, 0.1), 0.0042, "steel", foot)
    for k in range(3):  # ribs over the instep
        block(0.062 + 0.030 * k, 0.082 + 0.030 * k, 0.050, 0.0665 - 0.0020 * k, 0.0400, 0.008, 0.004, "rubber", foot)

    y0, y1, high = split + 0.004, long + 0.094, 0.066
    block(y0, y1, 0.021, high, 0.0545, 0.018, 0.0085, "paint", ball, taper=0.93, seams=(0.034,))
    middle = (y0 + y1) / 2
    top = lambda x, y, up=0.0: place @ V(x, y, high + up)
    f.lathe(top(0, middle + 0.026), V(0, 0, 1), [(-0.001, 0.0165), (0.002, 0.0165), (0.003, 0.0125), (0.007, 0.0120), (0.007, 0.0092), (0.014, 0.0092), (0.016, 0.0078), (0.017, 0)], "steel", ball, sides=20, closed=False)
    for x in (-0.026, 0.026):
        _knob(f, top(x, middle - 0.024), V(0, 0, 1), 0.0105, ball, 0.9 if x > 0 else -0.5, top="brass")
    _jewel(f, top(0, middle - 0.022), V(0, 0, 1), 0.0056, ball)
    for x in (-0.040, 0.040):
        for y in (y0 + 0.012, y1 - 0.013):
            _screw(f, top(x, y), V(0, 0, 1), 0.0040, "steel", ball)
    # A bumper from an old car
    rim = [place @ V(0.0600 * math.sin(a), y1 - 0.030 + 0.0345 * math.cos(a), 0.0310) for a in [math.pi * (k / 14 - 0.5) for k in range(15)]]
    f.tube(rim, [(0.0065, 0.0095)] * 15, "steel", ball, sides=10, up=V(0, 0, 1))
    for a in (-1.25, 1.25):
        _screw(f, place @ V(0.0600 * math.sin(a) * 1.10, y1 - 0.030 + 0.0345 * math.cos(a) * 1.10, 0.0310), place.to_3x3() @ V(math.sin(a), 0.6 * math.cos(a), 0), 0.0042, "brass", ball)
