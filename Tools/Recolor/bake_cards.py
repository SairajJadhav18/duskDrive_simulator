"""The big introduction cards: for each rival one picture, 756 x 936 (dot for dot at 1080p), with a paint-splash background in the driver's
colours, the driver in an action pose, the name up the left side and the car's racing number. Everything is drawn here: the lettering too.
Bakes card_art.bytes, five side by side. The game draws the badges, the car, the story and the frame on top. Usage: python3 bake_cards.py [preview.png]"""
import random, sys
from bake_hero import *
import bake_rivals as BR
from bake_rivals import WHITE, BLACK, tone, helmet, sleeve, fhead
from PIL import ImageFilter, ImageChops
W, H, U = 756, 936, 10.7                              # pixels, and pixels a figure unit
COL = [0x06d6a0, 0x4cc9f0, 0xef476f, 0xffd166, 0xc77dff]; SEC = [0xe8fff4, 0xff8a22, 0xff9a4a, 0x2fae5a, 0xffc23e]; NUM = ['51', '64', '76', '1', '28']

# ---- lettering: thick bars on a 4 x 6 grid, leaning like a sports title ----
GL = {'A': [[(0, 6), (0, 1.2), (1.2, 0), (2.8, 0), (4, 1.2), (4, 6)], [(0, 3.7), (4, 3.7)]], 'C': [[(4, 0), (1.2, 0), (0, 1.2), (0, 4.8), (1.2, 6), (4, 6)]], 'E': [[(4, 0), (0, 0), (0, 6), (4, 6)], [(0, 3), (3.4, 3)]],
      'H': [[(0, 0), (0, 6)], [(4, 0), (4, 6)], [(0, 3), (4, 3)]], 'I': [[(0, 0), (0, 6)]], 'J': [[(4, 0), (4, 4.8), (2.8, 6), (1.2, 6), (0, 4.8), (0, 4)]], 'L': [[(0, 0), (0, 6), (4, 6)]],
      'M': [[(0, 6), (0, 0), (2.5, 3.2), (5, 0), (5, 6)]], 'N': [[(0, 6), (0, 0), (4, 6), (4, 0)]], 'O': [[(1.2, 0), (2.8, 0), (4, 1.2), (4, 4.8), (2.8, 6), (1.2, 6), (0, 4.8), (0, 1.2), (1.2, 0), (2, 0)]],
      'P': [[(0, 6), (0, 0), (2.8, 0), (4, 1.1), (4, 2.6), (2.8, 3.7), (0, 3.7)]], 'R': [[(0, 6), (0, 0), (2.8, 0), (4, 1.1), (4, 2.6), (2.8, 3.7), (0, 3.7)], [(2, 3.7), (4, 6)]],
      'S': [[(4, 0), (1.2, 0), (0, 1.1), (0, 2), (1.1, 3), (2.9, 3), (4, 4), (4, 4.9), (2.8, 6), (0, 6)]], 'T': [[(0, 0), (4.4, 0)], [(2.2, 0), (2.2, 6)]], 'U': [[(0, 0), (0, 4.8), (1.2, 6), (2.8, 6), (4, 4.8), (4, 0)]],
      'V': [[(0, 0), (2.2, 6), (4.4, 0)]], 'X': [[(0, 0), (4.2, 6)], [(4.2, 0), (0, 6)]], '1': [[(0, 1), (1.4, 0), (1.4, 6)]], '2': [[(0, 0), (2.8, 0), (4, 1.1), (4, 2.2), (0, 6), (4, 6)]], '4': [[(3, 6), (3, 0), (0, 4), (4.2, 4)]],
      '5': [[(4, 0), (0, 0), (0, 2.6), (2.8, 2.6), (4, 3.6), (4, 4.9), (2.8, 6), (0, 6)]], '6': [[(3.6, 0), (1.2, 0), (0, 1.2), (0, 4.8), (1.2, 6), (2.8, 6), (4, 4.8), (4, 3.8), (2.8, 2.8), (0, 2.8)]],
      '7': [[(0, 0), (4, 0), (1.4, 6)]], '8': [[(1.2, 0), (2.8, 0), (4, 1), (4, 2), (2.8, 3), (1.2, 3), (0, 4), (0, 5), (1.2, 6), (2.8, 6), (4, 5), (4, 4), (2.8, 3), (1.2, 3), (0, 2), (0, 1), (1.2, 0), (2, 0)]]}
