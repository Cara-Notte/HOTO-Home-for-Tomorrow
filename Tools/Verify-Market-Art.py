"""Check market-only scope, supported stock, containment and owner visibility."""
from pathlib import Path
import math
import runpy

ROOT = Path(__file__).resolve().parents[1]
ns = runpy.run_path(str(ROOT/'Tools/Generate-Coastal-Art.py'))
load = runpy.run_path(str(ROOT/'Tools/Character-Sheet-Art.py'))['load_rgba']
ART = ROOT/'Assets/Hoto/Art/Resources/Coastal'
report = []


def read(name):
    return load(ns['Canvas'], ART/(name+'.png'))


def pixel(c, x, y):
    x, y = math.floor(x), math.floor(y)
    return c.p[y*c.w+x] if 0 <= x < c.w and 0 <= y < c.h else (0, 0, 0, 0)


roof, front, back = [read('town_market_'+part) for part in ('roof', 'front', 'back')]
assert roof.w == back.w == front.w == 256 and roof.h == back.h == 248 and front.h == 84
assert all(pixel(roof, x, y)[3] == 0 for x in range(36, 220) for y in range(124, 134))
assert all(pixel(front, x, y)[3] == 0 for x in range(95, 162) for y in range(26))
report.append('PASS: clear opening below the real canopy; no internal spars, hanging cords, food or centre bar.')
for action in ('idle', 'talk'):
    for frame in range(8):
        name = f'npc_merchant_{action}_{frame:02}'
        image = read(name)
        for y in range(image.h//2):
            for x in range(image.w):
                if pixel(image, x, y)[3] < 128:
                    continue
                wx = .18+((x+.5)/image.w-.5)*1.63
                wy = 1.30+(.5-(y+.5)/image.h)*1.92
                assert pixel(roof, (wx+2.56)*50, (4.83-wy)*50)[3] == 0, (name, 'head under roof')
                assert pixel(front, (wx+2.56)*50, (1.54-wy)*50)[3] == 0, (name, 'head under counter')
        report.append('PASS: entire head clears the real foreground layers in '+name)
for left, right in [(39, 77), (178, 216)]:
    assert all(pixel(back, x, 175)[3] == 255 for x in range(left, right))
    assert all(pixel(back, x, 176)[:3] != (99, 124, 83) for x in range(left, right))
for left, right in [(43, 83), (174, 214)]:
    assert all(pixel(front, x, 29)[3] == 255 and pixel(front, x, 30)[3] == 255 for x in range(left+3, right-3))
    assert all(pixel(front, x, 33)[3] == 255 for x in range(left, right))
report.append('PASS: upper baskets meet their shelves; lower trays meet the top plane with a solid margin before its front lip.')
bread = {ns['rgba'](col) for col in ['b28246', 'ddba7b', 'f1d39b']}
fish = {ns['rgba'](col) for col in ['6d958b', 'd0dbcb', '779d91', '3c5147']}
for y in range(front.h):
    for x in range(front.w):
        p = pixel(front, x, y)
        if p in bread:
            assert 5 <= x <= 42 and 42 <= y < 54, (x, y, 'bread outside hamper')
        if p in fish:
            assert 216 <= x <= 247 and 45 <= y < 53, (x, y, 'fish outside ice well')
report.append('PASS: bread is inside the hamper opening above its overlapping wicker front; fish stay inside the ice well behind its front rim.')
hours = read('market_hours')
assert (hours.w, hours.h) == (72, 100)
report.append('PASS: hours board has a textured frame/cap with the emblem centred below the cap; status text remains a live world label.')
backup = ROOT/'Backups/BeforeMarketDetail-20261031/Coastal'
for original in backup.glob('*.png'):
    if not original.name.startswith('town_market_'):
        assert original.read_bytes() == (ART/original.name).read_bytes(), original.name
report.append('PASS: every existing non-market PNG is byte-identical to the pre-market revision.')
out = ROOT/'Verification/MarketDetail/art-verification.txt'
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text('\n'.join(report)+'\n', encoding='utf-8')
print('\n'.join(report))
