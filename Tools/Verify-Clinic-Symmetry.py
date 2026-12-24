"""Check the clinic's frontal spacing, continuous trim and masonry frontage."""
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


back,roof,front=[read('town_clinic_'+part) for part in ('back','roof','front')]
green=ns['rgba']('39755c')
assert not any(pixel(back,x,y)==green for x in range(82,174) for y in range(96,122))
report.append('PASS: the top plaque contains no medical symbol.')
window=[x for x in range(256) if pixel(back,x,150)==ns['rgba']('768973')]
left,right=[x for x in window if x<128],[x for x in window if x>=128]
opening=[x for x in range(60,196) if pixel(back,x,150)==ns['rgba']('50654f')]
assert min(left)-20==235-max(right)==14
assert min(opening)-max(left)-1==min(right)-max(opening)-1==11
report.append('PASS: both windows have equal 14-pixel wall-edge margins and 11-pixel service-opening gaps.')
for x in [20,21,22,233,234,235]:
    assert all(pixel(back,x,y)==ns['rgba']('73988b') for y in range(90,245))
    assert all(pixel(front,x,y)==ns['rgba']('73988b') for y in range(32,82))
report.append('PASS: blue-green corner lines are continuous and use matching columns/colours in both artwork layers.')
assert all(pixel(back,x,y)[3]==0 for x in range(236,256) for y in range(90,230))
assert all(pixel(front,x,y)[3]==0 for x in range(236,256) for y in range(35,82))
for y in range(35,81):
    filled=[x for x in range(256) if pixel(back,x,y)[3]]
    assert min(filled)+max(filled)==255,(y,'asymmetric roof silhouette')
report.append('PASS: no receding right-side wall remains; the roof silhouette is centred on the same frontal axis.')
wall={ns['rgba'](s) for s in ['e2d7b5','d4ccaa','39755c']}
assert all(pixel(front,x,y) in wall for x in range(30,226) for y in range(36,62))
stone={ns['rgba'](s) for s in ['b4b79a','c2bea0','ddd6b3','a5ac91','8d9a80']}
assert all(pixel(front,x,y) in stone for x in range(25,231) for y in range(66,82))
report.append('PASS: the lower frontage has continuous plaster above two masonry courses, without cabinet panels or handles.')
for action in ['idle','talk']:
    for frame in range(8):
        image=read(f'npc_healer_{action}_{frame:02}')
        for sy in range(image.h//2):
            for sx in range(image.w):
                if pixel(image,sx,sy)[3]<128:
                    continue
                wx=((sx+.5)/image.w-.5)*1.63
                wy=1.42+(.5-(sy+.5)/image.h)*1.92
                assert pixel(roof,(wx+2.56)*50,(4.83-wy)*50)[3]==0
                assert pixel(front,(wx+2.56)*50,(1.54-wy)*50)[3]==0
report.append('PASS: all 16 healer head poses clear the plaque, header and sill.')
backup=ROOT/'Backups/BeforeClinicSymmetry-20261101/Coastal'
for old in backup.glob('*.png'):
    if not old.name.startswith('town_clinic_'):
        assert old.read_bytes()==(ART/old.name).read_bytes(),old.name
report.append('PASS: all existing non-facade PNGs remain byte-identical, including other buildings, clinic props and hours artwork.')
out=ROOT/'Verification/ClinicSymmetry/art-verification.txt'
out.write_text('\n'.join(report)+'\n',encoding='utf-8')
print('\n'.join(report))