def width(s, gap=1.9): return sum(max(p[0] for l in GL[c] for p in l) + gap for c in s) - gap
def letters(cv, s, size, color, thick, skew=-.2, gap=1.9):
    """top left corner at the origin; size = pixels a grid step"""
    cv.save(); cv.skew(skew, 0); x = 0
    for c in s:
        for l in GL[c]:
            p = skia.Path(); p.moveTo((x + l[0][0]) * size, l[0][1] * size); [p.lineTo((x + a) * size, b * size) for a, b in l[1:]]
            cv.drawPath(p, skia.Paint(AntiAlias=True, Color=color, Style=skia.Paint.kStroke_Style, StrokeWidth=thick * size, StrokeCap=skia.Paint.kSquare_Cap, StrokeJoin=skia.Paint.kMiter_Join, StrokeMiter=1.9))
        x += max(p[0] for l in GL[c] for p in l) + gap
    cv.restore()

# ---- the paint splash ----
def splash(cv, r):
    R = random.Random(40 + r); c, s = COL[r], SEC[r]; base = mix(c, 0x120a20, .84)
    cv.drawPaint(skia.Paint(Shader=skia.GradientShader.MakeLinear([(0, 0), (W, H)], [col(mix(c, 0x120a20, .62)), col(base), col(0x0c0714)])))
    def brush(x, y, a, ln, wd, color, al):
        """one dry stroke: many bristles, each starting and stopping where it likes"""
        cv.save(); cv.translate(x, y); cv.rotate(a); n = int(wd / 3.2)
        for i in range(n):
            q = (i / (n - 1) - .5) * 2; e = 1 - abs(q) ** 3 * .35; y0 = q * wd / 2; x0 = -ln / 2 * e + R.uniform(-50, 40); x1 = ln / 2 * e + R.uniform(-110, 50)
            k = color if R.random() < .72 else mix(color, 0xffffff if R.random() < .5 else 0x120a20, R.uniform(.1, .35)); parts = [(x0, x1)]
            if R.random() < .4: m = R.uniform(x0 + (x1 - x0) * .55, x1); parts = [(x0, m), (m + R.uniform(8, 40), x1)]
            for u, v in parts:
                if v > u: cv.drawLine(u, y0, v, y0 + R.uniform(-3, 3), skia.Paint(AntiAlias=True, Color=col(k, int(al * R.uniform(.75, 1))), StrokeWidth=R.uniform(2.6, 5.6), StrokeCap=skia.Paint.kRound_Cap))
        cv.restore()
    def blot(x, y, rad, color, al):
        n = 15; pts = []
        for i in range(n): an = i / n * 2 * math.pi; q = rad * R.uniform(.62, 1.05) * (1.5 if R.random() < .2 else 1); pts.append((x + math.cos(an) * q, y + math.sin(an) * q))
        cv.drawPath(blob(pts), skia.Paint(AntiAlias=True, Color=col(color, al)))
        for i in range(int(rad / 3.2)):
            an = R.uniform(0, 7); d = rad * R.uniform(1.05, 2.3); q = rad * R.uniform(.02, .13); cv.drawCircle(x + math.cos(an) * d, y + math.sin(an) * d, q, skia.Paint(AntiAlias=True, Color=col(color, al)))
    brush(150, 690, -52, 1200, 330, mix(c, 0x120a20, .45), 235); brush(470, 300, -52, 1150, 300, c, 240); brush(620, 660, -52, 800, 190, s, 235); brush(210, 250, -52, 620, 120, mix(s, c, .25), 225)
    blot(560, 170, 92, mix(c, 0xffffff, .25), 235); blot(300, 560, 110, s, 200); blot(690, 480, 60, 0x120a20, 200); blot(110, 480, 70, mix(c, 0x120a20, .3), 235); blot(420, 90, 46, s, 230)
    for i in range(24):                                                            # halftone dots fading out of the top corner
        for j in range(20):
            q = 5.4 - (i + j) * .2
            if q > .5: cv.drawCircle(W - 12 - i * 15 - (j % 2) * 7, 16 + j * 13, q, skia.Paint(AntiAlias=True, Color=col(0x120a20, 105)))
    for i in range(34):                                                            # speed lines along the strokes
        x, y, ln = R.uniform(-60, W), R.uniform(0, H), R.uniform(60, 330); d = math.radians(-52); cv.drawLine(x, y, x + math.cos(d) * ln, y + math.sin(d) * ln, skia.Paint(AntiAlias=True, Color=col(0xffffff if i % 3 else 0x120a20, R.randint(40, 120)), StrokeWidth=R.uniform(1, 3.4)))
    for i in range(130): cv.drawCircle(R.uniform(0, W), R.uniform(0, H), R.uniform(.8, 3.6), skia.Paint(AntiAlias=True, Color=col(R.choice([0xffffff, s, 0x120a20]), R.randint(90, 220))))
    for i in range(7): x = R.uniform(140, W - 40); y = R.uniform(120, 480); ln = R.uniform(40, 150); cv.drawLine(x, y, x, y + ln, skia.Paint(AntiAlias=True, Color=col(c, 210), StrokeWidth=R.uniform(4, 8), StrokeCap=skia.Paint.kRound_Cap)); cv.drawCircle(x, y + ln, 5.5, skia.Paint(AntiAlias=True, Color=col(c, 210)))
    # dark on the left for the name, and at the foot for the words
    cv.drawRect(skia.Rect.MakeWH(W, H), skia.Paint(Shader=skia.GradientShader.MakeLinear([(0, 0), (250, 0)], [col(0x0c0714, 200), col(0x0c0714, 0)])))
    cv.drawRect(skia.Rect.MakeWH(W, H), skia.Paint(Shader=skia.GradientShader.MakeLinear([(0, 560), (0, H)], [col(0x0c0714, 0), col(0x0c0714, 235)])))

