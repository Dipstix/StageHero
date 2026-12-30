"""Turns the paintings into the files that the mod shows. See README.md in this folder.

uv run --with numpy,pillow,scipy,numba python tools/pictures/pack.py <folder with the paintings> <folder for the files> [names]

The mod moves two layers over each other: in front what is near, cut out softly, and behind it the painting without that.
"""
import io
import sys
from pathlib import Path

import numpy as np
from numba import njit
from PIL import Image
from scipy.ndimage import binary_dilation, distance_transform_edt, gaussian_filter

SIZE = (2560, 1440)
DEPTH = (640, 360)
MASK = (640, 360)
MOST = 530_000  # bytes for the colours of one painting
SLOPE = 0.0042  # how fast the depth of a layer may change, for each pixel of SIZE. The camera would fold it if this were more than one pixel of movement for each
JUMP = 0.02  # less than this between two things is no edge
INK = 8  # how far the outline of a near thing reaches over its edge, in pixels
STROKES = 22  # and the strokes of the brush that go on from it
BLOB = 60  # how far the depth of the signal reaches around its bars


def find(folder, name, kind):
    for ending in ("png", "jpg", "tif", "tiff"):
        file = folder / f"{name}.{kind}.{ending}"
        if file.exists():
            return Image.open(file)
    return None


def jpg(picture, quality):
    file = io.BytesIO()
    picture.save(file, "JPEG", quality=quality, subsampling=0 if quality > 90 else 2, optimize=True, progressive=False)
    return file.getvalue()


def png(values):
    file = io.BytesIO()
    Image.fromarray((np.clip(values, 0, 1) * 255 + 0.5).astype(np.uint8)).save(file, "PNG", optimize=True)
    return file.getvalue()


def shrink(values, size):
    return np.asarray(Image.fromarray(values.astype(np.float32)).resize(size, Image.BOX))


def step(low, high, values):
    part = np.clip((values - low) / (high - low), 0, 1)
    return part * part * (3 - 2 * part)


def pack_color(picture):
    for quality in range(93, 69, -1):
        file = jpg(picture, quality)
        if len(file) <= MOST:
            break
    return file, quality


def read_depth(picture, ends=None):
    """From 0, far, to 1, near."""
    depth = np.asarray(picture)
    depth = depth[..., 0] if depth.ndim == 3 else depth
    depth = depth.astype(np.float32) / (65535 if depth.dtype == np.uint16 or depth.max() > 255 else 255)
    low, high = ends or (np.percentile(depth, 0.5), np.percentile(depth, 99.5))
    depth = np.clip((depth - low) / max(high - low, 1e-3), 0, 1)
    return (depth if picture.size == SIZE else np.asarray(Image.fromarray(depth).resize(SIZE, Image.NEAREST))).copy(), (low, high)


@njit(cache=True)
def reach_out(depth, slope):
    """The depth of near things, going on past their edges and down to what is around them."""
    height, width = depth.shape
    result = depth.copy()
    for y in range(height):
        for x in range(width):
            best = result[y, x]
            if x > 0: best = max(best, result[y, x - 1] - slope)
            if y > 0:
                best = max(best, result[y - 1, x] - slope)
                if x > 0: best = max(best, result[y - 1, x - 1] - slope * 1.414)
                if x < width - 1: best = max(best, result[y - 1, x + 1] - slope * 1.414)
            result[y, x] = best
    for y in range(height - 1, -1, -1):
        for x in range(width - 1, -1, -1):
            best = result[y, x]
            if x < width - 1: best = max(best, result[y, x + 1] - slope)
            if y < height - 1:
                best = max(best, result[y + 1, x] - slope)
                if x > 0: best = max(best, result[y + 1, x - 1] - slope * 1.414)
                if x < width - 1: best = max(best, result[y + 1, x + 1] - slope * 1.414)
            result[y, x] = best
    return result


