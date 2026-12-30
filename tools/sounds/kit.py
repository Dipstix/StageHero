"""What the sounds are made with: recordings that are cut and cleaned, strings, bells and voices that are worked out, rooms, and a measure of loudness."""
import os
import subprocess

import numpy as np
from scipy import signal

RATE = 44100
RECORDINGS = ""  # the folder, set by make.py


def db(value):
    return 10 ** (value / 20)


def seconds(sound):
    return len(sound) / RATE


def times(length):
    return np.arange(round(length * RATE)) / RATE


# Recordings

_files = {}


def read(path):
    """A sound file as numbers, always in stereo."""
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"], capture_output=True)
    if not raw.stdout:
        raise SystemExit(f"{os.path.basename(path)} cannot be read. {raw.stderr.decode(errors='replace')[:300]}")
    return np.frombuffer(raw.stdout, np.float32).reshape(-1, 2).astype(float)


def rec(name, start=0, end=None, stereo=False, quiet=None, much=1.6, fade=0.004, peak=True):
    """A part of a recording, with its loudest moment at 1.

    quiet: from when to when nothing but the noise of the recording is heard. That noise is then taken away.
    """
    if name not in _files:
        _files[name] = read(os.path.join(RECORDINGS, name))
    whole = _files[name]
    first = int(start * RATE)
    part = whole[first:first + round((end - start) * RATE) if end else None].copy()
    if quiet:
        noise = whole[int(quiet[0] * RATE):int(quiet[1] * RATE)]
        part = np.stack([clean(part[:, side], noise[:, side], much) for side in (0, 1)], 1)
    if not stereo:
        part = part.mean(1)
    part = ends(part, fade, fade * 3)
    return part / max(abs(part).max(), 1e-9) if peak else part


def hit(name, start, end, **more):
    """One knock or click out of a recording, cut so that it begins the moment it is played."""
    part = rec(name, start, end, fade=0, **more)
    first = np.argmax(abs(part) > 0.2)
    return ends(part[max(0, first - int(0.0012 * RATE)):], 0.0008, 0.015)