# ---- the drivers in action ----
def leg(f, R, hip, kn, an, fa, sd):
    m = R.suit; tr = R.trim; bt = R.k.get('boot', WHITE)
    f.at(an[0], an[1], fa); f.part(blob([(-2.4, -.6), (2.2, -.8), (2.9, 2.0), (3.6, 3.6, 1), (-2.8, 3.6, 1), (-2.6, 1.6)]), bt, .9, .4); f.part(blob([(-3.0, 2.9, 1), (3.6, 2.9, 1), (3.8, 4.0), (-3.0, 4.0)]), tr, .4, 0); f.pop()
    def inside():
        d = mix(m[1], LINE, .25); f.line([add(hip, (sd * 2.6, 0)), add(kn, (sd * 2.5, 0)), add(an, (sd * 1.7, 0))], tr[0], 1.1); f.line([add(hip, (sd * 1.7, 0)), add(kn, (sd * 1.6, 0)), add(an, (sd * .9, 0))], WHITE[0], .3)
        for k, w in ((.86, 2.2), (.97, 2.0)): p = lerp(hip, kn, k); f.line([add(p, (-2.4, -.3)), add(p, (.6, .6))], d, .36)
        for k in (.12, .24): p = lerp(kn, an, k); f.line([add(p, (-2.2, .4)), add(p, (.4, .1))], d, .36)
    f.part(tube([hip, lerp(hip, kn, .5), kn, lerp(kn, an, .5), an], [3.9, 3.8, 3.2, 3.0, 2.5]), m, 1.5, .5, inside=inside)
    f.part(tube([lerp(kn, an, .8), lerp(kn, an, .98)], [2.9, 2.8], caps=False), bt, .7, .3)
def wheel(f, x, y, rad, a, c):
    f.at(x, y, a); cv = f.c
    ring = lambda q, w, k: cv.drawCircle(0, 0, q, skia.Paint(AntiAlias=True, Color=col(k), Style=skia.Paint.kStroke_Style, StrokeWidth=w))
    for an in (0, 180, 90): e = vec(an, rad - .6); f.line([(0, 0), e], LINE, 2.6); f.line([(0, 0), e], 0xb9b4c6, 1.8)
    ring(rad, 2.9, LINE); ring(rad, 2.1, 0x34304a); ring(rad + .35, .5, 0x6a6690)
    for an in (-60, -120): cv.drawArc(skia.Rect.MakeLTRB(-rad, -rad, rad, rad), an - 13, 26, False, skia.Paint(AntiAlias=True, Color=col(c), Style=skia.Paint.kStroke_Style, StrokeWidth=2.1))
    f.part(blob([(-2.1, -1.5), (0, -2.2), (2.1, -1.5), (1.8, 1.4), (0, 2.1), (-1.8, 1.4)]), tone(c), .6, .4); f.pop()
def spanner(f, x, y, a):
    S = (0xd4d8e4, 0x8086a0, 0xffffff); f.at(x, y, a)
    f.part(blob([(-9, -1.2, 1), (15, -1.5, 1), (15, 1.5, 1), (-9, 1.2, 1)]), S, .8, .4, inside=lambda: f.line([(-5, 0), (11, 0)], S[1], .7))
    f.part(blob([(14, -2.2), (17, -4.6), (21.6, -4.4), (23.2, -2.4, 1), (19, -1.7, 1), (18.4, 0), (19, 1.7, 1), (23.2, 2.4, 1), (21.6, 4.4), (17, 4.6), (14, 2.2)]), S, 1.1, .5)
    f.part(blob([(-13.4, 0), (-12, -2.8), (-9, -2.7), (-7.8, 0), (-9, 2.7), (-12, 2.8)]), S, .8, .4); f.c.drawCircle(-10.6, 0, 1.2, skia.Paint(AntiAlias=True, Color=col(LINE))); f.pop()
