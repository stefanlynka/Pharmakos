"""Review strip of a rendered short: full-size frames at given times side by side, for checking text and framing.

    python Tools/Shorts/review.py Claude/Shorts/NAME/NAME.mp4 0.1 2.0 5.5 9.0     # -> Claude/Shorts/NAME/review.jpg
    python Tools/Shorts/review.py VIDEO --every 1.5                                  # a frame every 1.5 s
Frames are scaled to 540 px wide (half size) unless --full.
"""
import os
import subprocess
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_short import ffmpeg  # noqa: E402


def duration(video):
    out = subprocess.run([ffmpeg(), "-i", video], stderr=subprocess.PIPE, text=True).stderr
    for line in out.splitlines():
        if "Duration:" in line:
            h, m, s = line.split("Duration:")[1].split(",")[0].strip().split(":")
            return int(h) * 3600 + int(m) * 60 + float(s)
    return 0


def grab(video, t):
    raw = subprocess.run([ffmpeg(), "-v", "error", "-ss", f"{t:.3f}", "-i", video, "-frames:v", "1", "-f", "rawvideo",
                          "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE, check=True).stdout
    return Image.frombytes("RGB", (1080, 1920), raw) if len(raw) == 1080 * 1920 * 3 else Image.frombytes("RGB", (540, 960), raw)


def main(argv):
    video = argv[0]
    full = "--full" in argv
    args = [a for a in argv[1:] if a != "--full"]
    if args and args[0] == "--every":
        step = float(args[1])
        total = duration(video)
        times = [round(i * step, 2) for i in range(int(total / step) + 1)]
    else:
        times = [float(a) for a in args] or [0.0]
    frames = [grab(video, t) for t in times]
    w = 1080 if full else 540
    frames = [f.resize((w, w * 16 // 9), Image.LANCZOS) for f in frames]
    sheet = Image.new("RGB", (w * len(frames), frames[0].height + 30), (14, 12, 12))
    d = ImageDraw.Draw(sheet)
    for i, (t, f) in enumerate(zip(times, frames)):
        sheet.paste(f, (i * w, 30))
        d.text((i * w + 8, 8), f"{t:.2f}s", fill=(230, 200, 160))
    out = os.path.join(os.path.dirname(video), "review.jpg")
    sheet.save(out, quality=90)
    print(out)


if __name__ == "__main__":
    main(sys.argv[1:])
