"""Count Chopula, who has had eight hundred years to practise his chops, and only ever at night."""
import math
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix
from mathutils.bvhtree import BVHTree

import clothes
import guitars
import hairs
import people
import sculpt
import surface
from kit import Figure, V


SKIN = (0.60, 0.575, 0.585)
TONE = (0.53, 0.60, 0.70)  # what is painted on his face is mixed from a colder one, as there is no blood of his own in it


def build(bones):
    f = Figure("chopula", bones)
    f.head_size = (1.25, 0.040)
    f.most_triangles = 77_500  # his many small things have more points than others for as many triangles
    f.materials = {
        "skin": people.skin(SKIN, rough=0.62, bumps=0.35, rich=0.20),
        "hair": people.hair((0.030, 0.028, 0.044), light=3.4, dark=0.25, bumps=1.2),
        "under": _matt(people.hair((0.022, 0.020, 0.031), "under", light=2.6, bumps=1.6), "under"),
        "cape": people.cloth("cape", (0.034, 0.030, 0.058), bumps=0.5, vary=0.55, rough=0.86, grain=0.35, wear=0.8),
        "lining": _silk("lining", (0.30, 0.004, 0.016)),
        "coat": people.cloth("coat", (0.098, 0.050, 0.120), bumps=0.7, vary=0.62, rough=0.66, grain=0.30, damask=(0.150, 0.085, 0.175), size=0.052),
        "satin": people.cloth("satin", (0.020, 0.016, 0.028), bumps=0.12, vary=0.70, rough=0.44, grain=0.05, wear=0.7),
        "waistcoat": people.cloth("waistcoat", (0.34, 0.004, 0.017), bumps=0.35, vary=0.74, rough=0.50, damask=(0.045, 0.0, 0.006), size=0.036, wear=0.5),
        "trousers": _pinstripe("trousers", (0.052, 0.048, 0.064), (0.19, 0.17, 0.21)),
        "lace": _lace("lace", (0.80, 0.77, 0.70)),
        "linen": people.cloth("linen", (0.76, 0.72, 0.65), bumps=0.3, vary=0.80, rough=0.55),
        "cord": people.cloth("cord", (0.58, 0.36, 0.10), bumps=0.6, vary=0.70, rough=0.45, grain=0.5, wear=0.3),
        "boots": surface.leather("boots", (0.026, 0.022, 0.028), rough=0.32, bumps=0.5, worn=0.55),
        "sole": surface.plain("sole", (0.05, 0.022, 0.016), rough=0.5),
        "gold": surface.metal("gold", (0.86, 0.54, 0.15), rough=0.20),
        "old gold": surface.metal("old gold", (0.42, 0.24, 0.06), rough=0.36),
        "tooth": surface.plain("tooth", (0.88, 0.86, 0.78), rough=0.18, grain=30, bumps=0.0),
        "claw": surface.plain("claw", (0.030, 0.010, 0.018), rough=0.16, grain=30, bumps=0.05),
        "shades": _lens("shades"),
        "ruby": surface.glow("ruby", (0.62, 0.006, 0.020), base=(0.22, 0.0, 0.01)),
        "lacquer": surface.plain("lacquer", (0.020, 0.012, 0.018), rough=0.14, grain=9, bumps=0.03, vary=0.45, stretch=(1, 1, 6)),
        **people.eyes(iris=(0.50, 0.020, 0.012), size=0.43, white=(0.86, 0.83, 0.78), glow=(0.14, 0.004, 0.002)),
    }
    _crest("cape", (0.105, 0.078, 0.150))
    _border("cape", (0.50, 0.30, 0.085))
    _head(f)
    _clothes(f, bones)
    guitars.give(f, guitars.coffin, body="lacquer", trim="lining", metal="gold", handles="old gold")
    _unseen(f)
    _one_mass(f, "hair", people.Head(f).middle + V(0, 0.015, 0.030), 0.35)
    return f


def _unseen(f):
    """Leaves out what lies between two layers in every pose, such as the inside of the coat and the lower side of the hair, so that what can be seen keeps more triangles."""
    points, faces = [], []
    for part in f.parts:
        first = len(points)
        points += [v.co.copy() for v in part.data.vertices]
        faces += [[first + i for i in face.vertices] for face in part.data.polygons]
    tree = BVHTree.FromPolygons(points, faces)
    ways = [V(math.cos(2.4 * i) * r, math.sin(2.4 * i) * r, math.sqrt(1 - r * r)) for i in range(26) for r in (math.sqrt((i + 0.5) / 26) * 0.985,)]
    for part in f.parts:
        name = part.data.materials[0].name
        if name not in ("coat", "waistcoat", "hair", "satin") or "strip" in part.data.uv_layers:
            continue
        near = 0.018 if name == "hair" else 0.035
        gone, off = [], 0.0003 if name == "hair" else 0.0015  # a face that is not flat may be below its own corners
        for face in part.data.polygons:
            if name == "coat" and abs(face.center.x) > 0.15:
                continue
            turn = face.normal.to_track_quat("Z", "Y")
            if all(tree.ray_cast(face.center + face.normal * off, turn @ way, near)[0] for way in ways):
                gone.append(face.index)
        if name != "hair":  # but nothing right beside what can be seen
            hidden = set(gone)
            seen = {i for face in part.data.polygons if face.index not in hidden for i in face.vertices}
            gone = [i for i in gone if not seen.intersection(part.data.polygons[i].vertices)]
        if not gone or len(gone) == len(part.data.polygons):
            continue
        bm = bmesh.new()
        bm.from_mesh(part.data)
        bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.faces[i] for i in gone], context="FACES")
        bm.to_mesh(part.data)
        bm.free()


def _one_mass(f, material, middle, share):
    """As people.one_mass does, but no point of the lower side of a lock gets a normal that goes into the hair."""
    for part in f.parts:
        if part.data.materials[0] is f.materials[material]:
            normals = []
            for v in part.data.vertices:
                away = (v.co - middle).normalized()
                much = share * max(0.0, min(1.0, v.normal.dot(away) * 2))
                normals.append(tuple((v.normal * (1 - much) + away * much).normalized()))
            part.data.normals_split_custom_set_from_vertices(normals)


class _Head(people.Head):
    def _ears(self, c, wide, size):
        """Ears that go on where those of others end, and the bones of a face that has not eaten since supper in 1287."""
        super()._ears(c, wide, size)
        for s in (-1, 1):
            tip = [(s * 86 * wide, 20, 14), (s * 92 * wide, 29, 34), (s * 98 * wide, 38, 54), (s * 104 * wide, 46, 72)]
            c.path(sculpt.rounded(tip, 1), [9.5, 7.0, 4.0, 1.3], k=5)
            c.path([(s * 92 * wide, 14, 20), (s * 97.5 * wide, 24, 38), (s * 102 * wide, 35, 55)], [3.6, 2.8, 1.0], k=3, carve=True)
            # Below the cheekbones it is hollow, and the bones have an edge
            c.ball((s * 58 * wide, -48, -46), (12.5, 18, 20), k=15, carve=True)
            c.path([(s * 68 * wide, -12, -7), (s * 57 * wide, -46, -13), (s * 41 * wide, -64, -20)], [5.5, 7.5, 5.0], k=9)
            c.path([(s * 60 * wide, -52, 34), (s * 63 * wide, -40, 48)], [4, 5], k=10, carve=True)  # the temples


def _smirk(p):
    """One corner of his mouth knows something. Gives how far a place on the head goes up, in millimetres."""
    x, y, z = p
    return 4.4 * math.exp(-((x - 25) / 14) ** 2 - ((z + 62) / 15) ** 2) * (y < -30) - 1.0 * math.exp(-((x + 20) / 12) ** 2 - ((z + 62) / 12) ** 2) * (y < -30)


