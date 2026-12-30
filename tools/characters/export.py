"""Bakes the materials of a character into textures, and writes its mesh for the mod.

The mesh is stored by how each point lies from the bones that move it, so that it fits every body of the game.
"""
import gzip
import heapq
import math
import os
import struct

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

from kit import TO_UNITY
from surface import SURFACES

SIZE = 2048
SIZES = {"color": 2048, "normal": 2048, "mask": 1024, "glow": 1024, "kinds": 512}
OF_A_SET = 0.5  # nobody looks at those from nearby
MARGIN = 12
WIDER = np.array((2.1, 0.6), np.float32)  # hairs run along a lock, so there is much to see across it, and little along it
MOST_TRIANGLES = 79_500  # of one figure; the tests of the mod allow 80,000


def write(figure, folder):
    lighten(figure, getattr(figure, "most_triangles", MOST_TRIANGLES))
    body = _join(figure)
    _unwrap(body)
    pictures = {channel: _bake(body, channel) for channel in ("color", "metal", "rough", "open", "skin", "hair", "glow", "normal")}
    _borrow(body, np.maximum(pictures["color"], pictures["glow"]))  # what shines may have no color of its own
    for surface in SURFACES.values():
        surface.show()
    metal, rough, open_, skin, hair = (pictures.pop(channel)[..., 0] for channel in ("metal", "rough", "open", "skin", "hair"))
    # What the game's material wants to know: how open to the light, how smooth and how much of a metal, and what is skin or hair.
    pictures["mask"] = np.stack([open_, 1 - rough, metal, np.ones_like(metal)], -1)
    pictures["kinds"] = np.stack([skin, 0.75 * (1 - skin), np.zeros_like(skin), hair], -1)
    for kind, pixels in pictures.items():
        _save(os.path.join(folder, f"{figure.name}.{kind}.{'png' if kind == 'kinds' else 'jpg'}"), pixels, int(SIZES[kind] * (OF_A_SET if figure.name.endswith("-set") else 1)), {"normal": 88, "color": 89}.get(kind, 88))
    _write_mesh(figure, body, os.path.join(folder, f"{figure.name}.figure"))


def lighten(figure, most=MOST_TRIANGLES):
    """Takes triangles from the larger pieces of cloth, metal and so on, if there are too many. The face and the hair keep theirs."""
    count = lambda part: sum(len(face.vertices) - 2 for face in part.data.polygons)
    sizes = {part: count(part) for part in figure.parts}
    over = sum(sizes.values()) - most
    if over <= 0:
        return
    face = max((part for part in figure.parts if part.data.materials[0].name.startswith("skin")), key=sizes.get, default=None)
    large = [part for part in figure.parts if sizes[part] > 1100 and part is not face and "strip" not in part.data.uv_layers]
    share = 1 - over / sum(sizes[part] for part in large)
    for part in large:
        tool = part.modifiers.new("lighten", "DECIMATE")
        tool.ratio = share
        with bpy.context.temp_override(object=part, active_object=part, selected_objects=[part]):
            bpy.ops.object.modifier_apply(modifier=tool.name)
    print(f"RESULT {figure.name}: kept {share:.2f} of the larger pieces, {sum(count(part) for part in figure.parts)} triangles")


def _join(figure):
    for thing in bpy.context.view_layer.objects:
        thing.select_set(False)
    for part in figure.parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = figure.parts[0]
    bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active
    figure.parts = [body]
    tool = body.modifiers.new("triangles", "TRIANGULATE")
    tool.keep_custom_normals = True
    bpy.ops.object.modifier_apply(modifier=tool.name)
    return body


