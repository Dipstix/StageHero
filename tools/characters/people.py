"""Heads and bodies for the characters that are more or less human."""
import math

import bmesh
import numpy as np
from mathutils import Matrix, Vector

import clothes
import drawn
import hairs
import sculpt
import surface
from kit import V


def painted(s, color):
    """The color, with what is painted on the part over it."""
    paint = s.node("ShaderNodeAttribute", attribute_name="paint")
    covered = s.node("ShaderNodeAttribute", attribute_name="covered")
    return s.mix(covered.outputs["Fac"], color, paint.outputs["Color"])


def skin(color, name="skin", rough=0.68, bumps=1.0, rich=1.0, shine=0.0, above=0.0):
    """Skin with pores, and with more blood in some places than in others. rich: how much its color differs from place to place. shine: how much light it has of its own, for a face that is always in the shadow of something, and above which height."""
    def build(s):
        s.drawing, s.tone = drawn.Drawing(s), color
        less = lambda *ks: tuple(c * (1 - (1 - k) * rich) for c, k in zip(color, ks))
        pores = s.node("ShaderNodeTexVoronoi", feature="F1")
        place = s.node("ShaderNodeTexCoord")
        s.link(place.outputs["Object"], pores.inputs["Vector"])
        pores.inputs["Scale"].default_value = 520.0
        blood = s.ramp(s.noise(34, 6, 0.70), 0.38, 0.64)
        warm = s.mix(blood, s.rgb(less(0.82, 0.58, 0.53)), s.rgb(tuple(min(1, c * k) for c, k in zip(color, (1.08, 1.12, 1.12)))))
        spots = s.math("MULTIPLY", s.ramp(s.noise(140, 3, 0.7), 0.60, 0.74), 0.42 * rich)
        warm = s.mix(spots, warm, s.rgb(tuple(c * k for c, k in zip(color, (0.72, 0.55, 0.50)))))
        # The folds of skin over each joint of a finger, and the one below it
        finger = s.node("ShaderNodeSeparateXYZ")
        s.link(s.node("ShaderNodeAttribute", attribute_name="finger").outputs["Vector"], finger.inputs[0])
        off = s.math("SUBTRACT", finger.outputs[0], s.math("ROUND", finger.outputs[0], 0.0))
        joint = s.math("MULTIPLY", s.math("MULTIPLY", s.math("GREATER_THAN", finger.outputs[0], 0.6), s.math("LESS_THAN", finger.outputs[0], 2.5)), finger.outputs[2])
        near = s.math("SUBTRACT", 1.0, s.ramp(s.math("ABSOLUTE", off), 0.05, 0.19))
        waves = s.ramp(s.math("COSINE", s.math("ADD", s.math("MULTIPLY", off, 80.0), s.math("MULTIPLY", s.noise(95, 2), 5.0)), 0.0), 0.35, 0.95)
        above, below = s.ramp(finger.outputs[1], 0.05, 0.55), s.ramp(s.math("MULTIPLY", finger.outputs[1], -1.0), 0.05, 0.4)
        folds = s.math("MULTIPLY", s.math("MAXIMUM", s.math("MULTIPLY", s.math("MULTIPLY", waves, near), above), s.math("MULTIPLY", s.math("SUBTRACT", 1.0, s.ramp(s.math("ABSOLUTE", off), 0.008, 0.035)), below)), joint)
        warm = s.mix(s.math("MULTIPLY", s.math("MULTIPLY", near, joint), 0.45), warm, s.rgb(tuple(c * k for c, k in zip(color, (0.92, 0.50, 0.42)))))
        warm = s.mix(s.math("MULTIPLY", folds, 0.80), warm, s.rgb(tuple(c * k for c, k in zip(color, (0.34, 0.17, 0.14)))))
        fine = s.math("ADD", s.math("ADD", s.math("SUBTRACT", s.drawing.height(s), s.math("MULTIPLY", folds, 0.12)), s.math("MULTIPLY", pores.outputs["Distance"], 0.032 * bumps)), s.math("MULTIPLY", s.noise(90, 4), 0.030 * bumps))
        glow = None
        if shine:
            high = s.node("ShaderNodeSeparateXYZ")
            s.link(place.outputs["Object"], high.inputs[0])
            glow = s.mix(s.ramp(s.math("SUBTRACT", high.outputs[2], above), 0.0, 0.05), s.rgb((0.0, 0.0, 0.0)), s.rgb(tuple(c * shine for c in color)))
        s.finish(s.drawing.over(s, painted(s, warm)), 0.0, s.math("ADD", s.math("MULTIPLY", s.noise(60, 4), 0.12), rough - 0.05), height=fine, kind="skin", lit=0.22, shaped=0.45, glow=glow)
    return surface.keep(name, build)


def hair(color, name="hair", stretch=(9, 1, 1), bumps=1.0, light=1.7, dark=0.30):
    """Hair. In a lock the hairs run along it, light and dark in turn, and elsewhere along the way that stretch says."""
    def build(s):
        strand = s.node("ShaderNodeAttribute", attribute_name="strand")
        parts = s.node("ShaderNodeSeparateXYZ")
        s.link(strand.outputs["Vector"], parts.inputs[0])

        def lines(across, along, detail):
            turn = s.node("ShaderNodeCombineXYZ")
            for i, value in enumerate((s.math("MULTIPLY", parts.outputs[0], across), s.math("MULTIPLY", parts.outputs[1], along), s.math("MULTIPLY", parts.outputs[2], 3.7))):
                s.link(value, turn.inputs[i])
            node = s.node("ShaderNodeTexNoise")
            node.inputs["Scale"].default_value, node.inputs["Detail"].default_value, node.inputs["Roughness"].default_value = 1.0, detail, 0.6
            s.link(turn.outputs[0], node.inputs["Vector"])
            return node.outputs[0]

        is_lock = s.math("GREATER_THAN", parts.outputs[2], 0.5)
        choose = lambda a, b: s.math("ADD", s.math("MULTIPLY", a, is_lock), s.math("MULTIPLY", b, s.math("SUBTRACT", 1.0, is_lock)))
        fine = choose(lines(13.0, 0.30, 3), s.noise(42, 5, 0.6, stretch))
        broad = choose(lines(2.6, 0.22, 2), s.noise(14, 3, 0.6, stretch))
        mixed = s.ramp(s.math("ADD", s.math("MULTIPLY", fine, 0.55), s.math("MULTIPLY", broad, 0.45)), 0.38, 0.62)
        shade = s.mix(mixed, s.rgb(tuple(c * dark for c in color)), s.rgb(color))
        shade = s.mix(s.math("MULTIPLY", s.ramp(broad, 0.52, 0.72), s.ramp(fine, 0.42, 0.62)), shade, s.rgb(tuple(min(1.0, c * light + 0.012) for c in color)))
        s.finish(painted(s, shade), 0.0, s.math("ADD", s.math("MULTIPLY", fine, 0.25), 0.30), height=s.math("ADD", s.math("MULTIPLY", fine, bumps * 0.45), s.math("MULTIPLY", broad, bumps * 0.8)), kind="hair", lit=0.5)
    return surface.keep(name, build)


