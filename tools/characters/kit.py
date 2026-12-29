"""Parts to build a character from, in Blender. Every part belongs to a material and to one or more bones of the skeleton.

The character stands at the origin, looks along -Y, and has its left side at +X. Lengths are in metres.
"""
import json
import math

import bmesh
import bpy
from mathutils import Matrix, Vector


# From Blender's axes to Unity's, which also mirrors: left is at -X there, up is Y and the front is at +Z.
TO_UNITY = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))


class Skeleton:
    """The rest pose of the bones that the model hangs on, as it was measured in the running game."""

    def __init__(self, path):
        with open(path) as file:
            bones = json.load(file)["bones"]
        self._rest = {name: Matrix([bone["matrix"][row::4] for row in range(4)]) for name, bone in bones.items()}
        self.at = {name: (TO_UNITY.inverted() @ rest).translation for name, rest in self._rest.items()}

    def rest(self, name):
        """Where the bone is in Unity, and how it is turned."""
        return self._rest[name]

    def add(self, name, rest):
        """Something else that the model can hang on, such as the instrument."""
        self._rest[name] = rest
        self.at[name] = (TO_UNITY.inverted() @ rest).translation

    def __getitem__(self, name):
        return self.at[name].copy()

    def side(self, name, side):
        return self[f"{name}_{side}"]


def V(x, y, z):
    return Vector((x, y, z))


def mirror(point):
    return Vector((-point.x, point.y, point.z))


def turned_to(direction, up=Vector((0, 0, 1))):
    """A rotation that turns Z into this direction, with X as level as it can be."""
    z = direction.normalized()
    if abs(z.dot(up)) > 0.99:
        up = Vector((0, -1, 0))
    x = up.cross(z).normalized()
    return Matrix((x, z.cross(x), z)).transposed().to_4x4()


def _turn_outwards(bm):
    """Blender guesses which side of a face is the outside. A closed piece with a negative volume was guessed wrongly."""
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    left = set(bm.faces)
    while left:
        piece, todo = set(), [left.pop()]
        while todo:
            face = todo.pop()
            piece.add(face)
            near = {other for edge in face.edges for other in edge.link_faces} & left
            left -= near
            todo += near
        is_closed = all(len(edge.link_faces) == 2 for face in piece for edge in face.edges)
        volume = sum(corners[0].cross(corners[i]).dot(corners[i + 1]) for corners in ([v.co for v in face.verts] for face in piece) for i in range(1, len(corners) - 1))
        if is_closed and volume < 0:
            bmesh.ops.reverse_faces(bm, faces=list(piece))


def _ball(around=20, rings=14):
    points = [Vector((0, 0, 1))]
    for i in range(1, rings):
        a = math.pi * i / rings
        points += [Vector((math.sin(a) * math.cos(2 * math.pi * k / around), math.sin(a) * math.sin(2 * math.pi * k / around), math.cos(a))) for k in range(around)]
    points.append(Vector((0, 0, -1)))
    at = lambda i, k: 1 + (i - 1) * around + k % around
    faces = [[0, at(1, k), at(1, k + 1)] for k in range(around)] + [[len(points) - 1, at(rings - 1, k + 1), at(rings - 1, k)] for k in range(around)]
    faces += [[at(i, k), at(i + 1, k), at(i + 1, k + 1), at(i, k + 1)] for i in range(1, rings - 1) for k in range(around)]
    return points, faces


BALL = _ball()  # Blender's own balls take longer the more there are