def _unwrap(body):
    strips = _strips(body)
    for name in [layer.name for layer in body.data.uv_layers]:  # Blender gives one to some of its own shapes, and would go on with that one
        body.data.uv_layers.remove(body.data.uv_layers[name])
    body.data.uv_layers.active = body.data.uv_layers.new(name="UV")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=1.05, island_margin=0.0015, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    if strips is not None:
        _one_face(body)
        _part_folds(body)
    _join_crumbs(body, strips)
    layer = body.data.uv_layers["UV"].data
    uvs = np.empty(len(layer) * 2, np.float32)
    layer.foreach_get("uv", uvs)
    uvs = uvs.reshape(-1, 2)
    if strips is None:
        held = _held(body)
        if held.any():
            _pack(layer, uvs * np.repeat(_room_for_strings(uvs, _pieces(body, uvs), held), 3)[:, None])
        return
    places = strips
    mine = np.repeat(places.reshape(-1, 3, 2)[:, :, 0].max(1) > 0, 3)  # every face has three corners by now
    # As large in the picture as the rest is
    corners = uvs.reshape(-1, 3, 2)
    a, b = corners[:, 1] - corners[:, 0], corners[:, 2] - corners[:, 0]
    sizes = np.empty(len(body.data.polygons), np.float32)
    body.data.polygons.foreach_get("area", sizes)
    rest = ~mine[::3]
    scale = math.sqrt(np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0])[rest].sum() / 2 / max(1e-9, sizes[rest].sum()))
    uvs[mine] = places[mine] * scale * 0.9 * WIDER
    _pack(layer, uvs * np.repeat(_room(body, uvs), 3)[:, None])


def _pack(layer, uvs):
    layer.foreach_set("uv", uvs.astype(np.float32).ravel())
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(margin=0.0015, rotate=True, scale=True)
    bpy.ops.object.mode_set(mode="OBJECT")


