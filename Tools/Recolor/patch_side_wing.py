"""Gives the intro's parked car (Assets/Resources/Intro/car.bytes) the rear wing and exhausts of the turning car (drive.bytes), so nothing changes shape as he turns away.
Usage: python3 patch_side_wing.py   (from the repo root; run once on the car.bytes that bake_intro_art.py makes)
Adds HEAD empty rows above the bodies for the tall wing: CarCH, CarGroundRow and WheelY in Cutscene.cs count them."""
from PIL import Image
P = 'Assets/Resources/Intro/car.bytes'
HEAD, CW = 10, 243
old = Image.open(P).convert('RGBA'); d = Image.open('Assets/Resources/Intro/drive.bytes').convert('RGBA').crop((0, 0, 256, 256))
c = Image.new('RGBA', (old.width, old.height + HEAD), (0, 0, 0, 0)); c.paste(old, (0, HEAD))
px, dx = c.load(), d.load()
DX, DY = 71 - 77, 68 + HEAD - 206                # the rear wheel's centre: here minus there

def rust(p):
    v = max(p[:3]) / 255
    return int(112 * v + 14), int(86 * v + 10), int(66 * v + 10)

for cell in (0, CW):
    for y in range(HEAD, HEAD + 40):             # take the old wing off and carry the boot lid through
        for x in range(26, 51):
            sy = y - HEAD
            px[cell + x, y] = px[cell + 52, y] if sy >= 21 and x >= 32 + max(0, 23 - sy) else (0, 0, 0, 0)
    for y in range(130, 216):
        for x in range(18, 56):
            p = dx[x, y]
            t = (cell + x + DX, y + DY)
            wing = y < 175 and not (p[0] > 120 and p[1] < 90)
            pipe = 176 <= y <= 206 and x < 40 and px[t][3] == 0
            if p[3] and (wing or pipe): px[t] = (rust(p) if cell else p[:3]) + (255,)
c.save(P, 'PNG', optimize=True)
