"""The five rival drivers, front view, in the same drawing style as the hero (figure.py): our own art.
Bakes rival_row.bytes (closer portraits for the roulette), rivals_hd.bytes (podium, six frames each: 0 standing, 1 breathing in, 2 blinking, 3-5 a move of their own; one row per driver)
and rival_cards.bytes (large portraits for the introduction cards, five side by side). Usage: python3 bake_rivals.py [preview.png]"""
import math, os, sys
import numpy as np
from PIL import ImageFilter
from figure import *
from bake_hero import OUT, bleed
WHITE = (0xfdfaf2, 0xb9b4c6, 0xffffff); BLACK = (0x34304a, 0x1b1830, 0x6a6690)
def tone(c, d=0.42, h=0.4): return (c, mix(c, 0x3a1048, d), mix(c, 0xffffff, h))
def mir(pts): return [(-p[0],) + tuple(p[1:]) for p in pts]

class Rival:
    def __init__(s, name, suit, trim, skin, eye, hair, **k): s.name, s.suit, s.trim, s.skin, s.eye, s.hair = name, tone(suit), tone(trim), skin, eye, hair; s.k = k
SK_FAIR = (0xffd2b0, 0xe09a80, 0xffeddb); SK_TAN = (0xf0b080, 0xc07850, 0xffd8ae); SK_BROWN = (0xa56a43, 0x70402c, 0xcf956a); SK_OLIVE = (0xe0a276, 0xa96a4c, 0xf8caa0)

def feye(f, x, y, sd, open_, col_, lid=0.0, look=0.0):
    if open_ < 0.2: f.line([(x - 1.5, y), (x, y + .6), (x + 1.5, y)], 0x2a1018, .45); return
    h = 1.6 * open_
    w = blob([(x - 1.65, y + .3, 1), (x - .8, y - h * .8), (x + .8, y - h * .8), (x + 1.65, y + .3, 1), (x + .7, y + h * .75), (x - .7, y + h * .75)])
    f.fill(w, 0xfffdf6); f.c.save(); f.c.clipPath(w, doAntiAlias=True); q = lambda x0, y0, x1, y1, c: f.c.drawOval(skia.Rect.MakeLTRB(x0, y0, x1, y1), skia.Paint(AntiAlias=True, Color=col(c))); ix = x + look
    q(ix - 1.05, y - 1.45, ix + 1.05, y + 1.25, mix(col_, LINE, .4)); q(ix - .85, y - .6, ix + .85, y + 1.15, mix(col_, 0xffffff, .14)); q(ix - .45, y - .85, ix + .45, y + .5, 0x140a18); q(ix + .1, y - 1.05, ix + .75, y - .4, 0xffffff)
    if lid: f.fill(blob([(x - 2, y - 2.2, 1), (x + 2, y - 2.2, 1), (x + 2, y - 1.3 + lid * 1.2, 1), (x - 2, y - 1.3 + lid * 1.2, 1)]), f.lidc)
    f.c.restore()
    t = -h * .8 + lid * .75; f.line([(x - 1.8, y + .15), (x - .8, y + t), (x + .8, y + t), (x + 1.8, y + .15)], 0x2a1018, .48); f.line([(x + sd * 1.7, y + .1), (x + sd * 2.3, y - .45)], 0x2a1018, .4)

