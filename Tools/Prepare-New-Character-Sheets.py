"""Slice the three supplied character images. Requires Tools/.sprite-deps Pillow/NumPy."""
from pathlib import Path
import hashlib
import json
import runpy
import sys

sys.path.insert(0, str(Path(__file__).parent / '.sprite-deps'))
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'Tools/SourceArt/NewCharacters'
OUT = ROOT / 'Deliverables/PreparedCharacters'
NAMES = ['idle', 'walk', 'chop', 'fish', 'interact']
COUNTS = [4, 8, 6, 6, 4]
WALK_FRAMES = {'boy': [0, 1, 3, 6, 7], 'girl': [0, 2, 3, 6, 7]}
WALK_FRAME_MS = {'boy': 160, 'girl': 160}
CELL, ANCHOR = (192, 176), (80, 160)
components = runpy.run_path(str(Path(__file__).with_name('Prepare-Character-Sheet.py')))['components']


def silhouettes(path):
    a = np.array(Image.open(path).convert('RGBA'))
    r, g, b, alpha = [a[:, :, i].astype(int) for i in range(4)]
    # Discard exterior red matte and disconnected transparent-edge specks.
    red = (r > 140) & (g < 65) & (b < 65) & (r > g * 2.5)
    labels, parts = components((alpha >= 210) & ~red)
    return a, labels, [p for p in parts if p['area'] > 2500]


def isolate(a, labels, body):
    x0, y0, x1, y1 = body['box']
    keep = labels[y0:y1, x0:x1] == body['id']
    # Restore enclosed eyes/skin highlights with partial source alpha.
    inverse, holes = components(~np.pad(keep, 1))
    for hole in holes:
        hx0, hy0, hx1, hy1 = hole['box']
        if hx0 > 0 and hy0 > 0 and hx1 < keep.shape[1] + 2 and hy1 < keep.shape[0] + 2:
            keep |= inverse[1:-1, 1:-1] == hole['id']
    pixels = a[y0:y1, x0:x1].copy()
    pixels[:, :, 3] = np.where(keep, 255, 0)
    pixels[~keep] = 0
    return Image.fromarray(pixels)


