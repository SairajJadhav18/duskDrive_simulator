"""Bakes the rivals' five parked cars for the intro's arena, in the order MOCHI, STATIC, JUNIPER, PIXEL, NOVA (the cars they drive in the races).
  (set up Tools/CarBaker as bake_drive.py describes, then) node render.js <models> <out> arena_jobs.json
  python3 bake_arena_cars.py <out> Assets/Resources/Intro/arena_cars.bytes
One row of 448 px cells, 70 px to the metre, the car's centre on the ground at (224, 358.4). No shadow is baked in."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'CarBaker'))
from pixel import smooth
from PIL import Image
IDS = ['rally_coupe_basalto', 'rally_convertible_procela', 'rally_pickup_tabuleiro', 'rally_hatchback_vendaval', 'rally_convertible_fornalha']
s = Image.new('RGBA', (448 * 5, 448))
for i, n in enumerate(IDS):
    f = smooth(Image.open(os.path.join(sys.argv[1], f'{n}_arena_0.png')), 448).convert('RGBA')
    q = f.load()
    for y in range(448):
        for x in range(448):
            r, g, b, a = q[x, y]
            if a < 110: q[x, y] = (0, 0, 0, 0); continue
            if i in (0, 2) and max(r, g, b) < 90: r, g, b = int(r * 1.1 + 4), int(g * 1.1 + 4), int(b * 1.15 + 8)      # lift the two black cars off the dark arena
            q[x, y] = (r, g, b, 255)
    s.paste(f, (i * 448, 0))
s.save(sys.argv[2], 'PNG', optimize=True)
