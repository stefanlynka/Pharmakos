"""Turns ClipDirector recordings (Claude/Clips/<name>/frame_*.jpg + times.txt) into Steam-ready GIFs and MP4s.

Each clip is listed in CLIPS below: which recording, where to cut (seconds of real time from the start of the
recording) and an optional speed-up. Frames are resampled to an even frame rate from their real timestamps,
then encoded with ffmpeg: a palette made for the clip (stats from the moving parts), light Bayer dithering and
rectangle diffs, which keeps 800 px GIFs around 2-4 MB. An MP4 twin is written beside each GIF (Steam accepts
both in "About this game"; it transcodes either way).

    python Tools/Clips/make_gifs.py                 # every clip in CLIPS
    python Tools/Clips/make_gifs.py combat ritual   # just these
    python Tools/Clips/make_gifs.py --sheet NAME    # contact sheet of a raw recording, one frame a second

ffmpeg comes from the imageio-ffmpeg pip package (or FFMPEG=path).
Output: Claude/SteamGifs/<n>_<name>.gif / .mp4
"""
import os
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CLIPS_DIR = os.path.join(ROOT, "Claude", "Clips")
OUT_DIR = os.path.join(ROOT, "Claude", "SteamGifs")

# name: dict(rec=recording, start=s, end=s, speed=1, width=800, fps=20, colours=256,
#            crop=(x, y, w, h) in recording pixels from the top-left, or None for the full frame,
#            cut=[(a, b), ...] stretches of recording time to drop (editor hitches), extra=True for an alternate
#            written as extra_<name> instead of a numbered clip). Times are seconds of the raw recording.
# Numbered clips are in the order a store page would tell the game: start a run, the map, combat, rituals, the
# fight's end, then the other nodes and the Styx.
# Busy clips (big effects, full-screen motion) drop to 15 fps and hold more still pixels to stay near 3 MB.
HEAVY = dict(fps=15, still=16, colours=160)
CLIPS = {
    "begin_a_run": dict(rec="menu_newrun", start=0.3, end=6.4, cut=[(3.0, 3.64)]),
    "choose_your_path": dict(rec="map_event", start=0.2, end=3.6, crop=(380, 0, 1160, 652)),
    "play_followers": dict(rec="combat_play", start=0.3, end=12.0, speed=1.2),
    "spell_and_attack": dict(rec="combat_attack", start=0.4, end=9.4),
    "ritual_poseidon": dict(rec="ritual_poseidon", start=0.5, end=7.4, **HEAVY),
    "ritual_old_ones": dict(rec="ritual_oldones", start=0.4, end=5.6, fps=15, still=14),
    "victory": dict(rec="combat_victory", start=0.3, end=11.0, speed=1.1, **HEAVY),
    "event_pandora": dict(rec="event_pandora", start=0.3, end=6.0),
    "shop": dict(rec="shop_buy", start=0.4, end=11.4, speed=1.2, fps=15, still=14),
    "temple_tribute": dict(rec="temple_tribute2", start=3.4, end=9.8),
    "ritual_reward": dict(rec="ritual_choose", start=0.5, end=10.9, speed=1.15),
    "river_styx": dict(rec="styx_cross", start=1.8, end=9.4, fps=15, still=18, colours=128),
    # Alternates
    "ritual_zeus": dict(rec="ritual_oldones", start=5.9, end=10.9, fps=15, still=14, extra=True),
    "menu_intro": dict(rec="menu_intro", start=6.5, end=12.5, cut=[(9.72, 10.33)], extra=True, **HEAVY),
    "enemy_turn": dict(rec="combat_enemy_turn", start=0.3, end=11.5, speed=1.2, extra=True),
    "temple_tribute_first": dict(rec="temple_tribute", start=0.3, end=6.15, extra=True),
    "card_reward": dict(rec="card_reward", start=0.3, end=7.9, extra=True, **HEAVY),
}
# GIFs are 780 px, the width of Steam's description column; MP4s 1170 px, Valve's recommendation for that column
# (780 logical px at 150% scaling). Valve asks for under ~15 MB of screenshots and GIFs on a page in all.
DEFAULTS = dict(start=0.0, end=None, speed=1.0, width=780, fps=20, colours=256, crop=None, still=10,
                dither="bayer:bayer_scale=4", cut=(), extra=False, mp4_width=1170, crf=22)
MAKE_MP4 = True


def ffmpeg_exe():
    if os.environ.get("FFMPEG"):
        return os.environ["FFMPEG"]
    try:
        import imageio_ffmpeg
        return imageio_ffmpeg.get_ffmpeg_exe()
    except ImportError:
        found = shutil.which("ffmpeg")
        if found:
            return found
        sys.exit("ffmpeg not found: pip install imageio-ffmpeg, or set FFMPEG")


