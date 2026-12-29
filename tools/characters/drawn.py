"""What is drawn on a head with a fine brush: lines, veins, spots and shadows. A point of the clay is some five millimetres from the
next one, so this is not painted on the points, but on two sheets that lie before the face and on top of the head."""
import math

import bpy
import numpy as np

SIZE, SPAN = 1024, 300.0  # points, and millimetres
VIEWS = {"front": (0, 2), "top": (0, 1)}  # which axes are to the right and up


class Sheet:
    def __init__(self, view):
        self.view = view
        self.color, self.cover, self.high = np.zeros((SIZE, SIZE, 3), np.float32), np.zeros((SIZE, SIZE), np.float32), np.zeros((SIZE, SIZE), np.float32)
        self.pictures = [bpy.data.images.new(f"{view} {what}", SIZE, SIZE, float_buffer=True, is_data=True) for what in ("color", "cover")]

    def _window(self, points, reach):
        low, high = np.min(points, 0) - reach, np.max(points, 0) + reach
        a, b = np.clip(((low / SPAN + 0.5) * SIZE).astype(int), 0, SIZE), np.clip(((high / SPAN + 0.5) * SIZE).astype(int) + 1, 0, SIZE)
        x, y = ((np.arange(a[i], b[i]) + 0.5) / SIZE * SPAN - SPAN / 2 for i in (0, 1))
        return (slice(a[1], b[1]), slice(a[0], b[0])), x[None, :], y[:, None]

    def _put(self, where, color, much, deep):
        much = np.clip(much, 0, 1)
        whole = much + self.cover[where] * (1 - much)
        part = np.where(whole > 1e-5, much / np.maximum(whole, 1e-5), 0)[..., None]
        self.color[where] = self.color[where] * (1 - part) + np.array(color, np.float32) * part
        self.cover[where] = whole
        self.high[where] -= deep * much

    def line(self, points, wide, color, much, deep=0.0, ends=0.35):
        """Through these points, thin at both ends. deep: how far it is carved in, too."""
        points = np.array(points, np.float32)[:, :2]
        for _ in range(2):  # rounder
            middle = np.repeat(points, 2, 0)[1:-1]
            points = np.concatenate([points[:1], middle * 0.75 + np.roll(middle.reshape(-1, 2, 2), 1, 1).reshape(-1, 2) * 0.25, points[-1:]])
        where, x, y = self._window(points, wide * 3)
        steps = np.linalg.norm(np.diff(points, axis=0), axis=1)
        far = np.concatenate([[0], np.cumsum(steps)]) / max(1e-6, steps.sum())
        best = np.zeros(np.broadcast_shapes(x.shape, y.shape), np.float32)
        for (ax, ay), (bx, by), s, e in zip(points, points[1:], far, far[1:]):
            dx, dy = bx - ax, by - ay
            t = np.clip(((x - ax) * dx + (y - ay) * dy) / max(1e-6, dx * dx + dy * dy), 0, 1)
            at = s + (e - s) * t
            thin = np.clip(np.minimum(at, 1 - at) / max(1e-3, ends), 0, 1) ** 0.6
            best = np.maximum(best, thin * np.exp(-((x - ax - t * dx) ** 2 + (y - ay - t * dy) ** 2) / (2 * (wide * (0.35 + 0.65 * thin) / 2) ** 2)))
        self._put(where, color, best * much, deep)

    def spot(self, x_, y_, wide, color, much, seed=0, hard=1.0):
        """A round patch with an uneven edge."""
        where, x, y = self._window(np.array([[x_, y_]]), wide * 2.5)
        a = np.arctan2(y - y_, x - x_)
        edge = wide * (1 + 0.20 * np.sin(a * 3 + seed) + 0.14 * np.sin(a * 5 + seed * 2.3))
        self._put(where, color, much * np.exp(-(np.hypot(x - x_, y - y_) / edge) ** (2 * hard)), 0.0)

    def done(self):
        full = np.ones((SIZE, SIZE, 4), np.float32)
        full[..., :3] = self.color
        self.pictures[0].pixels.foreach_set(full.ravel())
        full[..., 0], full[..., 1], full[..., 2] = self.cover, np.clip(0.5 + self.high, 0, 1), 0
        self.pictures[1].pixels.foreach_set(full.ravel())