def _head(f):
    head = _Head(f)
    at = head.at
    wide = 0.90
    first = len(f.parts)
    head.face(soft=26, creases=0.75, modelled=1.15, lines=0.90, contour=1.20, seed=7, wide=wide, long=1.09, crown=1.0, nose=1.10, nostrils=0.86, hook=3.6, cheeks=0.74, bones=1.22, chin=0.98, jaw=0.80, neck=37, cords=0.9, brow=1.10, ears=1.0, traps=False,
              faces=11600, age=0.42, lips=0.66, mouth=27, smile=4.4, eye=16.5, upper=6.0, lower=4.7, angry=0.62, slant=2.0, lip_color=(0.30, 0.050, 0.085), tone=TONE, line=0.95, liner=(0.070, 0.016, 0.040), shade=(0.24, 0.12, 0.20), blush=0.0)
    _no_blood(f.parts[first], head)
    head.look(down=-0.02)
    for s in (-1, 1):  # what he is known for
        x = 11.6 * s
        y, z = (np.interp(x, [p[0] for p in head.mouth_line], [p[i] for p in head.mouth_line]) for i in (1, 2))
        root = at(x / 1000, (y - 2.4) / 1000, (z + 2.2) / 1000)
        f.lathe(root, V(-s * 0.04, -0.13, -1), [(0, 0.0030), (0.002, 0.0038), (0.006, 0.0036), (0.011, 0.0024), (0.0155, 0.0010), (0.0170, 0.0)], "tooth", "Head_M", sides=10)
    for part in f.parts[first:]:
        for v in part.data.vertices:
            v.co.z += _smirk((v.co - head.middle) * 1000) / 1000
    head.surface = sculpt.tree(f.parts[first])
    before = len(f.parts)
    head.brows("hair", thick=1.05, angry=0.95, high=4.5, arch=6.5, long=1.06, count=21, wild=0.0)
    for part in f.parts[before:]:  # they lie flat, or they look like a rope
        for v in part.data.vertices:
            place, normal, _, _ = head.surface.find_nearest(v.co)
            v.co -= normal * max(0.0, (v.co - place).dot(normal) - 0.0006) * 0.50

    # Round red glasses, worn low, because he likes to look over them
    r = 0.0182
    for s in (-1, 1):
        middle, way = at(s * 0.0330, -0.0905, -0.0190), V(s * 0.20, -1, 0.10).normalized()
        f.lathe(middle, way, [(-0.0022, r - 0.0008), (-0.0016, r + 0.0016), (0.0004, r + 0.0026), (0.0024, r + 0.0016), (0.0030, r - 0.0008)], "gold", "Head_M", sides=28, closed=False)
        lens = f.lathe(middle, way, [(-0.0010, 0), (-0.0010, r), (0.0006, r), (0.0020, r * 0.7), (0.0028, r * 0.35), (0.0030, 0)], "shades", "Head_M", sides=36)
        lens.data.attributes.new("place", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.array([tuple((v.co - middle) / r) for v in lens.data.vertices], np.float32).ravel())
        hinge = middle + V(s * (r + 0.001), 0.004, 0.005)
        f.box(hinge, (0.005, 0.008, 0.006), "gold", "Head_M", bevel=0.0012)
        f.tube([hinge + V(s * 0.001, 0.003, 0), at(s * 0.0700, -0.036, 0.004), at(s * 0.0775, 0.004, 0.014), at(s * 0.0790, 0.022, 0.006)], [(0.0016, 0.0024)] * 4, "gold", "Head_M", sides=6, up=V(0, 0, 1), smooth_path=1)
    nose = head.on(0, -9, 1.8)[0]
    f.tube([at(-0.0165, -0.0935, -0.0120), nose + V(-0.006, 0.0025, 0.001), nose + V(0, 0, 0.0025), nose + V(0.006, 0.0025, 0.001), at(0.0165, -0.0935, -0.0120)], [0.0018] * 5, "gold", "Head_M", sides=8, smooth_path=2)

    _hair(f, head, wide)


def _no_blood(face, head):
    """What is painted on the face is grey and violet, but for the lips: the light of the stage makes any red in it much redder. And below the cheekbones is one long, soft shadow."""
    mesh = face.data
    many = len(mesh.vertices)
    p = (np.array([tuple(v.co) for v in mesh.vertices], np.float32) - np.array(tuple(head.middle), np.float32)) * 1000
    color, cover = np.empty(many * 4, np.float32), np.empty(many, np.float32)
    mesh.attributes["paint"].data.foreach_get("color", color)
    mesh.attributes["covered"].data.foreach_get("value", cover)
    color = color.reshape(-1, 4)
    away = sculpt.soft(sculpt.near_path(p, head.mouth_line), 8, 12)[:, None]
    grey = (color[:, :3] @ np.array((0.30, 0.59, 0.11), np.float32))[:, None]
    color[:, :3] += (np.clip(grey * np.array((1.02, 0.97, 1.16), np.float32), 0, 1) - color[:, :3]) * 0.90 * away
    paint = sculpt.Paint(many)
    side = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
    line = [(np.array(tuple(head.close(*place)[0])) - np.array(tuple(head.middle))) * 1000 for place in ((68, -20, -16), (60, -40, -30), (50, -56, -42), (40, -68, -52))]
    near = sculpt.near_path(side, [tuple(a) for a in line])
    paint.color, paint.cover = color[:, :3], cover * (1 - 0.75 * np.exp(-(near / 20) ** 2) * (side[:, 2] < 2))
    paint.add((0.290, 0.275, 0.365), 0.50 * np.exp(-(near / 11.0) ** 2))
    color[:, :3] = paint.color
    mesh.attributes["paint"].data.foreach_set("color", color.ravel())
    mesh.attributes["covered"].data.foreach_set("value", paint.cover.astype(np.float32))


def _hairline(a):
    """How high the hair begins, for each way around the head: 0 is at the front, and there it comes down to a point."""
    return np.interp(a, (0, 0.10, 0.24, 0.42, 0.62, 0.82, 1.00, 1.16, 1.30, 1.42, 1.56, 1.85, 2.2, 2.7, 3.15), (47, 55, 66, 74, 76, 68, 50, 22, -8, -6, 34, 26, -22, -50, -55))


