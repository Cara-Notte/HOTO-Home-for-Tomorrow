"""Recompose only character/menu artwork, reusing existing environment and adult art."""
from pathlib import Path
import runpy

ROOT = Path(__file__).resolve().parents[1]
ns = runpy.run_path(str(Path(__file__).with_name('Generate-Coastal-Art.py')))
load = runpy.run_path(str(Path(__file__).with_name('Character-Sheet-Art.py')))['load_rgba']
for path in ns['OUT'].glob('*.png'):
    ns['ILLUSTRATIONS'][path.stem] = load(ns['Canvas'], path)
ns['child']()
ns['menu_art']()
runpy.run_path(str(Path(__file__).with_name('Character-Sheet-Art.py')))['export_presentation'](ns)
print('Updated character menus, both endings and image-3 head portraits.')