def fhead(f, R, P):
    k = R.skin; dk = mix(k[1], LINE, .3); g = P.get; f.lidc = mix(k[0], k[1], .35)
    f.at(g('nx', 0), g('ny', -50.4), g('tilt', 0))
    if 'back' in R.hair: R.hair['back'](f, P)
    f.part(tube([(0, 2.4), (0, -3.4)], [2.7, 2.6]), k, 2.2, 0)
    for sd in (-1, 1): f.part(blob([(sd * 5.6, -8.2), (sd * 7.0, -8.8), (sd * 7.2, -7), (sd * 6.3, -5.2), (sd * 5.4, -5.6)]), k, .5, .25); f.line([(sd * 6.0, -7.8), (sd * 6.7, -7.6), (sd * 6.2, -6.4)], dk, .28)
    face = blob([(0, -15), (4.6, -13.8), (6.2, -9.6), (6.0, -6), (4.3, -2.6), (1.4, -.7), (-1.4, -.7), (-4.3, -2.6), (-6.0, -6), (-6.2, -9.6), (-4.6, -13.8)])
    def inside():
        f.fill(blob([(-7, -15, 1), (-4.9, -9), (-4.6, -5), (-2.4, -2.2), (1.4, -1.6), (3, 1, 1), (-7, 1, 1)]), k[1], 130)
        for sd in (-1, 1): f.fill(blob([(sd * 2.6, -4.9), (sd * 4.0, -5.3), (sd * 4.9, -4.6), (sd * 3.6, -3.9)]), 0xff7a68, 95)
    f.part(face, k, .8, .35, inside=inside)
    if R.k.get('freckles'):
        for x, y in ((2.3, -5.2), (3.3, -5.5), (4.2, -5.0), (3.0, -4.5), (-2.3, -5.2), (-3.3, -5.5), (-4.2, -5.0), (-3.0, -4.5), (.5, -5.4), (-.5, -5.2)): f.c.drawCircle(x, y, .2, skia.Paint(AntiAlias=True, Color=col(0xc06a40)))
    m = R.k.get('mood', 'calm') if not g('mood') else g('mood'); bw = {'calm': (0, 0), 'cool': (.5, -.35), 'glad': (-.5, -.1), 'grit': (.7, -.6)}[m]
    for sd in (-1, 1):
        feye(f, sd * 2.75, -7.0, sd, g('eye', 1.0), R.eye, R.k.get('lid', 0.0), g('look', 0.0))
        f.line([(sd * 1.2, -9.4 + bw[0]), (sd * 2.8, -10.0 + bw[0] * .4), (sd * 4.6, -9.5 + bw[1])], mix(R.hair['mat'][1], LINE, .45), .62)
    f.line([(.35, -6.6), (.8, -5.0), (.1, -4.55)], dk, .36); f.line([(-.7, -4.7), (0, -4.45)], dk, .3); f.line([(.15, -7), (.25, -5.4)], k[2], .4)
    mo = g('mouth', R.k.get('mouth', 'smile'))
    if mo == 'smile': f.line([(-1.7, -3.2), (0, -2.55), (1.8, -3.3)], 0x7a2a2a, .42)
    elif mo == 'smirk': f.line([(-1.3, -2.9), (.4, -2.7), (2.0, -3.5)], 0x7a2a2a, .44); f.line([(2.0, -3.9), (2.3, -3.3)], dk, .3)
    elif mo == 'grin': f.part(blob([(-2.2, -3.6, 1), (0, -3.2), (2.2, -3.6, 1), (1.3, -2.1), (-1.3, -2.1)]), (0xfffaf0, 0xd8d0d8, 0xffffff), .3, 0); f.line([(-1.7, -2.9), (0, -2.65), (1.7, -2.9)], 0x9a6a70, .22)
    elif mo == 'open': f.part(blob([(-1.9, -3.6, 1), (0, -3.3), (1.9, -3.6, 1), (1.1, -1.7), (-1.1, -1.7)]), (0x7a1f2c, 0x4a1020, 0xd86a6a), .5, 0); f.line([(-1.4, -3.15), (0, -2.95), (1.4, -3.15)], 0xffffff, .45)
    else: f.line([(-1.4, -2.9), (1.5, -2.95)], 0x7a2a2a, .42)
    R.hair['front'](f, P)
    f.pop()

def sleeve(f, R, sh, el, wr, hand, flip=False, bare=False, a=None):
    fa = ang(el, wr) if a is None else a; m = R.suit
    f.hand(hand, wr[0], wr[1], fa, flip, skin=R.trim if not bare else R.skin)
    def inside():
        d = mix(m[1], LINE, .3); u = ang(sh, el)
        f.line([add(lerp(sh, el, .8), vec(u + 90, 2.2)), add(el, vec(u + 90, .3))], d, .36); f.line([add(lerp(el, wr, .25), vec(fa + 90, 2.2)), add(lerp(el, wr, .12), vec(fa + 90, 0))], d, .36)
        f.line([sh, lerp(sh, el, .5), el, wr], R.trim[0], 1.0); f.line([add(sh, (.7, 0)), add(lerp(sh, el, .5), (.7, 0)), add(el, (.5, .2)), add(wr, (0, .7))], WHITE[0], .32)
    f.part(tube([sh, lerp(sh, el, .5), el, lerp(el, wr, .5), wr], [2.9, 2.9, 2.55, 2.4, 1.95]), m, 1.2, .5, inside=inside)
    f.part(tube([lerp(el, wr, .84), lerp(el, wr, 1.02)], [2.35, 2.25], caps=False), R.trim, .7, .35)

