"""Original HOTO coastal pixel illustrations. Python 3 standard library only.

Authored shapes, fixed palettes and seeded surface marks; no external artwork.
Run from the project root. World art is drawn on a 48 pixel/unit grid.
"""
from pathlib import Path
import math
import random
import struct
import zlib

OUT = Path(__file__).resolve().parents[1] / 'Assets/Hoto/Art/Resources/Coastal'
OUT.mkdir(parents=True, exist_ok=True)
ILLUSTRATIONS = {}

def rgba(c):
    if isinstance(c, tuple): return c if len(c) == 4 else (*c, 255)
    c = c.lstrip('#')
    return tuple(int(c[i:i+2], 16) for i in (0, 2, 4)) + (255,)

class Canvas:
    def __init__(self, w, h, color=(0,0,0,0)):
        self.w, self.h = w, h
        self.p = [rgba(color)] * (w*h)
    def dot(self, x, y, c):
        x, y = int(x), int(y)
        if 0 <= x < self.w and 0 <= y < self.h: self.p[y*self.w+x] = rgba(c)
    def rect(self, x, y, w, h, c):
        col = rgba(c)
        for yy in range(max(0,int(y)), min(self.h,int(y+h))):
            a,b = max(0,int(x)), min(self.w,int(x+w))
            if b>a: self.p[yy*self.w+a:yy*self.w+b] = [col]*(b-a)
    def ellipse(self,x,y,w,h,c):
        if w<=0 or h<=0:return
        for yy in range(max(0,int(y)),min(self.h,int(y+h+1))):
            q=1-((yy+.5-y-h/2)/(h/2))**2
            if q<0:continue
            dx=math.sqrt(q)*w/2
            self.rect(math.ceil(x+w/2-dx-.5),yy,math.floor(2*dx)+1,1,c)
    def poly(self, pts, c):
        for yy in range(max(0,int(min(p[1] for p in pts))),min(self.h,int(max(p[1] for p in pts))+1)):
            scan=yy+.5; xs=[]
            for (x1,y1),(x2,y2) in zip(pts,pts[1:]+pts[:1]):
                if (y1<=scan<y2) or (y2<=scan<y1): xs.append(x1+(scan-y1)*(x2-x1)/(y2-y1))
            xs.sort()
            for a,b in zip(xs[::2],xs[1::2]): self.rect(math.ceil(a-.5),yy,math.floor(b+.5)-math.ceil(a-.5),1,c)
    def line(self,x1,y1,x2,y2,c,width=1):
        n=max(1,int(max(abs(x2-x1),abs(y2-y1))))
        for i in range(n+1):
            x=x1+(x2-x1)*i/n;y=y1+(y2-y1)*i/n
            self.rect(round(x)-width//2,round(y)-width//2,width,width,c)
    def save(self,name):
        ILLUSTRATIONS[name] = self
        def chunk(t,b):return struct.pack('!I',len(b))+t+b+struct.pack('!I',zlib.crc32(t+b)&0xffffffff)
        data=b''.join(b'\0'+bytes(v for col in self.p[y*self.w:(y+1)*self.w] for v in col) for y in range(self.h))
        (OUT/(name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',self.w,self.h,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(data,9))+chunk(b'IEND',b''))

    def blit(self, source, x, y, width, height, source_rect=None):
        """Compose this run's original procedural drawings into a new illustration."""
        source = ILLUSTRATIONS[source] if isinstance(source,str) else source
        x,y,width,height=map(int,(x,y,width,height))
        rx,ry,rw,rh=source_rect or (0,0,source.w,source.h)
        for yy in range(max(0,y),min(self.h,y+height)):
            sy=min(source.h-1,ry+int((yy-y)*rh/height))
            for xx in range(max(0,x),min(self.w,x+width)):
                sx=min(source.w-1,rx+int((xx-x)*rw/width))
                col=source.p[sy*source.w+sx]
                if not col[3]:continue
                if col[3]==255:self.p[yy*self.w+xx]=col
                else:
                    under=self.p[yy*self.w+xx];a=col[3]/255
                    remaining=under[3]/255*(1-a)
                    total=a+remaining
                    self.p[yy*self.w+xx]=tuple(round((col[i]*a+under[i]*remaining)/total) for i in range(3))+(round(total*255),)

INK='303e39'; TIMBER='59483c'; LIGHT='d7b47b'; DARK='453f36'

def pine(c,x,y,h,col):
    c.rect(x-1,y-h*.65,3,h*.65,col)
    for i in range(5):
        t=i/5
        cy=y-h+h*t*.72
        wid=h*(.13+t*.22)
        c.poly([(x,cy),(x-wid,cy+h*.30),(x+wid*.85,cy+h*.30)],col)

def landscape():
    coastal_sky()
    c=Canvas(1536,336)
    for base,amp,col,seed in [(148,60,'b0c2b1',3),(177,47,'96b3a0',7),(215,42,'789d89',9)]:
        rr=random.Random(seed);pts=[(-10,336)]
        for x in range(-10,c.w+30,14):
            y=base-abs(math.sin(x/170+seed))*amp+math.sin(x/63+seed)*10+rr.randrange(-3,4)
            pts.append((x,y))
        pts.append((c.w+20,336));c.poly(pts,col)
    for layer,(y,lo,hi,col) in enumerate([(245,35,78,'6d927d'),(285,45,102,'517e68')]):
        for x in range(-20,c.w+30,13):pine(c,x+r.randrange(-5,6),y+r.randrange(10),r.randrange(lo,hi),col)
    # Broken bands of morning mist, in front of the far tree line.
    for i in range(18):
        x=r.randrange(c.w);y=r.randrange(183,268)
        c.ellipse(x,y,r.randrange(70,240),r.randrange(2,5),'9cb6a0')
    c.save('landscape')

def window(c,x,y,w=44,h=49,curtain=True):
    c.rect(x-4,y-4,w+8,h+10,'473e33');c.rect(x-2,y-2,w+4,h+4,'b29663')
    c.rect(x,y,w,h,'687f77');c.rect(x+3,y+3,w-6,h-6,'b5b488')
    c.rect(x+5,y+4,w-10,h-9,'d0c493')
    c.rect(x+5,y+4,w-10,9,'9da78a')
    if curtain:
        c.poly([(x+2,y+2),(x+12,y+2),(x+8,y+h-4),(x+2,y+h-4)],'e1cf9d')
        c.poly([(x+w-2,y+2),(x+w-12,y+2),(x+w-8,y+h-4),(x+w-2,y+h-4)],'e1cf9d')
    c.rect(x+w//2-1,y,3,h,'766b4d');c.rect(x,y+h//2,w,3,'766b4d')
    c.rect(x-5,y+h+1,w+10,4,'cbb27c');c.rect(x-4,y+h+5,w+8,3,'69583e')
    c.rect(x+2,y+2,w-4,1,'f0d8a5')

def house(level):
    c=Canvas(384,256);r=random.Random(233)
    # Stone chimney, set behind the roof.
    c.rect(264,23,25,69,'756e58');c.rect(260,20,33,7,'b1a27a')
    for y in range(29,92,9):
        c.rect(264,y,25,1,'514f44');c.rect(265+(y%18//9)*12,y,1,9,'514f44')
    c.ellipse(268,26,5,3,'b9ad86')
    # Solid silhouette and cedar siding.
    c.rect(47,105,290,126,'423e33')
    wall=['9c9169','ac9d71','c4b084'][level]
    for y in range(109,227,9):
        c.rect(51,y,282,8,wall)
        c.rect(51,y+7,282,1,'807652')
        c.rect(53,y,278,1,'c4b185' if level>0 else 'b2a477')
        for i in range(15):
            x=r.randrange(54,328);c.rect(x,y+r.randrange(2,7),r.randrange(2,18),1,r.choice(['8c805b','b2a172','a39366']))
    # Roof gable and deep overhanging eaves, no geometric flat fill.
    roof=[(20,111),(184,23),(204,23),(365,111),(358,124),(192,43),(27,124)]
    c.poly(roof,'403e35')
    c.poly([(32,111),(192,29),(352,111)],'6a7052' if level==0 else '866f50')
    for yy in range(39,113,7):
        left=192-(yy-29)*1.95;right=192+(yy-29)*1.95
        c.rect(left,yy,right-left,1,'494e3b')
        for xx in range(int(left)+3,int(right)-3,12):
            c.rect(xx+(6 if (yy//7)%2 else 0),yy+1,1,5,'51533e')
            if r.random()<.55:c.rect(xx+2,yy+2,8,1,'92916a' if level==0 else 'b39666')
    c.line(22,113,191,26,'c1ab7a',4);c.line(193,26,362,113,'9e8a61',4)
    c.line(33,121,190,42,'55573e',3);c.line(195,42,355,121,'55513a',3)
    # Gable attic, little vent and timber trim.
    c.poly([(131,107),(192,76),(253,107)],'99865b')
    for x in range(141,250,9):c.line(x,106,192,80,'6e6546')
    c.ellipse(180,79,24,25,'514b38');c.ellipse(184,83,16,17,'bdad79')
    c.rect(191,83,2,18,'6b6248');c.rect(184,91,16,2,'6b6248')
    c.rect(48,119,288,5,'d2b783');c.rect(50,125,284,3,'66563f')
    c.rect(49,128,6,101,'5b513a');c.rect(329,128,6,101,'5b513a')
    # Foundation of individually cut stone.
    c.rect(43,227,298,16,'514d3e')
    for row,y in enumerate([229,237]):
        for x in range(44,339,23):
            xx=x-(10 if row else 0)
            c.rect(xx+1,y,21,6,r.choice(['a99d78','8b8869','b8a77e','9a9572']))
            c.rect(xx+2,y,18,1,'c4b48a')
    # Door, frame and hand-worked panels.
    c.rect(164,143,57,86,'443e31');c.rect(160,140,65,6,'c2a475')
    c.rect(168,146,49,81,'716044')
    for x in range(170,215,8):c.rect(x,147,1,79,'a18859')
    c.rect(174,153,36,27,'4a4a37');c.rect(177,156,30,21,'a9ad83')
    c.rect(190,154,3,26,'66583e');c.rect(175,164,35,2,'66583e')
    c.rect(174,186,36,33,'5c5038');c.rect(177,189,30,27,'8f774d')
    c.rect(208,185,3,8,'393e32');c.rect(207,184,5,3,'d5b76f')
    c.rect(155,227,77,7,'b29b6e');c.rect(148,234,91,6,'8f845f');c.rect(143,241,101,6,'aaa07b')
    window(c,77,150,45,45);window(c,264,150,45,45)
    # Weathered blue shutters and brackets.
    for x in [63,124,250,311]:
        c.rect(x,147,10,51,'536f63')
        for yy in range(150,196,6):c.rect(x+1,yy,8,1,'8d9a78')
    # Porch lamp and planter box below each window.
    c.line(236,143,236,158,'4b4935',2);c.line(236,143,246,143,'4b4935',2)
    c.rect(239,146,10,14,'454b39');c.rect(241,148,6,9,'edd39a');c.rect(240,160,8,2,'625a3f')
    for x in [76,264]:
        c.rect(x-3,204,51,12,'69543b');c.rect(x-1,205,47,3,'ab8656')
        for i in range(10):
            xx=x+r.randrange(44);yy=200-r.randrange(9)
            c.line(xx,209,xx,yy,'516a42',2);c.ellipse(xx-3,yy-2,6,4,'738650')
            if level>0:c.rect(xx,yy-3,2,2,r.choice(['d7bc7a','d29b78','e4cb9b']))
    # Damage changes visibly at each progression stage.
    if level==0:
        for x,y in [(91,160),(274,169)]:
            c.line(x-8,y+10,x+24,y-6,'6c5e41',5);c.line(x-9,y+8,x+25,y-8,'b59b65',2)
        c.line(307,215,315,202,'4e503b',2);c.line(315,202,311,190,'4e503b',2)
        for i in range(65):
            x=r.randrange(55,326);y=r.randrange(109,143)
            c.rect(x,y,r.randrange(2,7),2,r.choice(['6e7950','88905b','a1a16a']))
        c.poly([(236,74),(246,78),(239,87),(230,83)],'343e33')
    if level==2:
        for x in [51,328]:
            c.line(x,227,x-2,153,'50683e',2)
            for i in range(18):
                y=160+i*4;xx=x+(3 if i%2 else -4);c.ellipse(xx-4,y,8,4,'748647')
        c.rect(147,126,91,3,'e0ca95')
    c.save('house'+str(level))

def pot():
    c=Canvas(48,64);r=random.Random(88)
    c.poly([(10,39),(39,39),(35,61),(15,61)],'956342');c.rect(8,37,33,6,'bf8c5d')
    c.rect(14,44,3,14,'c49766');c.rect(35,45,3,12,'704f37')
    for i in range(14):
        x=r.randrange(5,44);y=r.randrange(9,36)
        c.line(25,39,x,y,'476743',2);c.ellipse(x-4,y,9,5,r.choice(['5d7d45','7f9452','9aa463']))
        if i%2==0:
            c.ellipse(x-3,y-3,7,7,'d5b47e');c.rect(x,y-1,2,2,'8f7145')
    c.save('pot')

def home_interior():
    runpy.run_path(str(Path(__file__).with_name('Home-Interior-Art.py')))['create'](Canvas)

def mother_icon():
    c=Canvas(28,28)
    c.ellipse(1,1,25,25,'493f32');c.ellipse(7,6,18,19,'bb9067');c.ellipse(9,7,15,15,'d6b082')
    c.poly([(3,17),(4,5),(13,1),(23,6),(15,7),(10,14),(8,23)],'5b4c36')
    c.line(17,14,21,14,'574a36');c.rect(21,20,3,1,'ae7959');c.save('momhead')

def child():
    # Separate limbs retain the existing walk/action rig and foot collision.
    for girl in [False,True]:
        suffix='girl' if girl else 'boy'
        c=Canvas(32,36)
        c.poly([(7,4),(23,3),(29,12),(28,25),(22,32),(10,31),(3,21),(3,11)],'453e31')
        if girl:c.rect(4,17,6,18,'514332');c.rect(23,17,5,18,'514332')
        c.poly([(8,10),(25,9),(27,17),(24,26),(17,29),(9,26),(6,19)],'cb9e6d')
        c.poly([(10,10),(24,11),(25,18),(22,25),(15,26),(10,23),(8,16)],'e0b985')
        c.rect(26,16,3,5,'d2a373');c.rect(21,16,2,3,'3e4939');c.rect(23,22,3,2,'c58a69')
        c.poly([(3,14),(5,5),(13,1),(23,3),(29,9),(27,13),(18,9),(16,14),(10,11),(7,18)],'5b4a34')
        c.line(7,7,16,4,'886b45',2)
        if girl:c.rect(5,18,5,3,'b78b6a');c.rect(6,17,3,5,'cba17a')
        c.save('head_'+suffix)
        c=Canvas(28,32)
        col='a27965' if girl else '547b77';light='c89c7c' if girl else '83a395'
        c.poly([(5,2),(12,0),(17,0),(23,3),(26,11),(22,14),(22,29),(5,29),(5,14),(1,12)],'384e43')
        c.poly([(6,3),(12,2),(16,2),(22,4),(23,11),(20,14),(21,27),(6,27),(7,13),(3,11)],col)
        c.line(7,5,8,24,light,2);c.rect(11,3,7,3,'d3b081');c.rect(12,6,4,2,'b99e76')
        c.rect(6,26,15,3,'866f4b');c.rect(13,26,3,2,'cfb97f')
        # Satchel strap and pocket.
        c.line(20,4,8,26,'c1a06b',2);c.rect(15,18,8,8,'554f37');c.rect(16,18,7,3,'a48b58')
        c.save('body_'+suffix)
        c=Canvas(10,28)
        c.poly([(2,0),(8,1),(9,14),(7,25),(3,26),(1,13)],'6c795a')
        c.rect(3,2,3,15,col);c.rect(2,16,6,8,'cba272');c.rect(3,17,3,6,'e0b784');c.save('arm_'+suffix)
    c=Canvas(14,28)
    c.poly([(2,0),(10,0),(10,21),(13,23),(13,27),(1,27),(1,20)],'394e43')
    c.rect(3,1,4,18,'687866');c.rect(2,20,8,6,'634e34');c.rect(2,25,11,2,'3d4433');c.rect(8,22,4,2,'92764c');c.save('leg')
    c=Canvas(32,18);c.poly([(7,0),(24,0),(31,16),(1,16)],'805f54');c.poly([(10,1),(23,1),(27,14),(6,14)],'ad8470');c.rect(4,14,26,2,'c49b7d');c.save('skirt')

def town_building(kind):
    r=random.Random(517+len(kind));c=Canvas(256,248)
    # Roof silhouette, board siding and stone footing. Counter and resident are separate layers.
    wall={'market':'a69770','clinic':'c4b88c','workshop':'9a8c63'}[kind]
    c.rect(44,104,168,131,'484c39')
    for y in range(107,233,9):
        c.rect(48,y,160,8,wall);c.rect(48,y+7,160,1,'847b58')
        c.rect(50,y,156,1,'cbb88b')
        for j in range(5):c.rect(r.randrange(51,191),y+4,r.randrange(3,16),1,'98865e')
    c.rect(40,234,176,10,'5b5841')
    for x in range(42,213,19):c.rect(x,235,17,6,r.choice(['b4a67b','928e6b','a49b72']))
    for x in [44,205]:c.rect(x,103,7,132,'61543b');c.rect(x+1,107,2,123,'a18858')
    roof=[(19,105),(121,30),(139,30),(238,105),(232,116),(128,49),(25,116)]
    c.poly(roof,'454b38');c.poly([(31,104),(128,38),(226,104)],'777954' if kind=='clinic' else '8d7853')
    for y in range(47,105,7):
        w=(y-38)*1.48;c.rect(128-w,y,w*2,1,'575c40')
        for x in range(int(130-w),int(127+w),11):
            c.rect(x+(4 if y//7%2 else 0),y+1,1,5,'636548');c.rect(x+2,y+2,6,1,'b4a16d')
    c.line(23,108,128,34,'c3ac79',3);c.line(130,34,234,108,'b19b6c',3)
    c.rect(55,112,146,85,'535b42')
    # Window shelves, supplies and hand tools behind the resident.
    for xx in [60,166]:
        c.rect(xx,121,30,55,'414d3a');c.rect(xx+3,124,24,48,'7c8560')
        for yy in [143,169]:c.rect(xx,yy,30,4,'b69c69')
        for j in range(3):
            bx=xx+4+j*8;by=137 if j%2 else 164
            c.rect(bx,by-9,5,10,'c9ba8a' if kind!='clinic' else '819b7d');c.rect(bx+1,by-11,3,2,'514f36')
    if kind=='clinic':
        c.ellipse(111,67,34,34,'c8b786');c.ellipse(115,71,26,26,'54745d')
        c.rect(125,76,6,16,'e0d4aa');c.rect(120,81,16,6,'e0d4aa')
        c.rect(57,197,33,33,'706344');c.ellipse(53,179,41,24,'637c49')
        for i in range(16):c.rect(58+r.randrange(28),179+r.randrange(16),3,3,'9aaa64')
    elif kind=='workshop':
        c.rect(108,68,39,28,'615b3d');c.rect(112,72,31,20,'c8b486')
        c.line(117,88,136,76,'61725c',3);c.line(117,77,136,88,'61725c',3)
        c.rect(96,120,62,38,'927e53')
        for x in range(101,155,7):
            for y in range(124,156,7):c.dot(x,y,'615a3d')
        c.line(106,127,110,151,'4e5941',3);c.rect(103,125,12,4,'a5ac83')
        c.line(144,128,137,151,'c1a36d',3);c.rect(140,125,13,6,'666e51')
    else:
        c.ellipse(114,69,29,27,'c7b180');c.poly([(119,89),(120,78),(137,78),(139,89)],'6a7c50')
        c.line(122,77,135,77,'80663f',2);c.rect(125,73,8,3,'d4bd85')
    # Stripe canopy with scalloped hem, wood brackets and a blank physical name board.
    if kind!='clinic':
        canopy='a47754' if kind=='market' else '667d62'
        c.poly([(44,105),(211,105),(227,130),(29,130)],'4b513b')
        for i in range(12):
            x=32+i*16
            c.poly([(44+i*14,107),(58+i*14,107),(x+16,128),(x,128)],canopy if i%2 else 'd4bf8e')
            c.rect(x,129,16,5,canopy if i%2 else 'c7b382');c.ellipse(x,128,16,9,canopy if i%2 else 'c7b382')
        plaque_x,plaque_w=(90,78) if kind=='workshop' else (102,54)
        c.rect(plaque_x,100,plaque_w,15,'5a5137');c.rect(plaque_x+3,102,plaque_w-6,11,'dcc89a')
    else:
        c.rect(102,105,54,17,'5b563b');c.rect(105,108,48,11,'e2d0a0')
    c.save('town_'+kind+'_back')
    roof=Canvas(256,248);cut=123 if kind=='clinic' else 140
    roof.p[:cut*256]=c.p[:cut*256];roof.save('town_'+kind+'_roof')
    c=Canvas(256,84)
    c.rect(41,14,174,57,'514b35');c.rect(43,15,170,53,'8c7049')
    for x in range(45,212,14):
        c.rect(x,17,12,49,'a78b59');c.rect(x+1,19,2,44,'bca16c');c.rect(x+11,18,1,47,'79633f')
    c.rect(35,9,186,8,'c0a274');c.rect(38,17,180,3,'67553a');c.rect(40,66,176,5,'65563c')
    for x in [49,201]:c.rect(x,22,4,39,'5d5d3f');c.rect(x+1,23,1,36,'99956b')
    if kind=='market':
        for x,col in [(61,'bd9162'),(77,'8a9a58'),(160,'a3b07d'),(181,'c8ae6a')]:
            c.ellipse(x,1,14,10,col);c.rect(x-2,9,18,3,'66583b')
        c.rect(105,30,48,23,'c8b786');c.rect(110,35,38,2,'94865e');c.rect(110,41,27,2,'94865e')
        c.poly([(116,51),(128,44),(139,51)],'8a9762')
    elif kind=='clinic':
        c.rect(111,24,36,32,'506f57');c.rect(126,28,6,24,'dfd3aa');c.rect(117,37,24,6,'dfd3aa')
        for x in [65,175]:c.rect(x,0,9,11,'6e8b73');c.rect(x+2,-2,5,3,'c3b17c');c.rect(x+2,4,5,4,'d6c595')
    else:
        c.rect(104,26,51,27,'56684a');c.line(115,46,143,31,'c0ab7c',4);c.rect(137,28,11,8,'939d7b')
        c.rect(65,0,24,9,'b09b67');c.rect(166,0,29,9,'b09b67')
        for x in range(66,85,5):c.rect(x,2,2,4,'756340')
    c.save('town_'+kind+'_front')

def resident(role,blink=False):
    c=Canvas(44,96)
    shirt={'merchant':'c3b58e','healer':'bfc5a0','carpenter':'a17653'}[role]
    apron={'merchant':'6e8056','healer':'7b927b','carpenter':'677960'}[role]
    skin='d3af7f' if role!='carpenter' else 'b99267'
    c.rect(12,70,8,22,'4a5d49');c.rect(25,70,8,22,'4a5d49');c.rect(10,88,12,6,'574c35');c.rect(24,88,13,6,'574c35')
    c.poly([(10,35),(18,31),(27,31),(35,36),(38,61),(32,69),(11,69),(6,60)],'3d5140')
    c.poly([(11,37),(19,34),(27,34),(33,38),(35,60),(30,67),(13,67),(9,59)],shirt)
    c.rect(13,44,18,30,apron);c.rect(14,68,17,3,'9b8b60');c.rect(21,68,5,4,'c4b27b')
    c.rect(7,43,6,17,shirt);c.rect(32,43,6,17,shirt);c.rect(7,59,5,10,skin);c.rect(33,59,5,10,skin)
    c.rect(19,27,8,10,skin);c.ellipse(10,6,25,29,'514531');c.ellipse(13,10,21,24,skin)
    c.ellipse(15,10,15,18,'dfbb8d');c.rect(32,19,3,6,skin)
    if role=='merchant':
        c.poly([(7,17),(9,5),(17,1),(29,4),(36,14),(30,17),(20,9),(13,20)],'b39761')
        c.line(11,7,22,4,'dbc28b',2);c.rect(10,19,4,18,'615137');c.rect(10,31,4,3,'c3aa70')
        c.rect(14,37,3,27,'9ea174');c.rect(28,37,3,27,'9ea174')
    elif role=='healer':
        c.ellipse(5,4,12,13,'a5aa8c');c.poly([(10,15),(11,5),(22,3),(32,9),(32,16),(25,10),(16,12),(12,23)],'aeb499')
        c.line(18,19,32,19,'58664d');c.rect(18,18,5,5,'5f725c');c.rect(26,18,5,5,'5f725c');c.rect(19,19,3,2,'b5c7a1');c.rect(27,19,3,2,'b5c7a1')
        c.line(17,38,20,52,'e0d9ae',2);c.line(29,38,25,52,'e0d9ae',2);c.rect(22,51,4,8,'52664d')
    else:
        c.poly([(10,13),(11,5),(19,2),(31,5),(34,13)],'5b5339');c.rect(7,11,31,5,'b7a277');c.rect(12,6,20,5,'a38d60')
        c.poly([(14,25),(18,28),(30,25),(29,32),(21,36),(15,31)],'6a5338')
        c.rect(14,40,4,21,'a1ac7e');c.rect(28,40,3,21,'a1ac7e');c.rect(14,59,17,8,'66583a');c.rect(16,59,3,13,'c2ab75')
    if blink:c.line(26,20,29,20,'454f38')
    elif role!='healer':c.rect(27,18,2,3,'3b4d38')
    c.rect(28,26,3,1,'a77b57')
    c.save('npc_'+role+('_blink' if blink else ''))

def village_bunting():
    palettes = [
        ('764d42', 'b46d54', 'd28f6d', 'e7b28b'),
        ('3f6665', '5b9189', '7cac99', 'c5d3a8'),
        ('80643d', 'bb9656', 'd7b871', 'f0d9a0'),
        ('54664c', '789367', '9cb47f', 'd0d3a6'),
    ]
    for name, left, right, colours in [
        ('bunting', 52, 5, [0, 1, 2, 0, 3, 2]),
        ('bunting_east', 5, 52, [1, 2, 0, 3, 1, 0]),
    ]:
        c = Canvas(192, 84)

        def rope_y(x):
            t = x / (c.w - 1)
            return round(left + (right - left) * t + 13 * 4 * t * (1 - t))

        for x in range(c.w - 1):
            y, next_y = rope_y(x), rope_y(x + 1)
            c.line(x, y + 1, x + 1, next_y + 1, '57513c')
            c.line(x, y, x + 1, next_y, '88734d')
        for x in range(2, c.w - 1, 3):
            c.dot(x, rope_y(x), 'b6a170')

        for i, x in enumerate([32, 58, 83, 108, 133, 158]):
            edge, fabric, lit, thread = palettes[colours[i]]
            y = max(rope_y(x - 5), rope_y(x + 5)) + 4
            drift = 2 + i % 3
            left_tip, right_tip = x - 7, x + 8
            # Alternating pennants and swallowtails, with a shaded fold and
            # stitched hems. Two tabs carry each flag independently.
            if i % 2:
                hem = [(right_tip + drift, y + 18), (x + drift, y + 14), (left_tip + drift, y + 19)]
            else:
                hem = [(x + drift + 1, y + 21)]
            c.poly([(left_tip, y), (right_tip, y + 1), *hem], edge)
            if i % 2:
                inner_hem = [(right_tip + drift - 2, y + 16), (x + drift, y + 13), (left_tip + drift + 1, y + 17)]
            else:
                inner_hem = [(x + drift + 1, y + 18)]
            c.poly([(left_tip + 1, y + 1), (right_tip - 1, y + 2), *inner_hem], fabric)
            c.poly([(left_tip + 1, y + 1), (x + 1, y + 2), (x + drift + 1, y + 15),
                    (x - 2 + drift, y + 11)], lit)
            c.line(left_tip + 2, y + 3, right_tip - 2, y + 4, thread)
            for stitch in range(left_tip + 2, right_tip - 1, 3):
                c.dot(stitch, y + 2, edge)
            c.poly([(x + 1, y + 6), (x + 4, y + 9), (x + 2, y + 12), (x - 1, y + 9)], thread)
            c.dot(x + 1, y + 9, lit)
            for tie in (x - 5, x + 5):
                anchor_y = rope_y(tie)
                c.rect(tie - 1, anchor_y - 1, 3, y + 3 - anchor_y, edge)
                c.rect(tie, anchor_y - 1, 1, y + 2 - anchor_y, thread)
                c.dot(tie + 1, anchor_y, lit)
        c.save(name)

    c = Canvas(11, 11)
    c.ellipse(1, 1, 9, 9, '514d3c')
    c.ellipse(2, 2, 7, 7, 'a38958')
    c.ellipse(3, 2, 5, 5, 'cfb180')
    c.ellipse(3, 4, 5, 4, '514d3c')
    c.line(2, 6, 8, 4, '8d734b', 2)
    c.line(3, 5, 7, 4, 'd3b27a')
    c.save('bunting_fastener')


def coastal_props():
    environment_props()
    c=Canvas(128,76);c.rect(59,27,8,48,'776343');c.rect(60,30,2,44,'ac915f')
    c.poly([(2,7),(115,7),(126,21),(115,35),(2,35)],'6b5a3e');c.poly([(4,8),(113,8),(122,21),(113,32),(4,32)],'d3bb87')
    c.rect(7,11,104,1,'ecdaa9');c.rect(7,29,106,1,'a38b59')
    for x in [10,107]:c.rect(x,17,2,2,'887448')
    c.save('routesign')
    village_bunting()
    pier()

def coast_landscape():
    r=random.Random(904);c=Canvas(740,360)
    for y in range(360):
        if y<164:
            t=y/164;col=tuple(round(a*(1-t)+b*t) for a,b in zip((214,222,198),(229,226,187)))
        else:
            t=(y-164)/196;col=tuple(round(a*(1-t)+b*t) for a,b in zip((130,168,159),(79,134,128)))
        c.rect(0,y,740,1,col)
    for x,y,w in [(10,47,106),(179,75,122),(420,31,149)]:c.ellipse(x,y,w,5,'ece7c9')
    c.save('coast_sky')
    c.rect(0,0,740,164,(0,0,0,0))
    c.poly([(0,166),(34,149),(65,151),(106,139),(156,159),(195,169)],'9fb9a5')
    c.poly([(300,167),(351,149),(397,144),(446,160),(480,168)],'a8bdac')
    for i in range(1700):
        x=r.randrange(740);y=r.randrange(168,356)
        c.rect(x,y,r.randrange(2,17),1,r.choice(['85ada0','97b9a6','b1c8af','6d9e93','78a599']))
    for j in range(10):
        x=r.randrange(0,550);y=190+j*16
        c.rect(x,y,r.randrange(20,75),1,'c5d2b5');c.rect(x+8,y+2,17,1,'a9c3ab')
    # Wind-shaped headland closes the sea naturally into the woodland on the right.
    c.poly([(520,360),(566,250),(607,225),(625,165),(664,136),(700,146),(740,117),(740,360)],'647e62')
    c.poly([(559,289),(604,230),(632,169),(665,145),(702,151),(740,126),(740,360)],'8b9674')
    c.poly([(573,274),(609,240),(632,184),(641,205),(627,286),(661,360),(547,360)],'a9ad8a')
    for i in range(220):
        x=r.randrange(627,740);y=r.randrange(168,335);c.rect(x,y,r.randrange(3,13),2,r.choice(['6c845d','899768','9ba476']))
    for x in range(641,742,17):pine(c,x,169,r.randrange(23,54),'5f7d62')
    # Small gull silhouettes.
    for x,y in [(264,81),(283,73),(461,108)]:
        c.line(x-5,y+1,x,y-1,'748a77');c.line(x,y-1,x+5,y+1,'748a77')
    c.save('coast_landscape')
    beach_sand()
    c=Canvas(128,28)
    for i in range(18):
        x=r.randrange(115);y=r.randrange(20);c.rect(x,y,r.randrange(4,14),1,'c5d6bb');c.rect(x+2,y+2,6,1,'94bbaa')
    c.save('wave_foam')
    village_cobbles()

def illustrated_child(c,x,foot,scale,girl):
    suffix='girl' if girl else 'boy'
    def part(key,dx,dy,w,h):c.blit(key,x+dx*scale,foot+dy*scale,w*scale,h*scale)
    c.ellipse(x-18*scale,foot-3*scale,38*scale,5*scale,'596d49')
    part('leg',-11,-20,14,20);part('leg',1,-20,14,20)
    part('arm_'+suffix,-18,-51,10,28);part('body_'+suffix,-14,-50,28,32)
    if girl:part('skirt',-16,-32,32,18)
    part('arm_'+suffix,11,-51,10,28);part('head_'+suffix,-24,-86,48,54)

def healthy_mother():
    supplied = OUT / 'mom_full.png'
    if supplied.exists():
        loader = runpy.run_path(str(Path(__file__).with_name('Character-Sheet-Art.py')))
        return loader['load_rgba'](Canvas, supplied)
    c=Canvas(60,112)
    c.rect(18,92,9,17,'4e5c43');c.rect(34,92,9,17,'4e5c43')
    c.rect(16,106,13,5,'5b4e36');c.rect(32,106,14,5,'5b4e36')
    c.poly([(19,38),(39,38),(47,91),(12,91)],'4c6347');c.poly([(21,41),(37,41),(43,89),(17,89)],'8a9b72')
    c.poly([(24,45),(36,45),(41,83),(20,83)],'c6bc90');c.rect(22,58,17,4,'a69d72')
    c.rect(12,43,8,32,'9da884');c.rect(40,43,8,32,'9da884');c.rect(13,73,7,13,'d1aa7c');c.rect(41,73,7,13,'d1aa7c')
    c.rect(24,28,12,15,'c69e70');c.ellipse(15,3,31,39,'594b35');c.ellipse(20,9,25,29,'d4ae7d')
    c.ellipse(23,10,18,23,'e0bd8e');c.poly([(14,32),(16,10),(25,2),(39,6),(46,16),(35,12),(25,15),(21,34)],'665138')
    c.rect(36,20,2,3,'48543d');c.rect(39,26,5,3,'c39573');c.line(33,31,39,31,'9c7352')
    return c

def menu_art(presentation_only=False):
    backdrop='world_landscape' if 'world_landscape' in ILLUSTRATIONS else 'landscape'
    title_crop=(920,0,849,336) if backdrop=='world_landscape' else (300,0,849,336)
    choice_crop=(1254,0,682,336) if backdrop=='world_landscape' else (580,0,682,336)
    ending_crop=(1198,0,672,336) if backdrop=='world_landscape' else (420,0,672,336)
    def sky_crop(crop):
        if ILLUSTRATIONS['landscape_sky'].w == 3072:
            x, _, width, _ = crop
            return x, 96, width, 336
        x, _, width, _ = crop
        return x - 620, 0, width, 336

    # Keep the sky and the foreground apart so the sun and moon can pass behind the ridge.
    sky=Canvas(960,540,'d8dfbf');sky.blit('landscape_sky_clear',0,0,960,400,sky_crop(title_crop));sky.save('menu_title_sky')
    clouds=Canvas(960,540);clouds.blit('landscape_clouds',0,0,960,400,sky_crop(title_crop));clouds.save('menu_title_clouds')
    c=Canvas(960,540);c.blit(backdrop,0,44,960,340,title_crop);c.blit('ground',0,330,960,240)
    c.blit('tree0',385,68,220,303);c.blit('tree1',808,23,255,351)
    # The foundation and pots sit on the grass above the lane. Darken the
    # underlying ground just at the contact points to keep its texture visible.
    shadow=Canvas(960,540)
    shadow.ellipse(561,374,326,9,(56,47,37,65));shadow.ellipse(580,373,284,6,(56,47,37,108))
    shadow.ellipse(543,373,27,5,(56,47,37,85));shadow.ellipse(874,373,27,5,(56,47,37,85))
    shadow.ellipse(702,457,30,6,(52,45,39,101))
    c.blit(shadow,0,0,960,540);c.blit('house1',535,131,384,256)
    for plant, x, y, w in [('wild_daisies', 311, 346, 55), ('fern', 490, 349, 48),
                           ('coastal_heather', 904, 346, 56)]:
        c.blit(plant, x, y, w, round(w * .625))
    c.blit('pot',539,326,37,52);c.blit('pot',872,326,37,52)
    c.blit('tree0',-150,3,410,564);c.blit('coastal_heather',206,473,69,43)
    c.save('menu_title_foreground')
    poster=Canvas(960,540);poster.blit(sky,0,0,960,540);poster.blit(clouds,0,0,960,540);poster.blit(c,0,0,960,540)
    illustrated_child(poster,717,460,1.25,False)
    poster.save('menu_landscape')
    for girl in [False,True]:
        c=Canvas(416,226,'d8dfbc');c.blit('landscape_sky',0,0,416,205,sky_crop(choice_crop));c.blit(backdrop,0,0,416,205,choice_crop);c.blit('ground',0,167,416,100)
        c.blit('wild_daisies',61,167,44,27);c.blit('fern',315,168,38,24)
        illustrated_child(c,208,216,2.12,girl)
        c.save('menu_choice_girl' if girl else 'menu_choice_boy')
    if presentation_only:
        return
    for girl in [False,True]:
        c=Canvas(436,354,'d8dfbc');c.blit('landscape_sky',0,0,436,218,sky_crop(ending_crop));c.blit(backdrop,0,0,436,218,ending_crop);c.blit('ground',0,204,436,170)
        c.blit('tree0',-55,11,151,208);c.blit('tree1',349,8,151,208)
        c.blit('house2',63,51,310,207);c.blit('wild_daisies',12,250,55,35);c.blit('coastal_heather',363,254,55,35)
        c.blit('pot',80,224,38,51);c.blit('pot',320,224,38,51)
        mother = healthy_mother()
        c.blit(mother,248,207,round(121*mother.w/mother.h),121)
        illustrated_child(c,209,331,1.10,girl)
        c.save('menu_victory_girl' if girl else 'menu_victory_boy')
    c=Canvas(436,354,'a9b8a1');c.blit('landscape_sky',0,0,436,218,sky_crop(ending_crop));c.blit(backdrop,0,0,436,218,ending_crop);c.blit('ground',0,204,436,170)
    c.blit('tree0',-55,11,151,208);c.blit('tree1',349,8,151,208)
    c.blit('house0',63,51,310,207);c.blit('wild_daisies',12,250,55,35);c.blit('coastal_heather',363,254,55,35)
    c.p=[(int(col[0]*.64),int(col[1]*.77),min(255,int(col[2]*.88)+12),col[3]) for col in c.p]
    for x,y in [(30,22),(99,37),(184,13),(320,31),(410,16)]:c.rect(x,y,1,1,'d7dfc3')
    c.save('menu_defeat')
    for girl in (False,True):
        ending=Canvas(c.w,c.h);ending.p=list(c.p)
        illustrated_child(ending,209,331,1.10,girl)
        ending.save('menu_defeat_girl' if girl else 'menu_defeat_boy')

def ui():
    r=random.Random(11)
    for name,base,edge in [('paper',(237,225,192),'968b68'),('inkpanel',(43,60,48),'87916c')]:
        c=Canvas(128,96,base)
        for i in range(2000):
            x=r.randrange(2,126);y=r.randrange(2,94);d=r.choice([-3,-2,2,3]);c.dot(x,y,tuple(max(0,min(255,b+d)) for b in base))
        c.rect(1,1,126,1,edge);c.rect(1,94,126,1,edge);c.rect(1,1,1,94,edge);c.rect(126,1,1,94,edge)
        c.save(name)
    draw_icons(Canvas)

# Keep the character source editable and shared by gameplay and menu art.
import runpy
draw_icons = runpy.run_path(str(Path(__file__).with_name('Interface-Icons.py')))['draw_icons']
runpy.run_path(str(Path(__file__).with_name('Character-Art.py')))['install'](globals())
character_sheet = runpy.run_path(str(Path(__file__).with_name('Character-Sheet-Art.py')))
character_sheet['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Building-Art.py')))['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Environment-Props-Art.py')))['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Garden-Art.py')))['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Tree-Art.py')))['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Ground-Art.py')))['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Pier-Art.py')))['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Sky-Art.py')))['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Shore-Wave-Art.py')))['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Wildflower-Art.py')))['install'](globals())
runpy.run_path(str(Path(__file__).with_name('Landscape-Art.py')))['install'](globals())

