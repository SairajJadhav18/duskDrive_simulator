"""Bakes the intro sprites. Usage:
  python3 -I bake_intro_art.py <orig_race_sheet.png> <red_race_sheet.png> <hero_recolor_sheet.png> <out_dir>
orig_race_sheet = the ORIGINAL white rally_coupe_redemoinho race sheet (git history before the red livery),
red_race_sheet  = the current red one. Writes out_dir/car.png (finished + rusted body without wheels, plus two wheel cells)
and out_dir/hero.png (14 native 64x128 hero cells). Prints the wheel centres used by Cutscene.cs."""
import sys, random, math
from PIL import Image
orig, red, hero, out = sys.argv[1:5]
FR = 18                                    # near-pure side view, nose left in the sheet
def frame(path):
    im = Image.open(path).convert('RGBA').crop((FR*256, 0, FR*256+256, 256))
    px = im.load()
    for y in range(256):
        for x in range(256):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a > 200 else (0, 0, 0, 0)       # drop the soft ground shadow
    return im.transpose(Image.FLIP_LEFT_RIGHT)                            # nose to the right
o, r = frame(orig), frame(red)
box = (5, 140, 248, 232)
CW, CH = box[2]-box[0], box[3]-box[1]
o, r = o.crop(box), r.crop(box)
def unmirror(im, x0, y0, x1, y1):
    """The number roundels got mirrored by the flip: flip each patch back so the digits read correctly."""
    patch = im.crop((x0, y0, x1, y1)).transpose(Image.FLIP_LEFT_RIGHT)
    im.paste(patch, (x0, y0))
for im_ in (o, r):
    unmirror(im_, 113, 52, 132, 70)        # door roundel
    unmirror(im_, 88, 9, 111, 23)          # roof roundel
# wheel centres in the 256 cell were (77,208) and (179,208) with the nose left; flipped and cropped:
WHEELS = [(255-77-box[0], 208-box[1]), (255-179-box[0], 208-box[1])]
RAD = 15
def is_wheel_px(p):
    """Tyre or rim pixel (not the white body or the fender over it), judged on the original white-livery frame."""
    R, G, B, A = p
    if not A: return False
    mx, mn = max(R, G, B), min(R, G, B)
    v = mx/255.0; s = 0 if mx == 0 else (mx-mn)/mx
    return not (v > 0.84 and s < 0.2) and not (s > 0.45 and R > G*1.6)
SILL = 72                                  # row of the car's underside in a cell
WMASK = set()
for (cx, cy) in WHEELS:
    for y in range(cy-RAD-1, cy+RAD+2):
        for x in range(cx-RAD-1, cx+RAD+2):
            if (x-cx)**2 + (y-cy)**2 <= (RAD+0.5)**2 and 0 <= x < CW and 0 <= y < CH and is_wheel_px(o.getpixel((x, y))): WMASK.add((x, y))
def hole(im):
    px = im.load()
    for (x, y) in WMASK: px[x, y] = (0x16, 0x0e, 0x14, 255) if y <= SILL else (0, 0, 0, 0)    # dark arch above the sill, nothing below it
    return im
def wheel(im, cx, cy):
    w = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); wp = w.load(); sp = im.load()
    for y in range(32):
        for x in range(32):
            sx, sy = cx-16+x, cy-16+y
            if (sx, sy) in WMASK: wp[x, y] = sp[sx, sy]
    return w
w0 = wheel(o, *WHEELS[0])      # rims from the original frame: the red recolour also reddened the grey hubs
w1 = w0.rotate(22.5, resample=Image.NEAREST)
random.seed(7)
def rustify(im):
    px = im.load(); blocks = {}
    base = [(0x8a, 0x4b, 0x2a), (0x82, 0x45, 0x27), (0x92, 0x52, 0x2e)]
    for y in range(im.height):
        for x in range(im.width):
            R, G, B, A = px[x, y]
            if not A: continue
            key = (x // 6, y // 6)
            if key not in blocks: blocks[key] = random.choice(base)
            mx_, mn_ = max(R, G, B), min(R, G, B)
            s = 0 if mx_ == 0 else (mx_-mn_)/mx_; v = mx_/255.0
            streak = math.sin(x*0.9)*math.sin(x*0.23+1.0) > 0.7 and y > CH*0.35        # vertical rust runs
            patch = math.sin(x/9.0)*math.sin(y/6.0+1.0) > 0.72                         # a few big orange patches
            if s < 0.22 and v > 0.5:                                      # white paint -> rust
                k = 0.42 + 0.7*(v-0.45)
                c = blocks[key]
                if patch: c = (0xb5, 0x65, 0x1d)
                if streak: c = (0x5e, 0x2f, 0x1c)
                px[x, y] = (int(c[0]*k), int(c[1]*k), int(c[2]*k), A)
            elif s > 0.45 and (R > G*1.6) and v > 0.4:                   # red stripes / wing -> dark scrap
                px[x, y] = (0x4a, 0x3a, 0x34, A) if (x > CW*0.75 or x < CW*0.2) else (0x3a, 0x21, 0x18, A)
            elif B > R*1.15 and v > 0.2:                                  # windscreen blue -> dusty grey
                px[x, y] = (0x6a, 0x5a, 0x58, A)
            else:                                                         # glass, trim: duller
                px[x, y] = (int(R*0.8), int(G*0.75), int(B*0.7), A)
    return im
fin = hole(r.copy()); rus = hole(rustify(o.copy()))
sheet = Image.new('RGBA', (CW*2, CH+32), (0, 0, 0, 0))
sheet.paste(fin, (0, 0)); sheet.paste(rus, (CW, 0)); sheet.paste(w0, (0, CH)); sheet.paste(w1, (32, CH))
sheet.save(out + '/car.png')
print('cell', CW, CH, 'wheels', WHEELS, 'rad', RAD)
# hero: native cells
sh = Image.open(hero).convert('RGBA')
frames = [(1,0),(0,0),(4,0),(0,2),(1,2),(2,2),(3,2),(4,2),(5,2),(7,1),(4,1),(6,1),(0,3),(1,3)]
hs = Image.new('RGBA', (64*len(frames), 128), (0, 0, 0, 0))
for i, (c, rr) in enumerate(frames): hs.paste(sh.crop((c*64, rr*128, c*64+64, rr*128+128)), (i*64, 0))
hs.save(out + '/hero.png')