def fbody(f, R, P):
    g = P.get; b = g('breath', 0.0); m, tr = R.suit, R.trim
    for sd in (-1, 1):                                                      # legs and boots
        hip, kn, an = (sd * 2.7, -32), (sd * 3.7, -18.5 + g('bend', 0)), (sd * 4.3, -5.5)
        f.part(blob([(sd * 2.4, -4.5), (sd * 6.0, -4.6), (sd * 6.8, -1.6), (sd * 7.4, -.1, 1), (sd * 1.9, -.1, 1), (sd * 2.2, -2)]), R.k.get('boot', WHITE), .9, .4)
        f.part(blob([(sd * 1.7, -.9, 1), (sd * 7.4, -.9, 1), (sd * 7.5, .1), (sd * 1.8, .1)]), tr, .4, 0)
        def inside():
            d = mix(m[1], LINE, .25)
            f.line([(sd * 5.4, -32), (sd * 6.7, -20), (sd * 6.3, -5)], tr[0], 1.1); f.line([(sd * 4.6, -32), (sd * 5.8, -20), (sd * 5.4, -5)], WHITE[0], .3)
            for yy, w in ((-29.5, 2.2), (-19.8, 2.0), (-17.4, 1.7), (-8.2, 1.7)): f.line([(sd * 1.0, yy), (sd * (1.2 + w), yy + .9)], d, .36)
        f.part(tube([hip, lerp(hip, kn, .5), kn, lerp(kn, an, .5), an], [3.7, 3.6, 3.0, 2.9, 2.5]), m, 1.5, .5, inside=inside)
        f.part(tube([(sd * 4.2, -7), (sd * 4.35, -4.4)], [2.9, 2.8], caps=False), R.k.get('boot', WHITE), .7, .3)
    w = 7.4 + b * .25
    body = blob([(-5.6, -31, 1), (-5.0, -36.5), (-6.4 - b * .2, -43), (-w, -47.2), (-3.2, -50.2), (3.2, -50.2), (w, -47.2), (6.4 + b * .2, -43), (5.0, -36.5), (5.6, -31, 1)])
    def inside():
        d = mix(m[1], LINE, .25)
        f.fill(blob([(-9, -52, 1), (-3.8, -47), (-3.4, -38), (-4, -30, 1), (-9, -30, 1)]), m[1], 170)
        f.part(blob([(-8, -50, 1), (-2.6, -50.5, 1), (0, -45.2, 1), (2.6, -50.5, 1), (8, -50, 1), (8, -46.6, 1), (0, -41.8, 1), (-8, -46.6, 1)]), tr, 1.0, .4, edge=False)
        f.line([(-8, -46.2), (0, -41.4), (8, -46.2)], WHITE[0], .5)
        f.line([(0, -49), (0, -31)], d, .4); f.line([(.35, -45), (.35, -31)], WHITE[1], .2)
        for q in ([(5.6, -38.6), (3.4, -37.2), (1.6, -37.4)], [(-5.4, -38.4), (-3.4, -36.9), (-1.8, -37.0)], [(6.2, -42), (4.8, -40.8), (4, -40.8)]): f.line(q, d, .36)
        f.part(blob([(2.0, -41.6, 1), (5.2, -42.0, 1), (5.2, -39.9, 1), (2.0, -39.5, 1)]), WHITE, .3, 0); f.line([(2.5, -40.7), (4.7, -41)], m[1], .45)
    f.part(body, m, 1.5, .5, inside=inside)
    f.part(blob([(-5.7, -33.4, 1), (5.7, -33.4, 1), (5.8, -31, 1), (-5.8, -31, 1)]), BLACK, .6, .3); f.part(blob([(-1.5, -33.7, 1), (1.5, -33.7, 1), (1.5, -30.7, 1), (-1.5, -30.7, 1)]), tone(0xffd166), .5, .35)
    f.part(blob([(-3.6, -50.4), (-2.6, -51.8), (0, -50.6), (2.6, -51.8), (3.6, -50.4), (1.4, -48.2), (0, -47.2, 1), (-1.4, -48.2)]), WHITE, .7, .3)

def arms(f, R, P):
    g = P.get; b = g('breath', 0) * .25; sL, sR = (-7.2, -46.6 - b), (7.2, -46.6 - b); pose = g('arms', 'down'); k = g('k', 0.0)
    if pose == 'fold':
        f.hand('open', 7.0, -41.6 - b, -35, skin=R.trim)
        sleeve(f, R, sR, (9.0, -38.6 - b), (-3.4, -40.6 - b), 'fist'); sleeve(f, R, sL, (-9.0, -38.4 - b), (4.4, -39.2 - b), 'fist')
        return
    L = g('L', ((-9.4, -38.4), (-8.4, -30.4), 'relax')); Rr = g('R', ((9.4, -38.4), (8.4, -30.4), 'relax'))
    sleeve(f, R, sL, L[0], L[1], L[2], flip=False); sleeve(f, R, sR, Rr[0], Rr[1], Rr[2], flip=True)