def _one_face(body):
    """Lays the skin of the head out as one piece, cut open behind. An edge in the layout shows as a line, because small versions of a picture mix what lies on both sides of it."""
    mesh = body.data
    names = [slot.name.split(".")[0] for slot in mesh.materials]
    if "skin" not in names:
        return
    near = {body.vertex_groups[n].index for n in ("Head_M", "Neck_M") if n in body.vertex_groups}
    on = [sum(g.weight for g in v.groups if g.group in near) > 0.6 for v in mesh.vertices]
    mine = {p.index for p in mesh.polygons if names[p.material_index] == "skin" and all(on[i] for i in p.vertices)}
    beside = {}
    for i in mine:
        for key in mesh.polygons[i].edge_keys:
            beside.setdefault(key, []).append(i)
    left, best = set(mine), set()
    while left:  # the largest one that hangs together
        some, todo = set(), [left.pop()]
        while todo:
            i = todo.pop()
            some.add(i)
            for key in mesh.polygons[i].edge_keys:
                for j in beside[key]:
                    if j in left:
                        left.discard(j)
                        todo.append(j)
        best = max(best, some, key=len)
    points = {i for f in best for i in mesh.polygons[f].vertices}
    ways = {}
    for f in best:
        for a, b in mesh.polygons[f].edge_keys:
            ways.setdefault(a, set()).add(b), ways.setdefault(b, set()).add(a)
    at = {i: mesh.vertices[i].co for i in points}
    middle = (min(p.y for p in at.values()) + max(p.y for p in at.values())) / 2
    low = min(p.z for p in at.values())
    start = max((i for i in points if at[i].y > middle), key=lambda i: at[i].z - 2 * abs(at[i].x))
    end = min((i for i in points if at[i].z < low + 0.02), key=lambda i: abs(at[i].x) - at[i].y)
    far, before, queue = {start: 0.0}, {}, [(0.0, start)]
    while queue:  # the shortest way down the back of the head
        d, i = heapq.heappop(queue)
        if i == end:
            break
        if d > far[i]:
            continue
        for j in ways[i]:
            new = d + (at[i] - at[j]).length * (1 + 60 * abs(at[j].x) + (20 if at[j].y < middle else 0))
            if new < far.get(j, 1e9):
                far[j], before[j] = new, i
                heapq.heappush(queue, (new, j))
    cut, i = set(), end
    while i in before:
        cut.add(tuple(sorted((i, before[i]))))
        i = before[i]
    for edge in mesh.edges:
        edge.use_seam = tuple(sorted(edge.vertices)) in cut
    layer = mesh.uv_layers["UV"].data
    old = np.empty(len(layer) * 2, np.float32)
    layer.foreach_get("uv", old)
    for p in mesh.polygons:
        p.select = p.index in best
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.context.tool_settings.mesh_select_mode = (False, False, True)
    bpy.ops.uv.unwrap(method="MINIMUM_STRETCH", fill_holes=True, correct_aspect=True, margin=0.001, iterations=20)
    bpy.ops.object.mode_set(mode="OBJECT")
    layer = mesh.uv_layers["UV"].data
    uvs = np.empty(len(layer) * 2, np.float32)
    layer.foreach_get("uv", uvs)

    def large(corners):  # of each triangle in the layout
        a, b = corners[:, 1] - corners[:, 0], corners[:, 2] - corners[:, 0]
        return np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]) / 2

    chosen = np.zeros(len(mesh.polygons), bool)
    chosen[list(best)] = True
    old, uvs = old.reshape(-1, 3, 2), uvs.reshape(-1, 3, 2)
    corners = np.empty(len(mesh.loops), np.int32)
    mesh.loops.foreach_get("vertex_index", corners)
    first = min(p.y for p in at.values())
    before = np.array([v.co.y < first + 0.045 for v in mesh.vertices])[corners].reshape(-1, 3)
    # More room for the front of the face, and less for the neck and for what is below the hair
    spots = uvs[chosen]
    middle = spots[before[chosen]].mean(0)
    away = spots - middle
    long = np.linalg.norm(away, axis=2, keepdims=True)
    uvs[chosen] = middle + away * 2.3 / (1 + 1.3 * long / long.max())
    was, now = large(old), large(uvs)
    uvs[~chosen] = old[~chosen]
    uvs[chosen] = uvs[chosen] * math.sqrt(was[chosen].sum() / max(1e-9, now[chosen].sum())) + (7, 0)
    print("RESULT one face:", len(best), "triangles, cut along", len(cut), "edges")
    layer.foreach_set("uv", uvs.ravel())
    for edge in mesh.edges:
        edge.use_seam = False