class Figure:
    def __init__(self, name, skeleton):
        self.name = name
        self.bones = skeleton
        self.parts = []
        self.materials = {}

    # Every method that makes a part ends here.
    def add(self, bm, material, bones, smooth=True, bevel=0.0, segments=2, subdivide=0, sharp=38):
        """bones: the name of one bone, or a function from a point to a list of (bone, weight)."""
        mesh = bpy.data.meshes.new(f"{self.name} {len(self.parts)}")
        _turn_outwards(bm)
        bm.to_mesh(mesh)
        bm.free()
        part = bpy.data.objects.new(mesh.name, mesh)
        bpy.context.collection.objects.link(part)
        if bevel:
            tool = part.modifiers.new("bevel", "BEVEL")
            tool.width, tool.segments, tool.limit_method, tool.angle_limit = bevel, segments, "ANGLE", math.radians(35)
            tool.harden_normals = False
        if subdivide:
            tool = part.modifiers.new("subdivide", "SUBSURF")
            tool.levels = tool.render_levels = subdivide
        with bpy.context.temp_override(object=part, active_object=part, selected_objects=[part]):
            for tool in list(part.modifiers):
                bpy.ops.object.modifier_apply(modifier=tool.name)
        part.data.materials.append(self.materials[material])
        for face in part.data.polygons:
            face.use_smooth = smooth
        if smooth:
            part.data.set_sharp_from_angle(angle=math.radians(sharp))
        self.weigh(part, bones)
        self.parts.append(part)
        return part

    def weigh(self, part, bones):
        groups = {}
        for vertex in part.data.vertices:
            each = {}  # a bone can be named twice
            for bone, weight in [(bones, 1.0)] if isinstance(bones, str) else bones(vertex.co):
                each[bone] = each.get(bone, 0.0) + weight
            weights = sorted(((b, w) for b, w in each.items() if w > 0.001), key=lambda pair: -pair[1])[:4]
            total = sum(w for _, w in weights)
            for bone, weight in weights:
                if bone not in groups:
                    if bone not in self.bones.at:
                        raise KeyError(bone)
                    groups[bone] = part.vertex_groups.new(name=bone)
                groups[bone].add([vertex.index], weight / total, "REPLACE")

    def grow_head(self, by, drop=0.0, whole=False):
        """The game's people have big heads on short necks. This makes the head bigger, and sinks it into the neck. whole: the neck goes down with it, because one that is shorter than the drop would fold over."""
        middle = self.bones["Head_M"] + Vector((0, 0, 0.02))
        for part in self.parts:
            group = part.vertex_groups.get("Head_M")
            if not group:
                continue
            skin = part.data.materials and part.data.materials[0].name.split(".")[0] == "skin" and part.vertex_groups.get("Neck_M")
            for vertex in part.data.vertices:
                share = next((g.weight for g in vertex.groups if g.group == group.index), 0.0)
                there = middle + (vertex.co - middle) * by - Vector((0, 0, drop))
                vertex.co = vertex.co.lerp(there, share)
                if whole and skin:
                    vertex.co.z = there.z

    # Shapes

    def box(self, center, size, material, bones, bevel=0.01, segments=3, turn=None, taper=(1.0, 1.0), smooth=True):
        """taper: how wide and deep the top is, compared to the bottom."""
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            if v.co.z > 0:
                v.co.x *= taper[0]
                v.co.y *= taper[1]
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        bm.transform(Matrix.Translation(center) @ (turn or Matrix.Identity(4)))
        return self.add(bm, material, bones, smooth=smooth, bevel=bevel, segments=segments)

    def ball(self, center, size, material, bones, turn=None, detail=(24, 16)):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=detail[0], v_segments=detail[1], radius=1.0)
        size = (size, size, size) if isinstance(size, (int, float)) else size
        bm.transform(Matrix.Translation(center) @ (turn or Matrix.Identity(4)) @ Matrix.Diagonal((*size, 1)))
        return self.add(bm, material, bones)

    def pillow(self, center, size, material, bones, corner=4.0, detail=(48, 24), turn=None):
        """A ball that is nearly a box from the front, like the glass of an old television."""
        def round_out(x, power):
            return math.copysign(abs(x) ** power, x)

        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=detail[0], v_segments=detail[1], radius=1.0, matrix=Matrix.Rotation(math.radians(90), 4, "X"))
        for v in bm.verts:
            flat = math.hypot(v.co.x, v.co.z)
            if flat > 1e-6:
                x, z = v.co.x / flat, v.co.z / flat
                stretch = (abs(x) ** corner + abs(z) ** corner) ** (-1 / corner)
                v.co = Vector((x * stretch * flat, v.co.y, z * stretch * flat))
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        bm.transform(Matrix.Translation(center) @ (turn or Matrix.Identity(4)))
        return self.add(bm, material, bones)

    def lathe(self, center, axis, outline, material, bones, sides=24, bevel=0.0, squash=1.0, closed=True):
        """outline: (distance along the axis, radius), from one end to the other."""
        bm = bmesh.new()
        rings = []
        for along, radius in outline:
            if radius <= 1e-6:
                rings.append([bm.verts.new((0, 0, along))])
            else:
                rings.append([bm.verts.new((radius * math.cos(2 * math.pi * i / sides), squash * radius * math.sin(2 * math.pi * i / sides), along)) for i in range(sides)])
        for a, b in zip(rings, rings[1:]):
            for i in range(sides):
                j = (i + 1) % sides
                corners = [a[i % len(a)], a[j % len(a)], b[j % len(b)], b[i % len(b)]]
                unique = list(dict.fromkeys(corners))
                if len(unique) > 2:
                    bm.faces.new(unique)
        for ring in (rings[0], rings[-1]):
            if closed and len(ring) > 1:
                bm.faces.new(ring)
        bm.transform(Matrix.Translation(center) @ turned_to(axis))
        return self.add(bm, material, bones, bevel=bevel)

    def rod(self, start, end, radius, material, bones, sides=16, bevel=0.004, end_radius=None):
        axis = end - start
        return self.lathe(start, axis, [(0, radius), (axis.length, radius if end_radius is None else end_radius)], material, bones, sides=sides, bevel=min(bevel, radius * 0.4))

    def tube(self, points, radii, material, bones, sides=16, squash=1.0, smooth_path=0, closed=True, up=Vector((0, -1, 0))):
        """A tube through points. radii: one for each point, or pairs of (sideways, up)."""
        points = [Vector(p) for p in points]
        radii = [(r, r * squash) if isinstance(r, (int, float)) else r for r in radii]
        for _ in range(smooth_path):
            points, radii = rounder(points, radii)
        bm = bmesh.new()
        rings = []
        ring_shaped = not closed and len(points) > 3 and (points[0] - points[-1]).length < 1e-5
        for i, point in enumerate(points):
            along = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
            if ring_shaped and i in (0, len(points) - 1):  # the ends meet, and nobody may see where
                along = (points[1] - points[-2]).normalized()
            x = up.cross(along)
            x = x.normalized() if x.length > 0.05 else Vector((1, 0, 0))
            y = along.cross(x)
            rings.append([bm.verts.new(point + x * radii[i][0] * math.cos(2 * math.pi * k / sides) + y * radii[i][1] * math.sin(2 * math.pi * k / sides)) for k in range(sides)])
        for a, b in zip(rings, rings[1:]):
            for k in range(sides):
                bm.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
        if closed:
            bm.faces.new(rings[0])
            bm.faces.new(rings[-1])
        return self.add(bm, material, bones)

    def sheet(self, rows, material, bones, thickness=0.004, subdivide=1, sharp=38):
        """A cloth through rows of points."""
        bm = bmesh.new()
        grid = [[bm.verts.new(p) for p in row] for row in rows]
        for a, b in zip(grid, grid[1:]):
            for i in range(len(a) - 1):
                bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
        if all((row[0] - row[-1]).length < 1e-5 for row in rows):  # it goes all the way around: no seam where it meets itself
            bmesh.ops.remove_doubles(bm, verts=[v for row in grid for v in (row[0], row[-1])], dist=1e-5)
        part = self.add(bm, material, bones, subdivide=subdivide, sharp=sharp)
        if thickness:
            tool = part.modifiers.new("thick", "SOLIDIFY")
            tool.thickness, tool.offset = thickness, 0
            with bpy.context.temp_override(object=part, active_object=part, selected_objects=[part]):
                bpy.ops.object.modifier_apply(modifier=tool.name)
        return part

    def organic(self, build, material, bones, voxel=0.008, smooth=6, faces=4000, carve=None):
        """Melts shapes together into one skin, like clay. build gets two functions, which add a stretched ball and a
        limb. What carve makes with the same two is cut out again."""

        def shape(make):
            points, faces = [], []

            def blob(center, size, turn=None):
                size = (size, size, size) if isinstance(size, (int, float)) else size
                place = Matrix.Translation(center) @ (turn or Matrix.Identity(4)) @ Matrix.Diagonal((*size, 1))
                first = len(points)
                points.extend(place @ p for p in BALL[0])
                faces.extend([first + i for i in face] for face in BALL[1])

            def limb(start, end, a, b, steps=8):
                for i in range(steps + 1):
                    t = i / steps
                    blob(start.lerp(end, t), a + (b - a) * t)

            make(blob, limb)
            mesh = bpy.data.meshes.new("organic")
            mesh.from_pydata(points, [], faces)
            thing = bpy.data.objects.new("organic", mesh)
            bpy.context.collection.objects.link(thing)
            with bpy.context.temp_override(object=thing, active_object=thing, selected_objects=[thing]):
                tool = thing.modifiers.new("melt", "REMESH")
                tool.mode, tool.voxel_size = "VOXEL", voxel
                bpy.ops.object.modifier_apply(modifier=tool.name)
            return thing

        part = shape(build)
        if carve:
            hole = shape(carve)
            with bpy.context.temp_override(object=part, active_object=part, selected_objects=[part]):
                tool = part.modifiers.new("cut", "BOOLEAN")
                tool.operation, tool.object, tool.solver = "DIFFERENCE", hole, "EXACT"
                bpy.ops.object.modifier_apply(modifier=tool.name)
            bpy.data.objects.remove(hole)
        with bpy.context.temp_override(object=part, active_object=part, selected_objects=[part]):
            for kind, settings in (("REMESH", {"mode": "VOXEL", "voxel_size": voxel}), ("SMOOTH", {"factor": 0.5, "iterations": smooth}), ("DECIMATE", {})):
                tool = part.modifiers.new(kind, kind)
                for key, value in settings.items():
                    setattr(tool, key, value)
                if kind == "DECIMATE":
                    tool.ratio = min(1.0, faces / max(1, len(part.data.polygons) * 2))
                bpy.ops.object.modifier_apply(modifier=tool.name)
        bm = bmesh.new()
        bm.from_mesh(part.data)
        bpy.data.objects.remove(part)
        return self.add(bm, material, bones)

    def text(self, words, center, height, material, bones, turn, depth=0.002):
        """Raised letters. Unturned they lie flat and are read from above."""
        curve = bpy.data.curves.new("text", "FONT")
        curve.body, curve.size, curve.extrude, curve.align_x, curve.align_y, curve.resolution_u = words, height, depth, "CENTER", "CENTER", 2 if height < 0.3 else 5
        thing = bpy.data.objects.new("text", curve)
        bpy.context.collection.objects.link(thing)
        mesh = bpy.data.meshes.new_from_object(thing.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        bpy.data.objects.remove(thing)
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)  # the front is not joined to the sides, and then nobody knows what is outside
        bm.transform(Matrix.Translation(center) @ turn)
        return self.add(bm, material, bones, smooth=False)

    # Weights

    def along(self, *names, sharp=1.0):
        """Weights that go over from one bone to the next along a chain."""
        points = [self.bones[name] for name in names]

        def weights(point):
            best = None
            for i in range(len(points) - 1):
                line = points[i + 1] - points[i]
                t = max(0.0, min(1.0, (point - points[i]).dot(line) / line.length_squared))
                distance = (point - points[i] - line * t).length
                if best is None or distance < best[0]:
                    best = (distance, i, t)
            _, i, t = best
            t = max(0.0, min(1.0, (t - 0.5) * sharp + 0.5))
            # The bone in the middle of its own stretch has all the weight, and the next one takes over around the joint.
            if t > 0.5:
                share = (t - 0.5)
                return [(names[i], 1 - share), (names[i + 1], share)]
            if i > 0:
                share = 0.5 - t
                return [(names[i], 1 - share), (names[i - 1], share)]
            return [(names[i], 1.0)]

        return weights

    def bend(self, *names, reach=0.065):
        """Weights for a limb that bends at its joints, and stays straight between them. reach: how far from a joint the bend goes."""
        points = [self.bones[name] for name in names]

        def weights(point):
            best = None
            for i, (a, b) in enumerate(zip(points, points[1:])):
                line = b - a
                t = max(0.0, min(1.0, (point - a).dot(line) / line.length_squared))
                distance = (point - a - line * t).length
                if best is None or distance < best[0]:
                    best = (distance, i, t, line.length)
            _, i, t, long = best
            near = min(reach, long * 0.5)
            ease = lambda x: x * x * (3 - 2 * x)
            if (1 - t) * long < near:
                share = ease(0.5 - 0.5 * (1 - t) * long / near)
                return [(names[i], 1 - share), (names[i + 1], share)]
            if i > 0 and t * long < near:
                share = ease(0.5 - 0.5 * t * long / near)
                return [(names[i], 1 - share), (names[i - 1], share)]
            return [(names[i], 1.0)]

        return weights

    def foot(self, side):
        """Weights for a shoe. What is under the ankle does not follow the shin, or the heel would leave the sole."""
        shin, foot, ball = f"Knee_{side}", f"Ankle_{side}", f"Toes_{side}"
        leg, below, ankle = self.along(shin, foot, ball), self.along(foot, ball), self.bones[foot].z

        def weights(point):
            share = max(0.0, min(1.0, (point.z - ankle + 0.01) / 0.05))
            mixed = {}
            for part, all_of in ((share, leg(point)), (1 - share, below(point))):
                for name, weight in all_of:
                    mixed[name] = mixed.get(name, 0.0) + part * weight
            return [(name, weight) for name, weight in mixed.items() if weight > 0]

        return weights

    def near(self, *names, power=4):
        """Weights by how near the bones are, for cloth."""
        points = [(name, self.bones[name]) for name in names]
        return lambda point: [(name, 1.0 / max(1e-4, (point - at).length) ** power) for name, at in points]


def rounder(points, radii):
    """Chaikin's corner cutting, which keeps the ends."""
    new_points, new_radii = [points[0]], [radii[0]]
    for i in range(len(points) - 1):
        for t in (0.25, 0.75):
            new_points.append(points[i].lerp(points[i + 1], t))
            new_radii.append(tuple(a + (b - a) * t for a, b in zip(radii[i], radii[i + 1])))
    return new_points + [points[-1]], new_radii + [radii[-1]]