def helmet(f, x, y, m, vis):
    f.part(blob([(x - 5.4, y + 4), (x - 5.8, y - 1), (x - 3, y - 5.6), (x + 2.4, y - 5.8), (x + 5.6, y - 1.6), (x + 5.4, y + 3.4), (x + 2, y + 5), (x - 3, y + 5)]), m, 1.6, .5, inside=lambda: (f.line([(x - 1.5, y - 6), (x - .6, y - 1)], vis, 1.5), f.line([(x + .8, y - 6), (x + 1.4, y - 1)], vis, .5)))
    f.part(blob([(x - 4.6, y - .8), (x, y - 1.9), (x + 5.4, y - 1.1), (x + 5.4, y + 1.9), (x, y + 1.8), (x - 4.5, y + 1.6)]), (0x2a3a5a, 0x141a30, 0x7ad0ff), .9, .5); f.line([(x - 2.8, y - .5), (x + .6, y - 1.0)], 0xc8f0ff, .5)

# ---- hair ----
def strands(f, qs, c, w=.4): [f.line(q, c, w) for q in qs]
def mochi():
    H = (0x3a3560, 0x1b1734, 0x7a74b8)
    def back(f, P):
        for sd in (-1, 1): f.part(blob([(sd * 3.6, -16.0), (sd * 5.0, -20.4), (sd * 8.6, -20.4), (sd * 10.0, -16.8), (sd * 7.8, -13.4), (sd * 4.8, -13.6)]), H, 1.3, .45, inside=lambda: strands(f, [[(sd * 4.6, -15), (sd * 7, -18.6), (sd * 9, -16.4)], [(sd * 5.6, -14.6), (sd * 7.4, -16.6), (sd * 8.4, -15)]], H[2], .32)); f.part(tube([(sd * 4.4, -15.6), (sd * 5.6, -13.8)], [1.5, 1.5], caps=False), tone(0xff5c8a), .5, .3)
        f.part(blob([(-6.8, -12), (0, -16.5), (6.8, -12), (7.0, -5), (5.4, -1.6), (-5.4, -1.6), (-7.0, -5)]), (H[1], mix(H[1], 0, .3), H[0]), 1, 0)
    def front(f, P):
        f.part(blob([(-6.5, -4.6, 1), (-7.1, -10.5), (-4.6, -15.6), (0, -17), (4.6, -15.6), (7.1, -10.5), (6.5, -4.6, 1), (5.2, -8.2), (4.9, -10.6, 1), (3.0, -10.8), (1.4, -10.3, 1), (.2, -11.4), (-1.4, -10.4, 1), (-3.2, -11), (-4.9, -10.6, 1), (-5.2, -8.2)]), H, 1.4, .5,
               inside=lambda: strands(f, [[(0, -16.8), (.2, -13)], [(1.6, -16.4), (3, -12)], [(-1.6, -16.4), (-3, -12)], [(4, -15.2), (6, -9)], [(-4, -15.2), (-6, -9)]], H[1], .42)); strands(f, [[(1.2, -15.4), (3.6, -14.4), (5, -12.4)], [(-4.4, -13.8), (-2.6, -15.2)]], H[2], .6)
    return dict(mat=H, back=back, front=front)
def static():
    H = (0xffe04a, 0xd98a1e, 0xfff8b0); S = [(-6.6, -12.2, -11.8, -14.6), (-5.6, -14.2, -10.2, -20), (-3.4, -15.4, -5.6, -23.4), (-.6, -16, -.4, -25), (2.4, -15.8, 4.6, -23.6), (4.8, -14.6, 9.4, -20.4), (6.4, -12.4, 11.6, -15)]
    def back(f, P):
        for x, y, tx, ty in S: f.lock((x * .7, y + 3), ((x + tx) / 2 + .4, (y + ty) / 2), (tx * 1.02 + .9, ty + 1.4), 2.4, H, dim=.25)
    def front(f, P):
        for x, y, tx, ty in S[::2] + S[1::2]: f.lock((x * .75, y + 3.2), ((x + tx) / 2, (y + ty) / 2), (tx + P.get('hs', 0), ty), 2.3, H)
        f.part(blob([(-6.4, -8.6, 1), (-6.6, -12), (-3.6, -15.4), (0, -16.2), (3.6, -15.4), (6.6, -12), (6.4, -8.6, 1), (4.9, -11.2), (3.2, -9.9, 1), (1.8, -11.8), (-.2, -9.9, 1), (-1.8, -12), (-3.6, -10.2, 1), (-5.0, -11.4)]), H, 1.2, .3)
        c = tone(0x24304e)
        f.line([(-7.2, -7.6), (-6.9, -13), (-3.6, -17.4), (0, -18.6), (3.6, -17.4), (6.9, -13), (7.2, -7.6)], LINE, 2.3); f.line([(-7.2, -7.6), (-6.9, -13), (-3.6, -17.4), (0, -18.6), (3.6, -17.4), (6.9, -13), (7.2, -7.6)], 0x4cc9f0, 1.4); f.line([(-6.6, -13), (-3.4, -17.6), (0, -18.8), (2, -18.3)], 0xc8f4ff, .4)
        for sd in (-1, 1): f.part(blob([(sd * 6.0, -9.6), (sd * 8.6, -10.2), (sd * 9.8, -7), (sd * 8.6, -3.9), (sd * 6.0, -4.4)]), c, .9, .45); f.part(blob([(sd * 8.0, -8.6), (sd * 9.4, -8.0), (sd * 9.4, -6), (sd * 8.0, -5.4)]), tone(0x4cc9f0), .5, .3)
    return dict(mat=H, back=back, front=front)