def _hair(f, head, wide):
    at = head.at
    c = sculpt.Clay((-108, -112, -80), (108, 132, 134), voxel=1.7)
    c.ball((0, 16, 33), (81.5 * wide, 97.5, 85.5))
    c.ball((0, -20, 41), (65.0 * wide, 65.5, 51), k=20)
    c.ball((0, 40, -8), (66 * wide, 68, 62), k=18)
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    c.far = np.maximum(c.far, (_hairline(np.abs(np.arctan2(x, -(y - 8)))) - z) * 0.55)
    cap = f.add(c.mesh(head.middle, 1095), "under", "Head_M", sharp=100)
    shape = sculpt.tree(cap)

    def on(x, y, z, out):
        """The place on the hair in this direction from the middle of the head."""
        way = V(x, y, z).normalized()
        start = at(0, 0.014, 0.024)
        hit = shape.ray_cast(start + way * 0.3, -way)[0]
        return (hit or start + way * 0.09) + way * out / 1000, way

    any_ = random.Random(1226)

    def comb(u, out, size, seed, flip=0.0, twist=0.0, start=0.0, end=1.0, wave=0.0, ridges=1, rows=15, root=0.42):
        """A lock from the hairline over the head to the neck. u: -1 is at one temple, 0 at the peak and 1 at the other temple."""
        points = []
        for k in range(10):
            t = start + (end - start) * k / 9
            side = u * 1.02 * (1 - 0.42 * max(0, t - 0.35) ** 1.3)  # they go together in the neck
            front = _hairline(abs(u) * 1.02) - 28
            begin = math.atan2(front, 82 - 26 * u * u)
            over = begin + (math.pi + 0.66 - begin) * t
            lift = out * (0.25 + 0.75 * math.sin(math.pi * min(1, 0.12 + 1.5 * t))) + (4.6 * math.exp(-((t - 0.13) / 0.13) ** 2) * (1 - 0.7 * u * u))
            lift += wave * math.sin(9 * t + seed)
            for _ in range(12):  # at the peak the hairline is higher than this, and a root may not be inside the head
                point = (math.sin(side), -math.cos(over) * math.cos(side), math.sin(over) * (0.35 + 0.65 * math.cos(side)) + 0.30 * abs(math.sin(side)) * (1 - 1.5 * t))
                place, normal = on(*point, lift if k else 0.4)
                if k or (place - head.middle).length > 0.070:
                    break
                over += 0.03
            if k == 9:
                place += V(0, 0.006, 0.004) * flip
            points.append((place, normal))
        return hairs.lock(f, points, size / 1000, (2.0 + 0.24 * size) / 1000, "hair", "Head_M", seed=seed, around=6, rows=rows, taper=(root, 1.0, 0.10), ridges=ridges, twist=twist)

    count = 31
    for i in range(count):  # wide ones below, as a comb leaves them
        u = i / (count - 1) * 2 - 1
        odd = math.sin(i * 2.9)
        comb(u + 0.012 * odd, 1.6 + 0.9 * odd, 7.6 + 2.2 * math.sin(i * 1.7), i + 2, flip=1.0 + odd, ridges=2, twist=0.12 * odd, root=0.85)
    for i in range(20):  # and narrow ones over them
        u = -0.90 + 1.80 * (i + any_.uniform(-0.3, 0.3)) / 19
        comb(u, 4.0 + any_.uniform(-0.8, 1.4), any_.choice((2.4, 3.2, 4.4)), 50 + i, flip=any_.uniform(0, 3), end=any_.uniform(0.82, 1.0), wave=0.5, rows=13)
    for u, out in ((-0.075, 3.4), (0.0, 4.6), (0.07, 3.8)):  # these close the peak
        comb(u, out, 6.6, 160 + int(u * 100), start=-0.010, end=0.97, wave=0.3, ridges=2, root=0.75)
    for s in (-1, 1):  # back over the ears, and sideburns that end in a point
        climbs, lies = ((72, -43, 34), (85, -24, 77), (83, 22, 71), (78, 60, 17), (45, 90, -10), (20, 96, -38)), ((72, -34, 22), (82, -8, 28), (84, 24, 26), (62, 66, 10), (34, 92, -14), (16, 96, -38))
        for i in range(6):  # between those over the head and those over the ears
            u = (i + 0.4) / 6
            points = [on(s * (a[0] + (b[0] - a[0]) * u), a[1] + (b[1] - a[1]) * u, a[2] + (b[2] - a[2]) * u, out) for a, b, out in zip(climbs, lies, (0.6, 3.4, 4.2, 4.0, 3.4, 4.0))]
            edge = 0.90 + 0.27 * u
            points[0] = on(s * 78 * math.sin(edge), -86 * math.cos(edge), float(_hairline(edge)) - 21, 0.8)
            hairs.lock(f, points, 0.0078 + 0.0012 * math.sin(i * 2.3), 0.0034, "hair", "Head_M", seed=140 + i, around=6, rows=13, taper=(0.75, 1.0, 0.10), ridges=2)
        for i in range(3):
            up = 48 - 10 * i
            points = [on(s * 72, -34 + 5 * i, up - 26, 0.6), on(s * 82, -8, up - 20, 3.0), on(s * 84, 24, up - 22, 4.0), on(s * 62, 66, up - 38, 4.4), on(s * 34, 92, up - 62, 3.4), on(s * 16, 96, up - 86, 5.0)]
            hairs.lock(f, points, 0.0070 + 0.001 * math.sin(i * 2), 0.0036, "hair", "Head_M", seed=90 + i, around=7, rows=13, taper=(0.5, 1.0, 0.10), ridges=2)
        for i in range(5):
            head.tuft((s * 70, -30 + 5.5 * i, 40 - 3 * i), (0, 0.24 - 0.115 * i, -1), (43, 52, 61, 49, 38)[i], 4.6, 2.0, lift=(1.6, 2.6, 2.2, 0.2), seed=110 + i, around=6, rows=7, steps=6, taper=(0.8, 1.0, 0.0))
    for i in range(13):  # what lies in the neck turns up a little, over the collar
        a = math.pi + (i - 6) * 0.17
        head.tuft((74 * math.sin(a), 15 - 96 * math.cos(a), -18 + 5 * math.sin(i * 2.3)), (0.10 * math.sin(i * 1.9), 0, -1), 46 + 7 * math.sin(i * 3.1), 6.2 + 1.6 * math.sin(i * 1.3), 3.0, lift=(4.0, 5.0, 5.0, 9.5), seed=130 + i, around=7, rows=8, steps=6, taper=(0.8, 1.0, 0.05))


def _pushed_out(rows, on, least, times=3, until=0.0):
    """Cloth that lies on other cloth: what is below it comes out, and it is made smooth again."""
    for turn in range(times):
        for i, row in enumerate(rows):
            if row[0].z < until:
                break
            for k, p in enumerate(row):
                hit, normal = on(p)
                if (p - hit).dot(normal) < least:
                    row[k] = hit + normal * least
        if turn < times - 1:
            old = [[p.copy() for p in row] for row in rows]
            for i in range(1, len(rows) - 1):
                for k in range(1, len(rows[i]) - 1):
                    rows[i][k] = old[i][k] * 0.4 + (old[i - 1][k] + old[i + 1][k] + old[i][k - 1] + old[i][k + 1]) * 0.15
    return rows


def _shell(f, outside, inside, materials, bones, marks=None, sharp=60):
    """Two layers of cloth with an edge between them, each of its own material. marks: (which fold, how deep, how far from the edge) for each point, which the material draws."""
    bm = bmesh.new()
    layer = bm.verts.layers.float_vector.new("marks")
    many, wide = len(outside), len(outside[0])
    sheets = [[[bm.verts.new(p) for p in row] for row in rows] for rows in (outside, inside)]
    if marks:
        for which, grid in enumerate(sheets):
            for i in range(many):
                for k in range(wide):
                    way, deep, near = marks[i][k]
                    grid[i][k][layer] = V(way + 0.5 * which, deep, near)
    a, b = sheets
    for i in range(many - 1):
        for k in range(wide - 1):
            # Both layers are parted along the same diagonal, or a corner of one comes through the other where the cloth bends
            corners = ((i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k))
            if (a[i][k].co - a[i + 1][k + 1].co).length > (a[i][k + 1].co - a[i + 1][k].co).length:
                corners = corners[1:] + corners[:1]
            for three in ((0, 1, 2), (0, 2, 3)):
                bm.faces.new([a[corners[n][0]][corners[n][1]] for n in three])
                bm.faces.new([b[corners[n][0]][corners[n][1]] for n in three[::-1]]).material_index = 1
    around = [(0, k) for k in range(wide)] + [(i, wide - 1) for i in range(1, many)] + [(many - 1, k) for k in range(wide - 2, -1, -1)] + [(i, 0) for i in range(many - 2, 0, -1)]
    for (i, k), (j, m) in zip(around, around[1:] + around[:1]):
        bm.faces.new((a[i][k], b[i][k], b[j][m], a[j][m]))
    # Both layers go the same way, and get no fewer triangles later, so that none ever comes through the other
    key = lambda p: tuple(round(c, 5) for c in p)
    partner = {key(q): p for row, other in zip(outside, inside) for p, q in zip(row, other)}
    part = f.add(bm, materials[0], bones if isinstance(bones, str) else lambda p: bones(partner.get(key(p), p)), sharp=sharp)
    part.data.uv_layers.new(name="strip").data.foreach_set("uv", np.zeros(len(part.data.loops) * 2, np.float32))
    part.data.materials.append(f.materials[materials[1]])
    if marks:
        found = np.empty(len(part.data.vertices) * 3, np.float32)
        part.data.attributes["marks"].data.foreach_get("vector", found)
        found = found.reshape(-1, 3)
        clothes.paint_folds(part, found[:, 0], found[:, 1])
    return part


