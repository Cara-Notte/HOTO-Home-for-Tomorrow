"""Prepare the approved nine-row duo sheet into 80 runtime slots. Requires Pillow and NumPy.
Run: python Tools/Prepare-Character-Sheet.py [source.png]
Dependencies may be installed locally in Tools/.sprite-deps.
"""
from pathlib import Path
import sys, json, hashlib
from collections import deque
sys.path.insert(0, str(Path(__file__).parent / '.sprite-deps'))
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Deliverables/PreparedCharacters'
NAMES = ['idle', 'walk', 'chop', 'fish', 'interact']
CELL = (192, 176)
ANCHOR = (80, 160)  # Pixel boundary at soles, measured from top-left.

def components(mask):
    h,w = mask.shape
    labels = np.zeros((h,w), np.int32)
    result = []
    for y,x in zip(*np.where(mask)):
        if labels[y,x]: continue
        label = len(result)+1
        queue = deque([(int(y),int(x))]); labels[y,x] = label
        pixels = []
        while queue:
            yy,xx = queue.popleft(); pixels.append((yy,xx))
            for dy,dx in ((0,1),(0,-1),(1,0),(-1,0)):
                ny,nx = yy+dy,xx+dx
                if 0<=ny<h and 0<=nx<w and mask[ny,nx] and not labels[ny,nx]:
                    labels[ny,nx]=label;queue.append((ny,nx))
        p=np.array(pixels)
        result.append({'id':label, 'pixels':p, 'area':len(p),
                       'box':[int(p[:,1].min()),int(p[:,0].min()),int(p[:,1].max()+1),int(p[:,0].max()+1)]})
    return labels,result

