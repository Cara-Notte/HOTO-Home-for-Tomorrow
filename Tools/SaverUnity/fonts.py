"""Prepare web-only font imports without discarding any of HOTO's eight languages."""
from pathlib import Path
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
root=Path(__file__).resolve().parents[2]
out=root/'Tools/SaverUnity/web-fonts'
out.mkdir(exist_ok=True)
res=root/'Assets/Hoto/Resources'
source=res/'NotoSansCJKsc-Regular.otf'
text=''.join(f.read_text(encoding='utf-8-sig') for f in [*(res/'Languages').glob('*.txt'),*(root/'Assets/Hoto/Scripts').rglob('*.cs')])
font=TTFont(source)
opt=subset.Options()
opt.layout_features=[]
sub=subset.Subsetter(options=opt)
sub.populate(unicodes=set(map(ord,text))|set(range(32,256)))
sub.subset(font)
font.save(out/source.name)
f=TTFont(root/'output/playwright/node_modules/@fontsource-variable/manrope/files/manrope-latin-wght-normal.woff2')
f=instantiateVariableFont(f,{'wght':600})
f.flavor=None
f.save(out/'Manrope.ttf')
print([(p.name,p.stat().st_size) for p in out.glob('*')])
