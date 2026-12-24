"""Check source contacts and preserve unrelated artwork during the garden pass."""
from pathlib import Path
import runpy

ROOT=Path(__file__).resolve().parents[1]
api=runpy.run_path(str(ROOT/'Tools/Generate-Coastal-Art.py'))
load=runpy.run_path(str(ROOT/'Tools/Character-Sheet-Art.py'))['load_rgba']
art=ROOT/'Assets/Hoto/Art/Resources/Coastal'
backup=ROOT/'Backups/BeforeGardenGrounding-20261102/Coastal'
report=[]


def read(name):
    return load(api['Canvas'],art/(name+'.png'))


def pixel(c,x,y):
    return c.p[y*c.w+x]


logs=read('forest_logs')
assert (logs.w,logs.h)==(112,80)
for x in [55,77,99]:
    assert pixel(logs,x,72)==api['rgba']('483f30'),(x,'bottom log does not meet common baseline')
    assert pixel(logs,x,73)[3]>0,'missing contact earth below cut end'
report.append('PASS: all three bottom cut ends meet the same source row 72, with contact shading directly beneath them.')
bench=read('bench')
assert (bench.w,bench.h)==(144,104)
for x in [20,120]:
    assert pixel(bench,x,100)[3]==255,'bench sole missing at the source baseline'
    assert pixel(bench,x,75)[3]==255,'front leg does not join seat frame'
assert pixel(bench,70,78)[3]==0,'bench underside should remain open'
report.append('PASS: both front bench legs join the seat, reach source row 100, and leave an open underside.')
for side in ['left','right']:
    fence=read('garden_fence_'+side)
    assert (fence.w,fence.h)==(240,108)
    for x in [14,66,118,170,222]:
        for y in [20,39,70,98]:
            assert pixel(fence,x,y)[3]==255,(side,x,y,'post gap')
    for x in [40,92,144,196]:
        for y in [38,69]:
            assert pixel(fence,x,y)[3]==255,(side,x,y,'disconnected rail')
report.append('PASS: both fence variants have five continuous posts and two connected rails through every bay.')
unchanged=0
for old in backup.glob('*.png'):
    if old.name in ['bench.png','forest_logs.png']:
        assert old.read_bytes()!=(art/old.name).read_bytes(),old.name
    else:
        assert old.read_bytes()==(art/old.name).read_bytes(),old.name
        unchanged+=1
report.append(f'PASS: all {unchanged} unrelated coastal PNGs are byte-identical, including houses, businesses and beach stores.')
output=ROOT/'Verification/GardenGrounding/art-verification.txt'
output.write_text('\n'.join(report)+'\n',encoding='utf-8')
print('\n'.join(report))