def cloth(name, color, bumps=0.45, vary=0.75, rough=0.75, grain=0.22, ribs=0, wear=1.0, damask=None, size=0.030, relief=1.0, shaped=1.0):
    """Threads, and the folds that every piece of clothing gets when it is worn. grain: how much the threads differ in color. ribs: how many go around the body, for a knitted hem. wear: how dark the folds are, and how pale it is where it was rubbed. damask: the color of a pattern that is woven in, and size how far apart it is. relief: how deep the folds are in its normals. shaped: how much light and shadow is painted on it."""
    def build(s):
        threads = s.noise(330, 3, 0.6)
        folds = s.math("ABSOLUTE", s.math("SUBTRACT", s.noise(7.5, 2, 0.45, (1, 1, 0.55)), 0.5))  # 0 in the sharp line of a fold
        folds = s.ramp(folds, 0.0, 0.16)
        worn = s.math("ADD", s.math("MULTIPLY", folds, 0.55), s.math("MULTIPLY", s.ramp(s.noise(6, 4), 0.3, 0.7), 0.45))
        base = s.mix(worn, s.rgb(tuple(c * vary for c in color)), s.rgb(color))
        if damask:
            place = s.node("ShaderNodeSeparateXYZ")
            s.link(s.node("ShaderNodeTexCoord").outputs["Object"], place.inputs[0])
            across = s.math("ADD", place.outputs[0], s.math("MULTIPLY", place.outputs[1], 0.9))
            u = s.math("COSINE", s.math("MULTIPLY", across, 2 * math.pi / size), 0.0)
            v = s.math("COSINE", s.math("MULTIPLY", place.outputs[2], 2 * math.pi / size / 1.25), 0.0)
            both = s.math("ADD", u, v)
            lines = s.math("SUBTRACT", 1.0, s.ramp(s.math("ABSOLUTE", both), 0.10, 0.22))
            flower = s.math("MULTIPLY", s.ramp(s.math("ABSOLUTE", both), 1.05, 1.20), s.math("SUBTRACT", 1.0, s.math("MULTIPLY", s.ramp(s.math("ABSOLUTE", both), 1.45, 1.55), s.math("SUBTRACT", 1.0, s.ramp(s.math("ABSOLUTE", both), 1.75, 1.82)))))
            woven = s.math("MULTIPLY", s.math("MAXIMUM", lines, flower), s.ramp(s.noise(60, 3), 0.25, 0.45))
            base = s.mix(s.math("MULTIPLY", woven, 0.75), base, s.rgb(damask))
        if wear:
            crease = s.math("MULTIPLY", s.math("SUBTRACT", 1.0, s.ramp(folds, 0.0, 0.55)), 0.62 * wear)
            base = s.mix(crease, base, s.rgb(tuple(c * 0.36 for c in color)))
            edge = s.math("MULTIPLY", s.ramp(folds, 0.40, 0.62), s.math("SUBTRACT", 1.0, s.ramp(folds, 0.66, 1.0)))  # the light catches the cloth right beside a fold
            base = s.mix(s.math("MULTIPLY", edge, 0.40 * wear), base, s.rgb(tuple(min(1.0, c * 1.6 + 0.010) for c in color)))
            base = s.mix(s.math("MULTIPLY", s.math("MULTIPLY", s.ramp(s.noise(13, 5, 0.7), 0.52, 0.70), folds), 0.42 * wear), base, s.rgb(tuple(min(1.0, c * 1.45 + 0.012) for c in color)))
        if grain:
            base = s.mix(s.math("MULTIPLY", s.ramp(s.noise(210, 2, 0.5, (1, 1, 0.30)), 0.42, 0.62), grain), base, s.rgb(tuple(c * 0.45 for c in color)))
            base = s.mix(s.math("MULTIPLY", s.ramp(s.noise(170, 2, 0.5, (0.35, 0.35, 1.4)), 0.50, 0.68), grain * 0.7), base, s.rgb(tuple(min(1.0, c * 1.5 + 0.01) for c in color)))
        if ribs:
            place = s.node("ShaderNodeSeparateXYZ")
            s.link(s.node("ShaderNodeTexCoord").outputs["Object"], place.inputs[0])
            wave = s.math("SINE", s.math("MULTIPLY", s.math("ARCTAN2", place.outputs[0], place.outputs[1]), float(ribs)))
            base = s.mix(s.ramp(wave, -0.4, 0.5), s.rgb(tuple(c * 0.42 for c in color)), base)
        s.finish(base, 0.0, s.math("ADD", s.math("MULTIPLY", threads, 0.2), rough - 0.1), height=s.math("ADD", s.math("MULTIPLY", threads, bumps * 0.20), s.math("MULTIPLY", folds, 0.3 + 0.7 * relief)), lit=0.35 + 0.20 * wear, relief=relief, shaped=shaped)
    return surface.keep(name, build)


def eyes(**look):
    return {"eye": eye(**look)}


