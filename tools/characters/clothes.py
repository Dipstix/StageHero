"""Clothes and limbs that more than one character wears."""
import math

import bmesh
import numpy as np
from mathutils import Matrix, Vector

import sculpt
import surface
from kit import V, rounder


def ridges(way, broad):
    """Folds in cloth: round on top and sharp below. way counts them, and gives -1 to 1 or so times broad."""
    return (np.abs(np.sin(np.pi * way)) - 0.62) * broad


def wander(x, y, z, size):
    """Something that goes up and down without a pattern that anyone sees, from -1 to 1."""
    x, y, z = x / size, y / size, z / size
    return (np.sin(1.7 * x + 2.3 * y + 0.9 * z + 1.3) + np.sin(-2.1 * x + 1.1 * y + 1.9 * z + 4.0) + np.sin(0.7 * x - 2.6 * y + 2.2 * z + 2.1)) / 3


def _bell(x, middle, wide):
    return np.exp(-((x - middle) / wide) ** 2)


def _limb_folds(x, y, z, start, joint, end, amount, upper=1.0, lower=1.0, lines=None):
    """How much cloth on a limb stands out: it folds inside the joint, hangs from the top and heaps up at the end. All in millimetres. lines: gets what paint_folds needs."""
    out = 0.0
    turn = 0.0
    for a, b, first in ((start, joint, True), (joint, end, False)):
        line = b - a
        length = float(np.linalg.norm(line))
        line = line / length
        side = np.cross(line, (0, 1, 0.2))
        side /= np.linalg.norm(side)
        other = np.cross(line, side)
        dx, dy, dz = x - a[0], y - a[1], z - a[2]
        s = dx * line[0] + dy * line[1] + dz * line[2]
        angle = np.arctan2(dx * other[0] + dy * other[1] + dz * other[2], dx * side[0] + dy * side[1] + dz * side[2])
        odd = wander(x, y, z, 55.0)
        inside = (s > -0.001 * 0) & (s <= length) if not first else s <= length
        near = _bell(s, length if first else 0, 62)
        bend = (s - (length if first else 0) + 16 * np.sin(angle + 0.8) + 9 * odd) / 27
        part = near * ridges(bend, 6.0) * (0.55 + 0.45 * np.cos(angle - turn))
        if lines is not None:
            other_ = (s * 0.7 + 40 * np.sin(angle * 1.0 + 0.6) + 14 * odd) / 34 if first else (s + 9 * np.sin(angle * 1 + 2.0) + 7 * odd) / 21
            found = np.stack([bend, near * (0.55 + 0.45 * np.cos(angle - turn)), other_, upper * _bell(s, 35, 65) * 0.8 if first else lower * _bell(s, length, 58)], -1)
            lines.append(np.where(inside[..., None], found, 0.0 if first else lines[0]))
        if first:
            part = part + upper * _bell(s, 35, 65) * ridges((s * 0.7 + 40 * np.sin(angle * 1.0 + 0.6) + 14 * odd) / 34, 5.6)
            part = part + upper * _bell(s, length * 0.58, 60) * ridges((s * 0.6 - 34 * np.sin(angle + 1.9) + 16 * odd) / 41, 4.2)
        else:
            part = part + lower * _bell(s, length, 58) * ridges((s + 9 * np.sin(angle * 1 + 2.0) + 7 * odd) / 21, 4.4)
            part = part + _bell(s, length * 0.42, 60) * ridges((s * 0.6 + 30 * np.sin(angle + 2.5) + 12 * odd) / 36, 4.4)
        out = np.where(inside, part, out)
    return out * amount


def paint_folds(part, *lines):
    """The material draws a sharp line into the folds of a part, and light beside it. lines: which fold a point is on, and how deep that is there, by turns, for each kind of fold."""
    lines = [np.broadcast_to(np.asarray(line, np.float32), len(part.data.vertices)) for line in lines] + [np.zeros(len(part.data.vertices), np.float32)] * (8 - len(lines))
    for i, two in enumerate((lines[0:4], lines[4:8])):
        for name, pair in (("a", two[0:2]), ("b", two[2:4])):
            part.data.attributes.new(f"fold{i}{name}", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.stack([*pair, np.zeros(len(pair[0]), np.float32)], 1).ravel())


