"""Makes the sounds of the story.  make.py <folder with the recordings> <folder for the sounds> [names]"""
import os
import subprocess
import sys

import kit
import story


def write(path, sound, quality, rate):
    """An .ogg file without any notes about where and when it was made."""
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(kit.RATE), "-ac", "2", "-i", "-", "-ar", str(rate), "-c:a", "libvorbis", "-q:a", str(quality), "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", path],
                   input=sound.astype("float32").tobytes(), check=True)


if __name__ == "__main__":
    kit.RECORDINGS, folder = sys.argv[1], sys.argv[2]
    os.makedirs(folder, exist_ok=True)
    total = 0
    for name in sys.argv[3:] or story.NAMES:
        tape = story.make(name)
        path = os.path.join(folder, name + ".ogg")
        write(path, tape.sound, *((0, 24000) if name in story.LOOPS and name != "CoinCount" else (0, kit.RATE)))  # what is that quiet needs less
        size = os.path.getsize(path)
        total += size
        print(f"{name:16}{kit.seconds(tape.sound):6.2f} s {tape.loudness():7.1f} LUFS   peak {20 * kit.np.log10(abs(tape.sound).max()):6.1f} dB {size / 1024:7.0f} KB", flush=True)
    print(f"{total / 1024:.0f} KB together")