class Head:
    """The middle of the head, and places on it. x is to the character's left, y to the back and z up."""

    def __init__(self, f, up=0.090):
        self.f, self.bone = f, f.bones["Head_M"]
        self.neck = f.bones["Neck_M"]
        self.middle = V(0, self.bone.y - 0.012, self.bone.z + up)
        self.surface = None

    def at(self, x, y, z):
        return self.middle + V(x, y, z)

    def on(self, x, z, out=0.0):
        """A place on the front of the face, in millimetres, and which way is out there."""
        hit, normal, _, _ = self.surface.ray_cast(self.at(x / 1000, -0.4, z / 1000), V(0, 1, 0))
        if hit is None:
            hit, normal, _, _ = self.surface.find_nearest(self.at(x / 1000, -0.05, z / 1000))
        return hit + normal * out / 1000, normal

    def close(self, x, y, z, out=0.0):
        """The place on the skin that is the nearest to this one, and which way is out there."""
        hit, normal, _, _ = self.surface.find_nearest(self.at(x / 1000, y / 1000, z / 1000))
        return hit + normal * out / 1000, normal

    def face(self, material="skin", wide=1.0, long=1.0, crown=1.0, jaw=1.0, chin=1.0, nose=1.0, nostrils=1.0, hook=0.0, cheeks=1.0, bones=1.0, brow=1.0, lips=1.0, mouth=24, smile=0.0, open_=0.0, neck=42, cords=1.0, ears=1.0,
             age=0.0, eye=16.5, upper=6.6, lower=5.2, angry=0.3, slant=1.0, wide_eye=14.6, lip_color=(0.42, 0.17, 0.14), stubble=None, liner=(0.05, 0.02, 0.015), line=0.6, shade=None, blush=1.0, tone=(0.46, 0.245, 0.175), apple=True, faces=14500, full=0.0, creases=1.0, traps=True, soft=0, modelled=0.0, lines=0.0, contour=0.0, freckles=0, bald=0.0, seed=1, wing=False):
        """All of the face in one piece of clay. Lengths are in millimetres, and what has no length is 1 for an average face.
        smile lifts the corners of the mouth, open_ is how far it is open, upper and lower how far the eyelids are, and age makes lines.
        full fills the hollow below the cheekbones, creases is how deep the lines beside the mouth are, and without traps the neck ends in a collar.
        soft: the game lights a face in hard steps, and with this the light sees a rounder face than there is.
        modelled: soft shadows and lights that are painted on, for a face that would be flat without them.
        lines and contour: how strong the lines and the shape are that are drawn on it. bald: how much there is to see on top of the head."""
        c = sculpt.Clay((-116, -132, -290), (116, 128, 138), voxel=1.4)
        w = wide
        low = lambda z: z * long if z < 0 else z
        both = (-1, 1)
        # The skull, and what is on it
        c.ball((0, 15, 32), (78 * w, 94, 82 * crown))
        c.ball((0, -20, 40), (62 * w, 63, 48), k=20)
        c.ball((0, -20, low(-22)), (59 * w, 57, 62), k=16)
        c.ball((0, -55, low(-56)), (33 * min(1, jaw + 0.06), 30, 26), k=14)
        c.ball((0, -16, low(-64)), (42 * jaw * w, 46, 30), k=14)
        for s in both:
            c.path([(s * 51 * w * jaw, 4, low(-44)), (s * 43 * w * jaw, -18, low(-75)), (s * 16 * jaw, -60, low(-95))], [15, 14 * jaw, 14], k=16)
            c.ball((s * 46 * w * min(1, jaw + 0.03), -14, low(-38)), (15, 26, 32), k=18)  # the muscle that the teeth are clenched with
            c.path([(s * 67 * w, 4, -6), (s * 59 * w, -36, -12), (s * 37, -60, -20)], [7 * bones, 10.5 * bones, 9.5 * bones], k=13)
            c.ball((s * 36 * w, -48, low(-42)), (19 * cheeks, 20 * cheeks, 24 * cheeks), k=14)
            if full:
                c.ball((s * 45 * w, -37, low(-32)), (19 * full, 24 * full, 28 * full), k=20)
        c.ball((0, -68, low(-97)), (19 * chin, 17 * chin, 14 * chin), k=11)
        # The neck, with the two cords that turn the head
        c.path([(0, 18, -50), (0, 30, -130), (0, 48, -264)], [neck, neck * 0.98, neck * 1.16], k=12)
        for s in both:
            if traps:
                c.path([(s * 12, 58, -184), (s * 75, 62, -266)], [neck * 0.75, neck * 0.60], k=16)
            if cords:
                c.path([(s * 56 * w, 16, -44), (s * neck * 0.80, 8, -140), (s * 13, 52 - neck * 1.16, -230)], [8 * cords, 7 * cords, 6 * cords], k=10)
        if apple:
            c.ball((0, 30 - neck * 0.96, -138), (8, 8, 13), k=8)
        # The brows, the nose and the holes for the eyes
        eye_x, eye_y, eye_z = 31.5, eye - 80.5, 4.5
        for s in both:
            c.path([(s * 7, -77, 20 - 2 * angry), (s * 28, -78, 25), (s * 50 * w, -58, 19)], [7.5 * brow, 8 * brow, 6 * brow], k=10)
        n = nose - 1
        for s in both:
            c.ball((s * eye_x, -87, 4), (20, 13, 13.5), k=9, carve=True)
            c.path([(s * 7, -74, 7), (s * 12.5 * nostrils, -81 - 6 * n, -23)], [5.5, 6 + 3 * n], k=10)
            c.path([(s * 4.5, -80, 2), (s * 6.5 * nostrils, -87 - 6 * n - 0.3 * hook, -14), (s * 7 * nostrils, -90 - 7 * n, -22)], [6, 7 + 2 * n, 7 + 3 * n], k=8)
        c.path([(0, -78, 17), (0, -88 - 6 * n - hook, -1), (0, -98 - 12 * n - hook * 0.4, -16)], [6.5, 6 + 3 * n, 7 + 4 * n], k=8)
        c.ball((0, -101.5 - 13 * n, -24 - 4 * n), (9.2 * nose, 10 * nose, 8.2 * nose), k=6)
        for s in both:
            c.ball((s * (3.0 + 8.0 * nostrils), -88 - 7 * n, -28 - 3 * n), (7 * nostrils, 11.5 * nose, 7.2 * nose), k=6)
        c.path([(0, -101 - 10 * n, -31 - 5 * n), (0, -88, -36 - 3 * n)], [4, 4.5], k=4)
        for s in both:
            c.ball((s * 6.6 * nostrils, -94 - 7 * n, -36.5 - 6 * n), (3.3 * nostrils, 6.5, 4.6), k=2, carve=True, turn=Matrix.Rotation(s * 0.25, 3, "Z"))
        for s in both:
            c.groove([(s * (6.5 + 8.5 * nostrils), -17 - 2 * n), (s * (7.5 + 11.5 * nostrils), -25 - 3 * n), (s * (6.5 + 10 * nostrils), -34 - 4 * n)], 0.9, k=4, deep=0.10)
        # The eyelids lie around the eyes
        def lid(s, t, up):
            corner = eye_z + 1.4 * slant * t
            if up:
                return corner + upper * (1 - abs(t) ** 2.4) * (1 + 0.45 * angry * t) - angry * 1.2 * (1 - abs(t) ** 2.4)
            return corner - lower * (1 - abs(t) ** 2.0)

        def on_lid(s, t, z, out):
            x = t * wide_eye
            return (s * (eye_x + x), eye_y - math.sqrt(max(9.0, (eye + out) ** 2 - x * x - (z - eye_z) ** 2)), z)

        steps = [i / 6 - 1 for i in range(13)]
        self.lids = {}
        for s in both:
            c.ball((s * eye_x, eye_y, eye_z), eye + 1.9, k=6.5)
            for up in (True, False):
                self.lids[s, up] = [on_lid(s, t, lid(s, t, up) + (0.9 if up else -0.7), 1.2) for t in steps]
                c.path(self.lids[s, up], 1.7 if up else 1.3, k=2.0)
            c.path([on_lid(s, t, lid(s, t, True) + 5.2 - 0.8 * abs(t), 2.6) for t in steps[1:]], 0.9, k=3.0, carve=True)
            if age:
                c.path([on_lid(s, t, lid(s, t, False) - 6.5 + 1.5 * t * t, 3.0) for t in steps[:-1]], 0.5 + 0.6 * age, k=4, carve=True)
                for up in (4, 0, -4):  # crow's feet
                    c.groove([(s * (50 + k * 4), 4 + up * (0.7 + k * 0.35)) for k in range(4)], 0.5 + 0.4 * age, k=2.5, deep=0.3)

            def opening(x, y, z, s=s):
                t = (s * x - eye_x) / wide_eye
                inside = np.clip(np.abs(t), 0, 1)
                corner = eye_z + 1.4 * slant * t
                top = corner + (upper * (1 + 0.45 * angry * t) - angry * 1.2) * (1 - inside ** 2.4)
                bottom = corner - lower * (1 - inside ** 2.0)
                return np.maximum(np.maximum(np.maximum(z - top, bottom - z) * 0.85, (np.abs(t) - 1) * wide_eye), y - (eye_y - 3))

            c.cut_field((s * eye_x - 20, eye_y - 30, eye_z - 14), (s * eye_x + 20, eye_y + 4, eye_z + 14), opening, k=0.8)
        # The mouth
        line_z = low(-59)
        ts = [i / 8 - 1 for i in range(17)]
        full = lambda t: math.sqrt(max(0.0, 1 - t * t))
        lip_y = {t: c.front(mouth * t, line_z) for t in ts}
        corner = lambda t: line_z + smile * abs(t) ** 2.2
        cupid = lambda x: 1.0 * math.exp(-((abs(x) - 5) / 3) ** 2) - 0.8 * math.exp(-(x / 2.5) ** 2)
        c.path([(0, c.front(0, line_z + 17) - 0.6, line_z + 17), (0, lip_y[0] - 1.6, line_z + 8)], 1.8, k=4, carve=True)
        above = [(mouth * t, lip_y[t] - 1.4, corner(t) + 2.7 * full(t) * lips + cupid(mouth * t) * lips + 0.2 * open_ * full(t)) for t in ts]
        below = [(mouth * t * 0.94, lip_y[t] - 0.8, corner(t) - open_ * full(t) - 3.8 * full(t) * lips - 0.4) for t in ts]
        above_r, below_r = [0.8 + 3.0 * lips * full(t) for t in ts], [0.7 + 4.0 * lips * full(t) for t in ts]
        c.path(above, above_r, k=2.6)
        c.path(below, below_r, k=2.6)
        c.groove([(x, line_z - open_ - 13.5 * lips) for x in (-11, -4, 4, 11)], 3.0, k=7, deep=0.12)
        if open_:
            def gap(x, y, z):
                t = np.clip(np.abs(x) / mouth, 0, 1)
                round_ = np.sqrt(1 - t * t)
                middle_ = line_z + smile * t ** 2.2
                return np.maximum(np.maximum(np.maximum(z - middle_ - 0.25 * open_ * round_, middle_ - open_ * round_ - z), np.abs(x) - mouth), y - (lip_y[0] + 16))
            c.cut_field((-mouth - 3, lip_y[0] - 14, line_z - open_ - 6), (mouth + 3, lip_y[0] + 24, line_z + abs(smile) + 6), gap, k=0.8)
        else:
            c.path([(mouth * t, lip_y[t] - 4.6 * full(t) * lips - 1.0, corner(t)) for t in ts], 0.9, k=1.6, carve=True)
        for s in both:
            c.ball((s * (mouth + 1.5), lip_y[1.0] - 0.5, corner(1) + 0.3), (2.6, 3, 2.2), k=5, carve=True)
            fold = sculpt.rounded([(s * 18 * nostrils, low(-25)), (s * (mouth + 4), low(-41)), (s * (mouth + 9), low(-62)), (s * (mouth + 6), low(-72))][: 4 if age > 0.5 else 3], 1)
            c.groove(fold, (0.5 + 1.2 * age + 0.05 * abs(smile)) * creases, k=6 + 2 * age, deep=(0.20 + 0.08 * min(1, age)) * creases)
        if age:
            for i, z in enumerate((47, 57, 67)):
                c.groove([(x, z + 1.4 * math.sin(x * 0.09 + i)) for x in range(-34 + 4 * i, 35 - 4 * i, 4)], 0.6 + 0.5 * age, k=3.5, deep=0.25)
        if angry > 0.4:
            for s in both:
                c.groove([(s * 4.5, 14), (s * 5.5, 22), (s * 4.0, 30)], 0.7 + 0.6 * angry, k=3.5, deep=0.25)
        self._ears(c, w, ears)
        if bald:  # a skull is no egg
            x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
            on_top = sculpt.soft(z, 38, 62)
            c.far -= on_top * bald * (1.5 * clothes.wander(x, y, z, 34.0) + 1.0 * clothes.wander(x + 50, y, z, 17.0))
            c.far += on_top * bald * (1.6 * np.exp(-((y - 18 - 0.05 * x) / 6) ** 2) * (np.abs(x) < 70) - 1.4 * np.exp(-((np.abs(x) - 34) / 15) ** 2 - ((y + 30) / 26) ** 2))

        bm = c.mesh(self.middle, faces)
        part = self.f.add(bm, material, self.nod, sharp=100)
        self.surface = sculpt.tree(part)
        self.mouth_line = [(mouth * t, lip_y[t], corner(t)) for t in ts]
        self.eye, self.eye_at = eye, (eye_x, eye_y, eye_z)

        # What is painted on it
        p = (np.array([tuple(v.co) for v in part.data.vertices], np.float32) - np.array(tuple(self.middle), np.float32)) * 1000
        x, y, z = p.T
        side = np.abs(x)
        paint = sculpt.Paint(len(p))
        spot = lambda sx, sy, sz, size: np.exp(-((side - sx) ** 2 + (y - sy) ** 2 + (z - sz) ** 2) / (2 * size * size))
        tone = np.array(tone)
        red, deep = np.clip(tone * (1.12, 0.58, 0.55), 0, 1), tone * (0.50, 0.38, 0.38)
        paint.add(red, 0.55 * blush * np.maximum.reduce([spot(42, -58, low(-30), 14), spot(0, -108, -24, 11) * 1.1, spot(90, 12, 0, 18) * 1.1, spot(0, -84, low(-98), 10) * 0.5]))
        paint.add(tone * (0.80, 0.80, 0.85), 0.22 * np.maximum(spot(0, 0, low(-110), 34), 0))  # below the jaw
        paint.add(tone * (0.66, 0.52, 0.55), 0.55 * spot(eye_x, eye_y - 14, eye_z + 1, 9))
        if modelled:
            shadow, light = np.clip(tone * (0.36, 0.17, 0.17), 0, 1), np.clip(tone * (1.45, 1.60, 1.60), 0, 1)

            def patch(x_, y_, z_, size):  # on the skin that is the nearest to there
                place = (self.close(x_, y_, z_)[0] - self.middle) * 1000
                return spot(abs(place.x), place.y, place.z, size)

            paint.add(shadow, np.clip(modelled * np.maximum.reduce([
                0.46 * patch(60 * w, -42, low(-36), 15), 0.40 * patch(47 * w, -58, low(-50), 12),  # below the cheekbones, to the mouth
                0.45 * patch(eye_x + 4, -84, eye_z + 11, 9), 0.34 * patch(eye_x - 15, -84, eye_z + 2, 7), 0.26 * patch(eye_x, -84, eye_z - 12, 8),  # around the eyes
                0.40 * patch(66 * w, -34, 30, 16), 0.36 * patch(13, -92, -12, 6), 0.34 * patch(0, -96, low(-77), 7),  # the temples, beside the nose and below the lip
                0.16 * sculpt.soft(-z, -low(-90), -low(-90) + 24) * sculpt.soft(y, -76, -48) * (1 - sculpt.soft(-z, -low(-90) + 24, -low(-90) + 62))]), 0, 0.8))  # just below the jaw
            paint.add(light, np.clip(modelled * np.maximum.reduce([0.42 * patch(40 * w, -72, low(-15), 10), 0.36 * patch(0, -110, -6, 7), 0.28 * patch(0, -96, 42, 16), 0.30 * patch(0, -100, low(-97), 8)]), 0, 0.6))
        if stubble is not None:
            area = sculpt.soft(-z, -low(-36) - 6, -low(-36) + 14) * sculpt.soft(-y, 2, 26) * (1 - sculpt.soft(-z, -low(-84), -low(-84) + 40)) * (1 - 0.8 * spot(38, -58, low(-34), 12))
            paint.add(stubble, 0.42 * area)
        if shade is not None:  # on the upper eyelids
            for s in both:
                paint.add(shade, 0.9 * (1 - sculpt.soft(sculpt.near_path(p, [(a, b, c_ + 3.2) for a, b, c_ in self.lids[s, True]]), 2.5, 6.5)) * (z > eye_z))
        for s in both:
            for up, strong in ((True, 1.0), (False, 0.55)):
                paint.add(liner, line * strong * (1 - sculpt.soft(sculpt.near_path(p, [(a, b, c_ - (0.9 if up else -0.7)) for a, b, c_ in self.lids[s, up]]), 0.7, 2.3)))
        lip = np.minimum(sculpt.near_path(p, above, above_r), sculpt.near_path(p, below, below_r))
        paint.add(lip_color, 0.92 * (1 - sculpt.soft(lip, 0.1, 1.5)) * (side < mouth + 1))
        inside = (1 - sculpt.soft(sculpt.near_path(p, self.mouth_line), 0.8, 2.0)) * 0.75 if not open_ else (y > lip_y[0] + 4) * (z > line_z - open_ - 6) * (z < line_z + abs(smile) + 6) * (side < mouth - 2.5) * (y > np.interp(side, [mouth * t for t in ts[8:]], [lip_y[t] for t in ts[8:]]) + 3.0) * (y < lip_y[0] + 25)
        paint.add((0.06, 0.012, 0.012), inside)
        paint.add(deep, 0.6 * (1 - sculpt.soft(np.sqrt((side - 6.6 * nostrils) ** 2 + (y + 94 + 7 * n) ** 2 + (z + 37 + 6 * n) ** 2), 3.5, 6)))
        paint.put_on(part)
        drawing = getattr(surface.SURFACES.get(material), "drawing", None)
        if drawing and (lines or contour or bald):
            drawing.lies_on(part, p)
            if lines or contour:
                folds = [[(s * 18 * nostrils, low(-25)), (s * (mouth + 4), low(-41)), (s * (mouth + 9), low(-62)), (s * (mouth + 6), low(-72))][: 4 if age > 0.5 else 3] for s in both]
                drawn.face(drawing.sheets["front"], tone, self.lids, (eye_x, eye_y, eye_z), nostrils, folds, mouth, self.mouth_line, line_z, lips, lines, age, contour, angry, w, low, freckles, seed, liner if wing else None)
            if bald:
                drawn.bald(drawing.sheets["top"], tone, bald, seed=seed)
            drawing.done()
        if soft:
            own = np.maximum.reduce([spot(eye_x, eye_y - 14, eye_z, 12), spot(0, -98, -20, 13), 1 - sculpt.soft(lip, 1.0, 7.0), sculpt.soft(side, 70 * w, 76 * w) * (np.abs(z) < 40), min(1.0, bald) * sculpt.soft(z, 40, 60)])
            around = None
            if not traps:  # a neck that goes into a collar is lit as a plain round one, also where it gets narrower
                way = np.stack([x, y - 34, np.zeros_like(x)], -1)
                around = way / np.maximum(1e-6, np.linalg.norm(way, axis=1, keepdims=True)), sculpt.soft(-z, -low(-100), -low(-100) + 22) * sculpt.soft(y, -62, -46)
            _round_light(part, soft, 1 - 0.75 * np.clip(own, 0, 1), around)
        return part

    def _ears(self, c, wide, size):
        for s in (-1, 1):
            out, back = V(s * 0.90, -0.43, 0.0).normalized(), V(s * 0.43, 0.90, 0.0).normalized()
            up = (V(0, 0.20, 0.98) - out * V(0, 0.20, 0.98).dot(out)).normalized()
            back = up.cross(out) * (-s if (up.cross(out)).dot(back) * s < 0 else s)
            back = back if back.y > 0 else -back
            turn = Matrix((back, up, out)).transposed()
            place = lambda u, v, o=0.0: tuple(V(s * 77 * wide, 9, -1) + (back * u + up * v + out * o) * size)
            if turn.determinant() < 0:  # a mirror is not a turn, but a ball does not mind which way it is
                turn = Matrix((back, up, -out)).transposed()
            c.ball(place(2, 3, 1.5), (13 * size, 25 * size, 3.6 * size), k=5, turn=turn)
            c.ball(place(-1, -22, 2), (7.5 * size, 8.5 * size, 3.6 * size), k=5, turn=turn)
            c.ball(place(-0.5, -3, 5.5), (8.5 * size, 11 * size, 5.5 * size), k=2, turn=turn, carve=True)
            rim = sculpt.rounded([place(u, v, o) for u, v, o in ((-3, -1, 2), (-9, 7, 3), (-8, 20, 3.5), (1, 29, 4), (12, 25, 5), (17, 10, 6), (14, -5, 5.5), (7, -17, 4), (0, -27, 3))])
            c.path(rim, [2.2 * size, 2.7 * size, 3.0 * size, 2.7 * size, 2.6 * size], k=2.0)
            c.path(sculpt.rounded([place(u, v, 3.4) for u, v in ((3, 20), (9, 8), (8, -5), (1, -14))]), [1.4 * size, 2.3 * size, 2.0 * size], k=2.5)
            c.ball(place(-9, -7, 4), (3.6 * size, 5.5 * size, 3.6 * size), k=2.5, turn=turn)

    def nod(self, point):
        """The neck goes with the head little by little."""
        low, high = self.neck.z + 0.01, self.bone.z - 0.005
        share = max(0.0, min(1.0, (point.z - low) / (high - low)))
        return [("Head_M", share), ("Neck_M", 1 - share)]

    def look(self, material="eye", aside=0.0, down=0.0):
        """The eyes, which look a little aside or down if asked."""
        x, y, z = self.eye_at
        for s in (-1, 1):
            middle, r = self.at(s * x / 1000, y / 1000, z / 1000), self.eye / 1000
            ahead = V(aside - s * 0.03, -1, -0.02 - down).normalized()
            turn = ahead.to_track_quat("Z", "Y").to_matrix()
            bm = bmesh.new()
            bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=20, radius=1.0)
            layer = bm.verts.layers.float_vector.new("place")
            for v in bm.verts:
                v[layer] = v.co
                bulge = 1 + 0.05 * max(0.0, 1 - (math.hypot(v.co.x, v.co.y) / 0.52) ** 2) if v.co.z > 0 else 1.0
                v.co = middle + turn @ (v.co * r * bulge)
            for v in [v for v in bm.verts if v.co.y > middle.y + r * 0.25]:
                bm.verts.remove(v)  # nobody sees the back
            self.f.add(bm, material, "Head_M", sharp=100)

    def brows(self, material, thick=1.0, angry=0.3, high=0.0, long=1.0, count=16, arch=3.0, wild=0.0):
        """Eyebrows of short hairs that lie over each other. angry pulls them down in the middle, and wild lets them stand out."""
        for s in (-1, 1):
            def way(t):
                return s * (9 + 41 * long * t), 19.5 + high - 7 * angry * (1 - t) ** 1.5 + arch * math.sin(min(1, t * 1.15) * math.pi) + 1.0 * t - 4.5 * t * t
            for row in range(2):
                for i in range(count):
                    t = (i + 0.5 * row) / count
                    odd = math.sin(i * 12.9 + row * 7.7 + s)
                    lift = (1 - t) * 0.55 - 0.15 + 0.18 * odd + wild * 0.5 * (odd + 0.3)
                    size = (1.0 - 0.45 * t) * thick
                    x, z = way(t)
                    z += (row - 0.5) * 3.2 * size
                    points = []
                    for k in range(5):
                        u = k / 4
                        far = 13 * u * (0.75 + 0.25 * odd) * (1 - 0.25 * t)
                        place, normal = self.on(x + s * far * math.cos(lift), z + far * math.sin(lift) * (1 - 0.7 * u), 0)
                        points.append((place + normal * 0.001 * (0.3 + (1.8 + wild * 3.0 * u) * thick * math.sin(math.pi * min(1, 0.25 + u * 0.75))), normal))
                    hairs.lock(self.f, points, 0.0021 * size, 0.0013 * size, material, "Head_M", seed=i + row * 40 + 3, around=6, rows=5, taper=(0.55, 1.0, 0.0))

    def tuft(self, root, way, long, wide, thick, material="hair", lift=(0.0, 2.0, 3.0, 1.0), bend=(0, 0, 0), seed=1, steps=5, **shape):
        """A lock of hair that grows out of the skin at root, goes a long way along the skin, and is lifted off it as far as lift says. In millimetres."""
        p, way, bend = V(*root), V(*way).normalized(), V(*bend)
        points = []
        for k in range(steps):
            t = k / (steps - 1)
            place, normal = self.close(*p)
            i = min(int(t * (len(lift) - 1)), len(lift) - 2)
            off = lift[i] + (lift[i + 1] - lift[i]) * (t * (len(lift) - 1) - i)
            points.append((place + normal * off / 1000, normal))
            way = (way + bend / (steps - 1)).normalized()
            p = (place - self.middle) * 1000 + way * long / (steps - 1)
        return hairs.lock(self.f, points, wide / 1000, thick / 1000, material, "Head_M", seed=seed, **shape)

    def patch(self, x, z, wide, high, lean, material, thick=0.0012, corner=0.35):
        """Something flat that is stuck to the face, such as a plaster. In millimetres."""
        rows = []
        for j in range(7):
            v = j / 3 - 1
            row = []
            for i in range(13):
                u = i / 6 - 1
                a, b = u * wide / 2 * (1 - corner * 0.35 * abs(v) ** 6), v * high / 2 * (1 - corner * abs(u) ** 8)
                place, normal = self.on(x + a * math.cos(lean) - b * math.sin(lean), z + a * math.sin(lean) + b * math.cos(lean))
                row.append(place + normal * 0.0010)
            rows.append(row)
        self.f.sheet(rows, material, "Head_M", thickness=thick, subdivide=0)

    def lashes(self, material, long=5.0):
        """Eyelashes on the upper lids, longer to the outside."""
        for s in (-1, 1):
            lid = self.lids[s, True][2:]
            for i, (x, y, z) in enumerate(lid):
                t = i / (len(lid) - 1)
                size = long * (0.45 + 0.55 * t)
                root = self.at(x / 1000, y / 1000 - 0.0010, (z - 0.8) / 1000)
                way = V(s * (0.15 + 0.75 * t), -0.85 + 0.35 * t, 0.10 + 0.35 * t).normalized()
                points = [(root + way * size * u / 1000 + V(0, 0, 0.0016 * u * u), V(0, 0, 1)) for u in (0, 0.5, 1)]
                hairs.lock(self.f, points, 0.0011, 0.0005, material, "Head_M", seed=300 + i, around=5, rows=4, taper=(1.0, 0.8, 0.0), ridges=0)

    def moustache(self, material="hair", long=34, drop=0.6, thick=1.0, count=9, high=0.0):
        """Locks from below the nose to both sides."""
        z = self.mouth_line[8][2]
        for s in (-1, 1):
            for row in range(2):
                for i in range(count):
                    t = i / (count - 1)
                    x = -0.5 + 18 * t
                    points = []
                    for k in range(6):
                        u = k / 5
                        far = long * (0.50 + 0.30 * t) * u
                        lean = 1.05 - 0.55 * t - 0.5 * u + drop * u * u * 0.8
                        place, normal = self.on(s * (x + far * math.cos(lean)), min(z + 11 + high - 3 * t - row * 3.0 - far * math.sin(lean), z + 12))
                        points.append((place + (normal * 0.6 + V(0, -0.5, 0)) * (0.5 + 4.6 * thick * math.sin(math.pi * min(0.86, 0.2 + 0.7 * u))) / 1000, normal))
                    hairs.lock(self.f, points, 0.0030 * thick, 0.0021 * thick, material, "Head_M", seed=60 + i * 3 + row * 31 + s, around=7, rows=6)

    def teeth(self, material, down=0.0, high=7.0, wide=0.86, behind=5.0):
        """The upper teeth, each of them a little rounded."""
        n = 8
        half = self.mouth_line[-1][0] * wide
        for i in range(n):
            x = half * ((i + 0.5) / n * 2 - 1)
            size = half / n * (1.12 if i in (3, 4) else 0.96)
            y = np.interp(x, [p[0] for p in self.mouth_line], [p[1] for p in self.mouth_line]) + behind
            z = np.interp(x, [p[0] for p in self.mouth_line], [p[2] for p in self.mouth_line]) + 1.5 - down
            self.f.box(self.at(x / 1000, y / 1000, (z - high / 2 + 1.5) / 1000), (size * 1.94 / 1000, 0.004, high / 1000), material if isinstance(material, str) else material(i), "Head_M", bevel=0.0012, segments=2, turn=Matrix.Rotation(math.atan2(x * 0.045, 1.0), 4, "Z"))

    def glasses(self, frame, size=0.0245, square=False, thick=0.0024, bridge=True, ahead=0.0, high=0.0):
        """Rims that stand clear of the brows and the nose, with a bridge over it and arms to the ears."""
        f, at = self.f, self.at
        nose, _ = self.on(0, 8)
        front = min(nose.y - self.middle.y + 0.0005, self.on(31, 24)[0].y - self.middle.y - 0.001) - ahead
        for s in (-1, 1):
            middle, way = at(s * 0.0335, front, 0.004 + high), V(s * 0.16, -1, 0.02)
            turn = way.to_track_quat("Y", "Z").to_matrix()
            power = 0.42 if square else 1.0
            ring = []
            for k in range(33):
                a = 2 * math.pi * k / 32
                bend = lambda x: math.copysign(abs(x) ** power, x)
                ring.append(middle + turn @ V(bend(math.cos(a)) * size, 0, bend(math.sin(a)) * size * (0.74 if square else 0.96) + (0.06 * size * math.cos(a) * -s if square else 0)))
            f.tube(ring, [(thick, thick * 1.35)] * 33, frame, "Head_M", sides=8, closed=False)
            hinge = middle + turn @ V(-s * -size, 0, 0.005) if (turn @ V(1, 0, 0)).x * s > 0 else middle + turn @ V(-s * size, 0, 0.005)
            f.box(hinge + V(s * 0.0015, 0.003, 0), (0.005, 0.009, 0.007), frame, "Head_M", bevel=0.0012)
            f.tube([hinge + V(s * 0.002, 0.005, 0), at(s * 0.0765, -0.030, 0.011), at(s * 0.0845, 0.010, 0.013), at(s * 0.0855, 0.026, 0.000)], [(thick * 0.8, thick * 1.5)] * 4, frame, "Head_M", sides=6, up=V(0, 0, 1), smooth_path=1)
        if bridge:
            f.tube([at(-0.0125, front - 0.001, 0.009 + high), at(0, front - 0.004, 0.013 + high), at(0.0125, front - 0.001, 0.009 + high)], [thick * 1.1] * 3, frame, "Head_M", sides=8, smooth_path=1)


