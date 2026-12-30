"""A guitar for each boss, in place of the game's own instrument.

They are built lying down: x goes along the neck to the head, y up to the side of the thick string, and z out to the crowd. The
bridge is at 0, the nut at NUT. FIT is where that is on the game's instrument.
"""
import math

import bmesh
from mathutils import Matrix, Vector

import surface
from kit import TO_UNITY

NUT = 0.64
FRONT = 0.024  # the strings are this far above the middle of the body


# Measured in the game: how the axes and the bridge lie in the axes of the instrument that the performer holds. Everything there
# is made for big hands.
SIZE = 1.45
FIT = Matrix.Translation((-0.020, 0, 0.050)) @ Matrix.Diagonal((-SIZE, SIZE, SIZE, 1))

# Next to the character, so that it throws no shadow on them when the materials become pictures.
SHOWN = Matrix(((0, -1, 0, 0.95), (0, 0, -1, -0.35), (1, 0, 0, 0.62), (0, 0, 0, 1)))


def give(f, make, ahead=0.0, **materials):
    """materials: what each part of the guitar is made of, by its name in the figure. The usual parts are here. ahead moves it away from the body."""
    f.bones.add("Guitar", TO_UNITY @ SHOWN @ FIT.inverted())
    f.materials.update({
        "guitar wood": surface.plain("guitar wood", (0.22, 0.095, 0.035), rough=0.35, grain=30, bumps=0.3, stretch=(9, 9, 1)),
        "guitar board": surface.plain("guitar board", (0.045, 0.022, 0.012), rough=0.45, grain=40, bumps=0.3, stretch=(9, 9, 1)),
        "guitar metal": surface.metal("guitar metal", (0.60, 0.60, 0.62), rough=0.22),
        "guitar dark": surface.plain("guitar dark", (0.012, 0.012, 0.014), rough=0.35, grain=60, bumps=0.1),
        "guitar marks": surface.plain("guitar marks", (0.75, 0.73, 0.66), rough=0.2, grain=30, bumps=0.0),
    })
    usual = {part: f"guitar {part}" for part in ("wood", "board", "metal", "dark", "marks")}
    make(Guitar(f, SHOWN @ Matrix.Translation((0, 0, ahead))), **{**usual, **materials})