def bank_icons():
    runpy.run_path(str(Path(__file__).with_name('Bank-Icons.py')))['create'](globals())

def bank_art():
    bank_icons()
    runpy.run_path(str(Path(__file__).with_name('Bank-Art.py')))['create'](globals())

if __name__=='__main__':
    import sys
    if '--home-interior-only' in sys.argv:
        home_interior()
        sys.exit(0)
    if '--bank-icons-only' in sys.argv:
        bank_icons()
        sys.exit(0)
    if '--bank-only' in sys.argv:
        bank_art()
        print('Generated the village bank, lobby and furnishings.')
        sys.exit(0)
    if '--menu-presentation-only' in sys.argv:
        for key in ('world_landscape', 'landscape_sky_clear', 'landscape_clouds', 'landscape_sky', 'ground',
                    'tree0', 'tree1', 'house1', 'wild_daisies', 'fern', 'coastal_heather', 'pot'):
            ILLUSTRATIONS[key] = character_sheet['load_rgba'](Canvas, OUT / (key + '.png'))
        menu_art(presentation_only=True)
        print('Generated the layered title scene and both character selection illustrations.')
        sys.exit(0)
    if '--icons-only' in sys.argv:
        draw_icons(Canvas)
        print('Generated the shared interface icons.')
        sys.exit(0)
    if '--celestial-only' in sys.argv:
        celestial_discs()
        print('Generated the sun and moon sprites.')
        sys.exit(0)
    if '--sky-only' in sys.argv:
        coastal_sky()
        print('Generated the clear sky, transparent cloud layer and composited menu sky.')
        sys.exit(0)
    if '--living-shore-only' in sys.argv:
        coastal_sky()
        outdoor_landscape(animate_shore=True)
        boat_wake()
        fern()
        print('Generated the sky, mountains, surf cels, boat wake and three ground plants.')
        sys.exit(0)
    if '--overworld-finish-only' in sys.argv:
        outdoor_landscape()
        ground()
        beach_sand()
        village_cobbles()
        beach_props()
        pier()
        print('Generated distant woodland, terrain, beach props and pier.')
        sys.exit(0)
    if '--landscape-only' in sys.argv:
        outdoor_landscape();forest_verge()
        print('Generated the continuous shoreline, wooded headland and forest verge.')
        sys.exit(0)
    if '--bunting-only' in sys.argv:
        village_bunting()
        print('Generated both tied flag garlands and their building fasteners.')
        sys.exit(0)
    if '--trees-only' in sys.argv:
        tree(42);tree(43);owl_perch()
        print('Generated the restored rounded oak shapes with current foliage lighting, bark and grounded roots.')
        sys.exit(0)
    if '--garden-only' in sys.argv:
        garden_props();forest_logs()
        print('Generated detailed garden bench, two fence variants and grounded forest timber.')
        sys.exit(0)
    if '--environment-props-only' in sys.argv:
        environment_props()
        print('Generated detailed workboat, fish hamper, cask, shipping crate and forest log pile.')
        sys.exit(0)
    if '--workshop-only' in sys.argv:
        town_building('workshop')
        print('Generated detailed workshop layers and its supported hours sign.')
        sys.exit(0)
    if '--clinic-only' in sys.argv:
        town_building('clinic')
        print('Generated detailed clinic layers and its mounted hours board.')
        sys.exit(0)
    if '--market-only' in sys.argv:
        town_building('market')
        print('Generated textured market layers and its centred hours board.')
        sys.exit(0)
    if '--houses-only' in sys.argv:
        for level in range(3):
            house(level)
        print('Generated all three family home exteriors.')
        sys.exit(0)
    if '--buildings-only' in sys.argv:
        for level in range(3):house(level)
        for kind in ['market','clinic','workshop']:town_building(kind)
        bank_art()
        print('Generated three structural home stages and four distinct businesses.')
        sys.exit(0)
    landscape();celestial_discs();outdoor_landscape(animate_shore=True);forest_verge();ground();boat_wake()
    for level in range(3):house(level)
    tree(42);tree(43);owl_perch();fern();garden_props();pot();home_interior();mother_icon();child();ui()
    for kind in ['market','clinic','workshop']:town_building(kind)
    bank_art()
    for role in ['merchant','healer','carpenter']:
        resident(role);resident(role,True)
    coastal_props();coast_landscape();menu_art()
    character_sheet['export_presentation'](globals())
    if (Path(__file__).parent/'SourceArt/FamilyNPC/Adult chibi NPC animation atlas.png').exists():
        runpy.run_path(str(Path(__file__).with_name('Prepare-Family-NPC-Art.py')))
    print(f'Generated {len(list(OUT.glob("*.png")))} original coastal illustrations in {OUT}')