def juniper():
    """long copper-red hair: a side parting, a swept fringe of separate locks, loose wisps by the ears and a woven plait over one shoulder"""
    H = (0xd9502a, 0x8c2622, 0xff9a5c); D = (H[1], mix(H[1], 0x300818, .45), H[0]); PX, PY = 2.2, -16.9          # PX, PY = the parting
    def back(f, P):
        s = P.get('hs', 0) * .35
        f.part(blob([(-7.0, -13), (-3.4, -17.2), (2, -17.8), (6.8, -13.4), (8.0, -7), (7.6, -1.8), (6.4, 1.6), (3, 2.6), (-3, 3.4), (-6.8, 2.6), (-8.4, -2), (-8.2, -8)]), D, 1, 0,
               inside=lambda: strands(f, [[(-7.2, -8), (-7.4, -2), (-6.0, 2.6)], [(-6.0, -5), (-6.0, -1), (-4.4, 2.8)], [(6.8, -8), (6.8, -3), (5.6, 1)]], H[0], .34))
        for a, m, b, w in (((-6.6, -5), (-9.2, 0), (-7.6 + s, 5.2), 1.7), ((-5.4, -3), (-6.6, 2), (-4.2 + s, 6.0), 1.6), ((-7.2, -8), (-9.6, -4), (-10.0 + s, .6), 1.2)): f.lock(a, m, b, w, H, dim=.22)
    def plait(f, P):
        s = P.get('hs', 0) * .6; N = 9; pt = lambda i: (7.2 + .5 * math.sin(i * .42) - i * .1 + s * (i / N) ** 1.6 * 1.5, -1.9 + i * 1.56)
        x, y = pt(N); 
        for dx, ln, w in ((-1.5, 4.0, .8), (1.3, 3.8, .8), (-.1, 5.0, 1.0)): f.lock((x + dx * .25, y - .4), (x + dx * .9, y + 1.8), (x + dx * .7 + s * .5, y + ln), w, H)
        for i in range(N):                                                  # strands crossing over each other, left and right in turn
            x, y = pt(i); w = 2.35 - .085 * i; d = 1 if i & 1 else -1; q = lambda u, v: (x + d * u * w, y + v)
            f.part(blob([q(.55, -1.75), q(1.12, -.75), q(1.0, .55), q(.3, 1.65), q(-.62, 2.05, ), q(-.5, .7), q(-.1, -.7)]), H, .75, .4,
                   inside=lambda: strands(f, [[q(.62, -1.5), q(.62, .1), q(-.3, 1.7)], [q(.95, -.7), q(.75, .6), q(.1, 1.5)]], H[1], .24) or strands(f, [[q(.35, -1.1), q(.3, .1), q(-.2, 1.0)]], H[2], .34))
        x, y = pt(N); f.part(tube([(x, y - 1.0), (x + s * .05, y + .5)], [1.45, 1.35], caps=False), tone(0x8ad05a), .5, .35)
    def front(f, P):
        s = P.get('hs', 0) * .3; plait(f, P)
        # wisps in front of the ears, tucked under the crown
        for a, m, b, w in (((-6.2, -7), (-6.5, -2.4), (-4.9 + s, 1.6), 1.0), ((6.4, -8), (6.6, -4), (5.0 + s, -1.0), .8)): f.lock(a, m, b, w, H)
        # crown: two masses that meet in the parting
        f.part(blob([(PX, PY, 1), (5.2, -16.0), (7.6, -11.8), (7.7, -6.6), (7.0, -2.2), (5.7, -2.9), (5.9, -6.6), (5.4, -10.0), (4.2, -12.6), (PX + .2, -14.2, 1)]), H, 1.3, .5,
               inside=lambda: strands(f, [[(2.7, -16.2), (5.4, -13.2), (6.5, -8), (6.3, -3)], [(3.6, -16.4), (6.4, -12.8), (7.1, -8)], [(2.5, -15.2), (4.8, -12.8), (5.7, -9.6)]], H[1], .32))
        f.part(blob([(PX + .3, PY - .1, 1), (-1.6, -18.5), (-5.8, -16.2), (-8.0, -11), (-7.9, -5.6), (-6.7, -1.4), (-5.7, -2.6), (-6.0, -6.6), (-5.4, -9.4), (-3.4, -11.4), (.2, -12.6), (PX + .1, -14.2, 1)]), H, 1.5, .5,
               inside=lambda: strands(f, [[(1.6, -16.6), (-3.4, -15.4), (-6.4, -10.8), (-6.9, -4)], [(.6, -17.4), (-4.6, -16), (-7.3, -10.6)], [(1.8, -15.8), (-2.6, -13.8), (-5.4, -10.6), (-6.4, -6)]], H[1], .32))
        # fringe, swept away from the parting
        for a, m, b, w in (((1.7, -15.2), (-3.8, -13.6), (-6.1, -7.2), 1.45), ((2.0, -15.3), (-1.6, -13.2), (-4.7, -9.4), 1.35), ((2.3, -15.2), (.4, -12.6), (-2.2, -10.5), 1.15), ((2.4, -15.3), (4.5, -13.2), (5.6, -8.4), 1.2)): f.lock(a, m, b, w, H)
        # shine, following the curve of the head
        strands(f, [[(-6.5, -12.4), (-4.9, -14.9), (-2.7, -16.5)], [(5.2, -14.2), (6.3, -12.4)]], H[2], .75); strands(f, [[(-1.9, -16.9), (-.9, -17.2)], [(6.6, -11.4), (6.8, -10.6)]], 0xffd0a0, .6)
    return dict(mat=H, back=back, front=front)