def one_mass(f, material, middle, share=0.6):
    """Gives all the locks of a head of hair the light of one round shape, so that they are hair and not ropes."""
    for part in f.parts:
        if part.data.materials[0] is f.materials[material]:
            part.data.normals_split_custom_set_from_vertices([tuple((v.normal * (1 - share) + (v.co - middle).normalized() * share).normalized()) for v in part.data.vertices])


def parting(f, material, x, first, last, middle, color, deep=0.007, wide=0.007):
    """Presses the locks down where the hair is parted, and lifts them a little beside it. It is dark there."""
    for part in f.parts:
        if part.data.materials[0] is f.materials[material]:
            paint = sculpt.Paint(len(part.data.vertices))
            dark = np.zeros(len(part.data.vertices))
            for v in part.data.vertices:
                along = max(0.0, min(1.0, (v.co.y - first) / 0.02)) * max(0.0, min(1.0, (last - v.co.y) / 0.03)) * max(0.0, min(1.0, (v.co.z - middle.z) / 0.04))
                off = (v.co.x - x) / wide
                dark[v.index] = 0.85 * along * math.exp(-(off / 1.1) ** 2)
                v.co += (v.co - middle).normalized() * along * (0.45 * deep * math.exp(-((abs(off) - 2.0) / 0.9) ** 2) - deep * math.exp(-off * off))
            paint.add(color, dark)
            paint.put_on(part)
            part.data.update()


