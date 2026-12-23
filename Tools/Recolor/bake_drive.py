"""Bakes the ending's turn-away frames of the garage racecar (red livery) from the race sheet.
  python3 -I bake_drive.py <red_race_sheet.png> <out.png>
Frames run from the side view (nose right) through three-quarter views to the rear view. Prints each frame's ground line and centre for Cutscene.cs."""
import sys
from PIL import Image
sheet, out = sys.argv[1:3]
im = Image.open(sheet).convert('RGBA')
FR = [18, 16, 14, 12, 10, 8, 6, 4, 2, 0]
res = Image.new('RGBA', (256 * len(FR), 256), (0, 0, 0, 0))
foot, cx = [], []
for i, k in enumerate(FR):
    f = im.crop((k * 256, 0, k * 256 + 256, 256))
    px = f.load()
    for y in range(256):
        for x in range(256):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a > 200 else (0, 0, 0, 0)        # drop the soft ground shadow
    f = f.transpose(Image.FLIP_LEFT_RIGHT)                                 # nose to the right
    bb = f.getbbox()
    foot.append(bb[3]); cx.append((bb[0] + bb[2]) // 2)
    res.paste(f, (i * 256, 0))
res.save(out, format="PNG")
print('foot =', foot); print('cx =', cx)
