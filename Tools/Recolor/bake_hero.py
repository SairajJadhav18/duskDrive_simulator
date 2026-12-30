"""Bakes every pose of the intro hero from figure.py into two sheets: hero_hd (normal shots, 1:1 at 1080p) and hero_close
(the wake-up close-up, 1:1 at 1080p when the camera is pushed in), plus hero_map.txt saying where each frame sits.
Usage: python3 bake_hero.py [preview folder]"""
import math, os, sys
from figure import *
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Resources/Intro/')
HD, CLOSE = 4.5, 13.05                                 # sheet pixels per figure unit
sm = lambda x: (lambda k: k * k * (3 - 2 * k))(max(0.0, min(1.0, x)))

def blend(a, b, k):
    if isinstance(a, tuple): return tuple(blend(x, y, k) for x, y in zip(a, b))
    if isinstance(a, (int, float)) and not isinstance(a, bool): return a + (b - a) * k
    return a if k < 0.5 else b
def keyed(keys, x):
    """keys = [(time, pose)], poses hold only numbers, tuples and names"""
    for (t0, a), (t1, b) in zip(keys, keys[1:]):
        if x <= t1:
            k = sm((x - t0) / (t1 - t0)); return {n: blend(a[n], b.get(n, a[n]), k) for n in a}
    return dict(keys[-1][1])

# ---- standing, walking, running ----
def stand(i, n=6, eye=1.0):
    b = math.sin(i / n * 2 * math.pi)
    return dict(hip=(0, -34 + 0.12 * b), chest=0.3 + 0.35 * b, near=(-3.2, -5), far=(3.4, -5), hn=(1.2, 17.6 + .2 * b), hf=(3.0, 17.2), sway=1.6 * b, fringe=0.25 * b, eye=eye, mouth='flat', tsway=0.3 * b)
def foot(ph, S, d, lift, toe):
    ph %= 1.0
    if ph < d:
        k = ph / d; off = sm((k - 0.72) / 0.28); return (S * (0.5 - k), -5 - 2.6 * off), 34 * off * toe - 14 * sm(1 - k / 0.18)
    k = (ph - d) / (1 - d); e = sm(k)
    return (S * (e - 0.5), -5 - lift * math.sin(math.pi * k ** 0.85) - 2.6 * (1 - k)), (34 * toe + 26 * math.sin(math.pi * min(1, k * 1.6))) * (1 - k) - 14 * k
WALK_S, WALK_D, RUN_S, RUN_D = 22.0, 0.58, 21.0, 0.36
def walk(i, n=12):
    p = i / n; a = 2 * math.pi * p; (n0, f0), (n1, f1) = foot(p, WALK_S, WALK_D, 4.2, 1), foot(p + .5, WALK_S, WALK_D, 4.2, 1); s = math.cos(a)
    return dict(hip=(0.5, -33.4 + 0.75 * math.cos(2 * a + 2.6)), lean=4, near=n0, far=n1, fn=f0, ff=f1, hn=(0.5 - 8 * s, 16.4 - abs(s) * 1.2), hf=(1 + 8 * s, 16.2 - abs(s) * 1.2), sway=3 * math.sin(2 * a), fringe=.5 * math.sin(2 * a), tsway=1.2 + math.sin(2 * a))
def run(i, n=12):
    p = i / n; a = 2 * math.pi * p; (n0, f0), (n1, f1) = foot(p, RUN_S, RUN_D, 14, 1), foot(p + .5, RUN_S, RUN_D, 14, 1); s = math.cos(a - .35)
    return dict(hip=(0, -32.6 - 1.7 * math.cos(2 * a - 4.2)), lean=15, near=n0, far=n1, fn=f0, ff=f1, hn=(2.5 - 10 * s, 9.5 - 3.5 * -s), hf=(3 + 10 * s, 8.5 - 3.5 * s), en=1, ef=1, handn='fist', handf='fist',
                sway=10 + 6 * math.sin(2 * a), spread=.8, fringe=1.5 + math.sin(2 * a), head=-6, tsway=3 + 1.5 * math.sin(2 * a), mood='grit', mouth='open')
def point(i): return dict(hip=(0, -34), lean=3, near=(-4.5, -5), far=(4.5, -5), hn=(-2.5, 17), hf=(17.6, -5 + .5 * i), handf='point', mood='glad', mouth='open' if i else 'smile', chest=.3, sway=2 * i)
def work(i, n=8):
    s = math.sin(i / n * 2 * math.pi); c = math.cos(i / n * 2 * math.pi)
    return dict(hip=(-1, -24 + .4 * s), lean=17 + 2.0 * s, near=(-11, -5), far=(11.5, -5), hn=(13.5 + 2 * c, 3.6 - 2.6 * s), hf=(14.5 + 2 * c, 1.4 - 2.6 * s), handn='fist', handf='fist', mood='grit', mouth='grit' if s > 0.2 else 'flat', sway=4 * c, fringe=.8 * c, tsway=-.6 * c)
