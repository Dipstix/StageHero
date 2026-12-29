"""Clay with a memory: shapes that flow into each other, or are cut out of each other, as softly as each of them wants.

Everything is in millimetres here: x to the character's left, y to the back and z up.
"""
import math

import bmesh
import bpy
import numpy as np
import openvdb
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def _points(path):
    return [np.array(tuple(p), np.float32) for p in path]


def rounded(points, times=2):
    """Chaikin's corner cutting on a list of tuples, which keeps the ends."""
    points = [tuple(p) for p in points]
    for _ in range(times):
        new = [points[0]]
        for a, b in zip(points, points[1:]):
            new += [tuple(p + (q - p) * t for p, q in zip(a, b)) for t in (0.25, 0.75)]
        points = new + [points[-1]]
    return points


class Clay:
    """How far every place of a block is from the surface. Less than nothing is inside."""

    def __init__(self, low, high, voxel=1.4):
        self.low, self.voxel = np.array(low, np.float32), voxel
        self.axes = [np.arange(int((high[i] - low[i]) / voxel) + 2, dtype=np.float32) * voxel + low[i] for i in range(3)]
        self.far = np.full([len(a) for a in self.axes], 60.0, np.float32)

    def _piece(self, low, high):
        cut = tuple(slice(max(0, int((low[i] - self.low[i]) / self.voxel)), max(1, int((high[i] - self.low[i]) / self.voxel) + 2)) for i in range(3))
        x, y, z = (self.axes[i][cut[i]] for i in range(3))
        return cut, x[:, None, None], y[None, :, None], z[None, None, :]

    def _blend(self, cut, d, k, carve):
        old = self.far[cut]
        if carve:
            soft = np.maximum(k - np.abs(old + d), 0) / k
            self.far[cut] = np.maximum(old, -d) + soft * soft * k * 0.25
        else:
            soft = np.maximum(k - np.abs(old - d), 0) / k
            self.far[cut] = np.minimum(old, d) - soft * soft * k * 0.25

    def ball(self, center, size, k=8.0, carve=False, turn=None):
        """A stretched ball. turn is a rotation of it, and k is how softly it goes over into the rest."""
        size = (size,) * 3 if isinstance(size, (int, float)) else size
        reach = max(size) + k + 6 if turn else None
        cut, x, y, z = self._piece([center[i] - (reach or size[i] + k + 6) for i in range(3)], [center[i] + (reach or size[i] + k + 6) for i in range(3)])
        x, y, z = x - center[0], y - center[1], z - center[2]
        if turn:
            back = turn.inverted()
            x, y, z = (back[i][0] * x + back[i][1] * y + back[i][2] * z for i in range(3))
        a = np.sqrt((x / size[0]) ** 2 + (y / size[1]) ** 2 + (z / size[2]) ** 2)
        b = np.sqrt((x / size[0] ** 2) ** 2 + (y / size[1] ** 2) ** 2 + (z / size[2] ** 2) ** 2)
        self._blend(cut, a * (a - 1) / np.maximum(b, 1e-6), k, carve)

    def path(self, points, radii, k=5.0, carve=False):
        """A string of clay through points."""
        points = _points(points)
        radii = [radii] * len(points) if isinstance(radii, (int, float)) else list(radii)
        if len(radii) != len(points):  # given at a few places only
            radii = np.interp(np.linspace(0, 1, len(points)), np.linspace(0, 1, len(radii)), radii)
        edge = max(radii) + k + 5
        cut, x, y, z = self._piece(np.min(points, 0) - edge, np.max(points, 0) + edge)
        best = None
        for a, b, r, s in zip(points, points[1:], radii, radii[1:]):
            line = b - a
            t = np.clip(((x - a[0]) * line[0] + (y - a[1]) * line[1] + (z - a[2]) * line[2]) / max(1e-6, float(line @ line)), 0, 1)
            d = np.sqrt((x - a[0] - line[0] * t) ** 2 + (y - a[1] - line[1] * t) ** 2 + (z - a[2] - line[2] * t) ** 2) - (r + (s - r) * t)
            best = d if best is None else np.minimum(best, d)
        self._blend(cut, best, k, carve)

    def cut_field(self, low, high, make, k=1.0, carve=True):
        """Any other shape: make gets x, y and z, and gives the distance."""
        cut, x, y, z = self._piece(low, high)
        self._blend(cut, make(x, y, z), k, carve)

    def front(self, x, z, start=-130.0):
        """Where somebody who comes from the front touches the clay, at this x and z."""
        i, k = (int(round((v - self.low[a]) / self.voxel)) for v, a in ((x, 0), (z, 2)))
        row = self.far[max(0, min(i, self.far.shape[0] - 1)), :, max(0, min(k, self.far.shape[2] - 1))]
        inside = np.nonzero((row < 0) & (self.axes[1] > start))[0]
        if not len(inside) or inside[0] == 0:
            return 0.0
        j = inside[0]
        return float(self.axes[1][j - 1] + self.voxel * row[j - 1] / (row[j - 1] - row[j]))

    def groove(self, places, radius, k=2.0, deep=0.35, carve=True):
        """A line in the surface as it is seen from the front, or a ridge on it. places: (x, z)."""
        self.path([(x, self.front(x, z) - radius * (1 - 2 * deep), z) for x, z in places], radius, k, carve)

    def mesh(self, middle, faces, smooth=1):
        """The surface, with as few triangles as asked, in metres around middle."""
        grid = openvdb.FloatGrid(self.voxel * 3)
        grid.copyFromArray(np.clip(self.far, -self.voxel * 3, self.voxel * 3))
        points, triangles, quads = grid.convertToPolygons(isovalue=0.0, adaptivity=0.0)
        points = (points * self.voxel + self.low) * 0.001 + np.array(tuple(middle), np.float32)
        mesh = bpy.data.meshes.new("sculpt")
        mesh.from_pydata(points.tolist(), [], triangles.tolist() + quads.tolist())
        thing = bpy.data.objects.new("sculpt", mesh)
        bpy.context.collection.objects.link(thing)
        with bpy.context.temp_override(object=thing, active_object=thing, selected_objects=[thing]):
            if smooth:
                tool = thing.modifiers.new("smooth", "SMOOTH")
                tool.factor, tool.iterations = 0.5, smooth
                bpy.ops.object.modifier_apply(modifier=tool.name)
            tool = thing.modifiers.new("less", "DECIMATE")
            tool.ratio = min(1.0, faces / max(1, sum(len(p.vertices) - 2 for p in thing.data.polygons)))
            bpy.ops.object.modifier_apply(modifier=tool.name)
        bm = bmesh.new()
        bm.from_mesh(thing.data)
        bpy.data.objects.remove(thing)
        return bm