def _clothes(f, bones):
    chest, neck, root, shoulder = (bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))
    axis = V(0, chest.y + 0.006, 0)
    around = lambda a: V(math.sin(a), -math.cos(a), 0)

    # The waistcoat
    size = dict(big=0.97, belly=0.004, collar=-0.03, hem=-0.002)
    _, sewn, on = clothes.top(f, "waistcoat", people.shape(f, **size), folds=0.75, sleeves=False, faces=3600)

    def flat(x, z, out=0.0):
        for down in range(12):
            place = on(V(x, -0.6, z - 0.006 * down), V(0, 1, 0), out)[0]
            if place.y > -0.59:
                return V(place.x, place.y, z)
        return V(x, neck.y - 0.06, z)

    low, high = root.z + 0.010, chest.z + 0.075
    f.sheet([[flat(x, z, 0.0032 if abs(x) < 0.016 else 0.0004) for x in (-0.0175, -0.0155, 0, 0.0155, 0.0175)] for z in [low + (high - low) * k / 16 for k in range(17)]], "waistcoat", sewn, thickness=0.002, subdivide=0)
    for s in (-1, 1):  # it ends in two points
        rows = []
        for i in range(7):
            t = i / 6
            row = []
            for k in range(12):
                x = -0.003 + 0.123 * k / 11
                hem = float(np.interp(x, (-0.003, 0.008, 0.024, 0.034, 0.046, 0.080, 0.120), (-0.020, -0.028, -0.050, -0.054, -0.044, -0.004, 0.046)))
                z = root.z + 0.070 + (hem - 0.070) * t
                row.append(flat(s * x, max(z, root.z + 0.004), 0.0010 + 0.0085 * min(1.0, 2 * t)) + V(0, 0, min(0.0, z - root.z - 0.004)))
            rows.append(row)
        f.sheet(rows, "waistcoat", "Root_M", thickness=0.004, subdivide=0)
        f.tube(rows[-1], [0.0022] * 12, "cord", "Root_M", sides=5)
        f.tube([flat(s * x, z, 0.0025) for x, z in ((0.050, root.z + 0.088), (0.072, root.z + 0.094), (0.094, root.z + 0.102))], [(0.0062, 0.0030)] * 3, "waistcoat", sewn, sides=8, smooth_path=1, up=V(0, -1, 0))  # a pocket
    buttons = [root.z - 0.002 + 0.042 * k for k in range(7)]
    for z in buttons:
        f.lathe(flat(0, z, 0.0035), V(0, -1, 0.05), [(0, 0.0088), (0.0036, 0.0080), (0.0032, 0.0050), (0.0058, 0.0026), (0.0060, 0)], "gold", sewn, sides=11)

    # The top of his trousers, with the same stripes as the legs
    part = f.tube([V(0, chest.y + 0.006, root.z + up) for up in (-0.092, -0.084, -0.060, -0.025, 0.02, 0.05)], [(0.030, 0.030), (0.072, 0.064), (0.118, 0.092), (0.142, 0.103), (0.142, 0.103), (0.132, 0.096)], "trousers", "Root_M", sides=28, smooth_path=1, up=V(0, 1, 0))
    part.data.attributes.new("leg", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.array([(v.co.x - math.copysign(0.080, v.co.x), v.co.y - chest.y, 1) for v in part.data.vertices], np.float32).ravel())

    # A chain for a watch that stopped in 1431
    for s, drop in ((1, 0.034), (-1, 0.026)):
        ring = [flat(s * 0.078 * u, buttons[2] + 0.010 * u - drop * 4 * u * (1 - u), 0.0085) for u in [k / 12 for k in range(13)]]
        for k, (a, b) in enumerate(zip(ring, ring[1:])):
            way, long = (b - a).normalized(), (b - a).length * 1.06
            f.lathe(a, way, [(0, 0.0016), (long * 0.25, 0.0034), (long * 0.75, 0.0034), (long, 0.0016)], "gold", sewn, sides=6, squash=0.55 if k % 2 else 1.0)
    fob = flat(0.030, buttons[2] - 0.050, 0.0085)
    f.tube([fob + V(0, 0, 0.022), fob], [0.0016] * 2, "gold", sewn, sides=6)
    f.lathe(fob + V(0, 0.003, -0.010), V(0, -1, 0), [(0, 0.0115), (0.003, 0.0125), (0.005, 0.0100)], "gold", sewn, sides=6)
    f.lathe(fob + V(0, -0.001, -0.010), V(0, -1, 0), [(0, 0.0098), (0.003, 0.0060), (0.0035, 0)], "ruby", sewn, sides=6)

    # A tailcoat
    waist = root.z + 0.044
    layers = ((waist - 0.012, 0.60, 0.170, 0.136), (root.z + 0.105, 0.44, 0.157, 0.128), (chest.z - 0.07, 0.52, 0.166, 0.131), (chest.z + 0.03, 0.66, 0.185, 0.136), (shoulder.z - 0.02, 0.74, 0.191, 0.126), (shoulder.z + 0.036, 0.86, 0.158, 0.102), (neck.z - 0.022, 1.00, 0.092, 0.082))
    _, coat, on_coat = clothes.top(f, "coat", [(z, wide, deep, axis.y) for z, _, wide, deep in layers], wide=(0.079, 0.065, 0.057, 0.050), folds=1.05, gap=[(z, gap) for z, gap, _, _ in layers], faces=9200)
    _long_folds(f.parts[-1], bones)
    gap = lambda z: float(np.interp(z, [l[0] for l in layers], [l[1] for l in layers]))

    def beside(z, a, out=0.0):
        """On the coat, a being how far around it from the front."""
        way = around(a)
        for down in range(8):
            place = on_coat(axis + V(0, 0, z - 0.005 * down) + way * 0.5, -way, out)[0]
            if (place - axis).to_2d().length < 0.3:
                return V(place.x, place.y, z)
        return axis + V(0, 0, z) + way * 0.13

    def fit(a):
        near = min(max(a, 0.70), 2 * math.pi - 0.70)
        place = beside(waist, near, 0.0022) - axis
        return axis + around(a) * place.to_2d().length

    _tails(f, bones, waist, fit)
    line = [fit(a) + V(0, 0, waist) + around(a) * 0.0008 for a in [0.68 + (2 * math.pi - 1.36) * k / 48 for k in range(49)]]
    f.tube(line, [0.0022] * 49, "satin", coat, sides=6)

    # Its lapels, in satin with a cord around them
    for s in (-1, 1):
        rows, top = [], shoulder.z + 0.054
        for i in range(17):
            t = i / 16
            z = root.z + 0.120 + (top - root.z - 0.120) * t
            wide = float(np.interp(t, (0, 0.25, 0.60, 0.72, 0.76, 1.0), (0.010, 0.032, 0.062, 0.074, 0.050, 0.034)))
            row = []
            for k in range(7):
                u = k / 6
                a = gap(z) - 0.055 + (wide / 0.150 + 0.055) * u  # it begins where the coat is turned over
                place = beside(z, max(a, gap(z) + 0.05), 0.0045 + 0.0095 * math.sin(math.pi * min(1, 0.12 + 0.88 * u) ** 0.8) * (0.35 + 0.65 * t)) - axis
                place = axis + around(a) * place.to_2d().length + V(0, 0, place.z)
                row.append(place + V(0, 0, 0.024 * u ** 2 * math.exp(-((t - 0.72) / 0.09) ** 2)))
            rows.append([V(p.x * s, p.y, p.z) for p in row])
        front = [[min(rows[j][k].y for j in range(max(0, i - 2), min(17, i + 3))) for k in range(7)] for i in range(17)]
        rows = [[V(p.x, y - 0.0015, p.z) for p, y in zip(row, ys)] for row, ys in zip(rows, front)]
        for _ in range(8):  # the folds of the coat do not go into them
            rows = [rows[0]] + [[V(b.x, (a.y + 2 * b.y + c.y) / 4, b.z) for a, b, c in zip(rows[i - 1], rows[i], rows[i + 1])] for i in range(1, 16)] + [rows[16]]
        f.sheet(rows, "satin", coat, thickness=0.0045, subdivide=0, sharp=70)
        rim = [row[-1] for row in rows]
        f.tube(rim, [0.0022] * len(rim), "cord", coat, sides=5)
        for k in range(3):  # buttons that close nothing
            f.lathe(beside(root.z + 0.095 + 0.052 * k, s * (gap(root.z + 0.095) + 0.30 + 0.09 * k), 0.001), around(s * 0.8), [(0, 0.0108), (0.0042, 0.0096), (0.0036, 0.0060), (0.0064, 0.0030), (0.0068, 0)], "gold", coat, sides=11)
    clothes.seams(f, "satin", coat, on_coat, waist + 0.01)

    # Lace at the neck, held by a red stone
    rows = []  # a long cloth, wound around it more than once
    for up, r in ((-0.040, 0.068), (-0.034, 0.0725), (-0.026, 0.0745), (-0.018, 0.0745), (-0.010, 0.0735), (-0.002, 0.0715), (0.006, 0.0690), (0.012, 0.0655), (0.013, 0.0600), (0.004, 0.0540)):
        row = []
        for k in range(57):
            a = 2 * math.pi * k / 56
            way = (up * 1000 + 9 * math.cos(a) + 6 * math.sin(2 * a + 0.6)) / 14.0
            fold = float(clothes.ridges(way, 6.0)) / 1000 * min(1.0, (0.013 - up) / 0.012)
            row.append(V(math.sin(a) * (r + fold), neck.y + 0.002 - math.cos(a) * (r + fold), neck.z + up + 0.004 * math.sin(a + 0.4)))
        row[-1] = row[0].copy()
        rows.append(row)
    part = f.sheet(rows, "linen", f.along("Chest_M", "Neck_M"), thickness=0, subdivide=0, sharp=70)
    x, y, z = np.array([v.co for v in part.data.vertices], np.float32).T
    a = np.arctan2(x, neck.y + 0.002 - y)
    clothes.paint_folds(part, ((z - neck.z - 0.004 * np.sin(a + 0.4)) * 1000 + 9 * np.cos(a) + 6 * np.sin(2 * a + 0.6)) / 14.0, 0.9)
    for i in reversed(range(4)):
        top, wide = neck.z - 0.030 - i * 0.038, 0.026 + 0.0080 * i
        rows = []
        for j in range(4):
            t = j / 3
            row = []
            for k in range(39):
                x = k / 19 - 1
                wave = math.sin(x * 10.5 + i * 1.3) + 0.35 * math.sin(x * 23 + i)
                z = top - 0.058 * t * (1 - 0.18 * x * x) + (0.0026 * (k % 2) if j == 3 else 0)
                spread = x * wide * (1 + 0.55 * t) + 0.0045 * t * math.cos(x * 10.5 + i * 1.3)
                place = flat(spread, max(z, chest.z - 0.10), 0.0)
                y = min(place.y, chest.y - 0.088 - 0.0085 * i ** 0.7) - 0.007 - 0.009 * t ** 0.8 * (1 - 0.4 * x * x) - 0.0095 * t * wave
                row.append(V(spread, y, z))
            rows.append(row)
        f.sheet(rows, "lace", "Chest_M", thickness=0.0016, subdivide=0, sharp=70)
    stone = V(0, chest.y - 0.104, neck.z - 0.030)
    f.lathe(stone, V(0, -1, 0.20), [(0, 0.0175), (0.004, 0.0200), (0.007, 0.0190), (0.008, 0.0150), (0.010, 0.0140)], "gold", "Chest_M", sides=24)
    f.ball(stone + V(0, -0.0085, 0.0018), (0.0136, 0.0078, 0.0136), "ruby", "Chest_M", detail=(16, 10))
    for k in range(9):
        a = 2 * math.pi * k / 9
        f.ball(stone + V(math.sin(a) * 0.0182, -0.0066, 0.0012 + math.cos(a) * 0.0182), 0.0024, "gold", "Chest_M", detail=(6, 4))

    _cape(f, bones, coat, on_coat)

    for side in "LR":
        elbow, wrist = bones.side("Elbow", side), bones.side("Wrist", side)
        way = (wrist - elbow).normalized()
        across = way.orthogonal().normalized()
        other = way.cross(across)
        ring = lambda along, r, wave=0.0, phase=0.0: [wrist + way * (along + 0.25 * wave * math.cos(a * 7 + phase)) + (across * math.cos(a) + other * math.sin(a)) * (r + wave * math.sin(a * 9 + phase) + 0.4 * wave * math.sin(a * 5)) for a in [2 * math.pi * k / 38 for k in range(39)]]
        for far, more, phase in ((0.012, 0.0, 0.0), (0.0, 0.004, 1.7)):  # two layers of lace
            f.sheet([ring(far - 0.040, 0.042), ring(far - 0.010, 0.048 + more, 0.0040, phase), ring(far + 0.018, 0.059 + more, 0.0085, phase)], "lace", f"Elbow_{side}", thickness=0.0016, subdivide=0, sharp=70)
        clothes.cuff(f, side, "satin", 0.050, start=0.68, long=0.20)
        long = (wrist - elbow).length
        for t, r in ((0.685, 0.0590), (0.868, 0.0625)):
            f.tube([elbow + way * long * t + (across * math.cos(a) + other * math.sin(a)) * r for a in [2 * math.pi * k / 24 for k in range(25)]], [0.0024] * 25, "cord", f"Elbow_{side}", sides=5, closed=False)
        outside = (V(0, -0.45, 0.9) - way * V(0, -0.45, 0.9).dot(way)).normalized()
        for t in (0.725, 0.775, 0.825):
            f.lathe(elbow + way * long * t + outside * 0.0605, outside, [(0, 0.0080), (0.0040, 0.0066), (0.0034, 0.0036), (0.0052, 0)], "gold", f"Elbow_{side}", sides=10)
        clothes.hand(f, side, "skin", thick=0.0098, claws="claw", knobbly=True)
        a, b = bones[f"RingFinger1_{side}"], bones[f"RingFinger2_{side}"]
        along = (b - a).normalized()
        f.lathe(a.lerp(b, 0.40), along, [(0, 0.0092), (0.001, 0.0118), (0.006, 0.0118), (0.007, 0.0092)], "gold", f"RingFinger1_{side}", sides=14, closed=False)
        up = along.cross(bones[f"PinkyFinger1_{side}"] - bones[f"IndexFinger1_{side}"]).normalized()
        f.ball(a.lerp(b, 0.48) + (up if up.z > 0 else -up) * 0.0130, 0.0066, "ruby", f"RingFinger1_{side}", detail=(8, 6))

        first = len(f.parts)
        clothes.trousers(f, side, "trousers", wide=(0.090, 0.078, 0.058, 0.052, 0.052), tucked=True, folds=1.25, thread="cord")
        _below_the_knee(f, f.parts[first:], bones, side)
        clothes.boot(f, side, "boots", "sole", None, high=0.66, buckles=0, heel=0.046, toe="point")
        _boot_top(f, bones, side)