def cheer(i, n=6):
    s = math.sin(i / n * 2 * math.pi)
    return dict(hip=(0, -33.6 + .3 * s), lean=-5, near=(-5, -5), far=(5, -5), hn=(1.5 + 1.6 * s, -18.4), en=-1, handn='fist', hf=(9.5, 5 + s), ef=1, handf='fist', head=-14, eye=1, look=.4, mood='glad', mouth='open', chest=.8, sway=8 * s, fringe=s, tsway=s)

# ---- the shovel ----
def dig(i, n=20):
    G, B = 'grit', 'flat'
    K = [(0.00, dict(hip=(-2, -29.5), lean=6, sh=(-9.5, -32), sa=20, sand=0.0, head=8, sway=0, fringe=0, mouth=B)),
         (0.17, dict(hip=(4, -26.5), lean=30, sh=(3.5, -25), sa=26, sand=0.0, head=6, sway=12, fringe=-1.4, mouth=G)),
         (0.23, dict(hip=(4.5, -26), lean=32, sh=(5.0, -24.5), sa=27, sand=0.0, head=6, sway=4, fringe=.8, mouth=G)),
         (0.40, dict(hip=(1, -25), lean=24, sh=(0.0, -19.5), sa=8, sand=1.0, head=8, sway=-3, fringe=.4, mouth=G)),
         (0.55, dict(hip=(-1, -30), lean=2, sh=(-4, -33), sa=-14, sand=1.0, head=2, sway=-6, fringe=1.2, mouth=G)),
         (0.68, dict(hip=(-2, -31.5), lean=-11, sh=(-5, -36), sa=-64, sand=0.9, head=-8, sway=6, fringe=1.4, mouth='open')),
         (0.72, dict(hip=(-2.2, -31.5), lean=-13, sh=(-5, -36.5), sa=-76, sand=0.0, head=-10, sway=10, fringe=0, mouth='open')),
         (1.00, dict(hip=(-2, -29.5), lean=6, sh=(-9.5, -32), sa=20, sand=0.0, head=8, sway=0, fringe=0, mouth=B))]
    q = keyed(K, i / n); h = q['hip']; le = math.radians(q['lean'])
    up = lambda x, y: (h[0] + x * math.cos(le) - y * math.sin(le), h[1] + x * math.sin(le) + y * math.cos(le))
    s0, s1 = up(-1.6, -13.4), up(3.0, -13.2); a = q['sa']; p = q['sh']
    g0, g1 = add(p, vec(a, 1.5)), add(p, vec(a, 14.5))
    q.update(near=(-10, -5), far=(10, -5), hn=(g0[0] - s0[0], g0[1] - s0[1]), hf=(g1[0] - s1[0], g1[1] - s1[1]), handn='fist', handf='fist', mood='grit', shovel=lambda wn, wf: (p, a, q['sand']), tsway=q['sway'] * .15)
    return q

def digrun(i, n=12):
    """running with the shovel carried in both hands"""
    q = run(i, n); b = 1.2 * math.sin(4 * math.pi * i / n)
    q.update(lean=12, hn=(5.5, 14.5 + b * .5), hf=(13.0, 7.0 + b), en=1, ef=1, mouth='grit', shovel=lambda wn, wf: (add(wn, vec(ang(wn, wf), -11)), ang(wn, wf), 0.0)); return q
def planted(fig, P): fig.shovel((0, -37.5), 86, 0.0)

# ---- asleep, waking, sitting, stretching, getting up ----
LIE = dict(hip=(1, -5.2), lean=-87.0, headfollow=1.0, head=4.0, near=(29.5, -4.6), far=(28.5, -6.2), fn=-76.0, ff=-70.0, hn=(14.5, -4.5), hf=(17.5, 5.0), sway=78.0, spread=.55, chest=0.0, eye=0.0, look=0.0, mouth='flat', mood='calm', tail=-60.0, tsway=0.0, fringe=0.0, en=1, ef=-1, kn=-1, kf=-1, handn='relax', handf='relax')
SIT = dict(LIE, hip=(2, -5.4), lean=-7.0, headfollow=.4, head=4.0, near=(27.5, -4.6), far=(19, -5), fn=-74.0, ff=0.0, hn=(-8.5, 12.6), hf=(13.5, 4.0), sway=0.0, spread=1.0, eye=1.0, tail=-62.0, en=1)
def lie(i, n=4):
    b = math.sin(i / n * 2 * math.pi); return dict(LIE, chest=.6 + .9 * b, hn=(14.5, -4.8 - .8 * b), mouth='open' if b < -.2 else 'flat')
