"""Bakes the ending's turn-away frames of the garage racecar (red livery) for the intro.
Renders low, near eye-level views (pitch 7) so the tail, wing, rear window and wheels read, not the roof.
  1. git clone https://github.com/kayquer/rally-cars-low-poly-3d-models.git /tmp/carpack
  2. cp -r Tools/CarBaker /tmp/cb && cd /tmp/cb && npm install three && node render.js /tmp/carpack/models /tmp/cb/out drive_jobs.json
  3. python3 -I bake_drive.py /tmp/cb/out Assets/Resources/Intro/drive.bytes
Frames run from the side view (nose right) to a three-quarter rear view; the last frame is straight on from behind. Prints each frame's ground line and centre for Cutscene.cs."""
import sys, os, colorsys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'CarBaker'))
from pixel import smooth
from PIL import Image
src, out = sys.argv[1:3]
N = 11
def hsv(h, s, v): return tuple(int(round(max(0, min(1, c)) * 255)) for c in colorsys.hsv_to_rgb(h % 1, s, v))
res = Image.new('RGBA', (256 * N, 256), (0, 0, 0, 0))
foot, cx = [], []
for i in range(N):
    f = smooth(Image.open(os.path.join(src, f'rally_coupe_redemoinho_drv_{i}.png')), 256).convert('RGBA')
    px = f.load()
    for y in range(256):
        for x in range(256):
            r, g, b, a = px[x, y]
            if a <= 200: px[x, y] = (0, 0, 0, 0); continue           # drop the soft ground shadow
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s > 0.55 and v > 0.97 and (h < 0.03 or h > 0.96):         # neon tail lamps stay red
                pass
            elif s > 0.45 and (h < 0.04 or h > 0.94) and v > 0.4:        # red stripes -> yellow-orange
                r, g, b = hsv(0.125 if v > 0.75 else 0.09, 0.9, v)
            elif s < 0.22 and 0.22 < v <= 0.5:                          # shaded white paint -> dark red (no grey patches left on the body)
                r, g, b = hsv(0.995, 0.78, 0.15 + (v - 0.22) / 0.28 * 0.265)
            elif s < 0.22 and v > 0.5:                                  # white paint -> red
                r, g, b = hsv(0.995, 0.78, 0.35 + 0.65 * min(1.0, (v - 0.45) / 0.5))
            px[x, y] = (r, g, b, 255)
    f = f.transpose(Image.FLIP_LEFT_RIGHT)                              # nose to the right
    bb = f.getbbox()
    foot.append(bb[3]); cx.append((bb[0] + bb[2]) // 2)
    res.paste(f, (i * 256, 0))
res.save(out, format="PNG")
print('foot =', foot); print('cx =', cx)
