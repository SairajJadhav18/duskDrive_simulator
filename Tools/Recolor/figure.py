"""A jointed, high-resolution character for the intro: our own drawing, posed by joints and rendered at any size.
Units: 1 = one dot of the old 64x128 hero sprite. y grows down, the sand is y=0, x=0 is under the hips, he faces right."""
import math
import numpy as np
import skia
from PIL import Image

def col(h, a=255): return skia.Color((h >> 16) & 255, (h >> 8) & 255, h & 255, a)
def mix(a, b, k): return sum(int(round(((a >> s) & 255) * (1 - k) + ((b >> s) & 255) * k)) << s for s in (16, 8, 0))
LINE = 0x2a1220
LIGHT = (0.55, -0.85)                                 # light from above and in front

class Pal:
    """base, shade, highlight for each material"""
    skin = (0xffc49c, 0xdd8a6c, 0xffe3c6)
    hair = (0xf7dc3e, 0xc88f1c, 0xfff6a0)
    pants = (0x9a3428, 0x641a1e, 0xc4523a)
    shoe = (0xf4f1ea, 0xaaa6b8, 0xffffff)
    sash = (0x2f9a4c, 0x1a5f3c, 0x62c86a)
    stripes = (0xe3342b, 0xff8a22, 0xffd23a)
    band = (0xd8322c, 0x8a1c26, 0xff6a50)
    eye = 0x2f8f5a

def vec(a, l): return (math.cos(math.radians(a)) * l, math.sin(math.radians(a)) * l)
def add(p, q): return (p[0] + q[0], p[1] + q[1])
def lerp(p, q, k): return (p[0] + (q[0] - p[0]) * k, p[1] + (q[1] - p[1]) * k)
def ang(p, q): return math.degrees(math.atan2(q[1] - p[1], q[0] - p[0]))

def ik(a, b, l1, l2, side):
    """the joint between a and b for two bones; side +1/-1 picks which way it bends"""
    d = max(1e-3, math.hypot(b[0] - a[0], b[1] - a[1]))
    if d > (l1 + l2) * 0.999:
        b = lerp(a, b, (l1 + l2) * 0.999 / d); d = (l1 + l2) * 0.999
    c = max(-1, min(1, (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)))
    t = ang(a, b) + side * math.degrees(math.acos(c))
    return add(a, vec(t, l1)), b

def spline(pts, n=10):
    P = [np.array(p, float) for p in pts]
    P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]
    out = []
    for i in range(1, len(P) - 2):
        for s in range(n):
            t = s / n; a, b, c, d = P[i - 1:i + 3]
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    out.append(P[-2]); return out

def tube(pts, wl, wr=None, n=10, caps=True):
    """a limb or lock of hair: a smooth centre line with a half-width at every point (left and right may differ)"""
    wr = wr or wl
    q = spline([(p[0], p[1], a, b) for p, a, b in zip(pts, wl, wr)], n)
    L, R = [], []
    for i, p in enumerate(q):
        d = q[min(i + 1, len(q) - 1)][:2] - q[max(i - 1, 0)][:2]; d = d / (np.hypot(*d) + 1e-6); nrm = np.array([d[1], -d[0]])
        L.append(p[:2] + nrm * max(0, p[2])); R.append(p[:2] - nrm * max(0, p[3]))
    path = skia.Path(); pts2 = L + R[::-1]
    path.addPoly([skia.Point(float(x), float(y)) for x, y in pts2], True)
    if caps and wl[0] > 1.2: path.addCircle(*map(float, pts[0]), float(min(wl[0], wr[0])))
    if caps and wl[-1] > 1.2: path.addCircle(*map(float, pts[-1]), float(min(wl[-1], wr[-1])))
    return skia.Simplify(path) if hasattr(skia, 'Simplify') else path

def blob(pts, closed=True):
    """a smooth closed outline through the points; a point (x, y, 1) is a sharp corner"""
    n = len(pts); path = skia.Path(); path.moveTo(pts[0][0], pts[0][1])
    def tan(i):
        if len(pts[i]) > 2: return (0, 0)
        a, b = pts[i - 1], pts[(i + 1) % n]; return ((b[0] - a[0]) / 6, (b[1] - a[1]) / 6)
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]; ta, tb = tan(i), tan((i + 1) % n)
        path.cubicTo(a[0] + ta[0], a[1] + ta[1], b[0] - tb[0], b[1] - tb[1], b[0], b[1])
    path.close(); return path