def pixel():
    H = (0x7a4a2c, 0x4a2618, 0xb07a48); C = tone(0xf07a2a)
    def back(f, P):
        for sd in (-1, 1): f.part(blob([(sd * 4, -12), (sd * 7.2, -11), (sd * 8.0, -7), (sd * 7.4, -4.4, 1), (sd * 6.4, -5.2), (sd * 5.8, -3.6, 1), (sd * 4.4, -6)]), H, .9, .3)
    def front(f, P):
        for sd in (-1, 1): f.lock((sd * 5.2, -11.6), (sd * 6.7, -9.4), (sd * 5.9, -5.8), 1.1, H)
        f.part(blob([(-7.0, -10.6), (-6.8, -14.8), (-3.6, -18.4), (0, -19.2), (3.6, -18.4), (6.8, -14.8), (7.0, -10.6), (0, -12.4)]), C, 1.6, .5, inside=lambda: strands(f, [[(-2.4, -19), (-3.2, -15), (-3.0, -11)], [(2.4, -19), (3.2, -15), (3.0, -11)]], C[1], .36))
        band = blob([(-7.1, -13.4, 1), (-3.6, -15.0), (0, -15.5), (3.6, -15.0), (7.1, -13.4, 1), (7.1, -10.8, 1), (0, -12.4), (-7.1, -10.8, 1)])
        def checks():                                                       # a chequered racing band
            for i in range(12):
                for j in range(3):
                    if (i + j) & 1: x = -7.2 + i * 1.2; f.fill(skia.Path().addRect(skia.Rect.MakeXYWH(x, -15.6 + j * 1.15 + abs(x + .6) ** 2 * .035, 1.2, 1.15)), 0x2a2036)
        f.part(band, tone(0xffd23a), .4, .2, inside=checks)
        f.part(blob([(-7.4, -11.4), (-4, -13.2), (0, -13.7), (4, -13.2), (7.4, -11.4), (5.6, -9.9), (0, -11.0), (-5.6, -9.9)]), C, .8, .4)
        for sd in (-1, 1):                                                  # big round glasses
            f.c.drawCircle(sd * 2.95, -6.9, 2.75, skia.Paint(AntiAlias=True, Color=col(0xbfe8ff, 60))); f.c.drawCircle(sd * 2.95, -6.9, 2.75, skia.Paint(AntiAlias=True, Color=col(0x2a1a3a), Style=skia.Paint.kStroke_Style, StrokeWidth=.75)); f.line([(sd * 2.95 - 1.7, -7.6), (sd * 2.95 - .5, -8.8)], 0xffffff, .45)
        f.line([(-.4, -7.2), (.4, -7.2)], 0x2a1a3a, .7)
    return dict(mat=H, back=back, front=front)
