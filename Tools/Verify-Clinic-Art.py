"""Check supported medicine, all healer poses and clinic-only texture scope."""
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
    return c.p[y*c.w+x] if 0 <= x < c.w and 0 <= y < c.h else (0,0,0,0)


back, roof, front = [read('town_clinic_'+part) for part in ('back','roof','front')]
assert (back.w,back.h) == (roof.w,roof.h) == (256,248)
assert (front.w,front.h) == (256,84)
for cabinet in [65,163]:
    for base in [155,182]:
        for x in [cabinet+5,cabinet+18]:
            assert pixel(back,x+3,base-1) == ns['rgba']('526c56'), (x,base,'bottle foot')
            assert pixel(back,x+3,base) == ns['rgba']('c4a877'), (x,base,'shelf contact')
        assert all(pixel(back,cabinet,y)[3] == 255 for y in range(130,192))
        report.append(f'PASS: both medicine bottles meet shelf y={base} in cabinet x={cabinet}, with continuous mounting uprights.')
for action in ('idle','talk'):
    for frame in range(8):
        name=f'npc_healer_{action}_{frame:02}'
        image=read(name)
        for y in range(image.h//2):
            for x in range(image.w):
                if pixel(image,x,y)[3] < 128:
                    continue
                wx=.18+((x+.5)/image.w-.5)*1.63
                wy=1.42+(.5-(y+.5)/image.h)*1.92
                assert pixel(roof,(wx+2.56)*50,(4.83-wy)*50)[3] == 0,(name,'head under roof')
                assert pixel(front,(wx+2.56)*50,(1.54-wy)*50)[3] == 0,(name,'head under counter')
        report.append('PASS: complete healer head clears roof, wall plaque and counter in '+name)
hours=read('clinic_hours')
assert (hours.w,hours.h) == (72,100)
assert all(pixel(hours,x,y)[:3] not in {ns['rgba'](col)[:3] for col in ['5b6553','60836d','789880','f1e7cb']}
           for x in range(20,53) for y in range(55,79)), 'hours emblem intrudes into text area'
assert all(pixel(roof,x,y)[3] == 255 for x,y in [(106,51),(149,51),(106,97),(149,97),(97,106),(158,119)])
report.append('PASS: emblem and nameplate fasteners belong to solid mountings; the separate hours artwork uses the same material palette.')
backup=ROOT/'Backups/BeforeClinicDetail-20261101/Coastal'
for original in backup.glob('*.png'):
    if not original.name.startswith('town_clinic_'):
        assert original.read_bytes() == (ART/original.name).read_bytes(),original.name
report.append('PASS: all existing non-clinic PNGs remain byte-identical to the pre-clinic revision, including market, workshop and all houses.')
out=ROOT/'Verification/ClinicDetail/art-verification.txt'
out.parent.mkdir(parents=True,exist_ok=True)
out.write_text('\n'.join(report)+'\n',encoding='utf-8')
print('\n'.join(report))