def lieopen(i): return dict(LIE, chest=.5, eye=(.45, 1.0)[i], mood='worry')
def rise(i, n=7):
    k = (i + 1) / (n + 1); q = keyed([(0, dict(LIE, eye=1.0, chest=.5)), (.45, dict(LIE, lean=-55.0, headfollow=.9, head=8.0, hip=(1.4, -5.3), near=(29, -4.6), far=(25, -5), ff=-30.0, hn=(-5.5, 9.0), hf=(12, 5), en=1, sway=52.0, spread=.8, eye=.8, mouth='grit')), (1, dict(SIT))], k); q['mood'] = 'worry'; return q
def sit(i, n=4, eye=1.0):
    b = math.sin(i / n * 2 * math.pi); return dict(SIT, chest=.3 + .4 * b, sway=1.8 * b, fringe=.3 * b, mood='worry', eye=eye, head=4 + .6 * b)
def back(i): return dict(sit(0), headflip=True, eye=(.1, 1.0)[i], look=.5, head=0)
STR = dict(SIT, lean=-14.0, head=-16.0, hn=(-2.5, -18.4), hf=(5.5, -18.2), en=-1, ef=-1, eye=0.0, mouth='yawn', chest=1.0, handn='fist', handf='open', sway=-8.0)
def stretch(i, n=8):
    a = i / (n - 1); return keyed([(0, dict(SIT, en=-1, ef=-1, hn=(9, 12), handn='fist')), (.3, dict(SIT, en=-1, ef=-1, hn=(14, -3), hf=(15.5, -4), handn='fist', eye=.4, mouth='yawn')), (.62, STR), (.8, dict(STR, lean=-17.0, sway=-12.0)), (1, dict(STR, lean=-10.0, hn=(8, -14), hf=(12, -12), eye=.5, mouth='flat'))], a)
def getup(i, n=8):
    a = (i + 1) / (n + 1); st = dict(SIT, **stand(0)); st.update(lean=0.0, headfollow=.4, head=0.0, spread=1.0, fn=0.0, ff=0.0, tail=0.0)
    c = dict(st, hip=(1, -11.5), lean=26.0, near=(5, -5), far=(15, -5), hn=(-5.5, 13.5), hf=(12, 9), tail=-35.0, head=-10.0, sway=8.0, mouth='grit')
    d = dict(st, hip=(2.5, -22), lean=30.0, near=(-1.5, -5), far=(9, -5), hn=(9, 14), hf=(9, 13), head=-12.0, sway=-4.0)
    return keyed([(0, dict(SIT)), (.35, c), (.66, d), (1, st)], a)

_head = Fig.head
def head(s, p, a, *k, **kw):
    if not getattr(s, 'mirror', False): return _head(s, p, a, *k, **kw)
    s.c.save(); s.c.translate(p[0], 0); s.c.scale(-1, 1); s.c.translate(-p[0], 0); _head(s, p, -a, *k, **kw); s.c.restore()
Fig.head = head
_tail = Fig.ponytail
def ponytail(s, p, a, *k, **kw):
    if not getattr(s, 'mirror', False): return _tail(s, p, a, *k, **kw)
    s.c.save(); s.c.translate(p[0], 0); s.c.scale(-1, 1); s.c.translate(-p[0], 0); _tail(s, p, -a, *k, **kw); s.c.restore()
Fig.ponytail = ponytail
def posed(fig, P): fig.mirror = P.get('headflip', False); draw(fig, P)
def hat(fig, P):
    m = (0xe6c266, 0xa9782e, 0xfff0a8); fig.part(blob([(-6.2, 0.2), (-5.4, -4.2), (0, -5.6), (5.4, -4.2), (6.2, 0.2)]), m, 1.4, .5, inside=lambda: [fig.line([(-6, -3.6 + j * 1.1), (0, -4.3 + j * 1.1), (6, -3.6 + j * 1.1)], m[1], .26) for j in range(5)])
    fig.part(blob([(-6.3, -1.9), (0, -1.2), (6.3, -1.9), (6.4, .3), (0, 1), (-6.4, .3)]), (0xd8322c, 0x8a1c26, 0xff6a50), .7, .3)
    fig.part(blob([(-11.5, .6), (-6, -.6), (0, -.1), (6, -.6), (11.5, .6), (6, 2.2), (0, 2.6), (-6, 2.2)]), m, .9, .45, inside=lambda: [fig.line([(-10, .5 + j * .5), (0, 1.0 + j * .5), (10, .5 + j * .5)], m[1], .22) for j in range(3)])

