"""Use image 3's standalone duo for illustrated menus and cropped UI portraits.

PNG loading uses the standard library so coastal artwork can still regenerate
without a separate image package. Only 8-bit RGBA PNGs are accepted.
"""
from pathlib import Path
import struct
import zlib
import hashlib
import json
import shutil


def load_rgba(Canvas, path):
    data = path.read_bytes()
    if data[:8] != b'\x89PNG\r\n\x1a\n':
        raise ValueError(f'Invalid PNG: {path}')
    offset = 8
    compressed = bytearray()
    width = height = None
    while offset < len(data):
        size = struct.unpack_from('!I', data, offset)[0]
        kind = data[offset+4:offset+8]
        payload = data[offset+8:offset+8+size]
        if kind == b'IHDR':
            width, height, depth, color, compression, filtering, interlace = struct.unpack('!2I5B', payload)
            if (depth, color, compression, filtering, interlace) != (8, 6, 0, 0, 0):
                raise ValueError('Expected non-interlaced 8-bit RGBA PNG')
        elif kind == b'IDAT':
            compressed.extend(payload)
        offset += size + 12
    raw = zlib.decompress(compressed)
    stride = width * 4
    previous = bytearray(stride)
    pixels = []
    for y in range(height):
        pos = y * (stride + 1)
        mode = raw[pos]
        row = bytearray(raw[pos+1:pos+stride+1])
        if mode not in range(5):
            raise ValueError(f'Unsupported PNG filter: {mode}')
        for i in range(stride):
            left = row[i-4] if i >= 4 else 0
            above = previous[i]
            corner = previous[i-4] if i >= 4 else 0
            if mode == 1:
                predictor = left
            elif mode == 2:
                predictor = above
            elif mode == 3:
                predictor = (left + above) // 2
            elif mode == 4:
                p = left + above - corner
                distances = (abs(p-left), abs(p-above), abs(p-corner))
                predictor = (left, above, corner)[distances.index(min(distances))]
            else:
                predictor = 0
            row[i] = (row[i] + predictor) & 255
        pixels.extend(tuple(row[i:i+4]) for i in range(0, stride, 4))
        previous = row
    result = Canvas(width, height)
    result.p = pixels
    return result


def install(ns):
    Canvas = ns['Canvas']
    original_child = ns['child']
    prepared = Path(ns['__file__']).resolve().parents[1] / 'Deliverables/PreparedCharacters'
    frames = {}

    def children():
        original_child()  # Retain only the hidden missing-atlas fallback rig.
        for name in ('boy', 'girl'):
            portrait = load_rgba(Canvas, prepared / 'portraits' / ('portrait_' + name + '.png'))
            portrait.save('portrait_' + name)

    def illustrated_child(c, x, foot, scale, girl):
        if girl not in frames:
            name = 'girl' if girl else 'boy'
            frames[girl] = load_rgba(Canvas, prepared / 'presentation-characters' / (name + '.png'))
        frame = frames[bool(girl)]
        height = 86 * scale
        width = height * frame.w / frame.h
        c.ellipse(x-18*scale, foot-3*scale, 38*scale, 5*scale, '596d49')
        # The boy's wide fringe is left of his feet; center on the shoe midpoint.
        center = .515 if girl else .508
        c.blit(frame, x-width*center, foot-height, width, height)

    ns['child'] = children
    ns['illustrated_child'] = illustrated_child


def export_presentation(ns):
    root = Path(ns['__file__']).resolve().parents[1]
    source = root / 'Assets/Hoto/Art/Resources/Coastal'
    destination = root / 'Deliverables/PreparedCharacters'
    records = {}
    groups = {
        'portraits': ['portrait_boy', 'portrait_girl'],
        'illustrations': ['menu_landscape', 'menu_choice_boy', 'menu_choice_girl',
                          'menu_victory_boy', 'menu_victory_girl', 'menu_defeat_boy', 'menu_defeat_girl']
    }
    for folder, names in groups.items():
        (destination/folder).mkdir(parents=True, exist_ok=True)
        for name in names:
            path = source/(name+'.png')
            shutil.copyfile(path, destination/folder/path.name)
            records[f'{folder}/{path.name}'] = hashlib.sha256(path.read_bytes()).hexdigest()
    (destination/'presentation-manifest.json').write_text(json.dumps(records, indent=2))
    cards = ''.join(f'<figure><img src="{folder}/{name}.png"><figcaption>{name}</figcaption></figure>'
                    for folder, names in groups.items() for name in names)
    (destination/'presentation.html').write_text('''<!doctype html><meta charset="utf-8">
<title>Boy and girl presentation assets</title><style>
body{font:16px system-ui;background:#252d30;color:#f6ead0;margin:32px}
main{display:flex;flex-wrap:wrap;gap:20px}figure{margin:0;padding:16px;background:#dcd6c9;color:#26372e;border-radius:8px}
img{display:block;max-width:440px;max-height:320px;image-rendering:pixelated}
figure:nth-child(-n+2) img{height:140px}figcaption{margin-top:12px}</style>
<h1>Boy and girl presentation assets</h1><p>Selection, endings and head icons use image 3. Gameplay uses images 1 and 2.</p><main>'''+cards+'</main>', encoding='utf-8')