def _pieces(body, uvs):
    """Which piece of the layout each triangle belongs to."""
    corners = np.empty(len(body.data.loops), np.int32)
    body.data.loops.foreach_get("vertex_index", corners)
    above = list(range(len(corners) // 3))

    def top(i):
        while above[i] != i:
            above[i] = above[above[i]]
            i = above[i]
        return i

    known = {}
    for i, key in enumerate(zip(corners.tolist(), *np.round(uvs, 5).T.tolist())):
        above[top(i // 3)] = top(known.setdefault(key, i // 3))
    return np.array([top(i) for i in range(len(above))])


def _room(body, uvs):
    """How much larger than the rest each triangle is in the picture. People look at the face first, and at what is covered by something else never."""
    mesh = body.data
    count = len(mesh.polygons)
    sizes, ways, middles = np.empty(count, np.float32), np.empty(count * 3, np.float32), np.empty(count * 3, np.float32)
    mesh.polygons.foreach_get("area", sizes), mesh.polygons.foreach_get("normal", ways), mesh.polygons.foreach_get("center", middles)
    ways, middles = ways.reshape(-1, 3), middles.reshape(-1, 3)
    tree = BVHTree.FromPolygons([v.co.copy() for v in mesh.vertices], [tuple(p.vertices) for p in mesh.polygons])
    around = [Vector((math.cos(i * 2.39996) * math.sqrt(1 - z * z), math.sin(i * 2.39996) * math.sqrt(1 - z * z), z)) for i, z in enumerate(np.linspace(-0.95, 0.95, 22))]
    open_ = np.zeros(count, np.float32)
    for i in range(count):
        way = Vector(ways[i])
        start = Vector(middles[i]) + way * 0.0008
        seen = [a for a in around if a.dot(way) > 0.15]
        open_[i] = sum(tree.ray_cast(start, a, 0.6)[0] is None for a in seen) / max(1, len(seen))
    piece = _pieces(body, uvs)
    whole = np.maximum(1e-12, np.bincount(piece, sizes, count))
    of = lambda values: (np.bincount(piece, sizes * values, count) / whole)[piece]
    head, front, up = of(_faces(body).astype(np.float32)), of(ways[:, 1]), of(ways[:, 2])
    held = _held(body)
    room = np.where(head > 0.5, np.where(front < -0.35, 3.3, np.where(up > 0.5, 1.9, np.where(front < 0.45, 2.3, 1.1))), 1.0)
    room = np.where((head > 0.4) & (np.bincount(piece, minlength=count)[piece] > 3000), 3.0, room)  # a whole head
    room = np.where(held & (front > 0.3), 0.35, room)
    room *= np.clip(0.22 + 3.0 * of(open_), 0.22, 1.0)
    # What is smaller than a few dots of the picture would get its color from whatever lies next to it
    flat = (uvs.reshape(-1, 3, 2) * room[:, None, None])
    a, b = flat[:, 1] - flat[:, 0], flat[:, 2] - flat[:, 0]
    much = np.bincount(piece, np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]) / 2, count)
    least = 14 * much.sum() * 1.7 / SIZE ** 2
    room *= np.clip(np.sqrt(least / np.maximum(1e-14, much)), 1.0, 5.0)[piece]
    room *= _room_for_strings(flat, piece, held & (front <= 0.3))
    print(f"RESULT the face has {(uvs.reshape(-1, 3, 2)[head > 0.5].size)} corners, {np.mean(room < 0.5):.2f} of the triangles are hardly seen")
    return room


def _held(body):
    """Which triangles are of the guitar."""
    mesh, group = body.data, body.vertex_groups.get("Guitar")
    if group is None:
        return np.zeros(len(mesh.polygons), bool)
    first = np.empty(len(mesh.loops), np.int32)
    mesh.loops.foreach_get("vertex_index", first)
    return np.array([any(g.group == group.index for g in v.groups) for v in mesh.vertices])[first[::3]]


def _room_for_strings(uvs, piece, mine):
    """How much larger each triangle has to be. The strings of a guitar are long and narrow. They need some dots across them, or they would be black in places."""
    count, uvs = len(piece), uvs.reshape(-1, 3, 2)
    a, b = uvs[:, 1] - uvs[:, 0], uvs[:, 2] - uvs[:, 0]
    much = np.bincount(piece, np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]) / 2, count)
    low, high = np.full((count, 2), np.inf, np.float32), np.full((count, 2), -np.inf, np.float32)
    np.minimum.at(low, np.repeat(piece, 3), uvs.reshape(-1, 2)), np.maximum.at(high, np.repeat(piece, 3), uvs.reshape(-1, 2))
    across = much[piece] / np.maximum(1e-9, np.linalg.norm(high - low, axis=1)[piece]) * SIZE / math.sqrt(much.sum() * 1.7)
    return np.where(mine, np.clip(3 / np.maximum(1e-6, across), 1.0, 4.0), 1.0)


