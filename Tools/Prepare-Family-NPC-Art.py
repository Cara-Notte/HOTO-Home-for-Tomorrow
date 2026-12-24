"""Slice supplied Mom/NPC art, align poses, and compose the existing ending scenes.
Run with Python; uses the project's local Pillow/NumPy dependencies.
Pass --updated-npcs-only to regenerate just the clinic resident and bank teller.
Pass --loan-shark-only to prepare just the Loan Shark animation.
"""
from pathlib import Path
import runpy
import shutil
import json
import sys

ROOT = Path(__file__).resolve().parents[1]
helpers = runpy.run_path(str(ROOT/'Tools/Prepare-Character-Sheet.py'))
Image, np, components = (helpers[k] for k in ('Image', 'np', 'components'))
OUT = ROOT/'Assets/Hoto/Art/Resources/Coastal'
SOURCE = ROOT/'Tools/SourceArt/FamilyNPC'
REVIEW = ROOT/'Deliverables/FamilyNPC'
SOURCE.mkdir(parents=True, exist_ok=True)
REVIEW.mkdir(parents=True, exist_ok=True)

def read(name, expected):
    path = SOURCE/name
    if not path.exists():
        shutil.copyfile((Path.home()/'Downloads')/name, path)
    a = np.array(Image.open(path).convert('RGBA'))
    r,g,b,alpha = [a[:,:,i].astype(int) for i in range(4)]
    mask = (alpha>=210)&~((r>140)&(g<65)&(b<65)&(r>g*2.5))
    labels, parts = components(mask)
    bodies = [p for p in parts if p['area']>1500]
    assert len(bodies)==expected, (name, len(bodies))
    result=[]
    for body in bodies:
        x0,y0,x1,y1 = body['box']
        local = labels[y0:y1,x0:x1]==body['id']
        # Retain enclosed eye highlights and other partly transparent interior pixels.
        holelabels, holes = components(~np.pad(local,1))
        for hole in holes:
            hx0,hy0,hx1,hy1=hole['box']
            if hx0>0 and hy0>0 and hx1<local.shape[1]+2 and hy1<local.shape[0]+2:
                local |= holelabels[1:-1,1:-1]==hole['id']
        pixels=a[y0:y1,x0:x1].copy()
        pixels[:,:,3]=np.where(local,255,0)
        result.append((body['box'],Image.fromarray(pixels)))
    return result

def npc_rows(name, columns, rows):
    poses = sorted(read(name, columns * rows), key=lambda pose: pose[0][3])
    return [sorted(poses[row:row + columns], key=lambda pose: pose[0][0])
            for row in range(0, len(poses), columns)]


def write_npc_rows(role, rows, blink_frame=4, anchor_x=72):
    report = []
    for state, poses in zip(('idle', 'talk'), rows):
        for i, (box, im) in enumerate(poses):
            # Keep the existing adult NPC scale and plant both shoes at the same point.
            # The reaching hand does not contribute to the foot anchor.
            soles = np.array(im)[-6:, :, 3] > 0
            xs = np.where(soles)[1]
            anchor = (int(xs.min()) + int(xs.max()) + 1) // 2
            x, y = anchor_x - anchor, 200 - im.height
            frame = Image.new('RGBA', (176, 208))
            assert x >= 0 and y >= 0 and x + im.width <= frame.width, (role, state, i)
            frame.paste(im, (x, y))
            frame.save(OUT / f'npc_{role}_{state}_{i:02}.png')
            if state == 'idle' and i == 0 and blink_frame is not None:
                frame.save(OUT / f'npc_{role}.png')
            if state == 'idle' and i == blink_frame:
                frame.save(OUT / f'npc_{role}_blink.png')
            report.append({'role': role, 'state': state, 'frame': i, 'sourceRect': box})
    return report