class Guitar:
    def __init__(self, f, place):
        self.f, self.place = f, place
        self.turn = place.to_3x3().normalized().to_4x4()

    def at(self, x, y, z=0.0):
        return self.place @ Vector((x, y, z))

    def slab(self, outline, deep, material, z=0.0, bevel=0.006, holes=()):
        """A flat piece with this outline, which goes round once."""
        bm = bmesh.new()
        low = [bm.verts.new(Vector((x, y, z - deep / 2))) for x, y in outline]
        high = [bm.verts.new(Vector((x, y, z + deep / 2))) for x, y in outline]
        bm.faces.new(low[::-1])
        bm.faces.new(high)
        for i in range(len(outline)):
            k = (i + 1) % len(outline)
            bm.faces.new((low[i], low[k], high[k], high[i]))
        bmesh.ops.triangulate(bm, faces=[face for face in bm.faces if len(face.verts) > 4])
        bm.transform(self.place)
        return self.f.add(bm, material, "Guitar", bevel=bevel, segments=3)

    def box(self, x, y, z, size, material, bevel=0.002, turn=0.0):
        self.f.box(self.at(x, y, z), size, material, "Guitar", bevel=bevel, turn=self.turn @ Matrix.Rotation(turn, 4, "Z"))

    def line(self, outline, z, radius, material, closed=True):
        """A thin line that lies on the body, along these places."""
        points = [self.at(x, y, z) for x, y in outline]
        self.f.tube(points + points[:1] if closed else points, [radius] * (len(points) + closed), material, "Guitar", sides=5, closed=False)

    def rod(self, a, b, radius, material, sides=8):
        self.f.rod(self.at(*a), self.at(*b), radius, material, "Guitar", sides=sides, bevel=0)

    def round(self, x, y, z, radius, high, material, sides=20):
        self.f.lathe(self.at(x, y, z), self.turn.to_3x3() @ Vector((0, 0, 1)), [(0, radius), (high * 0.8, radius * 0.94), (high, radius * 0.78), (high, 0)], material, "Guitar", sides=sides)

    def neck(self, wood, board, metal, start=0.13, wide=(0.027, 0.021), marks=None):
        a, b = wide
        self.slab([(start - 0.02, -a), (NUT, -b), (NUT, b), (start - 0.02, a)], 0.026, wood, z=0.002, bevel=0.008)
        self.slab([(start, -a), (NUT, -b), (NUT, b), (start, a)], 0.007, board, z=FRONT - 0.010, bevel=0.0015)
        for i in range(1, 20):
            x = NUT * 2 ** (-i / 12)
            if x < start + 0.005:
                break
            w = b + (a - b) * (NUT - x) / (NUT - start)
            self.box(x, 0, FRONT - 0.0058, (0.0024, w * 1.96, 0.0024), metal, bevel=0)
            if marks and i in (3, 5, 7, 9, 12, 15):
                self.round(x + 0.014, 0, FRONT - 0.0068, 0.0052, 0.0012, marks, sides=12)
        self.box(NUT + 0.002, 0, FRONT - 0.006, (0.005, b * 2, 0.009), marks or metal, bevel=0.001)

    def head(self, outline, material, metal):
        """The outline starts at the nut, at 0."""
        self.slab([(NUT + x, y) for x, y in outline], 0.017, material, z=0.000, bevel=0.004)
        for side in (-1, 1):
            for i in range(3):
                x = NUT + 0.030 + 0.030 * i
                y = side * (0.024 + 0.003 * i)
                self.round(x, y, 0.008, 0.0042, 0.012, metal, sides=10)
                self.f.ball(self.at(x, y + side * 0.024, 0.0), (0.0065, 0.0065, 0.0065), metal, "Guitar", detail=(10, 6))
                self.rod((x, y, 0), (x, y + side * 0.022, 0), 0.0024, metal)

    def strings(self, metal, bridge_wide=0.024, nut_wide=0.0165):
        for i in range(6):
            t = i / 5 * 2 - 1
            side = 1 if t > 0 else -1
            k = i if i < 3 else 5 - i
            end = (NUT + 0.030 + 0.030 * (2 - k), side * (0.024 + 0.003 * (2 - k)), 0.017)
            for a, b in (((0, t * bridge_wide, FRONT + 0.002), (NUT, t * nut_wide, FRONT)), ((NUT, t * nut_wide, FRONT), end)):
                self.f.rod(self.at(*a), self.at(*b), 0.0011, metal, "Guitar", sides=5, bevel=0)
        self.box(-0.004, 0, FRONT - 0.010, (0.022, bridge_wide * 2 + 0.018, 0.018), metal, bevel=0.003)

    def pickups(self, dark, metal, places=(0.045, 0.105)):
        for x in places:
            self.box(x, 0, FRONT - 0.0085, (0.030, 0.066, 0.014), dark, bevel=0.003)
            for i in range(6):
                self.round(x, (i / 5 * 2 - 1) * 0.024, FRONT - 0.0020, 0.0030, 0.0014, metal, sides=8)

    def knobs(self, places, material, front):
        for x, y in places:
            self.round(x, y, front, 0.0105, 0.012, material, sides=16)


def smaller(points, by):
    """The outline, this much further in everywhere."""
    out = []
    for i, (x, y) in enumerate(points):
        a, b = Vector(points[i - 1]), Vector(points[(i + 1) % len(points)])
        way = (b - a).normalized()
        out.append((x - way.y * by, y + way.x * by))
    return out


def smooth(points, rounds=2):
    """Cuts the corners off an outline."""
    for _ in range(rounds):
        out = []
        for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
            out += [(ax * 0.75 + bx * 0.25, ay * 0.75 + by * 0.25), (ax * 0.25 + bx * 0.75, ay * 0.25 + by * 0.75)]
        points = out
    return points


HEAD = [(0, -0.021), (0.020, -0.031), (0.105, -0.040), (0.125, -0.020), (0.118, 0), (0.125, 0.020), (0.105, 0.040), (0.020, 0.031), (0, 0.021)]
POINTED = [(0, -0.021), (0.018, -0.032), (0.090, -0.036), (0.165, -0.052), (0.120, -0.004), (0.105, 0.036), (0.018, 0.032), (0, 0.021)]


