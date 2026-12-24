"""Check source layers and all supplied merchant poses for the stall revision."""
from pathlib import Path
import math
import runpy

ROOT = Path(__file__).resolve().parents[1]
ns = runpy.run_path(str(ROOT / 'Tools/Generate-Coastal-Art.py'))
load = runpy.run_path(str(ROOT / 'Tools/Character-Sheet-Art.py'))['load_rgba']
folder = ROOT / 'Assets/Hoto/Art/Resources/Coastal'
report = []


def art(name):
    return load(ns['Canvas'], folder / (name + '.png'))


def alpha(image, x, y):
    x, y = math.floor(x), math.floor(y)
    return image.p[y*image.w+x][3] if 0 <= x < image.w and 0 <= y < image.h else 0


roof = art('town_market_roof')
front = art('town_market_front')
assert all(alpha(front, x, y) == 0 for x in range(95, 162) for y in range(0, 26))
report.append('PASS: central market service opening has no scale bar or stray foreground pixels above its countertop.')
for action in ('idle', 'talk'):
    for frame in range(8):
        name = f'npc_merchant_{action}_{frame:02}'
        image = art(name)
        head_pixels = 0
        for y in range(image.h//2):
            for x in range(image.w):
                if alpha(image, x, y) < 128:
                    continue
                head_pixels += 1
                wx = .18 + ((x+.5)/image.w-.5)*1.63
                wy = 1.30 + (.5-(y+.5)/image.h)*1.92
                assert alpha(roof, (wx+2.56)*50, (4.83-wy)*50) == 0, (name, x, y, 'roof clips head')
                assert alpha(front, (wx+2.56)*50, (1.54-wy)*50) == 0, (name, x, y, 'counter clips head')
        assert head_pixels > 1000
        report.append(f'PASS: {name}: all {head_pixels} opaque head pixels clear the roof and counter at the actual world transforms.')

back = art('town_workshop_back')
roof = art('town_workshop_roof')
gable = ns['Canvas'](256, 248)
gable.poly([(31, 114), (80, 47), (225, 93), (225, 116)], 'ffffff')
for y in range(248):
    for x in range(256):
        if alpha(gable, x, y):
            assert alpha(back, x, y) == 255 and alpha(roof, x, y) == 255, (x, y, 'unfinished gable')
report.append('PASS: entire workshop gable is solid in both back and foreground roof layers.')
front = art('town_workshop_front')
assert all(alpha(front, x, y) == 255 for x in range(25, 220) for y in range(35, 78))
assert all(alpha(front, x, 79) == 255 for x in range(21, 224))
assert alpha(front, 125, 25) == 255 and alpha(front, 232, 50) == 255
report.append('PASS: continuous cabinet face and plinth, plus opaque perspective top and shaded return face.')
output = ROOT / 'Verification/StallPerspective/art-verification.txt'
output.parent.mkdir(parents=True, exist_ok=True)
output.write_text('\n'.join(report) + '\n', encoding='utf-8')
print('\n'.join(report))
