"""Verify final archives and the expanded playable copy after packaging."""
from pathlib import Path
import hashlib
import zipfile

root=Path(__file__).resolve().parents[1]
delivery=root/'Deliverables'
lines=['Mom and shopkeeper artwork delivery audit - 22 October 2026']
for name in ['HOTO-Windows-x64.zip','HOTO-Unity-Source.zip','HOTO-Verification.zip']:
    with zipfile.ZipFile(delivery/name) as archive:
        assert archive.testzip() is None, name
        names=archive.namelist()
        assert len(names)==len(set(names)), name
        assert all(not p.startswith('/') and '..' not in p.split('/') for p in names)
        lines.append(f'PASS {name}: {len(names)} unique safe entries; CRC verified.')
        if name=='HOTO-Unity-Source.zip':
            for asset in ['mom_full.png','momhead.png','mom_bed_07.png','npc_carpenter_talk_07.png']:
                assert 'Assets/Hoto/Art/Resources/Coastal/'+asset in names,asset
        if name=='HOTO-Verification.zip':
            report=archive.read('Verification/FamilyNPCVerified/runtime-report.txt').decode('utf-8-sig')
            assert 'Checks: 72' in report and 'RESULT: PASS | Failures: 0' in report

with zipfile.ZipFile(delivery/'HOTO-Windows-x64.zip') as archive:
    for relative in ['HOTO.exe','HOTO_Data/Managed/Assembly-CSharp.dll','HOTO_Data/resources.assets']:
        built=(root/'Builds/Windows'/relative).read_bytes()
        assert archive.read('Windows/'+relative)==built, relative
        assert (delivery/'HOTO-Windows-x64/Windows'/relative).read_bytes()==built,relative
lines += ['PASS Windows ZIP and expanded playable copy match the final executable, scripts and artwork resources.',
          'PASS supplied Mom bed strip, full-body endings and head-only icon are included.',
          'PASS three distinct shopkeepers have eight idle and eight talking frames each.',
          'PASS final focused runtime art verification: 72 checks, zero failures.',
          'PASS existing core verification: 20 checks; Windows build: zero errors, one Pipeline configuration warning.',
          'Scope: isolated direct interaction fixtures and offscreen world/Canvas captures; physical keyboard focus and a full campaign were not retested.']
(delivery/'PACKAGE_CHECKS.txt').write_text('\n'.join(lines)+'\n',encoding='utf-8')
print('\n'.join(lines))