def coffin(g, body, trim, wood, board, metal, dark, marks, handles=None):
    shape = [(-0.150, -0.062), (0.060, -0.118), (0.190, -0.058), (0.190, 0.058), (0.060, 0.118), (-0.150, 0.062)]
    scaled = lambda by, more=0.0: [(0.012 + (x - 0.012) * by + math.copysign(more, x - 0.012), y * by + math.copysign(more, y)) for x, y in shape]
    g.slab(scaled(1.0, 0.007), 0.026, trim, bevel=0.004)  # padded inside, as such a box is
    g.slab(shape, 0.040, body, bevel=0.005)
    g.slab(scaled(0.80), 0.0035, body, z=0.0212, bevel=0.0012)  # the panel of the lid, with a line of metal around it
    g.line(scaled(0.83), 0.0205, 0.0017, metal)
    g.line(scaled(1.0, 0.0005), 0.0125, 0.0022, metal)
    g.neck(wood, board, metal, start=0.150, marks=marks)
    g.head(POINTED, body, metal)
    g.line([(NUT + x * 0.90 + 0.004, y * 0.84) for x, y in POINTED[1:-1]], 0.0088, 0.0012, metal)
    g.pickups(dark, metal)
    g.knobs(((-0.060, -0.062), (-0.015, -0.076)), metal, 0.022)
    for x, y in shape:  # screws in the lid
        g.round(0.012 + (x - 0.012) * 0.91, y * 0.90, 0.0190, 0.0058, 0.0040, metal, sides=8)
    for s in (-1, 1):  # and handles, for whoever has to carry it
        (ax, ay), (bx, by) = (-0.150, s * 0.062), (0.060, s * 0.118)
        along = Vector((bx - ax, by - ay)).normalized()
        out = Vector((-along.y, along.x)) * s
        place = lambda t, far: (ax + (bx - ax) * t + out.x * far, ay + (by - ay) * t + out.y * far)
        for t in (0.27, 0.75):  # a plate on the body, and a block that holds the bar
            g.box(*place(t, 0.0075), 0.0, (0.034, 0.004, 0.020), handles or metal, bevel=0, turn=math.atan2(along.y, along.x))
            g.box(*place(t, 0.0110), 0.0, (0.016, 0.014, 0.015), handles or metal, bevel=0.0022, turn=math.atan2(along.y, along.x))
        g.rod((*place(0.25, 0.0145), 0.0), (*place(0.77, 0.0145), 0.0), 0.0056, handles or metal, sides=8)
    g.strings(metal)