def _round_light(part, rounds, share, around=None):
    """Gives a face the normals of a smoother one. Its shape stays as it is. share: how much of that for each point. around: other normals, and how much of them for each point."""
    mesh = part.data
    own = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("normal", own)
    own = own.reshape(-1, 3)
    edges = np.empty(len(mesh.edges) * 2, np.int32)
    mesh.edges.foreach_get("vertices", edges)
    a, b = edges.reshape(-1, 2).T
    smooth = own.copy()
    for _ in range(rounds):
        near = np.stack([np.bincount(a, smooth[b, k], len(own)) + np.bincount(b, smooth[a, k], len(own)) for k in range(3)], -1)
        smooth += near / np.maximum(1e-6, np.linalg.norm(near, axis=1, keepdims=True))
        smooth /= np.maximum(1e-6, np.linalg.norm(smooth, axis=1, keepdims=True))
    mixed = own + (smooth - own) * share[:, None]
    if around:
        mixed += (around[0] - mixed) * around[1][:, None]
    mixed /= np.maximum(1e-6, np.linalg.norm(mixed, axis=1, keepdims=True))
    mesh.normals_split_custom_set_from_vertices(mixed.tolist())


def eye(iris=(0.10, 0.22, 0.30), size=0.50, name="eye", white=(0.80, 0.77, 0.73), glow=None):
    """An eye with a dark ring around its iris, rays in it, and the light of the stage in it."""
    def build(s):
        place = s.node("ShaderNodeAttribute", attribute_name="place")
        parts = s.node("ShaderNodeSeparateXYZ")
        s.link(place.outputs["Vector"], parts.inputs[0])
        x, y = parts.outputs[0], parts.outputs[1]
        far = s.math("SQRT", s.math("ADD", s.math("MULTIPLY", x, x), s.math("MULTIPLY", y, y)))
        angle = s.math("ARCTAN2", y, x)
        ray = s.node("ShaderNodeTexNoise")
        ray.inputs["Scale"].default_value, ray.inputs["Detail"].default_value = 9.0, 3
        both = s.node("ShaderNodeCombineXYZ")
        s.link(s.math("SINE", angle), both.inputs[0]), s.link(s.math("COSINE", angle), both.inputs[1]), s.link(s.math("MULTIPLY", far, 0.5), both.inputs[2])
        s.link(both.outputs[0], ray.inputs["Vector"])
        rays = s.ramp(ray.outputs[0], 0.35, 0.70)
        inner = s.mix(rays, s.rgb(tuple(c * 0.45 for c in iris)), s.rgb(tuple(min(1.0, c * 1.9 + 0.02) for c in iris)))
        inner = s.mix(s.ramp(s.math("MULTIPLY", y, -1.0), -size * 0.6, size), s.mix(s.value(0.55), inner, s.rgb((0.01, 0.01, 0.01))), inner)  # the lid shades the top
        inner = s.mix(s.ramp(far, size * 0.74, size * 0.97), inner, s.rgb(tuple(c * 0.10 for c in iris)))
        inner = s.mix(s.ramp(far, size * 0.40, size * 0.47), s.rgb((0.003, 0.003, 0.004)), inner)
        ball = s.mix(s.ramp(far, size + 0.05, 1.0), s.rgb(white), s.rgb(tuple(c * k for c, k in zip(white, (0.80, 0.52, 0.48)))))
        ball = s.mix(s.ramp(y, 0.12, 0.62), ball, s.mix(s.value(0.45), ball, s.rgb((0.10, 0.06, 0.06))))
        color = s.mix(s.ramp(far, size * 0.96, size * 1.05), inner, ball)
        light = s.math("SQRT", s.math("ADD", s.math("POWER", s.math("ADD", x, 0.17), 2.0), s.math("POWER", s.math("SUBTRACT", y, 0.17), 2.0)))
        burn = s.mix(s.math("MULTIPLY", s.math("SUBTRACT", 1.0, s.ramp(far, size * 0.5, size * 1.0)), s.ramp(rays, 0.0, 1.0)), s.rgb((0.0, 0.0, 0.0)), s.rgb(glow)) if glow else None
        s.finish(s.mix(s.ramp(light, 0.065, 0.10), s.rgb((0.95, 0.96, 1.0)), color), 0.0, 0.10, glow=burn)
    return surface.keep(name, build)