def fewer(bm, faces):
    """The same shape with fewer triangles, which stay where it bends."""
    mesh = bpy.data.meshes.new("fewer")
    bm.to_mesh(mesh)
    bm.free()
    thing = bpy.data.objects.new("fewer", mesh)
    bpy.context.collection.objects.link(thing)
    with bpy.context.temp_override(object=thing, active_object=thing, selected_objects=[thing]):
        tool = thing.modifiers.new("less", "DECIMATE")
        tool.ratio = min(1.0, faces / max(1, sum(len(p.vertices) - 2 for p in thing.data.polygons)))
        bpy.ops.object.modifier_apply(modifier=tool.name)
    bm = bmesh.new()
    bm.from_mesh(thing.data)
    bpy.data.objects.remove(thing)
    return bm


def near_path(points, places, radii=None):
    """How far points are from a string of places, or from the clay around it."""
    points, places = np.asarray(points, np.float32), _points(places)
    radii = [0.0] * len(places) if radii is None else radii
    best = np.full(len(points), 1e6, np.float32)
    for a, b, r, s in zip(places, places[1:], radii, radii[1:]):
        line = b - a
        t = np.clip((points - a) @ line / max(1e-6, float(line @ line)), 0, 1)
        best = np.minimum(best, np.linalg.norm(points - a - t[:, None] * line, axis=1) - (r + (s - r) * t))
    return best


def soft(x, low, high):
    t = np.clip((np.asarray(x, np.float32) - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


class Paint:
    """What is painted on a part, point by point: a color, and how much of it covers what is below."""

    def __init__(self, count):
        self.color, self.cover = np.zeros((count, 3), np.float32), np.zeros(count, np.float32)

    def add(self, color, how_much):
        how_much = np.clip(how_much, 0, 1)
        whole = how_much + self.cover * (1 - how_much)
        part = np.where(whole > 1e-5, how_much / np.maximum(whole, 1e-5), 0)[:, None]
        self.color = self.color * (1 - part) + np.array(color, np.float32) * part
        self.cover = whole

    def put_on(self, part):
        part.data.attributes.new("paint", "FLOAT_COLOR", "POINT").data.foreach_set("color", np.concatenate([self.color, np.ones((len(self.color), 1), np.float32)], 1).ravel())
        part.data.attributes.new("covered", "FLOAT", "POINT").data.foreach_set("value", self.cover)


def tree(part):
    return BVHTree.FromPolygons([v.co.copy() for v in part.data.vertices], [tuple(p.vertices) for p in part.data.polygons])