def _part_folds(body):
    """Seen from the front, the tip of a nose lies over what is below it, and both would get the same place in the picture. What lies behind gets a piece of its own."""
    mesh, layer = body.data, body.data.uv_layers["UV"].data
    uvs = np.empty(len(layer) * 2, np.float32)
    layer.foreach_get("uv", uvs)
    uvs = uvs.reshape(-1, 3, 2)
    faces = np.flatnonzero(_faces(body))
    flat = [Vector((float(u), float(v), 0)) for u, v in uvs[faces].reshape(-1, 2)]
    tree = BVHTree.FromPolygons(flat, [(i, i + 1, i + 2) for i in range(0, len(flat), 3)])
    depth = [mesh.polygons[i].center.y for i in faces.tolist()]
    behind = set()
    for i in range(len(faces)):
        corners = flat[i * 3:i * 3 + 3]
        middle = sum(corners, Vector()) / 3
        for spot in (middle, *(middle.lerp(corner, 0.7) for corner in corners)):
            for _, _, j, _ in tree.find_nearest_range(spot, 1e-7):
                if j != i:
                    behind.add(i if depth[i] > depth[j] else j)
    if behind:
        uvs[faces[sorted(behind)]] += (3, 0)  # packing brings it back
        layer.foreach_set("uv", uvs.ravel())
    print(f"RESULT parted {len(behind)} folded triangles")


