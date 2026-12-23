"""Recolours the default racecar sheets (rally_coupe_redemoinho) from white with red stripes to
red body with yellow stripes. Usage: python3 -I recolor_racecar.py <in.png> <out.png>
The originals stay in git history (commit before 'Recolour racecar'); re-run on those to compare."""
import sys, colorsys
from PIL import Image
src, dst = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGBA')
px = im.load()
def hsv(h, s, v): return tuple(int(round(max(0, min(1, c)) * 255)) for c in colorsys.hsv_to_rgb(h % 1, s, v))
for y in range(im.height):
    for x in range(im.width):
        r, g, b, a = px[x, y]
        if a < 8: continue
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        if s > 0.45 and (h < 0.04 or h > 0.94) and v > 0.4:          # old red stripes and wing -> yellow-orange
            r2, g2, b2 = hsv(0.125 if v > 0.75 else 0.09, 0.9, v)
            px[x, y] = (r2, g2, b2, a)
        elif s < 0.22 and v > 0.5:                                    # white paint -> red, keeping the shading
            r2, g2, b2 = hsv(0.995, 0.78, 0.35 + 0.65 * min(1.0, (v - 0.45) / 0.5))
            px[x, y] = (r2, g2, b2, a)
im.save(dst)