def flag(f, x, y, a):
    f.at(x, y, a); f.part(blob([(-.55, 12, 1), (-.55, -30, 1), (.55, -30, 1), (.55, 12, 1)]), (0xc9a15a, 0x8a5f2a, 0xf4dca0), .4, .2)
    top = lambda u: -29.5 + 1.6 * math.sin(u * .42) + u * .06; hh = 14.5
    pts = [(u, top(u)) for u in range(0, 25, 3)] + [(u, top(u) + hh) for u in range(24, -1, -3)]; pts[0] += (1,); pts[8] += (1,); pts[9] += (1,); pts[-1] += (1,)
    def checks():
        for i in range(8):
            for j in range(5):
                if (i + j) & 1: u0, u1 = i * 3, i * 3 + 3; q = skia.Path(); q.addPoly([skia.Point(u0, top(u0) + j * 2.9), skia.Point(u1, top(u1) + j * 2.9), skia.Point(u1, top(u1) + j * 2.9 + 2.9), skia.Point(u0, top(u0) + j * 2.9 + 2.9)], True); f.fill(q, 0x221a34)
        for u in (4, 11.5, 19): f.line([(u, top(u)), (u + .6, top(u) + hh)], 0x120a20, 1.8, 46)
    f.part(blob(pts), (0xfdfaf2, 0xc6c1d6, 0xffffff), .8, .3, inside=checks); f.pop()
def near(f, R, x, y, a, kind, s, flip=False):
    """a hand thrust towards us, so it is large"""
    f.c.save(); f.c.translate(x, y); f.c.scale(s, s); f.hand(kind, 0, 0, a, flip, skin=R.trim); f.c.restore()

L0, R0 = (-7.2, -46.6), (7.2, -46.6)
def torso(f, R, P):
    f.c.save(); f.c.clipRect(skia.Rect.MakeLTRB(-40, -90, 40, -30.5)); BR.fbody(f, R, P); f.c.restore()
def go(r):
    R = BR.RIVALS[r]; HD = dict(ny=-50.4, eye=1.0)
    def mochi(f, P):                                                               # the champion: the chequered flag over one shoulder, a finger at us
        leg(f, R, (-2.8, -32), (-8.6, -20), (-10, -5), 6, -1); leg(f, R, (2.8, -32), (9.4, -21.5), (10.5, -6), -6, 1)
        flag(f, -13.4, -47.0, -9); torso(f, R, {}); sleeve(f, R, L0, (-14.2, -40.6), (-13.6, -48.0), 'fist'); fhead(f, R, dict(HD, tilt=-5, mouth='smirk', mood='cool'))
        sleeve(f, R, R0, (14.6, -41.4), (14.4, -48.6), 'fist', flip=True); near(f, R, 14.2, -49.4, -84, 'point', 1.55)
    def static(f, P):                                                              # in the air, one fist up
        leg(f, R, (-2.8, -32), (-11.5, -27.5), (-8.8, -14.5), 24, -1); leg(f, R, (2.8, -32), (8.4, -20), (15.2, -9), -32, 1)
        torso(f, R, {}); sleeve(f, R, R0, (15.6, -51.4), (17.2, -62.6), 'fist', flip=True); fhead(f, R, dict(HD, tilt=7, mouth='open', mood='glad', hs=-1.2))
        sleeve(f, R, L0, (-14.6, -44.4), (-10.6, -56.2), 'relax')
    def juniper(f, P):                                                             # a spanner as long as an arm, over the shoulder
        leg(f, R, (-2.8, -32), (-10, -21), (-13, -6), 8, -1); leg(f, R, (2.8, -32), (8.0, -20), (8.2, -5), 0, 1)
        spanner(f, -14.5, -52.4, -106); torso(f, R, {}); fhead(f, R, dict(HD, tilt=-6, mouth='grin', mood='glad', hs=1.2))
        sleeve(f, R, L0, (-14.4, -40.6), (-13.4, -50.0), 'fist'); sleeve(f, R, R0, (14.4, -40.0), (7.0, -34.4), 'fist', flip=True)
    def pixel(f, P):                                                               # hopping, the helmet held high
        leg(f, R, (-2.8, -32), (-11.6, -26), (-15.6, -13), 34, -1); leg(f, R, (2.8, -32), (11.4, -26.4), (15.0, -13), -34, 1)
        torso(f, R, {}); sleeve(f, R, L0, (-14.0, -52.0), (-13.2, -61.4), 'open'); fhead(f, R, dict(HD, tilt=5, mouth='open', mood='glad'))
        helmet(f, 13.6, -67.4, WHITE, R.trim[0]); sleeve(f, R, R0, (14.0, -51.4), (13.6, -60.8), 'open', flip=True)
    def nova(f, P):                                                                # one hand on the shades, a steering wheel in the other
        leg(f, R, (-2.8, -32), (-9, -20.5), (-9.4, -5), 0, -1); leg(f, R, (2.8, -32), (10.4, -22), (14.0, -7), -10, 1)
        torso(f, R, {}); fhead(f, R, dict(HD, tilt=5, mouth='grin', mood='cool'))
        sleeve(f, R, R0, (14.8, -43.6), (8.6, -53.4), 'thumb', flip=True); wheel(f, -14.2, -36.0, 7.6, -18, 0xffc23e); sleeve(f, R, L0, (-13.4, -46.6), (-13.8, -42.6), 'fist')
    return R, (mochi, static, juniper, pixel, nova)[r]