def prepare(source):
    OUT.mkdir(parents=True,exist_ok=True)
    (OUT/'frames').mkdir(exist_ok=True)
    (OUT/'loops').mkdir(exist_ok=True)
    image = Image.open(source).convert('RGBA')
    a = np.array(image)
    r,g,b,alpha = [a[:,:,i].astype(int) for i in range(4)]
    # Reject only obvious red matte contamination, not the warm hair/skin palette.
    red = (r>140)&(g<65)&(b<65)&(r>g*2.5)
    mask=(alpha>=210)&~red
    # Raised axe in the next row touches the third walking pose's left foot.
    mask[864:874, 400:450] = False
    # This approved sheet has nine uneven rows. Split at the measured baselines
    # first: several girl's idle/walk poses touch across the row boundary.
    assert image.size == (1374, 1145), 'Re-measure row bounds for a different source sheet.'
    boundaries = [0, 138, 270, 400, 514, 624, 751, 874, 1002, 1145]
    labels = np.zeros(mask.shape, np.int32)
    source_rows = []
    next_id = 0
    for top, bottom in zip(boundaries, boundaries[1:]):
        local_labels, parts = components(mask[top:bottom])
        bodies = sorted([p for p in parts if p['area'] > 2000], key=lambda p:p['box'][0])
        for body in bodies:
            next_id += 1
            labels[top:bottom][local_labels == body['id']] = next_id
            body['id'] = next_id
            body['pixels'][:, 0] += top
            body['box'][1] += top
            body['box'][3] += top
        source_rows.append(bodies)
    assert [len(r) for r in source_rows] == [7,7,8,8,8,8,8,8,8], 'Unexpected source poses.'
    # Preserve the existing eight-slot runtime/clip contract. Hold the final pose
    # for short rows. Girl tools share one source row: axes 0..5, rod 6, rest 7.
    rows = [r + [r[-1]] * (8-len(r)) for r in source_rows[:7]]
    rows += [source_rows[7][:6] + [source_rows[7][0]] * 2,
             [source_rows[7][6]] * 8, source_rows[8]]
    atlas=Image.new('RGBA',(CELL[0]*8,CELL[1]*10))
    preview=Image.new('RGB',atlas.size,'#ddd8cd')
    frames=[]; reports=[]
    for row,bodies in enumerate(rows):
        rowframes=[]
        for col,body in enumerate(bodies):
            x0,y0,x1,y1=body['box']
            # Preserve enclosed features: the generated original has partial-alpha holes.
            local=(labels[y0:y1,x0:x1]==body['id'])
            invlabels,holes=components(~np.pad(local,1))
            enclosed=np.zeros(local.shape,bool)
            for hole in holes:
                hx0,hy0,hx1,hy1=hole['box']
                if hx0>0 and hy0>0 and hx1<local.shape[1]+2 and hy1<local.shape[0]+2:
                    enclosed |= invlabels[1:-1,1:-1]==hole['id']
            local |= enclosed
            # Recover thin line satellites from the source only inside this frame's
            # rod corridor; other floating source noise is deliberately discarded.
            frame_mask=np.zeros(mask.shape,bool)
            frame_mask[y0:y1,x0:x1]=local
            if row%5==3 and (row>=5 or col<7):
                # The rod tip is the rightmost body-connected dark pixel above hands.
                p=body['pixels'];upper=p[p[:,0]<y1-35]
                tipx=int(upper[:,1].max());tipys=upper[upper[:,1]>=tipx-1,0]
                tipy=int(tipys.min())
                xx0=max(0,tipx-7);xx1=min(a.shape[1],tipx+6)
                yy1=min(y1, a.shape[0])
                thin=(alpha[tipy:yy1,xx0:xx1]>=70)&(r[tipy:yy1,xx0:xx1]<150)&(g[tipy:yy1,xx0:xx1]<115)&(b[tipy:yy1,xx0:xx1]<100)
                frame_mask[tipy:yy1,xx0:xx1] |= thin
            # A hook/line that belongs to the rod is connected to it. Remove the
            # disconnected duplicate line fragments from the generated source.
            region=frame_mask[max(0,y0-4):y1+4,max(0,x0-4):min(a.shape[1],x1+12)]
            region_labels,region_parts=components(region)
            if len(region_parts)>1:
                largest=max(region_parts,key=lambda p:p['area'])
                region[:] = region_labels==largest['id']
            # Sole midpoint excludes a tool's overhang; use the lowest six body rows.
            p=body['pixels'];feet=p[p[:,0]>=y1-6]
            footx=int(round((int(feet[:,1].min())+int(feet[:,1].max())+1)/2))
            footy=y1
            ys,xs=np.where(frame_mask)
            sx0,sy0,sx1,sy1=int(xs.min()),int(ys.min()),int(xs.max()+1),int(ys.max()+1)
            pixels=a[sy0:sy1,sx0:sx1].copy()
            keep=frame_mask[sy0:sy1,sx0:sx1]
            pixels[:,:,3]=np.where(keep,255,0);pixels[~keep]=0
            frame=Image.new('RGBA',CELL)
            dx,dy=ANCHOR[0]+sx0-footx,ANCHOR[1]+sy0-footy
            assert dx>=1 and dy>=1 and dx+pixels.shape[1]<=CELL[0]-1 and dy+pixels.shape[0]<=CELL[1]-1, (row,col,'clipped',dx,dy,pixels.shape,footx,footy)
            frame.paste(Image.fromarray(pixels),(dx,dy))
            if row%5==3 and (row>=5 or col<7):
                # Thin source lines vanish under the game's camera sampling. Give
                # the exposed rod/line a 3-pixel horizontal footprint, preserving
                # its path and color; never expand the character or its clothing.
                fa=np.array(frame);original=fa.copy()
                yy,xx=np.where((original[:,:,3]>0)&(original[:,:,0]<150)&(np.indices(original.shape[:2])[1]>ANCHOR[0]+48))
                for py,px in zip(yy,xx):
                    for nx in (px-1,px+1):
                        if 0<=nx<CELL[0] and not original[py,nx,3]:fa[py,nx]=original[py,px]
                frame=Image.fromarray(fa)
            name=f'{"boy" if row<5 else "girl"}_{NAMES[row%5]}_{col:02d}'
            frame.save(OUT/'frames'/f'{name}.png')
            atlas.paste(frame,(col*CELL[0],row*CELL[1]))
            preview.paste(frame,(col*CELL[0],row*CELL[1]),frame)
            rowframes.append(frame)
            frames.append({'name':name,'row':row,'column':col,'sourceBounds':[sx0,sy0,sx1,sy1],
                           'sourceFoot':[footx,footy], 'rect':[col*CELL[0],(9-row)*CELL[1],*CELL],
                           'pivot':[ANCHOR[0]/CELL[0],1-ANCHOR[1]/CELL[1]]})
        # Preview exactly the eight frames, left to right; no synthesized in-betweens.
        bgframes=[]
        for f in rowframes:
            bg=Image.new('RGB',CELL,'#ddd8cd');bg.paste(f,(0,0),f);bgframes.append(bg.resize((384,352),Image.Resampling.NEAREST))
        duration=160 if row%5==0 else 110
        bgframes[0].save(OUT/'loops'/f'{"boy" if row<5 else "girl"}_{NAMES[row%5]}.gif',save_all=True,append_images=bgframes[1:],duration=duration,loop=0,disposal=2,optimize=False)
        arr=[np.array(f).astype(float) for f in rowframes]
        differences=[float(np.mean(np.abs(arr[(i+1)%8]-arr[i]))/255) for i in range(8)]
        reports.append({'character':'boy' if row<5 else 'girl','animation':NAMES[row%5],
                        'frameCount':8,'durationMs':duration,'adjacentDifferences':differences,
                        'seamDifference':differences[-1], 'seamWarning':bool(differences[-1]>max(.015,np.median(differences[:-1])*2))})
    atlas.save(OUT/'characters-prepared.png')
    preview.save(OUT/'contact-sheet.png')
    manifest={'source':str(source.relative_to(ROOT)),'sourceSha256':hashlib.sha256(source.read_bytes()).hexdigest(),
              'sourceRowFrameCounts':[len(r) for r in source_rows],
              'mappingNotes':'Boy idle/walk hold frame 7 in slot 8. Girl chop uses tool poses 1-6 then returns to pose 1. Girl fish holds the single supplied rod pose.',
              'cellSize':CELL,'columns':8,'rows':10,'anchorTopLeft':ANCHOR,'frames':frames,'loops':reports}
    (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2))
    assert set(np.unique(np.array(atlas)[:,:,3]))=={0,255}
    assert len(frames)==80 and len(reports)==10
    make_viewer()
    print(json.dumps({'frames':80,'loops':10,'alpha':'binary','padding':'passed','seamWarnings':[r for r in reports if r['seamWarning']],'output':str(OUT)},indent=2))