class Fig:
    def __init__(s, canvas, pal=Pal, lw=0.42): s.c, s.p, s.lw = canvas, pal, lw
    def fill(s, path, c, a=255): s.c.drawPath(path, skia.Paint(AntiAlias=True, Color=col(c, a)))
    def line(s, pts, c, w, a=255, curve=True):
        path = skia.Path(); q = spline(pts, 6) if curve and len(pts) > 2 else pts
        path.moveTo(float(q[0][0]), float(q[0][1])); [path.lineTo(float(x[0]), float(x[1])) for x in q[1:]]
        s.c.drawPath(path, skia.Paint(AntiAlias=True, Color=col(c, a), Style=skia.Paint.kStroke_Style, StrokeWidth=w, StrokeCap=skia.Paint.kRound_Cap, StrokeJoin=skia.Paint.kRound_Join))
    def outline(s, path, c=LINE, w=None):
        s.c.drawPath(path, skia.Paint(AntiAlias=True, Color=col(c), Style=skia.Paint.kStroke_Style, StrokeWidth=(w or s.lw) * 2, StrokeJoin=skia.Paint.kRound_Join))
    def part(s, path, mat, off=1.3, hi=0.55, line=None, inside=None, dim=0.0, edge=True):
        """one cel-shaded piece: ink line, shadow, lit area, rim of light, then details clipped to it"""
        b, d, h = [mix(m, 0x3a1838, dim) for m in mat]
        if edge: s.outline(path, line if line is not None else mix(d, LINE, 0.72))
        s.fill(path, d)
        s.c.save(); s.c.clipPath(path, doAntiAlias=True)
        up = skia.Path(path); up.offset(LIGHT[0] * off, LIGHT[1] * off); s.fill(up, b)
        if hi:
            rim = skia.Path(path); rim.offset(-LIGHT[0] * hi, -LIGHT[1] * hi)
            s.c.save(); s.c.clipPath(rim, skia.ClipOp.kDifference, True); s.fill(path, h); s.c.restore()
        if inside: inside()
        s.c.restore()
    def at(s, x, y, a=0, flip=False): s.c.save(); s.c.translate(x, y); s.c.rotate(a); s.c.scale(1, -1 if flip else 1)
    def pop(s): s.c.restore()

    # ---- hair: locks that taper to a point, each with its own shade and strands ----
    def lock(s, a, m, b, w, mat=None, dim=0.0):
        mat = mat or s.p.hair
        path = tube([a, lerp(a, m, 0.6), m, b], [w * 0.35, w, w * 0.85, 0.02])
        def strands():
            s.line([a, m, lerp(m, b, 0.8)], mix(mat[1], 0x3a1838, dim), w * 0.22)
            q = (LIGHT[0] * w * 0.45, LIGHT[1] * w * 0.45)
            s.line([add(a, q), add(m, q), lerp(add(m, q), b, 0.6)], mix(mat[2], 0x3a1838, dim), w * 0.2)
        s.part(path, mat, w * 0.7, 0, inside=strands, dim=dim)

    # ---- hands, along the forearm (x forward) ----
    def hand(s, kind, x, y, a, flip=False, dim=0.0, skin=None):
        k = skin or s.p.skin; dk = mix(mix(k[1], 0x3a1838, dim), LINE, 0.35)
        s.at(x, y, a, flip)
        if kind == 'fist':
            s.part(blob([(-0.6, -1.5), (1.4, -2.1), (3.4, -1.8), (4.1, -0.2), (3.7, 1.6), (1.6, 2.1), (-0.5, 1.5)]), k, 0.9, 0.35, dim=dim)
            for i in range(3): s.line([(2.3, -1.0 + i * 0.95), (3.8, -0.9 + i * 0.9)], dk, 0.28)
            s.part(blob([(0.4, -0.9), (1.8, -1.3), (2.7, -0.5), (2.2, 0.4), (0.8, 0.4)]), k, 0.5, 0.25, dim=dim)
        elif kind == 'open':
            for i, (yy, ln, an) in enumerate([(1.3, 2.7, 16), (0.5, 3.3, 5), (-0.4, 3.4, -5), (-1.2, 2.9, -15)]):
                e = add((2.4, yy), vec(an, ln)); s.part(tube([(1.6, yy * 0.8), lerp((2.4, yy), e, 0.5), e], [0.62, 0.62, 0.42]), k, 0.35, 0, dim=dim)
            s.part(blob([(-0.7, -1.4), (1.4, -1.9), (3.0, -1.6), (3.3, 0), (2.8, 1.7), (1.0, 1.9), (-0.7, 1.4)]), k, 0.8, 0.3, dim=dim)
            s.part(tube([(0.6, -1.2), (1.9, -2.5), (3.0, -3.2)], [0.85, 0.7, 0.45]), k, 0.4, 0.2, dim=dim)
        elif kind == 'point':
            s.part(tube([(2.4, -1.0), (4.6, -1.1), (6.6, -1.1)], [0.8, 0.68, 0.5]), k, 0.35, 0.2, dim=dim)
            s.part(blob([(-0.6, -1.5), (1.4, -2.0), (3.2, -1.7), (3.6, 0), (3.2, 1.6), (1.4, 2.0), (-0.5, 1.5)]), k, 0.8, 0.3, dim=dim)
            for i in range(2): s.line([(2.0, 0.0 + i * 0.95), (3.3, 0.0 + i * 0.9)], dk, 0.28)
        elif kind == 'thumb':
            s.part(tube([(1.0, -1.4), (1.3, -3.2), (1.5, -4.6)], [0.95, 0.8, 0.6]), k, 0.4, 0.2, dim=dim)
            s.part(blob([(-0.6, -1.5), (1.4, -2.0), (3.2, -1.7), (3.7, 0), (3.2, 1.7), (1.4, 2.1), (-0.5, 1.5)]), k, 0.8, 0.3, dim=dim)
            for i in range(3): s.line([(2.0, -0.8 + i * 0.95), (3.4, -0.7 + i * 0.9)], dk, 0.28)
        else:                                                  # relaxed, fingers curled a little
            for i, (yy, ln) in enumerate([(1.1, 2.0), (0.4, 2.7), (-0.4, 2.9), (-1.1, 2.4)]):
                b = (2.2, yy * 0.9); m = add(b, (ln * 0.55, 0.1)); e = add(m, (ln * 0.4, 0.75)); s.part(tube([b, m, e], [0.62, 0.6, 0.42]), k, 0.35, 0, dim=dim)
            s.part(blob([(-0.7, -1.3), (1.2, -1.8), (2.7, -1.5), (3.0, 0), (2.6, 1.5), (1.0, 1.7), (-0.7, 1.3)]), k, 0.8, 0.3, dim=dim)
            s.part(tube([(0.6, 0.7), (1.8, 1.7), (3.0, 2.2)], [0.8, 0.66, 0.45]), k, 0.4, 0.2, dim=dim)
        s.pop()

    # ---- arm and leg ----
    def arm(s, sh, el, wr, kind='relax', flip=False, dim=0.0, hand=True, wrap=True):
        k = s.p.skin; fa = ang(el, wr); L = math.hypot(wr[0] - el[0], wr[1] - el[1])
        path = tube([sh, lerp(sh, el, 0.45), el, lerp(el, wr, 0.35), wr], [2.7, 2.75, 2.05, 2.5, 1.45])
        def inside():
            d = mix(mix(k[1], 0x3a1838, dim), LINE, 0.25)
            m = lerp(sh, el, 0.72); s.line([add(m, vec(fa + 90, 1.2)), add(el, vec(fa + 90, 0.4))], d, 0.3, 170)
            s.line([lerp(el, wr, 0.12), lerp(el, wr, 0.45)], d, 0.26, 120)
        s.part(path, k, 1.25, 0.5, inside=inside, dim=dim)
        if wrap:                                               # a cloth wrist wrap
            b = s.p.band; w0, w1 = lerp(el, wr, 0.74), lerp(el, wr, 0.99)
            s.part(tube([w0, w1], [2.0, 1.85], caps=False), b, 0.8, 0.35, dim=dim)
            s.line([add(lerp(w0, w1, 0.5), vec(fa + 80, 1.8)), add(lerp(w0, w1, 0.5), vec(fa - 100, 1.8))], mix(b[1], LINE, 0.2), 0.3)
        if hand: s.hand(kind, wr[0], wr[1], fa, flip, dim)
    def shoe(s, an, a, dim=0.0):
        s.at(an[0], an[1], a); m = s.p.shoe
        s.part(tube([(-0.3, -2.6), (0, 0.8)], [2.0, 2.3]), m, 0.8, 0.4, dim=dim)
        s.part(blob([(-3.0, 0.2), (-2.4, -1.2), (0.8, -1.6), (3.0, 0.2), (6.0, 1.5), (7.0, 3.0), (6.6, 4.2, 1), (-3.0, 4.0, 1), (-3.3, 2.2)]), m, 1.1, 0.5, dim=dim)
        s.part(blob([(-3.2, 3.9, 1), (6.9, 3.9, 1), (6.8, 4.8), (-3.1, 4.8)]), (0xd9a63a, 0x94601f, 0xffd87a), 0.4, 0, dim=dim)
        g = mix(m[1], LINE, 0.25)
        for i in range(3): s.line([(1.2 + i * 1.15, -0.9 + i * 0.75), (2.3 + i * 1.15, 0.6 + i * 0.55)], mix(0xd8322c, 0x3a1838, dim), 0.42)
        s.line([(-2.9, 1.4), (-0.8, 2.0), (0.6, 3.3)], g, 0.32); s.line([(4.7, 1.4), (4.9, 2.4), (4.4, 3.3)], g, 0.28)
        s.pop()
    def leg(s, hip, kn, an, fa, dim=0.0):
        p = s.p.pants; s.shoe(an, fa, dim)
        ta, ca = ang(hip, kn), ang(kn, an); bend = (ca - ta + 540) % 360 - 180
        cuff = lerp(kn, an, 0.86)
        path = tube([hip, lerp(hip, kn, 0.5), kn, lerp(kn, cuff, 0.55), cuff], [4.2, 4.7, 3.9, 4.2, 2.3], [4.2, 4.5, 4.0, 4.7, 2.3])
        def inside():
            d, h = mix(mix(p[1], LINE, 0.25), 0x3a1838, dim), mix(p[2], 0x3a1838, dim)
            for k, w in ((0.25, 3.8), (0.5, 3.0), (0.74, 2.2)):              # long folds falling from the hip
                a = add(lerp(hip, kn, k * 0.5), vec(ta - 90, 3.4 - k * 5)); s.line([a, add(lerp(hip, kn, k + 0.1), vec(ta - 90, 1.2 - k * 3)), add(lerp(hip, kn, min(1, k + 0.35)), vec(ta - 90, -w * 0.4))], d, 0.42)
            for r in (-0.9, 0.0, 0.9):                                      # creases fanning out behind the knee
                o = add(kn, vec((ta + ca) / 2 + 180 + (90 if bend > 0 else -90) * 0 + 90, 4.0)); s.line([o, add(lerp(kn, o, 0.45), vec(ca, r * 2.6)), add(kn, vec(ca, r * 3.4))], d, 0.4)
            for r in (-3.4, -1.4, 0.7, 2.6):                                 # cloth gathered into the cuff
                s.line([add(lerp(kn, cuff, 0.62), vec(ca + 90, r * 1.25)), add(lerp(kn, cuff, 0.86), vec(ca + 90, r)), add(cuff, vec(ca + 90, r * 0.55))], d, 0.4)
            s.line([add(lerp(hip, kn, 0.3), vec(ta - 90, 4.0)), add(lerp(hip, kn, 0.8), vec(ta - 90, 3.4)), add(lerp(kn, cuff, 0.3), vec(ca - 90, 3.7))], h, 0.7)
        s.part(path, p, 1.9, 0.5, inside=inside, dim=dim)
        w0, w1 = lerp(kn, an, 0.84), lerp(kn, an, 1.0)
        s.part(tube([w0, w1], [2.5, 2.3], caps=False), s.p.band, 0.6, 0.35, dim=dim)
        s.line([add(lerp(w0, w1, 0.5), vec(ca + 90, 2.2)), add(lerp(w0, w1, 0.5), vec(ca - 90, 2.2))], mix(s.p.band[1], LINE, 0.2), 0.3)

    # ---- body: x along the spine is up; drawn between hips and neck ----
    def torso(s, hip, a, chest=0.0):
        """a = lean in degrees (0 upright, + forward)"""
        s.at(hip[0], hip[1], a); r, o, y = s.p.stripes; c = chest
        body = blob([(-4.2, -0.5, 1), (-4.5, -4.5), (-5.1 - c * .3, -9), (-4.7, -13.6), (-2.6, -16.0), (2.4, -16.0), (4.6 + c * .5, -13.4), (5.4 + c, -9.8), (4.5, -5), (4.2, -0.5, 1)])
        def inside():
            wave = lambda y0, x: y0 + 0.75 * math.sin((x + 5) * 0.42) - 0.05 * x
            cols = [r, o, y]
            for i in range(9):
                y0 = -16.8 + i * 1.95; path = skia.Path(); xs = np.linspace(-7, 7.5, 16)
                path.addPoly([skia.Point(float(x), float(wave(y0, x))) for x in xs] + [skia.Point(float(x), float(wave(y0 + 2.0, x))) for x in xs[::-1]], True); s.fill(path, cols[i % 3])
            sh = skia.Path(); sh.addPath(blob([(-7, -18, 1), (-3.4, -14), (-2.6, -8), (-3.2, 1, 1), (-7, 1, 1)])); s.fill(sh, 0x5a1230, 120)        # his back is in shadow
            s.fill(blob([(-2.5, -1), (1, -3.6), (5.5, -4.2), (5, 1), (-3, 1)]), 0x5a1230, 60)
            for q in ([(3.9, -8.5), (1.8, -6.8), (-0.4, -6.4)], [(4.2, -5.6), (1.6, -3.9), (-1.6, -3.8)], [(-1.2, -13.5), (-1.9, -10.5), (-1.4, -7.8)]): s.line(q, 0x6a1a26, 0.4, 190)
            s.line([(4.6, -13), (5.0 + c, -10), (4.4, -6.5)], 0xfff0b0, 0.55, 190)
        s.part(body, (o, mix(o, LINE, 0.4), y), 1.0, 0, inside=inside, line=0x3c1020)
        s.line([(2.2, -15.8), (2.9, -11), (2.6, -6), (2.3, -1)], 0x4a1020, 0.38)                                                        # the front opening, with ties
        for yy in (-12.6, -9.0, -5.4): s.line([(1.7, yy - 0.7), (3.9, yy + 0.5)], 0xfff0c8, 0.42); s.line([(1.7, yy + 0.6), (3.9, yy - 0.6)], 0xfff0c8, 0.42)
        g = s.p.sash
        def knots(): [s.line([(-5, -1.9 + i * 1.2), (0, -1.3 + i * 1.2), (5, -1.9 + i * 1.2)], mix(g[1], LINE, 0.2), 0.32) for i in range(3)]
        s.part(blob([(-4.7, -2.4), (0, -1.9), (4.7, -2.6), (4.9, 1.6), (0, 2.2), (-4.9, 1.6)]), g, 1.0, 0.45, inside=knots)
        s.pop()
    def sash_tail(s, hip, a, sway=0.0):
        g = s.p.sash; s.at(hip[0], hip[1], a)
        s.part(tube([(2.6, 0.2), (3.4 - sway * .3, 4.0), (3.0 - sway, 8.4)], [0.9, 1.35, 1.5]), g, 0.7, 0.3)
        s.part(tube([(3.0, 0.2), (4.8 - sway * .4, 3.2), (5.2 - sway * 1.2, 6.6)], [0.9, 1.2, 1.35]), g, 0.7, 0.3)
        s.part(blob([(1.5, -1.0), (3.4, -1.4), (4.6, 0), (3.6, 1.5), (1.7, 1.2)]), g, 0.7, 0.35); s.pop()
    def shoulder(s, sh, a, dim=0.0):
        r, o, y = s.p.stripes; s.at(sh[0], sh[1], a)
        s.part(blob([(-3.5, -0.8), (-1.6, -3.0), (1.6, -3.0), (3.5, -0.6), (3.4, 1.7, 1), (1.6, 1.0), (0.2, 2.2, 1), (-1.4, 1.1), (-3.2, 1.9, 1)]), (r, 0x9a1a2a, 0xff7a58), 1.0, 0.5, dim=dim)
        s.line([(-2.9, 0.4), (-1.4, -0.3), (0.2, 0.6), (1.7, -0.3), (3.0, 0.3)], y, 0.42); s.pop()

    # ---- head: origin at the base of the neck ----
    def neck(s, p, a): s.part(tube([add(p, (-0.2, 1.8)), add(p, vec(a - 90, 3.6))], [2.5, 2.3]), s.p.skin, 2.0, 0)
    def ponytail(s, p, a, sway=0.0, lift=0.0, spread=1.0):
        s.at(p[0], p[1], a); s.at(-5.4, -13.0, sway)
        L = [((-13, -8.5), 1.7, -4.5), ((-16.5, -5), 2.0, -4), ((-9.5, 7.5), 1.7, 1), ((-13, 5.5), 2.0, 0), ((-18, -1), 2.2, -3.4), ((-16.8, 3.0), 2.3, -1.6), ((-10, -9), 1.5, -4)]
        for i, (e, w, lift_y) in enumerate(L):
            e = (e[0], e[1] * spread); m = (e[0] * 0.52, e[1] * 0.42 + lift_y * 0.55)
            s.lock((0.6, 0.3), m, e, w, dim=0.18 if i < 2 else 0.0)
        s.part(blob([(-1.7, -2.1), (0.8, -2.2), (1.3, 0), (0.8, 2.1), (-1.6, 2.0)]), s.p.band, 0.9, 0.35); s.pop(); s.pop()
    def eye(s, open_=1.0, look=0.0, mood='calm'):
        s.at(3.75, -7.4, 0); s.c.scale(1.22, 1.22); x, y = 0, 0
        if open_ > 0.15:
            h = 1.35 * open_
            w = blob([(x - 1.6, y + 0.15, 1), (x - 0.2, y - h * 0.95), (x + 1.45, y - h * 0.55), (x + 1.75, y + 0.35, 1), (x + 0.3, y + h * 0.62)])
            s.fill(w, 0xfffdf6); s.c.save(); s.c.clipPath(w, doAntiAlias=True)
            ix = x + 0.5 + look * 0.6
            s.c.drawOval(skia.Rect.MakeLTRB(ix - 0.88, y - 1.35, ix + 0.88, y + 1.05), skia.Paint(AntiAlias=True, Color=col(mix(s.p.eye, LINE, 0.35))))
            s.c.drawOval(skia.Rect.MakeLTRB(ix - 0.7, y - 0.7, ix + 0.7, y + 0.95), skia.Paint(AntiAlias=True, Color=col(mix(s.p.eye, 0xffffff, 0.12))))
            s.c.drawOval(skia.Rect.MakeLTRB(ix - 0.36, y - 0.85, ix + 0.36, y + 0.35), skia.Paint(AntiAlias=True, Color=col(0x140a18)))
            s.c.drawCircle(ix + 0.34, y - 0.62, 0.3, skia.Paint(AntiAlias=True, Color=col(0xffffff))); s.c.restore()
            s.line([(x - 1.75, y + 0.1), (x - 0.2, y - h), (x + 1.5, y - h * 0.62), (x + 1.95, y - h * 0.2)], 0x2a1018, 0.46)
            s.line([(x - 0.7, y + h * 0.62), (x + 0.9, y + h * 0.66)], 0x9a5a4a, 0.24)
        else: s.line([(x - 1.6, y - 0.1), (x + 0.1, y + 0.55), (x + 1.8, y + 0.1)], 0x2a1018, 0.45)
        b = {'calm': (0, 0, 0), 'worry': (0.2, -0.3, -0.75), 'glad': (-0.5, -0.7, -0.3), 'grit': (-0.2, 0.25, 0.75)}[mood]
        s.line([(x - 1.9, y - 2.0 + b[0]), (x + 0.1, y - 2.65 + b[1]), (x + 2.0, y - 2.15 + b[2])], mix(s.p.hair[1], LINE, 0.4), 0.62); s.pop()
    def head(s, p, a, eye=1.0, look=0.0, mood='calm', mouth='flat', sway=0.0, fringe=0.0, hair='hero', extra=None):
        s.at(p[0], p[1], a); k = s.p.skin; dk = mix(k[1], LINE, 0.3)
        face = blob([(-4.0, -9), (-2.5, -13.5), (2.5, -14.4), (5.9, -11.4), (6.35, -8.9), (6.05, -7.8), (7.0, -6.3), (7.75, -5.25), (6.75, -4.7), (6.85, -3.95), (6.35, -3.45), (6.55, -2.8), (6.0, -1.6), (4.8, -0.95), (2.4, -1.7), (0.0, -3.6), (-3.0, -5.0)])
        def inside():
            s.fill(blob([(-5, -14), (-0.2, -9), (0.9, -4.2), (3.0, -2.3), (5.0, -1.7), (5, 1), (-5, 1)]), k[1], 150)           # the jaw and the side of the head fall into shade
            s.fill(blob([(1.8, -4.9), (3.6, -5.4), (4.5, -4.6), (3.2, -3.9)]), 0xff8a70, 90)                                 # a warm cheek
            s.line([(6.2, -10.6), (6.1, -8.9)], k[2], 0.5)
        s.part(face, k, 0.8, 0.35, inside=inside)
        s.line([(6.1, -7.6), (6.6, -6.2), (7.2, -5.2)], k[2], 0.4); s.line([(6.9, -4.75), (6.3, -4.85), (6.15, -5.25)], dk, 0.3)
        s.eye(eye, look, mood)
        if mouth == 'flat': s.line([(4.9, -3.3), (5.7, -3.5), (6.5, -3.5)], 0x7a2a2a, 0.36)
        elif mouth == 'smile': s.line([(4.3, -3.9), (5.2, -3.1), (6.55, -3.5)], 0x7a2a2a, 0.4); s.line([(4.1, -4.2), (4.3, -3.8)], dk, 0.3)
        elif mouth == 'open': s.part(blob([(4.6, -3.7), (6.6, -4.0), (6.5, -2.7), (5.4, -2.2)]), (0x7a1f2c, 0x4a1020, 0xd86a6a), 0.5, 0); s.line([(5.0, -3.6), (6.3, -3.75)], 0xffffff, 0.4)
        elif mouth == 'yawn': s.part(blob([(4.7, -3.9), (6.4, -4.3), (6.7, -2.4), (5.6, -1.3), (4.6, -2.2)]), (0x7a1f2c, 0x4a1020, 0xd86a6a), 0.6, 0)
        elif mouth == 'grit': s.part(blob([(4.5, -3.8, 1), (6.6, -4.0, 1), (6.5, -2.9, 1), (4.7, -2.8, 1)]), (0xfffaf0, 0xd8d0d8, 0xffffff), 0.3, 0); s.line([(4.6, -3.35), (6.5, -3.45)], 0x5a2030, 0.24)
        s.part(blob([(-1.3, -7.7), (0.1, -8.3), (0.9, -7.2), (0.4, -5.6), (-0.4, -4.8), (-1.2, -5.8)]), k, 0.5, 0.25); s.line([(-0.6, -7.3), (0.2, -7.2), (-0.1, -6.2)], dk, 0.3)
        if hair == 'hero': s.hero_hair(sway, fringe)
        elif hair: hair(s)
        if extra: extra(s)
        s.pop()
    def hero_hair(s, sway, fr):
        H = s.p.hair
        cap = blob([(6.3, -11.0, 1), (5.4, -14.2), (2.0, -16.2), (-2.6, -15.8), (-6.0, -13.0), (-6.6, -8.8), (-5.4, -4.6), (-4.0, -2.6, 1), (-3.3, -5.0), (-2.2, -4.0, 1), (-1.7, -6.6), (-1.0, -8.9), (0.4, -9.8), (1.0, -11.2), (3.0, -11.8), (5.0, -11.5), (5.9, -11.2)])
        def inside():
            for q in ([(4.6, -13.6), (0, -14.8), (-4.8, -12.9)], [(2.6, -12.0), (-1.4, -12.9), (-5.0, -12.2)], [(0.4, -10.2), (-2.4, -11.2), (-5.2, -11.6)], [(-2.0, -7.6), (-3.8, -9.4), (-5.4, -11.0)], [(-3.6, -5.0), (-5.0, -7.6), (-5.8, -10.4)]): s.line(q, H[1], 0.42)
            s.line([(3.8, -14.4), (0.6, -15.3), (-2.8, -14.7)], H[2], 0.7); s.line([(1.6, -13.2), (-1.2, -13.8), (-3.6, -13.3)], H[2], 0.42)
        s.part(cap, H, 1.5, 0.4, inside=inside)
        f = fr; F = [((3.2, -15.2), (7.8, -20.0 + f), (13.6, -18.6 + f * 1.6), 1.0), ((3.8, -14.6), (9.2, -17.4 + f), (14.8, -14.0 + f * 1.8), 1.0), ((4.2, -14.0), (9.2, -14.6 + f), (12.8, -10.2 + f * 1.8), 0.95),
                     ((3.6, -14.4), (7.4, -13.2 + f * .6), (8.8, -9.4 + f), 0.9), ((2.6, -14.6), (4.9, -13.0), (6.2, -10.0 + f * .4), 0.95), ((1.4, -14.4), (2.6, -12.0), (2.2, -9.4 + f * .3), 1.0), ((0.4, -13.0), (0.9, -9.0), (0.9, -3.6 + f * .4), 0.95)]
        for a, m, b, w in F: s.lock(a, m, b, w)

    # ---- the shovel: handle end at the origin, blade along +x ----
    SHL = 30.0
    def shovel(s, p, a, sand=0.0):
        s.at(p[0], p[1], a); L = s.SHL; wood = (0xb9783e, 0x74421f, 0xe8b070); st = (0xaab4c4, 0x667084, 0xf2f8ff)
        s.part(blob([(-1.0, -2.6), (1.0, -2.6), (1.0, 2.6), (-1.0, 2.6)]), (0xd8322c, 0x8a1c26, 0xff7a60), 0.8, 0.4)
        s.part(tube([(0.5, 0), (L * .5, 0), (L, 0)], [0.85, 0.85, 0.95]), wood, 0.7, 0.3); s.line([(3, 0.1), (L * .5, 0.25), (L - 2, 0.1)], wood[1], 0.2)
        if sand > 0:
            g = (0xd9934a, 0xa8642c, 0xf4bd74)
            s.part(blob([(L + 1.5, 0.2), (L + 3, -2.6 * sand), (L + 6, -4.6 * sand), (L + 9, -3.0 * sand), (L + 11.5, 0.4)]), g, 1.2, 0.5)
            for i in range(9): s.c.drawCircle(L + 3 + i * 0.9, -1.0 * sand - (i * 7 % 5) * 0.4 * sand, 0.26, skia.Paint(AntiAlias=True, Color=col(g[2 - i % 2])))
        s.part(tube([(L - 2, 0), (L + 2, 0)], [1.3, 1.2]), st, 0.7, 0.3)
        s.part(blob([(L + 1, -1.4, 1), (L + 4, -0.9), (L + 12.5, -0.9, 1), (L + 11.0, 1.2), (L + 4, 2.4), (L + 1, 1.5, 1)]), st, 1.0, 0.4); s.line([(L + 2.5, 0.2), (L + 9.5, 0.4)], st[1], 0.35)
        s.pop()