def read_clip(name):
    folder = os.path.join(CLIPS_DIR, name)
    info = {}
    with open(os.path.join(folder, "clip.txt")) as f:
        for line in f:
            if "=" in line:
                k, v = line.strip().split("=", 1)
                info[k] = v
    stamps = []
    with open(os.path.join(folder, "times.txt")) as f:
        for line in f:
            parts = line.split()
            if len(parts) == 2:
                path = os.path.join(folder, "frame_%05d.jpg" % int(parts[0]))
                if os.path.exists(path):
                    stamps.append((float(parts[1]), path))
    stamps.sort()
    return info, stamps


def apply_cuts(stamps, cuts, start, end):
    """Drops the frames inside each (a, b) stretch and closes the gap, moving later frames (and start/end) back."""
    for a, b in sorted(cuts, reverse=True):
        length = b - a
        stamps = [(t if t <= a else t - length, p) for t, p in stamps if not (a < t < b)]
        if start > a:
            start = max(a, start - length)
        if end is not None and end > a:
            end = max(a, end - length)
    return stamps, start, end


def resample(stamps, start, end, fps, speed):
    """Frame paths at an even rate: for each output tick, the recorded frame nearest in real time."""
    if not stamps:
        return []
    end = stamps[-1][0] if end is None else min(end, stamps[-1][0])
    out = []
    j = 0
    step = speed / fps
    t = start
    while t <= end + 1e-6:
        while j + 1 < len(stamps) and abs(stamps[j + 1][0] - t) <= abs(stamps[j][0] - t):
            j += 1
        out.append(stamps[j][1])
        t += step
    return out


def prepare(frames, flip, crop, width, still):
    """Scaled RGB frames as PNGs in a temp folder, ready for ffmpeg.

    Pixels that changed by less than `still` (0-255, any channel) since the last frame keep the last frame's value,
    so lighting flicker, grain and compression noise don't make every pixel differ every frame: unchanged pixels
    are then free in the GIF (ffmpeg's transdiff). Real motion is far above the threshold."""
    import numpy as np
    from PIL import Image
    tmp = tempfile.mkdtemp(prefix="clip_")
    shown = None
    size = None
    for i, src in enumerate(frames):
        im = Image.open(src).convert("RGB")
        if flip:
            im = im.transpose(Image.FLIP_TOP_BOTTOM)
        if crop:
            x, y, w, h = crop
            im = im.crop((x, y, x + w, y + h))
        if size is None:
            height = int(round(im.height * width / im.width / 2.0)) * 2
            size = (width, height)
        im = im.resize(size, Image.LANCZOS)
        a = np.asarray(im).astype(np.int16)
        if shown is not None and still > 0:
            moved = np.abs(a - shown).max(axis=2) >= still
            a = np.where(moved[..., None], a, shown)
        shown = a
        Image.fromarray(a.astype(np.uint8)).save(os.path.join(tmp, "%05d.png" % i), compress_level=1)
    return tmp


def stage(frames):
    tmp = tempfile.mkdtemp(prefix="clip_")
    for i, src in enumerate(frames):
        dst = os.path.join(tmp, "%05d.jpg" % i)
        try:
            os.link(src, dst)
        except OSError:
            shutil.copyfile(src, dst)
    return tmp


def encode(key, spec, index):
    spec = {**DEFAULTS, **spec}
    recording, start, end, speed = spec["rec"], spec["start"], spec["end"], spec["speed"]
    width, fps, colours, crop = spec["width"], spec["fps"], spec["colours"], spec["crop"]
    info, stamps = read_clip(recording)
    stamps, start, end = apply_cuts(stamps, spec["cut"], start, end)
    gaps = [(b[0], b[0] - a[0]) for a, b in zip(stamps, stamps[1:])
            if b[0] - a[0] > 0.12 and start <= b[0] <= (end if end is not None else 1e9)]
    for at, gap in gaps:
        print(f"  warning: {key}: recording stalls {gap:.2f}s at {at:.2f}s (a visible hitch)")
    flipped = info.get("flipped") == "1"  # Readbacks on D3D come out upside down; ClipDirector notes it.
    os.makedirs(OUT_DIR, exist_ok=True)
    base = os.path.join(OUT_DIR, f"extra_{key}" if spec["extra"] else f"{index:02d}_{key}")
    ff = ffmpeg_exe()

    # GIF: frames at the GIF's own rate, stilled, one palette for the clip.
    gif_frames = resample(stamps, start, end, fps, speed)
    if not gif_frames:
        print(f"{key}: no frames")
        return
    tmp = prepare(gif_frames, flipped, crop, width, spec["still"])
    try:
        gif_filter = (f"split[a][b];[a]palettegen=max_colors={colours}:stats_mode=diff:reserve_transparent=1[p];"
                      f"[b][p]paletteuse=dither={spec['dither']}:diff_mode=rectangle")
        subprocess.run([ff, "-y", "-loglevel", "error", "-framerate", str(fps), "-i", os.path.join(tmp, "%05d.png"),
                        "-filter_complex", gif_filter, "-gifflags", "+offsetting+transdiff", "-loop", "0",
                        base + ".gif"], check=True)
    finally:
        shutil.rmtree(tmp, ignore_errors=True)

    gif_mb = os.path.getsize(base + ".gif") / 1e6
    if not MAKE_MP4:
        print(f"{key}: {len(gif_frames)} frames, {len(gif_frames) / fps:.1f}s at {fps} fps, {width} px: gif {gif_mb:.2f} MB")
        return

    # MP4: full 25 fps (or the GIF's rate if higher), at mp4_width, straight from the JPGs.
    mp4_fps = max(25, fps)
    mp4_frames = resample(stamps, start, end, mp4_fps, speed)
    tmp = stage(mp4_frames)
    try:
        cropf = f"crop={crop[2]}:{crop[3]}:{crop[0]}:{crop[1]}," if crop else ""
        vf = ("vflip," if flipped else "") + cropf + f"scale='min({spec['mp4_width']},iw)':-2:flags=lanczos"
        subprocess.run([ff, "-y", "-loglevel", "error", "-framerate", str(mp4_fps), "-i", os.path.join(tmp, "%05d.jpg"),
                        "-vf", vf, "-c:v", "libx264", "-preset", "slow", "-crf", str(spec["crf"]), "-pix_fmt", "yuv420p",
                        "-movflags", "+faststart", "-an", base + ".mp4"], check=True)
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    mp4_mb = os.path.getsize(base + ".mp4") / 1e6
    print(f"{key}: {len(gif_frames)} frames, {len(gif_frames) / fps:.1f}s at {fps} fps, {width} px: "
          f"gif {gif_mb:.2f} MB, mp4 {mp4_mb:.2f} MB")