def spread(values, there):
    """Fills all places from those that are there: near them from a few, and farther away from many, so it gets softer."""
    result, sure = np.zeros_like(values), np.zeros(there.shape, np.float32)
    weights = there.astype(np.float32)
    for size in (1.5, 3, 6, 12, 24, 48):
        weight = gaussian_filter(weights, size, truncate=3)
        found = gaussian_filter(values * weights[..., None], (size, size, 0), truncate=3) / np.maximum(weight, 1e-6)[..., None]
        part = np.clip(weight * 6, 0, 1) * (1 - sure)
        result += found * part[..., None]
        sure += part
    return result / np.maximum(sure, 1e-6)[..., None]


@njit(cache=True)
def differ(colors, own, depth, places, tones, wanted, y, x, v, u, most):
    """How much the surroundings of two places differ."""
    total = 0.0
    for j in range(-3, 4):
        for i in range(-3, 4):
            a, b, c, d = y + j, x + i, v + j, u + i
            if a < 0 or b < 0 or a >= colors.shape[0] or b >= colors.shape[1]: continue
            for k in range(3):
                off = colors[a, b, k] - own[c, d, k]
                total += off * off
        if total > most: return total
    far = max(0.0, abs(depth[y, x] - places[v, u]) - 0.03)  # ground from ground, and sky from sky
    away = ((y - v) ** 2 + (x - u) ** 2) ** 0.5
    for k in range(3): total += 12 * (tones[v, u, k] - wanted[y, x, k]) ** 2  # and light from light
    return total + far * 250000 + away * 6


@njit(cache=True)
def match(colors, own, depth, places, tones, wanted, hole, good, from_y, from_x, cost, rounds, reach):
    """Finds for each place of the hole a place of the painting that fits there: from the ones next to it, or by luck."""
    height, width = hole.shape
    for turn in range(rounds):
        way = 1 if turn % 2 == 0 else -1
        for row in range(height):
            y = row if way == 1 else height - 1 - row
            for column in range(width):
                x = column if way == 1 else width - 1 - column
                if not hole[y, x]: continue
                v, u = from_y[y, x], from_x[y, x]
                best = differ(colors, own, depth, places, tones, wanted, y, x, v, u, 1e18)
                for dy, dx in ((way, 0), (0, way)):
                    b, a = y - dy, x - dx
                    if 0 <= b < height and 0 <= a < width and hole[b, a]:
                        q, p = from_y[b, a] + dy, from_x[b, a] + dx
                        if 3 <= q < height - 3 and 3 <= p < width - 3 and good[q, p]:
                            now = differ(colors, own, depth, places, tones, wanted, y, x, q, p, best)
                            if now < best: best, v, u = now, q, p
                radius = reach
                while radius >= 1:
                    q, p = v + np.random.randint(-radius, radius + 1), u + np.random.randint(-radius, radius + 1)
                    if 3 <= q < height - 3 and 3 <= p < width - 3 and good[q, p]:
                        now = differ(colors, own, depth, places, tones, wanted, y, x, q, p, best)
                        if now < best: best, v, u = now, q, p
                    radius //= 2
                from_y[y, x], from_x[y, x], cost[y, x] = v, u, best