def nova():
    H = (0xdfe2f2, 0x9a9cc2, 0xffffff)
    def puffs(f, n, r, cy, k, dim): 
        pts = []
        for i in range(n * 2): a = -math.pi * (1.13 - 1.26 * i / (n * 2 - 1)) ; rr = r + (.9 if i % 2 else -.35); pts.append((math.cos(a) * rr, cy + math.sin(a) * rr * k))
        return pts
    def back(f, P): f.part(blob(puffs(f, 9, 11.2, -9.4, 1.0, 0) + [(7, -1.4), (-7, -1.4)]), H, 2.6, .6, inside=lambda: [f.line([(math.cos(a) * r, -10 + math.sin(a) * r), (math.cos(a + .13) * (r + .9), -10 + math.sin(a + .13) * (r + .9)), (math.cos(a + .26) * r, -10 + math.sin(a + .26) * r)], H[1] if (i % 3) else H[2], .42) for i, (a, r) in enumerate([(-3.2 + j * .29, 7.6 + (j * 5 % 3) * 1.25) for j in range(12)])])
    def front(f, P):
        f.part(blob([(-6.7, -7.6), (-7.2, -11), (-4.8, -15.6), (0, -16.9), (4.8, -15.6), (7.2, -11), (6.7, -7.6), (5.6, -9.6), (5.0, -11.4), (3.4, -12.0), (2.0, -12.9), (0, -12.4), (-2.0, -12.9), (-3.4, -12.0), (-5.0, -11.4), (-5.6, -9.6)]), H, 1.0, .3)
        L = (0x4a2a6a, 0x1c1030, 0xc77dff)
        for sd in (-1, 1): f.part(blob([(sd * .5, -8.5, 1), (sd * 5.7, -9.0, 1), (sd * 5.2, -5.7), (sd * 3.0, -4.9), (sd * 1.0, -6)]), L, 1.0, .35, inside=lambda: f.line([(sd * 3 - 1.3, -6.0), (sd * 3 + .3, -8.2)], 0xe6c0ff, .6))
        f.line([(-6.4, -8.8), (0, -8.3), (6.4, -8.8)], 0xffd166, .55)
        for sd in (-1, 1): f.c.drawCircle(sd * 6.6, -4.4, .7, skia.Paint(AntiAlias=True, Color=col(0xffd166)))
    return dict(mat=H, back=back, front=front)

RIVALS = [Rival('MOCHI', 0x12b98c, 0x24283e, SK_FAIR, 0x6a4ac8, mochi(), mood='cool', lid=.45, mouth='smirk'),
          Rival('STATIC', 0x2f9ede, 0xff8a22, SK_TAN, 0x2a8ad8, static(), mood='glad', mouth='grin'),
          Rival('JUNIPER', 0xe23a62, 0x3a2a3c, SK_FAIR, 0x3aa05a, juniper(), mood='glad', mouth='smile', freckles=True, boot=tone(0x8a5530)),
          Rival('PIXEL', 0xf2b82e, 0x2fae5a, SK_OLIVE, 0x8a5a2a, pixel(), mood='glad', mouth='smile'),
          Rival('NOVA', 0x8a4fd8, 0xffc23e, SK_BROWN, 0x8a5a2a, nova(), mood='cool', mouth='smirk')]

def pose(r, fr):
    """r = driver, fr = 0..5"""
    b = 1.0 if fr == 1 else 0.0; P = dict(breath=b, ny=-50.4 - b * .35, eye=0.0 if fr == 2 else 1.0); m = fr - 3
    if r == 0:
        P['arms'] = 'fold'
        if m >= 0: P.update(ny=-50.4 + (.4, 1.1, 0)[m], tilt=(2, 0, -3)[m], eye=(1, 0, 1)[m])
    elif r == 1:
        P.update(L=((-10.6, -39.6), (-9.0, -47.6 + b * .2), 'relax')); P['L'] = ((-12.2, -41.4), (-9.6, -51.6), 'relax'); P['R'] = ((9.8, -38.6), (7.0, -31.4), 'thumb' if m < 0 else 'fist')
        if m >= 0: s = (-1, 1, 0)[m]; P.update(tilt=8 * s, nx=.9 * s, hs=-1.6 * s, mouth='open' if s else 'grin', bend=.4, R=((11.4, -39.6), (12.2, -47 + 2 * s), 'fist'))
    elif r == 2:
        P['L'] = ((-11.2, -39.4), (-5.4, -34.0), 'fist'); P['hs'] = b * .3
        if m >= 0: P.update(R=((12.6, -44.4), ((14.2, -53.4), (17.0, -52.2), (11.2, -53.8))[m], 'open'), mouth='open', tilt=(-3, -4, -2)[m], hs=(0, 1.4, -1.4)[m])
    elif r == 3:
        P.update(R=((11.2, -39.6), (9.6, -33.2), 'fist'), helmet=(12.4, -33.6)); P['L'] = ((-9.6, -38.4), (-8.4, -30.4), 'relax')
        if m >= 0: P.update(jump=(.0, 3.4, 1.2)[m], bend=(1.2, 0, .6)[m], mouth='open', L=((-12.0, -43.4), ((-12.6, -50.6), (-14.0, -54.4), (-13.2, -52))[m], 'fist'), eye=(1, 0, 1)[m])
    else:
        P['L'] = ((-11.4, -39.4), (-5.6, -34.0), 'fist')
        if m >= 0: P.update(R=((12.6, -43.0), ((9.8, -52.2), (8.6, -56.4), (13.6, -57.4))[m], 'point'), tilt=(0, -4, -6)[m], mouth='grin')
    return P