def spine(f):
    return f.along("Root_M", "Spine1_M", "Spine2_M", "Spine3_M", "Chest_M", "Neck_M")


def shape(f, big=1.0, belly=0.0, hem=-0.06, collar=0.0, shoulders=1.0, out=0.0):
    """The rings of a body, for clothes.top: how high, how wide, how deep, and where the middle is."""
    rings, size, middle = _rings(f, big, belly, hem, collar, shoulders)
    return [(z, size(a, b, fat, z)[0] + out, size(a, b, fat, z)[1] + out, middle - belly * 0.5 * fat) for z, a, b, fat in rings]


def _rings(f, big, belly, hem, collar, shoulders):
    chest, neck, root, shoulder = (f.bones[n] for n in ("Chest_M", "Neck_M", "Root_M", "Shoulder_L"))
    middle = chest.y + 0.008
    rings = [
        (root.z + hem, 0.158, 0.120, 0.2), (root.z + 0.01, 0.152, 0.116, 0.7), (root.z + 0.10, 0.138, 0.104, 1.0), (chest.z - 0.09, 0.144, 0.108, 0.7),
        (chest.z + 0.03, 0.162 * shoulders, 0.119, 0.15), (shoulder.z - 0.030, 0.176 * shoulders, 0.112, 0), (shoulder.z + 0.026, 0.148 * shoulders, 0.088, 0),
        (neck.z - 0.030, 0.082, 0.070, 0), (neck.z + 0.004 + collar, 0.060, 0.060, 0),
    ]
    size = lambda a, b, fat, z: (a * (1 + (big - 1) * (1 if z < shoulder.z else 0.4)) + belly * 0.35 * fat, b * (1 + (big - 1) * (1 if z < shoulder.z else 0.3)) + belly * 0.6 * fat)
    return rings, size, middle