def top(f, material, rings, wide=(0.078, 0.062, 0.056, 0.050), folds=1.0, short=None, gap=None, thick=9.0, faces=12000, soft=30, sleeves=True, holes=None, stiff=1.0, body_=None):
    """What is worn on the upper body, in one piece with its sleeves, and with the folds that arms and a waist make.
    rings: (height, half the width, half the depth, how far to the front) from the hem to the neck, as people.shape gives them.
    short: how far down the upper arm a short sleeve goes. holes: how wide the holes for the arms are, without sleeves. stiff: below 1 it follows the arms less. body_: gets the clay, for what is below the cloth. gap: (height, angle) from below to above, for what is open at the front."""
    rings = np.array(rings, np.float32) * 1000
    bones = f.bones
    arms = []
    for side in "LR":
        shoulder, elbow, wrist, scapula = (np.array(tuple(bones.side(n, side)), np.float32) * 1000 for n in ("Shoulder", "Elbow", "Wrist", "Scapula"))
        arms.append((side, scapula, shoulder, elbow, elbow + (wrist - elbow) * 0.90))
    a, b, c_, d = (w * 1000 for w in wide)
    reach = 640 if short is None else 420
    c = sculpt.Clay((-reach, rings[:, 3].min() - rings[:, 2].max() - 30, min(rings[0, 0] - 14, (960 if short is None else 2000))), (reach, rings[:, 3].max() + rings[:, 2].max() + 30, rings[-1, 0] + 14), voxel=4.2 if short is None else 3.8)
    fine = np.arange(rings[0, 0] - 14, rings[-1, 0] + 15, 4.0)
    smooth = lambda values: np.convolve(np.pad(np.interp(fine, rings[:, 0], values), 6, "edge"), np.hanning(15)[1:-1] / np.hanning(15).sum(), "valid")

    def body(x, y, z, less=0.0):
        w, h, m = (np.interp(z, fine, smooth(rings[:, i])) for i in (1, 2, 3))
        w, h = w - less, h - less
        one = np.sqrt((x / w) ** 2 + ((y - m) / h) ** 2)
        two = np.sqrt((x / w ** 2) ** 2 + ((y - m) / h ** 2) ** 2)
        return one * (one - 1) / np.maximum(two, 1e-6)

    ends = lambda z: np.maximum(z - rings[-1, 0], rings[0, 0] - z)
    low, high = c.low, c.low + np.array(c.far.shape) * c.voxel
    c.cut_field(low, high, lambda x, y, z: np.maximum(body(x, y, z), ends(z)), k=1, carve=False)
    for side, scapula, shoulder, elbow, wrist in arms if sleeves else ():
        c.path([scapula + (shoulder - scapula) * 0.1, shoulder - (0, 0, 4)], [a * 0.86, a * 0.98], k=soft)
        if short is None:
            way = [shoulder - (0, 0, 4), shoulder + (elbow - shoulder) * 0.3, shoulder + (elbow - shoulder) * 0.65, elbow, elbow + (wrist - elbow) * 0.3, elbow + (wrist - elbow) * 0.65, wrist]
            c.path(way, [a * 0.98, a * 0.97, b * 1.04, b, b * 0.99, c_ * 1.02, d], k=soft)
        else:
            c.path([shoulder - (0, 0, 4), shoulder + (elbow - shoulder) * short * 0.5, shoulder + (elbow - shoulder) * short], [a * 0.98, a * 0.97, b * 1.04], k=soft)
    if body_:
        body_(c)
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    if short is not None:
        arms = [(side, scapula, shoulder, elbow, shoulder + (elbow - shoulder) * short) for side, scapula, shoulder, elbow, _ in arms]
    for side, scapula, shoulder, elbow, wrist in arms if sleeves else ():
        part = c.axes[0] > 150 if side == "L" else c.axes[0] < -150
        px = c.axes[0][part][:, None, None]
        fade = np.clip((np.abs(px) - 150) / 60, 0, 1)
        c.far[part] -= _limb_folds(px, y, z, shoulder, elbow, wrist, 1.35 * folds, lower=1.0) * fade if short is None else _limb_folds(px, y, z, shoulder, wrist, wrist + (elbow - shoulder) * 0.2, 1.1 * folds, lower=0.0) * fade
        way = (wrist - (elbow if short is None else shoulder)) / np.linalg.norm(wrist - (elbow if short is None else shoulder))
        c.far[part] = np.maximum(c.far[part], (px - wrist[0]) * way[0] + (y - wrist[1]) * way[1] + (z - wrist[2]) * way[2])  # the end of the sleeve is open
    # From the armpits to the chest and the waist, and around the waist
    odd = wander(x, y, z, 80.0)
    at = np.abs(x)
    arm_z, waist = arms[0][2][2], rings[0, 0] + 0.30 * (rings[-1, 0] - rings[0, 0])
    fan = np.arctan2(arm_z - 40 - z, np.maximum(230 - at, 20))
    away = np.sqrt((230 - at) ** 2 + (arm_z - 40 - z) ** 2)
    on_body = np.clip((215 - at) / 50, 0, 1)
    c.far -= folds * on_body * _bell(away, 105, 60) * ridges(fan * 3.4 + 0.45 * odd, 3.8)
    c.far -= folds * on_body * _bell(z, waist, 70) * np.clip(at / 110, 0.25, 1) * ridges((z + 0.22 * at * np.sign(x) + 15 * odd) / 33, 4.2)
    c.far -= folds * on_body * _bell(z, rings[0, 0], 60) * ridges((np.arctan2(x, -y) * 120 + 16 * odd) / 42, 2.6)
    if gap is not None:
        heights, angles = np.array([g[0] for g in gap], np.float32) * 1000, np.array([g[1] for g in gap], np.float32)
        m = np.interp(c.axes[2], rings[:, 0], rings[:, 3])[None, None, :]
        turn = np.abs(np.arctan2(x, -(y - m)))
        open_ = (turn - np.interp(c.axes[2], heights, angles)[None, None, :]) * np.sqrt(x ** 2 + (y - m) ** 2)
        near = turn < np.interp(c.axes[2], heights, angles)[None, None, :] + 0.6
        inner = np.where(near, body(x, y, z, thick), 60.0)
        c.far = np.maximum(c.far, -np.minimum(np.where(y < m, open_, 60.0), inner))

    if holes:  # the arms come through, and not through the cloth
        for _, scapula, shoulder, elbow, _ in arms:
            line_ = (elbow - shoulder) / np.linalg.norm(elbow - shoulder)
            c.path([shoulder - line_ * 8, shoulder + line_ * 160], holes * 1000, k=3, carve=True)
    chain = {side: f.bend(f"Scapula_{side}", f"Shoulder_{side}", f"Elbow_{side}", f"Wrist_{side}") for side in "LR"}
    line = f.along("Root_M", "Spine1_M", "Spine2_M", "Spine3_M", "Chest_M", "Neck_M")
    shoulders = {side: (V(*shoulder) / 1000, V(*elbow) / 1000) for side, _, shoulder, elbow, _ in arms}

    def weights(point):
        side = "L" if point.x > 0 else "R"
        start, end = shoulders[side]
        axis = end - start
        t = max(-0.25, min(1.0, (point - start).dot(axis) / axis.length_squared))
        arm = (point - start - axis * t).length / wide[0]
        share = max(0.0, min(1.0, ((abs(point.x) / 0.165 - arm) + 0.20) / 0.75))
        share = share * share * (3 - 2 * share)
        if abs(point.x) > 0.27:
            share = 1.0
        share *= stiff
        mixed = {}
        for name, w in line(point):
            mixed[name] = mixed.get(name, 0) + w * (1 - share)
        for name, w in chain[side](point):
            name = f"Elbow_{side}" if name.startswith("Wrist") else name
            mixed[name] = mixed.get(name, 0) + w * share
        return [(n, w) for n, w in mixed.items() if w > 0]

    part = f.add(c.mesh(V(0, 0, 0), faces), material, weights, sharp=100)
    x, y, z = (np.array([v.co for v in part.data.vertices], np.float32) * 1000).T
    odd, at = wander(x, y, z, 80.0), np.abs(x)
    limbs = np.zeros((len(x), 4), np.float32)
    for side, scapula, shoulder, elbow, wrist in arms if sleeves else ():
        found = []
        _limb_folds(x, y, z, shoulder, *((elbow, wrist) if short is None else (wrist, wrist + (elbow - shoulder) * 0.2)), 1.0, lower=1.0 if short is None else 0.0, lines=found)
        found[1][:, 1::2] *= (np.clip((at - 150) / 60, 0, 1) * min(1.0, 0.8 * folds))[:, None]
        limbs = np.where((x > 0 if side == "L" else x < 0)[:, None], found[1], limbs)
    on_body = np.clip((215 - at) / 50, 0, 1) * min(1.0, 0.8 * folds)
    away = np.sqrt((230 - at) ** 2 + (arm_z - 40 - z) ** 2)
    paint_folds(part, *limbs.T, np.arctan2(arm_z - 40 - z, np.maximum(230 - at, 20)) * 3.4 + 0.45 * odd, on_body * _bell(away, 105, 60), (z + 0.22 * x + 15 * odd) / 33, on_body * _bell(z, waist, 70) * np.clip(at / 110, 0.25, 1))
    part_tree = sculpt.tree(part)

    def on(point, toward=None, out=0.0):
        """The place on the cloth that is the nearest to a point."""
        hit, normal, _, _ = part_tree.find_nearest(point) if toward is None else part_tree.ray_cast(point, toward)
        return (hit + normal * out, normal) if hit else (point, V(0, -1, 0))
    return part, weights, on