def machine(g, body, panel, wood, board, metal, dark, marks, light, edge):
    """A box, made by somebody who had no saw for curves: a plate of enamel, two strips to slide the hand along, eight lamps and a dial."""
    def case(outline, rows, material):
        """The outline at each height, this much further in."""
        rings = [[g.at(x, y, z) for x, y in smaller(outline, by)] for z, by in rows]
        bm = bmesh.new()
        rows = [[bm.verts.new(p) for p in ring] for ring in rings]
        for a, b in zip(rows, rows[1:]):
            for i in range(len(a)):
                bm.faces.new((a[i], a[i - 1], b[i - 1], b[i]))
        ends = [bm.faces.new(rows[0]), bm.faces.new(rows[-1])]
        bmesh.ops.triangulate(bm, faces=ends, ngon_method="EAR_CLIP")
        g.f.add(bm, material, "Guitar")

    def cut(points, by=0.011):
        """Round corners, and straight sides between them."""
        out = []
        for i, p in enumerate(points):
            p, a, b = Vector(p), Vector(points[i - 1]), Vector(points[(i + 1) % len(points)])
            a, b = p + (a - p).normalized() * by, p + (b - p).normalized() * by
            out += [tuple(a.lerp(p, t).lerp(p.lerp(b, t), t)) for t in (0, 0.33, 0.67, 1)]
        return out

    def screw(x, y, z, turn, r=0.0042):
        g.round(x, y, z, r, 0.0024, metal, sides=10)
        g.box(x, y, z + 0.0024, (r * 1.3, 0.0011, 0.0006), dark, bevel=0, turn=turn)

    shape = cut([(-0.150, -0.120), (0.120, -0.120), (0.120, -0.062), (0.190, -0.062), (0.190, 0.062), (0.120, 0.062), (0.120, 0.120), (-0.150, 0.120)])
    case(shape, [(-0.0225, 0.0026), (-0.0200, 0), (-0.0020, 0), (-0.0010, 0.0022), (0.0010, 0.0022), (0.0020, 0), (0.0200, 0), (0.0225, 0.0026)], body)
    case(cut([(-0.136, -0.106), (0.106, -0.106), (0.106, 0.106), (-0.136, 0.106)], 0.007), [(0.0200, 0), (0.0245, 0), (0.0255, 0.0011)], panel)
    top = 0.0255
    for i, (x, y) in enumerate([(x, y) for x in (-0.128, -0.015, 0.098) for y in (-0.098, 0.098)] + [(0.176, -0.050), (0.176, 0.050)]):
        screw(x, y, top if x < 0.15 else 0.0220, i * 1.3)
    for sx, sy in ((-1, -1), (-1, 1), (1, -1), (1, 1)):  # metal on the corners, as on the box that he came from
        x, y = (0.110 if sx > 0 else -0.140), sy * 0.110
        case(cut([(x - 0.0125, y - 0.0125), (x + 0.0125, y - 0.0125), (x + 0.0125, y + 0.0125), (x - 0.0125, y + 0.0125)], 0.008), [(-0.0245, 0.003), (-0.0225, 0), (0.0225, 0), (0.0245, 0.003)], metal)
    for x, y, wide, high in ((-0.075, 0.0, 0.110, 0.150), (0.055, 0.0, 0.070, 0.090)):  # behind: the doors to the wires
        g.box(x, y, -0.0232, (wide, high, 0.0036), edge, bevel=0.001)
        for sx in (-1, 1):
            for sy in (-1, 1):
                g.f.lathe(g.at(x + sx * (wide / 2 - 0.008), y + sy * (high / 2 - 0.008), -0.0248), g.turn.to_3x3() @ Vector((0, 0, -1)), [(0, 0.0042), (0.0020, 0.0036), (0.0026, 0)], metal, "Guitar", sides=7)
    g.neck(wood, board, metal, start=0.128, marks=marks)
    g.head(HEAD, body, metal)
    for x in (0.034, 0.096):  # pickups in frames
        g.box(x, 0, top + 0.0006, (0.046, 0.086, 0.0030), edge, bevel=0.001)
        g.box(x, 0, top + 0.0010, (0.033, 0.070, 0.0062) if x > 0.05 else (0.033, 0.070, 0.0072), metal, bevel=0.0018)
        for i in range(6):
            g.round(x, (i / 5 * 2 - 1) * 0.0235, top + (0.0038 if x > 0.05 else 0.0044), 0.0032, 0.0012, dark, sides=8)
        for y in (-0.039, 0.039):
            screw(x, y, top + 0.0018, y * 40, 0.0028)
    g.box(-0.006, 0, top + 0.002, (0.034, 0.076, 0.0060), edge, bevel=0.0015)  # the bridge, and its saddles
    for i in range(6):
        g.box(-0.002, (i / 5 * 2 - 1) * 0.024, top + 0.0055, (0.014, 0.0072, 0.0050), metal, bevel=0.001)
    for i in range(5):  # knobs with skirts
        x, y = -0.112 + 0.040 * i, -0.080
        g.round(x, y, top, 0.0135, 0.0035, metal, sides=20)
        g.round(x, y, top + 0.0032, 0.0105, 0.0120, dark, sides=16)
        g.box(x + 0.0050 * math.cos(i * 1.9), y + 0.0050 * math.sin(i * 1.9), top + 0.0153, (0.0085, 0.0018, 0.0008), marks, bevel=0, turn=i * 1.9)
    g.box(-0.021, 0.081, top + 0.0005, (0.214, 0.022, 0.0030), edge, bevel=0.001)
    for i in range(8):
        g.round(-0.112 + 0.026 * i, 0.081, top + 0.0016, 0.0078, 0.0030, metal, sides=14)
        g.round(-0.112 + 0.026 * i, 0.081, top + 0.0040, 0.0058, 0.0042, light, sides=8)
    for y in (-0.054, 0.056):  # strips
        g.rod((-0.122, y, top + 0.004), (0.004, y, top + 0.004), 0.0026, metal)
        for x in (-0.122, 0.004):
            g.box(x, y, top + 0.002, (0.008, 0.011, 0.0080), edge, bevel=0.001)
        g.box(-0.060 if y < 0 else -0.030, y, top + 0.0055, (0.014, 0.013, 0.0090), dark, bevel=0.0015)
    g.box(-0.078, 0.000, top + 0.0010, (0.062, 0.066, 0.0044), edge, bevel=0.0015)  # a dial, with its needle in the red
    g.box(-0.080, 0.000, top + 0.0024, (0.046, 0.054, 0.0030), marks, bevel=0.0005)
    for i in range(9):
        a = -0.95 + 1.9 * i / 8
        g.box(-0.100 + 0.034 * math.cos(a), 0.034 * math.sin(a) * 0.8, top + 0.0040, (0.0060, 0.0016, 0.0006), dark if i < 6 else light, bevel=0, turn=a)
    g.box(-0.100 + 0.015 * math.cos(0.7), 0.015 * math.sin(0.7), top + 0.0044, (0.032, 0.0014, 0.0008), dark, bevel=0, turn=0.7)
    g.f.lathe(g.at(-0.060, -0.119, 0.0), g.turn.to_3x3() @ Vector((0, -1, 0)), [(0, 0.015), (0.003, 0.015), (0.003, 0.0095), (0.011, 0.0095), (0.012, 0.0080), (0.012, 0.0045), (0.004, 0.0042), (0.004, 0)], metal, "Guitar", sides=12)
    g.strings(metal)


