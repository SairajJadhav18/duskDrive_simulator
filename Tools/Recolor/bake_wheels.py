"""Turns the two wheel pictures in car.bytes (front in cell 0, rear in cell 1) through 16 steps, so the intro car's wheels roll smoothly.
Only the rim turns: the tyre and the bit of wheel arch around it stay as they are, so nothing wobbles.
Usage: python3 bake_wheels.py Assets/Resources/Intro/car.bytes Assets/Resources/Intro/wheels.bytes"""
import sys, math
from PIL import Image
N, S, TOP, R, K = 16, 32, 102, 9.6, 8
car = Image.open(sys.argv[1]).convert('RGBA'); out = Image.new('RGBA', (S * N, S * 2))
for r in range(2):
    c = car.crop((r * S, TOP, r * S + S, TOP + S)); p = c.load()
    cx, cy = 17.0, 16.5
    for _ in range(4):                                     # the hub: the middle of the bright rim
        q = [(x + .5, y + .5) for y in range(S) for x in range(S) if p[x, y][3] > 200 and min(p[x, y][:3]) > 95 and math.hypot(x + .5 - cx, y + .5 - cy) < 10]
        cx, cy = (min(a for a, _ in q) + max(a for a, _ in q)) / 2, (min(b for _, b in q) + max(b for _, b in q)) / 2
    print('hub', cx, cy)
    base = Image.new('RGBA', (S, S), (34, 26, 32, 255)); base.alpha_composite(c); big = base.resize((S * K, S * K), Image.NEAREST)
    for i in range(N):
        f = c.copy()
        if i:
            t = big.rotate(-360 * i / N, Image.BICUBIC, center=(cx * K, cy * K)).resize((S, S), Image.BOX); w, g = f.load(), t.load()
            for y in range(S):
                for x in range(S):
                    if math.hypot(x + .5 - cx, y + .5 - cy) < R: w[x, y] = g[x, y][:3] + (255,)
        out.paste(f, (i * S, r * S))
out.save(sys.argv[2], 'PNG', optimize=True)
