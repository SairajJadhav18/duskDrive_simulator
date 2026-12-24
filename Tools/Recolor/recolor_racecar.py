"""Recolours the default racecar (rally_coupe_redemoinho) from white with red stripes to a red body with yellow stripes.
Usage: python3 recolor_racecar.py <in.png> <out.png>   (run it on a sheet fresh from bake.py, never twice)
bake_drive.py uses red() for the intro's turning frames."""
import sys, colorsys
from PIL import Image

def hsv(h, s, v): return tuple(int(round(max(0, min(1, c)) * 255)) for c in colorsys.hsv_to_rgb(h % 1, s, v))

def red(im, hard=False):
    """hard: drop half-transparent pixels, for sprites drawn over a moving background."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a < 8 or (hard and a <= 110): px[x, y] = (0, 0, 0, 0); continue
            if hard: a = 255
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if 0.58 < h < 0.72 and s > 0.6:                                          # rims are baked in blue so they can be told from the paint: back to silver
                c = int(min(1, v * 0.95 + 0.06) * 255); r, g, b = c, c, min(255, c + 8)
            elif s > 0.55 and v > 0.97 and (h < 0.03 or h > 0.96): pass                # neon tail lamps stay red
            elif s > 0.45 and (h < 0.04 or h > 0.94) and v > 0.4: r, g, b = hsv(0.125 if v > 0.75 else 0.09, 0.9, v)    # red stripes -> yellow-orange
            elif s < 0.22 and 0.22 < v <= 0.5: r, g, b = hsv(0.995, 0.78, 0.15 + (v - 0.22) / 0.28 * 0.265)              # shaded white paint -> dark red
            elif s < 0.22 and v > 0.5: r, g, b = hsv(0.995, 0.78, 0.35 + 0.65 * min(1.0, (v - 0.45) / 0.5))              # white paint -> red
            px[x, y] = (r, g, b, a)
    return im

if __name__ == '__main__':
    red(Image.open(sys.argv[1]).convert('RGBA')).save(sys.argv[2], 'PNG', optimize=True)