TH, SHN, UA, FA = 14.7, 14.7, 9.6, 9.4

def draw(fig, P):
    """P: hip, lean, head, ankles (near, far) as targets, feet angles, wrists (near, far) as offsets from the shoulder"""
    g = P.get; hip = g('hip', (0, -34)); lean = g('lean', 0)
    up = lambda x, y: add(hip, (x * math.cos(math.radians(lean)) - y * math.sin(math.radians(lean)), x * math.sin(math.radians(lean)) + y * math.cos(math.radians(lean))))
    c = g('chest', 0.0); shN, shF, nk = up(-1.6, -13.4 - c * .3), up(3.0, -13.2 - c * .3), up(0.4, -15.6 - c * .3)
    hN, hF = up(-0.6, 1.0), up(1.2, 1.0)
    an, af = g('near', (-3, -5)), g('far', (4, -5)); fn, ff = g('fn', 0), g('ff', 0)
    kn, an = ik(hN, an, TH, SHN, g('kn', -1)); kf, af = ik(hF, af, TH, SHN, g('kf', -1))
    wn, wf = add(shN, g('hn', (0.5, 17))), add(shF, g('hf', (1.5, 17)))
    en, wn = ik(shN, wn, UA, FA, g('en', 1)); ef, wf = ik(shF, wf, UA, FA, g('ef', 1))
    ha = lean * g('headfollow', 0.4) + g('head', 0); sw = g('sway', 0.0)
    hn, hf = g('handn', 'relax'), g('handf', 'relax')
    fig.arm(shF, ef, wf, hf, dim=0.2, flip=g('flipf', False))
    fig.ponytail(nk, ha, sw, spread=g('spread', 1.0))
    fig.leg(hF, kf, af, ff, dim=0.2); fig.leg(hN, kn, an, fn)
    fig.neck(nk, ha); fig.torso(hip, lean, c); fig.sash_tail(hip, g('tail', lean * .3), g('tsway', 0.0))
    # the collar
    fig.at(nk[0], nk[1], lean); fig.part(blob([(-3.4, -0.4), (-2.6, -2.0), (0.4, -0.4), (3.0, -1.7), (3.6, 0.6), (0.6, 2.2), (-2.8, 1.2)]), (0xe3342b, 0x9a1a2a, 0xff7a58), 0.8, 0.4); fig.pop()
    hx = g('head_extra')
    fig.head(nk, ha, g('eye', 1.0), g('look', 0.0), g('mood', 'calm'), g('mouth', 'flat'), sw, g('fringe', 0.0), g('hair', 'hero'), hx)
    if g('shovel'):
        fig.shovel(*g('shovel')(wn, wf)); fig.hand(hf, wf[0], wf[1], ang(ef, wf), g('flipf', False), 0.12)
    fig.arm(shN, en, wn, hn, flip=g('flipn', False)); fig.shoulder(shN, lean + (ang(shN, en) - 90) * 0.35)
    if g('over'): g('over')(fig)

def render(P, scale, box, ss=3, fn=draw, pal=Pal, lw=0.42):
    """box = (x0, y0, x1, y1) in units; returns an RGBA PIL image"""
    w, h = int(round((box[2] - box[0]) * scale)), int(round((box[3] - box[1]) * scale))
    sf = skia.Surface(w * ss, h * ss); cv = sf.getCanvas(); cv.clear(0)
    cv.scale(scale * ss, scale * ss); cv.translate(-box[0], -box[1])
    if P.get('turn'): cv.translate(*P['turn'][1]); cv.rotate(P['turn'][0]); cv.translate(-P['turn'][1][0], -P['turn'][1][1])
    fn(Fig(cv, pal, lw), P)
    a = sf.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType)          # unpremultiplied
    im = Image.fromarray(a, 'RGBA')
    pm = im.convert('RGBa').resize((w, h), Image.BOX); return pm.convert('RGBA')
