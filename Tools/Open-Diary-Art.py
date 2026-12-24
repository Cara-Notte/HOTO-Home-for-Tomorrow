"""Draw the household diary at half the 1100 x 664 canvas resolution."""
from pathlib import Path
from random import Random
from math import exp, sin, pi
import sys
root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root / "Tools/.sprite-deps"))
from PIL import Image, ImageDraw, ImageFilter

out = root / "Assets/Hoto/Art/Resources/Coastal"
rng = Random(632)
W, H = 550, 332
book = Image.new("RGBA", (W, H))
draw = ImageDraw.Draw(book)
mid = W // 2
def tint(rgb, k):
    return tuple(min(255, max(0, round(v + k))) for v in rgb)

# Padded boards and top stitching.
for i, color in enumerate(["#1b2015", "#38422c", "#242f21", "#738052", "#535f39"]):
    draw.rounded_rectangle((7+i, 10+i, 542-i, 310-i), 8-i, color)
for y in range(15, 307):
    for x in range(12, 538):
        book.putpixel((x,y), tint((75,85,52), rng.randint(-5,5) + ((x+y)%2)*4 - 17*exp(-abs(x-mid)/14)))
for x in range(17,535,4):
    for y in (15,304):
        draw.line((x,y,x+1,y), "#b59d61")
for y in range(18,304,4):
    for x in (12,537):
        draw.line((x,y,x,y+1), "#ae995f")
for x, dx in ((8,1),(541,-1)):
    for y, dy in ((11,1),(306,-1)):
        for a, c in enumerate(["#684526","#ffe08a","#b6823b","#f5c774","#946732"]):
            n=19-a*2
            draw.line([(x+dx*a,y+dy*n),(x+dx*a,y+dy*4),(x+dx*4,y+dy*a),(x+dx*n,y+dy*a)],c)
        draw.ellipse((x+dx*6-1,y+dy*6-1,x+dx*6+1,y+dy*6+1), "#dbac50")
draw.rounded_rectangle((250,15,299,314),6,"#202519")
# Mirror the rounded olive binding, recessing the head slightly under the pages.
for offset in range(16):
    shade = 14*sin((15-offset)/3)
    for y, depth in ((312-offset, 0), (16+offset, -5)):
        draw.line((252,y,297,y),tint((58,68,42),shade+depth))
# Each vertical slice has its own arch, edge thickness and gutter lighting.
for side in [-1,1]:
    for u in range(258):
        x=mid+(u if side>0 else -1-u)
        d=u/257
        arch=17*exp(-u/34)+6*d*d
        top=round(11+arch)
        bottom=round(278+arch+2*d)
        for y in range(top+5,302):
            z=(y-bottom)/(302-bottom)
            shade=sin(2*pi*6*z)*22 + rng.uniform(-8,7) - z*20 - 52*exp(-u/19)
            book.putpixel((x,y),tint((206,175,121),shade))
        if u>249:
            for y in range(22,300):
                book.putpixel((x,y),tint((199,165,111),rng.randint(-10,10) + (u%2)*26))
            continue
        for y in range(top,bottom+1):
            shade=5*sin(pi*d*1.5)-6*d-6*(y/300)+rng.gauss(0,2.6)
            shade-=51*exp(-u/13)+40*exp(-u/2)+13*exp(-(249-u)/4)
            shade+=8*exp(-((u-41)/24)**2)+(2 if side<0 else -1)
            if y==top or y==bottom-1 or u==248: shade+=14
            if y==bottom or u==249: shade-=42
            book.putpixel((x,y),tint((250,234,198),shade))
        if 30<u<238:
            for y in (top+12,bottom-13):
                book.putpixel((x,y),tint((211,183,133),rng.randint(-5,5)))
        if u==237:
            draw.line((x,top+12,x,bottom-13),"#d3b785")
    # Pressed olive leaves in the outer corners.
    for y, sy in ((30,1),(269,-1)):
        x=mid+side*237
        def corner(a,b): return (x-side*a,y+sy*b)
        for a in (0,1):
            draw.line([corner(0,17+a),corner(3,10+a),corner(10,3+a),corner(17,0+a)],"#b59453")
        for a,b,dx,dy in [(4,4,-3,-3),(6,9,3,6),(9,6,6,3),(14,3,7,2),(3,14,2,7)]:
            draw.polygon([corner(a,b),corner(a+dx//2+1,b+dy//2-1),corner(a+dx,b+dy),corner(a+dx//2-1,b+dy//2+1)],"#9a9557")
        draw.ellipse((*corner(0,0),*corner(0,0)), "#a77738")
for y in range(45,291,47):
    for yy in (y,y+12):
        draw.ellipse((272,yy-1,277,yy+1),"#704828")
    draw.line((273,y,273,y+12),"#835227")
    draw.line((274,y,274,y+12),"#e1ba72")
    draw.line((275,y,275,y+12),"#ba9054")
# Split-tail grosgrain ribbon, anchored under the last leaf.
for x in range(428,446):
    for y in range(283,315+abs(437-x)):
        shade = 20*sin((x-428)*.41) + (y%2)*7 - 34*exp(-(y-283)/4)
        if x in (430,443): shade+=45
        book.putpixel((x,y),tint((149,57,39),shade))
def finish(surface, name):
    shadow = Image.new("RGBA",surface.size,(12,13,7,0))
    shadow.putalpha(surface.getchannel("A").filter(ImageFilter.GaussianBlur(5)).point(lambda a:a*.7))
    result = Image.new("RGBA",surface.size)
    result.alpha_composite(shadow,(0,5))
    result.alpha_composite(surface)
    result.save(out / name)
finish(book,"diary_spread.png")
# A single bound page for narrow, scrolling windows.
page = Image.new("RGBA",(286,H))
page.paste(book.crop((7,0,25,H)),(0,0))
page.paste(book.crop((275,0,543,H)),(18,0))
# Extend the paper between the ornaments. The 1190-unit portrait layout
# needs the lower rule below both sections without stretching the trim.
tall = Image.new("RGBA",(286,595))
tall.paste(page.crop((0,0,286,140)),(0,0))
for y in range(263):
    row = 74 + y % 141
    tall.paste(page.crop((0,row,286,row+1)),(0,140+y))
tall.paste(page.crop((0,140,286,H)),(0,403))
finish(tall,"diary_page.png")
