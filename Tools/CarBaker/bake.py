"""
Bakes cars from the CC0 "Rally Cars Low Poly 3D Models" pack (Kayque Rotondo) into pixel-art sprite sheets.

  git clone https://github.com/kayquer/rally-cars-low-poly-3d-models.git /tmp/carpack
  cd Tools/CarBaker && npm install
  python3 bake.py /tmp/carpack/models

Writes Assets/Resources/Cars/<id>_race.bytes and <id>_garage.bytes (PNG data; the .bytes extension lets
the game read the pixels at runtime) and Assets/Scripts/Art/CarArtCatalog.cs.
"""
import json, os, subprocess, sys, tempfile
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from pixel import pixelize, smooth

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
OUT = os.path.join(REPO, 'Assets', 'Resources', 'Cars')
CATALOG = os.path.join(REPO, 'Assets', 'Scripts', 'Art', 'CarArtCatalog.cs')

RACE_YAWS = [0, 6, -6, 12, -12, 18, -18, 24, -24, 32, -32, 40, -40, 50, -50, 65, -65, 90, -90, 120, -120, 150, -150, 180]
RACE_PX, RACE_METERS, RACE_ANCHOR, RACE_PITCH = 256, 6.0, 0.2, 9     # low camera behind the car, like the intro; no baked shadow (the game draws a soft one)
GARAGE_YAWS = list(range(0, 360, 5))
GARAGE_PX, GARAGE_METERS, GARAGE_ANCHOR, GARAGE_PITCH = 320, 6.0, 0.3, 30
GARAGE_COLS = 12

# After baking, run Tools/Recolor/recolor_racecar.py on the redemoinho race sheet (its blue rims become silver, its white paint red).
# id -> (role, display colour for name tags and the minimap)
# Player cars get our own wheels (see index.html buildWheel): sport rims on racecars, off-road on buggies and trucks.
WHEELS = {
    'rally_coupe_redemoinho': ('sport', '#2040FF'), 'rally_coupe_basalto': ('sport', '#F28C28'), 'rally_hatchback_vendaval': ('sport', '#2FA35A'),
    'rally_convertible_atoleiro': ('offroad', '#E8E8E8'), 'rally_convertible_procela': ('offroad', '#2B2B2B'), 'rally_convertible_fornalha': ('offroad', '#F2C14E'),
    'rally_pickup_jararaca': ('offroad', '#E07B22'), 'rally_pickup_tabuleiro': ('offroad', '#E07B22'), 'rally_pickup_grota': ('offroad', '#D8DCE4'),
}
CARS = {
    # player choices (garage)
    'rally_coupe_redemoinho': ('player', '#F2F2F2'),
    'rally_convertible_atoleiro': ('player', '#3FA34D'),
    'rally_pickup_jararaca': ('player', '#D9B77E'),
    'rally_coupe_basalto': ('player', '#2B2B2B'),
    'rally_hatchback_vendaval': ('player', '#2FA35A'),
    'rally_convertible_procela': ('player', '#FF8A1F'),
    'rally_convertible_fornalha': ('player', '#7B3FB8'),
    'rally_pickup_tabuleiro': ('player', '#1E1E1E'),
    'rally_pickup_grota': ('player', '#3E6FD8'),
    # traffic
    'street_minivan_pudim': ('traffic', '#C8C8C8'),
    'street_wagon_rapadura': ('traffic', '#C8C8C8'),
    'street_hatchback_brigadeiro': ('traffic', '#C8C8C8'),
    'street_coupe_dengo': ('traffic', '#C8C8C8'),
    'rally_van_cafune': ('traffic', '#C8C8C8'),
    'rally_van_borralho': ('traffic', '#C8C8C8'),
    'rally_van_chuvarada': ('traffic', '#C8C8C8'),
    'rally_minivan_pacoca': ('traffic', '#C8C8C8'),
}

def main(models_dir, race_only=False):
    os.makedirs(OUT, exist_ok=True)
    jobs = []
    for cid, (role, _) in CARS.items():
        yaws = RACE_YAWS if role != 'traffic' else [0]
        wheel, rim = WHEELS.get(cid, (None, None))
        jobs.append(dict(id=cid, tag='race', size=RACE_PX * 2, meters=RACE_METERS, anchor=RACE_ANCHOR, pitch=RACE_PITCH, yaws=yaws, wheel=wheel, rim=rim, noshadow=True, rear=(cid == 'rally_coupe_redemoinho')))
        if role == 'player' and not race_only:
            jobs.append(dict(id=cid, tag='garage', size=GARAGE_PX * 2, meters=GARAGE_METERS, anchor=GARAGE_ANCHOR, pitch=GARAGE_PITCH, yaws=GARAGE_YAWS, wheel=wheel, rim=rim))
    tmp = tempfile.mkdtemp()
    jf = os.path.join(tmp, 'jobs.json'); json.dump(jobs, open(jf, 'w'))
    subprocess.run(['node', os.path.join(HERE, 'render.js'), models_dir, tmp, jf], check=True)

    rows = []
    for cid, (role, col) in CARS.items():
        size = json.load(open(os.path.join(tmp, cid + '.json')))['size']   # width (x), height (y), length (z) in metres
        n = len(RACE_YAWS) if role != 'traffic' else 1
        sheet = Image.new('RGBA', (RACE_PX * n, RACE_PX))
        for i in range(n):
            sheet.paste(smooth(Image.open(os.path.join(tmp, f'{cid}_race_{i}.png')), RACE_PX), (i * RACE_PX, 0))
        sheet.save(os.path.join(OUT, cid + '_race.bytes'), 'PNG', optimize=True)
        if role == 'player' and not race_only:
            rows_n = (len(GARAGE_YAWS) + GARAGE_COLS - 1) // GARAGE_COLS
            g = Image.new('RGBA', (GARAGE_PX * GARAGE_COLS, GARAGE_PX * rows_n))
            for i in range(len(GARAGE_YAWS)):
                g.paste(smooth(Image.open(os.path.join(tmp, f'{cid}_garage_{i}.png')), GARAGE_PX), ((i % GARAGE_COLS) * GARAGE_PX, (i // GARAGE_COLS) * GARAGE_PX))
            g.save(os.path.join(OUT, cid + '_garage.bytes'), 'PNG', optimize=True)
        rows.append(f'            new CarArt("{cid}", {size[0]:.2f}f, {size[2]:.2f}f, {size[1]:.2f}f, "{col}", {"true" if role == "player" else "false"}),')

    cs = f'''// Generated by Tools/CarBaker/bake.py. Do not edit by hand.
// Cars from "Rally Cars Low Poly 3D Models" by Kayque Rotondo, CC0 1.0 (public domain).
namespace DuskDrift
{{
    public static partial class CarArtCatalog
    {{
        public const int RacePx = {RACE_PX};
        public const float RaceMeters = {RACE_METERS:.1f}f, RaceAnchor = {RACE_ANCHOR}f;
        public static readonly float[] RaceYaws = {{ {", ".join(f"{y}f" for y in RACE_YAWS)} }};
        public const int GaragePx = {GARAGE_PX}, GarageFrames = {len(GARAGE_YAWS)}, GarageCols = {GARAGE_COLS};
        public const float GarageMeters = {GARAGE_METERS:.1f}f, GarageAnchor = {GARAGE_ANCHOR}f;

        public static readonly CarArt[] All =
        {{
{chr(10).join(rows)}
        }};
    }}
}}
'''
    open(CATALOG, 'w').write(cs)
    print('baked', len(CARS), 'cars into', OUT)

if __name__ == '__main__':
    main(sys.argv[1], 'race' in sys.argv[2:])