def acoustic(g, body, side, wood, board, metal, dark, marks):
    shape = smooth([(-0.190, -0.075), (-0.150, -0.165), (-0.030, -0.160), (0.045, -0.105), (0.130, -0.130), (0.195, -0.070), (0.195, 0.070), (0.130, 0.130), (0.045, 0.105), (-0.030, 0.160), (-0.150, 0.165), (-0.190, 0.075)], 2)
    g.slab(shape, 0.062, side, z=-0.014, bevel=0.003)
    g.slab([(x * 1.015, y * 1.015) for x, y in shape], 0.006, body, z=0.016, bevel=0.002)
    g.round(0.095, 0, 0.017, 0.052, 0.0022, side, sides=36)
    g.round(0.095, 0, 0.0185, 0.044, 0.0015, dark, sides=36)
    circle = lambda r: [(0.095 + r * math.cos(a), r * math.sin(a)) for a in [2 * math.pi * k / 36 for k in range(36)]]
    g.line(circle(0.0535), 0.0192, 0.0014, marks)
    g.line(circle(0.0595), 0.0192, 0.0009, dark)
    edge = [(x * 1.015, y * 1.015) for x, y in shape]
    g.line(edge, 0.0180, 0.0028, marks)
    g.line(smaller(edge, 0.0075), 0.0190, 0.0009, marks)
    guard = smooth([(0.118, -0.058), (0.080, -0.064), (0.040, -0.052), (0.022, -0.030), (-0.018, -0.040), (-0.040, -0.082), (-0.010, -0.118), (0.045, -0.092), (0.100, -0.096)], 2)
    g.slab(guard, 0.0022, side, z=0.0198, bevel=0.0006)  # so that the pick does not scratch it
    g.line(guard, 0.0206, 0.0009, marks)
    for i in range(6):  # the pins that hold the strings
        g.f.ball(g.at(-0.0135, (i / 5 * 2 - 1) * 0.025, 0.0275), 0.0026, marks, "Guitar", detail=(7, 5))
    for s in (-1, 1):  # the ends of the bridge are curls
        g.round(-0.006, s * 0.056, 0.0185, 0.0125, 0.0060, wood, sides=16)
        g.round(-0.006, s * 0.056, 0.0245, 0.0040, 0.0014, marks, sides=10)
    g.neck(wood, board, metal, start=0.150, marks=marks)
    g.head(HEAD, wood, metal)
    g.box(-0.006, 0, 0.022, (0.026, 0.110, 0.008), wood, bevel=0.003)
    g.strings(metal)


def board_(g, body, under, wheels, wood, board, metal, dark, marks, sticker):
    shape = smooth([(-0.300, -0.040), (-0.290, -0.082), (-0.220, -0.092), (0.150, -0.092), (0.215, -0.082), (0.225, -0.030), (0.225, 0.030), (0.215, 0.082), (0.150, 0.092), (-0.220, 0.092), (-0.290, 0.082), (-0.300, 0.040)], 2)
    g.slab(shape, 0.022, under, z=0.000, bevel=0.004)
    g.slab([(x * 0.985 - 0.001, y * 0.96) for x, y in shape], 0.004, body, z=0.012, bevel=0.001)
    for x in (-0.205, 0.140):
        g.rod((x, -0.082, -0.030), (x, 0.082, -0.030), 0.0060, metal)
        g.box(x, 0, -0.020, (0.040, 0.044, 0.026), metal, bevel=0.004)
        for y in (-0.074, 0.074):
            g.f.lathe(g.at(x, y - 0.013, -0.030), g.turn.to_3x3() @ Vector((0, 1, 0)), [(0, 0.015), (0.003, 0.022), (0.023, 0.022), (0.026, 0.015)], wheels, "Guitar", sides=20)
    for x in (-0.205, 0.140):  # the bolts of the wheels come through it
        for a, b in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
            g.round(x + a * 0.016, b * 0.048, 0.0138, 0.0042, 0.0022, metal, sides=8)
    bolt = [(-0.262, 0.030), (-0.180, 0.052), (-0.196, 0.020), (-0.128, 0.034), (-0.232, -0.040), (-0.208, -0.004), (-0.262, -0.014)]
    g.slab(smaller(bolt, 0.0050)[::-1], 0.0016, marks, z=0.0142, bevel=0)  # stickers
    g.slab(bolt[::-1], 0.0022, sticker, z=0.0146, bevel=0.0004)
    for x, y, r, one, two in ((-0.020, 0.064, 0.0180, marks, dark), (0.180, -0.056, 0.0150, sticker, marks)):
        g.round(x, y, 0.0136, r, 0.0016, one, sides=20)
        g.round(x, y, 0.0152, r * 0.72, 0.0010, two, sides=20)
        g.box(x, y, 0.0164, (r * 1.0, r * 0.26, 0.0012), one, bevel=0, turn=0.6)
        g.box(x, y, 0.0164, (r * 1.0, r * 0.26, 0.0012), one, bevel=0, turn=-0.97)
    g.neck(wood, board, metal, start=0.150, marks=marks)
    g.head(HEAD, under, metal)
    g.pickups(dark, metal)
    g.knobs(((-0.060, -0.060), (-0.100, -0.060)), wheels, 0.013)
    g.strings(metal)


