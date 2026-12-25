"""Draws the five rival drivers who wait on the podium in the intro's arena (our own art, no outside sources).
Usage: python3 make_rivals.py Assets/Resources/Intro/rivals.bytes [preview.png]
One row per driver (MOCHI, STATIC, JUNIPER, PIXEL, NOVA), six 48x76 frames: 0 standing, 1 breathing in, 2 blinking, 3-5 a small move of their own.
The suit is the colour of the driver's name tag in the races, the trim comes from their car."""
import sys
from PIL import Image
W, H, N = 48, 76, 6
INK = (28, 16, 48)
def mix(c, d, k): return tuple(int(c[i] + (d[i] - c[i]) * k) for i in range(3))
def dk(c, k=0.35): return mix(c, (30, 12, 50), k)
def lt(c, k=0.35): return mix(c, (255, 250, 235), k)

class F:
    def __init__(s): s.p = {}
    def px(s, x, y, c):
        if 0 <= x < W and 0 <= y < H: s.p[(int(x), int(y))] = c
    def r(s, x, y, w, h, c):
        for yy in range(int(y), int(y + h)):
            for xx in range(int(x), int(x + w)): s.px(xx, yy, c)
    def ball(s, cx, cy, rx, ry, c, shade=True, part=lambda x, y: True):
        for y in range(H):
            for x in range(W):
                u, v = (x + .5 - cx) / rx, (y + .5 - cy) / ry
                if u * u + v * v <= 1 and part(x, y):
                    k = u * .6 + v * .8
                    s.px(x, y, c if not shade else (lt(c, .3) if k < -.62 else (dk(c, .3) if k > .55 else c)))
    def limb(s, pts, w, c):
        """A sleeve or a leg along the points, lit from the left."""
        for a, b in zip(pts, pts[1:]):
            n = int(max(abs(a[0] - b[0]), abs(a[1] - b[1])) * 2) + 1
            for i in range(n + 1):
                x, y = a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n
                for dy in range(w):
                    for dx in range(w):
                        if w >= 5 and (dx in (0, w - 1)) and (dy in (0, w - 1)): continue
                        s.px(x - w / 2 + dx, y - w / 2 + dy, lt(c, .22) if dx == 0 else (dk(c, .32) if dx >= w - 2 else c))
    def out(s):
        im = Image.new('RGBA', (W, H)); q = im.load()
        for (x, y) in s.p:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if (x + dx, y + dy) not in s.p and 0 <= x + dx < W and 0 <= y + dy < H: q[x + dx, y + dy] = INK + (255,)
        for (x, y), c in s.p.items(): q[x, y] = tuple(c) + (255,)
        return im

def part_line(f, x, y0, y1, c):
    for y in range(y0, y1): f.px(x, y, c)

def legs(f, suit, trim, boot, wide=0, hip=48, w=7):
    for sd in (-1, 1):
        cx = 24 + sd * (4.5 + wide)
        f.limb([(24 + sd * 3.5, hip), (cx, 59), (cx, 68)], w, suit)
        f.r(cx + (2 if sd > 0 else -3), 51, 1, 16, trim)                      # a stripe down the outside
        f.r(cx - 4 + (0 if sd > 0 else -1), 68, 9, 5, boot); f.r(cx - 4 + (0 if sd > 0 else -1), 68, 9, 1, lt(boot)); f.r(cx - 4 + (0 if sd > 0 else -1), 72, 9, 1, (235, 235, 240))