def make_viewer():
    cards=''.join(f'<section><h2>{who.title()} · {action}</h2><div class="sprite" style="--row:{r}"></div></section>' for r,(who,action) in enumerate((who,act) for who in ('boy','girl') for act in NAMES))
    html='''<!doctype html><meta charset="utf-8"><title>Character loop review</title>
<style>body{font:16px system-ui;background:#222832;color:#f5ead6;margin:28px}header{position:sticky;top:0;background:#222832;padding:12px;z-index:2}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(210px,1fr));gap:16px}section{background:#ddd8cd;color:#273243;border-radius:8px;text-align:center}h2{font-size:16px}.sprite{width:192px;height:176px;margin:auto;background-image:url(characters-prepared.png);background-position:calc(var(--frame)*-192px) calc(var(--row)*-176px);image-rendering:pixelated}button,input{margin:8px}small{display:block}</style>
<header><h1>80-frame character review</h1><p><a href="presentation.html" style="color:#a6d9df">Head portraits and menu artwork</a></p><button id="play">Pause</button><label>Speed <input id="speed" type="range" min="2" max="16" value="8"> <span id="fps">8 fps</span></label><label>Frame <input id="frame" type="range" min="0" max="7" value="0"></label><small>Read each row left to right. Frame 8 returns directly to frame 1. Shared foot anchor: (80,160) in every 192×176 cell.</small></header><main>'''+cards+'''</main><script>let running=true,f=0,last=0;const root=document.documentElement;root.style.setProperty('--frame',0);play.onclick=()=>{running=!running;play.textContent=running?'Pause':'Play'};frame.oninput=()=>{running=false;play.textContent='Play';f=+frame.value;root.style.setProperty('--frame',f)};speed.oninput=()=>fps.textContent=speed.value+' fps';function tick(t){if(running&&t-last>=1000/+speed.value){f=(f+1)%8;frame.value=f;root.style.setProperty('--frame',f);last=t}requestAnimationFrame(tick)}requestAnimationFrame(tick)</script>'''
    (OUT/'review.html').write_text(html,encoding='utf-8')

if __name__=='__main__':
    source=Path(sys.argv[1]).resolve() if len(sys.argv)>1 else ROOT/'Tools/SourceArt/characters-source.png'
    if not source.exists():
        source=next((ROOT/'.codex-remote-attachments').rglob('1-1000009501.png'))
    prepare(source)

