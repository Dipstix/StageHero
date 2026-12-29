"""Hair in locks: flat ribbons with a ridge or two, that run to a point and know how their own hairs run."""
import math
import random

import bmesh
from mathutils import Vector


def lock(f, points, wide, thick, material, bones, seed=1, around=10, rows=9, taper=(0.75, 1.0, 0.08), ridges=2, twist=0.0):
    """points: (place, which way is out), from the root to the tip. wide and thick are half of what they say.
    taper: how wide it is at the root, in the middle and at the tip."""
    way = []
    for i in range(rows):  # a round curve through the points
        t = i / (rows - 1) * (len(points) - 1)
        k = min(int(t), len(points) - 2)
        t -= k
        p = [points[max(0, min(j, len(points) - 1))] for j in (k - 1, k, k + 1, k + 2)]
        spline = lambda a, b, c, d: 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
        way.append((spline(*(q[0] for q in p)), p[1][1].lerp(p[2][1], t).normalized()))
    bm = bmesh.new()
    layer = bm.verts.layers.float_vector.new("strand")
    flat = bm.loops.layers.uv.new("strip")  # how export.py lays it out: as one piece
    # Most of the points are on the outside, and only one face closes it at the back
    many = max(4, round(around * 0.72))
    turns = [-0.42 + (math.pi + 0.84) * k / (many - 1) for k in range(many)]
    rings, far, lengths = [], 0.0, []
    for i, (place, out) in enumerate(way):
        along = (way[min(i + 1, rows - 1)][0] - way[max(i - 1, 0)][0]).normalized()
        side = along.cross(out).normalized()
        out = side.cross(along).normalized()
        t = i / (rows - 1)
        if twist:
            side, out = side * math.cos(twist * t) + out * math.sin(twist * t), out * math.cos(twist * t) - side * math.sin(twist * t)
        if i:
            far += (place - way[i - 1][0]).length
        root, middle, tip = taper
        size = root + (middle - root) * math.sin(min(1.0, t / 0.45) * math.pi / 2) if t < 0.45 else middle + (tip - middle) * ((t - 0.45) / 0.55) ** 1.7
        ring = []
        for a in turns:
            groove = 1 + 0.16 * math.cos(a * 2 * ridges) * (math.sin(a) > -0.2) if ridges else 1
            v = bm.verts.new(place + side * math.cos(a) * wide * size + out * math.sin(a) * thick * groove * max(size, 0.25 if tip else size))
            v[layer] = Vector((math.cos(a) * wide * 100, far * 10, seed))
            ring.append(v)
        rings.append(ring)
        lengths.append(far)
    across = 2.4 * wide / (many - 1)
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        for k in range(many):
            face = bm.faces.new((a[k], a[(k + 1) % many], b[(k + 1) % many], b[k]))
            for loop, (u, v) in zip(face.loops, ((k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1))):
                loop[flat].uv = (u * across + 0.001, lengths[v])
    end = bm.faces.new(rings[-1])
    for k, loop in enumerate(end.loops):
        loop[flat].uv = (k * across + 0.001, far)
    return f.add(bm, material, bones, sharp=180)


def curl(f, start, down, radius, turns, long, wide, thick, material, bones, seed=1, way=1):
    """A ringlet that hangs down: a lock around nothing."""
    points = []
    steps = int(turns * 8)
    for k in range(steps + 1):
        t = k / steps
        a = way * 2 * math.pi * turns * t
        out = Vector((math.cos(a), math.sin(a), 0))
        points.append((start + down * long * t + out * radius * (1 - 0.45 * t) * min(1, 0.3 + 3 * t), out))
    return lock(f, points, wide, thick, material, bones, seed=seed, around=7, rows=steps * 2, taper=(0.8, 1.0, 0.2))
