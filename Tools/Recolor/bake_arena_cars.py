"""Bakes the rivals' five cars for the intro, in the order MOCHI, STATIC, JUNIPER, PIXEL, NOVA (the cars they drive in the races).
  (set up Tools/CarBaker as bake_drive.py describes, then) node render.js <models> <out> arena_jobs.json (or card_jobs.json)
  python3 bake_arena_cars.py <out> arena Assets/Resources/Intro/arena_cars.bytes   parked in the arena: 448 px cells, 70 px to the metre, the car's centre on the ground at (224, 358.4)
  python3 bake_arena_cars.py <out> card Assets/Resources/Intro/card_cars.bytes     on the introduction cards: 440x300 cells, 1:1 at 1080p, the ground at y = 292
No shadow is baked in."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'CarBaker'))
from pixel import smooth
from PIL import Image
IDS = ['rally_coupe_basalto', 'rally_convertible_procela', 'rally_pickup_tabuleiro', 'rally_hatchback_vendaval', 'rally_convertible_fornalha']
src, kind, dst = sys.argv[1:4]
N, top, H = (448, 0, 448) if kind == 'arena' else (440, 60, 300)
s = Image.new('RGBA', (N * 5, H))
for i, n in enumerate(IDS):
    f = smooth(Image.open(os.path.join(src, f'{n}_{kind}_0.png')), N).convert('RGBA')
    q = f.load()
    for y in range(N):
        for x in range(N):
            r, g, b, a = q[x, y]
            if a < 110: q[x, y] = (0, 0, 0, 0); continue
            if i in (0, 2) and max(r, g, b) < 90: r, g, b = int(r * 1.1 + 4), int(g * 1.1 + 4), int(b * 1.15 + 8)      # lift the two black cars off the dark background
            q[x, y] = (r, g, b, 255)
    s.paste(f.crop((0, top, N, top + H)), (i * N, 0)); print(n, f.getbbox())
s.save(dst, 'PNG', optimize=True)