def torso(f, material, big=1.0, belly=0.0, hem=-0.06, collar=0.0, shoulders=1.0, sides=30):
    """A body in one piece of clothing. Gives how far its front is out at a height, for what lies on it. Without a material it only does that."""
    rings, size, middle = _rings(f, big, belly, hem, collar, shoulders)
    if material:
        f.tube([V(0, middle - belly * 0.5 * fat, z) for z, _, _, fat in rings], [size(a, b, fat, z) for z, a, b, fat in rings], material, spine(f), sides=sides, smooth_path=1, up=V(0, 1, 0))

    def front(x, z, out=0.004):
        """A point on the front of the body, x to the side and z high."""
        z_low = max(rings[0][0], min(rings[-1][0], z))
        for low, high in zip(rings, rings[1:]):
            if low[0] <= z_low <= high[0]:
                t = (z_low - low[0]) / (high[0] - low[0])
                (a1, b1), (a2, b2) = size(low[1], low[2], low[3], low[0]), size(high[1], high[2], high[3], high[0])
                a, b, fat = a1 + (a2 - a1) * t, b1 + (b2 - b1) * t, low[3] + (high[3] - low[3]) * t
                return V(x, middle - belly * 0.5 * fat - (b + out) * math.sqrt(max(0.02, 1 - (x / (a + out)) ** 2)), z)
        return V(x, middle - 0.12, z)
    return front


def band(f, front, height, wide, tall, material, bones="Root_M", out=0.008, thick=0.006, back=None):
    """A belt or a stripe around the body."""
    f_root = f.bones["Chest_M"].y + 0.008
    ring = []
    for k in range(41):
        a = 2 * math.pi * k / 40
        x = math.sin(a) * wide
        p = front(x, height, out)
        y = p.y if math.cos(a) >= 0 else 2 * f_root - front(x, height, out).y * 1.0 - (0 if back is None else back)
        ring.append(V(x, y, height))
    f.sheet([[p + V(0, 0, -tall / 2) for p in ring], [p + V(0, 0, tall / 2) for p in ring]], material, bones, thickness=thick)