def muffs(g, shell, soft, wood, board, metal, dark, marks, screen):
    """A pair of ear defenders, one on each side of the strings. They are loud now. At the end is what they were for: a decibel meter."""
    out = g.turn.to_3x3() @ Vector((0, 0, 1))
    cup = 0.090
    g.slab(smooth([(-0.185, -0.036), (-0.165, -0.052), (0.150, -0.050), (0.190, -0.036), (0.190, 0.036), (0.150, 0.050), (-0.165, 0.052), (-0.185, 0.036)], 1), 0.040, soft, bevel=0.007)
    for s in (-1, 1):
        at = g.at(-0.012, s * 0.128, 0)
        g.f.lathe(at, out, [(-0.024, 0), (-0.024, cup * 0.60), (-0.022, cup * 0.92), (-0.017, cup * 1.03), (-0.009, cup * 1.03), (-0.004, cup * 0.95)], soft, "Guitar", sides=44)  # what lies on the ear
        g.f.lathe(at, out, [(-0.006, cup * 0.93), (-0.004, cup), (0.006, cup), (0.012, cup * 0.965), (0.0155, cup * 0.88), (0.0160, cup * 0.82), (0.0140, cup * 0.78), (0.0165, cup * 0.74), (0.0215, cup * 0.60), (0.0240, cup * 0.44), (0.0245, cup * 0.33), (0.0245, 0)], shell, "Guitar", sides=44)
        g.f.lathe(at, out, [(0.0235, cup * 0.31), (0.0290, cup * 0.30), (0.0305, cup * 0.26), (0.0305, 0)], soft, "Guitar", sides=28)
    for k in range(12):  # the lower one is the volume knob. He only knows one direction
        a = 2 * math.pi * k / 12
        g.box(-0.012 + 0.0275 * math.cos(a), -0.128 + 0.0275 * math.sin(a), 0.027, (0.004, 0.005, 0.006), soft, bevel=0, turn=a)
    g.box(-0.012 + 0.015 * math.cos(2.2), -0.128 + 0.015 * math.sin(2.2), 0.0308, (0.017, 0.0032, 0.0012), marks, bevel=0, turn=2.2)
    # The band goes around the end.
    around = [math.pi / 2 + math.pi * k / 28 for k in range(29)]
    side = lambda r: [g.at(-0.060 + (0.205 + r) * math.cos(a), (0.172 + r) * math.sin(a), -0.002) for a in around]
    up = g.turn.to_3x3() @ Vector((0, 0, 1))
    g.f.tube(side(0), [(0.0085, 0.019)] * 29, soft, "Guitar", sides=12, up=up)
    g.f.tube(side(0.0072), [(0.0050, 0.013)] * 29, shell, "Guitar", sides=10, up=up)
    for s in (-1, 1):
        g.box(-0.056, s * 0.172, -0.002, (0.034, 0.024, 0.042), shell, bevel=0.004)
    g.box(-0.118, 0, 0.0215, (0.086, 0.074, 0.0070), shell, bevel=0.003)
    g.box(-0.118, 0, 0.0240, (0.070, 0.050, 0.0050), dark, bevel=0.0015)
    g.f.text("120", g.at(-0.118, 0, 0.0268), 0.034, screen, "Guitar", g.turn, depth=0.0012)
    g.neck(wood, board, metal, start=0.150, marks=marks)
    g.head(HEAD, shell, metal)
    g.pickups(dark, metal)
    g.strings(metal)