def _join_crumbs(body, strips, least=60):
    """A piece of a few triangles would be smaller than a pixel, and show the color of what lies next to it. It joins the larger piece beside it."""
    mesh = body.data
    count, faces = len(mesh.loops), len(mesh.polygons)
    corners, kinds, sizes, uvs = np.empty(count, np.int32), np.empty(faces, np.int32), np.empty(faces, np.float32), np.empty(count * 2, np.float32)
    mesh.loops.foreach_get("vertex_index", corners)
    mesh.polygons.foreach_get("material_index", kinds)
    mesh.polygons.foreach_get("area", sizes)
    layer = mesh.uv_layers["UV"].data
    layer.foreach_get("uv", uvs)
    uvs = uvs.reshape(-1, 2)
    mine = np.zeros(faces, bool) if strips is None else strips.reshape(-1, 3, 2)[:, :, 0].max(1) > 0
    least = least * sizes.sum() / (0.6 * SIZE * SIZE)  # from pixels to square metres
    joined = 0
    for _ in range(3):  # a crumb can lie next to another one
        above = list(range(faces))

        def top(i):
            while above[i] != i:
                above[i] = above[above[i]]
                i = above[i]
            return i

        known = {}
        for i, key in enumerate(zip(corners.tolist(), *np.round(uvs, 5).T.tolist())):
            if not mine[i // 3]:
                above[top(i // 3)] = top(known.setdefault(key, i // 3))
        piece = np.array([top(i) for i in range(faces)])
        whole = np.bincount(piece, sizes, faces)
        small = (whole[piece] < least) & ~mine
        near = {}  # vertex -> the corners of large pieces there
        for i in np.flatnonzero(np.repeat(~small & ~mine, 3)).tolist():
            near.setdefault(int(corners[i]), []).append(i)
        crumbs = {}
        for face in np.flatnonzero(small).tolist():
            crumbs.setdefault(int(piece[face]), []).append(face)
        now = 0
        for crumb in crumbs.values():
            mine_corners = [face * 3 + k for face in crumb for k in range(3)]
            votes = {}
            for i in mine_corners:
                for j in near.get(int(corners[i]), ()):
                    if kinds[j // 3] == kinds[i // 3]:
                        votes.setdefault(int(piece[j // 3]), {})[int(corners[i])] = j
            if not votes:
                continue
            found = max(votes.values(), key=len)
            spots = {vertex: uvs[j].copy() for vertex, j in found.items()}
            for i in mine_corners:
                vertex = int(corners[i])
                if vertex not in spots:
                    at = mesh.vertices[vertex].co
                    spots[vertex] = spots[min(found, key=lambda other: (mesh.vertices[other].co - at).length)]
                uvs[i] = spots[vertex]
            now += 1
        joined += now
        if not now:
            break
    layer.foreach_set("uv", uvs.ravel())
    print(f"RESULT joined {joined} crumbs")


def _faces(body):
    """Which triangles are of the skin and the eyes on the head."""
    mesh, head = body.data, body.vertex_groups.get("Head_M")
    names = [slot.name.split(".")[0] for slot in mesh.materials]
    kinds = np.empty(len(mesh.polygons), np.int32)
    mesh.polygons.foreach_get("material_index", kinds)
    mine = np.isin(kinds, [i for i, name in enumerate(names) if name in ("skin", "eye")])
    on = np.array([any(g.group == head.index and g.weight > 0.6 for g in v.groups) for v in mesh.vertices])
    corners = np.empty(len(mesh.loops), np.int32)
    mesh.loops.foreach_get("vertex_index", corners)
    return mine & on[corners].reshape(-1, 3).all(1)


def _strips(body):
    """Hair comes with its own layout: one strip for each lock. Pieces cost points, because what lies on an edge is there twice."""
    layer = body.data.uv_layers.get("strip")
    if layer is None:
        return None
    places = np.empty(len(layer.data) * 2, np.float32)
    layer.data.foreach_get("uv", places)
    body.data.uv_layers.remove(layer)
    return places.reshape(-1, 2)


def _bake(body, channel):
    image = bpy.data.images.new(channel, SIZE, SIZE, float_buffer=True, is_data=True)
    targets = []
    for surface in SURFACES.values():
        surface.show(None if channel == "normal" else channel)
        node = surface.node("ShaderNodeTexImage")
        node.image = image
        surface.tree.nodes.active = node
        targets.append((surface, node))
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24 if channel in ("color", "metal", "rough", "open", "normal") else 4
    settings = scene.render.bake
    settings.margin = MARGIN
    bpy.ops.object.bake(type="NORMAL" if channel == "normal" else "EMIT", margin=MARGIN, use_clear=True)
    for surface, node in targets:
        surface.tree.nodes.remove(node)
    pixels = np.empty(SIZE * SIZE * 4, np.float32)
    image.pixels.foreach_get(pixels)
    pixels = pixels.reshape(SIZE, SIZE, 4)
    if channel in ("color", "glow"):  # the light in Blender is linear, and a picture is not
        light = np.clip(pixels[..., :3], 0, 1)
        pixels[..., :3] = np.where(light <= 0.0031308, light * 12.92, 1.055 * light ** (1 / 2.4) - 0.055)
    return pixels


def _borrow(body, colors):
    """A triangle that is narrower than a dot of the picture may have got no color at all, and would be black. It takes the place in the picture beside a neighbor."""
    mesh = body.data
    corners, kinds = np.empty(len(mesh.loops), np.int32), np.empty(len(mesh.polygons), np.int32)
    mesh.loops.foreach_get("vertex_index", corners), mesh.polygons.foreach_get("material_index", kinds)
    corners = corners.reshape(-1, 3)
    layer = mesh.uv_layers["UV"].data
    uvs = np.empty(len(layer) * 2, np.float32)
    layer.foreach_get("uv", uvs)
    uvs = uvs.reshape(-1, 3, 2)
    x, y = np.clip((uvs.mean(1) * SIZE).astype(np.int32), 0, SIZE - 1).T
    a, b = uvs[:, 1] - uvs[:, 0], uvs[:, 2] - uvs[:, 0]
    wide = np.max([np.linalg.norm(uvs[:, i] - uvs[:, i - 1], axis=1) for i in range(3)], 0)
    narrow = np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]) * SIZE < 1.5 * wide + 1e-9
    missed = narrow & (colors[y, x, :3].max(1) < 0.02)
    sides = {}
    for i, face in enumerate(corners.tolist()):
        for k in range(3):
            sides.setdefault(frozenset((face[k], face[(k + 1) % 3])), []).append(i)
    left = set(np.nonzero(missed)[0].tolist())
    count = len(left)
    for _ in range(5):
        for i in sorted(left):
            face, best = corners[i].tolist(), None
            for k in range(3):
                one, two = face[k], face[(k + 1) % 3]
                for j in sides[frozenset((one, two))]:
                    if j not in left and kinds[j] == kinds[i]:
                        other = corners[j].tolist()
                        p, q = uvs[j][other.index(one)], uvs[j][other.index(two)]
                        if best is None or np.linalg.norm(p - q) > best[0]:
                            best = np.linalg.norm(p - q), k, p.copy(), q.copy(), uvs[j].mean(0)
            if best and best[0] > 0:
                _, k, p, q, inside = best
                away = np.array((q[1] - p[1], p[0] - q[0])) / best[0]
                away *= -1 if away @ (inside - p) > 0 else 1
                uvs[i][k], uvs[i][(k + 1) % 3], uvs[i][(k + 2) % 3] = p, q, (p + q) / 2 + away * 0.5 / SIZE
                left.discard(i)
    print(f"RESULT {count} triangles without a color, {len(left)} still")
    layer.foreach_set("uv", uvs.ravel())


def _save(path, pixels, size, quality):
    step = SIZE // size
    pixels = pixels.reshape(size, step, size, step, 4).mean((1, 3))
    pixels = np.clip(pixels, 0, 1).astype(np.float32)
    see_through = path.endswith("png")
    if not see_through:
        pixels[..., 3] = 1
    image = bpy.data.images.new("out", size, size, is_data=True, alpha=see_through)
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw, image.file_format = path, "PNG" if see_through else "JPEG"
    image.save(quality=quality)


def _write_mesh(figure, body, path):
    mesh = body.data
    names = [group.name for group in body.vertex_groups]
    count = len(mesh.loops)
    vertices = np.empty(count, np.int32)
    mesh.loops.foreach_get("vertex_index", vertices)
    places = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("co", places)
    normals = np.empty(count * 3, np.float32)
    mesh.corner_normals.foreach_get("vector", normals)
    uvs = np.empty(count * 2, np.float32)
    mesh.uv_layers[0].data.foreach_get("uv", uvs)
    places, normals, uvs = places.reshape(-1, 3), normals.reshape(-1, 3), uvs.reshape(-1, 2)

    # Corners that are the same in everything become one point.
    known, points, triangles = {}, [], []
    for i in range(count):
        key = (int(vertices[i]), *np.round(normals[i], 3), *np.round(uvs[i], 5))
        if key not in known:
            known[key] = len(points)
            points.append(i)
        triangles.append(known[key])
    triangles = [corner for i in range(0, len(triangles), 3) for corner in (triangles[i], triangles[i + 2], triangles[i + 1])]  # mirrored

    to_bone = [figure.bones.rest(name).inverted() @ TO_UNITY for name in names]
    with gzip.GzipFile(path, "wb", mtime=0) as file:
        file.write(b"SHF2")
        file.write(struct.pack("<iii", len(names), len(points), len(triangles)))
        for name in names:
            text = name.encode()
            file.write(struct.pack("<B", len(text)) + text)
            file.write(struct.pack("<12f", *(number for row in figure.bones.rest(name)[:3] for number in row)))  # for a body that does without this bone
        for i in points:
            vertex = mesh.vertices[int(vertices[i])]
            weights = sorted(((g.group, g.weight) for g in vertex.groups if g.weight > 0.001), key=lambda pair: -pair[1])[:4]
            total = sum(w for _, w in weights)
            file.write(struct.pack("<2fB", *uvs[i], len(weights)))
            for bone, weight in weights:
                at = to_bone[bone] @ vertex.co
                normal = to_bone[bone].to_3x3() @ mesh.corner_normals[i].vector
                file.write(struct.pack("<Bf6f", bone, weight / total, *at, *normal))
        file.write(struct.pack(f"<{len(triangles)}H" if len(points) < 65536 else f"<{len(triangles)}I", *triangles))
    print(f"RESULT {figure.name}: {len(points)} points, {len(triangles) // 3} triangles, {os.path.getsize(path) // 1024} KB")