def skirt(f, material, top, bottom, wide, deep, flare=1.5, gap=0.0, folds=11, lining=None, legs=0.75, hem=0.0, fold=0.05, opens=0.0, behind=0.0, fit=None):
    """A coat, robe or apron from the hips down, that goes with the legs. gap is how far it is open in front, in radians, and opens how much more that is at the hem. behind: how much more the back of it goes with the shins. fit: gives the place at the top for each angle, for what must lie close to what is worn above it."""
    root = f.bones["Root_M"]
    middle = f.bones["Chest_M"].y + 0.012

    def follow(point):
        if point.z > root.z:
            up = min(0.3, (point.z - root.z) * 10)
            return [("Root_M", 1 - up), ("Spine1_M", up)]
        waist = min(root.z, top)  # does not go with the legs, or it would come loose from what is worn above it
        fall = max(0.0, min(1.0, (waist - point.z) / max(0.01, waist - bottom)))
        left = max(0.0, min(1.0, 0.5 + point.x / 0.30))
        left = left * left * (3 - 2 * left)
        share, low = min(legs, fall * 1.7), 0.42 * max(0.0, min(1.0, (fall - 0.30) / 0.70)) ** 2 if bottom < f.bones["Knee_L"].z else 0.0
        low += behind * max(0.0, min(1.0, (point.y - middle) / 0.12)) * fall if low else 0.0
        return [("Root_M", 1 - share), ("Hip_L", share * left * (1 - low)), ("Hip_R", share * (1 - left) * (1 - low)), ("Knee_L", share * left * low), ("Knee_R", share * (1 - left) * low)]

    rows = []
    around, down = 80, 11
    for i in range(down):
        t = i / (down - 1)
        row = []
        for k in range(around + 1):
            u = k / around
            open_ = gap + opens * t ** 0.5
            a = open_ + (2 * math.pi - 2 * open_) * u
            size = (1 + (flare - 1) * t) * (1 + fold * t * (1.25 - 2.1 * abs(math.sin(u * math.pi * folds + 0.6 * math.sin(u * 6 * math.pi) + 0.35 * t * math.sin(u * 4 * math.pi))) ** 0.8))
            place = V(math.sin(a) * wide * size, middle - math.cos(a) * deep * size, top + (bottom - top) * t + (hem * abs(math.sin(u * math.pi * folds)) if i == down - 1 else 0))
            if fit:
                close, away = fit(a), min(1.0, t / 0.24)
                away *= away * (3 - 2 * away)
                place.x, place.y = close.x + (place.x - close.x) * away, close.y + (place.y - close.y) * away
            row.append(place)
        rows.append(row)
    part = f.sheet(rows, material, follow, thickness=0.006, subdivide=0, sharp=75)
    x, y, z = np.array([v.co for v in part.data.vertices], np.float32).T
    t = np.clip((top - z) / (top - bottom), 0, 1)
    open_ = gap + opens * t ** 0.5
    u = (np.arctan2(x, middle - y) % (2 * math.pi) - open_) / (2 * math.pi - 2 * open_)
    clothes.paint_folds(part, u * folds + 0.6 / math.pi * np.sin(u * 6 * math.pi) + 0.35 / math.pi * t * np.sin(u * 4 * math.pi) + 0.5, 0.75 * t ** 0.5 * (u > 0.02) * (u < 0.98))
    if lining:
        f.sheet([[p + (V(0, middle, p.z) - p).normalized() * 0.008 for p in row] for row in rows], lining, follow, thickness=0, subdivide=0)
    return follow


def shoe(f, side, upper, sole, laces=None, big=1.0, low=False, cap=None, welt=None):
    """A wide shoe with creases where it bends. low ends below the ankle, cap is what a cap over the toes is made of and welt a stripe around the sole."""
    ankle, toes = f.bones.side("Ankle", side), f.bones.side("Toes", side)
    ahead = V(toes.x - ankle.x, toes.y - ankle.y, 0)
    length = ahead.length
    ahead.normalize()
    turn = Matrix((ahead.cross(V(0, 0, 1)), ahead, V(0, 0, 1))).transposed().to_4x4()
    ground = V(ankle.x, ankle.y, 0)

    place = lambda along, z, aside=0.0: tuple((ahead * along + turn.to_3x3() @ V(aside, 0, 0)) * 1000 + V(0, 0, z * 1000))
    top = ankle.z * 1000
    c = sculpt.Clay((-120, -length * 1000 - 130, -4), (130, 100, top + 60), voxel=2.6)
    b = big * 1000
    if low:  # a slipper, or a shoe that ends below the ankle
        c.path([place(-0.030 * big, 0.050), place(0.012, 0.060)], [0.046 * b, 0.047 * b])
    else:
        c.path([tuple((ankle - ground) * 1000 + V(0, 0, 18)), place(-0.004, 0.075), place(-0.024 * big, 0.050)], [0.050 * b, 0.049 * b, 0.045 * b])
    c.path([place(0.0, 0.062), place(length * 0.45, 0.058), place(length + 0.004, 0.044)], [0.049 * b, 0.045 * b, 0.041 * b], k=12)
    c.path([place(length, 0.040), place(length + 0.052, 0.036)], [0.044 * b, 0.034 * b], k=12)
    c.path([place(length * 0.95, 0.036, 0.012), place(length + 0.046, 0.034, 0.006)], [0.040 * b, 0.030 * b], k=10)
    x, y, z = c.axes[0][:, None, None], c.axes[1][None, :, None], c.axes[2][None, None, :]
    along = x * ahead.x + y * ahead.y
    bend = length * 1000
    if cap:  # a seam behind the toes, and a bulge over them
        c.far -= 1.8 * np.exp(-((along - bend - 48) / 30) ** 2) - 2.0 * np.exp(-((along - bend - 14) / 3.5) ** 2)
    c.far -= clothes._bell(along, bend - 12, 26) * clothes.ridges((along + 6 * np.sin(x / 14)) / 13, 1.9) * np.clip((z - 45) / 25, 0, 1)
    if not low:
        c.far -= 2.2 * np.exp(-((z - top - 6) / 9) ** 2) - 1.6 * np.exp(-((z - top + 9) / 4) ** 2)  # the padded edge around the ankle
        c.far -= clothes._bell(z, 82, 24) * clothes.ridges((z + 0.3 * along) / 15, 1.5)

    c.far = np.maximum(c.far, 11 - z)  # on the sole, and not through it
    weights = f.foot(side)
    f.add(c.mesh(ground, 2600), upper, weights, sharp=100)
    clothes.plate(f, ground + ahead * (length * 0.5 + 0.016), turn, 0.052 * big, length * 0.5 + 0.080 * big, 0.026, sole, weights)
    half = length * 0.5 + 0.080 * big
    for i in range(11):  # the tread, seen when a foot goes up
        t = (i - 5) / 5.6
        wide = 0.094 * big * (1 - abs(t) ** 2.6) ** (1 / 2.6)
        f.box(ground + ahead * (length * 0.5 + 0.016 + half * t) + V(0, 0, 0.0005), (wide, 0.0085, 0.005), welt or sole, weights, bevel=0.0015, turn=turn)
        f.parts.insert(-2, f.parts.pop())  # before the shoe in the list, as the laces count from the end
    if cap:  # of rubber, as the sole
        c.far = np.maximum(c.far - 1.6, bend + 22 - (x * -ahead.y + y * ahead.x) ** 2 * 0.007 - along)
        f.add(c.mesh(ground, 700), cap, weights, sharp=70)
        f.parts.insert(-3, f.parts.pop())  # the laces count from the end
    if welt:
        clothes.plate(f, ground + ahead * (length * 0.5 + 0.016) + V(0, 0, 0.012), turn, 0.0535 * big, length * 0.5 + 0.0815 * big, 0.005, welt, weights)
    if laces:
        surface_ = sculpt.tree(f.parts[-3 if welt else -2])
        across = turn.to_3x3() @ V(1, 0, 0)

        def on(along, aside):
            hit, normal, _, _ = surface_.ray_cast(ground + ahead * along + across * aside + V(0, 0, 0.30), V(0, 0, -1))
            return (hit + normal * 0.003) if hit else ground + ahead * along + across * aside + V(0, 0, 0.09)
        rows = [0.052 + (length - 0.052) * i / 4 for i in range(5)]
        for i, far in enumerate(rows):
            for a, b_ in ((-1, 1), (1, -1)):
                if i < 4:
                    f.tube([on(far + (rows[i + 1] - far) * t, 0.022 * (a + (b_ - a) * t)) + V(0, 0, 0.0022 * math.sin(math.pi * t) * (1 if a > 0 else 0.3)) for t in (0, 0.25, 0.5, 0.75, 1)], [(0.0034, 0.0018)] * 5, laces, weights, sides=6)
        for s in (-1, 1):  # the bow
            start = on(0.046, 0)
            loop = [start, start + across * s * 0.026 + ahead * 0.008 + V(0, 0, 0.012), start + across * s * 0.036 + ahead * 0.020 + V(0, 0, 0.002), start + across * s * 0.016 + ahead * 0.012 + V(0, 0, 0.002), start]
            f.tube(loop, [(0.0032, 0.0018)] * 5, laces, f"Ankle_{side}", sides=6, smooth_path=1)