def shovel(g, blade, wood, board, metal, dark, marks, sign=None):
    shape = smooth([(0.150, -0.030), (0.118, -0.098), (0.045, -0.120), (-0.100, -0.112), (-0.180, -0.060), (-0.225, 0.0), (-0.180, 0.060), (-0.100, 0.112), (0.050, 0.128), (0.130, 0.118), (0.150, 0.030)], 1)
    g.slab(shape, 0.016, blade, z=0.010, bevel=0.005)  # in front of his legs, also when he kneels
    g.slab([(0.20, -0.034), (0.060, -0.026), (-0.080, -0.004), (-0.080, 0.004), (0.060, 0.026), (0.20, 0.034)], 0.034, blade, z=0.006, bevel=0.008)
    g.neck(wood, board, metal, start=0.150, marks=marks)
    g.line(smaller(shape, -0.012), 0.0180, 0.0030, blade)  # the edge was pressed in the factory
    for x, y in ((0.105, -0.082), (0.105, 0.098), (-0.010, 0.106), (-0.130, 0.072), (-0.190, 0.0), (0.020, -0.100)):
        g.round(x, y, 0.0178, 0.0058, 0.0032, metal, sides=10)
    g.slab([(-0.165, 0.022), (-0.165, 0.052), (-0.075, 0.070), (-0.075, 0.040)][::-1], 0.0030, dark, z=0.0190, bevel=0.0006)  # whose it is
    for i in range(4):
        g.slab([(-0.158 + 0.021 * i, 0.027 + 0.0042 * i), (-0.147 + 0.021 * i, 0.0292 + 0.0042 * i), (-0.139 + 0.021 * i, 0.053 + 0.0042 * i), (-0.150 + 0.021 * i, 0.0508 + 0.0042 * i)], 0.0016, sign or marks, z=0.0206, bevel=0)
    for (a, b), (c, d) in (((-0.140, -0.050), (-0.075, -0.086)), ((-0.150, -0.036), (-0.112, -0.058)), ((0.060, -0.060), (0.098, -0.044)), ((0.040, 0.074), (0.086, 0.066)), ((0.052, 0.082), (0.078, 0.078))):
        g.line([(a, b), ((a + c) / 2, (b + d) / 2 + 0.002), (c, d)], 0.0177, 0.0012, dark, closed=False)  # stones were there before him
    for y in (-1, 1):  # a grip in place of a head
        g.rod((NUT + 0.004, y * 0.012, 0), (NUT + 0.095, y * 0.056, 0), 0.0100, metal, sides=12)
    g.rod((NUT + 0.100, -0.064, 0), (NUT + 0.100, 0.064, 0), 0.0135, wood, sides=14)
    g.pickups(dark, metal)
    g.knobs(((-0.050, -0.072), (-0.090, -0.062)), dark, 0.021)
    g.strings(metal)


def harp(g, body, inlay, wood, board, metal, dark, marks):
    whole = []
    for side in (-1, 1):  # short, and the lower one bends to the front, or it would go through his skirt when he kicks
        out = 1.0 if side < 0 else 0.0
        whole = whole[::-1] + [g.at(x, side * y, z * out) for x, y, z in ((-0.150, 0.0, 0.0), (-0.142, 0.078, 0.002), (-0.070, 0.116, 0.014), (-0.012, 0.110, 0.028), (0.018, 0.124, 0.038), (0.024, 0.146, 0.044), (0.004, 0.158, 0.046), (-0.016, 0.146, 0.044))][0 if side < 0 else 1:]
        for i in range(3):  # the strings that he does not play
            g.rod((-0.138 + 0.022 * i, side * (0.072 + 0.012 * i), 0.004 * i * out), (-0.012 + 0.012 * i, side * (0.108 + 0.007 * i), (0.028 + 0.004 * i) * out), 0.0012, metal, sides=5)
    thick = [0.023, 0.021, 0.018, 0.016, 0.014, 0.012, 0.005]
    g.f.tube(whole, thick[::-1] + [0.024] + thick, body, "Guitar", sides=16, smooth_path=2)
    g.slab(smooth([(-0.165, -0.040), (-0.120, -0.070), (0.150, -0.046), (0.190, -0.036), (0.190, 0.036), (0.150, 0.046), (-0.120, 0.070), (-0.165, 0.040)], 2), 0.038, inlay, bevel=0.007)
    for y in (-1, 1):  # two lines of gold, and the holes of a violin
        g.line([(-0.150, y * 0.040), (-0.118, y * 0.058), (0.0, y * 0.0495), (0.148, y * 0.0385)], 0.0190, 0.0013, body, closed=False)
        g.f.tube([g.at(x, y * b, 0.0192) for x, b in ((-0.104, 0.030), (-0.108, 0.038), (-0.098, 0.043), (-0.080, 0.038), (-0.052, 0.036), (-0.038, 0.030), (-0.030, 0.034), (-0.036, 0.041))], [0.0034, 0.0026, 0.0022, 0.0030, 0.0030, 0.0022, 0.0026, 0.0034], dark, "Guitar", sides=6, smooth_path=2)
    g.neck(wood, board, metal, start=0.150, marks=marks)
    g.head(HEAD, inlay, metal)
    g.pickups(dark, metal)
    g.strings(metal)