def _hangs(bones):
    """How what hangs from the hips goes with the legs. The cape and the tails of the coat share this, so that neither comes through the other: little by little more from the hips to the hem, and with both legs almost alike, so that one leg that kicks lifts the cloth as one sheet."""
    root, bottom = bones["Root_M"], bones["Ankle_L"].z + 0.075

    def follow(point):
        fall = max(0.0, min(1.0, (root.z - point.z) / (root.z - bottom)))
        left = 0.5 + 0.07 * max(-1.0, min(1.0, point.x / 0.30))
        share, low = 0.54 * float(sculpt.soft(fall, -0.05, 0.85)), float(sculpt.soft(fall, 0.25, 1.0))
        return [("Root_M", 1 - share), ("Hip_L", share * left * (1 - low)), ("Hip_R", share * (1 - left) * (1 - low)), ("Knee_L", share * left * low), ("Knee_R", share * (1 - left) * low)]
    return follow


def _tails(f, bones, waist, fit):
    """The tails of the coat: they begin close to the waist, and are open in front."""
    root, middle, hangs = bones["Root_M"], bones["Chest_M"].y + 0.012, _hangs(bones)
    bottom, many, wide, folds = root.z - 0.400, 11, 61, 6

    def follow(point):
        if point.z > root.z:
            up = min(0.3, (point.z - root.z) * 10)
            return [("Root_M", 1 - up), ("Spine1_M", up)]
        return hangs(point)
    rows, marks = [], []
    for i in range(many):
        t = i / (many - 1)
        gap = 0.68 + 1.28 * t ** 0.5
        row, mark = [], []
        for k in range(wide):
            u = k / (wide - 1)
            a = gap + (2 * math.pi - 2 * gap) * u
            way = u * folds + 0.10 * math.sin(u * 6 * math.pi)
            size = (1 + 0.42 * t) * (1 + 0.05 * t * (1.25 - 2.1 * abs(math.sin(math.pi * way)) ** 0.8))
            place = V(math.sin(a) * 0.180 * size, middle - math.cos(a) * 0.142 * size, waist + (bottom - waist) * t)
            close, away = fit(a), float(sculpt.soft(t, 0.0, 0.24))
            place.x, place.y = close.x + (place.x - close.x) * away, close.y + (place.y - close.y) * away
            row.append(place)
            mark.append((way + 0.5, 0.75 * t ** 0.5 * (0.02 < u < 0.98), 1.0))
        rows.append(row)
        marks.append(mark)
    inner = [[p + V(-p.x, middle - p.y, 0).normalized() * 0.007 for p in row] for row in rows]
    _shell(f, rows, inner, ("coat", "lining"), follow, marks)
    around = lambda grid: [row[0] for row in grid[1:]] + grid[-1][1:-1] + [row[-1] for row in grid[:0:-1]]
    rim = [(p + q) / 2 for p, q in zip(around(rows), around(inner))]
    f.tube(rim, [0.0046] * len(rim), "cord", follow, sides=4)