def prepare():
    for folder in ('frames', 'loops', 'portraits', 'presentation-characters'):
        (OUT / folder).mkdir(parents=True, exist_ok=True)
    # Only remove obsolete generated frame exports; the prior version is backed up.
    for path in (OUT / 'frames').glob('*.png'):
        path.unlink()
    atlas = Image.new('RGBA', (CELL[0] * 8, CELL[1] * 10))
    preview = Image.new('RGB', atlas.size, '#ddd8cd')
    frames, loops, sources = [], [], {}
    boy_walk_path = SOURCE / 'Boy_Walk_5_Frames.png'
    boy_walk = Image.open(boy_walk_path).convert('RGBA')
    assert boy_walk.size == (5 * CELL[0], CELL[1])
    boy_walk_cells = dict(zip(WALK_FRAMES['boy'], range(5)))
    sources['boy_walk'] = {'path': str(boy_walk_path.relative_to(ROOT)),
                           'sha256': hashlib.sha256(boy_walk_path.read_bytes()).hexdigest()}
    for character, pattern in (('boy', 'Pixel Boy*'), ('girl', 'Eight-frame*')):
        path = next(SOURCE.glob(pattern))
        a, labels, bodies = silhouettes(path)
        assert len(bodies) == sum(COUNTS), (character, 'Unexpected pose count', len(bodies))
        sources[character] = {'path': str(path.relative_to(ROOT)), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}
        # Whole-image components preserve tools that cross nominal row boundaries.
        boundaries = [0, 214, 400, 605, 789 if character == 'girl' else 803, 992]
        for action, (top, bottom), count in zip(NAMES, zip(boundaries, boundaries[1:]), COUNTS):
            row_bodies = sorted([p for p in bodies if top <= p['box'][1] < bottom], key=lambda p: p['box'][0])
            assert len(row_bodies) == count, (character, action, len(row_bodies))
            row = (5 if character == 'girl' else 0) + NAMES.index(action)
            row_frames = []
            for col, body in enumerate(row_bodies):
                x0, y0, x1, y1 = body['box']
                pixels = isolate(a, labels, body)
                pa = np.array(pixels)
                # Size from orange hair to soles so raised tools retain body scale.
                hair = (pa[:, :, 3] > 0) & (pa[:, :, 0] > 190) & (pa[:, :, 1] > 70) & (pa[:, :, 1] < 195) & (pa[:, :, 2] < 125)
                hair_top = int(np.where(hair)[0].min())
                # A lowered axe can extend beneath the shoes. Find soles only in
                # the blue torso's horizontal corridor, excluding the tool head.
                blue = (pa[:, :, 3] > 0) & (pa[:, :, 0] < 90) & (pa[:, :, 2] > 60) & (pa[:, :, 2] > pa[:, :, 0].astype(int) * 1.3) & (pa[:, :, 1] > 30)
                torso_x = float(np.where(blue)[1].mean()) + x0
                body_pixels = body['pixels'][np.abs(body['pixels'][:, 1] - torso_x) < 36]
                foot_y = int(body_pixels[:, 0].max()) + 1
                scale = 120 / (foot_y - y0 - hair_top)
                feet = body_pixels[body_pixels[:, 0] >= foot_y - 6]
                foot_x = (int(feet[:, 1].min()) + int(feet[:, 1].max()) + 1) / 2
                size = (round(pixels.width * scale), round(pixels.height * scale))
                resized = pixels.resize(size, Image.Resampling.NEAREST)
                dx = ANCHOR[0] - round((foot_x - x0) * size[0] / pixels.width)
                dy = ANCHOR[1] - round((foot_y - y0) * size[1] / pixels.height)
                assert dx >= 1 and dy >= 1 and dx + size[0] < CELL[0] and dy + size[1] < CELL[1], (character, action, col, 'clipped', dx, dy, size)
                frame = Image.new('RGBA', CELL)
                frame.paste(resized, (dx, dy))
                source = character
                source_bounds, source_foot = body['box'], [foot_x, foot_y]
                if character == 'boy' and action == 'walk' and col in boy_walk_cells:
                    left = boy_walk_cells[col] * CELL[0]
                    frame = boy_walk.crop((left, 0, left + CELL[0], CELL[1]))
                    source, scale = 'boy_walk', 1
                    source_bounds, source_foot = (left, 0, left + CELL[0], CELL[1]), [left + ANCHOR[0], ANCHOR[1]]
                name = f'{character}_{action}_{col:02d}'
                frame.save(OUT / 'frames' / f'{name}.png')
                atlas.paste(frame, (col * CELL[0], row * CELL[1]))
                preview.paste(frame, (col * CELL[0], row * CELL[1]), frame)
                row_frames.append(frame)
                frames.append({'name': name, 'row': row, 'column': col, 'source': source,
                               'sourceBounds': source_bounds, 'sourceFoot': source_foot, 'scale': scale,
                               'rect': [col * CELL[0], (9-row) * CELL[1], *CELL],
                               'pivot': [ANCHOR[0] / CELL[0], 1 - ANCHOR[1] / CELL[1]]})
            duration = 320 if action == 'idle' else WALK_FRAME_MS[character] if action == 'walk' else 110
            bg_frames = []
            playback_indices = WALK_FRAMES[character] if action == 'walk' else list(range(count))
            for index in playback_indices:
                frame = row_frames[index]
                bg = Image.new('RGB', CELL, '#ddd8cd')
                bg.paste(frame, (0, 0), frame)
                bg_frames.append(bg.resize((384, 352), Image.Resampling.NEAREST))
            bg_frames[0].save(OUT / 'loops' / f'{character}_{action}.gif', save_all=True,
                              append_images=bg_frames[1:], duration=duration, loop=0, disposal=2, optimize=False)
            loops.append({'character': character, 'animation': action, 'frameCount': len(playback_indices),
                          'sourceFrameNumbers': [i + 1 for i in playback_indices], 'durationMs': duration})
    atlas.save(OUT / 'characters-prepared.png')
    preview.save(OUT / 'contact-sheet.png')

    path = SOURCE / 'Pixel Chibi Boy and Girl.png'
    a, labels, bodies = silhouettes(path)
    bodies.sort(key=lambda p: p['box'][0])
    assert len(bodies) == 2
    sources['presentation'] = {'path': str(path.relative_to(ROOT)), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}
    presentation = []
    for character, body in zip(('boy', 'girl'), bodies):
        figure = isolate(a, labels, body)
        figure.save(OUT / 'presentation-characters' / f'{character}.png')
        x0, y0, x1, y1 = body['box']
        # Faces end at y=611, above the white collars and blue clothing.
        head = figure.crop((0, 0, figure.width, 612 - y0))
        width = 110 if character == 'boy' else 115
        head = head.resize((width, round(head.height * width / head.width)), Image.Resampling.NEAREST)
        head.save(OUT / 'portraits' / f'portrait_{character}.png')
        presentation.append({'character': character, 'sourceBounds': body['box'], 'headSourceBottom': 612})
    manifest = {'sources': sources, 'sourceRowFrameCounts': COUNTS, 'frameCount': len(frames),
                'mappingNotes': 'The five replacement boy walk poses occupy atlas columns 1,2,4,7,8 in playback order. The girl uses columns 1,3,4,7,8. Both use 160 ms per pose.',
                'cellSize': CELL, 'columns': 8, 'rows': 10, 'anchorTopLeft': ANCHOR,
                'frames': frames, 'loops': loops, 'presentation': presentation}
    (OUT / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
    assert set(np.unique(np.array(atlas)[:, :, 3])) == {0, 255}
    assert len(frames) == 56
    make_viewer()
    print(json.dumps({'frames': len(frames), 'loops': len(loops), 'sourceCounts': COUNTS,
                      'alpha': 'binary', 'padding': 'passed', 'output': str(OUT)}, indent=2))


def make_viewer():
    cards = []
    for r, (who, action) in enumerate((who, act) for who in ('boy', 'girl') for act in NAMES):
        indices = WALK_FRAMES[who] if action == 'walk' else list(range(COUNTS[r%5]))
        order = ','.join(map(str, indices))
        duration = 320 if action == 'idle' else WALK_FRAME_MS[who] if action == 'walk' else 110
        cards.append(f'<section data-count="{len(indices)}" data-frames="{order}" data-ms="{duration}"><h2>{who.title()} · {action} ({len(indices)})</h2><div class="sprite" style="--row:{r};--frame:0"></div></section>')
    cards = ''.join(cards)
    html = '''<!doctype html><meta charset="utf-8"><title>New character sheets</title>
<style>body{font:16px system-ui;background:#222832;color:#f5ead6;margin:28px}header{position:sticky;top:0;background:#222832;padding:12px;z-index:2}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(210px,1fr));gap:16px}section{background:#ddd8cd;color:#273243;border-radius:8px;text-align:center}h2{font-size:16px}.sprite{width:192px;height:176px;margin:auto;background-image:url(characters-prepared.png);background-position:calc(var(--frame)*-192px) calc(var(--row)*-176px);image-rendering:pixelated}button,input{margin:8px}</style>
<header><h1>56 supplied character poses</h1><p><a href="presentation.html" style="color:#a6d9df">Image 3: portraits and menu artwork</a></p><button id="play">Pause</button><label>Frame <input id="frame" type="range" min="0" max="7" value="0"></label><p>Each row uses its actual frame count. Shared foot anchor (80,160).</p></header><main>''' + cards + '''</main><script>let running=true,start=performance.now();const cards=[...document.querySelectorAll('section')];play.onclick=()=>{running=!running;play.textContent=running?'Pause':'Play';start=performance.now()};frame.oninput=()=>{running=false;play.textContent='Play';cards.forEach(c=>c.querySelector('.sprite').style.setProperty('--frame',c.dataset.frames.split(',')[+frame.value%c.dataset.count]))};function tick(t){if(running)cards.forEach(c=>c.querySelector('.sprite').style.setProperty('--frame',c.dataset.frames.split(',')[Math.floor((t-start)/c.dataset.ms)%c.dataset.count]));requestAnimationFrame(tick)}requestAnimationFrame(tick)</script>'''
    (OUT / 'review.html').write_text(html, encoding='utf-8')


if __name__ == '__main__':
    prepare()
