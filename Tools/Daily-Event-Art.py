"""Render HOTO's 3:1 daily event illustrations. Run python Tools/Daily-Event-Art.py.

Uses the prepared Coastal sprites and the same Pillow setup as the family art.
Each function name maps to ProceduralArt.Art("event_" + snake_case_name).
No type, borders or corners are baked into the art. The modal owns those.
"""
from functools import lru_cache
from math import cos, sin, pi, tau
from pathlib import Path
import random
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'Tools/.sprite-deps'))
from PIL import Image, ImageDraw, ImageFont

ART = ROOT / 'Assets/Hoto/Art/Resources/Coastal'
W, H = 360, 120
INK, WOOD, GOLD, IVORY = '343d34', '574133', 'f2bc58', 'fff2bc'
CEDAR = ('664933', 'a37349', 'cc995f', 'e6bf81')
OAK = ('574436', '86603f', 'ae8052', 'c99e65')
GREEN = ('33493c', '476452', '65846b', '97ac83')
STEEL = ('374245', '626f6c', '91a298', 'd2d9bd')
BRASS = ('694328', 'b97736', 'e5a84c', 'ffdb80')


@lru_cache(None)
def sprite(name):
    with Image.open(ART / (name + '.png')) as src:
        return src.convert('RGBA')


def mix(a, b, t):
    return tuple(round(x + (y-x)*t) for x, y in zip(bytes.fromhex(a), bytes.fromhex(b)))


def color(c):
    return '#' + c if isinstance(c, str) else c