def prepare_updated_npcs():
    healer = npc_rows('Adult_Chibi_NPC_Atlas_Updated.png', 8, 6)[2:4]
    banker = npc_rows('Banker_Idle_and_Talk.png', 6, 2)
    return write_npc_rows('healer', healer) + write_npc_rows('banker', banker, blink_frame=3)


def prepare_loan_shark():
    return write_npc_rows('loan_shark', npc_rows('Loan_Shark_Idle_and_Talk.png', 6, 2), blink_frame=None, anchor_x=88)


if __name__ == '__main__' and '--loan-shark-only' in sys.argv:
    frames = prepare_loan_shark()
    print(f'Prepared {len(frames)} Loan Shark poses.')
    sys.exit(0)


if __name__ == '__main__' and '--updated-npcs-only' in sys.argv:
    updated = prepare_updated_npcs()
    print(f'Prepared {len(updated)} clinic and bank NPC poses.')
    sys.exit(0)


heads=sorted(read('Face-Up Mother Pixel Sprite Strip.png',8),key=lambda p:p[0][0])
for i,(box,im) in enumerate(heads):
    # Fixed canvas and right edge keep the exposed neck at the blanket seam.
    im=im.resize((round(im.width*.5),88),Image.Resampling.NEAREST)
    frame=Image.new('RGBA',(124,92));frame.paste(im,(122-im.width,2))
    frame.save(OUT/f'mom_bed_{i:02}.png')

_,mother=read('Chibi mother pixel sprite.png',1)[0]
mother.resize((164,252),Image.Resampling.NEAREST).save(OUT/'mom_full.png')
# Cut just below the chin: no dress or shoulders in head-only UI icons.
portrait=mother.crop((0,0,mother.width,501))
icon=Image.new('RGBA',(144,144))
portrait.thumbnail((136,136),Image.Resampling.NEAREST)
icon.paste(portrait,((144-portrait.width)//2,(144-portrait.height)//2))
icon.save(OUT/'momhead.png')

npcs = npc_rows('Adult chibi NPC animation atlas.png', 8, 6)
report = write_npc_rows('merchant', npcs[:2])
report += prepare_updated_npcs()
report += write_npc_rows('carpenter', npcs[4:])
report += prepare_loan_shark()

# Reuse the authored ending composition, replacing its full-body Mom source.
art=runpy.run_path(str(ROOT/'Tools/Generate-Coastal-Art.py'))
env=art['menu_art'].__globals__
Canvas=art['Canvas']
for path in OUT.glob('*.png'):
    im=Image.open(path).convert('RGBA');c=Canvas(*im.size);c.p=list(im.getdata())
    env['ILLUSTRATIONS'][path.stem]=c
env['healthy_mother']=lambda:env['ILLUSTRATIONS']['mom_full']
save=Canvas.save
def save_ending(self,name):
    if name.startswith('menu_victory_'):save(self,name)
Canvas.save=save_ending
env['child']()
env['menu_art']()

roles = ('merchant', 'healer', 'carpenter', 'banker')
review=Image.new('RGBA',(1056,208 * len(roles)),'#dcd6c9')
for row,role in enumerate(roles):
    indices = (0, 2, 5) if role == 'banker' else (0, 3, 6)
    for col in range(6):
        state='idle' if col<3 else 'talk'
        im=Image.open(OUT/f'npc_{role}_{state}_{indices[col%3]:02}.png')
        review.alpha_composite(im,(col*176,row*208))
review.convert('RGB').save(REVIEW/'npc-review.png')
contact=Image.new('RGBA',(744,244),'#dcd6c9')
for i in range(6):contact.alpha_composite(Image.open(OUT/f'mom_bed_{i:02}.png'),(i*124,0))
contact.alpha_composite(icon,(0,96))
contact.convert('RGB').save(REVIEW/'mom-review.png')
(REVIEW/'slicing.json').write_text(json.dumps(report,indent=2))
print(f'Prepared 8 bed poses, full-body Mom, head icon, {len(report)} NPC poses and both victory scenes.')