def fdraw(R):
    def go(f, P):
        f.c.translate(0, -P.get('jump', 0)); behind = P.get('helmet')
        fbody(f, R, P)
        if R.name == 'NOVA' and P.get('R'): fhead(f, R, P); arms(f, R, P)
        else: arms(f, R, P) if P.get('arms') != 'fold' else None; fhead(f, R, P); arms(f, R, P) if P.get('arms') == 'fold' else None
        if behind: helmet(f, behind[0], behind[1], WHITE, R.trim[0]); f.hand('fist', behind[0] - 3.4, behind[1] + 5.0, 10, skin=R.trim)
    return go

BOX = (-22, -78, 24, 2); HD = 3.0                       # 46 x 80 units; 138 x 240 pixels a frame
CARD = (-15.5, -77.5, 15.5, -35.5); CD = 10.0           # head and shoulders, 310 x 420
RD = 18.4; ROWTOP = [-76.6, -76.2, -72.6, -73.4, -75.6]            # just the face, big, for the tiles running in the row: 440 x 468, each cut at its own height
def tile(r, im):
    """the face on a bright burst in the driver's colour"""
    ss = 2; w, h = im.size; col = [0x06d6a0, 0x4cc9f0, 0xef476f, 0xffd166, 0xc77dff][r]; c = np.array([col >> 16, col >> 8 & 255, col & 255], float)
    y, x = np.mgrid[0:h * ss, 0:w * ss] / ss; dx, dy = x - w * .5, y - h * .56
    d = np.hypot(dx, dy) / h; ray = ((np.arctan2(dy, dx) / (2 * math.pi) * 14 + .25) % 1) < .5
    lo, hi = c * .62 + np.array([20, 6, 40]) * .38, c * .55 + 255 * .45
    g = np.where(ray[..., None], hi, c) ; k = np.clip((d - .3) / .55, 0, 1)[..., None]; g = g * (1 - k * .55) + lo * k * .55
    dots = (np.hypot((x + (y // 13 % 2) * 6.5) % 13 - 6.5, y % 13 - 6.5) < np.clip((y / h - .55) * 11, 0, 5))[..., None]; g = np.where(dots, g * .86, g)
    bg = Image.fromarray(np.clip(g, 0, 255).astype('uint8')).resize((w, h), Image.BOX).convert('RGBA')
    a = im.getchannel('A'); rim = a.filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.GaussianBlur(1)); bg.paste((255, 255, 255, 255), (0, 0), rim)      # white cut-out edge, as on the cards
    bg.alpha_composite(im); return bg.convert('RGB')
if __name__ == '__main__':
    w, h = int(46 * HD), int(80 * HD); S = Image.new('RGBA', (w * 6, h * 5), (0, 0, 0, 0)); C = Image.new('RGBA', (1550, 420), (0, 0, 0, 0))
    for r, R in enumerate(RIVALS):
        for fr in range(6): S.paste(render(pose(r, fr), HD, BOX, fn=fdraw(R), lw=.55), (fr * w, r * h))
        C.paste(render(pose(r, 0), CD, CARD, fn=fdraw(R)), (r * 310, 0))
    bleed(S).save(OUT + 'rivals_hd.bytes', 'PNG'); bleed(C).save(OUT + 'rival_cards.bytes', 'PNG'); print(S.size, C.size)
    FACE = [dict(mouth='smirk', tilt=-4), dict(mouth='open', tilt=5), dict(mouth='grin', tilt=-5), dict(mouth='open', tilt=4), dict(mouth='grin', tilt=5)]      # each with a face of their own
    T = [render(dict(pose(r, 0), L=((-9.4, -38.4), (-8.4, -30.4), 'relax'), helmet=None, **FACE[r]), RD, (-220 / RD, ROWTOP[r], 220 / RD, ROWTOP[r] + 468 / RD), fn=fdraw(R), lw=.5) for r, R in enumerate(RIVALS)]; L = Image.new('RGB', (T[0].width * 5, T[0].height))
    for r, im in enumerate(T): L.paste(tile(r, im), (r * im.width, 0))
    L.save(OUT + 'rival_row.bytes', 'PNG'); print(L.size)
    if len(sys.argv) > 1:
        V = Image.new('RGBA', (1550, 420 + 480), (64, 50, 96, 255)); V.alpha_composite(C, (0, 0))
        for r in range(5):
            for i, fr in enumerate((0, 4)): V.alpha_composite(S.crop((fr * w, r * h, fr * w + w, r * h + h)).resize((int(w * 1.2), int(h * 1.2))), (r * 310 + i * 152, 500))
        V.convert('RGB').save(sys.argv[1])