def contact_sheet(name, every=1.0, columns=6, thumb=320, start=0.0, end=None):
    from PIL import Image, ImageDraw
    info, stamps = read_clip(name)
    picks = []
    t = start
    for stamp, path in stamps:
        if end is not None and stamp > end:
            break
        if stamp >= t:
            picks.append((stamp, path))
            t = stamp + every
    rows = (len(picks) + columns - 1) // columns
    h = thumb * 9 // 16
    sheet = Image.new("RGB", (columns * thumb, rows * (h + 18)), (20, 20, 20))
    draw = ImageDraw.Draw(sheet)
    for i, (stamp, path) in enumerate(picks):
        im = Image.open(path).convert("RGB").resize((thumb, h), Image.LANCZOS)
        if info.get("flipped") == "1":
            im = im.transpose(Image.FLIP_TOP_BOTTOM)
        x, y = (i % columns) * thumb, (i // columns) * (h + 18)
        sheet.paste(im, (x, y + 18))
        draw.text((x + 4, y + 3), f"{stamp:.1f}s", fill=(230, 200, 160))
    out = os.path.join(CLIPS_DIR, f"{name}_sheet.jpg")
    sheet.save(out, quality=88)
    print(out, f"({len(stamps)} frames, {stamps[-1][0]:.1f}s)" if stamps else "")


def main(args):
    if args and args[0] == "--sheet":
        # --sheet NAME [every] [start] [end]
        name = args[1]
        nums = [float(a) for a in args[2:]]
        contact_sheet(name, every=nums[0] if nums else 1.0, start=nums[1] if len(nums) > 1 else 0.0,
                      end=nums[2] if len(nums) > 2 else None)
        return
    keys = args or list(CLIPS)
    numbered = [k for k in CLIPS if not CLIPS[k].get("extra")]
    for key in CLIPS:
        if key in keys:
            encode(key, CLIPS[key], numbered.index(key) + 1 if key in numbered else 0)
    write_index()


def write_index():
    """Claude/SteamGifs/index.html: every clip with its sizes, for a quick look in a browser."""
    names = sorted(f for f in os.listdir(OUT_DIR) if f.endswith(".gif"))
    rows = []
    for name in names:
        stem = name[:-4]
        gif = os.path.getsize(os.path.join(OUT_DIR, name)) / 1e6
        mp4_path = os.path.join(OUT_DIR, stem + ".mp4")
        mp4 = os.path.getsize(mp4_path) / 1e6 if os.path.exists(mp4_path) else 0
        rows.append(f'<figure><img src="{name}"><figcaption>{stem} &middot; GIF {gif:.1f} MB &middot; '
                    f'<a href="{stem}.mp4">MP4</a> {mp4:.1f} MB</figcaption></figure>')
    html = ("<!doctype html><meta charset=utf-8><title>Hecatomb Steam GIFs</title><style>"
            "body{background:#111;color:#ddd;font:14px sans-serif;margin:24px}figure{margin:0 0 28px}"
            "img{max-width:100%;display:block}a{color:#e0915c}</style>" + "".join(rows))
    with open(os.path.join(OUT_DIR, "index.html"), "w", encoding="utf-8") as f:
        f.write(html)


if __name__ == "__main__":
    main(sys.argv[1:])