WINDOW = [(-10.6, -7.9), (.7, -7.9), (7.0, -1.9), (6.4, -1.4), (-10.6, -1.4)]      # the glass of the side window in car.bytes, seen from the cell's origin
def driver(fig, P):
    """what shows of him through the car's side window; nothing may reach past the glass, so he is cut to its shape"""
    c = fig.c; c.save(); w = skia.Path(); w.addPoly([skia.Point(*q) for q in WINDOW], True); c.clipPath(w, doAntiAlias=True)
    c.translate(-3.0, .1); c.scale(.47, .47); q = dict(hip=(-3, 14), lean=4, hn=(12, 6), hf=(12, 5), handn='fist', handf='fist', mood='glad', mouth='smile', spread=.6, sway=14, near=(20, 14), far=(20, 14), eye=P['e'])
    draw(fig, q); c.restore()

def frames(sheet):
    r = lambda n, f, *a: [(n, f(i, *a)) for i in range(a[0] if a else 1)]
    if sheet == 'close':
        return ([('lie', lie(i)) for i in range(4)] + [('lieopen', lieopen(i)) for i in range(2)] + [('rise', rise(i)) for i in range(7)] + [('sit', sit(i)) for i in range(4)] + [('sitblink', sit(0, eye=0.0))]
                + [('back', back(i)) for i in range(2)] + [('stretch', stretch(i)) for i in range(8)] + [('getup', getup(i)) for i in range(8)] + [('stand', stand(0))] + [('hat', None)])
    return ([('stand', stand(i)) for i in range(6)] + [('blink', stand(0, eye=0.0))] + [('walk', walk(i)) for i in range(12)] + [('run', run(i)) for i in range(12)] + [('point', point(i)) for i in range(2)]
            + [('work', work(i)) for i in range(8)] + [('cheer', cheer(i)) for i in range(6)] + [('dig', dig(i)) for i in range(20)] + [('digrun', digrun(i)) for i in range(12)] + [('planted', dict(fn=planted))] + [('driver', dict(fn=driver, e=1.0)), ('driver', dict(fn=driver, e=0.0))])

BOX = (-46, -84, 52, 8)
def trimmed(P, scale):
    im = render(P or {}, scale, BOX, fn=hat if P is None else P.get('fn', posed) if callable(P.get('fn')) else posed); b = im.getchannel('A').getbbox(); return im.crop(b), b[0] / scale + BOX[0], b[1] / scale + BOX[1]
def pack(items, W):
    """shelves, tallest first; returns the sheet and each frame's place"""
    order = sorted(range(len(items)), key=lambda i: -items[i][0].height); pos = {}; x = y = 2; hh = 0
    for i in order:
        w, h = items[i][0].size
        if x + w + 2 > W: x, y, hh = 2, y + hh + 3, 0
        pos[i] = (x, y); x += w + 3; hh = max(hh, h)
    S = Image.new('RGBA', (W, (y + hh + 5) // 4 * 4), (0, 0, 0, 0))
    for i in pos: S.paste(items[i][0], pos[i])
    return S, pos
def bleed(im):
    """give clear pixels next to an edge that edge's colour, so filtering never pulls in a dark fringe"""
    a = np.array(im); rgb = a[..., :3].astype(np.int32); solid = a[..., 3] > 0
    for _ in range(2):
        acc = np.zeros_like(rgb); n = np.zeros(solid.shape, np.int32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            m = np.roll(solid, (dy, dx), (0, 1)); acc += np.roll(rgb, (dy, dx), (0, 1)) * m[..., None]; n += m
        g = ~solid & (n > 0); rgb[g] = acc[g] // n[g][:, None]; solid |= g
    a[..., :3] = rgb; return Image.fromarray(a)

if __name__ == '__main__':
    txt = []
    for sheet, scale, W in (('hd', HD, 2048), ('close', CLOSE, 4096)):
        fr = frames(sheet); items = [trimmed(P, scale) for _, P in fr]; S, pos = pack(items, W); S = bleed(S)
        S.save(OUT + 'hero_%s.bytes' % sheet, 'PNG'); print(sheet, S.size, len(fr))
        for i, (n, _) in enumerate(fr): txt.append('%s %s %d %d %d %d %.3f %.3f' % (sheet, n, *pos[i], *items[i][0].size, items[i][1], items[i][2]))
    open(OUT + 'hero_map.txt', 'w', newline='\n').write('\n'.join(txt) + '\n')