def torso(f, suit, trim, up, w=17, belly=0):
    x0 = 24 - w // 2
    for y in range(28 - up, 50):
        t = (y - 28 + up) / 22
        hw = w / 2 + (belly * (1 - abs(t - .7) * 1.6) if belly else -1.2 * (1 - abs(t - .1)) * (t > .4))
        if y < 30 - up: hw -= 2
        for x in range(int(round(24 - hw)), int(round(24 + hw))):
            f.px(x, y, lt(suit, .25) if x < 24 - hw + 2 else (dk(suit, .32) if x > 24 + hw - 4 else suit))
    f.r(x0 + 2, 46, w - 4 + belly // 2, 3, INK); f.r(23, 46, 3, 3, (240, 220, 140))             # belt and buckle
    part_line(f, 24, 31 - up, 46, dk(suit, .45))                              # zip
    f.r(21, 27 - up, 7, 3, trim); f.r(21, 27 - up, 7, 1, lt(trim))            # collar
    f.r(17, 34 - up, 5, 3, (250, 246, 236)); f.r(18, 35 - up, 3, 1, trim)     # badge

def head(f, skin, up, dx=0, dy=0, rx=7.2, ry=7.8):
    f.r(22 + dx // 2, 24 - up, 5, 5, dk(skin, .22))
    f.ball(24 + dx, 18 - up + dy, rx, ry, skin)
    return 24 + dx, 18 - up + dy

def face(f, hx, hy, blink, mouth='smile', brow=None, eye=(40, 26, 60)):
    for sd in (-1, 1):
        ex = hx + sd * 3 - (1 if sd > 0 else 0) + (0 if sd > 0 else -1)
        if blink: f.r(ex, hy + 1, 2, 1, dk((200, 130, 100), .3))
        else: f.r(ex, hy - 1, 2, 3, eye); f.px(ex, hy - 1, (255, 255, 255))
        if brow: f.r(ex - (1 if sd < 0 else 0), hy - 3 + (0 if brow == 'flat' else 0), 3, 1, brow if isinstance(brow, tuple) else INK)
    if mouth == 'smile': f.r(hx - 2, hy + 4, 4, 1, (150, 60, 60)); f.px(hx - 3, hy + 3, (150, 60, 60)); f.px(hx + 2, hy + 3, (150, 60, 60))
    elif mouth == 'grin': f.r(hx - 3, hy + 3, 6, 2, (255, 255, 255)); f.r(hx - 3, hy + 5, 6, 1, (150, 60, 60))
    elif mouth == 'smirk': f.r(hx - 1, hy + 4, 4, 1, (150, 60, 60)); f.px(hx + 3, hy + 3, (150, 60, 60))
    else: f.r(hx - 2, hy + 4, 4, 1, (130, 60, 60))

def glove(f, x, y, c): f.ball(x, y, 2.9, 2.9, c)

def mochi(k):       # the champion: broad and calm, two hair buns, arms folded; now and then a slow nod
    f = F(); up = 1 if k in (1, 4) else 0; suit, trim, skin, hair = (6, 200, 150), (245, 145, 40), (246, 205, 172), (58, 36, 52)
    nod = {3: 1, 4: 2, 5: 1}.get(k, 0)
    legs(f, suit, trim, (45, 45, 58), wide=1, w=8)
    torso(f, suit, trim, up, w=21, belly=2)
    f.ball(16, 9 - up + nod, 4.4, 4.4, hair); f.ball(32, 9 - up + nod, 4.4, 4.4, hair)
    hx, hy = head(f, skin, up, dy=nod, rx=8.4, ry=8)
    f.ball(hx, hy - 1.5, 8.8, 7.8, hair, part=lambda x, y: y < hy - 3 or abs(x + .5 - hx) > 7 and y < hy + 2)
    face(f, hx, hy, k == 2, 'smirk', INK); f.px(hx - 6, hy + 2, (240, 150, 140)); f.px(hx + 5, hy + 2, (240, 150, 140))
    f.limb([(13, 32 - up), (11, 38 - up), (17, 41 - up)], 6, suit); f.limb([(35, 32 - up), (37, 38 - up), (31, 41 - up)], 6, suit)
    f.limb([(15, 41 - up), (31, 39 - up)], 5, suit); f.limb([(33, 42 - up), (18, 42 - up)], 5, dk(suit, .12))
    glove(f, 32, 38 - up, (250, 246, 236)); glove(f, 16.5, 43 - up, (250, 246, 236))
    return f

def static(k):      # lanky, electric-blue suit and shocked yellow hair, headphones on, bobbing to his own beat
    f = F(); beat = {3: 1, 4: 2, 5: 1}.get(k, 0); up = 1 if k == 1 else 0; suit, trim, skin, hair = (60, 170, 240), (245, 135, 35), (232, 178, 140), (255, 226, 70)
    legs(f, suit, trim, (240, 240, 246), w=6)
    torso(f, suit, trim, up, w=15)
    dx = {3: 1, 4: 2, 5: 1}.get(k, 0)
    hx, hy = head(f, skin, up, dx=dx, dy=beat, rx=6.6, ry=7.6)
    f.ball(hx, hy - 6, 9.2, 6.6, hair, part=lambda x, y: y < hy - 2)
    for sx, l, lean in ((-7, 5, -5), (6, 5, 5), (-4, 6, -4), (4, 6, 5), (0, 7, 3)):
        for i in range(l):
            w = max(1, int(8 * (1 - i / l)) + 1)
            f.r(hx + sx + lean * i / l - w / 2, hy - 9 + abs(sx) // 2 - i, w, 1, dk(hair, .22) if sx > 3 else (lt(hair) if sx < -3 else hair))
    for i in range(-8, 9): f.r(hx + i, hy - 4 - int((64 - i * i) ** .5 * .3), 1, 2, (235, 70, 80))      # headphone band
    f.r(hx - 9, hy - 3, 3, 7, (235, 70, 80)); f.r(hx + 6, hy - 3, 3, 7, (190, 45, 60))
    face(f, hx, hy, k == 2 or k == 4, 'smile')
    f.limb([(17, 32 - up), (14, 39), (15, 46 + (beat > 1))], 5, suit); glove(f, 15, 48 + (beat > 1), (45, 45, 58))
    f.limb([(31, 32 - up), (35, 38 - up), (32, 33 - beat), (33 + dx, 25 + beat)], 5, suit); glove(f, 33 + dx, 23 + beat, (45, 45, 58))     # one hand on the headphones
    return f

def juniper(k):     # pink-red suit, a long ginger plait and freckles, waving at him
    f = F(); up = 1 if k == 1 else 0; suit, trim, skin, hair = (239, 71, 111), (255, 250, 240), (250, 214, 184), (214, 98, 40)
    legs(f, suit, trim, (110, 66, 44), w=6)
    f.ball(24, 20 - up, 8.6, 9.4, hair)
    torso(f, suit, trim, up, w=15)
    for i in range(9): f.ball(16.5 - (i % 2) * .6, 25 + i * 2.6 - up, 2.6 - i * .1, 2, hair if i % 2 else dk(hair, .18), shade=False)       # the plait over her shoulder
    f.r(15, 47 - up, 4, 2, (6, 200, 150))
    hx, hy = head(f, skin, up, dx=(1 if k in (3, 4, 5) else 0), rx=6.9, ry=7.6)
    f.ball(hx, hy - 2.5, 7.8, 6.6, hair, part=lambda x, y: y < hy - 3 or (x < hx - 5 and y < hy + 3) or (x > hx + 4 and y < hy + 1))
    f.r(hx - 2, hy - 4, 5, 1, hair); f.r(hx - 5, hy - 6, 11, 2, (255, 250, 240))                                 # headband
    face(f, hx, hy, k == 2, 'grin' if k >= 3 else 'smile', eye=(30, 110, 70))
    for x in (-5, -3, 3, 4): f.px(hx + x, hy + 2, (222, 150, 110))
    f.limb([(17, 33 - up), (13, 39 - up), (18, 44)], 5, suit); glove(f, 18, 45, (255, 250, 240))                                     # hand on her hip
    if k >= 3:
        wx = {3: 39, 4: 42, 5: 36}[k]
        f.limb([(31, 32), (37, 28), (wx, 17)], 5, suit); glove(f, wx, 14, (255, 250, 240)); f.r(wx - 2, 9, 1, 3, (255, 250, 240)); f.r(wx, 8, 1, 4, (255, 250, 240)); f.r(wx + 2, 9, 1, 3, (255, 250, 240))
    else: f.limb([(31, 32 - up), (34, 39 - up), (34, 45)], 5, suit); glove(f, 34, 47, (255, 250, 240))
    return f

def pixel(k):       # the smallest: yellow suit, green cap, huge glasses, helmet under one arm, bouncing on her toes
    f = F(); hop = {3: 1, 4: 2, 5: 1}.get(k, 0); up = 1 if k == 1 else 0; suit, trim, skin, hair = (255, 205, 80), (40, 160, 86), (150, 98, 68), (40, 28, 40)
    g = F()
    legs(g, suit, trim, (40, 160, 86), hip=52, w=6)
    torso(g, suit, trim, up, w=15)
    for (x, y), c in list(g.p.items()): f.p[(x, y)] = c
    f2 = F()
    f2.ball(24, 22 - up, 9.4, 8, hair)
    hx, hy = head(f2, skin, up, dy=2, rx=7.6, ry=7.6)
    f2.ball(hx, hy - 2.5, 8.6, 7.4, (40, 160, 86), part=lambda x, y: y < hy - 3); f2.r(hx - 9, hy - 4, 20, 2, (28, 120, 62)); f2.r(hx - 1, hy - 8, 3, 3, (255, 250, 240))
    face(f2, hx, hy + 1, k == 2, 'grin')
    for sd in (-1, 1):
        c = hx + sd * 4
        for yy in range(-3, 4):
            for xx in range(-3, 4):
                if max(abs(xx), abs(yy)) == 3 and abs(xx) + abs(yy) < 6: f2.px(c + xx - (sd > 0), hy + yy + 1, (240, 246, 255))
        if k == 5: f2.r(c - 2, hy - 1, 4, 5, (190, 236, 255))                                     # the lenses catch the light
    f2.limb([(17, 33 - up), (13, 38 - up), (14, 43)], 5, suit)
    f2.limb([(31, 33 - up), (36, 38 - up), (35, 43)], 5, suit); f2.ball(37, 43, 6.8, 6.4, (250, 250, 252)); f2.r(31, 41, 9, 4, (60, 70, 110)); f2.r(32, 41, 4, 1, (160, 210, 250)); f2.r(31, 37, 13, 2, (40, 160, 86))
    glove(f2, 14, 45, (250, 246, 236)); glove(f2, 36, 48, (250, 246, 236))
    f.p.update(f2.p)
    o = F()                                                                      # shorter than the others: take three rows out of the legs, then hop
    for (x, y), c in f.p.items():
        yy = y if y > 62 else (None if y > 57 else y + 5)
        if yy is not None: o.p[(x, yy - hop)] = c
    return o

def nova(k):        # violet suit, silver afro and star shades; a cool lean, then two fingers to the brow
    f = F(); up = 1 if k == 1 else 0; suit, trim, skin, hair = (168, 92, 232), (250, 170, 60), (112, 70, 52), (214, 218, 236)
    legs(f, suit, trim, (250, 170, 60), wide=0, w=6)
    f.r(33, 66, 5, 0, suit)
    torso(f, suit, trim, up, w=16)
    dx = -1 if k in (3, 4, 5) else 0
    f.ball(24 + dx, 14 - up, 11.6, 10.6, hair)
    for i in range(26): f.px(24 + dx - 9 + (i * 7) % 19, 6 - up + (i * 5) % 9, (240, 242, 252) if i % 2 else (176, 180, 206))
    hx, hy = head(f, skin, up, dx=dx, dy=1, rx=6.7, ry=7.4)
    f.ball(hx, hy - 6, 7.6, 3.6, hair, shade=False)
    f.r(hx - 6, hy - 1, 12, 4, (250, 170, 60)); f.r(hx - 5, hy, 4, 2, (60, 30, 80)); f.r(hx + 1, hy, 4, 2, (60, 30, 80)); f.px(hx - 5, hy, (255, 240, 210)); f.px(hx + 1, hy, (255, 240, 210))
    if k == 2: f.px(hx - 4, hy, (255, 255, 255)); f.px(hx + 2, hy, (255, 255, 255))                   # a glint instead of a blink
    f.r(hx - 2, hy + 5, 5, 1, (220, 150, 140))
    f.limb([(31, 33 - up), (36, 39 - up), (31, 45)], 5, suit); glove(f, 30.5, 46, (45, 45, 58))
    if k >= 3:
        ox = {3: 13, 4: 10, 5: 12}[k]; oy = {3: 17, 4: 13, 5: 15}[k]
        f.limb([(17, 33), (10, 30), (ox, oy + 3)], 5, suit); glove(f, ox + .5, oy, (45, 45, 58)); f.r(ox + 1, oy - 5, 1, 4, (45, 45, 58)); f.r(ox + 3, oy - 5, 1, 4, (45, 45, 58))
    else: f.limb([(17, 33 - up), (14, 40 - up), (14, 46)], 5, suit); glove(f, 14, 48, (45, 45, 58))
    return f

sheet = Image.new('RGBA', (W * N, H * 5))
for r, fn in enumerate((mochi, static, juniper, pixel, nova)):
    for k in range(N): sheet.paste(fn(k).out(), (k * W, r * H))
sheet.save(sys.argv[1], 'PNG', optimize=True)
if len(sys.argv) > 2:
    p = Image.new('RGB', (W * N, H * 5), (52, 44, 74)); p.paste(sheet, (0, 0), sheet); p.resize((W * N * 4, H * 5 * 4), 0).save(sys.argv[2])