@njit(cache=True)
def vote(own, hole, from_y, from_x, cost, colors, wide, scale):
    """Each place gets what the finds around it say."""
    height, width = hole.shape
    result = colors.copy()
    for y in range(height * scale):
        for x in range(width * scale):
            if not hole[y // scale, x // scale]: continue
            sums, weights = np.zeros(3), 0.0
            for j in range(-wide, wide + 1):
                for i in range(-wide, wide + 1):
                    b, a = y // scale + j, x // scale + i
                    if b < 0 or a < 0 or b >= height or a >= width or not hole[b, a]: continue
                    v, u = (from_y[b, a] - j) * scale + y % scale, (from_x[b, a] - i) * scale + x % scale
                    if v < 0 or u < 0 or v >= height * scale or u >= width * scale: continue
                    weight = np.exp(-(i * i + j * j) / (0.5 * wide * wide + 0.3) - cost[b, a] / 60000)
                    weights += weight
                    for k in range(3): sums[k] += weight * own[v, u, k]
            if weights > 1e-12:
                for k in range(3): result[y, x, k] = sums[k] / weights
    return result


def paint_behind(colors, depth, places, hole):
    """Goes on with the lines and the grain of what is around the hole, from a small picture up to the full size."""
    np.random.seed(7)
    plain = spread(colors, ~hole)
    result = None
    for scale in (16, 8, 4, 2):
        size = (SIZE[0] // scale, SIZE[1] // scale)
        there = shrink((~hole).astype(np.float32), size)
        gap = there < 0.999
        own = np.stack([shrink(np.where(hole, plain[..., k], colors[..., k]), size) for k in range(3)], -1)
        near, far = shrink(depth, size), shrink(places, size)
        wanted = np.stack([shrink(plain[..., k], size) for k in range(3)], -1)
        tones = gaussian_filter(own, (24 / scale, 24 / scale, 0))
        good = ~binary_dilation(gap, iterations=3)
        good[:3], good[-3:], good[:, :3], good[:, -3:] = False, False, False, False
        if result is None:
            now = own.copy()
            _, (from_y, from_x) = distance_transform_edt(~good, return_indices=True)
        else:
            now = np.where(gap[..., None], np.stack([np.asarray(Image.fromarray(result[..., k].astype(np.float32)).resize(size, Image.BICUBIC)) for k in range(3)], -1), own)
            big = [np.repeat(np.repeat(part, 2, 0), 2, 1)[: size[1], : size[0]] * 2 for part in (from_y, from_x)]
            y, x = np.indices(gap.shape)
            from_y, from_x = big[0] + y % 2, big[1] + x % 2
            _, (safe_y, safe_x) = distance_transform_edt(~good, return_indices=True)
            from_y, from_x = np.clip(from_y, 0, size[1] - 1), np.clip(from_x, 0, size[0] - 1)
            bad = ~good[from_y, from_x]
            from_y, from_x = np.where(bad, safe_y, from_y), np.where(bad, safe_x, from_x)
        from_y, from_x = from_y.astype(np.int64), from_x.astype(np.int64)
        cost = np.zeros(gap.shape)
        for _ in range(6 if scale > 4 else 4):
            match(now, own, far, near, tones, wanted, gap, good, from_y, from_x, cost, 2, max(8, 480 // scale))
            now = vote(own, gap, from_y, from_x, cost, now, 2 if scale > 2 else 1, 1)
        result = now
    full = vote(colors, gap, from_y, from_x, cost, colors, 1, 2)
    soft = np.clip(gaussian_filter(hole.astype(np.float32), 1.5) * 2, 0, 1)[..., None]  # no seam where the hole begins
    return np.where(hole[..., None], full, colors + (full - colors) * soft)


def split(colors, depth, mask, second=None):
    """The two layers: how much of the front one there is, the depth of both, the painting behind and where that is needed.
    The second painting, if there is one, is the same place without the near things: its colours, and its depth or None."""
    front = reach_out(depth, SLOPE)
    behind = 1 - reach_out(1 - depth, SLOPE)
    bare = second is not None and second[1] is not None
    if bare:
        behind = np.minimum(1 - reach_out(1 - second[1], SLOPE), depth)
    over = front - depth  # more than nothing right around near things
    near = depth - behind > JUMP
    away = distance_transform_edt(~near)
    ink = (over > JUMP) & (away <= STROKES)
    if ink.any():  # farther out than the outline, only what looks more like the near thing than like the ground
        sums = [gaussian_filter(near.astype(np.float32), 7), gaussian_filter((~near & (away > INK)).astype(np.float32), 14)]
        like, ground = (gaussian_filter(colors * part[..., None].astype(np.float32), (size, size, 0)) / np.maximum(weight, 1e-4)[..., None] for part, size, weight in ((near, 7, sums[0]), (~near & (away > INK), 14, sums[1])))
        its = np.linalg.norm(colors - like, axis=-1) + 12 < np.linalg.norm(colors - ground, axis=-1)
        ink &= (away <= INK) | binary_dilation(its & (sums[0] > 1e-3), iterations=2)
    hole = near | ink
    back = paint_behind(colors, depth, behind, hole) if second is None else second[0]

    # The outline and the light around near things: whatever is not like the painting behind it.
    unlike = gaussian_filter(np.abs(colors - back).max(-1), 0.8)
    other = step(14, 44, unlike)
    there = 1 - step(JUMP * 0.3, JUMP, over)
    there = np.maximum(there, np.where(ink & ~near, other * (1 - step(STROKES * 0.6, STROKES, away)), 0))
    there = np.maximum(there, step(JUMP, JUMP * 3, depth - behind))
    blue = mask[..., 2] > 90
    if blue.any():
        distance, (y, x) = distance_transform_edt(~blue, return_indices=True)
        blob = (distance < BLOB) & (np.abs(depth - depth[y, x]) < 0.012) & (depth - behind > JUMP)
        there = np.where(blob, np.maximum(other, step(6, 1, distance)), there)
    if bare:
        there = np.where(depth - second[1] > JUMP, np.maximum(there * step(4, 16, unlike), other), there)
    there = gaussian_filter(there.astype(np.float32), 0.7)
    return there, front, behind, back, hole


def main():
    source, target = Path(sys.argv[1]), Path(sys.argv[2])
    names = sys.argv[3:] or sorted({file.name.split(".")[0] for file in source.glob("*.color.*")})
    target.mkdir(parents=True, exist_ok=True)
    total = 0
    for name in names:
        color, depth, mask = (find(source, name, kind) for kind in ("color", "depth", "mask"))
        if color is None or depth is None or mask is None:
            sys.exit(f"{name}: there has to be a .color, a .depth and a .mask picture")
        ratio = color.width / color.height
        if abs(ratio - 16 / 9) > 0.01 or color.width < SIZE[0]:
            sys.exit(f"{name}: the colours are {color.width} x {color.height}, and have to be 16:9 and at least {SIZE[0]} wide")
        color, mask = (picture.convert("RGB").resize(SIZE, Image.LANCZOS) for picture in (color, mask))
        near, ends = read_depth(depth)
        bare, floor = find(source, name, "behind.color"), find(source, name, "behind.depth")
        second = (np.asarray(bare.convert("RGB").resize(SIZE, Image.LANCZOS)).astype(np.float32), read_depth(floor, ends)[0] if floor else None) if bare else None
        colors = np.asarray(color).astype(np.float32)
        there, front, behind, back, hole = split(colors, near, np.asarray(mask), second)

        # Without detail where nobody ever looks, which makes the file small.
        used = np.clip(gaussian_filter(binary_dilation(hole, iterations=10).astype(np.float32), 3) * 2 - 0.5, 0, 1)
        back = np.where(used[..., None] > 0, back, gaussian_filter(back, (16, 16, 0)))
        use = np.clip(gaussian_filter(binary_dilation(hole, iterations=5).astype(np.float32), 1.5), 0, 1)
        layers = np.stack([shrink(part, DEPTH) for part in (front, behind, use)], -1)
        main_file, quality = pack_color(color)
        files = {
            "color.jpg": main_file,
            "behind.jpg": jpg(Image.fromarray(np.clip(back, 0, 255).astype(np.uint8)), 74),
            "cut.png": png(np.round(step(0.06, 0.94, there) * 15) / 15),
            "depth.png": png(layers),
            "mask.jpg": jpg(mask.resize(MASK, Image.BOX), 88),
        }
        for ending, content in files.items():
            (target / f"{name}.{ending}").write_bytes(content)
        size = sum(map(len, files.values()))
        total += size
        print(f"{name}: {size / 1000:.0f} KB ({', '.join(f'{ending} {len(content) / 1000:.0f}' for ending, content in files.items())}, quality {quality})", flush=True)
    print(f"{total / 1e6:.1f} MB in all")


main()