class Panel:
    """Coordinates are whole artwork pixels, with the origin at the upper left."""
    def __init__(self, seed):
        self.im = Image.new('RGB', (W, H), '#' + INK)
        self.pen = ImageDraw.Draw(self.im, 'RGBA')
        self.r = random.Random(seed)

    def box(self, x, y, w, h, c):
        self.pen.rectangle((x, y, x+w-1, y+h-1), color(c))

    def oval(self, x, y, rx, ry, c, ring=0):
        self.pen.ellipse((x-rx, y-ry, x+rx, y+ry), None if ring else color(c),
                         color(c) if ring else None, width=ring or 1)

    def line(self, c, *points, w=1):
        self.pen.line(points, color(c), w, joint='curve')

    def poly(self, c, *points):
        self.pen.polygon(points, color(c))

    def art(self, name, x, y, w=None, h=None, crop=None, flip=False):
        img = sprite(name)
        if crop:
            img = img.crop(crop)
        if flip:
            img = img.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        if w:
            img = img.resize((w, h or round(w*img.height/img.width)), Image.Resampling.NEAREST)
        self.im.paste(img, (x, y), img)

    def sky(self, top, base, height):
        for y in range(height):
            self.box(0, y, W, 1, mix(top, base, y / height))

    def wash(self, c, opacity):
        self.box(0, 0, W, H, c+opacity)

    def light(self, x, y, radius, c='ffe69a', strength=100):
        # Soft pools of light behind hard-edged silhouettes.
        for i in range(16, 0, -1):
            size = radius*i//16
            self.oval(x, y, size, size, (*bytes.fromhex(c), strength//12))

    def stars(self, *points):
        for x, y, s in points:
            self.light(x, y, s*2, 'ffda75', 80)
            self.poly('ffde7e', (x-s,y), (x-1,y-1), (x,y-s-2), (x+1,y-1),
                      (x+s,y), (x+1,y+1), (x,y+s+2), (x-1,y+1))
            self.line('fffde5', (x-s+1,y), (x+s-1,y))
            self.line('fffde5', (x,y-s), (x,y+s))

    def plank(self, x, y, w, h, ramp=CEDAR):
        edge, dark, mid, hi = ramp
        self.box(x, y, w, h, edge)
        self.box(x+1, y+1, w-2, h-2, mid)
        self.box(x+1, y+1, w-2, 1, hi)
        self.box(x+1, y+h-2, w-2, 1, dark)
        vert = h > w
        self.box(x+1, y+1, 1, h-2, hi)
        self.box(x+w-2, y+1, 1, h-2, dark)
        for _ in range(w*h//26):
            a, b = self.r.randint(2,w-3), self.r.randint(2,h-3)
            n = self.r.randint(2,10)
            self.box(x+a, y+b, 1 if vert else min(w-a-1,n),
                     min(h-b-1,n) if vert else 1, self.r.choice((hi,dark)))

    def counter(self, y=82):
        for k in range(0,H-y,10):
            self.plank(-4,y+k,370,11)
        self.plank(-4,110,370,14,OAK)
        self.box(0,111,W,2,'e6bf81')
        for x in range(9,360,43):
            self.oval(x,117,1,1,WOOD)
            self.box(x,116,1,1,'dfc284')

    def shadow(self, x, y, rx, ry=4):
        self.oval(x,y,rx,ry,'30241e52')
        self.oval(x,y,rx*3//4,max(1,ry-2),'291f2049')

    def meadow(self, horizon=84, offset=850):
        self.sky('90b9bb','f4e7ba',horizon)
        self.art('landscape_clouds',0,-5,W,35,(offset,85,offset+860,190))
        self.art('world_landscape',0,horizon-74,W,76,(offset,0,offset+1000,336))
        self.art('ground',0,horizon,W,60,(offset,0,offset+660,160))

    def curve(self,c,a,b,d,w=1):
        pts = []
        for i in range(65):
            t = i/64
            pts.append(tuple(round(u*(1-t)**2 + 2*v*t*(1-t) + z*t*t)
                             for u,v,z in zip(a,b,d)))
        self.line(c,*pts,w=w)

    def arc(self,x,y,rx,ry,a,b,c,w=1):
        self.pen.arc((x-rx,y-ry,x+rx,y+ry),a,b,color(c),w)

    def resident(self, role, x, top, width, flip=False):
        # Filter only the densely shaded portrait atlas, at its final pixel size.
        img = sprite('npc_'+role+'_idle_00')
        img = img.crop(img.getbbox())
        img = img.resize((width, round(width*img.height/img.width)),Image.Resampling.LANCZOS)
        if flip:
            img = img.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        self.im.paste(img,(x,top),img)

    def forest(self, path=False):
        self.meadow(77,1170)
        for i,x in enumerate([-20,35,70,114,222,263,312]):
            w = [80,58,66,47,53,56,77][i]
            self.art('tree'+str(i%2),x,78-round(1.34*w),w)
        self.wash('dfe6aa','54')
        for x,y,w in [(-55,-115,154),(39,-72,110),(208,-38,89),(252,-128,159)]:
            self.art('tree0',x,y,w)
        if path:
            self.poly('baa573',(173,74),(186,74),(231,94),(278,120),(131,120),
                      (158,98),(200,94))
            for _ in range(85):
                x,y=self.r.randint(130,277),self.r.randint(74,119)
                if self.im.getpixel((x,y)) == (186,165,115):
                    self.box(x,y,self.r.randint(1,6),1,self.r.choice(['d2bd88','a18c61']))
        for x in [-24,9,58,237,287,319]:
            self.art('fern',x,self.r.randint(70,79),57)
        for x in [-32,45,244,311]:
            self.art('wild_daisies',x,self.r.randint(84,96),55)
        for x,s in [(35,12),(114,28),(154,7),(250,35)]:
            self.poly('fff6be21',(x,0),(x+s,0),(x+s-94,120),(x-120,120))

    def leaf(self,x,y,dx,dy,palette=('435831','85a548','c6d371')):
        a,b = -dy*.27,dx*.27
        self.poly(palette[0],(x,y),(x+dx*.5+a,y+dy*.5+b),(x+dx,y+dy),
                  (x+dx*.45-a,y+dy*.45-b))
        self.poly(palette[1],(x,y),(x+dx*.5-a,y+dy*.5-b),(x+dx,y+dy))
        self.line(palette[2],(x+dx*.2,y+dy*.2),(x+dx*.85,y+dy*.85))

    def wind(self, x,y,span,height):
        self.curve('f9ffea9b',(x-span,y+height),(x-span//3,y-6),(x,y))
        self.curve('f9ffea6a',(x-span+20,y+height+3),(x-span//3,y-1),(x-6,y+3))
        self.curve('f9ffeabc',(x,y),(x+23,y+3),(x+16,y-12),2)
        self.curve('f9ffeabc',(x+16,y-12),(x+4,y-20),(x+5,y-9),2)
        self.curve('f9ffeabc',(x+5,y-9),(x+9,y-4),(x+11,y-9))

    def bunting(self, x,y,span,dip,n):
        for offset,c in [(1,'463729'),(0,'cba568')]:
            self.curve(c,(x,y+offset),(x+span//2,y+dip*2+offset),(x+span,y+offset))
        for i in range(n):
            t = (i+.5)/n
            u,v = round(x+t*span), round(y+4*dip*t*(1-t))
            tilt = round(4*dip*(1-2*t)/span*7)
            edge,main,hi = [('863e30','d46b4b','f0ab71'),('326052','589586','a6c394'),
                            ('ab6b36','e3ac51','ffda80'),('735047','bb6b5d','eca283')][i%4]
            self.poly(edge,(u-8,v-tilt),(u+8,v+tilt),(u-tilt*2,v+19))
            self.poly(main,(u-6,v-tilt),(u+6,v+tilt),(u-tilt*2,v+16))
            self.line(hi,(u-5,v-tilt+2),(u+5,v+tilt+2))
            self.poly(hi,(u-tilt,v+5),(u-tilt+2,v+7),(u-tilt,v+10),(u-tilt-2,v+7))


    def coin(self, x, y, r=14):
        for offset, c in [(0,WOOD),(1,'ac6832'),(3,'ffda78'),(4,'e6a443'),
                          (6,'ac6936'),(7,'efaf50')]:
            a = r-round(offset*r/16)
            self.oval(x,y,a,a,c)
        self.pen.arc((x-r+2,y-r+2,x+r-2,y+r-2),184,297,'#fff1a4',2)
        for a,c in [(r//2,WOOD),(r//2-1,'ffe292'),(r//2-3,'fff3bd')]:
            self.poly(c,(x-a,y),(x,y-a),(x+a,y),(x,y+a))

    def coins(self,x,y,count,r=13):
        self.shadow(x+2,y,r+4,3)
        for i in range(count):
            cx,cy = x+(0,0,-1,0,1)[i%5],y-5-i*5
            self.oval(cx,cy,r,5,'6c4024')
            self.oval(cx,cy,r-1,4,'aa5c29')
            for k,c,w in [(-r+2,'de8d31',3),(-r+5,'ffcd68',2),(-r+8,'f4ab40',2),
                          (r-6,'d48b39',2),(r-3,'efb859',1)]:
                self.box(cx+k,cy-1,w,4 if abs(k)>r-4 else 5,c)
            self.oval(cx,cy-2,r,4,'854423')
            self.oval(cx,cy-2,r-1,3,'ffdb76')
            self.oval(cx,cy-2,r-4,2,'d88b37')
            self.box(cx-3,cy-3,7,2,'fff4a4')


def sea(p,horizon,storm=False):
    p.sky('425474' if storm else '71b9c6','c2cfcb' if storm else 'fff1c7',horizon)
    p.art('coast_landscape',0,horizon-22,360,22,(0,105,585,164))
    for y in range(horizon,120):
        a,b = ('6d91a0','253e57') if storm else ('76b5b0','275968')
        p.box(0,y,W,1,mix(a,b,(y-horizon)/(120-horizon)))
    for _ in range(230):
        x,y = p.r.randrange(W),p.r.randrange(horizon,120)
        p.box(x,y,p.r.randrange(2,16),1,p.r.choice(['e7f4db74','19496154','a1d4c05e']))
    if storm:
        for base,shade in [(23,'5a7189'),(13,'435770'),(1,'354862')]:
            for x in range(-20,410,30):
                p.oval(x,base-12+p.r.randint(-6,6),p.r.randint(37,57),p.r.randint(9,21),shade)
        p.box(0,30,W,horizon-30,'2847674b')
    else:
        p.art('landscape_clouds',0,2,360,31,(1150,88,2060,186))
        p.light(266,31,72,'ffefbf',102)
        p.art('sky_sun',237,1,58)
        for y in range(horizon+1,120,2):
            p.box(p.r.randint(234,260),y,p.r.randint(9,49),1,'fff1baad')
        for x,y,r in [(305,17,6),(323,25,4),(62,21,5)]:
            for d in [-1,1]:
                p.curve('476472',(x,y),(x+3*d,y-5),(x+r*d,y-2))


def splash(p,x,y,s):
    for r in (s,s*2//3):
        p.arc(x,y,r,r//6,0,157,'ceefe3')
        p.arc(x,y,r,r//6,176,334,'8cd0c6')
    for d in [-1,1]:
        for k,j in [(.9,.4),(.45,.62),(.23,.35)]:
            a,b = x+round(s*k*d), y-round(s*j)
            p.curve('94d3cd',(x+3*d,y),(a,y-4),(a,b),2)
            p.curve('effbe3',(x+2*d,y-2),(a-d,y-6),(a,b))
            p.oval(a+d,b-4,1,2,'e8fff4')
        for i in range(s//2):
            u = x+d*p.r.randrange(s*2//3)
            p.oval(u,y-p.r.randrange(4),p.r.randint(1,3),1,p.r.choice(['f5ffef','84c6be','c5e8da']))
    p.oval(x,y,s//3,1,'f9ffe2')


def downpour(p):
    sea(p,52,True)
    p.art('rowboat',262,41,82)
    p.art('shore_rocks',298,83,112)
    p.wash('102e4c','4a')
    p.light(231,25,42,'ccdfff',136)
    p.poly('e3f7ff',(238,2),(219,25),(227,23),(210,51),(235,18),(224,20),(244,2))
    p.line('c8dae6',(229,14),(211,19),(204,29),(194,33))
    for _ in range(31):
        x,y = p.r.randrange(W),p.r.randrange(58,120)
        p.arc(x,y,p.r.randint(4,13),p.r.randint(1,3),24,235,'b4dfed8a')
        p.box(x,y-3,1,2,'c7e7eeaa')
    for y in [90,100,110]:
        p.plank(-10,y,99-(y-90)//2,11,OAK)
    for x,y in [(67,75),(7,55)]:
        p.plank(x-9,y,19,76,OAK)
        p.oval(x,y,9,4,WOOD)
        p.oval(x,y,8,3,'bc8d61')
        p.oval(x,y,4,2,'875939',1)
        for off in [9,12,15]:
            p.line(WOOD,(x-10,y+off),(x+10,y+off+2),w=4)
            p.line('c4af80',(x-10,y+off),(x+10,y+off+2),w=2)
    p.curve('624731',(7,66),(38,102),(67,87),4)
    p.curve('cebe8e',(7,65),(38,101),(67,86),2)
    p.wash('092637','16')
    # Tapered bamboo bowed under the pull of the float.
    def rod(t,side):
        return (round(23+165*t+side*(1-t)),round(126-227*t+143*t*t+side*(.48+.5*t)))
    for width,c in [(4.4,'192937'),(2.8,'ac7446')]:
        side = [width*(1-.74*i/100) for i in range(101)]
        p.poly(c,*[rod(i/100,-side[i]) for i in range(101)],
               *[rod(i/100,side[i]) for i in range(100,-1,-1)])
    p.line('f0c27a',*[rod(i/100,-1.65*(1-i/100)) for i in range(101)])
    for i in (14,31,52,71,88,99):
        x,y = rod(i/100,0)
        p.oval(x,y,3 if i<70 else 2,3 if i<70 else 2,'1b303a')
        p.box(x-1,y-2,2,2,'e9c387')
    p.line('ede5c6',(188,42),(179,83))
    splash(p,178,92,18)
    p.oval(178,84,6,9,'24383f')
    p.oval(178,84,5,8,'fff2d3')
    p.oval(178,80,5,5,'dc4931')
    p.box(176,77,2,4,'ffb786')
    p.box(175,85,7,1,'c9b298')
    for _ in range(188):
        x,y = p.r.randrange(W+10),p.r.randrange(-10,H)
        if 169<x<193 and 70<y<94:
            continue
        s = p.r.randint(5,14)
        p.line(p.r.choice(['bedfed80','a3c3dc5a','def5fba0']),(x,y),(x-s//3,y+s))


def fish(p,x,y,scale,angle):
    def pts(*points):
        return [(round(x+scale*(a*cos(angle)+b*sin(angle))),
                 round(y+scale*(b*cos(angle)-a*sin(angle)))) for a,b in points]
    for c,shape in [
        ('284a45',[(-22,1),(-40,-8),(-36,3),(-41,14),(-22,7)]),
        ('71a897',[(-23,4),(-38,-5),(-33,3),(-38,11)]),
        ('33574e',[(-13,-7),(-13,-19),(-3,-16),(6,-9)]),
        ('86afa1',[(-11,-9),(-11,-16),(-1,-12),(4,-8)]),
        ('29483f',[(-26,1),(-14,-8),(-3,-12),(11,-11),(22,-6),(30,1),(23,8),
                   (10,13),(-5,13),(-21,7),(-26,7)]),
        ('609488',[(-25,3),(-12,-6),(-3,-10),(11,-9),(21,-5),(28,1),(18,7),(-5,10),(-25,6)]),
        ('a7ccb0',[(-23,4),(-6,-2),(10,-4),(25,1),(13,10),(-7,10)]),
        ('fff0c2',[(-16,7),(2,6),(12,3),(27,2),(20,8),(9,11),(-4,11)]),
        ('477263',[(3,3),(-11,6),(-9,14),(-2,10)]),
        ('d5ac69',[(0,5),(-9,7),(-8,11)])]:
        p.poly(c,*pts(*shape))
    p.line('3d645a',*pts((11,-6),(8,-1),(9,5),(13,8)))
    p.line('fff6c6',*pts((-14,-4),(-3,-8),(8,-8)))
    for a,b in [(-14,2),(-10,-2),(-4,-4),(-3,2),(3,-2)]:
        p.line('daebc3',*pts((a,b),(a+1,b+1),(a+3,b)))
    for r,c in [(4,'fbe497'),(3,'263f3d')]:
        p.oval(*pts((18,-2))[0],round(r*scale),round(r*scale),c)
    p.box(*pts((17,-3))[0],2,2,'fff9db')


def fish_run(p):
    sea(p,58)
    p.art('rowboat',-14,44,94)
    p.art('shore_rocks',307,72,95)
    for x,y,s,a in [(211,56,.85,.18),(128,44,1.17,.51)]:
        splash(p,x-int(35*s),y+int(48*s),int(29*s))
        fish(p,x,y,s,a)
        for j in range(5):
            u = round(x-31*s)-j*3
            v = round(y+27*s)+j*j//2
            p.oval(u,v,1,1,'e8ffeb')
    for x,y in [(229,92),(299,80),(30,110),(188,112)]:
        p.arc(x,y,21,4,6,165,'8ad3c5')
        p.arc(x+7,y+2,20,4,9,120,'b2e4cc')
    p.stars((151,17,3),(228,34,2),(265,73,3),(225,99,2),(78,58,2))


def fruit(p,x,y,kind,r=8):
    edge,base,lit,shine = [
        ('793c2c','ac4735','dc7044','ffb678'),('576138','869643','b0be62','f1e291'),
        ('94542b','d48633','f6b34b','ffdf80')][kind]
    p.oval(x,y,r,r,edge)
    p.oval(x,y,r-1,r-1,base)
    p.oval(x-1,y-2,r-2,r-3,lit)
    p.box(x-r//2,y-r//2,3,2,shine)
    p.line(WOOD,(x,y-r+2),(x+1,y-r-3),w=2)
    p.poly('516739',(x+1,y-r),(x+5,y-r-5),(x+9,y-r-4),(x+6,y-r-1))
    p.line('889a45',(x+2,y-r-1),(x+6,y-r-4))


def produce(p,x,y,kind):
    p.shadow(x+45,y+1,49)
    p.plank(x+4,y-35,85,31,OAK)
    for j in range(1,-1,-1):
        for i in range(5-j):
            fruit(p,x+11+17*i+9*j+p.r.randint(-2,2),y-29-11*j+p.r.randint(-2,2),kind,9)
    for j in range(3):
        p.plank(x+2,y-26+j*9,89,9)
    for dx in [1,79]:
        p.plank(x+dx,y-28,12,30,OAK)
        for dy in [-24,-5]:
            p.oval(x+dx+5,y+dy,1,1,WOOD)
            p.box(x+dx+5,y+dy-1,1,1,'efd8a1')
    p.plank(x-1,y-31,95,6)


def awning(p, bottom):
    for i in range(-1,12):
        x = 20+32*i
        dark,mid,hi = ('864333','b96143','df9664') if i%2 else ('a97947','dfb67b','f8daa5')
        p.oval(x,bottom-12,16,12,WOOD)
        p.oval(x,bottom-13,15,12,dark)
        p.oval(x,bottom-15,15,11,mid)
        p.box(x-15,-6,31,bottom-3,mid)
        p.arc(x,bottom-13,13,9,15,166,hi)
        p.box(x+10,-4,3,bottom-5,dark)
        p.box(x-15,bottom-12,31,2,hi)
        for k in range(-12,15,4):
            p.box(x+k,bottom-9,2,1,dark)
        for _ in range(21):
            p.box(x+p.r.randint(-13,13),p.r.randint(-3,bottom-13),1,3,p.r.choice([hi,dark])+'88')


def price_shock(p):
    p.meadow()
    p.art('tree0',-35,-90,135)
    p.art('town_market_back',20,-180,341,348)
    p.wash('514326','4c')
    p.resident('merchant',79,7,74)
    awning(p,15)
    p.counter(82)
    produce(p,-17,103,0)
    # A grocer's chalkboard with a double price mark and brass corner pins.
    p.shadow(224,100,65,5)
    p.plank(166,20,118,78,OAK)
    p.box(172,26,106,66,'352f25')
    p.box(174,28,102,62,'304b43')
    for y in [31,86]:
        p.box(180,y,90,1,'9eb194')
    for x in [169,280]:
        for y in [23,94]:
            p.oval(x,y,1,1,'f0cf8b')
    for x in [179,271]:
        p.box(x,34,1,50,'9eb194')
    p.coin(203,59,18)
    p.line('fff1c5',(226,54),(236,64),w=3)
    p.line('fff1c5',(226,64),(236,54),w=3)
    p.line('ffab78',(244,51),(248,46),(258,46),(262,50),(262,56),
           (244,73),(264,73),w=5)
    p.box(248,89,17,2,'ebe5b4')
    p.art('fishbasket',279,33,92)
    p.coins(141,95,3,11)
    p.coins(159,101,2,10)
    fruit(p,82,96,1,10)
    fruit(p,101,100,0,8)


def hamper(p,x,y):
    p.shadow(x,y,56,5)
    # Leave the crown clear above the apples. Bind the loop around the cane.
    for w,c in [(9,WOOD),(7,'b6783f'),(3,'e3ad67'),(1,'ffe3a5')]:
        p.arc(x,y-29,54,61,180,360,c,w)
    for j in range(2,-1,-1):
        for i in range(6-j):
            fruit(p,x-46+18*i+9*j,y-38-10*j+p.r.randint(-2,2),(i+j*2)%3,11)
    p.poly('5a402e',(x-61,y-39),(x+61,y-39),(x+50,y),(x-50,y))
    for j in range(6):
        r = 56-j
        v = y-30+j*5
        p.box(x-r,v,2*r,4,'a96838')
        for i in range(-r+1,r-6,8):
            hi,lo = ('efbf76','ce8b48') if (i//8+j//2)%2 else ('ce934d','a76539')
            p.box(x+i,v,7,4,lo)
            p.box(x+i,v,7,1,hi)
    for dy,r in [(-38,61),(-33,59),(-2,50)]:
        p.box(x-r,y+dy-2,2*r+1,5,'67432d')
        p.box(x-r+1,y+dy-1,2*r-1,3,'d69750')
        p.box(x-r+1,y+dy-1,2*r-1,1,'ffda87')
    return x+39,y-68


def clearance_day(p):
    p.meadow(85,1200)
    # Two rows of trees flank the open view to the hills.
    for name,x,w in [('tree0',12,69),('tree1',92,64),('tree0',199,61),('tree1',259,72)]:
        p.art(name,x,86-round(w*1.34),w)
    p.wash('ede3bc','41')
    p.art('tree1',-50,-84,133)
    p.art('tree0',279,-73,124)
    p.art('garden_fence_left',149,34,145)
    p.wash('ffde98','26')
    p.plank(282,-7,20,100,OAK)
    p.counter(79)
    u,v=hamper(p,114,98)
    fruit(p,39,98,0,10)
    fruit(p,56,102,2,7)
    # A double turn around the right side of the handle, then through the eyelet.
    for dx,dy in [(-2,-3),(0,0),(2,3)]:
        a,b=(u+dx-5,v+dy+3),(u+dx+5,v+dy-3)
        p.line('5b3e2a',a,b,w=4)
        p.line('ffdda0',a,b,w=2)
    p.curve('563b2d',(u+4,v),(178,29),(199,43),3)
    p.curve('e5b475',(u+4,v),(178,28),(199,42))


    def pt(a,b):
        return (204+round(.98*a-.2*b),40+round(.2*a+.98*b))
    def path(c,w,*points):
        p.line(c,*[pt(*v) for v in points],w=w)
    for k,c in [(-2,WOOD),(0,'ffdfa0'),(3,'336050'),(6,'acbc7a'),(7,'497857')]:
        p.poly(c,*[pt(a,b) for a,b in [(-22+k,0),(-4, -19+k),(75-k,-19+k),
                                         (75-k,42-k),(-22+k,42-k)]])
    p.oval(*pt(-8,6),6,6,'e0ac58')
    p.oval(*pt(-8,6),4,4,'503f2c')
    p.curve('563b2d',(u+4,v),(173,42),pt(-8,6),3)
    p.curve('ffdb93',(u+4,v-1),(173,41),pt(-8,6))
    p.oval(u+4,v,4,4,'5c3822')
    p.oval(u+4,v,3,3,'cd9654')
    p.line('ffdb93',(u+2,v-2),(u+5,v+1),w=2)
    path(IVORY,4,(17,-2),(4,-2),(4,10),(14,10),(17,13),(17,21),(14,24),(3,24))
    path(IVORY,4,(26,-2),(35,-2),(38,1),(38,21),(35,24),(26,24),(23,21),(23,1),(26,-2))
    path(IVORY,3,(60,1),(45,22))
    for a,b in [(47,4),(59,19)]:
        p.oval(*pt(a,b),4,4,IVORY,2)
    fruit(p,303,96,1,12)
    fruit(p,324,101,0,8)
    p.stars((174,18,3),(281,52,4),(262,99,2))


def market_glut(p):
    p.meadow(69)
    p.art('garden_fence_right',111,23,140)
    p.art('tree1',234,-117,145)
    p.wash('ffe9b2','32')
    for x in [29,313]:
        p.plank(x,-3,17,101,OAK)
    awning(p,23)
    p.counter(90)
    p.art('barrel',-16,23,66)
    p.art('barrel',311,19,72)
    produce(p,36,90,1)
    produce(p,223,90,0)
    produce(p,129,79,2)
    p.art('fishbasket',185,46,90)
    p.art('fishbasket',265,51,101)
    p.art('town_market_front',-6,48,86,69,(0,40,46,84))
    # Center the placard in the clear stretch of counter between the baskets.
    p.shadow(136,106,26,3)
    p.plank(131,64,10,42,OAK)
    p.plank(116,102,41,6,OAK)
    p.plank(100,51,73,46,OAK)
    p.box(104,55,65,38,'fae4ac')
    p.coin(121,74,13)
    p.poly('48714e',(145,59),(155,59),(155,74),(163,74),(150,87),(137,74),(145,74))


def cart_wheel(p,x,y,far=False):
    rim = ('3a332c','654732','937249','463324') if far else ('363430','9d653b','edb573','5a3928')
    for a in range(0,180,45):
        dx,dy = round(14*cos(a*pi/180)),round(18*sin(a*pi/180))
        for w,c in [(4,rim[0]),(2,rim[1]),(1,rim[2])]:
            p.line(c,(x-dx,y-dy),(x+dx,y+dy),w=w)
    for dx in [3,2,1]:
        p.oval(x+dx,y-dx//2,18,22,rim[0],4)
    for inset,c in enumerate([rim[0],rim[1],rim[2],rim[1],rim[3]]):
        p.oval(x,y,18-inset,22-inset,c,1)
    p.arc(x,y,17,21,192,288,rim[2])
    for r,c in [(6,rim[0]),(5,rim[2]),(3,rim[1]),(2,INK)]:
        p.oval(x,y,r,r,c)
    p.box(x-1,y-1,2,1,'c9c7a5')


def timber_rush(p):
    p.meadow(78)
    p.art('tree1',-42,-110,140)
    p.art('garden_fence_left',-3,47,96)
    p.wash('fff6bd','30')
    # A single cast shadow extends to all four wheel contacts.
    p.oval(143,101,108,15,'34282068')
    # The long rails slope towards us. The transverse ones recede to the right.
    for x,y in [(132,69),(211,76)]:
        cart_wheel(p,x,y,True)
    for x,y in [(167,82),(223,68)]:
        for dy,c,w in [(0,WOOD,8),(-1,'b87b45',5),(-3,'edc483',1)]:
            p.line(c,(x,y+dy),(x+78,y+dy+6),w=w)
    p.poly('4b3429',(39,66),(104,49),(240,60),(240,70),(175,87),(39,76))
    p.poly('d7a067',(39,66),(104,49),(240,60),(175,77))
    p.poly('9b663e',(175,78),(239,61),(239,69),(175,86))
    p.line('edc07a',(175,78),(239,61),w=2)
    p.line('976136',(40,71),(174,82),w=7)
    p.line('edc07a',(40,68),(174,79),w=2)
    p.line('614430',(46,73),(169,83))
    # Each row nests in the hollows below it. Keep the end grain on the near plane.
    ends = [(224,55),(204,60),(184,65),(214,39),(194,44),(204,23)]
    for x,y in ends:
        x0,y0=x-128,y-7
        p.oval(x0,y0,9,11,'473327')
        for v in range(-11,12):
            c = ('423125' if abs(v)==11 else 'd39a56' if v<-8 else 'a36839' if v<-4
                 else '86522f' if v<4 else '6a412b' if v<8 else '513421')
            for u in range(-8,1):
                if u*u+v*v*.6<74:
                    p.box(x0+u,y0+v,1,1,c)
            p.line(c,(x0,y0+v),(x,y+v))
        for _ in range(29):
            u,v=p.r.randrange(2,109),p.r.randint(-8,7)
            a,b=x0+u,y0+v+round(u*7/128)
            p.line(p.r.choice(['543324','b57d48','714222']),(a,b),(a+8,b),(a+16,b+1))
        p.oval(x-55,y-7,6,3,'603822')
        p.oval(x-55,y-7,4,2,'ad7245')
        p.oval(x-55,y-7,2,1,'69412b')
    for x,y in ends:
        for r,c in [(10,'442d22'),(9,'865336'),(8,'f1c383')]:
            p.oval(x,y,r,r+1,c)
        for r in [6,3,1]:
            p.oval(x-1,y,r,r+1,'af7146',1)
        p.line('72432b',(x+6,y-6),(x+3,y-2))
        p.arc(x,y,8,9,142,264,'ffdb98')
    for x,y in [(89,7),(151,10)]:
        for offset in (0,4):
            u=x+offset
            path=[(u,y),(u-9,y+20),(u-19,y+40),(u-22,y+63)]
            p.line('432e21',*path,w=5)
            p.line('d4a366',*path,w=3)
            for (a,b),(c,d) in zip(path,path[1:]):
                for k in range(5):
                    j=round(a+(c-a)*k/5)
                    t=round(b+(d-b)*k/5)
                    p.line('875733',(j-1,t),(j+1,t+1))
    for x,y in [(48,46),(164,56)]:
        p.plank(x,y,8,30,OAK)
        p.oval(x+4,y+24,2,2,'4e4435')
    cart_wheel(p,77,86)
    cart_wheel(p,153,93)
    p.art('fern',-6,79,76)
    p.art('wild_daisies',301,76,77)


def shutter(p,x,y,w,h):
    for k in range(0,h,8):
        p.plank(x,y+k,w,9,OAK)
    for dx in [3,w-10]:
        p.plank(x+dx,y,8,h)
        for dy in range(4,h,9):
            p.box(x+dx+3,y+dy,2,2,WOOD)


def closed(p,x,y):
    p.line(WOOD,(x-21,y),(x,y-14),(x+21,y),w=2)
    p.oval(x,y-14,1,1,INK)
    p.plank(x-27,y-2,55,23)
    p.box(x-24,y+1,49,17,'884934')
    p.box(x-23,y+2,47,15,'b75c3e')
    p.line(IVORY,(x-13,y+9),(x+13,y+9),w=4)


def market_sign(p,cx,y):
    # The stall's in-world caption is live text. Draw it on the same plaque here.
    letters = {
        'M': (17,27,21,17,17,17,17), 'A': (14,17,17,31,17,17,17),
        'R': (30,17,17,30,20,18,17), 'K': (17,18,20,24,20,18,17),
        'E': (31,16,16,30,16,16,31), 'T': (31,4,4,4,4,4,4)
    }
    p.box(cx-23,y,47,13,'573924')
    p.box(cx-22,y+1,45,11,'c59154')
    p.box(cx-21,y+2,43,9,'ffe4ac')
    for i,letter in enumerate('MARKET'):
        for row,bits in enumerate(letters[letter]):
            for col in range(5):
                if bits & (16 >> col):
                    p.box(cx-17+i*6+col,y+row+3,1,1,'513929')


def national_holiday(p):
    p.meadow(78)
    # Keep the planted verge uninterrupted down to the edge of the cobbles.
    p.art('ground',0,78,360,42,(425,0,1030,100))
    p.art('village_cobbles',-10,103,391,18,(0,50,1240,130))
    p.art('tree0',-35,-46,99)
    p.art('tree1',295,-49,101)
    p.shadow(104,93,61,4)
    p.shadow(256,92,60,3)
    p.art('town_market_back',44,-16,118)
    shutter(p,60,41,86,49)
    p.art('town_market_roof',44,-16,118)
    market_sign(p,103,31)
    p.art('town_bank',196,-8,122,104)
    p.art('town_bank_door',238,40,38,54)
    closed(p,103,61)
    closed(p,257,59)
    for x in [31,151,298]:
        p.shadow(x+13,93,11,2)
        p.art('pot',x,69,26)
    p.bunting(-15,-17,195,24,8)
    p.bunting(180,-17,195,23,8)
    for x in [-15,5,316]:
        p.art('wild_daisies',x,76,43)
    for x,y in [(25,59),(184,50),(173,30),(332,86),(201,60),(163,73),(316,43),
                (67,101),(117,109),(186,105),(237,106),(307,114)]:
        p.line(p.r.choice(['b6553d','f4c559','558f77','fff1b3']),(x,y),(x+2,y+2),w=2)


def overnight_hurricane(p):
    p.meadow(92,1540)
    p.art('tree1',-21,-68,118)
    p.art('tree0',265,-70,123)
    p.art('house0',84,-25,207)
    p.art('garden_fence_left',-33,55,152)
    p.art('garden_fence_right',266,61,126)
    p.wash('172e4c','8f')
    p.wash('253653','2e')
    p.light(187,71,73,'ffc879',76)
    for x in [181,189]:
        for y in [70,77]:
            p.box(x,y,6,5,'ffcf78')
            p.box(x,y,1,5,'fff0a3')
    p.light(188,76,24,'ffb454',130)
    p.wind(81,64,107,19)
    p.wind(298,47,98,-14)
    p.wind(339,100,112,7)
    p.wind(158,24,89,-10)
    # Splintered boards from the house, at different depths in the gusts.
    for x,y,angle,length,half in [(32,31,-.43,34,5),(106,43,pi+.27,25,4),
                                  (264,15,-.3,30,4),(288,73,pi+.43,39,5)]:
        def at(i,j):
            return round(x+i*cos(angle)-j*sin(angle)),round(y+i*sin(angle)+j*cos(angle))
        n=length//2
        p.poly('352c29',at(-n,-half),at(n,-half),at(n-3,-1),at(n+2,1),
               at(n-2,half),at(-n,half))
        p.poly('a4673d',at(1-n,1-half),at(n-2,1-half),at(n-5,0),at(n,1),
               at(n-3,half-2),at(1-n,half-2))
        p.line('edb96f',at(1-n,1-half),at(n-2,1-half))
        p.line('75452d',at(2-n,half-2),at(4,half-2),at(n-2,half-1))
        p.line('da9450',at(6-n,-1),at(2,-1),at(5,0),at(n-4,0))
        p.line('ffce82',at(n-6,-1),at(n-2,1-half))
        p.oval(*at(4-n,0),1,1,'432e24')
        if length>35:
            p.oval(*at(1,0),4,2,'6d3e26')
            p.oval(*at(1,0),2,1,'ba8345')
    palettes=[('313723','687735','9bae44','dce586'),
              ('413321','9b5a2b','d48d39','ffcf6a'),
              ('223d32','457249','79a055','c5d883')]
    for x,y,a,n,k in [(10,62,-.36,17,0),(51,45,.39,15,2),(61,92,-.44,23,1),
                      (97,74,.6,13,2),(75,14,-.48,14,1),(132,23,-.43,18,0),
                      (215,105,.22,19,0),(240,44,-.8,13,2),(264,88,.24,12,1),
                      (300,15,.55,16,0),(326,62,-.55,21,2),(311,97,-.31,16,0)]:
        p.curve('dfefe85c',(x-23,y+5),(x-14,y+1),(x-3,y))
        p.line('b0a769',(x-3,y+1),(x+3,y))
        leaf_blade(p,x,y,a,n,palettes[k])
    p.art('fern',-37,66,112)
    p.art('fern',293,72,102)
    p.wash('192e45','17')


def chain(p,x,y,end_x,end_y):
    n = round((end_x-x)/10)
    for i in range(n+1):
        cx = round(x+(end_x-x)*i/n)
        cy = round(y+(end_y-y)*i/n+sin(i*pi/n)*9)
        r = 4 if i%2 else 2
        p.oval(cx,cy,7,r,'283337',3)
        p.oval(cx,cy,6,r-1,'84908a',1)
        p.line('d2d8bd',(cx-4,cy-r+1),(cx,cy-r+1))


def padlock(p,x,y):
    for r,c in [(17,'253835'),(15,'8b9c9d'),(13,'c5d4c9'),(11,'606d70')]:
        p.pen.arc((x-r,y-r,x+r,y+r),180,360,'#'+c,2)
        for d in [-1,1]:
            p.line(c,(x+r*d,y),(x+r*d,y+10),w=2)
    ramp = BRASS
    p.plank(x-23,y+6,47,36,ramp)
    p.box(x-19,y+10,39,27,ramp[1])
    p.box(x-18,y+11,37,25,ramp[2])
    p.poly(ramp[3],(x-17,y+11),(x-6,y+11),(x-18,y+28))
    for dx in [-15,15]:
        for dy in [14,33]:
            p.oval(x+dx,y+dy,1,1,ramp[0])
    p.oval(x,y+21,6,6,'2a3a39')
    p.poly('2a3a39',(x,y+17),(x-4,y+32),(x+4,y+32))


def ice_drip(p,x,y,width,length):
    # The base is seated inside the snow lip, the tip hangs under gravity.
    p.poly('487d98',(x-width,y),(x+width,y),(x+1,y+length))
    p.poly('84cadd',(x-width+1,y),(x+width-1,y),(x,y+length-1))
    p.line('d7ffff',(x-width+1,y),(x,y+length-3))
    if width>3:
        p.line('aff1fa',(x,y+1),(x-1,y+length//2))


def snow_lip(p,points,drips):
    for x,y,w,h in drips:
        ice_drip(p,x,y,w,h)
    # A blue shadow below a broken, two-tone ridge, traced along the metal.
    for (a,b),(c,d) in zip(points,points[1:]):
        for x in range(a,c):
            y = round(b+(d-b)*(x-a)/(c-a))
            h = p.r.choice([2,3,3,4])
            p.box(x,y,h//2,3,'659bb9')
            p.box(x,y-h,1,h+1,'a2dfeb')
            p.box(x,y-h,1,2,'e7ffff')


def bank_freeze(p):
    # Close view of the vault's brass handwheel. Only the wheel is locked in ice.
    p.art('bank_room',-85,-45,530,309)
    p.wash('18395f','82')
    for x in [81,254]:
        p.plank(x,-5,24,135,STEEL)
        for y in [12,52,97]:
            p.plank(x-4,y,32,16,STEEL)
            p.oval(x+12,y+8,4,4,'203843')
            p.oval(x+12,y+8,3,3,'8ca4a5')
            p.box(x+11,y+6,2,1,'dcf2e9')
    for r,c in [(83,'20343b'),(80,'abc0ba'),(77,'566c70'),(67,'293e45'),
                (64,'8b9c91'),(61,'304e55'),(58,'40605f')]:
        p.oval(180,60,r,r,c)
    for i in range(20):
        a = tau*i/20
        x,y=round(180+72*cos(a)),round(60+72*sin(a))
        p.oval(x,y,3,3,'304047')
        p.oval(x-1,y-1,2,2,'8ea29d')
        p.box(x-2,y-2,2,1,'d0e0d4')
    for i in range(6):
        a = tau*i/6
        x,y=round(180+38*cos(a)),round(60+38*sin(a))
        p.line('25393d',(180,60),(x,y),w=10)
        p.line('bf873e',(180,60),(x,y),w=6)
        p.line('ffe2a4',(180,58),(x,y-2),w=2)
    for r,c in [(44,'23383e'),(42,'825536'),(40,'e4af5f'),(38,'ffda86'),
                (36,'bd8142'),(34,'24383d')]:
        p.oval(180,60,r,r,c,2)
    p.coin(180,60,16)
    p.wash('316898','32')
    # Frost rims the curved wheel and spokes. Only the lips of the hinges and
    # upper cornice have long, heavy pendants.
    for r,start,end in [(60,109,174),(60,197,252),(61,277,356),(44,8,84),(43,115,164)]:
        p.arc(180,60,r,r,start,end,'6cb2c9',3)
        p.arc(180,60,r,r,start+3,end-4,'e1ffff')
    rim = [(x,round(60-(43**2-(x-180)**2)**.5)) for x in range(140,220)]
    snow_lip(p,rim,[(149,31,3,11),(158,24,2,7),(165,20,4,14),(171,18,2,6),
                    (192,19,3,10),(204,25,4,14),(211,30,2,7)])
    snow_lip(p,[(80,12),(91,11),(97,12),(109,12)],[(84,12,3,14),(95,12,4,21),(102,12,2,8)])
    snow_lip(p,[(252,52),(261,51),(280,52)],[(256,52,2,10),(266,51,4,18),(274,52,3,7)])
    snow_lip(p,[(0,5),(19,2),(45,3),(58,0)],[(7,4,4,21),(15,3,3,11),(28,3,6,25),(38,3,3,9),(48,2,2,13)])
    snow_lip(p,[(300,0),(327,3),(347,4),(360,3)],[(316,2,3,8),(330,3,4,18),(344,4,6,27),(355,3,3,13)])
    # Crystals branch out from the rim and the bolt heads, without floating shards.
    for x,y,dx,dy in [(142,69,22,12),(224,60,17,26),(145,87,-23,18),(223,35,18,-20),
                      (92,65,-8,27),(198,98,18,23),(267,97,13,-23)]:
        p.line('a9dfef',(x,y),(x+dx,y+dy))
        for t in [.22,.46,.67]:
            u,v=round(x+t*dx),round(y+t*dy)
            for sign in [-1,1]:
                p.line('b9eaf6',(u,v),(u+round((dx-sign*dy)*.22),v+round((dy+sign*dx)*.22)))
    p.stars((135,52,3),(206,21,3),(215,81,2))


def savings_bonus(p):
    p.art('bank_room',-55,-22,467,272)
    p.wash('58472c','4e')
    p.resident('banker',236,6,71,True)
    # One uninterrupted teller's desk. Separate the counting mat and ledger.
    p.plank(-5,79,370,30)
    p.plank(-4,106,368,8,OAK)
    p.plank(-4,113,368,16,OAK)
    for x in range(24,360,78):
        p.box(x,115,3,5,'654530')
        p.box(x+3,115,1,5,'d2a66e')
    p.poly('3c3e2c',(29,82),(168,82),(180,104),(18,104))
    p.poly('456651',(31,83),(166,83),(176,102),(22,102))
    p.line('d2b16a',(33,85),(163,85),(171,100),(27,100),(33,85))
    for x,n in [(60,4),(99,7),(138,5)]:
        p.coins(x,96,n,13)
    p.light(99,34,44,'ffe58f',170)
    p.coin(99,34,17)
    for x,y in [(75,28),(121,21),(99,12)]:
        p.line('ffe7a7',(x,y),(x+1,y-7),w=2)
    p.stars((68,44,4),(119,44,3),(146,60,2))
    # Two facing ruled pages, a ribbon marker and an inkwell on the same top.
    p.shadow(241,99,52)
    p.poly('553528',(199,78),(280,78),(288,100),(192,100))
    for d in [-1,1]:
        for dy,c in [(4,'a57145'),(2,'d6aa68'),(0,'fff0be')]:
            p.poly(c,(240,78+dy),(240+d*15,74+dy),(240+d*38,75+dy),
                   (240+d*45,94+dy),(240+d*15,93+dy),(240,97+dy))
        for j in range(4):
            y=79+j*4
            p.line('b99763',(240+d*4,y+1),(240+d*15,y-2),(240+d*(34+j*2),y-1))
        p.line('b36349',(240+d*28,76),(240+d*32,93))
    p.poly('ac5039',(232,94),(237,95),(235,108),(232,105),(229,107))
    p.shadow(311,96,12)
    p.oval(311,91,9,6,'354038')
    p.box(305,83,13,6,'526046')
    p.oval(311,83,7,2,'cfa863')
    p.oval(311,83,5,1,'262e2c')
    p.poly('e4cd92',(316,74),(319,60),(333,51),(326,66))
    p.line('fff3cc',(311,83),(319,69),(331,53))


def leafy_spray(p,x,y,direction,length):
    """A curved twig with leaves attached in alternating pairs."""
    colors = [('34452b','527538','89a842','c8d46b'),('3b512c','6a893b','9ebb55','dae58a'),
              ('283e2b','416336','729043','b2c966')]
    def point(a,b):
        return round(x+a*cos(direction)-b*sin(direction)),round(y+a*sin(direction)+b*cos(direction))
    p.line('59462a',point(0,0),point(length//2,2),point(length,0),w=2)
    p.line('ba9c52',point(0,-1),point(length//2,1),point(length,-1))
    for j in range(7):
        t=length*(.19+.127*j)
        u,v=point(t,round(2*sin(t*pi/length)))
        angle=direction+(-1 if j%2==0 else 1)*(.9+.12*(j%3)) if j<6 else direction
        leaf_blade(p,u,v,angle,round(length*(.52-.02*j)),p.r.choice(colors))


def leaf_blade(p,x,y,a,length,palette):
    edge,shade,face,vein=palette
    def tip(t,s):
        return (round(x+length*(t*cos(a)-s*sin(a))),round(y+length*(t*sin(a)+s*cos(a))))
    def plane(c,coords):
        p.poly(c,*[tip(*pt) for pt in coords])
    plane(edge,[(0,0),(.21,-.21),(.42,-.3),(.7,-.25),(1,-.08),
                (.78,.14),(.52,.25),(.23,.21)])
    plane(shade,[(.06,0),(.57,-.12),(.92,-.08),(.68,.12),(.43,.18),(.17,.12)])
    plane(face,[(.06,0),(.31,-.21),(.53,-.24),(.84,-.13),(.91,-.08),(.54,-.03)])
    p.line(vein,tip(.12,0),tip(.5,-.04),tip(.89,-.08))
    if length>=13:
        p.line(face,tip(.28,0),tip(.55,.13))
        p.line(vein,tip(.4,-.05),tip(.56,-.19))


def fallen_branches(p):
    p.forest()
    p.light(151,16,88,'fff5bb',78)
    p.shadow(185,98,117,7)
    p.shadow(291,90,44,5)
    # Flare the trunk into a branch collar. Long strips of bark follow the
    # fork from the roots right through to the broken stub.
    p.poly('403328',(0,0),(54,0),(52,21),(63,15),(71,1),(78,-1),(92,-1),
           (83,7),(79,12),(91,10),(123,19),(119,41),(87,32),(73,35),
           (58,49),(51,62),(58,85),(83,106),(28,99),(0,110))
    for x in range(-7,51,4):
        a,b=p.r.randint(-4,3),p.r.randint(-3,4)
        path=[(x,0),(x+a,26),(x-4,54),(x+b,81),(x+round((x-20)*.58),98)]
        p.line(p.r.choice(['745137','896440','553e2c']),*path,w=5)
        p.line(p.r.choice(['b58b56','3d392b','9a7745']),*path,w=1)
    p.oval(16,54,8,15,'513d29')
    p.oval(16,54,6,12,'966834',2)
    p.oval(16,54,3,7,'b78f55',1)
    ridges=[
        [(28,88),(26,62),(27,42),(39,30),(52,23),(65,14),(73,0)],
        [(31,96),(31,69),(29,51),(37,39),(51,31),(67,16),(78,0)],
        [(37,96),(35,72),(34,55),(45,39),(59,29),(73,13),(85,0)],
        [(44,95),(39,73),(40,55),(51,38),(68,23),(77,15),(91,13),(122,21)],
        [(53,94),(44,73),(44,57),(53,41),(70,25),(86,17),(120,25)],
        [(64,98),(50,78),(47,60),(56,43),(73,27),(88,21),(119,29)],
        [(78,104),(56,85),(50,61),(57,46),(74,31),(88,26),(119,34)]]
    for i,path in enumerate(ridges):
        p.line('583e2b',*path,w=7)
        p.line(('855c38','976b3f','775030')[i%3],*path,w=5)
        p.line(('bb8c56','a47846','6a482f')[i%3],*path,w=1)
    for path in [[(30,22),(30,39),(36,32),(47,26),(51,18),(52,7)],
                 [(33,79),(32,57),(36,47),(47,37)],
                 [(43,54),(52,41),(68,29),(87,19),(108,24)],
                 [(48,76),(46,64),(53,47),(68,33)],
                 [(75,29),(88,24),(99,27),(114,30)]]:
        p.line('553c28',*path,w=2)
        p.line('ac7b43',*[(a-1,b-1) for a,b in path])
    for path,width in [
        ([(114,76),(158,88),(199,90),(244,84),(286,66)],20),
        ([(187,89),(202,64),(232,51),(254,36)],9),
        ([(206,63),(197,44),(183,35)],5),
        ([(235,84),(277,88),(317,81)],7),
        ([(272,72),(285,49),(320,36)],6)]:
        for c,w,dy in [('453729',width,0),('68472e',width-3,0),('8b6037',width-5,-1),
                       ('af7940',width//3,-width//5),('dcad67',1,-width//3)]:
            p.line(c,*[(x,y+dy) for x,y in path],w=max(1,w))
        for (ax,ay),(bx,by) in zip(path,path[1:]):
            for _ in range(width):
                t=p.r.uniform(0,.73)
                u,v=ax+t*(bx-ax),ay+t*(by-ay)+p.r.randint(-width//3,width//3)
                p.line(p.r.choice(['624129','c08549','946236']),(u,v),
                       (u+.24*(bx-ax),v+.24*(by-ay)))
    # Interlocking fracture faces with the grain running out into fine splinters.
    for x,y,d in [(120,30,1),(116,76,-1)]:
        def local(u,v):
            return x+d*u,y+d*(v+round(u*.25))
        def face(c,*points):
            p.poly(c,*[local(*pt) for pt in points])
        face('533821',(-8,-10),(16,-11),(9,-6),(19,-3),(7,-1),(13,3),(6,5),(10,10),(-8,9))
        face('b1743a',(-6,-9),(13,-10),(5,-5),(16,-3),(4,-1),(10,3),(4,4),(8,9),(-6,8))
        face('eab568',(-6,-9),(12,-10),(3,-5),(15,-3),(2,-2),(8,2),(2,2),(6,7),(-4,4))
        for u,v,end in [(-12,-8,11),(-8,-5,2),(-4,-3,13),(-9,0,5),(-7,4,1)]:
            p.line('ffda8b',local(u,v),local(end,v-1))
            p.line('936031',local(u-4,v+2),local(end-6,v+1))
    for x,y,a,n in [(181,35,-2.8,33),(185,36,-1.7,20),(197,47,-.48,32),
                    (253,36,-1.8,24),(250,40,-.3,31),(285,50,-1.38,28),
                    (317,38,-.75,27),(317,38,.4,28),(280,67,.33,37),
                    (315,81,-.35,32),(319,81,.64,23),(68,18,.37,25)]:
        leafy_spray(p,x,y,a,n)
    for x,y,a in [(86,86,.3),(114,102,-.2),(173,102,.4),(261,104,-.6)]:
        leaf_blade(p,x,y,a,15,('40532c','546938','99a944','d7d369'))
    for x,y in [(105,93),(125,91),(143,106),(90,101)]:
        p.line('81542f',(x,y+1),(x+8,y+3),w=2)
        p.line('e5b16a',(x,y),(x+7,y+2))
    p.art('fern',-19,63,100)
    p.art('fern',211,82,62)
    p.art('wild_daisies',277,86,64)


def axe(p,x,y):
    # A broad crescent edge and the game's diagonal, wrapped wooden handle.
    for w,c,dx in [(12,INK,0),(8,'9d5e35',0),(5,'cf8846',-1),(2,'f0bf72',-3)]:
        p.line(c,(x-30+dx,y+34),(x+15+dx,y-23),w=w)
    for i in range(5):
        a,b = x-33+i*3,y+30-i*4
        p.line('493f36',(a,b),(a+9,b+6),w=4)
        p.line('708064',(a,b),(a+9,b+6),w=2)
    for c,coords in [
        (INK,[(-6,-22),(4,-35),(21,-23),(33,-22),(39,-18),(38,-3),(30,9),(21,14),(12,1),(8,-10)]),
        ('768c88',[(-3,-22),(4,-32),(20,-21),(35,-19),(33,-4),(22,9),(10,-11)]),
        ('b2c5ba',[(4,-31),(20,-20),(32,-18),(20,-14),(-2,-23)]),
        ('536a69',[(23,-17),(36,-17),(32,-4),(21,10),(14,1),(21,-7)]),
        ('f5efd5',[(35,-18),(37,-17),(36,-3),(29,7),(22,11),(19,7),(27,1),(33,-8)])]:
        p.poly(c,*[(x+a,y+b) for a,b in coords])
    p.line('3a4947',(x+14,y-24),(x+6,y-15),w=4)


def woodcutting_ban(p):
    p.forest(path=True)
    p.art('tree1',-8,-210,246)
    p.wash('234833','27')
    # Timber notice and a rope across the footpath.
    for x in (140,293):
        p.plank(x,59,13,51,OAK)
        p.oval(x+6,59,6,2,'d8b26f')
        for y in range(65,75,3):
            p.box(x-1,y,15,2,'e4c181')
    p.curve(WOOD,(146,68),(216,109),(298,68),5)
    p.curve('e3b776',(146,67),(216,108),(298,67),3)
    for i in range(0,150,5):
        p.box(146+i,66+round(82*(i/150)*(1-i/150)),1,3,'89643f')
    p.plank(96,47,22,76,OAK)
    for k in range(5):
        p.plank(53,10+18*k,120,19)
    for x in [60,166]:
        for y in [17,92]:
            p.oval(x,y,2,2,WOOD)
            p.box(x,y-1,2,1,'c2b597')
    p.oval(113,55,47,47,WOOD)
    p.oval(113,55,45,45,'f5e0ad')
    axe(p,112,55)
    for c,s in [('753528',10),('c34d32',7)]:
        p.oval(113,55,45 if s==10 else 44,45 if s==10 else 44,c,s)
        p.line(c,(84,26),(142,84),w=s)
    p.art('fern',-5,65,107)
    p.art('wild_daisies',137,88,60)
    p.art('fern',261,73,76)


def herb(p,x,y):
    p.shadow(x,y,22)
    for dx,dy in [(-23,-43),(20,-39),(-7,-68),(11,-59),(-17,-55)]:
        p.line('44572e',(x,y-19),(x+dx,y+dy),w=2)
        for i,d in enumerate([1,-1,1]):
            p.leaf(x+dx-i*dx//6,y+dy+i*(-dy-19)//6,d*13,-6)
        p.leaf(x+dx,y+dy,dx//3,-13)
    for r,c in [(18,WOOD),(16,'9c5033'),(13,'c57549')]:
        p.poly(c,(x-r,y-23),(x+r,y-23),(x+r-4,y),(x-r+4,y))
    p.box(x-10,y-20,5,18,'e89958')
    p.plank(x-20,y-27,41,8,('713d30','aa5638','e18d55','ffcb85'))
    p.box(x-13,y-10,27,3,'f6cc82')
    p.box(x-11,y-5,23,1,'682f2255')


def bottle(p,x,y,s=1):
    def rect(a,b,w,h,c):
        p.box(x+round(a*s),y+round(b*s),max(1,round(w*s)),max(1,round(h*s)),c)
    def shape(c,*points):
        p.poly(c,*[(x+round(a*s),y+round(b*s)) for a,b in points])
    p.shadow(x,y,round(26*s),max(1,round(4*s)))
    rect(-12,-71,25,17,'493d32')
    rect(-10,-69,21,14,'ab6842')
    rect(-9,-69,17,3,'efb477')
    for a in [-8,-5,2,6]:
        rect(a,-65,2,5,'864c36')
    for a,c in [(0,'303b35'),(2,'50735e'),(5,'90ad80')]:
        shape(c,(-13+a,-60+a),(13-a,-60+a),(13-a,-49),(23-a,-41),
              (23-a,-5-a),(18-a,-a),(-18+a,-a),(-23+a,-5-a),(-23+a,-41),(-13+a,-49))
    rect(-15,-60,31,7,INK)
    rect(-13,-58,27,3,'bfd39f')
    rect(-18,-36,36,29,'3f7459')
    rect(-19,-41,4,32,'c7deb0')
    rect(-15,-43,5,3,'e5ecc2')
    rect(-9,-51,3,6,'e5ecc2')
    rect(-21,-34,43,26,'9e8053')
    rect(-21,-33,40,23,'f2dfae')
    rect(-19,-32,3,21,'fff0c2')
    rect(-4,-30,8,18,'b44e34')
    rect(-9,-25,18,8,'b44e34')
    rect(-3,-30,6,1,'e77a49')
    rect(-17,-7,23,1,'84baa1')
    rect(12,-31,3,19,'dac295')
    rect(-15,-31,2,19,'fff9d7')
    rect(13,-40,3,4,'c7e6ae')


def free_medicine(p):
    p.art('town_clinic_back',-64,-246,485,470)
    p.wash('385240','42')
    p.resident('healer',77,5,75)
    p.counter(84)
    herb(p,38,98)
    p.shadow(317,102,28)
    p.art('clinic_medical_chest',290,43,63)
    p.light(220,57,72,'ffe58c',100)
    bottle(p,221,100,1.13)
    # Red ribbon loops, folds and tails around the cork.
    for d in [-1,1]:
        def loop(c,*points):
            p.poly(c,*[(221+d*a,43+b) for a,b in points])
        loop('82362a',(4,0),(23,-5),(46,16),(35,15),(34,24),(14,4))
        loop('bf5032',(5,0),(21,-4),(40,12),(33,11),(33,18))
        loop('863b2c',(0,-3),(23,-18),(37,-16),(40,-3),(34,6),(20,7),(0,2))
        loop('db5b39',(2,-2),(24,-16),(36,-14),(38,-2),(32,4),(18,5),(0,1))
        loop('9c382a',(6,-1),(26,-10),(32,-7),(28,0))
        loop('ffac65',(0,-1),(22,-16),(33,-15),(21,-12))
    p.oval(221,43,8,7,'873929')
    p.oval(221,42,6,6,'e97143')
    p.box(218,38,5,2,'ffb678')
    p.stars((177,68,4),(265,26,4),(272,81,3),(210,12,2))


def medicine_shortage(p):
    p.box(0,0,W,H,'433c32')
    for x in range(0,360,17):
        p.plank(x,-4,18,116,('3f372c','584736','66523f','755e45'))
    for x in [-14,103,232,348]:
        p.plank(x,-6,20,120,OAK)
        for y in [2,48]:
            p.plank(x+16,y,105,10)
    p.box(122,0,110,98,'392628')
    for x in [122,139,156,173,190,207]:
        p.plank(x,0,18,95,('362d2b','4e3830','584238','674d3f'))
    p.wash('362f34','33')
    for x,d in [(3,1),(347,-1),(102,-1)]:
        for a in range(5):
            p.line('e9ddbd86',(x,11),(x+d*(35-a*8),11+a*8))
        for r in [9,19,29]:
            p.line('fbe9c294',(x,11+r),(x+d*r*.6,11+r*.6),(x+d*r,11))
    p.counter(89)
    for x in [23,73,273,321]:
        p.oval(x,91,18,4,'47362d49')
        p.arc(x,91,17,4,25,280,'f9da9277')
    p.light(176,51,66,'ffc074',122)
    bottle(p,176,97,1.11)
    p.coins(232,101,5)
    p.coins(259,104,2)
    p.coin(215,92,13)
    for i in [-1,0,1]:
        p.line('ffd889',(176+18*i,12+6*abs(i)),(176+25*i,5+6*abs(i)),w=2)


def upgrade_day(p):
    p.art('town_workshop_back',-40,-200,403,391)
    p.wash('39212a','6c')
    # Warm forge mouth lighting the edge of the tool.
    for j in range(8):
        for i in range(5):
            p.plank(255+i*32-(j%2)*16,j*13-4,32,13,('392e2b','54342d','754737','9e6748'))
    p.oval(315,61,44,47,'39292a')
    p.oval(315,60,37,39,'b7492c')
    p.oval(315,66,34,34,'f4843c')
    for x,y in [(290,53),(301,39),(317,26),(335,46)]:
        p.poly('ffdb63',(x-11,80),(x+2,y),(x+6,y+18),(x+12,80))
        p.poly('fff0a1',(x-3,80),(x+3,y+20),(x+7,80))
    p.light(316,58,77,'ff9435',122)
    p.resident('carpenter',53,6,89)
    p.counter(83)
    for y in [87,96,105]:
        p.plank(-12,y,78,10)
    p.plank(28,87,7,28,STEEL)
    p.shadow(210,105,70)
    p.plank(267,78,105,9,STEEL)
    for x,y in [(301,44),(283,55),(318,18),(333,37),(342,21),(327,55)]:
        p.box(x,y,2,3,'ffe177')
    # Draw each facet on the pixel grid, keeping a continuous outer silhouette.
    p.poly('282f32',(145,73),(172,73),(172,70),(259,70),(259,86),
           (244,86),(236,94),(236,97),(246,101),(246,108),(185,108),
           (185,101),(196,97),(196,94),(186,87),(172,87),(161,84),(151,79))
    p.poly('526068',(149,75),(172,75),(172,84),(171,84),(160,81))
    p.line('b1c0be',(150,75),(171,75),w=2)
    p.poly('65777b',(188,85),(242,85),(234,93),(234,99),
           (242,102),(190,102),(198,99),(198,93))
    p.poly('45535a',(194,87),(239,87),(234,92),(200,92))
    p.poly('91a29e',(200,94),(203,94),(203,99),(198,101),(193,101),(200,98))
    p.box(187,102,58,5,'38464d')
    p.box(188,102,56,1,'a1b3ad')
    p.box(174,72,83,12,'4d5b60')
    p.box(174,72,83,3,'c6d6ce')
    p.box(174,75,83,2,'889d9f')
    p.box(174,80,83,4,'364147')
    p.box(184,77,6,3,'678186')
    p.box(247,77,9,3,'677a7b')
    p.light(202,37,40,'ffdb64',64)
    # Diagonal grip with continuous rails and flush brass ferrules.
    p.poly('332e29',(174,54),(216,12),(225,21),(183,63))
    p.poly('9e582d',(177,54),(216,15),(222,21),(183,60))
    p.line('f2b965',(178,54),(216,16),w=2)
    p.line('d3813c',(181,55),(218,18),w=2)
    for j in range(0,19,4):
        u,v=175+j,54-j
        c='eeb85a' if j in [0,16] else '4c685c'
        p.poly('35322c',(u-1,v),(u+2,v-3),(u+12,v+7),(u+9,v+10))
        p.line(c,(u+1,v),(u+9,v+8),w=2)
        p.line('ffe19c' if j in [0,16] else '9bb99a',(u+1,v),(u+3,v+2))
    # Forged head, bevel and inlaid green setting.
    p.poly('25383d',(193,20),(206,7),(221,22),(230,24),(241,22),(240,33),
           (236,43),(229,50),(218,55),(213,43),(208,35))
    p.poly('688383',(196,20),(206,10),(220,24),(230,26),(239,24),
           (237,34),(229,44),(219,50),(215,41),(210,34))
    p.poly('aec3bb',(196,20),(206,10),(219,23),(210,32))
    p.poly('405959',(217,29),(230,29),(237,26),(227,42),(218,47),(214,36))
    p.poly('fff4d5',(238,25),(238,34),(234,42),(228,48),(219,52),
           (218,48),(226,44),(233,36))
    p.line('ffdb72',(225,29),(223,35),(219,40),(216,41),w=2)
    p.line('3e433a',(215,18),(204,29),w=4)
    p.line('ffd675',(215,18),(204,29),w=2)
    for r,c in [(6,'3a4238'),(5,'db913d'),(4,'ffe69c'),(3,'277262')]:
        p.oval(215,28,r,r,c)
    p.box(213,26,3,2,'bcf4c6')
    for y in [26,39]:
        p.line(WOOD,(249,y+9),(260,y),(271,y+9),w=9)
        p.line('f3a044',(249,y+9),(260,y),(271,y+9),w=6)
        p.line('ffeb8c',(249,y+7),(260,y-2),(271,y+7),w=2)
    p.stars((161,32,4),(239,23,3),(210,59,3))
    p.coins(302,99,2)


def workshop_closure(p):
    p.meadow()
    p.art('tree0',-54,-132,191)
    p.art('tree1',249,-148,205)
    p.art('town_workshop_back',-1,-179,360,349)
    shutter(p,115,-4,124,106)
    p.art('town_workshop_front',-1,64,360,118)
    p.wash('273136','53')
    chain(p,57,14,302,67)
    chain(p,57,67,302,14)
    for x in [56,303]:
        for y in [14,67]:
            p.oval(x,y,7,7,'323737')
            p.oval(x,y,5,5,'85928a')
            p.oval(x,y,3,3,'485553')
    p.light(180,56,50,'f8c36d',72)
    padlock(p,181,31)
    p.art('fern',-19,66,91)
    p.art('fern',289,79,109)


def sunflower_leaf(p,x,y,d,size):
    # Broad heart-shaped leaves, drooping tips and secondary veins.
    def at(a,b):
        return x+round(a*d*size),y+round(b*size)
    def shape(c,*points):
        p.poly(c,*[at(a,b) for a,b in points])
    p.line('645525',at(0,0),at(8,-4),w=2)
    shape('544623',(5,-4),(4,-9),(9,-12),(14,-10),(17,-10),(21,-6),
          (25,-4),(25,0),(28,3),(27,6),(30,14),(24,10),(18,9),(15,6),
          (10,6),(7,3),(4,2),(3,-2))
    shape('77692a',(6,-4),(15,-6),(22,-3),(28,11),(20,7),(16,4),(11,4),(5,0))
    shape('ac9b3a',(6,-5),(6,-9),(10,-11),(14,-9),(17,-9),(23,-4),
          (24,0),(26,3),(28,10),(18,-1))
    p.line('e6bb51',at(2,-2),at(9,-5),at(16,-3),at(22,1),at(28,11))
    for a,b in [(9,-4),(15,-3),(20,0)]:
        p.line('b89c37',at(a,b),at(a+1,b+4),at(a+4,b+6))
        p.line('dcc351',at(a,b),at(a+2,b-3),at(a+4,b-3))


def heat_wave(p):
    p.sky('e79759','ffeca3',84)
    for x,y,r in [(26,34,45),(67,21,22),(230,25,32),(130,55,12),(280,14,25)]:
        p.oval(x,y,r,1,'ffe9a272')
    p.light(144,37,91,'ffed94',130)
    for radius,c in [(33,'ffed9e'),(30,'fff6b4'),(27,'ffffda')]:
        p.oval(144,37,radius,radius,c)
    # Finish the solar disc before the distant ranges, then the fence and house.
    p.poly('e5a968',(0,44),(42,37),(83,51),(125,41),(160,53),
           (193,36),(221,46),(256,32),(360,55),(360,85),(0,85))
    p.art('world_landscape',0,29,360,55,(1020,0,1930,336))
    p.box(0,54,360,30,'ffb75e61')
    p.art('ground',0,84,360,55,(1455,0,2121,202))
    p.art('house1',210,2,143)
    p.art('garden_fence_left',-25,34,156)
    p.wash('ffb34b','37')
    # Thin atmospheric bands gather at the hot horizon.
    for y in [49,55,68,72,79,86,92]:
        for _ in range(3):
            p.box(p.r.randrange(W),y,p.r.randint(18,89),1,'ffecaa69')
    for x,y in [(90,106),(121,114),(171,104),(202,111)]:
        for dx,c in [(2,'d2793f54'),(0,'fff6c0bd')]:
            p.line(c,*[(x+dx+round(3*sin(k/5)),y-k) for k in range(36)],w=2)
    # Drooping sunflowers and parched grass frame the cottage.
    for x in list(range(-1,79,2))+list(range(264,366,2)):
        h = p.r.randint(4,18)
        p.line(p.r.choice(['a66c31','cd9740','dcaf56','ffdf74']),
               (x,120),(x+p.r.randint(-7,7),120-h),w=2)
    for x,y,d,size in [(1,39,1,1.18),(42,69,1,.78),(351,66,-1,1),(306,92,-1,.63)]:
        for w,c in [(5,'70532b'),(3,'8c843e'),(1,'ccaa4f')]:
            p.curve(c,(x,122),(x-3*d,y-23),(x+18*d,y+9),w)
        if size>.7:
            sunflower_leaf(p,x+2*d,y+33,d,size*.97)
            sunflower_leaf(p,x+1*d,y+45,-d,size*.87)
        if size>1:
            sunflower_leaf(p,x,y+63,d,1.05)
        x+=18*d
        y+=7
        for j in range(-6,7):
            u,v = round(13*size*sin(j*.25)),round(14*size*cos(j*.25))
            p.poly('a45c23',(x+u//2-4,y),(x+u,y+v+6),(x+u//2+5,y+2))
            p.poly('ffb534',(x+u//2-3,y+1),(x+u,y+v+4),(x+u//2+4,y+2))
            p.line('ffe780',(x+u//2,y+3),(x+u,y+v+2))
        p.oval(x,y,round(10*size),round(6*size),'6c3920')
        p.oval(x,y-1,round(8*size),round(5*size),'995427')
        for j in range(8):
            p.box(x+round((j*2-7)*size),y-2+(j%2)*2,1,2,'dd8d33')


def table(p,y,night=False):
    # One plane with a back rim, receding board joints and a deep front apron.
    left,right=(4,326) if night else (12,300)
    p.poly('2e2826',(left-2,y-2),(right+2,y-2),(right+36,113),(left-40,113))
    p.poly('91603e' if night else 'ba8553',(left,y),(right,y),(right+33,111),(left-36,111))
    p.box(left,y,right-left,2,'e8b475')
    for x in range(left+26,right,40):
        k=round((x-(left+right)/2)*.22)
        p.line('634430',(x,y+2),(x+k,111))
        p.line('d2a96b',(x+1,y+2),(x+k+1,111))
    for _ in range(105):
        x,v=p.r.randint(left+5,right-10),p.r.randint(y+3,109)
        dx=round((x-(left+right)/2)*.04)
        p.line(p.r.choice(['69391954','ffe59657']),(x,v),(x+dx,v+3))
    p.plank(-18,110,right+51,16,OAK)
    p.box(0,111,right+31,2,'e4b072')
    p.box(0,114,right+31,3,'633d30')


def kitchen(p):
    # Plaster above dark painted wainscoting.
    p.box(0,0,360,80,'b5a77e')
    for x in range(-5,360,11):
        p.plank(x,48,12,42,GREEN)
    p.plank(-5,43,370,8,OAK)
    p.box(0,86,360,34,'735339')
    for x in [17,293]:
        p.plank(x,-6,13,92,OAK)
    p.plank(72,-10,211,72,OAK)
    # The visible glass is a 191 by 54 crop of an undistorted hillside.
    p.art('menu_landscape',82,0,191,54,(138,26,520,134))
    p.art('tree0',206,-7,60)
    p.box(82,0,191,54,'ffe9ac32')
    p.plank(79,24,198,6,OAK)
    for x in [140,211]:
        p.plank(x,-7,7,66,OAK)
    p.plank(65,55,225,10)
    for x,d in [(65,1),(290,-1)]:
        for i,c in [(0,'354639'),(3,'6d8563'),(10,'48624f'),(15,'81916b'),(23,'587458')]:
            p.poly(c,(x+d*i,-1),(x+d*(41-i//2),-1),(x+d*(23-i//3),34),
                   (x+d*(33-i//2),64),(x+d*i,64),(x+d*(i+4),34))
        p.plank(x if d==1 else x-28,33,28,6,BRASS)
    p.light(150,35,102,'fff5b1',70)
    for x in [104,124,187]:
        p.poly('fffabc22',(x,0),(x+17,0),(x-10,72),(x-35,72))
    table(p,72)


def light_appetite(p):
    kitchen(p)
    # Mirrored checks meet the two hems at the same angle. The cloth bends
    # straight down over the front edge of the table.
    cx=175
    for y in range(77,120):
        radius=82+min(y-77,33)*22//33
        base,check=('f2dcab','bf7555') if y<110 else ('c4a779','964c3e')
        p.box(cx-radius,y,2*radius+1,1,base)
        if (y-77)%8 in [2,3,4]:
            p.box(cx-radius,y,2*radius+1,1,check+'75')
        for i in range(-8,9):
            x=cx+round(i*radius/9)
            p.box(x-2,y,5,1,check+'87')
        for d in [-1,1]:
            p.box(cx+d*radius-1,y,2,1,check)
            p.box(cx+d*(radius-3),y,1,1,check)
    p.box(cx-102,110,205,1,'ffedb4')
    p.box(cx-103,111,207,2,'7d4d354d')
    herb(p,49,96)
    p.shadow(165,101,50,6)
    p.oval(164,96,24,7,WOOD)
    p.oval(164,94,23,6,'ca8855')
    for w,c in [(42,WOOD),(40,'ab593e'),(37,'d88750')]:
        p.pen.chord((164-w,66-w*3//4,164+w,66+w*3//4),0,180,'#'+c)
    p.oval(164,66,42,15,WOOD)
    p.oval(164,66,40,13,'ffe3a3')
    p.oval(164,67,35,10,'975532')
    p.oval(164,68,34,8,'e0a04c')
    p.line('efbd76',(126,78),(137,86),(151,90),(176,90),(190,86),(202,78),w=2)
    for _ in range(25):
        x,y = p.r.randint(142,186),p.r.randint(63,72)
        p.oval(x,y,3,1,p.r.choice(['f5cb75','b96232','61804c','ffedbd']))
    for x,y in [(154,67),(174,64),(163,71)]:
        p.poly('566437',(x,y),(x-6,y-3),(x-8,y-7),(x-1,y-5))
        p.poly('819646',(x,y),(x+2,y-5),(x+9,y-5),(x+6,y-1))
    for x,y,h in [(148,54,20),(163,48,32),(178,53,23)]:
        p.line('fffbeaaf',*[(x+round(sin(k/4)*2),y-k) for k in range(h)],w=2)
    p.shadow(244,97,30)
    p.oval(244,85,27,13,WOOD)
    p.oval(244,84,26,12,'af6436')
    p.oval(244,82,24,10,'e29a4a')
    for x in [230,241,252]:
        p.line('a76032',(x,74),(x+5,82),w=5)
        p.line('ffd488',(x,74),(x+5,82),w=3)
    p.shadow(209,104,15,3)
    p.line('514338',(204,101),(263,109),w=5)
    p.line('c5975e',(204,100),(263,108),w=3)
    p.oval(206,101,12,5,WOOD)
    p.oval(206,100,11,4,'ce9458')
    p.oval(206,99,8,3,'936038')


def sleepless_night(p):
    # Cool plaster behind the bed, warm oak on the bedside table.
    p.box(0,0,W,H,'697287')
    for x in range(144,359,12):
        p.box(x,0,1,82,'788094')
        p.box(x+2,0,1,82,'505c75')
    p.plank(137,58,226,10,GREEN)
    p.plank(-10,-10,151,103,OAK)
    p.box(0,0,133,83,'203252')
    p.art('world_landscape',0,30,133,53,(1010,0,1910,336))
    p.box(0,30,133,53,'1e3451c5')
    for _ in range(35):
        p.box(p.r.randrange(133),p.r.randrange(53),1,1,'ddeddd')
    p.plank(95,-5,7,89,OAK)
    p.plank(-8,54,144,7,OAK)
    p.plank(-8,82,155,9,OAK)
    for k in range(5):
        p.plank(248,-5+k*16,93,16)
    p.plank(235,-6,14,110,OAK)
    p.plank(339,-6,15,110,OAK)
    p.plank(274,25,14,54)
    p.oval(281,24,7,7,WOOD)
    p.oval(280,23,5,5,'d4a773')
    p.box(288,42,72,35,'725139')
    p.oval(322,50,31,12,'c2b795')
    p.oval(319,48,28,9,'f2e3bc')
    p.line('c1ab7f',(300,44),(306,47),(298,48))
    p.line('bca079',(330,53),(341,51),(345,46))
    p.box(271,55,90,25,'3b594d')
    for i in range(5):
        for j in range(2):
            x,y=275+i*18,57+j*11
            p.box(x,y,17,10,'8d9f77' if (i+j)%2 else 'c9ac7c')
            p.poly('f8d799',(x+4,y+5),(x+8,y+2),(x+12,y+5),(x+8,y+8))
    p.plank(269,77,100,9,OAK)
    p.wash('14254e','8c')
    table(p,79,night=True)
    p.shadow(56,108,49,5)
    for i,c in enumerate([GREEN,OAK,CEDAR]):
        p.plank(10+5*i,100-10*i,85,10,c)
        p.box(16+5*i,102-10*i,76,6,'dabc86')
        p.box(17+5*i,104-10*i,75,1,'b08c60')
    p.wash('152345','59')
    p.oval(228,95,56,10,'ffc06e19')
    p.light(58,26,62,'a0c6f6',79)
    p.art('sky_moon',29,-2,58)
    p.light(180,84,89,'ffb956',50)
    p.arc(157,38,16,16,180,360,'1b2c36',5)
    p.arc(157,38,16,16,180,360,'edb065',2)
    p.box(155,24,5,14,'734531')
    p.box(151,26,13,5,'d59b59')
    # A wind-up alarm clock, a short candle and a spent match.
    p.shadow(159,102,42,6)
    for d in [-1,1]:
        p.line('1f2c37',(157+d*14,87),(157+d*22,103),w=7)
        p.line('bbc0a4',(157+d*14,87),(157+d*22,103),w=2)
        p.oval(157+d*20,43,13,10,'1c2a3a')
        p.oval(157+d*20,42,11,8,'a26b45')
        p.oval(155+d*20,40,8,5,'e2ab66')
        p.box(152+d*20,37,6,2,'ffde9b')
    for radius,c in [(32,'202c3a'),(30,'986243'),(28,'e6ae66'),(26,'513e38'),(24,'f5dc9f')]:
        p.oval(157,68,radius,radius,c)
    for k in range(12):
        a = k*pi/6
        p.line('68503d',(157+20*cos(a),68+20*sin(a)),(157+17*cos(a),68+17*sin(a)),w=2)
    p.line('344046',(157,50),(157,68),(171,68),w=3)
    p.line('b84b36',(157,68),(144,80))
    p.oval(157,68,3,3,'955632')
    p.arc(157,68,29,29,193,253,'ffe8a0',2)
    p.arc(157,68,23,23,214,300,'fff4cf',1)
    p.oval(156,67,1,1,'f9c468')
    p.shadow(234,101,29)
    for y,r,c in [(96,26,'332d32'),(94,24,'bb7b47'),(93,20,'774932'),(91,13,'f9d38d')]:
        p.oval(231,y,r,5,c)
    p.box(222,73,18,18,'ebba74')
    p.box(224,74,4,16,'ffe2a4')
    p.oval(231,73,9,3,'ffefb0')
    for x,h in [(223,5),(227,10),(233,6),(237,3)]:
        p.oval(x,74+h//2,1,h//2,'fff5bf')
    p.box(231,67,2,7,'643c2a')
    p.light(231,61,54,'ff9f38',163)
    p.poly('ff9b30',(228,69),(225,62),(233,45),(234,56),(238,63),(235,69))
    p.oval(231,62,3,6,'fff8bf')
    p.line('c99660',(261,104),(277,99),w=2)
    p.oval(278,99,2,1,INK)


def wind_ribbon(p,points,width):
    # Taper each flowing stroke toward both ends.
    a,b,c,d=points
    def pos(t):
        return tuple(round(u*(1-t)**3+3*v*t*(1-t)**2+3*w*t*t*(1-t)+z*t**3)
                     for u,v,w,z in zip(a,b,c,d))
    path=[pos(i/140) for i in range(141)]
    p.line('fff8ae30',*path,w=width+4)
    for weight in range(2,width+1):
        trim=round(48*(weight-1)/width)
        p.line('e9ffc587',*path[trim:-trim],w=weight)
    p.line('ffffed',*path)


def second_wind(p):
    p.sky('538fa6','ffedba',70)
    p.art('landscape_clouds',0,-1,360,32,(1150,86,2160,190))
    # Use the open-water section only. No wooded headland behind the streaks.
    p.art('coast_landscape',0,41,360,79,(0,132,590,267))
    p.art('shore_rocks',-68,54,158)
    p.art('fern',-11,66,103)
    p.art('shore_rocks',289,78,115)
    p.art('wild_daisies',288,79,77)
    p.wash('19536a','38')
    p.light(173,56,83,'ffe58e',133)
    wind_ribbon(p,[(0,66),(76,87),(129,6),(232,35)],3)
    wind_ribbon(p,[(17,78),(100,84),(112,24),(196,33)],2)
    wind_ribbon(p,[(76,88),(40,37),(227,23),(279,44)],3)
    wind_ribbon(p,[(279,44),(314,56),(342,31),(310,19)],2)
    wind_ribbon(p,[(310,19),(292,13),(284,35),(304,32)],2)
    green=('365133','6e9a3c','a7ca5e','e2f398')
    teal=('23584a','378665','7bc47a','d7f7aa')
    for x,y,a,n,palette in [(25,44,-.39,21,green),(58,66,-1,17,teal),
                            (115,35,-.42,18,green),(242,23,.29,24,teal),(330,32,-.92,15,green)]:
        leaf_blade(p,x,y,a,n,palette)
    for c,points in [
        ('53412b',[(183,9),(222,9),(191,47),(217,47),(143,111),(165,64),(136,64)]),
        ('c66e2a',[(184,12),(216,12),(185,50),(209,50),(151,102),(170,61),(142,61)]),
        ('ffce50',[(185,12),(211,12),(180,52),(205,52),(156,95),(174,58),(146,58)]),
        ('fff5a7',[(185,12),(197,12),(164,54),(151,54)]),
        ('fff6a9',[(174,58),(196,55),(160,86)])]:
        p.poly(c,*points)
    p.line('fffeda',(150,54),(185,12),(211,12),w=2)
    wind_ribbon(p,[(76,88),(104,118),(248,56),(305,50)],4)
    wind_ribbon(p,[(60,80),(69,122),(214,86),(281,61)],2)
    wind_ribbon(p,[(209,94),(255,70),(306,81),(363,45)],2)
    for x,y,a,n,palette in [(48,92,-.7,25,green),(105,105,-.25,21,teal),
                            (211,87,-.8,18,green),(248,95,.21,25,teal),(302,71,-.6,26,green)]:
        leaf_blade(p,x,y,a,n,palette)
    p.stars((142,32,4),(210,20,5),(236,68,3),(132,92,3),(174,58,3))


EVENTS = (
    downpour, price_shock, national_holiday, fish_run, overnight_hurricane,
    clearance_day, timber_rush, market_glut, bank_freeze, savings_bonus,
    fallen_branches, woodcutting_ban, free_medicine, medicine_shortage,
    upgrade_day, workshop_closure, heat_wave, light_appetite, sleepless_night, second_wind,
)


def render():
    sheet = Image.new('RGB',(1500,2896),'#f5ebd0')
    pen = ImageDraw.Draw(sheet)
    font = ImageFont.load_default(size=22)
    for i,draw in enumerate(EVENTS):
        p = Panel(1920+i)
        draw(p)
        name = draw.__name__
        p.im.convert('RGBA').save(ART / f'event_{name}.png')
        x,y = 20+740*(i%2),12+288*(i//2)
        pen.text((x,y),f'{i+1:02}   {name.replace("_"," ").title()}',fill='#354534',font=font)
        sheet.paste(p.im.resize((720,240),Image.Resampling.NEAREST),(x,y+32))
    sheet.save(ROOT / 'Deliverables/Daily Random Events.png')


if __name__ == '__main__':
    render()