def _below_the_knee(f, parts, bones, side):
    """The cloth falls straight from the kneecap into the boot: a hollow there has no light from above, and looks like a stain. What is inside the boot is left out."""
    knee, ankle = bones.side("Knee", side), bones.side("Ankle", side)
    mesh = parts[0].data
    p = np.array([v.co for v in mesh.vertices], np.float64)
    t = (knee.z - p[:, 2]) / (knee.z - ankle.z)
    middle = np.array(knee)[None, :2] + (np.array(ankle) - np.array(knee))[None, :2] * t[:, None]
    off = p[:, :2] - middle
    r, turn = np.hypot(off[:, 0], off[:, 1]), np.arctan2(off[:, 0], -off[:, 1])

    def ring(low, high):
        """How far out the cloth is there, for each way around the leg."""
        there = (t > low) & (t < high)
        near = np.exp(-((turn[:, None] - turn[there][None] + math.pi) % (2 * math.pi) - math.pi) ** 2 / 0.10)
        return (near * r[there][None]).sum(1) / near.sum(1)
    share = np.clip(t / 0.40, 0, 1)
    want = ring(-0.07, 0.02) * (1 - share) + (ring(0.36, 0.46) + 0.004) * share
    much = sculpt.soft(np.cos(turn), -0.2, 0.4) * sculpt.soft(t, -0.05, 0.05) * (1 - sculpt.soft(t, 0.42, 0.50)) * 0.92
    p[:, :2] += off * ((want - r) * much / np.maximum(r, 1e-4))[:, None]
    mesh.vertices.foreach_set("co", p.astype(np.float32).ravel())
    for name in ("fold0a", "fold0b", "fold1a", "fold1b"):
        _folds_less(mesh, name, 1 - 0.8 * much)
    for part in parts:
        bm = bmesh.new()
        bm.from_mesh(part.data)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if (knee.z - v.co.z) / (knee.z - ankle.z) > 0.455], context="VERTS")
        bm.to_mesh(part.data)
        bm.free()


def _folds_less(mesh, name, by, way=None, deep=None):
    """Makes the painted folds less deep, or puts others in their place where way is given."""
    found = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.attributes[name].data.foreach_get("vector", found)
    found = found.reshape(-1, 3)
    found[:, 1] *= by
    if way is not None:
        there = deep > 0.08
        found[there, 0], found[there, 1] = way[there], deep[there]
    mesh.attributes[name].data.foreach_set("vector", found.ravel())


def _long_folds(part, bones):
    """Smooth shoulders, with a few long folds from the armpit to the shoulder. The cloth is gathered at the elbow only."""
    mesh = part.data
    p = np.array([v.co for v in mesh.vertices], np.float64)
    ends = np.array([e.vertices[:] for e in mesh.edges])
    many = np.maximum(np.bincount(ends.ravel(), minlength=len(p)), 1)[:, None]
    much, way, out = np.zeros(len(p)), np.zeros(len(p)), np.zeros_like(p)
    for side, s in (("L", 1), ("R", -1)):
        a, b = (np.array(bones.side(n, side)) for n in ("Shoulder", "Elbow"))
        long = np.linalg.norm(b - a)
        line = (b - a) / long
        at = (p - a) @ line
        off = p - a - at[:, None] * line
        far = np.linalg.norm(off, axis=1)
        across = np.cross(line, (0, 1, 0))
        across /= np.linalg.norm(across)
        turn = np.arctan2(off @ np.cross(line, across), off @ across)
        here = sculpt.soft(at, -0.060, -0.005) * (1 - sculpt.soft(at, 0.60 * long, 0.84 * long)) * (p[:, 0] * s > 0.13) * (far < 0.13)
        much = np.where(here > 0, here, much)
        way = np.where(here > 0, 2.1 * np.sin(turn + 0.7 * s) + 5.5 * at + 0.35 * np.sin(at * 28 + 2 * turn), way)
        out = np.where(here[:, None] > 0, off / np.maximum(far, 1e-6)[:, None], out)
    for _ in range(40):
        mean = np.zeros_like(p)
        np.add.at(mean, ends[:, 0], p[ends[:, 1]])
        np.add.at(mean, ends[:, 1], p[ends[:, 0]])
        p += (mean / many - p) * (0.6 * much)[:, None]
    p += out * (much * (0.0022 + 0.0036 * (np.abs(np.sin(math.pi * way)) ** 0.7 - 0.6)))[:, None]
    mesh.vertices.foreach_set("co", p.astype(np.float32).ravel())
    _folds_less(mesh, "fold0a", 1 - much)
    _folds_less(mesh, "fold0b", 1 - much, way, much * 0.45)


def _boot_top(f, bones, side):
    """The shaft is turned over in red, with a cord, and a strap with a buckle goes around the ankle."""
    knee, ankle = bones.side("Knee", side), bones.side("Ankle", side)
    shin, down = f"Knee_{side}", (ankle - knee).normalized()
    start = knee.lerp(ankle, 0.335)
    f.lathe(start, down, [(0.004, 0.056), (0, 0.062), (0.002, 0.0670), (0.010, 0.0685), (0.030, 0.0690), (0.052, 0.0675), (0.055, 0.0655), (0.053, 0.0600), (0.048, 0.0480)], "satin", shin, sides=28, closed=False)
    for t, r in ((0.004, 0.0680), (0.050, 0.0692)):
        f.lathe(start + down * t, down, [(-0.0024, r - 0.002), (0, r + 0.0014), (0.0024, r - 0.002)], "cord", shin, sides=28, closed=False)
    strap = knee.lerp(ankle, 0.80)
    f.lathe(strap, down, [(0, 0.0555), (0.002, 0.0600), (0.016, 0.0595), (0.018, 0.0550)], "boots", shin, sides=24, closed=False)
    middle = strap + down * 0.009 + V(0, -0.0605, 0)
    f.tube([middle + V(x * 0.0135, 0, z * 0.0125) for x, z in ((1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1), (1, 0))], [0.0024] * 9, "gold", shin, sides=6, smooth_path=1, closed=False)
    f.rod(middle, middle + V(0.013, -0.0015, 0), 0.0016, "gold", shin, sides=6)


