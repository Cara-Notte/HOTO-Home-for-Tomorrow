"""Raster checks for the reported storefront, symbol, spacing and attachment issues."""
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


def cross(c,cx,cy,span,bar,ink='39755c'):
    color=ns['rgba'](ink)
    r=span//2
    mask={(dx,dy) for dy in range(-r,r+1) for dx in range(-r,r+1) if pixel(c,cx+dx,cy+dy)==color}
    assert mask=={(-x,y) for x,y in mask}=={(x,-y) for x,y in mask},(cx,cy,'asymmetric cross')
    assert min(x for x,y in mask)==min(y for x,y in mask)==-r
    assert max(x for x,y in mask)==max(y for x,y in mask)==r
    assert len(mask)==2*span*bar-bar*bar,'unequal cross arms or extra shading'


clinic=read('town_clinic_back')
assert not any(pixel(clinic,x,y)==ns['rgba']('39755c') for x in range(82,174) for y in range(96,122))
cross(read('town_clinic_front'),128,49,21,5)
cross(read('clinic_hours'),36,38,19,5)
cross(read('clinic_medical_chest'),20,32,13,3,'f2e7c6')
report.append('PASS: the name plaque is text-only; the three remaining medical crosses are flat, symmetric and equal-armed.')
plaster={ns['rgba'](v) for v in ['e2d7b5','d4ccaa','eee1bf','dcd3b0']}
for lo,hi in [(56,66),(194,201)]:
    assert all(pixel(clinic,x,y) in plaster for x in range(lo,hi) for y in range(130,177)), 'window/opening clearance'
report.append('PASS: uninterrupted plaster separates both arched windows from the service opening; no corner bricks cross the frames.')
for kind,role,x,y,w,h in [('clinic','healer',0,1.42,1.63,1.92),('workshop','carpenter',.18,1.49,1.735,2.05)]:
    roof,front=[read('town_'+kind+'_'+part) for part in ('roof','front')]
    for action in ('idle','talk'):
        for frame in range(8):
            image=read(f'npc_{role}_{action}_{frame:02}')
            for sy in range(image.h//2):
                for sx in range(image.w):
                    if pixel(image,sx,sy)[3]<128:
                        continue
                    wx=x+((sx+.5)/image.w-.5)*w
                    wy=y+(.5-(sy+.5)/image.h)*h
                    assert pixel(roof,(wx+2.56)*50,(4.83-wy)*50)[3]==0,(kind,action,frame,'roof clips head')
                    assert pixel(front,(wx+2.56)*50,(1.54-wy)*50)[3]==0,(kind,action,frame,'front clips head')
    report.append('PASS: all 16 '+role+' poses clear the new foreground architecture.')
back=read('town_workshop_back')
tops={x:min([y for y in range(20,124) if pixel(back,x,y)[3]] or [999]) for x in range(17,241)}
assert all(abs(tops[x]-tops[257-x])<=1 for x in tops),'workshop roof silhouette is uneven'
assert all(tops[x+1]<=tops[x] for x in range(17,128))
assert all(tops[x+1]>=tops[x] for x in range(129,240))
report.append('PASS: workshop roof silhouette is balanced and monotonic, with no protruding return-wall strokes.')
for name in ['clinic_herb_pot','clinic_medical_chest']:
    image=read(name)
    bottom=max(y for y in range(image.h) for x in range(image.w) if pixel(image,x,y)[3])
    assert image.h-1-bottom<=1,name+' foot padding'
report.append('PASS: separate clinic props have opaque feet within one source pixel of their ground plane.')
for kind,cx,cy,wx,wy in [('market',12,.15,13.98,2.59),('clinic',19,.15,16.94,3.32),
                         ('clinic',19,.15,21.20,3.32),('workshop',26,.15,24.12,2.62)]:
    image=read('town_'+kind+'_back')
    assert pixel(image,(wx-cx+2.56)*50,(4.83-(wy-cy))*50)[3]==255,(kind,'rope attachment is in air')
report.append('PASS: every rope fastener sits on opaque building structure, not in the gap.')
backup=ROOT/'Backups/BeforeStorefrontCleanup-20261101/Coastal'
for old in backup.glob('*.png'):
    if not old.name.startswith(('town_clinic_','town_workshop_')) and old.stem not in ['clinic_hours','workshop_hours']:
        assert old.read_bytes()==(ART/old.name).read_bytes(),old.name
report.append('PASS: market, houses, characters and all unrelated existing PNGs remain byte-identical.')
out=ROOT/'Verification/StorefrontCleanup/art-verification.txt'
out.write_text('\n'.join(report)+'\n',encoding='utf-8')
print('\n'.join(report))