class Drawing:
    """The two sheets, as a part of a material. What it lies on knows by itself where each point is, because heads change their size later."""

    def __init__(self, s):
        self.sheets = {view: Sheet(view) for view in VIEWS}
        place, facing = s.node("ShaderNodeSeparateXYZ"), s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeAttribute", attribute_name="drawn").outputs["Vector"], place.inputs[0])
        s.link(s.node("ShaderNodeNewGeometry").outputs["Normal"], facing.inputs[0])
        near = [s.math("SUBTRACT", place.outputs[i], 1.0) for i in range(3)]  # what is not drawn on has 0 there, and that is beside the sheets
        self.layers = []
        for view, (right, up) in VIEWS.items():
            at = s.node("ShaderNodeCombineXYZ")
            s.link(near[right], at.inputs[0]), s.link(near[up], at.inputs[1])
            nodes = [s.node("ShaderNodeTexImage", extension="CLIP") for _ in range(2)]
            for node, picture in zip(nodes, self.sheets[view].pictures):
                node.image = picture
                s.link(at.outputs[0], node.inputs[0])
            seen = s.ramp(s.math("MULTIPLY", facing.outputs[1], -1.0), 0.10, 0.45) if view == "front" else s.ramp(facing.outputs[2], 0.15, 0.55)
            if view == "front":  # and not on the neck, which is behind the chin
                neck = s.math("MULTIPLY", s.ramp(near[1], 0.5 - 62 / SPAN, 0.5 - 44 / SPAN), s.math("SUBTRACT", 1.0, s.ramp(near[2], 0.5 - 100 / SPAN, 0.5 - 78 / SPAN)))
                seen = s.math("MULTIPLY", seen, s.math("SUBTRACT", 1.0, neck))
            if view == "top":
                seen = s.math("MULTIPLY", seen, s.ramp(near[2], 0.5 + 30 / SPAN, 0.5 + 45 / SPAN))
            parts = s.node("ShaderNodeSeparateColor")
            s.link(nodes[1].outputs[0], parts.inputs[0])
            inside = s.math("GREATER_THAN", parts.outputs[1], 0.01)
            self.layers.append((nodes[0].outputs[0], s.math("MULTIPLY", parts.outputs[0], seen), s.math("MULTIPLY", s.math("MULTIPLY", s.math("SUBTRACT", parts.outputs[1], 0.5), inside), seen)))

    def over(self, s, color):
        for paint, cover, _ in self.layers:
            color = s.mix(cover, color, paint)
        return color

    def height(self, s):
        return s.math("ADD", self.layers[0][2], self.layers[1][2])

    def lies_on(self, part, places):
        """places: where each point of the part is from the middle of the head, in millimetres."""
        part.data.attributes.new("drawn", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", (np.asarray(places, np.float32) / SPAN + 1.5).ravel())

    def done(self):
        for sheet in self.sheets.values():
            sheet.done()


def face(sheet, tone, lids, eye, nostrils, fold, mouth, lip, line_z, lips, much, age, contour, angry, wide, low, freckles=0, seed=1, wing=None):
    """The lines and the shadows that a painter of figures puts on a face. much: how strong, contour: how much shape is painted."""
    tone = np.array(tone)
    dark, warm, light = tone * (0.26, 0.13, 0.13), tone * (0.62, 0.34, 0.32), np.clip(tone * (1.45, 1.55, 1.50), 0, 1)
    eye_x, _, eye_z = eye
    line, spot = sheet.line, sheet.spot
    odd = np.random.default_rng(seed)
    for i in range(70):  # skin is never of one color
        x, z = odd.uniform(-72, 72), odd.uniform(low(-95), 85)
        spot(x, z, odd.uniform(5, 13), warm if i % 3 else light, much * odd.uniform(0.05, 0.16), seed=i)
    for i in range(freckles):
        x, z = odd.normal(0, 26), odd.normal(-14, 13)
        spot(x, z, odd.uniform(0.7, 1.5), warm * 0.8, much * odd.uniform(0.25, 0.6), seed=i)
    for s in (-1, 1):
        # Shape: below the cheekbone, along the nose, the temple and the jaw
        if wing is not None:  # of eyeliner
            x, _, z = lids[s, True][-1]
            for k in range(3):
                line([(x - s * 5, z + 1.2), (x + s * 2, z + 2.6 + 0.4 * k), (x + s * (11 - 2 * k), z + 7.6 - 0.6 * k)], 2.2 - 0.3 * k, wing, 1.0, ends=0.6)
        line([(s * 74 * wide, -4), (s * 60 * wide, low(-26)), (s * 40 * wide, low(-46))], 15, dark, 0.44 * contour)
        line([(s * 9, 14), (s * 10.5, -2), (s * 13 * nostrils, -18)], 6.0, dark, 0.38 * contour)
        line([(s * 74 * wide, 52), (s * 66 * wide, 30), (s * 64 * wide, 8)], 15, dark, 0.30 * contour)
        line([(s * 58 * wide, -9), (s * 42 * wide, -17), (s * 30 * wide, -20)], 9, light, 0.40 * contour)
        line([(s * 8, 20), (s * 13, 10), (s * 15, 4)], 7, dark, 0.34 * contour)  # the inner corner of the eye
        # Lines: the crease above the eye, the bag below it, the wing of the nose
        above, below = lids[s, True], lids[s, False]
        line([(x, z + 4.8) for x, _, z in above[1:]], 1.5, dark, 0.62 * much, 0.02)
        line([(x, z - 4.6 - 1.2 * age) for x, _, z in below[:-2]], 1.3 + age, warm * 0.75, (0.30 + 0.35 * age) * much, 0.03 * age)
        line([(s * (5 + 8.5 * nostrils), -15), (s * (7.5 + 11.0 * nostrils), -24), (s * (6 + 9.5 * nostrils), -33)], 1.7, dark, 0.60 * much, 0.02)
        line(fold[(s + 1) // 2], 1.8 + 1.4 * age, dark, (0.22 + 0.42 * age) * much, 0.06 * age, ends=0.5)
        line([(x + s * 3.2, z + 0.6) for x, z in fold[(s + 1) // 2]], 2.6, light, 0.40 * age * much, ends=0.5)
        spot(s * (mouth + 2), lip[-1][2], 2.6, dark, 0.45 * much)
        if age:
            for up in (5, 0.5, -4, -8):
                line([(s * (49 + k * 4.5), 4 + up * (0.7 + k * 0.32)) for k in range(4)], 1.1, dark, 0.55 * age * much, 0.04 * age)
            line([(s * (mouth + 5), line_z - 4), (s * (mouth + 4), line_z - 13), (s * (mouth - 1), line_z - 20)], 1.7, dark, 0.45 * age * much, 0.05 * age)
            line([(s * 60 * wide, low(-18)), (s * 56 * wide, low(-38)), (s * 48 * wide, low(-56))], 1.4, warm * 0.7, 0.40 * age * much, 0.03)
        if angry > 0.4:
            line([(s * 5, 12), (s * 6, 21), (s * 4.5, 32)], 1.6, dark, 0.60 * much * min(1, age + 0.35), 0.06 * age)
        line([(s * 3.2, line_z + 21), (s * 3.6, line_z + 10 * lips + 3)], 2.0, warm * 0.8, 0.40 * much)
    if age:
        for i, z in enumerate((40, 48, 57, 66, 74)):
            half = 38 - 4 * abs(i - 2)
            line([(x, z + 1.8 * math.sin(x * 0.09 + i * 1.7) + 0.9 * math.sin(x * 0.23 + i)) for x in np.linspace(-half, half, 12)], 1.5, dark, (0.55 if i in (1, 2, 3) else 0.35) * age * much, 0.06 * age)
            line([(x, z - 3.0 + 1.8 * math.sin(x * 0.09 + i * 1.7)) for x in np.linspace(-half, half, 12)], 2.4, light, 0.28 * age * much)
    line([(x, z) for x, _, z in lip], 1.3, dark, 0.75 * much, 0.02, ends=0.15)
    line([(-12, line_z - 12 * lips - 1), (0, line_z - 13.5 * lips - 1), (12, line_z - 12 * lips - 1)], 5.0, dark, 0.40 * much)
    line([(-9, low(-86)), (0, low(-83)), (9, low(-86))], 2.2, warm * 0.8, 0.32 * much)


def bald(sheet, tone, much=1.0, spots=26, seed=1):
    """The top of a head without hair: spots of many summers, veins, folds and the shadow of what used to grow there."""
    tone = np.array(tone)
    dark, warm, light, vein = tone * (0.30, 0.17, 0.16), tone * (0.72, 0.42, 0.38), np.clip(tone * (1.30, 1.40, 1.35), 0, 1), tone * (0.55, 0.46, 0.60)
    odd = np.random.default_rng(seed)
    for i in range(44):
        a, r = odd.uniform(0, 2 * math.pi), 82 * math.sqrt(odd.uniform(0, 1))
        sheet.spot(math.sin(a) * r * 0.9, 12 + math.cos(a) * r * 1.1, odd.uniform(9, 22), (warm, light, warm)[i % 3], much * odd.uniform(0.20, 0.48), seed=i)
    for i in range(40):  # stubble, thicker to the sides and the back
        a = 0.9 + (2 * math.pi - 1.8) * i / 39
        sheet.spot(-math.sin(a) * 74, 15 - math.cos(a) * 90, 17, dark, 0.30 * much, seed=i)
    for s in (-1, 1):  # veins from the temples
        for k in range(2):
            x, y, way, points = s * (62 - 6 * k), -44 + 30 * k, -s * 1.0, []
            for i in range(11):
                points.append((x, y))
                x, y = x + way * 4.6 + 2.2 * math.sin(i * 1.9 + s + k), y + 4.2 + 3.6 * math.cos(i * 1.4 + k * 2 + s)
            sheet.line(points, 2.2, vein, 0.45 * much, -0.03)
            sheet.line([points[4], (points[4][0] + way * 3, points[4][1] - 9), (points[4][0] + way * 11, points[4][1] - 14)], 1.6, vein, 0.38 * much, -0.02)
    for i, y in enumerate((-66, -56, -45, 74, 84, 94)):  # folds before and behind
        half = 44 if i < 3 else 36
        for down, wide, color, strong, deep in ((0, 1.9, dark, 0.50, 0.07), (3.2, 2.8, light, 0.30, 0.0)):
            sheet.line([(x, y + down + 0.006 * x * x * (1 if i < 3 else -1) + 1.8 * math.sin(x * 0.11 + i * 1.9)) for x in np.linspace(-half, half, 12)], wide, color, strong * much, deep)
    for i in range(spots):
        a, r = odd.uniform(0, 2 * math.pi), 74 * math.sqrt(odd.uniform(0.02, 1))
        sheet.spot(math.sin(a) * r * 0.9, 8 + math.cos(a) * r, odd.uniform(1.6, 5.5), tone * (0.46, 0.30, 0.24), much * odd.uniform(0.55, 0.85), seed=i * 1.7, hard=1.8)