def _cape(f, bones, coat, on_coat):
    chest, neck, root = bones["Chest_M"], bones["Neck_M"], bones["Root_M"]
    bottom = bones["Ankle_L"].z + 0.075
    middle = chest.y + 0.012
    plan = np.array([  # height at its edge and behind, half as wide, half as deep, and how far it is open in front: over the shoulders, and then behind the arms
        (1.400, 1.400, 0.096, 0.086, 0.78), (1.402, 1.385, 0.130, 0.106, 1.04), (1.412, 1.360, 0.164, 0.126, 1.36), (1.405, 1.325, 0.188, 0.144, 1.74), (1.365, 1.280, 0.200, 0.158, 2.04), (1.280, 1.220, 0.206, 0.168, 2.13),
        (1.160, 1.140, 0.216, 0.178, 2.02), (1.060, 1.060, 0.232, 0.188, 1.88), (0.88, 0.88, 0.262, 0.214, 1.74), (0.60, 0.60, 0.318, 0.268, 1.60), (bottom, bottom, 0.400, 0.345, 1.50)], np.float32)
    steps = np.concatenate([[0], np.cumsum(np.hypot(np.diff(plan[:, 1]), np.diff(plan[:, 2])))])
    places = np.concatenate([np.linspace(0, 0.30, 10), np.linspace(0.30, 1, 13)[1:]])  # more of them where it bends over the shoulders

    # What it lies on: the coat without its folds
    c = sculpt.Clay((-330, -170, 1000), (330, 230, 1460), voxel=5.0)
    c.path([(0, 48, 990), (0, 46, 1240), (0, 46, 1330)], [118, 128, 112], k=30)
    for s in (-1, 1):
        c.path([(s * 60, 48, 990), (s * 66, 46, 1240), (s * 72, 58, 1322), (s * 184, 64, 1326), (s * 300, 58, 1230)], [105, 112, 78, 80, 78], k=40)
    body = f.add(c.mesh(V(0, 0, 0), 5000), "cape", "Chest_M")
    f.parts.remove(body)
    tree = sculpt.tree(body)
    bpy.data.objects.remove(body)

    def on_body(p):
        hit, normal, _, _ = tree.find_nearest(p)
        return hit, normal
    many, wide, ribs, hangs = len(places), 82, 8, _hangs(bones)

    def follow(point):
        """It lies on the shoulders, hangs from them, and goes with both legs at once: it is behind them, and one leg alone does not take it along."""
        if point.z > 1.10:
            t = float(sculpt.soft(point.z, 1.16, 1.31))
            own = [("Chest_M", 1 - t)]
            return own + [(name, w * t) for name, w in coat(on_coat(point)[0])] if t > 0.001 else own
        if point.z > root.z:
            t = (point.z - root.z) / (1.10 - root.z)
            return [("Chest_M", t), ("Root_M", 1 - t)]
        return hangs(point)

    rows, marks = [], []
    for i in range(many):
        t = float(places[i])
        z_edge, z_back, across, deep, gap = (float(np.interp(t * steps[-1], steps, plan[:, j])) for j in range(5))
        row, mark = [], []
        for k in range(wide):
            u = k / (wide - 1)
            a = gap + (2 * math.pi - 2 * gap) * u
            z = z_back + (z_edge - z_back) * abs(2 * u - 1) ** 1.6
            fold = u * ribs + 0.30 * math.sin(u * 9.0 + 1.0) * (1 - t) * min(1, 8 * u, 8 - 8 * u) + 0.10 * math.sin(3.1 * t + 14 * u)
            size = float(sculpt.soft(t, 0.05, 0.95))
            round_ = abs(math.sin(math.pi * fold)) ** 0.75
            small = 0.5 + 0.5 * math.cos(2 * math.pi * (fold * 2.5 + 0.7 * math.sin(4 * t)))
            out = (0.012 + 0.074 * size) * (0.80 + 0.30 * math.sin(5.1 * math.floor(fold) + 1)) * (round_ - 0.62) * min(1.0, t * 7) + 0.007 * small * size
            p = V(math.sin(a) * (across + out), middle - math.cos(a) * (deep + out), z)
            p.z += 0.046 * abs(math.sin(math.pi * u * ribs)) ** 0.9 * float(sculpt.soft(t, 0.72, 1.0))  # the hem is cut like the wing of a bat
            row.append(p)
            mark.append((fold, 0.85 * float(sculpt.soft(t, 0.06, 0.40))))
        rows.append(row)
        marks.append(mark)
    _pushed_out(rows, on_body, 0.0135, times=6, until=1.04)
    normals = lambda i, k: (rows[min(i + 1, many - 1)][k] - rows[max(i - 1, 0)][k]).cross(rows[i][min(k + 1, wide - 1)] - rows[i][max(k - 1, 0)]).normalized()
    side = 1 if normals(many // 2, wide // 2).y > 0 else -1
    inner = []
    for i, row in enumerate(rows):  # where it hangs, the lining is nearer to the middle by as much everywhere: at a right angle to the cloth it would cross it in a deep fold
        hanging = float(sculpt.soft(places[i], 0.22, 0.45))
        inner.append([p + ((V(-p.x, middle - p.y, 0).normalized() * hanging - normals(i, k) * side * (1 - hanging)) * (0.0060 + 0.0030 * hanging)) for k, p in enumerate(row)])
    # How far each place is from the edge, for the border that is woven there
    for i in range(many):
        for k in range(wide):
            near = min((rows[i][k] - rows[i][0 if k < wide / 2 else -1]).length, (rows[i][k] - rows[-1][k]).length)
            marks[i][k] = (*marks[i][k], near)
    _shell(f, rows, inner, ("cape", "lining"), follow, marks)
    rim = [row[0] for row in rows[1:]] + rows[-1][1:-1] + [row[-1] for row in rows[:0:-1]]
    lower = [row[0] for row in inner[1:]] + inner[-1][1:-1] + [row[-1] for row in inner[:0:-1]]
    f.tube([(p + q) / 2 for p, q in zip(rim, lower)], [0.0042] * len(rim), "cord", follow, sides=4)

    # The collar every vampire dreams of, on three bones as a wing is
    collar, wing = [], 21
    for j in range(9):
        t = j / 8
        row = []
        for k in range(wing * 2 - 1):
            u = abs(k / (wing - 1) - 1)  # 1 at the front, and 0 behind
            lift = 0.148 + 0.086 * u ** 2.2 - 0.022 * abs(math.sin(u * math.pi * 2.5 + math.pi / 2)) ** 0.8 * (1 - u * 0.4)
            open_ = 0.92 - 0.16 * t
            a = open_ + (2 * math.pi - 2 * open_) * k / (wing * 2 - 2)
            flare = 0.010 * math.sin(math.pi * t * 0.9) + 0.082 * t ** 1.35 + 0.030 * t * t * u
            row.append(V(math.sin(a) * (0.094 + flare), neck.y + 0.008 - math.cos(a) * (0.082 + flare * 0.72), neck.z - 0.050 + lift * t))
        collar.append(row)
    to_neck = lambda p: (V(0, neck.y, p.z + 0.012) - p).normalized()
    _shell(f, collar, [[p + to_neck(p) * 0.0075 for p in row] for row in collar], ("cape", "lining"), "Chest_M")
    rim = [row[0] for row in collar[1:]] + collar[-1][1:-1] + [row[-1] for row in collar[:0:-1]]
    f.tube([p + to_neck(p) * 0.0036 for p in rim], [0.0042] * len(rim), "cord", "Chest_M", sides=6)
    for k in (4, 12, 20, 28, 36):
        f.tube([row[k] + to_neck(row[k]) * -0.0010 for row in collar[::2]], [0.0036, 0.0034, 0.0030, 0.0026, 0.0022], "cape", "Chest_M", sides=5)
        f.tube([row[k] + to_neck(row[k]) * 0.0085 for row in collar[::2]], [0.0032, 0.0030, 0.0026, 0.0022, 0.0018], "lining", "Chest_M", sides=5)

    # Two bats of gold hold it, with chains between them
    ends = []
    for s in (-1, 1):
        place, out = rows[1][0 if s > 0 else -1] + V(s * 0.004, -0.010, -0.010), V(0, 0, 0)
        out = (out + V(0, -0.6, 0)).normalized()
        turn = out.to_track_quat("Z", "Y").to_matrix().to_4x4()
        half = [(0, 0.011), (0.004, 0.016), (0.006, 0.010), (0.014, 0.017), (0.030, 0.020), (0.026, 0.006), (0.021, 0.001), (0.016, -0.006), (0.010, -0.004), (0.005, -0.010), (0, -0.017)]
        bm = bmesh.new()
        flat = half + [(-x, z) for x, z in half[-2:0:-1]]
        under, above = ([bm.verts.new((x * 0.92, z * 0.92, h)) for x, z in flat] for h in (-0.003, 0.004))
        bm.faces.new(under[::-1]), bm.faces.new(above)
        for k in range(len(flat)):
            m = (k + 1) % len(flat)
            bm.faces.new((under[k], under[m], above[m], above[k]))
        bmesh.ops.triangulate(bm, faces=[face for face in bm.faces if len(face.verts) > 4])
        bm.transform(Matrix.Translation(place) @ turn)
        f.add(bm, "gold", "Chest_M", bevel=0.0012, segments=1)
        f.ball(place + out * 0.0045, (0.0046, 0.0046, 0.0060), "ruby", "Chest_M", detail=(10, 8))
        ends.append(place + V(-s * 0.012, -0.002, -0.004))
    for drop in (0.050, ):
        way = []
        for k in range(17):
            u = k / 16
            p = ends[0].lerp(ends[1], u)
            p.z -= drop * 4 * u * (1 - u)
            p.y -= 0.052 * (4 * u * (1 - u)) ** 0.7
            way.append(p)
        for k, (a, b) in enumerate(zip(way, way[1:])):
            along, long = (b - a).normalized(), (b - a).length * 1.08
            f.lathe(a, along, [(0, 0.0020), (long * 0.25, 0.0040), (long * 0.75, 0.0040), (long, 0.0020)], "gold", "Chest_M", sides=6, squash=0.55 if k % 2 else 1.0)


def _pinstripe(name, color, stripe):
    """Dark cloth with thin lines along the leg."""
    def make(s):
        parts = s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeAttribute", attribute_name="leg").outputs["Vector"], parts.inputs[0])
        turn = s.math("MULTIPLY", s.math("ARCTAN2", parts.outputs[0], parts.outputs[1]), 26 / (2 * math.pi))
        off = s.math("ABSOLUTE", s.math("SUBTRACT", turn, s.math("ROUND", turn)))
        line = s.math("MULTIPLY", s.math("SUBTRACT", 1.0, s.ramp(off, 0.045, 0.10)), s.ramp(s.noise(120, 2), 0.30, 0.50))
        worn = s.ramp(s.noise(6, 4), 0.3, 0.7)
        base = s.mix(worn, s.rgb(tuple(c * 0.62 for c in color)), s.rgb(color))
        base = s.mix(s.math("MULTIPLY", s.ramp(s.noise(210, 2, 0.5, (1, 1, 0.3)), 0.42, 0.62), 0.25), base, s.rgb(tuple(c * 0.5 for c in color)))
        s.finish(s.mix(s.math("MULTIPLY", line, 0.80), base, s.rgb(stripe)), 0.0, 0.62, height=s.math("MULTIPLY", s.noise(330, 3), 0.12), lit=0.5)
    return surface.keep(name, make)


def _silk(name, color):
    """Smooth red cloth that shines. It has no painted dirt and no shadow of what is near it: that would stay on it as a stain when the figure moves."""
    def make(s):
        parts = s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeTexCoord").outputs["Object"], parts.inputs[0])
        base = s.mix(s.ramp(parts.outputs[2], 1.25, 0.45), s.rgb(tuple(c * 0.62 for c in color)), s.rgb(color))
        threads = s.noise(330, 3, 0.6)
        s.corners = lambda distance=0.05: s.value(1.0)
        s.noise = lambda *_, **__: s.value(1.0)  # its folds are whole lines
        s.finish(base, 0.0, s.math("ADD", s.math("MULTIPLY", threads, 0.15), 0.30), height=s.math("MULTIPLY", threads, 0.03), lit=0.10, shaped=0.30, relief=0.6)
    return surface.keep(name, make)


def _matt(material, name):
    s = surface.SURFACES[name]
    s.sockets["rough"] = s.value(0.88)
    s.show()
    return material


def _crest(name, color):
    """A bat in a coffin, woven into the back of the cape with a thread that is a little lighter."""
    s = surface.SURFACES[name]
    place = s.node("ShaderNodeSeparateXYZ")
    s.link(s.node("ShaderNodeTexCoord").outputs["Object"], place.inputs[0])
    x, z = s.math("ABSOLUTE", place.outputs[0]), s.math("SUBTRACT", place.outputs[2], 0.900)
    less, plus, times = (lambda a, b, kind=kind: s.math(kind, a, b) for kind in ("SUBTRACT", "ADD", "MULTIPLY"))
    above = lambda a, b: s.math("GREATER_THAN", a, b)
    most = lambda *of: of[0] if len(of) == 1 else s.math("MAXIMUM", of[0], most(*of[1:]))
    # How far it is outside of the coffin: its top, its bottom, and the two sides, above and below the shoulders
    coffin = most(less(z, 0.165), less(times(z, -1.0), 0.205), less(plus(times(x, 0.894), times(z, 0.447)), 0.1255), less(plus(times(x, 0.970), times(z, -0.243)), 0.0825))
    line = lambda middle, half: s.math("LESS_THAN", s.math("ABSOLUTE", less(coffin, middle)), half)
    # The bat: below the upper edge of its wings and above the lower one, which is cut in arches
    upper = plus(times(s.math("SINE", times(x, 46.0)), 0.026), 0.016)
    lower = plus(plus(times(x, 0.55), times(s.math("ABSOLUTE", s.math("SINE", times(x, 118.0))), 0.017)), -0.030)
    wings = times(above(upper, z), above(z, lower))
    ears = times(times(above(z, 0.0), above(plus(times(x, 1.5), 0.020), z)), s.math("LESS_THAN", x, 0.010))
    drop = s.math("LESS_THAN", plus(times(x, 1.7), s.math("ABSOLUTE", plus(z, 0.095))), 0.034)
    drawn = most(line(0.0, 0.0042), line(-0.013, 0.0016), wings, ears, drop)
    woven = times(times(drawn, above(place.outputs[1], 0.10)), s.ramp(s.noise(150, 2), 0.22, 0.42))
    s.sockets["color"] = s.mix(times(woven, 0.85), s.sockets["color"], s.rgb(color))
    s.show()


def _border(name, color):
    """Two lines of thread and a row of stitches between them, along the edge of the cape."""
    s = surface.SURFACES[name]
    parts = s.node("ShaderNodeSeparateXYZ")
    s.link(s.node("ShaderNodeAttribute", attribute_name="marks").outputs["Vector"], parts.inputs[0])
    far = parts.outputs[2]
    band = lambda middle, half: s.math("LESS_THAN", s.math("ABSOLUTE", s.math("SUBTRACT", far, middle)), half)
    place = s.node("ShaderNodeSeparateXYZ")
    s.link(s.node("ShaderNodeTexCoord").outputs["Object"], place.inputs[0])
    along = s.math("SINE", s.math("MULTIPLY", s.math("ADD", s.math("ADD", place.outputs[0], place.outputs[1]), place.outputs[2]), 330.0))
    stitches = s.math("MULTIPLY", band(0.032, 0.0042), s.math("GREATER_THAN", along, 0.0))
    thread = s.math("MULTIPLY", s.math("MAXIMUM", s.math("MAXIMUM", band(0.021, 0.0022), band(0.043, 0.0022)), stitches), s.ramp(s.noise(160, 2), 0.25, 0.45))
    s.sockets["color"] = s.mix(s.math("MULTIPLY", thread, 0.85), s.sockets["color"], s.rgb(color))
    s.show()


def _lace(name, color):
    """Thread with flowers in it, and the dark of what is below between them."""
    def make(s):
        cells = s.node("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE")
        cells.inputs["Scale"].default_value = 118.0
        s.link(s.node("ShaderNodeTexCoord").outputs["Object"], cells.inputs["Vector"])
        hole = s.math("MULTIPLY", s.ramp(cells.outputs["Distance"], 0.16, 0.30), s.ramp(s.noise(34, 2), 0.46, 0.54))
        base = s.mix(s.ramp(s.noise(16, 4), 0.3, 0.7), s.rgb(tuple(c * 0.86 for c in color)), s.rgb(color))
        s.finish(s.mix(s.math("MULTIPLY", hole, 0.62), base, s.rgb((0.20, 0.12, 0.13))), 0.0, 0.72, height=s.math("SUBTRACT", 0.8, s.math("MULTIPLY", hole, 0.7)), lit=0.45)
    return surface.keep(name, make)


def _lens(name):
    """Red glass: dark above, and full of light below, with a window in it that is not there."""
    def make(s):
        parts = s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeAttribute", attribute_name="place").outputs["Vector"], parts.inputs[0])
        x, z = parts.outputs[0], parts.outputs[2]
        low = s.ramp(z, 0.85, -0.85)
        light = s.mix(low, s.rgb((0.10, 0.0, 0.004)), s.rgb((0.80, 0.022, 0.012)))
        slant = s.math("ADD", z, s.math("MULTIPLY", x, -0.45))
        streak = s.math("MULTIPLY", s.ramp(slant, 0.30, 0.36), s.math("SUBTRACT", 1.0, s.ramp(slant, 0.56, 0.62)))
        inside = s.math("SUBTRACT", 1.0, s.ramp(s.math("SQRT", s.math("ADD", s.math("MULTIPLY", x, x), s.math("MULTIPLY", z, z))), 0.74, 0.84))
        s.finish((0.16, 0.0, 0.004), 0.0, 0.08, glow=s.mix(s.math("MULTIPLY", s.math("MULTIPLY", streak, inside), 0.75), light, s.rgb((0.85, 0.40, 0.36))), shaped=0)
    return surface.keep(name, make)
