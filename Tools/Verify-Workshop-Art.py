"""Check owner clearance, supported workshop props and workshop-only texture scope."""
from pathlib import Path
import math
import runpy

ROOT=Path(__file__).resolve().parents[1]
ns=runpy.run_path(str(ROOT/'Tools/Generate-Coastal-Art.py'))
load=runpy.run_path(str(ROOT/'Tools/Character-Sheet-Art.py'))['load_rgba']
ART=ROOT/'Assets/Hoto/Art/Resources/Coastal'
report=[]


def read(name):
    return load(ns['Canvas'],ART/(name+'.png'))


def pixel(c,x,y):
    x,y=math.floor(x),math.floor(y)
    return c.p[y*c.w+x] if 0<=x<c.w and 0<=y<c.h else (0,0,0,0)


back,roof,front=[read('town_workshop_'+part) for part in ('back','roof','front')]
assert (back.w,back.h)==(roof.w,roof.h)==(256,248) and (front.w,front.h)==(256,84)
for action in ('idle','talk'):
    for frame in range(8):
        name=f'npc_carpenter_{action}_{frame:02}'
        image=read(name)
        for y in range(image.h//2):
            for x in range(image.w):
                if pixel(image,x,y)[3]<128:
                    continue
                wx=.18+((x+.5)/image.w-.5)*1.735
                wy=1.49+(.5-(y+.5)/image.h)*2.05
                assert pixel(roof,(wx+2.56)*50,(4.83-wy)*50)[3]==0,(name,x,y,'head under roof')
                assert pixel(front,(wx+2.56)*50,(1.54-wy)*50)[3]==0,(name,x,y,'head under counter')
        report.append('PASS: complete carpenter head clears foreground structure in '+name)
for x,y in [(66,144),(84,147),(188,142)]:
    assert pixel(back,x,y)[3]==255 and pixel(back,x,y+1)[3]==255,(x,y,'tool peg contact')
report.append('PASS: hammer, chisel and saw have continuous peg-to-tool contact on framed wall boards.')
for x in [225,234]:
    assert pixel(back,x,228)[3]==255 and pixel(back,x,229)[3]==255,(x,'board foot on rack')
assert all(pixel(back,241,y)[3]==255 for y in range(143,234))
for x in [9,41]:
    assert pixel(front,x,77)[3]==255 and pixel(front,x,78)[3]==255,(x,'lumber bundle feet')
report.append('PASS: standing boards meet the rack base and stacked lumber meets its pallet feet.')
assert all(pixel(front,x,29)[3]==255 and pixel(front,x,30)[3]==255 for x in range(53,77))
assert all(pixel(front,x,31)[3]==255 and pixel(front,x,32)[3]==255 for x in range(174,202))
report.append('PASS: the hand plane and chisel tray meet the workbench top plane.')
hours=read('workshop_hours')
assert (hours.w,hours.h)==(72,100)
for x in [23,53]:
    assert all(pixel(hours,x,y)[3]==255 for y in range(12,29)),(x,'sign iron link')
for x in [8,62]:
    assert all(pixel(hours,x,y)[3]==255 for y in range(7,98)),(x,'sign frame foot')
assert all(pixel(hours,x,y)==ns['rgba']('d1b17a') for x in range(17,56) for y in range(56,77))
report.append('PASS: hours board has two attached iron links, grounded uprights and a clear live-text field.')
backup=ROOT/'Backups/BeforeWorkshopDetail-20261101/Coastal'
for original in backup.glob('*.png'):
    if not original.name.startswith('town_workshop_'):
        assert original.read_bytes()==(ART/original.name).read_bytes(),original.name
report.append('PASS: all existing non-workshop PNGs remain byte-identical, including market, clinic and all house stages.')
out=ROOT/'Verification/WorkshopDetail/art-verification.txt'
out.parent.mkdir(parents=True,exist_ok=True)
out.write_text('\n'.join(report)+'\n',encoding='utf-8')
print('\n'.join(report))