def flat(sound):
    """Takes out what whistles all the time, so that only the noise is left, with all its flutter."""
    size = 2048
    _, _, parts = signal.stft(sound, RATE, nperseg=size, noverlap=size * 3 // 4)
    usual = np.sqrt((abs(parts) ** 2).mean(1))
    smooth = np.exp(np.convolve(np.log(np.pad(usual, 40, mode="edge") + 1e-9), np.ones(81) / 81, "valid"))
    return signal.istft(parts * np.minimum(1, smooth / (usual + 1e-9))[:, None], RATE, nperseg=size, noverlap=size * 3 // 4)[1][:len(sound)]


def clean(sound, noise, much):
    """Takes the even noise of a recording away, as far as it is below what is wanted."""
    size = 1024
    room = np.concatenate([np.zeros(size), sound, np.zeros(size)])
    _, _, parts = signal.stft(room, RATE, nperseg=size, noverlap=size * 3 // 4)
    _, _, floor = signal.stft(noise, RATE, nperseg=size, noverlap=size * 3 // 4)
    level = np.sqrt((abs(floor) ** 2).mean(1))[:, None] * much
    gain = np.clip(1 - (level / (abs(parts) + 1e-12)) ** 2, 0.03, 1)
    gain = signal.convolve2d(gain, np.ones((3, 5)) / 15, mode="same", boundary="symm")  # or it would twitter
    _, result = signal.istft(parts * gain, RATE, nperseg=size, noverlap=size * 3 // 4)
    return result[size:size + len(sound)]


def faster(sound, much):
    """Plays it faster and higher, or slower and lower. Much may be a list of how fast it is along the way."""
    if np.isscalar(much):
        where = np.arange(0, len(sound) - 1, much)
    else:
        guess = np.interp(np.linspace(0, 1, int(len(sound) / min(much)) + 2), np.linspace(0, 1, len(much)), much)
        where = np.cumsum(guess)
        where = where[where < len(sound) - 1]
    if np.max(much) > 1:
        sound = low(sound, 0.45 * RATE / np.max(much), 6)
    grid = np.arange(len(sound))
    if sound.ndim == 1:
        return np.interp(where, grid, sound)
    return np.stack([np.interp(where, grid, sound[:, side]) for side in (0, 1)], 1)


# Shapes

def ends(sound, first=0.003, last=0.02):
    """Lets it begin and end without a click."""
    sound = sound.copy()
    for length, back in ((int(first * RATE), False), (int(last * RATE), True)):
        length = min(length, len(sound))
        if not length:
            continue
        slope = 0.5 - 0.5 * np.cos(np.pi * np.arange(length) / length)
        if sound.ndim > 1:
            slope = slope[:, None]
        if back:
            sound[-length:] *= slope[::-1]
        else:
            sound[:length] *= slope
    return sound


def along(sound, *points):
    """Changes the volume along points of (second, volume)."""
    curve = np.interp(np.arange(len(sound)) / RATE, *zip(*points))
    return sound * (curve if sound.ndim == 1 else curve[:, None])


def dies(sound, third):
    """Fades like something that rings: a third is left after this many seconds."""
    return sound * np.exp(-np.arange(len(sound)) / RATE / third)


def plus(*sounds):
    result = np.zeros(max(len(sound) for sound in sounds))
    for sound in sounds:
        result[:len(sound)] += sound
    return result


def later(sound, wait):
    return np.concatenate([np.zeros(int(wait * RATE)), sound])


def _filter(sound, kind, pitch, order):
    return signal.sosfilt(signal.butter(order, pitch, kind, fs=RATE, output="sos"), sound, axis=0)


def low(sound, pitch, order=2):
    return _filter(sound, "low", min(pitch, RATE * 0.49), order)


def high(sound, pitch, order=2):
    return _filter(sound, "high", pitch, order)


def band(sound, start, end, order=2):
    return _filter(sound, "band", (start, end), order)


def lift(sound, pitch, much, wide=1.0):
    """Makes what is around a pitch louder, or less loud, by some decibels."""
    volume, turn = db(much / 2), 2 * np.pi * pitch / RATE
    alpha = np.sin(turn) / 2 * wide
    top = np.array([1 + alpha * volume, -2 * np.cos(turn), 1 - alpha * volume])
    bottom = np.array([1 + alpha / volume, -2 * np.cos(turn), 1 - alpha / volume])
    return signal.lfilter(top / bottom[0], bottom / bottom[0], sound, axis=0)


def sweep(sound, pitches, wide=0.35):
    """Lets through a band that moves along these pitches, which is what makes noise sound like wind, breath or wheels."""
    size, step = 1024, 256
    room = np.concatenate([np.zeros(size), sound, np.zeros(size)])
    pitch, moments, parts = signal.stft(room, RATE, nperseg=size, noverlap=size - step)
    path = np.exp(np.interp(np.linspace(0, 1, len(moments)), np.linspace(0, 1, len(pitches)), np.log(pitches)))
    gain = np.exp(-0.5 * (np.log(np.maximum(pitch, 20)[:, None] / path[None, :]) / wide) ** 2)
    return signal.istft(parts * gain, RATE, nperseg=size, noverlap=size - step)[1][size:size + len(sound)]


def slowly(length, seed, middle=1.0, much=0.3, pitch=0.4, loops=False):
    """A volume that wanders, never twice the same way."""
    count = max(4, int(length * pitch * 2))
    points = np.random.default_rng(seed).normal(0, 1, count)
    if loops:
        points = np.append(points, points[0])
    where = np.linspace(0, len(points) - 1, round(length * RATE))
    left = where.astype(int).clip(0, len(points) - 2)
    part = where - left
    part = part * part * (3 - 2 * part)
    return middle + much * (points[left] * (1 - part) + points[left + 1] * part)


def noise(length, seed):
    return np.random.default_rng(seed).normal(0, 0.3, round(length * RATE))


# What rings

def rings(length, parts, seed=0, strike=0.0, dull=6000):
    """Something hard that is hit. Parts: (pitch, volume, seconds until it has faded by 60 decibels).

    Each part is really two that are a little apart, because nothing real is perfectly round. So it beats while it rings.
    """
    random, time, result = np.random.default_rng(seed), times(length), np.zeros(round(length * RATE))
    for pitch, volume, fade in parts:
        apart = 1 + random.uniform(0.0006, 0.0025)
        for side, share in ((1, 0.62), (apart, 0.38)):
            result += volume * share * np.exp(-6.9 * time / (fade * random.uniform(0.85, 1.1))) * np.sin(2 * np.pi * pitch * side * time + random.uniform(0, 6.28))
    result *= np.minimum(1, time / 0.0006)
    return result + strike * low(noise(length, seed + 1), dull) * np.exp(-time / 0.0035)


def string(pitch, length, seed=0, bright=1.0, pick=0.14, ring=3.0, stiff=0.00012, bend=None):
    """A string of a guitar that is plucked. Its overtones are a little too high and die sooner than the deep ones.

    bend: points of (second, how much higher), 1 for not at all.
    """
    random, time = np.random.default_rng(seed), times(length)
    turn = np.cumsum(np.interp(time, *zip(*bend)) if bend else np.ones(len(time))) / RATE * 2 * np.pi * pitch
    turn += 2 * np.pi * pitch * 0.0035 * 0.02 * (1 - np.exp(-time / 0.02))  # a hard pluck is a little sharp at first
    result = np.zeros(len(time))
    for part in range(1, int(min(60, 9000 / pitch)) + 1):
        strength = abs(np.sin(np.pi * part * (pick + random.uniform(-0.01, 0.01)))) / part ** (1.35 / bright)
        fade = ring / (1 + 0.012 * part ** 2 * (pitch / 110) ** 0.5)
        for apart, share, longer in ((1, 0.7, 0.55), (1.0007, 0.3, 1.3)):  # up and down it fades faster than from side to side
            result += share * strength * np.exp(-6.9 * time / (fade * longer)) * np.sin(turn * part * np.sqrt(1 + stiff * part * part) * apart + random.uniform(0, 0.6))
    click = band(noise(length, seed + 9), 1200, 6000) * np.exp(-time / 0.004)
    return (result + 0.25 * bright * click) * np.minimum(1, time / 0.0008)


def amp(sound, much, bright=4200):
    """A guitar amplifier: valves that are too small for this, and a loudspeaker that knows nothing above its limit."""
    fine = signal.resample_poly(high(sound, 95, 1), 4, 1) * much
    fine = np.tanh(fine + 0.18) - np.tanh(0.18)
    fine = np.tanh(1.4 * fine)
    result = high(low(low(signal.resample_poly(fine, 1, 4), bright, 4), bright * 1.5), 85)
    return lift(lift(result, 2300, 4), 420, -4)[:len(sound)]


def drum(pitch, length, seed=0, fade=0.45, tight=1.0):
    """A drum with a skin: its parts do not fit together, and it is higher in the first moment, while the skin is tight."""
    random, time = np.random.default_rng(seed), times(length)
    turn = 2 * np.pi * np.cumsum(pitch * (1 + 0.55 * tight * np.exp(-time / 0.022))) / RATE
    result = np.zeros(len(time))
    for part, volume, sooner in ((1, 1, 1), (1.593, 0.55, 0.55), (2.136, 0.32, 0.42), (2.296, 0.22, 0.4), (2.653, 0.16, 0.33), (3.156, 0.1, 0.25), (3.6, 0.08, 0.2)):
        result += volume * np.exp(-6.9 * time / (fade * sooner)) * np.sin(turn * part * random.uniform(0.995, 1.005) + random.uniform(0, 0.5))
    stick = band(noise(length, seed + 3), 350, 3800) * np.exp(-time / 0.007)
    return (result + 0.9 * stick) * np.minimum(1, time / 0.0007)


def singer(pitch, length, seed, breath=0.05):
    """One of a choir, who sings aah: comes from a little below, finds the note, and only then begins to swing."""
    random, time = np.random.default_rng(seed), times(length)
    own, size = 1 + random.normal(0, 0.0045), random.uniform(0.92, 1.1)
    swing = random.uniform(0.004, 0.009) * np.clip((time - random.uniform(0.25, 0.6)) / 0.5, 0, 1) * np.sin(2 * np.pi * random.uniform(4.7, 6.2) * time + random.uniform(0, 6.28))
    way = own * (1 - random.uniform(0.01, 0.05) * np.exp(-time / 0.09)) * (1 + swing) * slowly(length, seed + 1, 1, 0.0022, 3)
    turn = 2 * np.pi * np.cumsum(pitch * way) / RATE
    throat = ((720 * size, 90, 1.0), (1150 * size, 110, 0.6), (2650 * size, 160, 0.28), (3250 * size, 200, 0.22))
    result = np.zeros(len(time))
    for part in range(1, int(5200 / pitch) + 1):
        here = pitch * part
        gain = sum(volume / (1 + ((here - middle) / wide) ** 2) for middle, wide, volume in throat) + 0.05
        result += gain / part ** 0.9 * np.sin(turn * part + random.uniform(0, 6.28))
    air = sum(volume * band(noise(length, seed + 2), max(200, middle - wide * 2), middle + wide * 2) for middle, wide, volume in throat)
    return (result + breath * 8 * air) * slowly(length, seed + 3, 1, 0.09, 2.5)


# Places

def _echoes(seed, length, late, bright, first):
    """What a room answers when somebody claps once in it: a few walls first, and then more and more of them, duller and duller."""
    random, time = np.random.default_rng(seed), times(length)
    tail = np.zeros((len(time), 2))
    for side in (0, 1):
        raw = random.normal(0, 1, len(time))
        for start, end, share in ((60, 300, 1.05), (300, 1200, 1.0), (1200, 4000, 0.72), (4000, 11000, 0.42)):
            if start < bright:
                tail[:, side] += band(raw, start, min(end, max(bright, start * 1.2))) * np.exp(-6.9 * time / (length * 0.85 * share))
        tail[:, side] *= np.clip(time / max(late, 0.001), 0, 1) ** 1.5
    tail /= np.sqrt((tail ** 2).sum(0).mean())
    walls = np.zeros_like(tail)
    for wait, volume in first:
        for side in (0, 1):
            walls[min(len(tail) - 1, int(wait * random.uniform(0.85, 1.2) * RATE)), side] += volume * random.uniform(0.7, 1.0)
    return tail * 0.7 + low(walls, bright, 1)


PLACES = {
    "garage": lambda: _echoes(1, 0.42, 0.012, 6000, ((0.004, 0.5), (0.009, 0.45), (0.014, 0.4), (0.021, 0.3), (0.031, 0.25))),
    "street": lambda: _echoes(2, 0.9, 0.12, 3500, ((0.045, 0.35), (0.083, 0.3), (0.16, 0.2), (0.24, 0.12))),
    "bar": lambda: _echoes(3, 0.55, 0.02, 4500, ((0.007, 0.5), (0.013, 0.4), (0.022, 0.35), (0.038, 0.25))),
    "van": lambda: _echoes(4, 0.16, 0.004, 3500, ((0.002, 0.6), (0.005, 0.5), (0.008, 0.4))),
    "harbour": lambda: _echoes(5, 2.4, 0.2, 2600, ((0.11, 0.3), (0.19, 0.28), (0.37, 0.2), (0.6, 0.14))),
    "nave": lambda: _echoes(6, 3.6, 0.09, 3600, ((0.03, 0.4), (0.052, 0.35), (0.08, 0.3))),
    "field": lambda: _echoes(7, 1.7, 0.25, 2600, ((0.14, 0.25), (0.28, 0.2), (0.5, 0.12))),
    "space": lambda: _echoes(8, 5.0, 0.3, 2800, ((0.2, 0.2), (0.41, 0.2))),
    "stage": lambda: _echoes(9, 1.25, 0.03, 5200, ((0.011, 0.4), (0.019, 0.35), (0.033, 0.3), (0.05, 0.2))),
}


class Tape:
    """A piece of stereo sound on which one thing after another is put. One that loops goes on at its beginning."""

    def __init__(self, length, loops=False):
        self.sound, self.loops = np.zeros((round(length * RATE), 2)), loops

    def add(self, sound, volume=0.0, at=0.0, side=0.0):
        """volume: in decibels. side: from -1, the left, to 1, the right, or a list of sides along the way."""
        path = np.interp(np.linspace(0, 1, len(sound)), np.linspace(0, 1, np.size(side)), np.atleast_1d(side))
        angle = (np.clip(path, -1, 1) + 1) * np.pi / 4
        both = sound if sound.ndim == 2 else np.stack([sound, sound], 1)
        both = both * np.stack([np.cos(angle), np.sin(angle)], 1) * 1.414 * db(volume)
        start, size = max(0, round(at * RATE)), len(self.sound)
        if self.loops:
            np.add.at(self.sound, (start + np.arange(len(both))) % size, both)
        elif start < size:
            both = both[:size - start]
            self.sound[start:start + len(both)] += both
        return self

    def wide(self, left, right, volume=0.0, at=0.0):
        """Two sounds of the same kind, one for each side."""
        size = min(len(left), len(right))
        return self.add(np.stack([left[:size], right[:size]], 1), volume, at)

    def room(self, name, wet):
        """wet: how loud the room is, in decibels below the sound itself."""
        answer, size = PLACES[name](), len(self.sound)
        for side in (0, 1):
            source = self.sound[:, side] * 0.75 + self.sound[:, 1 - side] * 0.25
            if self.loops:
                turns = -(-len(answer) // size)
                folded = np.pad(answer[:, side], (0, turns * size - len(answer))).reshape(turns, size).sum(0)
                back = np.fft.irfft(np.fft.rfft(source) * np.fft.rfft(folded), size)
            else:
                back = signal.fftconvolve(source, answer[:, side])[:size]
            if side == 0:
                first = back
        self.sound = self.sound + db(wet) * np.stack([first, back], 1)
        return self

    def each(self, change):
        """Changes all that is on it so far."""
        if self.loops:  # the filters have to know the end when they begin
            self.sound = change(np.concatenate([self.sound, self.sound]))[len(self.sound):]
        else:
            self.sound = change(self.sound)
        return self

    def done(self, loud, last=0.25, most=-7.0):
        """As loud as it should be. What still sticks out is made round, as on a real tape."""
        self.each(lambda sound: high(sound, 30, 2))
        if not self.loops:
            self.sound = ends(self.sound, 0.0015, last)
        limit = db(most)
        for _ in range(6):
            self.sound = self.sound * db(loud - self.loudness())
            over = abs(self.sound) > limit * 0.6
            knee = limit * 0.6 + limit * 0.4 * np.tanh((abs(self.sound) - limit * 0.6) / (limit * 0.4))
            self.sound = np.where(over, np.sign(self.sound) * knee, self.sound)
        return self

    def loudness(self):
        return loudness(self.sound, whole=self.loops)


def ear(sound):
    """The weighting of EBU R 128: a head in front of a loudspeaker, that hears little of what is deep."""
    for top, bottom in (_shelf(), _deep()):
        sound = signal.lfilter(top, bottom, sound, axis=0)
    return sound


def _shelf():
    k, much, q = np.tan(np.pi * 1681.974450955533 / RATE), 10 ** (3.999843853973347 / 20), 0.7071752369554196
    half = much ** 0.4996667741545416
    first = 1 + k / q + k * k
    return np.array([much + half * k / q + k * k, 2 * (k * k - much), much - half * k / q + k * k]) / first, np.array([first, 2 * (k * k - 1), 1 - k / q + k * k]) / first


def _deep():
    k, q = np.tan(np.pi * 38.13547087602444 / RATE), 0.5003270373238773
    first = 1 + k / q + k * k
    return np.array([1.0, -2.0, 1.0]), np.array([first, 2 * (k * k - 1), 1 - k / q + k * k]) / first


def loudness(sound, whole=False):
    """In LUFS: of the loudest 0.4 seconds, or of all of it."""
    power = (ear(sound) ** 2).sum(1)
    size = int(0.4 * RATE)
    if whole:
        return -0.691 + 10 * np.log10(power.mean() + 1e-12)
    if len(power) < size:
        power = np.pad(power, (0, size - len(power)))
    total = np.cumsum(np.concatenate([[0], power]))
    return -0.691 + 10 * np.log10((total[size:] - total[:-size]).max() / size + 1e-12)


def round_and_round(name, start, length, fade=1.5, **more):
    """A part of a recording that can go on for ever: its end fades into what came before its beginning."""
    part = rec(name, start - fade, start + length, fade=0, **more)
    size = int(fade * RATE)
    part = part / np.sqrt((part ** 2).mean()) * 0.1
    slope = np.sqrt(np.linspace(0, 1, size))
    if part.ndim > 1:
        slope = slope[:, None]
    result = part[size:].copy()
    result[-size:] = result[-size:] * slope[::-1] + part[:size] * slope
    return result


def turning(sound, change):
    """Changes something that goes round and round. The filters have to know its end when they begin."""
    return change(np.concatenate([sound, sound]))[len(sound):]


def crumbs(sound, length, seed, size=0.15, many=5):
    """People who talk, but nobody can say what: pieces shorter than a word, from anywhere in it, in any order, some on top of each other.

    What it sounds like stays, and it can go on for ever. No word, no tune and no beat gets through.
    """
    random, total = np.random.default_rng(seed), round(length * RATE)
    result = np.zeros((total,) + sound.shape[1:])
    pieces = round(length / size * many)
    for step in range(pieces):
        piece = round(size * random.uniform(0.7, 1.3) * RATE)
        start = random.integers(0, len(sound) - piece)
        soft = np.hanning(piece) if sound.ndim == 1 else np.hanning(piece)[:, None]
        at = round((step + random.uniform(0, 1)) * total / pieces)
        np.add.at(result, (at + np.arange(piece)) % total, sound[start:start + piece] * soft)
    return result / np.sqrt((result ** 2).mean()) * 0.1
