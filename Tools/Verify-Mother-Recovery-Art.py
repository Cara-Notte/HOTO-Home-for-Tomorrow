"""Verify supplied sheet integrity, shared soles and all eight bedside neck seams."""
from pathlib import Path
import hashlib
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'Tools/.sprite-deps'))
import numpy as np
from PIL import Image

source = ROOT / 'Tools/SourceArt/FamilyNPC/Chibi Mother Six-Frame Idle Loop.png'
imported = ROOT / 'Assets/Hoto/Art/Resources/Characters/mom-idle.png'
assert source.read_bytes() == imported.read_bytes()
image = Image.open(source).convert('RGBA')
assert image.size == (2172, 724)
data = np.asarray(image)
report = ['PASS: Imported idle atlas is byte-identical to the supplied source.',
          'SHA256: ' + hashlib.sha256(source.read_bytes()).hexdigest()]
for frame in range(6):
    alpha = data[:, frame * 362:(frame + 1) * 362, 3] > 128
    y, x = np.where(alpha)
    assert x.min() > 0 and x.max() < 361 and y.max() == 639
    report.append(f'PASS: Pose {frame + 1} is unclipped and shares its bottom opaque row at y=639.')

head_left = -.75 - 1.12 / 2
blanket_left = -.75 + (115 / 124 - .5) * 1.12
coastal = ROOT / 'Assets/Hoto/Art/Resources/Coastal'
quilts = [np.asarray(Image.open(coastal / f'blanket{stage}.png'))[:, :, 3] for stage in ('', '1', '2')]
assert all(alpha.shape == (48, 114) for alpha in quilts)
for stage, quilt in enumerate(quilts):
    bed = np.asarray(Image.open(coastal / ('bed' + (str(stage) if stage else '') + '.png')))[:, :, 3]
    # Project the actual hem onto the 144 x 80 bed frame at both breathing extrema.
    # Intermediate heights are linear, so the smaller overlap bounds the entire cycle.
    columns = np.floor((blanket_left + 1.44 + (np.arange(114) + .5) * 1.40 / 114) * 50).astype(int)
    mattress = np.argmax(bed[:, columns] > 0, axis=0)
    hem = 1 - np.argmax(quilt[::-1, :] > 0, axis=0) / 48
    for breath in (-1, 1):
        height = .60 + breath * .025 * 48 / 114
        bottom = (1.45 - (.93 + (.5 - hem) * height)) * 50
        assert np.all(bottom - mattress >= 2)
    assert np.all(bed[39:72, 5:140] == 255)
    report.append(f'PASS: Stage {stage} has a solid bed base and at least two pixels of quilt overlap.')
for frame in range(8):
    head = np.asarray(Image.open(ROOT / f'Assets/Hoto/Art/Resources/Coastal/mom_bed_{frame:02}.png').convert('RGBA'))
    y, x = np.where(head[:, :, 3] > 0)
    assert x.max() == 121
    skin_right = head_left + (x.max() + 1) * 1.12 / 124
    assert abs(skin_right - blanket_left - 7 * 1.12 / 124) < 1e-8
    neck_rows = np.where(head[:, 121, 3] > 0)[0]
    # Sample the actual hem on each quilt across the whole seven-pixel overlap.
    for breath in np.linspace(-1, 1, 21):
        neck_y = 1.10 + breath * .007 + (.5 - (neck_rows + .5) / 92) * .831
        height = .60 + breath * .025 * 48 / 114
        rows = np.floor((.5 - (neck_y - .93) / height) * 48).astype(int)
        assert rows.min() >= 0 and rows.max() < 48
        columns = int(np.ceil((skin_right - blanket_left) * 114 / 1.40))
        for alpha in quilts:
            assert np.all(alpha[rows, :columns] == 255)
    report.append(f'PASS: Bed pose {frame + 1} retains seven source pixels of neck overlap on all three quilts throughout breathing.')

out = ROOT / 'Verification/HomeRefinement/art-verification.txt'
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text('\n'.join(report) + '\n', encoding='utf-8')
print('\n'.join(report))
