"""
Bakes finely spaced steering frames (every 2 degrees, -42..+42) of the player's cars, for the player's own car in a race.
The ordinary 24-frame sheets stay as they are (intro, rivals, ghost); the game falls back to them when a fine sheet is missing.

  git clone https://github.com/kayquer/rally-cars-low-poly-3d-models.git /tmp/carpack
  cd Tools/CarBaker && npm install
  python3 bake_fine.py /tmp/carpack/models [car_id ...]

Writes Assets/Resources/Cars/<id>_steer.bytes. Same size, pitch, anchor and wheels as bake.py's race frames.
"""
import json, os, subprocess, sys, tempfile
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from pixel import smooth
import bake
STEP, MAXYAW = 2, 42
YAWS = list(range(-MAXYAW, MAXYAW + 1, STEP))
OUT = bake.OUT

def main(models_dir, only):
    cars = [c for c, (role, _) in bake.CARS.items() if role == 'player' and (not only or c in only)]
    jobs = []
    for cid in cars:
        wheel, rim = bake.WHEELS.get(cid, (None, None))
        jobs.append(dict(id=cid, tag='steer', size=bake.RACE_PX * 2, meters=bake.RACE_METERS, anchor=bake.RACE_ANCHOR, pitch=bake.RACE_PITCH, yaws=YAWS, wheel=wheel, rim=rim, noshadow=True, rear=(cid == 'rally_coupe_redemoinho')))
    tmp = tempfile.mkdtemp(); jf = os.path.join(tmp, 'jobs.json'); json.dump(jobs, open(jf, 'w'))
    subprocess.run(['node', os.path.join(HERE, 'render.js'), models_dir, tmp, jf], check=True)
    for cid in cars:
        sheet = Image.new('RGBA', (bake.RACE_PX * len(YAWS), bake.RACE_PX))
        for i in range(len(YAWS)):
            sheet.paste(smooth(Image.open(os.path.join(tmp, f'{cid}_steer_{i}.png')), bake.RACE_PX), (i * bake.RACE_PX, 0))
        if cid == 'rally_coupe_redemoinho':   # the same recolour the ordinary sheet gets
            sys.path.insert(0, os.path.join(HERE, '..', 'Recolor')); from recolor_racecar import red; sheet = red(sheet)
        sheet.save(os.path.join(OUT, cid + '_steer.bytes'), 'PNG', optimize=True)
        print(cid, os.path.getsize(os.path.join(OUT, cid + '_steer.bytes')) // 1024, 'KB')

if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2:])