PLACE = [(350, 826, 4), (345, 836, -8), (368, 822, 5), (345, 846, 4), (372, 822, -5)]       # where the soles' centre stands, and the lean

def art(r):
    ss = 2; sf = skia.Surface(W * ss, H * ss); cv = sf.getCanvas(); cv.scale(ss, ss); splash(cv, r)
    bg = Image.fromarray(sf.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType), 'RGBA').resize((W, H), Image.BOX)
    R, fn = go(r); sf = skia.Surface(W * ss, H * ss); cv = sf.getCanvas(); cv.clear(0); cv.scale(ss, ss); x, y, a = PLACE[r]; cv.translate(x, y); cv.scale(U, U); cv.translate(0, -34); cv.rotate(a); cv.translate(0, 34); fn(Fig(cv, lw=.5), {})
    im = Image.fromarray(sf.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType), 'RGBA').convert('RGBa').resize((W, H), Image.BOX).convert('RGBA'); al = im.getchannel('A')
    big = al.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(1.2)); sh = ImageChops.offset(al, 16, 14).filter(ImageFilter.GaussianBlur(9))      # a cut-out: light edge, soft shadow behind
    k = (0x0c, 0x07, 0x14); bg.paste(Image.new('RGBA', (W, H), k + (255,)), (0, 0), sh.point(lambda v: int(v * .7))); bg.paste(Image.new('RGBA', (W, H), (255, 253, 246, 255)), (0, 0), big); bg.alpha_composite(im)
    # the name, reading upwards, and the number of the car
    sf = skia.Surface(W * ss, H * ss); cv = sf.getCanvas(); cv.clear(0); cv.scale(ss, ss); nm = BR.RIVALS[r].name; size = min(11.4, 396 / width(nm)); cv.save(); cv.translate(26, 606); cv.rotate(-90); th = 1.55
    for w, c, dx in ((3.5, 0x0c0714, 0), (th, mix(COL[r], 0xffffff, .12), 0)): cv.save(); cv.translate(14, 14); cv.scale(1, 1.34); letters(cv, nm, size, col(c), w); cv.restore()
    cv.restore()
    cv.drawPath(blob([(22, 28, 1), (124, 28, 1), (140, 44, 1), (140, 122, 1), (36, 122, 1), (22, 108, 1)]), skia.Paint(AntiAlias=True, Color=col(0x0c0714))); cv.drawPath(blob([(29, 35, 1), (121, 35, 1), (133, 47, 1), (133, 115, 1), (39, 115, 1), (29, 105, 1)]), skia.Paint(AntiAlias=True, Color=col(COL[r])))
    q = 8.6; cv.save(); cv.translate(81 - width(NUM[r]) * q / 2 + 5, 75 - 3 * q); letters(cv, NUM[r], q, col(0x120a20), 1.6, skew=-.16); cv.restore()
    bg.alpha_composite(Image.fromarray(sf.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType), 'RGBA').convert('RGBa').resize((W, H), Image.BOX).convert('RGBA'))
    return bg

if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(4) as ex: ims = list(ex.map(art, range(5)))
    S = Image.new('RGB', (W * 5, H)); [S.paste(im.convert('RGB'), (i * W, 0)) for i, im in enumerate(ims)]
    S.save(OUT + 'card_art.bytes', 'PNG'); print(S.size, os.path.getsize(OUT + 'card_art.bytes') // 1024, 'KB')
    if len(sys.argv) > 1: S.resize((W * 5 // 2, H // 2), Image.LANCZOS).save(sys.argv[1])
