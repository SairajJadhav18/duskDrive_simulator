"""The ending: the hero with the championship cup (champion.bytes, 12 frames: 0-1 cup held low, 2-5 lifting, 6-11 held high) and the
five rivals applauding him (rivals_win.bytes, one row each: 0 hands apart, 1 clap, 2 clap with eyes shut, 3-4 both arms up).
All our own drawing (figure.py, bake_rivals.py). Both sheets are 4.5 pixels a figure unit. Usage: python3 bake_ending.py [preview.png]"""
import sys
from bake_hero import *
import bake_rivals as BR
PX = 4.5
HB = (-30, -100, 30, 4); RB = (-22, -84, 22, 2)

def cup(f, x, y, s=1.0):
    """the cup standing on (x, y)"""
    G = (0xffc93a, 0xc07a14, 0xfff3a8); D = (0x4a2f5c, 0x2a1838, 0x7a5a94)
    f.c.save(); f.c.translate(x, y); f.c.scale(s, s)
    f.part(blob([(-6.2, 0, 1), (6.2, 0, 1), (5.4, -4.6, 1), (-5.4, -4.6, 1)]), D, .8, .4)
    f.part(blob([(-3.4, -1.3, 1), (3.4, -1.3, 1), (3.3, -3.4, 1), (-3.3, -3.4, 1)]), G, .4, .3)
    for sd in (-1, 1): f.line([(sd * 6.4, -19.8), (sd * 11.6, -20.4), (sd * 11.4, -15.4), (sd * 4.6, -11.4)], LINE, 2.7); f.line([(sd * 6.4, -19.8), (sd * 11.6, -20.4), (sd * 11.4, -15.4), (sd * 4.6, -11.4)], G[0] if sd < 0 else G[1], 1.7)
    f.part(blob([(-4.2, -4.4, 1), (-1.5, -6.6), (-1.3, -9.4, 1), (1.3, -9.4, 1), (1.5, -6.6), (4.2, -4.4, 1)]), G, .8, .4)
    f.part(blob([(-7.4, -22.4, 1), (-7.2, -16), (-4.4, -10.6), (0, -8.8), (4.4, -10.6), (7.2, -16), (7.4, -22.4, 1)]), G, 2.2, .7,
           inside=lambda: (f.line([(-4.8, -21), (-4.6, -16), (-2.6, -12)], 0xffffff, 1.3), f.line([(5.4, -20.6), (5.0, -15.6), (3.2, -12)], G[1], .7)))
    f.part(blob([(-8.2, -22.0, 1), (-8.2, -24.0, 1), (8.2, -24.0, 1), (8.2, -22.0, 1)]), G, .6, .4)
    star = [((3.1 if i % 2 == 0 else 1.35) * math.sin(i * math.pi / 5), -16.6 - (3.1 if i % 2 == 0 else 1.35) * math.cos(i * math.pi / 5), 1) for i in range(10)]
    f.part(blob(star), (0xe8362a, 0xa01a22, 0xff8a6a), .5, .3)
    f.c.restore()
_shovel = Fig.shovel
def held(s, *a):
    if a[0] == 'cup': cup(s, *a[1:])
    else: _shovel(s, *a)
Fig.shovel = held

def champ(i):
    k = 0.0 if i < 2 else min(1.0, (i - 1) / 4.0) if i < 6 else 1.0
    s = math.sin((i - 6) / 6 * 2 * math.pi) if i >= 6 else 0.0; b = .5 * (i % 2) if i < 2 else 0
    e = sm(k)
    low = dict(hip=(0, -33.8), lean=2, near=(-4.6, -5), far=(4.8, -5), hn=(12.6, 11.4 - b), hf=(10.6, 11.2 - b), en=1, ef=1, head=6, eye=1.0, mouth='smile', chest=.4 + b, sway=1.0, fringe=0.0, tsway=0.0)
    mid = dict(low, hip=(0, -32.0), hn=(14.4, -7), hf=(13.4, -8), en=1, ef=1, head=-2, mouth='open', sway=10.0, fringe=-1.0)
    high = dict(low, hip=(0, -34.2 + .35 * s), lean=-4, hn=(-.6 + .5 * s, -18.3 + .2 * abs(s)), hf=(7.0 + .5 * s, -17.0 + .2 * abs(s)), en=-1, ef=1, head=-8, mouth='open', chest=1.0, sway=6 * s - 4, fringe=.9 * s, tsway=1.4 * s)
    q = keyed([(0, low), (.5, mid), (1, high)], k); q['eye'] = 0.0 if i in (8, 9) else 1.0
    q.update(mood='glad', handn='fist', handf='fist', hold=True)
    q['shovel'] = lambda wn, wf: ('cup', (wn[0] + wf[0]) / 2 + 1.2 * (1 - e), (wn[1] + wf[1]) / 2 + 1.6 - .8 * e, .9)
    return q

def clap(r, fr):
    P = dict(breath=.4, ny=-50.6, eye=1.0, mouth='grin' if r != 0 else 'smile', mood='glad', nohelmet=True)
    if fr < 3:
        w = 4.6 if fr == 0 else .9; y = -42.6 if fr == 0 else -43.4
        P.update(L=((-10.4, -39.4), (-w - 1.6, y), 'open'), R=((10.4, -39.4), (w + 1.6, y), 'open'), eye=0.0 if fr == 2 else 1.0, tilt=(-2, 1, 3)[fr], hs=(0, .4, .8)[fr])
    else:
        u = fr - 3; P.update(L=((-12.8, -50.4 - u), (-13.6 - u, -60.6 - u * 1.4), 'fist' if r in (0, 1) else 'open'), R=((12.8, -50.4 - u), (13.6 + u, -60.6 - u * 1.4), 'fist' if r in (0, 1) else 'open'), mouth='open', tilt=(-3, 3)[u], hs=(1, -1)[u], jump=(.0, 2.6)[u], bend=(.8, 0)[u])
    return P

if __name__ == '__main__':
    fr = [render(champ(i), PX, HB) for i in range(12)]; w, h = fr[0].size
    H = Image.new('RGBA', (w * 6, h * 2), (0, 0, 0, 0)); [H.paste(im, (i % 6 * w, i // 6 * h)) for i, im in enumerate(fr)]
    rw, rh = int((RB[2] - RB[0]) * PX), int((RB[3] - RB[1]) * PX); S = Image.new('RGBA', (rw * 5, rh * 5), (0, 0, 0, 0))
    for r, R in enumerate(BR.RIVALS):
        for i in range(5): S.paste(render(clap(r, i), PX, RB, fn=BR.fdraw(R), lw=.5), (i * rw, r * rh))
    bleed(H).save(OUT + 'champion.bytes', 'PNG'); bleed(S).save(OUT + 'rivals_win.bytes', 'PNG'); print('hero', w, h, H.size, 'rivals', rw, rh, S.size)
    if len(sys.argv) > 1:
        V = Image.new('RGBA', (H.width + S.width, max(H.height, S.height)), (64, 50, 96, 255)); V.alpha_composite(H, (0, 0)); V.alpha_composite(S, (H.width, 0)); V.convert('RGB').save(sys.argv[1])
