"""Bakes the ending's turn-away frames of the garage racecar (red livery) for the intro.
Renders low, near eye-level views (pitch 24 side-on, the same as the parked car, dropping to 7 by 45 degrees) so the tail, wing, rear window and wheels read, not the roof.
  1. git clone https://github.com/kayquer/rally-cars-low-poly-3d-models.git /tmp/carpack
  2. cp -r Tools/CarBaker /tmp/cb && cd /tmp/cb && npm install three && node render.js /tmp/carpack/models /tmp/cb/out drive_jobs.json
  3. python3 -I bake_drive.py /tmp/cb/out Assets/Resources/Intro/drive.bytes
49 frames in a 7x7 grid: 29 from the side view (yaw 90, nose right) to 20 in 2.5 degree steps, then every degree to straight on from behind.
Every frame shares one pivot (the car's centre on the ground, at pixel 128, 204.8), so the car turns about a fixed point and never hops between frames."""
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, '..', 'CarBaker')]
from pixel import smooth
from PIL import Image
src, out = sys.argv[1:3]
COLS, ROWS = 7, 7
N = COLS * ROWS
from recolor_racecar import red
res = Image.new('RGBA', (256 * COLS, 256 * ROWS), (0, 0, 0, 0))
for i in range(N):
    f = smooth(Image.open(os.path.join(src, f'rally_coupe_redemoinho_drv_{i}.png')), 256).convert('RGBA')
    f = red(f, hard=True)
    res.paste(f, ((i % COLS) * 256, (i // COLS) * 256))
res.save(out, format="PNG")