def under(f, part, own, cover, weights, hole=0.10, near=0.012, far=0.100):
    """What part is under another piece of clothing moves with that piece, so that it never comes through. Further on, its own weights take over little by little.
    What nobody can ever see of it is left out. hole: how wide the holes for the arms are. The sleeves go through them, and all around them the cloth is below."""
    mesh, tree = part.data, sculpt.tree(cover)
    edges = [[] for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        edges[a].append(b)
        edges[b].append(a)
    for turn in range(5):  # tuck it in, and make it smooth again around the holes
        around = []
        for vertex in mesh.vertices:
            side = "L" if vertex.co.x > 0 else "R"
            shoulder, elbow = f.bones.side("Shoulder", side), f.bones.side("Elbow", side)
            along = (elbow - shoulder).normalized()
            middle = shoulder + along * (vertex.co - shoulder).dot(along)
            out = vertex.co - middle
            hit, normal, _, distance = tree.find_nearest(vertex.co)
            if normal.dot(V(hit.x, hit.y - f.bones["Chest_M"].y, 0)) < 0 or out.length > hole + 0.080:
                continue  # below it already, or far from the arms
            if distance < 0.045:
                around.append(vertex)
            if distance < 0.040 and out.length > hole - 0.004:
                if (vertex.co - hit).dot(normal) > -0.012 and (hit - shoulder - along * (hit - shoulder).dot(along)).length > hole - 0.002:
                    vertex.co = hit - normal * 0.012
            elif distance < 0.030 and out.length > hole - 0.014 and (vertex.co - shoulder).dot(along) > -0.03:
                vertex.co = middle + out.normalized() * (hole - 0.014)
        if turn < 4:
            smooth = [(vertex, vertex.co.lerp(sum((mesh.vertices[k].co for k in edges[vertex.index]), V(0, 0, 0)) / len(edges[vertex.index]), 0.6)) for vertex in around if edges[vertex.index]]
            for vertex, place in smooth:
                vertex.co = place
    mesh.update()
    hidden, places = [], []
    for vertex in mesh.vertices:
        hit = tree.ray_cast(vertex.co - vertex.normal * 0.004, vertex.normal, 0.075)[0]
        close, _, _, distance = tree.find_nearest(vertex.co)
        hidden.append(hit is not None)
        t = 0.0 if hit is not None else max(0.0, min(1.0, (distance - near) / (far - near)))
        places.append((vertex.co.copy(), hit or close, t * t * (3 - 2 * t)))
    part.vertex_groups.clear()
    after = iter(places)

    def mixed(_):
        at, over, share = next(after)
        return [(n, w * (1 - share)) for n, w in weights(over)] + [(n, w * share) for n, w in own(at)]

    f.weigh(part, mixed)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    for _ in range(3):  # keep a good margin under the edge
        hidden = [here and all(hidden[edge.other_vert(v).index] for edge in v.link_edges) for here, v in zip(hidden, bm.verts)]
    bmesh.ops.delete(bm, geom=[face for face in bm.faces if all(hidden[v.index] for v in face.verts)], context="FACES")
    bm.to_mesh(mesh)
    bm.free()


def armholes(f, cover, material, weights, wide, radius=0.0060):
    """A bound edge around the holes for the arms."""
    tree = sculpt.tree(cover)
    for side in "LR":
        shoulder, elbow = f.bones.side("Shoulder", side), f.bones.side("Elbow", side)
        along = (elbow - shoulder).normalized()
        across = along.cross(V(0, 1, 0)).normalized()
        other = along.cross(across)
        ring = []
        for k in range(48):
            a = 2 * math.pi * k / 48
            out = across * math.cos(a) + other * math.sin(a)
            hit = tree.ray_cast(shoulder + along * 0.30 + out * (wide + 0.004), -along, 0.5)[0]
            if hit:
                ring.append(hit)
        for _ in range(2):
            ring = [(ring[k - 1] + ring[k] * 2 + ring[(k + 1) % len(ring)]) / 4 for k in range(len(ring))]
        f.tube(ring + ring[:1], [radius] * (len(ring) + 1), material, weights, sides=8, closed=False)


def limb(f, points, radii, material, bones, joint=1, folds=1.0, faces=1800, up=V(0, 1, 0), around=40, sharp=100, shaped=1.0):
    """A leg of trousers with folds. points and radii as for a tube; joint says which three of them are the start, the bend and the end."""
    start, bend, end = (np.array(tuple(p), np.float32) * 1000 for p in joint)
    way, size = [Vector(p) for p in points], [(r, r) for r in radii]
    for _ in range(2):
        way, size = rounder(way, size)
    rows = []
    length = sum((b - a).length for a, b in zip(way, way[1:]))
    count = int(length / 0.0075)
    far, k = 0.0, 0
    for i in range(count + 1):
        want = length * i / count
        while k < len(way) - 2 and far + (way[k + 1] - way[k]).length < want:
            far += (way[k + 1] - way[k]).length
            k += 1
        t = min(1.0, (want - far) / max(1e-6, (way[k + 1] - way[k]).length))
        rows.append((way[k].lerp(way[k + 1], t), (way[min(k + 2, len(way) - 1)] - way[max(k - 1, 0)]).normalized(), size[k][0] + (size[k + 1][0] - size[k][0]) * t))
    bm = bmesh.new()
    rings = []
    for place, along, r in rows:
        x = up.cross(along).normalized()
        y = along.cross(x)
        ring = [place + (x * math.cos(2 * math.pi * q / around) + y * math.sin(2 * math.pi * q / around)) * r for q in range(around)]
        a = np.array([tuple(p) for p in ring], np.float32) * 1000
        out = _limb_folds(a[:, 0], a[:, 1], a[:, 2], start, bend, end, folds, upper=0.8) if folds else np.zeros(around)
        if shaped:
            to = np.array([-(p - place).normalized().y for p in ring], np.float32)  # 1 at the front of the leg, -1 behind
            before, behind = np.maximum(to, 0), np.maximum(-to, 0)
            up_, low_ = (start - bend)[2] / 1000, (end - bend)[2] / 1000
            from_knee = (place.z * 1000 - bend[2])
            out = out + shaped * (9 * _bell(from_knee, -2, 38) * before ** 1.4 - 5 * _bell(from_knee, -62, 26) * before + 6 * _bell(from_knee, up_ * 520, 110) * before
                                  - 7 * _bell(from_knee, 4, 40) * behind + 10 * _bell(from_knee, low_ * 290, 75) * behind - 4 * _bell(from_knee, low_ * 800, 70) * behind)
            if folds:
                wave = 5 * np.sin(2 * np.arctan2(a[:, 0] - place.x * 1000, place.y * 1000 - a[:, 1]))
                out = out + folds * behind * _bell(from_knee, 0, 52) * ridges((from_knee + wave) / 19, 7.0)
                out = out + folds * _bell(from_knee, low_ * 930, 55) * ridges((from_knee + 2.2 * wave + 9 * to) / 23, 5.0)
        rings.append([bm.verts.new(p + (p - place).normalized() * float(o) / 1000) for p, o in zip(ring, out)])
    for one, two in zip(rings, rings[1:]):
        for q in range(around):
            bm.faces.new((one[q], one[(q + 1) % around], two[(q + 1) % around], two[q]))
    bm.faces.new(rings[0]), bm.faces.new(rings[-1])
    part = f.add(sculpt.fewer(bm, faces), material, bones, sharp=sharp)
    if folds:
        p = np.array([v.co for v in part.data.vertices], np.float32) * 1000
        found = []
        _limb_folds(p[:, 0], p[:, 1], p[:, 2], start, bend, end, 1.0, upper=0.8, lines=found)
        found[1][:, 1::2] *= min(1.0, folds)
        lines = list(found[1].T)
        if shaped:
            order = np.argsort([row[0].z for row in rows])
            heights = [rows[i][0].z * 1000 for i in order]
            mx, my = (np.interp(p[:, 2], heights, [rows[i][0][axis] * 1000 for i in order]) for axis in (0, 1))
            turn = np.arctan2(p[:, 0] - mx, my - p[:, 1])
            from_knee, wave, low_ = p[:, 2] - bend[2], 5 * np.sin(2 * turn), (end - bend)[2] / 1000
            lines += [(from_knee + wave) / 19, np.maximum(-np.cos(turn), 0) * _bell(from_knee, 0, 52), (from_knee + 2.2 * wave + 9 * np.cos(turn)) / 23, _bell(from_knee, low_ * 930, 55)]
        paint_folds(part, *lines)
    return part


def cuff(f, side, material, wide, start=0.80, long=0.15, turned=True):
    """The end of a sleeve, turned back or knitted. wide is how wide the sleeve is there."""
    elbow, wrist = f.bones.side("Elbow", side), f.bones.side("Wrist", side)
    along = wrist - elbow
    n = along.length
    if turned:
        outline = [(0, wide - 0.004), (0.003, wide + 0.006), (0.010, wide + 0.010), (n * long * 0.5, wide + 0.011), (n * long * 0.92, wide + 0.012), (n * long, wide + 0.009), (n * long, wide + 0.003), (n * long * 0.8, wide - 0.004), (n * long * 0.4, 0.030)]
    else:
        outline = [(0, wide + 0.002), (0.006, wide + 0.003), (0.012, wide - 0.004), (n * long * 0.6, wide - 0.010), (n * long, wide - 0.011), (n * long + 0.002, wide - 0.016), (n * long * 0.7, 0.028)]
    f.lathe(elbow.lerp(wrist, start), along, outline, material, f"Elbow_{side}", sides=28, closed=False)


def leg(f, side, material, thick=1.0):
    """A bare leg from above the knee down, with a kneecap and a calf."""
    knee, ankle = f.bones.side("Knee", side), f.bones.side("Ankle", side)
    down = (ankle - knee) * 1000
    c = sculpt.Clay((-85, -95, down.z - 10), (100, 125, 80), voxel=3.0)
    way = lambda t, back=0.0, aside=0.0: tuple(down * t + V(aside, back, 0))
    c.path([(0, 2, 60), way(0), way(0.25, 3), way(0.62, 2), way(0.95)], [52 * thick, 46 * thick, 45 * thick, 36 * thick, 30 * thick])
    c.ball(way(0.0, -36 * thick), (24 * thick, 15 * thick, 28 * thick), k=14)
    c.ball(way(0.10, -36 * thick), (13 * thick, 11 * thick, 15 * thick), k=12)
    for s in (-1, 1):
        c.ball(way(0.27, 26 * thick, s * 15 * thick), (24 * thick, 25 * thick, 76 * thick), k=16)
    c.path([way(0.12, -34 * thick), way(0.8, -24 * thick)], [10, 8], k=12)
    f.add(c.mesh(knee, 2000), material, f.bend(f"Hip_{side}", f"Knee_{side}", f"Ankle_{side}", reach=0.055), sharp=100)


def collar(f, material, chest, neck, bones="Chest_M", wide=0.050, tip=0.038, up=0.0, spread=0.010):
    """A shirt collar with points. wide is how far it comes down, tip how much longer its points are."""
    for s in (-1, 1):
        rows = []
        for j in range(6):
            v = j / 5
            row = []
            for i in range(17):
                t = i / 16  # from the front to the back
                a = 0.16 + (math.pi - 0.16) * t
                r = 0.066 + 0.010 * math.sin(math.pi * v) + spread * v
                long = wide * (0.80 + 0.20 * t) + tip * max(0.0, 1 - abs(t - 0.13) / 0.22) ** 1.3
                a -= 0.30 * v * max(0.0, 1 - t * 4)
                high = neck.z + 0.016 + up - 0.040 * (1 - t) ** 2.2 - long * v
                out = max(0.0, neck.z - high) * (0.40 + 0.62 * math.sin(a) ** 2)
                row.append(V(s * math.sin(a) * (r + out), neck.y + 0.012 - math.cos(a) * (r + out), high))
            rows.append(row)
        f.sheet(rows, material, bones, thickness=0.004, subdivide=0)


def seams(f, material, weights, on, low, arm=None, radius=0.0013):
    """Where the pieces of a coat or a shirt are sewn together: down both sides, and twice around each armhole. arm is how wide the sleeve is there."""
    chest = f.bones["Chest_M"]
    for side, s in (("L", 1), ("R", -1)):
        shoulder, elbow = f.bones.side("Shoulder", side), f.bones.side("Elbow", side)
        high = shoulder.z - 0.125
        line = [on(V(s * 0.226, chest.y + 0.012, low + (high - low) * k / 18), V(-s, 0, 0), 0.0004)[0] for k in range(19)]
        line = [p for i, p in enumerate(line) if all(abs((q - p).x) < 0.012 for q in line[max(0, i - 1):i])]  # and not on the sleeve
        for i in range(1, len(line)):
            if line[i].z - line[i - 1].z > 0.03:
                line = line[:i]
                break
        f.tube(line, [radius] * len(line), material, weights, sides=5)
        if arm:
            along = (elbow - shoulder).normalized()
            across = along.cross(V(0, 1, 0)).normalized()
            other = along.cross(across)
            for far in (0.004, 0.011):
                ring = [on(shoulder + along * far + (across * math.cos(a) + other * math.sin(a)) * arm * 1.15, None, 0.0004)[0] for a in [2 * math.pi * k / 32 for k in range(32)]]
                for _ in range(2):
                    ring = [(ring[k - 1] + ring[k] * 2 + ring[(k + 1) % 32]) / 4 for k in range(32)]
                    ring = [on(p, None, 0.0005)[0] for p in ring]
                f.tube(ring + ring[:1], [radius] * 33, material, weights, sides=5, closed=False)


def around_arm(f, side, on, low, high, material, weights, out=0.002, count=28, rows=3):
    """A band of other cloth, sewn on around a sleeve. low and high: from where to where along the upper arm. Gives its two edges."""
    shoulder, elbow = f.bones.side("Shoulder", side), f.bones.side("Elbow", side)
    way = (elbow - shoulder).normalized()
    up = (V(0, 0, 1) - way * way.z).normalized()
    aside = way.cross(up)
    ring = lambda t: [on(shoulder.lerp(elbow, t), up * math.cos(a) + aside * math.sin(a), out)[0] for a in [2 * math.pi * k / count for k in range(count + 1)]]
    band = [ring(low + (high - low) * i / (rows - 1)) for i in range(rows)]
    f.sheet(band, material, weights, thickness=0.0015, subdivide=0)
    return band[0], band[-1]


def seam(f, places, material, bones, on=None, radius=0.0016, out=0.0004):
    """A line of thick thread on cloth, or a hem."""
    points = [on(p, out=out)[0] for p in places] if on else places
    f.tube(points, [radius] * len(points), material, bones, sides=6)


def sleeve(f, side, material, wide=(0.078, 0.062, 0.056, 0.050), cuff=None):
    """From the shoulder to the wrist, with a few folds at the elbow."""
    shoulder, elbow, wrist = (f.bones.side(n, side) for n in ("Shoulder", "Elbow", "Wrist"))
    inside = f.bones.side("Scapula", side).lerp(shoulder, 0.55)
    deep = f.bones.side("Scapula", side).lerp(shoulder, 0.20)  # far enough in the body to stay there when the arm goes up
    points = [deep, inside, shoulder.lerp(inside, 0.15), shoulder.lerp(elbow, 0.25), shoulder.lerp(elbow, 0.55), shoulder.lerp(elbow, 0.80), shoulder.lerp(elbow, 0.90), elbow, elbow.lerp(wrist, 0.10), elbow.lerp(wrist, 0.22), elbow.lerp(wrist, 0.55), elbow.lerp(wrist, 0.84), elbow.lerp(wrist, 0.91), elbow.lerp(wrist, 0.96)]
    a, b, c, d = wide
    radii = [a * 0.60, a * 0.80, a * 1.04, a, b * 1.05, b * 0.97, b * 1.10, b * 0.98, b * 1.08, b * 0.95, c, d, d * 0.80, 0.029]  # closed around the wrist
    arm = f.along(f"Scapula_{side}", f"Shoulder_{side}", f"Elbow_{side}", f"Wrist_{side}")
    # The end stays with the forearm, as the cuff does, and does not go along when the hand bends.
    f.tube(points, radii, material, lambda point: [(f"Elbow_{side}" if name.startswith("Wrist") else name, share) for name, share in arm(point)], sides=20, smooth_path=1)
    if cuff:
        along = wrist - elbow
        f.lathe(elbow.lerp(wrist, 0.80), along, [(0, d - 0.002), (0.006, d + 0.007), (along.length * 0.14, d + 0.010), (along.length * 0.155, d + 0.006), (along.length * 0.150, d - 0.004), (along.length * 0.08, 0.030)], cuff, f"Elbow_{side}", sides=20, closed=False)


def trousers(f, side, material, wide=(0.098, 0.082, 0.062, 0.056, 0.060), tucked=False, folds=1.0, faces=2300, thread=None):
    """tucked: they end inside a boot, and do not come through it. thread: what the seam on the outside is sewn with."""
    hip, knee, ankle = (f.bones.side(n, side) for n in ("Hip", "Knee", "Ankle"))
    out = V(0.012 if side == "L" else -0.012, 0, 0)
    points = [hip + V(0, 0.005, 0.075) - out, hip + out * 0.5, hip.lerp(knee, 0.3) + out * 0.5, hip.lerp(knee, 0.7), hip.lerp(knee, 0.9), knee, knee.lerp(ankle, 0.10), knee.lerp(ankle, 0.3), knee.lerp(ankle, 0.6), knee.lerp(ankle, 0.85), knee.lerp(ankle, 0.97)]
    a, b, c, d, e = wide
    radii = [a * 0.92, a, b * 1.08, c * 1.12, c * 1.02, c * 1.08, c * 0.98, d * 1.08, d, d, e]
    if tucked: points[-3:], radii[-3:] = [knee.lerp(ankle, 0.6), knee.lerp(ankle, 0.75)], [d * 0.92, d * 0.72]
    weights = f.bend(f"Hip_{side}", f"Knee_{side}", f"Ankle_{side}")
    limb(f, points, radii, material, weights, (hip, knee, ankle), folds=folds, faces=faces)
    mesh = f.parts[-1].data  # for what is woven along the leg: which way each point is from the middle of it
    place = np.array([v.co for v in mesh.vertices], np.float32)
    line = np.array([tuple(p) for p in (ankle, knee, hip)], np.float32)
    away = np.stack([place[:, i] - np.interp(place[:, 2], line[:, 2], line[:, i]) for i in (0, 1)] + [np.ones(len(place), np.float32)], 1)
    mesh.attributes.new("leg", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", away.astype(np.float32).ravel())
    if thread:
        cloth, s = sculpt.tree(f.parts[-1]), 1 if side == "L" else -1
        for ahead in (-0.006, 0.006):
            line = []
            for k in range(26):
                middle = hip.lerp(knee, k / 13) if k < 13 else knee.lerp(ankle, (k - 13) / 12 * (0.55 if tucked else 0.92))
                hit = cloth.ray_cast(middle + V(s * 0.3, ahead, 0), V(-s, 0, 0))[0]
                if hit:
                    line.append(hit + V(s * 0.0006, 0, 0))
            f.tube(line, [0.0014] * len(line), thread, weights, sides=4)


# How a boot is shaped before the joint of the toes, in millimetres: (how far ahead of it, half as wide, how high), and how round its edges are
TOES = {
    "point": ([(-70, 60, 130), (-10, 47, 88), (40, 36, 58), (80, 22, 42), (106, 14, 35)], 11),
    "square": ([(-70, 60, 130), (-10, 48, 88), (40, 45, 66), (80, 40, 52), (94, 36, 46)], 14),
    "work": ([(-70, 62, 135), (-10, 53, 98), (35, 54, 86), (75, 50, 74), (98, 42, 62)], 22),
}


def boot(f, side, leather, sole, trim, high=0.62, buckles=2, heel=0.034, toe="square", cap=None, stitch=None, thick=0.022):
    """A boot up to the shin. high is how far up the shin it goes. trim is around the top, if any. toe: one of TOES. cap: what a cap over the toes is made of, stitch: the thread around the sole. thick: the sole."""
    knee, ankle, toes = (f.bones.side(n, side) for n in ("Knee", "Ankle", "Toes"))
    shin, foot = f"Knee_{side}", f"Ankle_{side}"
    ahead = V(toes.x - ankle.x, toes.y - ankle.y, 0)
    length = ahead.length
    ahead.normalize()
    turn = Matrix((ahead.cross(V(0, 0, 1)), ahead, V(0, 0, 1))).transposed().to_4x4()
    ground = V(ankle.x, ankle.y, 0)
    low = ankle - knee

    c = sculpt.Clay((-125, -length * 1000 - 140, -4), (135, 115, (knee + low * (1 - high)).z * 1000 + 80), voxel=3.0)
    mm = lambda p: tuple((p - ground) * 1000)

    def limb(start, end, a, b, steps=0):
        c.path([mm(start), mm(end)], [a * 1000, b * 1000], k=9)

    limb(knee + low * (1 - high), ankle + V(0, 0, 0.02), 0.069 if trim else 0.050, 0.054 if trim else 0.049)
    limb(ankle, ground - ahead * 0.028 + V(0, 0, heel + 0.028), 0.052, 0.044)
    limb(ground + ahead * 0.02 + V(0, 0, heel + 0.050), ground + ahead * (length + 0.01) + V(0, 0, heel * 0.6 + 0.032), 0.049, 0.040)
    limb(ground - ahead * 0.030 + V(0, 0, heel + 0.026), ground + ahead * (length + 0.02) + V(0, 0, 0.032), 0.041, 0.037)  # down to the sole
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    along, bend, top_ = x * ahead.x + y * ahead.y, length * 1000, (knee + low * (1 - high)).z * 1000
    across = np.abs(x * -ahead.y + y * ahead.x)
    shape, r = TOES[toe]
    far_, wide_, high_ = (np.array(values, np.float32) for values in zip(*shape))
    width, height, end = np.interp(along - bend, far_, wide_), np.interp(along - bend, far_, high_), bend + far_[-1]
    c.far = np.where(along > bend - 60, np.maximum(c.far, np.maximum(across - width, z - height)), c.far)
    toes_ = np.sqrt(np.maximum(across - width + r, 0) ** 2 + np.maximum(z - height + r, 0) ** 2 + np.maximum(along - end + r, 0) ** 2) - r
    toes_ = np.maximum(np.maximum(toes_, bend - 25 - along), 5 - z)
    soft = np.maximum(9 - np.abs(c.far - toes_), 0) / 9
    c.far = np.minimum(c.far, toes_) - soft ** 2 * 9 / 4
    c.far = np.maximum(c.far, z - top_)
    odd = wander(x, y, z, 40.0)
    c.far -= _bell(z, ankle.z * 1000 + 14, 34) * ridges((z + 0.35 * along + 7 * odd) / 17, 2.6)  # it creases at the ankle, and behind the toes
    c.far -= _bell(along, bend - 6, 26) * ridges((along + 6 * np.sin(x / 14)) / 14, 2.0) * np.clip((z - 40) / 25, 0, 1)
    c.far = np.maximum(c.far, (heel * 1000 - 4) * np.clip(1 - (along - 20) / (bend - 20), 0, 1) + 12 - z)  # it stands on the sole, and not through it
    edge = bend + 34 - across ** 2 * 0.006  # where the cap over the toes begins
    c.far += 1.8 * np.exp(-((along - edge) / 3.0) ** 2)
    c.far += 1.5 * np.exp(-((across - 0.55 * width - 0.10 * np.maximum(bend - along, 0)) / 2.6) ** 2) * (along < edge) * (along > 20) * (z > 40)  # a seam along each side
    leather_ = f.add(c.mesh(ground, 2600), leather, f.foot(side), sharp=100)
    if cap:
        c.far = np.maximum(np.maximum(c.far - 2.0, edge + 1 - along), 11 - z)
        f.add(c.mesh(ground, 800), cap, f.foot(side), sharp=70)
    climb = lambda point: (heel - 0.004) * max(0.0, min(1.0, 1 - ((point - ground).dot(ahead) - 0.02) / (length - 0.02)))
    rim = [(-0.076, 0.0), (-0.073, 0.018), (-0.062, 0.032), (-0.040, 0.041), (0.0, 0.041), (length * 0.45, 0.040)] + [(length + a / 1000, b / 1000 + 0.0055) for a, b, _ in shape[1:-1]]
    rim += [(length + (far_[-1] - r * 0.4) / 1000, wide_[-1] / 1000 + 0.004), (length + (far_[-1] + 4) / 1000, (wide_[-1] - r * 0.6) / 1000 + 0.002), (length + (far_[-1] + 6) / 1000, 0.0)]
    aside = turn.to_3x3() @ V(1, 0, 0)
    ring = [ground + ahead * a + aside * b for a, b in rim] + [ground + ahead * a - aside * b for a, b in rim[-2::-1]]
    inner = ground + ahead * length * 0.5
    lift = lambda up, by=1.0: [inner.lerp(p, by) + V(0, 0, up + climb(inner.lerp(p, by))) for p in ring]
    f.sheet([lift(0, 0.002), lift(0, 0.25), lift(0, 0.45), lift(0, 0.62), lift(0, 0.80), lift(0, 0.96), lift(thick * 0.2), lift(thick * 0.85), lift(thick, 0.985), lift(thick, 0.80)], sole, f.foot(side), thickness=0, subdivide=0)
    if stitch:
        f.tube([p + V(0, 0, 0.0008) for p in lift(thick, 0.968)], [0.0017] * len(ring), stitch, f.foot(side), sides=5, closed=False)
        tree = sculpt.tree(leather_)
        for turn_, deep in ((0.0, 0.052), (0.0, 0.040), (math.pi, 0.052)):  # and on the shaft, as an arch in front and behind
            line = []
            for k in range(21):
                u = k / 10 - 1
                a = turn_ + u * 1.15
                start = knee + low * (1 - high) + low.normalized() * (0.022 + deep * (1 - u * u) + (0.012 if deep < 0.05 else 0))
                hit = tree.ray_cast(start + V(math.sin(a), -math.cos(a), 0) * 0.2, V(-math.sin(a), math.cos(a), 0))[0]
                if hit:
                    line.append(hit + V(math.sin(a), -math.cos(a), 0) * 0.0004)
            if len(line) > 4:
                f.tube(line, [0.0014] * len(line), stitch, f.foot(side), sides=5, closed=False)
    f.box(ground - ahead * 0.029 + V(0, 0, heel * 0.62), (0.078, 0.064, heel * 1.2), sole, foot, bevel=0.006, turn=turn, taper=(1.05, 1.05))
    top = knee + low * (1 - high)
    if trim:
        f.lathe(top - low.normalized() * 0.014, low, [(0, 0.068), (0.004, 0.077), (0.022, 0.077), (0.026, 0.069)], trim, shin, sides=20, closed=False)
    for i in range(buckles):
        at = knee + low * (1 - high + (0.36 if toe == "point" else 0.17) + i * 0.17)
        f.lathe(at, low, [(r_, s_ - (0.006 if toe == "point" else 0)) for r_, s_ in ((0, 0.066), (0.003, 0.0715), (0.017, 0.0705), (0.020, 0.064))], sole, shin, sides=20, closed=False)
        f.box(at + low.normalized() * 0.010 + V(0, -0.066 if toe == "point" else -0.071, 0), (0.028, 0.008, 0.024), trim, shin, bevel=0.003)


def plate(f, center, turn, wide, long, high, material, bones, corner=2.6, climb=lambda point: 0.0):
    """A sole with a round front and back. climb says how high above the ground it is at a point, for shoes with a heel."""
    ring = []
    for k in range(33):
        a = 2 * math.pi * k / 32
        bend = lambda x: math.copysign(abs(x) ** (2 / corner), x)
        ring.append(center + turn.to_3x3() @ V(bend(math.sin(a)) * wide * (1 - 0.06 * math.cos(a)), bend(math.cos(a)) * long, 0))
    middle = [center] * 33
    lift = lambda row, z, by=1.0: [center.lerp(p, by) + V(0, 0, z + climb(center.lerp(p, by))) for p in row]
    f.sheet([lift(middle, 0), lift(ring, 0, 0.96), lift(ring, high * 0.25), lift(ring, high * 0.75), lift(ring, high, 0.97), lift(middle, high)], material, bones, thickness=0)


def hand(f, side, skin, thick=0.0105, claws=None, knobbly=False, nails=(0.80, 0.56, 0.47), fingers=None):
    """A hand with a palm, knuckles and tendons, whose fingers bend. claws is the material of long nails, and nails the color of short ones. fingers: what these are made of, if they stick out of a glove."""
    elbow, wrist = f.bones.side("Elbow", side), f.bones.side("Wrist", side)
    knuckles = [f.bones[f"{n}Finger1_{side}"] for n in ("Index", "Middle", "Ring", "Pinky")]
    thumb = [f.bones[f"ThumbFinger{i}_{side}"] for i in (1, 2)]
    curl = (f.bones[f"MiddleFinger3_{side}"] - f.bones[f"MiddleFinger2_{side}"]).normalized() - (knuckles[1] - wrist).normalized()
    along = (knuckles[1] - wrist).normalized()
    back = -(curl - along * curl.dot(along)).normalized()  # the back of the hand
    t = thick * 1000 * 1.05
    mm = lambda p, out=0.0: tuple((p - wrist + back * out / 1000) * 1000)
    points = [mm(p) for p in knuckles + thumb + [elbow.lerp(wrist, 0.76)]]
    c = sculpt.Clay([min(p[i] for p in points) - 26 for i in range(3)], [max(p[i] for p in points) + 26 for i in range(3)], voxel=1.9)
    c.path([mm(elbow.lerp(wrist, 0.76)), mm(elbow.lerp(wrist, 0.90)), mm(wrist), mm(wrist.lerp(knuckles[1], 0.25))], [t * 2.5, t * 2.25, t * 1.95, t * 1.6])
    for i, knuckle in enumerate(knuckles):
        c.path([mm(wrist.lerp(knuckle, 0.12), -1), mm(wrist.lerp(knuckle, 0.6), -0.5), mm(knuckle, -0.5)], [t * 1.40, t * 1.14, t * 0.84], k=5.5)
    for i, knuckle in enumerate(knuckles):
        c.path([mm(wrist.lerp(knuckle, 0.25), t * 1.15), mm(wrist.lerp(knuckle, 0.8), t * 0.95)], [1.5, 2.1], k=3.0)  # tendons
        c.ball(mm(knuckle, t * 0.42), t * 0.80, k=2.6)
    c.path([mm(wrist.lerp(thumb[0], 0.25), -2), mm(thumb[0], -1), mm(thumb[0].lerp(thumb[1], 0.35))], [t * 1.5, t * 1.45, t * 1.05], k=8)
    c.path([mm(thumb[0].lerp(thumb[1], 0.25)), mm(wrist.lerp(knuckles[0], 0.72))], [t * 0.7, t * 0.8], k=8)  # the skin between thumb and finger
    c.path([mm(wrist.lerp(knuckles[3], 0.2), -t * 0.6), mm(wrist.lerp(knuckles[3], 0.7), -t * 0.5)], t * 0.95, k=8)
    part = f.add(c.mesh(wrist, 1800), skin, f.along(f"Elbow_{side}", f"Wrist_{side}", f"MiddleFinger1_{side}"), sharp=100)
    p = np.array([mm(v.co) for v in part.data.vertices], np.float32)
    out, ways = p @ np.array(back, np.float32), np.array([v.normal.dot(back) for v in part.data.vertices], np.float32)
    ends = np.array([mm(k) for k in knuckles], np.float32)
    # Between the tendons it is darker, and there is a vein or two
    paint = sculpt.Paint(len(p))
    tendon = np.min([sculpt.near_path(p, [mm(wrist.lerp(k, 0.30), t * 1.3), mm(wrist.lerp(k, 0.92), t * 1.1)]) for k in knuckles], 0)
    between = np.min([sculpt.near_path(p, [mm(wrist.lerp((a + b) / 2, 0.45), t * 1.2), mm(wrist.lerp((a + b) / 2, 0.98), t * 0.9)]) for a, b in zip(knuckles, knuckles[1:])], 0)
    top = sculpt.soft(ways, 0.2, 0.7)
    color = np.array(surface.SURFACES[skin].tone if hasattr(surface.SURFACES.get(skin), "tone") else (0, 0, 0), np.float32)
    if color.any():
        paint.add(color * (0.42, 0.22, 0.19), 0.55 * (1 - sculpt.soft(between, 1.0, 6.5)) * top)
        paint.add(np.minimum(1, color * (1.25, 1.22, 1.18)), 0.50 * (1 - sculpt.soft(tendon, 0.5, 3.4)) * top)
        paint.add(color * (0.45, 0.24, 0.20), 0.40 * (1 - sculpt.soft(ways, -0.5, 0.0)))
        paint.put_on(part)
    far = np.linalg.norm(p[:, None] - ends[None], axis=2)
    nearest = far.argmin(1)
    ahead = np.einsum("ij,j->i", p - ends[nearest], np.array(along, np.float32))
    part.data.attributes.new("finger", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.stack([1 + ahead / 42, ways, np.exp(-((far.min(1) / (t * 1.7)) ** 4))], 1).astype(np.float32).ravel())

    around = 14 if thick > 0.0112 else 12
    for finger in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
        names = [f"{finger}Finger{i}_{side}" for i in (1, 2, 3)]
        joints = [f.bones[n] for n in names]
        joints.append(joints[2] + (joints[2] - joints[1]) * (0.95 if finger != "Thumb" else 0.85))
        size = 1.06 * thick * (1.16 if finger == "Thumb" else 0.84 if finger == "Pinky" else 0.94 if finger == "Index" else 0.98)
        bow = (joints[3] - joints[2]).normalized() - (joints[1] - joints[0]).normalized()
        first = (joints[1] - joints[0]).normalized()
        up = -(bow - first * bow.dot(first))
        up = back if up.length < 0.02 or finger == "Thumb" and up.normalized().dot(back) < 0 else up.normalized()
        fat = 0.74 if knobbly else 0.90
        # (which bone, how far along it, how wide, how high on top, how deep below)
        plan = [(0, -0.10, 0.96, 0.92, 0.95), (0, 0.12, 0.98, 0.96, 1.0), (0, 0.42, fat, fat, 1.0), (0, 0.72, fat, fat * 0.98, 0.95), (0, 0.90, 1.00, 1.10, 0.80), (1, 0.0, 1.05, 1.18, 0.74), (1, 0.14, 0.95, 0.98, 0.82),
                (1, 0.45, fat * 0.95, fat * 0.90, 0.92), (1, 0.80, 0.86, 0.90, 0.74), (2, 0.0, 0.92, 1.00, 0.68), (2, 0.18, 0.84, 0.80, 0.80), (2, 0.50, 0.84, 0.70, 0.86), (2, 0.78, 0.74, 0.56, 0.74), (2, 0.93, 0.52, 0.36, 0.52), (2, 1.0, 0.22, 0.14, 0.22)]
        bm = bmesh.new()
        place = bm.verts.layers.float_vector.new("finger")
        rings = []
        for bone, t_, wide, top, under in plan:
            here = joints[bone].lerp(joints[bone + 1], t_)
            a, b = (joints[bone + 1] - joints[bone]).normalized(), (joints[min(bone + 2, 3)] - joints[min(bone + 1, 2)]).normalized()
            c_ = (joints[bone] - joints[bone - 1]).normalized() if bone else a
            way = (a + (b * max(0, t_ - 0.6) + c_ * max(0, 0.4 - t_))).normalized()
            across = way.cross(up).normalized()
            high = across.cross(way).normalized()
            rings.append(([bm.verts.new(here + across * math.cos(q) * wide * size + high * math.sin(q) * (top if math.sin(q) > 0 else under) * size) for q in [2 * math.pi * k / around for k in range(around)]], here, across, high, way))
        for (ring, *_), (bone, t_, *_) in zip(rings, plan):
            for k, v in enumerate(ring):
                v[place] = Vector((bone + t_, math.sin(2 * math.pi * k / around), 1))
        for (one, *_), (two, *_) in zip(rings, rings[1:]):
            for k in range(around):
                bm.faces.new((one[k], one[(k + 1) % around], two[(k + 1) % around], two[k]))
        bm.faces.new(rings[-1][0]), bm.faces.new(rings[0][0])
        places = [r[1:] for r in rings]
        f.add(bm, fingers or skin, f.bend(*names, reach=0.013), sharp=80)
        if fingers:  # the glove ends before the first joint, with a seam around it
            ring = lambda t_, r: [joints[0].lerp(joints[1], t_) + places[2][1] * math.cos(q) * size * r + places[2][2] * math.sin(q) * size * r for q in [2 * math.pi * k / 14 for k in range(15)]]
            f.sheet([ring(-0.25, 1.02), ring(0.10, 1.20), ring(0.50, 1.17), ring(0.56, 1.22), ring(0.62, 1.17), ring(0.62, 0.90)], skin, names[0], thickness=0.0010, subdivide=0)
        long = claws is not None
        rows = []
        for ring, wide, lift, ahead in ((10, 0.42, 0.830, 0.42), (10, 0.60, 0.832, 0.22), (11, 0.64, 0.79, 0.0), (12, 0.60, 0.68, 0.0), (13, 0.48, 0.56, 0.0)) + (((13, 0.26, 0.50, 0.12), ) if not long else ()) + (((14, 0.40, 0.46, 1.0), (14, 0.10, 0.30, 2.0)) if long else ()):
            here, across, high, way = places[ring]
            rows.append([here + way * ahead * size * 0.9 + across * size * wide * w + high * size * (lift - 0.30 * w * w) for w in (-1, -0.5, 0, 0.5, 1)])
        if long or nails:
            plate_ = f.sheet(rows, claws or fingers or skin, names[2], thickness=0.0012, subdivide=0)
            if not long:
                paint = sculpt.Paint(len(plate_.data.vertices))
                tone = np.array(surface.SURFACES[fingers or skin].tone if hasattr(surface.SURFACES.get(fingers or skin), "tone") else nails, np.float32)
                paint.add(tone * 0.55 + np.array(nails, np.float32) * 0.45, 0.80)
                paint.put_on(plate_)


def kerchief(f, material, neck, wide=0.080, up=0.028):
    """Tied around the neck in folds, with the knot at the front. neck is where that starts."""
    w = wide * 1000
    c = sculpt.Clay((-w - 34, -w - 62, up * 1000 - 100), (w + 34, w + 34, up * 1000 + 62), voxel=2.2)
    around = lambda a, out, more=0.0: (math.sin(a) * w * out, 6 - math.cos(a) * w * out, up * 1000 - 16 * math.cos(a) + more)
    circle = [2 * math.pi * k / 28 for k in range(29)]
    c.path([around(a, 1.03, -4) for a in circle], 17, k=2)
    c.path([around(a, 0.93, 16) for a in circle], 12, k=8)
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    a = np.arctan2(x, -(y - 6))
    c.far -= ridges((z + 16 * np.cos(a) + 15 * np.sin(a * 1.5 + 0.8) + 7 * wander(x, y, z, 26)) / 12.5, 2.8)
    front = around(0.0, 1.24)
    c.ball(front, (15, 12, 13), k=3)
    for s in (-1, 1):
        end = (front[0] + s * 34, front[1] - 8, front[2] - 56)
        c.path([front, tuple((p + q) / 2 + r for p, q, r in zip(front, end, (s * 5, -5, 0))), end], [6, 9, 13], k=3)
        c.path([(front[0] + s * 10, front[1] - 13, front[2] - 12), (end[0] - s * 3, end[1] - 13, end[2] + 4)], [1.6, 3.2], k=3, carve=True)
    f.add(c.mesh(neck, 3400), material, f.along("Chest_M", "Neck_M", "Head_M"), sharp=100)


def spikes(f, places, material, bones, height=0.03, radius=0.009):
    """places: (point, direction)"""
    for at, direction in places:
        direction = direction.normalized()
        f.lathe(at - direction * 0.003, direction, [(0, radius * 1.35), (0.004, radius * 1.3), (0.006, radius), (height, 0)], material, bones, sides=10)
