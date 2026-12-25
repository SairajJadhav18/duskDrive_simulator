# Credits

Every third-party asset used in the game, with author, link and licence. Everything else (road, scenery, UI, sound and music) is made in code.

| Asset | Author | Link | Licence | What we changed |
| --- | --- | --- | --- | --- |
| Rally Cars Low Poly 3D Models (all player and rival cars, garage turntables, the intro racecar and its rusted version) | Kayque Rotondo | https://github.com/kayquer/rally-cars-low-poly-3d-models | CC0 1.0 (public domain) | Pre-rendered into pixel-art sprite sheets (`Tools/CarBaker`); the default racecar is recoloured red with orange and yellow stripes, and a rusted, wheel-less copy is made for the intro (`Tools/Recolor`) |
| Pixel Character Base Animations (64x64) (the hero in the intro) | Retraissance | https://retraissance.itch.io/pixel-character-base-animations-64x64 | CC0 / public domain (stated on the page) | The hero is now our own full-size drawing (`Tools/Recolor/figure.py`) designed after this base; the original recolour stays as the fallback sprite. Background keyed out, recoloured with red, orange and yellow stripes and deep red trousers, 14 frames picked (`Tools/Recolor/bake_intro_art.py`) |

## Planned, not in the game yet

| Asset | Author | Link | Licence | Notes |
| --- | --- | --- | --- | --- |
| Desert Pixel Art Environment (background props) | BlackSpire Studio | https://blackspirestudio.itch.io/desert-pixel-art-environment | CC BY-SA 4.0 (https://creativecommons.org/licenses/by-sa/4.0/) | Not committed: the page offers no download button. If added, credit is required and adapted art must be shared under the same licence |

## Looked at and not used

These were checked and are not in the repository, because their licences do not allow redistribution in a public repo or state nothing: iPixl "Wrecked Cars" (CC BY 4.0, previewed only), Fat Berry "Animated Pixel Character" (CC BY-ND).

If you add an asset, add a row here with the author, a link, the licence, and what you changed.