def star(g, body, trim, wood, board, metal, dark, marks, stones):
    points = lambda r, inner: [(math.cos(a) * (r if k % 2 == 0 else r * inner) - 0.020, math.sin(a) * (r if k % 2 == 0 else r * inner)) for k, a in enumerate([math.pi + 2 * math.pi * k / 10 for k in range(10)])]
    g.slab(points(0.232, 0.50), 0.026, trim, bevel=0.005)
    g.slab(points(0.206, 0.50), 0.040, body, bevel=0.007)
    g.line(points(0.176, 0.50), 0.0202, 0.0016, trim)
    tips = [Vector(p) for p in points(0.192, 0.50)]
    for a, b in zip(tips, tips[1:] + tips[:1]):  # a stone, and one more, and one more
        for t in (0.2, 0.4, 0.6, 0.8):
            p = a.lerp(b, t)
            if p.x < 0.10 or abs(p.y) > 0.034:
                g.f.ball(g.at(p.x, p.y, 0.0200), 0.0036, stones, "Guitar", detail=(6, 4))
    g.slab([(0.078, -0.040), (0.010, -0.044), (-0.078, -0.036), (-0.108, -0.058), (-0.062, -0.098), (0.020, -0.066)], 0.0030, trim, z=0.0212, bevel=0.0008)
    g.neck(wood, board, metal, start=0.120, marks=marks)
    g.head(HEAD, body, metal)
    g.pickups(dark, metal)
    for k in range(0, 10, 2):
        a = math.pi + 2 * math.pi * k / 10
        if k != 4 and k != 6:
            g.f.ball(g.at(math.cos(a) * 0.165 - 0.020, math.sin(a) * 0.165, 0.021), 0.0110, stones, "Guitar", detail=(8, 6))
    g.knobs(((-0.090, -0.058), (-0.060, -0.080)), metal, 0.020)
    g.strings(metal)


def dish(g, body, light, wood, board, metal, dark, marks, alarm):
    outer = [(math.cos(a) * 0.205 - 0.045, math.sin(a) * 0.205) for a in [0.62 + (2 * math.pi - 1.24) * k / 30 for k in range(31)]]
    inner = [(math.cos(a) * 0.128 - 0.022, math.sin(a) * 0.128) for a in [2 * math.pi - 0.80 - (2 * math.pi - 1.60) * k / 30 for k in range(31)]]
    g.slab(outer + inner, 0.032, body, bevel=0.007)
    g.slab([(0.200, -0.036), (0.120, -0.046), (-0.240, -0.036), (-0.240, 0.036), (0.120, 0.046), (0.200, 0.036)], 0.040, body, bevel=0.007)
    rim = [g.at(math.cos(a) * 0.2055 - 0.045, math.sin(a) * 0.2055, 0) for a in [0.66 + (2 * math.pi - 1.32) * k / 48 for k in range(49)]]
    g.f.tube(rim, [(0.0040, 0.0090)] * 49, metal, "Guitar", sides=8, up=g.turn.to_3x3() @ Vector((0, 0, 1)))
    for k in range(12):  # it is made of plates, with a seam and a bolt between them
        a = 0.86 + (2 * math.pi - 1.72) * k / 11
        x, y = math.cos(a), math.sin(a)
        g.f.tube([g.at(x * r - 0.045 + 0.013 * (0.205 - r) / 0.077, y * r, 0.0165) for r in (0.137, 0.160, 0.199)], [0.0024] * 3, body, "Guitar", sides=6)
        for r in (0.194, 0.142):
            g.round(math.cos(a + 0.075) * r - 0.045 + 0.013 * (0.205 - r) / 0.077, math.sin(a + 0.075) * r, 0.0155, 0.0042, 0.0028, metal, sides=8)
    for y in (-1, 1):  # what sends is screwed on
        g.slab([(-0.228, y * 0.012), (-0.228, y * 0.030), (-0.060, y * 0.034), (-0.060, y * 0.026), (-0.150, y * 0.012)][::y], 0.0040, dark, z=0.0212, bevel=0.001)
        for x in (-0.220, -0.070):
            g.round(x, y * 0.0265, 0.0225, 0.0036, 0.0024, metal, sides=8)
        g.rod((-0.236, y * 0.0365, 0.0185), (0.118, y * 0.0465, 0.0185), 0.0020, metal, sides=6)
    for k in range(6):  # how loud it is
        g.box(-0.205 + 0.021 * k, 0, 0.0208, (0.012, 0.016, 0.0030), alarm if k == 5 else light, bevel=0.0008)
    for r in (0.150, 0.180):
        way = [g.at(math.cos(a) * r - 0.036, math.sin(a) * r, 0.017) for a in [0.72 + (2 * math.pi - 1.44) * k / 40 for k in range(41)]]
        g.f.tube(way, [0.0026] * 41, light, "Guitar", sides=6)
    g.neck(wood, board, metal, start=0.150, marks=marks)
    for i in (-1, 0, 1):  # it sends, too
        g.rod((NUT, i * 0.012, 0), (NUT + 0.135 + (0.05 if i == 0 else 0), i * 0.050, 0), 0.0050, metal)
        g.f.ball(g.at(NUT + 0.137 + (0.05 if i == 0 else 0), i * 0.0505, 0), 0.0085, alarm if i == 0 else light, "Guitar", detail=(12, 8))
    g.slab([(NUT, -0.021), (NUT + 0.095, -0.034), (NUT + 0.108, 0), (NUT + 0.095, 0.034), (NUT, 0.021)], 0.015, body, bevel=0.003)
    g.pickups(dark, light)
    g.strings(light)
