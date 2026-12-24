"""Assemble two local review archives after the Unity build has completed."""
from zipfile import ZipFile, ZIP_DEFLATED
from pathlib import Path
from hashlib import sha256
import os
import subprocess
base=Path(__file__).resolve().parents[2]
os.chdir(base)
out=Path('Deliverables/SaverUnity')
evidence=Path('Verification/SaverUnity')
scene='Assets/Hoto/Scenes/Hoto.unity'
assert (evidence/'build.txt').read_text().startswith('Succeeded')
assert not list(Path('Assets/Hoto').glob('SaverExport-*'))
assert not Path('Assets/Hoto/Resources/SaverArtwork.bytes').exists()
backup=Path('Backups/Pre-SaverUnity.zip')
if backup.exists():
    with ZipFile(backup) as originals:
        media=[f for f in originals.namelist() if f.lower().endswith(('.png','.jpg','.wav','.ogg','.ttf','.otf','.unity','.mp3','.psd','.shader'))]
        for f in media:
            assert Path(f).read_bytes()==originals.read(f),f
        for f in originals.namelist():
            if f.startswith('Assets/'):
                assert Path(f).exists(),f
        report=f'All original Assets paths present. {len(media)} original media, shader and scene files identical to backup.\n'
        print(report)
        (evidence/'preservation.txt').write_text(report)
# The delivered reports are written from the recorded results, then packed.
subprocess.run(['node','Tools/SaverUnity/report.mjs'],check=True)
def folderfiles(directory):
    return sorted(p for p in Path(directory).rglob('*') if p.is_file() and not p.name.startswith('.'))
def pack(title,items,required):
    path=out/('HOTO-Unity-'+title+'.zip')
    with ZipFile(path,'w',ZIP_DEFLATED,compresslevel=4) as z:
        for f,arc in items:
            z.write(f,arc.as_posix())
    with ZipFile(path) as z:
        assert z.testzip() is None
        assert set(required)<=set(z.namelist())
        assert len(z.namelist())==len(set(z.namelist()))
        print(path,len(z.namelist()),path.stat().st_size,sha256(path.read_bytes()).hexdigest())
files=folderfiles(out/'Preview')+[out/f for f in ['Play-HOTO.cmd','serve.cjs','README.md','Financial-settings.md','Architecture.md','Performance-report.md','Regression-results.md']]
pack('Preview',[(f,f.relative_to(out)) for f in files],['Preview/index.html','Preview/assets/art/home.bin','Preview/assets/parts/foley.br','Preview/src/preview.js','Preview/Build/engine-start.wasm.br','Play-HOTO.cmd'])
sources=[p for d in ['Assets','ProjectSettings','Packages','Tools/SaverUnity'] for p in folderfiles(d) if not str(p.as_posix()).startswith('Assets/_Recovery')]
sources.extend(evidence/n for n in ['core-results.txt','settings.json','settings.txt','build.txt'])
sources.extend(evidence/n for n in ['performance-10mbps-performance.json','performance-10mbps-efficiency.json','phone/save.json','phone/phone.json','new-game-repeats.json','performance-10mbps-cpu4.json','regression/results.json','parity/parity.json','audio.txt','windows-check.txt','windows-self-test.txt','mobile-journey.json','preservation.txt'] if (evidence/n).is_file())
pack('Source',[(f,f) for f in sources]+[(out/f,out/f) for f in ['Play-HOTO.cmd','serve.cjs','README.md','Financial-settings.md','Architecture.md','Performance-report.md','Regression-results.md']], [scene,'Assets/Hoto/Scripts/Core/SaverBridge.cs','Packages/manifest.json','Tools/SaverUnity/Build.ps1'])


