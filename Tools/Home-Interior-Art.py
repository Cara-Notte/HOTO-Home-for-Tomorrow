"""Family cottage sprites. Run Generate-Coastal-Art.py --home-interior-only.

Warm pine, sea-green cloth and ochre brass follow the village palette.
Each repair preserves the family portrait and the quilt's eight-point star.
"""
import math
import random

INK = '47382f'
BRASS = 'dbab63'
CREAM = 'ffe1a0'
WOODS = (('514032','73523d','976d4c','bc9365','dbb782'),
         ('543b2c','825636','ad7848','d6a262','edc584'),
         ('462f2b','6d4133','965539','c38351','e4af6b'))
CLOTH = (('3e5048','546c60','758975','94a287','c7c396'),
         ('304940','44685e','5b8879','78a18b','b2c7a0'),
         ('293e3d','345653','427a72','62988a','9bc0a2'))


def shade(col, delta):
    return tuple(max(0, min(255, int(col[i:i+2], 16) + delta)) for i in (0, 2, 4))


def path(c, points, color, width=1):
    for a, b in zip(points, points[1:]):
        c.line(*a, *b, color, width)


def grain(c, x, y, w, h, base, seed, vertical=False, strength=16):
    r = random.Random(seed)
    c.rect(x, y, w, h, base)
    for _ in range(w*h//24):
        a, b = r.randrange(w), r.randrange(h)
        length = r.choice([1, 2, 3, 5, 8, 12, 19])
        color = shade(base, r.choice([-strength, -8, 7, strength]))
        c.rect(x+a, y+b, 1 if vertical else min(w-a,length), min(h-b,length) if vertical else 1, color)


def timber(c, x, y, w, h, wood, vertical=False):
    c.rect(x,y,w,h,wood[0])
    grain(c,x+1,y+1,w-2,h-2,wood[2],x*113+y,vertical,25)
    c.rect(x+1,y+1,w-2,1,wood[4])
    c.rect(x+1,y+2,1,h-3,wood[3])
    c.rect(x+w-3,y+2,2,h-3,wood[1])
    c.rect(x+2,y+h-3,w-3,2,wood[1])


def nail(c,x,y):
    c.rect(x,y,2,2,INK)
    c.dot(x,y,'c1b393')


def star(c,x,y,r,color):
    # Small stitched motifs need a continuous fill at gameplay resolution.
    if r <= 6:
        for dy in range(1-r, r):
            half = r-1-abs(dy)
            c.rect(x-half,y+dy,2*half+1,1,color)
        return
    points = []
    for i in range(16):
        radius = r*(1, .44, .87, .44)[i%4]
        points.append((x+radius*math.cos(i*math.pi/8), y+radius*math.sin(i*math.pi/8)))
    c.poly(points,color)


def crack(c,x,y,length):
    p = [(x,y),(x+length*.27,y+1),(x+length*.34,y+4),
         (x+length*.6,y+3),(x+length*.72,y+7),(x+length,y+6)]
    path(c,[(a,b+1) for a,b in p],'c29f71')
    path(c,p,'574535')
    c.line(*p[2],x+length*.24,y+8,'70513b')


def split_wood(c,x,y,w,depth,base):
    # Follow the grain, separating the torn fibres from the recessed inner edge.
    r = random.Random(x*57+y)
    knots = [r.choice((-1,0,0,1)) for _ in range(w//6+2)]
    for i in range(w):
        u = i/w
        k = i//6
        drift = round(knots[k]+(knots[k+1]-knots[k])*(i%6)/6)
        swell = max(0,1-abs(u-.54)*2)
        top = y+drift-round(depth*.36*swell)
        h = round(depth*swell*(.87+.13*math.sin(i*.4)))
        c.dot(x+i,top-1,shade(base,-18))
        c.rect(x+i,top,1,1+h,shade(base,-49))
        if h>1:
            c.rect(x+i,top+1,1,h-1,shade(base,-36))
            if i%9<6: c.dot(x+i,top+h-1,shade(base,-25))
        c.dot(x+i,top+h+1,shade(base,29 if h else 12))
    for a,d in ((w//3,-1),(w*2//3,1)):
        start = y+d*(depth//3+1)
        tip = x+a+d*r.randint(8,16)
        c.line(x+a,start,tip,start+d*2,shade(base,-27))
        c.line(x+a,start+1,(x+a+tip)//2,start+d+1,shade(base,24))


def brace(c,x,y,w,dy,wood):
    # Paint in board coordinates so grain, split ends and nail heads share the slope.
    def point(u,v):
        return x+u,y+round(dy*u/w)+v
    for i in range(w):
        a,b = point(i,0)
        top = 1 if i in (0,1,w-1,w-2) else 0
        bottom = 14 if i in (0,w-1) else 15
        c.rect(a,b+top,1,bottom-top,wood[0])
        if 0<i<w-1:
            c.rect(a,b+1,1,11,wood[2])
            c.rect(a,b+1,1,2,wood[3])
            c.dot(a,b+1,wood[4])
            c.rect(a,b+11,1,3,wood[1])
    r = random.Random(x+y)
    for _ in range(w//3):
        u,v = r.randrange(2,w-9),r.randrange(3,11)
        for i in range(u,min(w-2,u+r.randrange(3,18))):
            c.dot(*point(i,v),shade(wood[2],15 if v%2 else -16))
    for i in range(14):
        u = w//2+i-7
        width = round(2*math.sin(math.pi*i/13))
        c.dot(*point(u,6-width),wood[1])
        c.dot(*point(u,7+width),wood[3])
        if 4<i<10: c.dot(*point(u,6),wood[0])
    for i in range(10):
        c.dot(*point(i,9-i//6),wood[1])
        c.dot(*point(w-i-1,5+i//7),wood[1])
    for u in (7,w-8):
        a,b = point(u,7)
        c.rect(a-2,b-1,5,3,wood[0])
        c.rect(a-1,b-2,3,5,wood[0])
        c.rect(a-1,b-1,3,3,'898375')
        c.rect(a-1,b-1,2,1,'e3d8b3')
        c.dot(a+1,b+1,'625f55')


def window(c,level,wood,night=False):
    half = (52,57,66)[level]
    l, r = 330-half, 330+half
    c.rect(l-7,88,2*half+20,134,wood[1])
    timber(c,l-9,85,2*half+18,131,wood)
    c.rect(l-2,92,2*half+4,117,wood[0])
    # The mountains, pines and a glint of water through the glass.
    c.rect(l,94,2*half,112,'354663' if night else '9fc2be')
    c.rect(l,119,2*half,48,'586782' if night else 'bed4bd')
    for x,y,w in ((307,111,26),(316,108,11),(349,127,19)):
        c.rect(x,y,w,2,'586782' if night else 'e1e1bf')
    if night:
        for x,y in ((285,103),(307,113),(319,98),(337,117),(363,100),(372,111),(343,102)):
            c.rect(x,y,2,1,'e1dfc3')
            c.dot(x,y+1,'99b2bf')
        c.ellipse(291,101,13,13,'f4e4b3')
        c.ellipse(295,99,12,12,'354663')
    c.poly([(l,150),(304,126),(329,149),(356,121),(r,143),(r,193),(l,193)],'404f66' if night else '819f92')
    c.poly([(l,136),(322,163),(r,141),(r,192),(l,192)],'303f51' if night else '608475')
    c.rect(l,169,2*half,37,'445e70' if night else '86afa5')
    for i in range(10):
        c.rect(l+6+i*9,173+i*5%18,12,1,'82959b' if night else 'c1d4b9')
    pine = '243942' if night else '456857'
    for x,h in ((l+6,20),(l+14,26),(l+23,17),(r-20,21),(r-9,25)):
        for j in range(3):
            top = 202-h+j*5
            c.poly([(x,top),(x-4-j,top+10),(x+4+j,top+10)],pine)
        c.rect(x-1,202-h+12,2,h-8,pine)
    if not night:
        c.line(l+8,119,l+32,99,'d1e4cf',2)
        c.line(l+9,126,l+20,117,'d1e4cf')
    for x in ([330] if level < 2 else [309,351]):
        timber(c,x-3,92,6,116,wood,True)
    timber(c,l-2,144,r-l+4,6,wood)
    if not level:
        path(c,[(340,94),(351,107),(347,114),(356,125),(354,135)],'5e7466',2)
        path(c,[(347,114),(365,111),(371,102)],'6f8270')
        brace(c,l-5,177,r-l+10,-25,wood)
        brace(c,l-4,139,r-l+8,51,wood)
    timber(c,l-16,207,r-l+32,10,wood)
    cloth = CLOTH[level]
    c.rect(l-27,78,2*half+54,5,wood[0])
    c.rect(l-26,79,2*half+52,1,BRASS)
    for edge,d in ((l,-1),(r,1)):
        c.ellipse(edge+24*d-4,76,9,9,wood[0])
        c.ellipse(edge+24*d-3,77,6,6,BRASS)
        for i in range(4):
            c.rect(edge+(i*9-10)*d,77,3,10,wood[1])
            c.rect(edge+(i*9-10)*d,78,1,8,CREAM)
        for row in range(138):
            t = row/137
            pinch = 1-abs(t-.56)/.56
            a = round(-16+20*pinch)
            b = round(22-4*pinch)
            for u in range(a,b+1):
                if level==0 and row > (121 if d==-1 else 131) - ((u*3)%8) + u//3:
                    continue
                wave = (u-a)*4/(b+1-a)
                col = cloth[0] if u in (a,b) else cloth[(2,3,2,1,1)[int(wave*5)%5]]
                if row in (4,5,129,132): col = cloth[4]
                if 73<=row<80: col = (wood[0],BRASS,CREAM,BRASS,BRASS,wood[1],wood[0])[row-73]
                c.dot(edge+d*u,85+row,col)
        c.line(edge+7*d,163,edge+5*d,175,BRASS,2)
        c.ellipse(edge+5*d-2,173,5,6,'be854c')


def portrait(c,wood):
    # A keepsake of Mom cradling a newborn, common to both playable characters.
    path(c,[(116,99),(144,77),(172,99)],INK,2)
    nail(c,143,76)
    c.rect(107,99,81,89,'694c39')
    timber(c,103,94,81,89,wood)
    for inset,col in ((4,wood[1]),(5,wood[0]),(7,BRASS),(8,'f4d194'),(9,'77482f'),(10,'e6c58c')):
        c.rect(103+inset,94+inset,81-2*inset,89-2*inset,col)
    for dx in (-1,1):
        for dy in (-1,1):
            x,y = 143+dx*35,138+dy*39
            c.line(x,y,x+3*dx,y+3*dy,wood[0])
            nail(c,x-1,y-1)
            star(c,x-8*dx,y-8*dy,4,'a57340')
            c.dot(x-8*dx,y-8*dy,'fff0bc')
    for i,col in enumerate(('90603c','ffe3a3','624334','395650')):
        c.ellipse(114+i,105+i,59-i*2,67-i*2,col)

    # Paint the sitter and bundle inside the oval mat, including the lower edge.
    backing = c.p.copy()
    c.ellipse(118,109,51,59,'789483')
    c.ellipse(122,110,44,49,'a8b397')
    for x,y in ((154,118),(161,128),(158,124),(122,135)):
        star(c,x,y,2,'e8d5a0')
    # Chestnut waves with a lit crown and a loose strand against her cheek.
    hair = '532d29'
    c.ellipse(123,114,31,37,hair)
    c.ellipse(119,132,32,25,hair)
    c.ellipse(124,115,29,33,'813729')
    c.ellipse(121,132,24,19,'963e26')
    path(c,[(124,143),(128,136),(128,127),(132,120),(140,117),(147,119)],'be5d31',3)
    path(c,[(129,128),(133,121),(140,118)],'e7904b',2)
    path(c,[(122,146),(130,139),(132,131)],'642e26',2)
    # Shoulders, neckline and ivory collar.
    c.ellipse(119,141,43,32,'273f3a')
    c.ellipse(121,143,39,28,'47756b')
    c.ellipse(122,144,13,14,'699484')
    c.poly([(131,142),(138,140),(148,144),(141,151),(134,148)],'ffdfa7')
    c.poly([(134,135),(143,136),(143,145),(139,147),(134,143)],'d98855')
    c.ellipse(131,121,22,23,hair)
    c.ellipse(132,121,21,21,'e69961')
    c.ellipse(135,122,18,19,'ffd39b')
    c.ellipse(130,131,6,7,'ed9d68')
    c.ellipse(131,133,3,3,'b56144')
    c.dot(132,137,'ffebac')
    c.poly([(128,132),(132,119),(141,116),(150,119),(154,129),(149,126),
            (146,122),(142,127),(137,130),(134,135),(134,129)],'8d3b26')
    path(c,[(134,128),(140,124),(144,119)],'c85e2d',2)
    c.line(139,123,142,120,'f69953')
    path(c,[(148,121),(151,125),(153,133)],'b4562f',2)
    # A downturned gaze and small smile.
    c.line(138,130,141,129,'a45034')
    c.line(148,129,150,130,'a45034')
    path(c,[(137,132),(139,133),(142,133)],hair)
    c.rect(139,133,3,2,hair)
    c.dot(141,133,'ffda98')
    c.rect(148,132,3,2,hair)
    c.dot(150,132,'ffda98')
    c.rect(136,135,5,2,'f3936a')
    c.dot(146,135,'c7724d')
    c.line(143,138,146,138,'a54a38')
    c.dot(142,137,'a54a38')

    # A tiny sleeping face nestled in the hood of a wrapped blanket.
    c.ellipse(132,146,29,18,'4a4939')
    c.ellipse(144,136,20,20,'694331')
    c.ellipse(145,137,18,18,'fff0c3')
    c.ellipse(146,139,16,15,'cc7a54')
    c.ellipse(147,140,15,13,'ffcf93')
    c.ellipse(149,140,11,8,'ffdcab')
    path(c,[(151,141),(153,140),(155,141),(154,143),(153,143)],'a65534')
    for x in (148,156):
        c.line(x,146,x+3,146,'67352b')
        c.dot(x+3,145,'67352b')
        c.rect(x,148,3,2,'f59873')
    c.rect(153,149,2,1,'ad5844')
    c.ellipse(134,149,25,14,'efd498')
    c.poly([(140,150),(147,149),(158,155),(147,161),(138,157)],'fff0bb')
    c.poly([(134,155),(142,151),(150,160),(141,162)],'c8ae79')
    c.line(141,152,148,159,'fff0c3',2)
    path(c,[(144,160),(155,154),(162,150)],'849989',2)
    c.line(149,159,159,154,'fcebb8',2)
    # Mom's sleeve and fingers cradle the bundle.
    path(c,[(124,152),(131,161),(142,165),(153,162)],'304f46',7)
    path(c,[(124,150),(131,159),(141,163)],'608b78',5)
    c.line(135,157,139,163,'f3d59a',3)
    c.ellipse(139,157,13,6,'c67b4e')
    c.ellipse(139,157,12,4,'ffca8e')
    c.line(142,157,146,155,'ffce93',2)
    c.line(147,159,150,159,'df9468')
    for y in range(109,175):
        for x in range(117,170):
            if ((x-143)/26)**2+((y-138)/30)**2 >= 1:
                c.p[y*c.w+x] = backing[y*c.w+x]


def jar(c,x,base,w,h,col):
    y = base-h
    c.rect(x+2,y,w-4,h,INK)
    c.rect(x,y+6,w,h-8,INK)
    c.rect(x+2,y+6,w-4,h-8,col)
    c.rect(x+3,y+3,w-6,4,col)
    c.rect(x+2,y+1,w-4,3,'b98b55')
    c.rect(x+3,y+1,w-7,1,CREAM)
    c.rect(x+3,y+7,2,h-11,shade(col,42))
    c.rect(x+1,y+h-8,w-2,4,'dfc999')
    c.rect(x+w//2-1,y+h-8,3,3,'a06540')


def flowers(c,x,y,dry=False):
    for i in range(7):
        dx,dy = (i-3)*4,-14-(i*7)%13
        c.line(x,y,x+dx,y+dy,'485b3b',2)
        c.ellipse(x+dx-4,y+dy-2,8,5,'75834a' if not dry else '93774b')
        c.line(x+dx-2,y+dy-1,x+dx+2,y+dy,'acac60')
        if not dry and i%2:
            c.ellipse(x+dx-3,y+dy-5,6,6,'fff0bd')
            c.rect(x+dx-1,y+dy-3,3,3,'dfa144')


def pantry(c,level,wood):
    for x in (446,511):
        c.poly([(x,161),(x+16,161),(x,183)],wood[0])
        c.poly([(x+1,163),(x+12,163),(x+1,177)],wood[2])
    timber(c,434,154,102,10,wood)
    jar(c,441,154,15,23,'57766a')
    jar(c,458,154,17,31,'ae6041')
    if level: jar(c,478,154,14,20,'8a9b8a')
    flowers(c,511,139,not level)
    c.poly([(497,135),(525,135),(521,154),(501,154)],INK)
    c.poly([(499,137),(523,137),(519,152),(503,152)],'a65e42')
    c.rect(498,136,26,4,'d38951')
    c.rect(502,137,11,1,CREAM)
    for x in (473,493,515):
        c.rect(x-1,164,3,5,INK)
        c.rect(x,165,1,2,BRASS)
        c.rect(x-1,169,3,19,wood[0])
        c.rect(x,170,1,15,wood[3])
    c.ellipse(468,183,10,15,wood[0])
    c.ellipse(469,184,8,11,wood[3])
    c.ellipse(486,185,14,10,'364944')
    c.rect(487,186,11,2,'abb4a0')
    c.ellipse(503,182,24,25,'363c36')
    c.ellipse(505,184,20,21,'916044')
    c.ellipse(507,186,16,17,'bb7951')
    path(c,[(510,188),(508,191),(508,195)],'f2b275',2)
    if level==2:
        timber(c,435,95,99,8,wood)
        for i in range(6):
            h = 21+i*7%13
            x = 441+i*9
            c.rect(x,95-h,9,h,INK)
            c.rect(x+1,96-h,7,h-2,('627561','a4583a','976e42')[i%3])
            c.rect(x+1,99-h,7,2,BRASS)
            c.rect(x+1,89,7,1,CREAM)
        jar(c,501,95,18,26,'738b77')


def lamp(c,x,y,wood):
    timber(c,x-6,y-43,12,35,wood,True)
    path(c,[(x-3,y-19),(x-3,y-27),(x+3,y-27),(x+3,y-19)],INK,2)
    c.poly([(x-14,y-11),(x+14,y-11),(x+10,y+15),(x-10,y+15)],INK)
    c.poly([(x-11,y-10),(x+11,y-10),(x+7,y+12),(x-7,y+12)],'f5aa4b')
    c.ellipse(x-6,y-8,12,20,'ffda76')
    c.ellipse(x-3,y-6,6,16,'fff5ba')
    for d in (-1,1):
        c.line(x+d*8,y-10,x+d*6,y+12,'a56c36',2)
    c.poly([(x-16,y-10),(x-6,y-20),(x+6,y-20),(x+16,y-10)],INK)
    c.poly([(x-10,y-13),(x-5,y-18),(x+4,y-18),(x+10,y-13)],'a57040')
    for h,w in ((-12,32),(13,24),(18,10)):
        c.rect(x-w//2,y+h,w,5,INK)
        c.rect(x-w//2+1,y+h+1,w-2,2,BRASS)


def stone(c,x,y,w,h,level):
    base = ('877460','a18a6b','c2a27a')[level]
    delta = (x*71+y*47)%27-13
    c.rect(x,y,w,h,shade(base,delta))
    c.rect(x+1,y,w-2,1,shade(base,delta+36))
    c.rect(x,y+1,1,h-2,shade(base,delta+15))
    c.rect(x+1,y+h-1,w-1,1,shade(base,delta-26))
    c.rect(x+w-2,y+2,2,h-3,shade(base,delta-15))
    for i in range(w//4):
        c.rect(x+1+(x+i*7)%(w-4),y+2+(y+i*3)%(h-4),2,1,shade(base,delta+(-18 if i%2 else 20)))


def chimney(c,level):
    c.rect(552,38,64,236,INK)
    for i in range(17):
        y = 39+i*14
        for a,b in (((0,18),(18,44),(44,63)) if i%2 else ((0,30),(30,63))):
            stone(c,553+a,y,b-a-1,13,level)
    for y in (49,166):
        c.rect(546,y,76,12,INK)
        stone(c,547,y+1,74,9,level)
    if not level:
        crack(c,558,85,46)
        crack(c,577,94,26)
        crack(c,559,181,38)


def rug(c,x,y,w,h,level,mat=False):
    r = random.Random(w+level)
    cloth = CLOTH[level]
    red = ('a86847','b45a3e','a34732')[level]
    tan = ('c5a36e','e0b776','ecc88a')[level]
    for row in range(h):
        half = w//2-round((h-row)*.17)
        c.rect(x-half,y+row+2,2*half,1,'714e36')
        edge = min(row,h-row-1)
        for s,col in enumerate([INK,cloth[1],tan,tan,red,red,cloth[0],cloth[1],tan,cloth[2]]):
            if s>edge: break
            c.rect(x-half+s,y+row,2*half-2*s,1,col if row%3 else shade(col,-9))
            if mat and s==5: break
        if not mat and edge>9:
            for _ in range(w//15):
                c.rect(x+r.randrange(-half+10,half-12),y+row,3,1,cloth[r.choice((1,3))])
    for dy in (0,h):
        fringe = w//2-round((h-dy)*.17)-2
        for a in range(-fringe,fringe,4):
            n = r.randint(1,7) if not level else (3 if mat else 5)
            top = y+dy if dy else y-n
            if not level and r.random()<.21: continue
            c.rect(x+a,top,2,n,'8c6947')
            c.rect(x+a,top,1,n,tan)
    if mat:
        for i in (-1,0,1): star(c,x+i*17,y+h//2,5,tan)
        return
    cy = y+h//2
    for i in range(-2,3):
        cx = x+i*40
        size = 24 if not i else 17 if abs(i)==1 else 12
        for k,col in ((size+3,cloth[0]),(size+1,tan),(size-2,red)):
            c.poly([(cx-k-3,cy),(cx,cy-k*.8),(cx+k+3,cy),(cx,cy+k*.8)],col)
        star(c,cx,cy,size-4,CREAM if level else tan)
    for d in (-1,1):
        for i in range(-7,8):
            if i==0: continue
            a,b = x+i*13,cy+d*19
            path(c,[(a-3,b),(a,b+d*3),(a+3,b)],tan,2)
    if not level:
        patch(c,x-78,y+40,24,13,'b28a5f')
        for _ in range(43):
            c.rect(x+r.randint(43,91),cy+r.randint(-9,11),r.randint(2,7),1,'ad956c')


def patch(c,x,y,w,h,col):
    c.rect(x,y,w,h,shade(col,-41))
    grain(c,x+1,y+1,w-2,h-2,col,x+y)
    for i in range(2,w,4):
        for dy in (0,h-1): c.rect(x+i,y+dy-1,1,3,'e5c591')
    for i in range(3,h-1,4):
        for dx in (0,w-1): c.rect(x+dx-1,y+i,3,1,'e5c591')


def planks(c,level):
    r = random.Random(107)
    wood = WOODS[level]
    base = ('a07c58','b88b5c','bb8956')[level]
    for i in range(10):
        y = 275+i*16
        left = 16
        right = 768-left
        x = left
        while x<right:
            w = r.randint(49,117) if x==left else r.randint(90,159)
            if right-x-w<38: w = right-x
            delta = r.randint(-11,11)
            c.rect(x,y,w,16,wood[1])
            grain(c,x+1,y+1,w-2,15,shade_hex(base,delta),x+y)
            c.rect(x+2,y+1,w-4,1,shade(base,delta+29))
            c.rect(x+1,y+15,w-2,1,shade(base,delta-21))
            for px in (x+4,x+w-6):
                c.dot(px,y+5,wood[1])
                c.dot(px,y+12,wood[1])
            if r.random()<.43:
                a = x+r.randint(10,w-24)
                c.ellipse(a,y+7,12,4,shade(base,delta-23))
                c.ellipse(a+2,y+7,8,3,shade(base,delta+4))
                c.rect(a+4,y+8,5,1,shade(base,delta-37))
            x += w
    c.rect(21,275,726,5,wood[1])
    timber(c,16,434,736,10,wood)
    if not level:
        for x,y,w,d in ((76,340,58,6),(215,404,64,5),(480,308,50,5),(530,388,63,6),
                        (652,292,54,4),(29,420,52,5),(121,315,52,2),(492,411,41,2),
                        (613,345,48,3),(40,394,50,2),(255,297,51,2)):
            split_wood(c,x,y,w,d,base)
        for x,y in ((148,324),(40,366)):
            timber(c,x,y,57,12,wood)
            for dx in (4,51): nail(c,x+dx,y+4)


def shade_hex(col,delta):
    return '%02x%02x%02x' % shade(col,delta)


def water_damage(c):
    # Overlapping tide marks stain the existing grain without hiding the board seams.
    r = random.Random(47)
    for x,y,w,h in ((38,45,65,59),(220,45,62,40),(659,45,71,68),
                    (270,217,120,35)):
        lobes = [(r.randrange(w),r.randrange(4,15),r.uniform(.24,.95)) for _ in range(10)]
        for i in range(w):
            edge = min(1,i/10,(w-i)/10)
            height = max(scale*math.exp(-((i-u)/radius)**2) for u,radius,scale in lobes)
            # Narrow downward runs and scalloped edges where water soaks across a seam.
            seep = 3*math.sin(i*.53)+2*math.sin(i*.85)+r.uniform(-2,2)
            size = min(h,round(edge*(h*(.18+.82*height)+seep)))
            for j in range(size):
                t = j/max(1,size)
                shade_amount = (1-t)*.48+.15 + (.20 if t>.90 else 0)
                if r.random()<.04: shade_amount += .15
                source = c.p[(y+j)*c.w+x+i]
                stain = (78,70,49) if t<.8 else (94,86,58)
                c.dot(x+i,y+j,tuple(round(a+(b-a)*shade_amount) for a,b in zip(source,stain)))
        for _ in range(w//2):
            a,b = x+r.randrange(4,w-4),y+r.randrange(1,h//3)
            c.rect(a,b,r.choice((1,1,2,3)),1,r.choice(('706347','837452','9c865e')))
    for x,y,h in ((56,52,21),(70,64,33),(94,51,17),(241,52,25),(254,51,14),
                  (293,218,23),(308,220,13),(371,218,27),(683,54,38),(711,68,45)):
        c.rect(x-2,y,5,h//2,'866f4f')
        c.rect(x-1,y,3,h,'796548')
        c.rect(x,y,1,h,'655b44')
        c.rect(x+1,y+h//2,1,h//3,'b3a77d')
        c.ellipse(x-1,y+h-2,3,4,'766d51')
        c.dot(x,y+h-1,'c0c3a1')
        c.dot(x+1,y+h,'98a083')
    for x,y in ((56,72),(242,76),(293,240),(371,244),(684,91),(711,111)):
        c.ellipse(x-2,y,5,5,'605942')
        c.ellipse(x-1,y,3,4,'80907b')
        c.dot(x,y+1,'d7d9b1')
    # Water collecting at the sill and along the top ledge.
    for x,y,w in ((44,45,44),(232,45,29),(671,45,48),(278,217,48),(345,217,41)):
        c.rect(x,y,w,2,'66543b')
        c.rect(x+3,y+2,w//2,1,'867d58')
        c.rect(x+7,y+2,7,1,'b3ac88')


def pail(c):
    # Drip caught in a battered pail on the far side of the bed.
    for i in range(4):
        c.ellipse(31+i*6,285+i%2*5,38,6,'7c7259')
    c.rect(39,291,17,1,'b1a37b')
    x,y = 56,260
    c.poly([(x-16,y),(x+16,y),(x+12,y+28),(x-12,y+28)],'3e433d')
    c.poly([(x-14,y),(x+14,y),(x+10,y+26),(x-10,y+26)],'6d796c')
    for i in (-10,-8,4,9): c.line(x+i,y+2,x+i*.73,y+24,'97a28a')
    for dy,w in ((22,24),(5,29)):
        c.rect(x-w//2,y+dy,w,3,'4d554b')
        c.rect(x-w//2,y+dy,w,1,'b2b599')
    c.ellipse(x-17,y-5,34,11,INK)
    c.ellipse(x-15,y-4,30,8,'394a43')
    c.ellipse(x-13,y-2,26,6,'78958a')
    c.rect(x-8,y,9,1,'c2d7bc')
    path(c,[(41,265),(38,248),(46,241),(66,241),(73,248),(71,265)],'4a483c',2)


def flowerpot(c,x,base):
    # Broad glazed rim, tapered bowl and a foot flush with the supporting surface.
    c.ellipse(x-18,base-2,38,5,'644534')
    y = base-25
    flowers(c,x,y+1)
    for dx,dy in ((-12,-9),(-7,-5),(9,-12),(14,-6)):
        c.line(x,y,x+dx,y+dy,'394f39',2)
        c.ellipse(x+dx-4,y+dy-3,9,6,'587444')
        c.line(x+dx-3,y+dy-1,x+dx+2,y+dy,'8fa65d')
    c.poly([(x-15,y),(x+15,y),(x+10,base),(x-10,base)],INK)
    for i in range(2,23):
        half = 14-i//5
        c.rect(x-half,y+i,2*half,1,'477169')
        c.rect(x-half+2,y+i,half+3,1,'639688')
        c.rect(x-half+3,y+i,2,1,'89b29b')
        if i in (9,10,16):
            c.rect(x-half,y+i,2*half,1,'e0bc79')
    c.rect(x-17,y-1,34,7,INK)
    c.rect(x-15,y,30,4,'72a08c')
    c.rect(x-14,y,24,1,'b5d3ae')
    c.rect(x-10,base-3,20,2,'375850')
    for dx in (-6,0,6): star(c,x+dx,y+13,2,CREAM)


def table(Canvas):
    """Freestanding walnut table with turned legs, a drawer and a bare top."""
    c = Canvas(152,116)
    wood = WOODS[2]
    # Soft footprint plus the two small areas directly under the feet.
    c.ellipse(5,102,142,13,(57,36,23,61))
    for x in (23,129):
        c.ellipse(x-12,106,24,6,(48,30,21,130))
        c.rect(x-5,68,10,39,wood[0])
        grain(c,x-4,71,8,34,wood[2],x,True)
        c.rect(x-3,74,2,30,wood[3])
        c.rect(x+2,74,2,30,wood[1])
        for y in (78,96):
            c.ellipse(x-7,y,14,10,wood[0])
            c.ellipse(x-6,y+1,11,7,wood[2])
            c.ellipse(x-4,y+2,4,4,wood[3])
        for y in (76,86,103): timber(c,x-7,y,14,6,wood)
    timber(c,14,60,124,17,wood)
    timber(c,45,61,62,15,wood)
    for x in (59,93):
        c.ellipse(x-4,65,8,8,wood[0])
        c.ellipse(x-3,65,6,6,'b57837')
        c.ellipse(x-2,65,4,4,BRASS)
        c.rect(x-1,65,2,1,CREAM)
    # The projecting rim and grain make the tabletop distinct from the apron.
    c.poly([(12,49),(140,49),(149,56),(149,62),(3,62),(3,56)],wood[0])
    for row in range(6):
        c.rect(13-row,50+row,126+row*2,1,wood[3])
    for a,y,w in ((15,52,14),(54,53,21),(69,51,13),(116,53,21)):
        c.rect(a,y,w,1,wood[2])
    timber(c,3,56,146,7,wood)
    c.rect(9,62,134,2,wood[1])
    flowerpot(c,109,53)
    # A scalloped saucer and a small enamel teacup.
    c.ellipse(23,51,31,4,wood[1])
    c.ellipse(25,50,26,4,'f2dba8')
    c.ellipse(42,40,10,10,INK)
    c.ellipse(43,41,8,8,'f8e8bf')
    c.ellipse(44,43,5,4,wood[3])
    c.poly([(28,40),(46,40),(43,52),(31,52)],INK)
    c.poly([(30,41),(44,41),(42,50),(32,50)],'ebd7a8')
    c.rect(31,44,12,2,'597d70')
    c.rect(32,46,2,3,'fff5d0')
    c.ellipse(28,38,18,5,CREAM)
    c.ellipse(30,39,14,3,'91502b')
    return c


def regulator(c,wood):
    # The moving hands and pendulum are registered to this case in HotoWorld.
    x,y = 692,124
    c.ellipse(x-25,96,60,61,'ab885a')
    c.rect(x-19,124,48,70,'ab885a')
    c.rect(x-26,185,62,11,'ab885a')
    timber(c,x-22,122,44,66,wood)
    c.rect(x-15,144,30,38,wood[0])
    c.rect(x-13,146,26,34,'293f3a')
    c.rect(x-12,151,2,26,'4b6356')
    c.rect(x+10,151,1,26,'71816b')
    for d in (-1,1):
        timber(c,x+19*d-4,128,8,57,wood,True)
        c.rect(x+19*d-3,151,2,26,wood[4])
        for h in (147,176):
            c.rect(x+19*d-5,h,10,4,wood[0])
            c.rect(x+19*d-4,h+1,8,2,BRASS)
    timber(c,x-29,182,58,8,wood)
    timber(c,x-23,189,46,6,wood)
    timber(c,x-19,90,38,12,wood)
    for dx in (-17,0,17):
        top=75 if not dx else 83
        c.rect(x+dx-2,top+4,5,14,wood[0])
        c.ellipse(x+dx-5,top,10,11,wood[0])
        c.ellipse(x+dx-4,top+1,8,8,BRASS)
        c.ellipse(x+dx-3,top+1,4,4,CREAM)
    for radius,col in ((31,wood[0]),(29,wood[3]),(27,wood[2]),(25,wood[0]),
                       (24,'a56e33'),(22,CREAM),(21,wood[0]),(20,'edd19b'),(16,'fae6b9')):
        c.ellipse(x-radius,y-radius,2*radius,2*radius,col)
    for i in range(60):
        angle = math.pi*i/30
        dx,dy = math.sin(angle),-math.cos(angle)
        for r,col in ((28,wood[4] if dx+dy<0 else wood[1]),(23,CREAM if dx+dy<0 else BRASS)):
            c.rect(round(x+dx*r),round(y+dy*r),2,1,col)
        if i%15:
            inner=14 if i%5==0 else 17
            c.line(round(x+inner*dx),round(y+inner*dy),round(x+18*dx),round(y+18*dy),INK if i%5==0 else 'b99865')
    for dx,dy,rows in ((-4,-18,('0100111','1100001','0100111','0100100','1110111')),
                       (14,-2,('111','001','111','001','111')),
                       (-1,13,('111','100','111','101','111')),
                       (-17,-2,('111','101','111','001','111'))):
        for b,row in enumerate(rows):
            for a,pixel in enumerate(row):
                if pixel=='1': c.dot(x+dx+a,y+dy+b,INK)


def room(Canvas,level):
    c = Canvas(768,448)
    wood = WOODS[level]
    r = random.Random(14)
    wall = ('a38967','c2a076','e1c999')[level]
    c.rect(16,20,736,256,wood[0])
    if level<2:
        for i in range(16):
            y = 36+i*15
            delta = r.randrange(-9,10)
            grain(c,28,y+1,712,14,shade_hex(wall,delta),i,strength=12)
            c.rect(28,y,712,1,shade(wall,delta-34))
            c.rect(28,y+1,712,1,shade(wall,delta+18))
            for x in (41,197,226,532,629,724):
                c.dot(x,y+6,wood[1])
                c.dot(x,y+7,wood[3])
        if not level:
            water_damage(c)
            for x,y,w,d in ((51,129,44,2),(231,162,22,2),(412,82,63,3),(664,199,54,2),
                            (496,239,33,2),(85,190,43,3),(62,84,37,6),(655,67,48,5),
                            (416,232,49,6),(669,155,39,6)):
                split_wood(c,x,y,w,d,wall)
            brace(c,407,233,71,-18,wood)
            brace(c,655,142,67,15,wood)
    else:
        c.rect(30,35,707,176,wall)
        for _ in range(1700):
            c.rect(r.randrange(30,733),r.randrange(40,210),r.randrange(1,4),1,shade(wall,r.choice([-9,10])))
        c.rect(31,202,707,66,'536956')
        for x in range(34,728,39):
            c.rect(x,210,36,53,'374f44')
            grain(c,x+2,212,32,49,'718467',x,True,14)
            c.rect(x+2,212,32,2,'9a9f74')
            c.rect(x+6,218,24,39,'536853')
            c.rect(x+8,220,21,36,'657b60')
        timber(c,30,200,708,10,wood)
        c.rect(32,44,705,14,'65816d')
        for x in range(39,736,16): star(c,x,51,4,'e4c483')
    timber(c,23,264,720,13,wood)
    for x in (19,201,536,727):
        timber(c,x,35,19,243,wood,True)
        for y in (44,253):
            timber(c,x-3,y,25,12,wood)
            nail(c,x+3,y+5)
            nail(c,x+14,y+5)
        for d in (-1,1):
            if not 18<x+36*d<730: continue
            a=x+9
            c.poly([(a,40),(a+d*53,40),(a,93)],wood[0])
            c.poly([(a+d*8,42),(a+d*47,42),(a+d*8,81)],wood[2])
            c.line(a+d*11,75,a+d*40,46,wood[3],2)
            nail(c,a+d*16,59)
    planks(c,level)
    if not level: pail(c)
    chimney(c,level)
    timber(c,16,20,736,21,wood)
    timber(c,17,37,734,8,wood)
    for x in range(25,735,88): nail(c,x,28)
    window(c,level,wood)
    portrait(c,wood)
    pantry(c,level,wood)
    lamp(c,642,117,wood)
    if level: lamp(c,64,118,wood)
    if level==1:
        c.ellipse(478,287,52,9,'916843')
        flowerpot(c,503,291)
    if level==2:
        regulator(c,wood)
    rug(c,384,320,232,66,level)
    return c


def quilt(c,x,y,w,h,level):
    """Rows follow the curve of the sleeper. The folded hem covers the neck."""
    cloth = CLOTH[level]
    rust = ('8b503a','a96345','c07a55','dba771')
    gold = ('87633d','b28853','ccab6b','e8cd8c')
    pale = ('9c906f','c9b78a','e8d3a1','f6e3b9')
    step = (w-12)//5
    for a in range(w):
        u = a/w
        top = round(4-4*math.sin(min(1,u*2.8)*math.pi*.72)+u*6+max(0,u-.88)*94)
        bottom = h-2-round(2*math.sin(u*9)**2)
        if a>w-5: bottom -= (a-w+5)*2
        if not a: bottom = h-2
        for b in range(top,bottom+1):
            v = (b-top)/(bottom-top)
            row = min(2,int(v*3))
            col, stitch = divmod(a-10,step)
            fabrics = (cloth, pale, rust if level else gold, cloth, gold if level else cloth)
            fabric = fabrics[(col+row*2)%5]
            tone = 2 if v<.6 else 1
            if stitch==0 or int(v*3*12)%12==0: tone-=1
            if stitch==2 or int(v*3*12)%12==2: tone+=1
            color = fabric[tone]
            if stitch==1 and b%3==0: color=pale[2]
            if a<10 or a>w-10:
                color = pale[tone] if a<10 else cloth[tone]
                if a in (2,7,w-7,w-4): color = rust[2] if level else cloth[1]
            if b>bottom-5: color = cloth[1 if b!=bottom-3 else 3]
            if b==top+1: color=pale[3]
            if b in (top,bottom) or a in (0,w-1,9): color=cloth[0]
            c.dot(x+a,y+b,color)
    for col in range(5):
        a = 10+step*col+step//2
        thread = rust[2] if col==0 else pale[3]
        star(c,x+a,y+h//2+1,4 if w<90 else 5,thread)
    if not level:
        patch(c,x+w//2-6,y+h-16,16,10,'986149')


def pillow(c,left,right,base,linen):
    # Side elevation: a single rounded bolster resting on the mattress.
    # There is no visible top face or diagonal seam.
    width = right-left
    c.rect(left+3,base,width-6,2,linen[1])
    for i,col in enumerate((linen[0],linen[2],linen[3])):
        c.ellipse(left+i,base-11+i,width-2*i,13-2*i,col)
    c.rect(left+4,base-4,width-8,3,linen[2])
    c.rect(left+8,base-3,width-16,1,linen[1])
    c.rect(left+10,base-9,width-20,2,linen[4])
    c.rect(left+5,base-6,4,1,linen[1])
    c.rect(right-9,base-6,4,1,linen[1])


def headboard(Canvas,level):
    wood = WOODS[level]
    c = Canvas(20,72)
    timber(c,6,12,14,44,wood,True)
    timber(c,2,7,13,64,wood,True)
    timber(c,0,4,17,7,wood)
    timber(c,3,1,11,5,wood)
    timber(c,1,37,15,6,wood)
    c.rect(5,13,7,22,wood[1])
    c.rect(6,14,5,20,wood[3])
    c.rect(7,15,4,19,wood[2])
    for y in (8,40,55):
        nail(c,7,y)
    if level:
        c.rect(2,7,12,1,BRASS)
        star(c,8,21,5,wood[0])
        star(c,8,21,4,BRASS)
        star(c,8,21,2,CREAM)
    if level == 2:
        c.rect(3,39,11,1,BRASS)
        c.rect(8,25,1,6,BRASS)
        c.line(5,26,8,29,CREAM)
        c.line(11,26,8,29,CREAM)
    return c


def bed(Canvas,level,child):
    wood = WOODS[level]
    cloth = CLOTH[level]
    w = 125 if child else 144
    c = Canvas(w,80)
    foot = w-13
    # Both end posts finish below the pillow.
    # Continuous plinth between the posts, including under the side rail.
    timber(c,9,48,w-18,24,wood)
    c.rect(12,68,w-24,1,wood[3])
    c.rect(12,70,w-24,2,wood[0])
    linen = ('907859','bca378','d9c393','f3e1b8','fff1ca')
    # Leave at least two solid rows behind the quilt through its shortest breath.
    mattress = 31 if child else 36
    c.rect(10,mattress,w-20,54-mattress,INK)
    c.rect(12,mattress+1,w-24,53-mattress,linen[2])
    c.rect(13,mattress+1,w-26,43-mattress,linen[3])
    c.rect(14,mattress+1,w-28,1,linen[4])
    c.rect(13,44,w-26,2,linen[0])
    c.rect(13,46,w-26,1,linen[3])
    for x in range(15,w-14,7):
        c.rect(x,50,3,1,linen[0])
        c.rect(x+1,51,2,1,linen[3])
        c.rect(x+3,47,1,6,linen[1])
    pillow(c,14,47 if child else 64,mattress,linen)
    if child:
        quilt(c,44,21,69,34,level)
    else:
        # A folded throw remains on the empty bed after Mom recovers.
        c.rect(106,32,24,23,cloth[0])
        c.rect(107,33,21,21,cloth[2])
        for x in (109,113,120,125): c.rect(x,36,2,17,cloth[3])
        c.rect(107,36,21,2,cloth[4])
        c.rect(107,48,21,2,cloth[4])
        c.rect(107,52,21,2,cloth[1])
        for x in (111,117,123): star(c,x,43,3,CREAM)
    timber(c,8,54,w-16,12,wood)
    if level:
        c.rect(18,58,w-36,1,wood[3])
        c.rect(18,62,w-36,1,wood[1])
        for a in (-1,1):
            x = w//2+6*a
            c.line(x,60,x+10*a,60,wood[4])
            c.line(x,60,x+4*a,58,wood[4])
        star(c,w//2,60,4,BRASS)
    else:
        c.rect(40,59,21,1,wood[3])
        c.rect(48,60,23,1,wood[1])
        for x in (22,25,28,31):
            c.line(x,54,x-3,65,'7a5c3f',2)
            c.line(x+1,54,x-2,64,'dbbe87')
    for x,y in ((4,mattress+6),(foot,39)):
        timber(c,x,y,10,74-y,wood,True)
        timber(c,x-2,y-3,14,7,wood)
        c.rect(x+1,67,8,3,wood[1])
        c.rect(x+3,57,4,2,wood[3] if not level else BRASS)
        c.rect(x+3,57,3,1,wood[4])
        if level and x==foot:
            c.ellipse(x+1,y-10,8,8,wood[0])
            c.ellipse(x+2,y-9,6,6,BRASS if level==2 else wood[3])
            c.rect(x+3,y-8,2,2,CREAM)
        if not level and x==foot:
            c.rect(x-2,69,14,5,wood[0])
            c.rect(x-1,70,12,2,wood[3])
    return c


def chest(Canvas,level):
    c = Canvas(78,52)
    wood = WOODS[level]
    metal = ('41453c','696958','a49e75','ded19c') if level<2 else ('634329','ad773c','dca95e','ffe298')
    for x in (8,61): timber(c,x,40,9,9,wood,True)
    timber(c,5,18,68,27,wood)
    for x in range(9,69,10):
        c.rect(x,21,1,21,wood[1])
        c.rect(x+1,21,1,21,wood[3])
    c.poly([(4,19),(6,10),(12,4),(66,4),(72,10),(74,19)],wood[0])
    for y,w in ((6,56),(9,62),(12,64),(15,66)):
        grain(c,39-w//2,y,w,3,wood[3] if y<12 else wood[2],y)
        c.rect(40-w//2,y,w-2,1,wood[4] if y<12 else wood[1])
    timber(c,3,17,72,7,wood)
    for x in (13,58):
        c.rect(x,5,7,39,metal[0])
        c.rect(x+1,6,5,37,metal[1])
        c.rect(x+1,7,1,35,metal[2])
        for y in (9,17,24,40):
            c.rect(x,y,7,1,metal[2])
            nail(c,x+3,y+1)
    for x in (5,65):
        c.rect(x,35,8,10,metal[0])
        c.rect(x+1,36,6,7,metal[1])
        nail(c,x+3,38)
    c.rect(31,16,16,8,INK)
    c.rect(33,17,12,6,BRASS)
    c.ellipse(30,20,18,16,INK)
    c.ellipse(32,21,14,13,'ae7036')
    c.rect(34,20,10,12,BRASS)
    c.rect(35,21,8,2,CREAM)
    c.ellipse(37,24,4,4,INK)
    c.rect(38,27,2,4,INK)
    if not level: crack(c,19,31,11)
    return c


def cottage_drawing(c,level):
    ink = '594334'
    roof = ('73826f','b57750','3e776b')[level]
    shingles = ('a2a18a','dc9c67','75a08a')[level]
    siding = ('b2946b','dcbd83','eed49d')[level]

    # The plan follows the cottage silhouette and materials at each repair.
    c.rect(43,98,68,9,'8f8366')
    c.rect(36,104,83,4,ink)
    c.rect(38,104,79,2,'bbb18a')
    for x in (46,60,91,105):
        c.rect(x,105,1,2,'736c56')
    c.rect(36,73,82,31,ink)
    c.rect(38,75,78,27,siding)
    for y in range(80,102,5):
        c.rect(39,y,76,1,shade(siding,-36))
        c.rect(39,y+1,76,1,shade(siding,19))
        for x in (43+(y%3)*5,99-(y%4)*4):
            c.rect(x,y+2,16,1,shade(siding,-12))
    for x in (36,113):
        c.rect(x,76,4,27,'a68356')
        c.rect(x,76,1,26,'e4c492')

    # The stone chimney sits behind the roof and stays the same across repairs.
    c.rect(97,34,11,36,ink)
    c.rect(98,36,8,29,'8e9175')
    for y in range(38,63,5):
        c.rect(99,y,7,1,'b3ac83')
        c.dot(101+y%3,y+1,'6b6d5a')
    c.rect(95,33,14,4,'797962')
    c.rect(95,33,14,1,'c4ba92')

    peak = (49,42,34)[level]
    gable = [(25,78),(76,peak),(129,78)]
    c.poly(gable,roof)
    for y in range(peak+7,78,5):
        half = (y-peak)*49/(78-peak)
        left,right = math.ceil(76-half)+2,math.floor(76+half)-1
        c.rect(left,y,right-left,1,shingles)
        for x in range(left+4+(y%2)*4,right-2,9):
            c.rect(x,y-2,1,2,shade(roof,-22))
    path(c,gable,ink,3)
    path(c,[(26,76),(76,peak-1),(128,76)],'dbbd83',2)
    c.rect(27,77,100,4,ink)
    c.rect(29,77,96,1,shingles)

    for x in (44,95):
        c.rect(x-2,84,18,15,ink)
        c.rect(x,86,14,11,'698277')
        c.rect(x+1,86,12,9,'d9d8a4' if level else '889685')
        c.line(x+2,91,x+7,87,'f6e6b2' if level else 'b1b299')
        c.rect(x+6,86,2,11,'7e7153')
        c.rect(x,91,14,1,'7e7153')
        c.rect(x-3,98,20,2,'a78958')
        if level:
            for side in (x-4,x+15):
                c.rect(side,85,3,12,'557e6b')
                for y in (87,90,93):
                    c.rect(side,y,3,1,'89a38a')
        else:
            path(c,[(x-1,87),(x+15,96)],ink,4)
            path(c,[(x-1,86),(x+15,95)],'bb9864',2)
            path(c,[(x-1,96),(x+14,91)],ink,4)
            path(c,[(x-1,95),(x+14,90)],'d6b27e',2)

    c.rect(68,81,17,23,ink)
    c.rect(70,83,13,21,'557d6e' if level==2 else '94683f')
    c.rect(72,85,9,7,'aaa67f' if not level else 'ddd0a0')
    c.rect(76,85,1,7,ink)
    c.rect(72,88,9,1,ink)
    c.rect(72,95,1,7,'c0a577')
    c.rect(80,94,2,2,'e9bc71')
    c.rect(66,103,22,2,'dbb781')

    if level==0:
        # Loose shingles and the board nailed across the old door.
        for x,y in ((54,68),(95,72),(107,73)):
            c.poly([(x,y),(x+8,y-1),(x+9,y+2),(x+3,y+3)],'545345')
            c.line(x+2,y+2,x+7,y+1,'a69b73')
        c.line(70,101,82,96,ink,3)
        c.line(70,100,82,95,'bd9e6d',2)
    elif level==1:
        c.ellipse(70,59,12,12,ink)
        c.ellipse(72,61,8,8,'e8dca5')
        c.line(72,65,79,65,'857054')
        c.line(76,61,76,68,'857054')
        c.rect(88,84,4,7,'80664c')
        c.rect(89,86,2,4,'f6d888')
    else:
        # The finished dormer, porch roof and rail distinguish the second repair.
        c.rect(62,54,29,21,ink)
        c.rect(64,56,25,18,'cbb887')
        c.rect(67,57,19,13,'356a61')
        c.rect(69,59,15,9,'d4d7aa')
        c.rect(75,59,2,9,'8d8764')
        c.rect(69,63,15,1,'8d8764')
        c.poly([(57,55),(76,43),(96,55)],'588a76')
        path(c,[(57,55),(76,43),(96,55)],ink,2)
        path(c,[(58,53),(76,42),(95,53)],'e4c794',2)
        c.poly([(35,76),(118,76),(124,83),(30,83)],'517d6e')
        c.line(32,82,123,82,ink,2)
        c.line(34,79,120,79,'95a286')
        for x in (35,65,87,115):
            c.rect(x,84,3,20,'bd9b64')
            c.rect(x,84,1,20,'f3d69a')
        for x in (37,89):
            c.rect(x,96,27,2,'795d44')
            for post in range(x+3,x+26,5):
                c.rect(post,98,1,5,'866a4d')
        for x in (33,119):
            c.ellipse(x-4,96,8,8,'6e8b61')
            c.rect(x-2,97,3,2,'b8b076')


def board(Canvas,level):
    c = Canvas(152,180)
    wood = WOODS[level]

    # Rounded feet, braced legs and a bevelled cap over the joined boards.
    for x,direction in ((30,1),(106,-1)):
        timber(c,x,103,17,51,wood,True)
        c.line(x+8,146,x+8+direction*18,119,wood[0],10)
        c.line(x+8,144,x+8+direction*17,119,wood[2],6)
        c.line(x+9,140,x+9+direction*15,119,wood[4],2)
        timber(c,x-4,149,25,9,wood)
        c.rect(x-2,155,21,2,wood[1])
        nail(c,x+8,147)
    timber(c,6,14,140,118,wood)
    for y in (40,67,94,120):
        c.rect(9,y,134,2,wood[1])
        c.rect(10,y+2,132,1,wood[3])
    timber(c,11,16,8,111,wood,True)
    timber(c,133,16,8,111,wood,True)
    timber(c,2,6,148,19,wood)
    c.rect(4,9,144,2,wood[3])
    c.rect(4,20,144,2,wood[1])
    timber(c,7,124,138,8,wood)
    for x in (12,135):
        for y in (13,126):
            c.ellipse(x-1,y-1,6,6,wood[0])
            c.ellipse(x,y,4,4,'8f7753')
            c.rect(x,y,2,1,CREAM)

    # A pinned sheet with soft paper grain and a curled bottom corner.
    c.poly([(18,24),(137,24),(138,111),(127,126),(20,128)],wood[0])
    sheet = [(17,24),(135,22),(136,110),(125,123),(18,125)]
    c.poly(sheet,'c49763')
    c.poly([(19,25),(133,24),(134,109),(123,121),(20,123)],'efd8a2')
    c.line(21,25,131,24,'fff0bf')
    r = random.Random(63)
    for _ in range(175):
        x,y = r.randrange(21,131),r.randrange(28,120)
        if y < 108 or x < 122:
            c.rect(x,y,r.choice((1,1,2,3)),1,r.choice(('e5c891','f7e3b0')))
    c.poly([(121,110),(135,109),(124,122)],'ad7e53')
    c.poly([(121,110),(133,110),(122,118)],'ffebba')
    for x in (24,125):
        c.ellipse(x-1,25,7,8,'a8794f')
        c.ellipse(x,25,6,6,'8b4b38')
        c.ellipse(x+1,25,4,4,'bb6245')
        c.dot(x+2,25,'ffe1a2')

    cottage_drawing(c,level)
    for x,w in ((27,29),(62,19)):
        c.rect(x,115,w,1,'a28258')
        c.rect(x,114,1,3,'a28258')
        c.rect(x+w-1,114,1,3,'a28258')
    if level==2:
        c.ellipse(102,109,14,12,'a74f40')
        path(c,[(105,115),(108,117),(113,112)],CREAM,2)
    return c


def firebox(Canvas,phase):
    """One cycle inside the stone arch, including the fixed logs and grate."""
    c = Canvas(44,39)
    c.ellipse(0,0,44,44,'352e2b')
    c.rect(0,21,44,18,'352e2b')
    pulse = round(6*math.sin(phase*2)+4*math.sin(phase*3))
    for radius,col in ((18,'532e24'),(14,'773625'),(10,'983f23')):
        c.ellipse(22-radius,31-radius,2*radius,radius+7,shade(col,pulse))
    for i,(x,h) in enumerate(((9,16),(34,15),(26,22),(17,25))):
        t = phase+i*2.3
        y = 32-h+round(3*math.sin(2*t)+2*math.cos(3*t))
        lean = round(3*math.sin(t)+2*math.sin(2*t))
        for size,dy,col in ((7,0,'c84a22'),(5,5,'ff8e2b'),(3,9,'ffe16b')):
            tip = min(28,y+dy)
            mid = (tip+32)//2
            c.poly([(x-size,34),(x-size,mid+3),(x+lean//2,mid-1),
                    (x+lean,tip),(x+size-1,mid),(x+size,30),(x+size-1,34)],col)
    for i in range(4):
        f = (phase/math.tau+i*.25)%1
        x = 10+(i*7)%23+round(2*math.sin(phase+i))
        c.rect(x,round(27-21*f),1,2,'ffbe4a' if f<.64 else 'e3692a')
    for x in (6,21):
        c.line(x,36,x+13,31,'703c2d',6)
        c.line(x,34,x+13,29,shade('df7439',pulse),2)
        c.ellipse(x-3,32,6,6,'c6884e')
    for x in range(3,43,9): c.rect(x,30,2,9,'433730')
    c.rect(0,34,44,2,'4c4037')
    return c


def hearth(Canvas,level):
    c=Canvas(108,122)
    # Arched firebox with split logs and iron grate, the flue continues into the wall.
    c.rect(12,53,84,63,INK)
    for i in range(6):
        for a,b in (((0,14),(14,40),(40,68),(68,83)) if i%2 else ((0,26),(26,57),(57,83))):
            stone(c,13+a,55+i*10,b-a-1,9,level)
    c.ellipse(25,66,58,57,INK)
    c.rect(25,91,58,25,INK)
    c.ellipse(32,73,44,44,'352e2b')
    c.rect(32,94,44,18,'352e2b')
    for i in range(9):
        a,b = math.pi*i/9+.015,math.pi*(i+1)/9-.015
        def pt(t,r): return (54+r*math.cos(t),95-r*math.sin(t))
        c.poly([pt(a,30),pt(b,30),pt(b,22),pt(a,22)],('997654','b9956c','cfac7e')[level])
        c.line(*pt(a,29),*pt(b,29),'ddbd88')
    for x in (25,76):
        for y in (96,105): stone(c,x,y,7,8,level)
    # Keep the standalone workshop icon lit too.
    c.blit(firebox(Canvas,0),32,73,44,39)
    for y in (50,112):
        c.rect(7,y,94,10,INK)
        stone(c,8,y+1,92,8,level)
    if not level:
        crack(c,12,51,24)
        crack(c,77,64,15)
        crack(c,14,89,10)
    # Broad enamelled soup pot, wooden spoon, vegetables and copper handles.
    c.rect(14,46,80,5,'363531')
    for x in (24,70):
        c.ellipse(x,25,15,11,INK)
        c.ellipse(x+2,27,10,6,BRASS)
        c.ellipse(x+4,28,6,4,INK)
    c.ellipse(32,16,44,34,'283834')
    c.rect(32,23,44,11,'283834')
    c.ellipse(34,17,39,31,'41544a')
    c.ellipse(36,19,30,26,'546d5d')
    c.rect(37,29,3,9,'859076')
    c.rect(41,32,2,8,'708673')
    c.ellipse(30,17,48,14,'303b33')
    c.ellipse(31,18,46,11,'9f9c73')
    c.ellipse(33,19,42,9,'393f34')
    c.ellipse(35,21,38,6,'b86739')
    for x in (40,49,57,64):
        c.rect(x,22+x%3,5,2,CREAM if x%2 else '79a055')
    c.line(62,24,83,5,INK,5)
    c.line(62,24,83,5,'bf8047',3)
    c.line(61,23,82,4,'e0b267')
    return c


def pause_picture(Canvas):
    """Journal still life at the cottage window, framed for the pause album."""
    c = Canvas(400,280)
    wood = WOODS[1]
    for i in range(10):
        y = i*19
        grain(c,0,y,400,19,shade_hex('a87d58',i*13%17-8),i)
        c.rect(0,y,400,1,'76553f')
        c.rect(0,y+1,400,1,'c49968')
    timber(c,219,-8,24,190,wood,True)
    for y in (21,132): nail(c,228,y)
    pane = Canvas(460,240)
    window(pane,2,WOODS[2])
    c.blit(pane,-20,-31,243,201,(237,74,186,154))
    picture = Canvas(198,192)
    portrait(picture,WOODS[2])
    c.blit(picture,248,3,72,92,(101,74,90,115))
    # Cool the recesses of the room and let late light fall across the boards.
    tint = Canvas(400,280)
    tint.rect(0,0,400,170,(32,43,56,61))
    c.blit(tint,0,0,400,280)
    for i in range(5):
        y = 157+i*25
        grain(c,0,y,400,24,shade_hex('94603e',i*9%21-10),y,strength=23)
        c.rect(0,y,400,2,'563527')
        c.rect(0,y+2,400,1,'ca8a54')
        for a in range(12):
            x = (i*13+a*97)%390
            c.rect(x,y+6+(a*5)%16,9+a*3,1,'af7246')
    for x in (24,101):
        streak = Canvas(400,280)
        streak.poly([(x,25),(x+54,25),(x+169,254),(x+93,254)],(255,228,153,29))
        c.blit(streak,0,0,400,280)
    # A pot of daisies and a checked linen square.
    c.ellipse(-5,183,91,14,'65402e')
    pot = Canvas(54,60)
    flowerpot(pot,27,56)
    c.blit(pot,-10,84,99,112)
    for y in range(213,280):
        for x in range(0,143-(y-213)//3):
            a,b = ((x+y//3)%20),y%16
            c.dot(x,y,('874c38','b46b4b','df9c6c')[(a<5)+(b<4)])
    # Steaming blue-green earthenware, with a thumb loop and tea reflections.
    c.ellipse(37,235,101,19,'52362d')
    c.ellipse(40,228,93,21,'3a4338')
    c.ellipse(41,228,91,17,'96ad88')
    c.ellipse(46,229,81,13,'f2e1ae')
    c.ellipse(54,231,65,10,'597264')
    for w,col in ((8,INK),(5,'699689'),(2,'a8bb96')):
        path(c,[(112,203),(124,198),(131,201),(132,211),(126,218),(111,223)],col,w)
    for n,col in ((0,'303f39'),(2,'3e675d'),(5,'58877a')):
        c.poly([(55+n,195),(117-n,195),(111-n,229),(104-n,237-n),
                (68+n,237-n),(61+n,229)],col)
    c.line(63,205,67,225,'93b49a',3)
    for x in range(72,106,8): star(c,x,218,3,CREAM)
    c.rect(67,211,43,1,BRASS)
    c.rect(68,224,40,1,BRASS)
    for x,y,w,h,col in ((54,185,64,21,INK),(55,186,62,18,'efe3ba'),
                         (58,188,56,14,'785036'),(61,191,50,10,'a15e32')):
        c.ellipse(x,y,w,h,col)
    c.rect(66,194,21,1,'f1b560')
    c.rect(72,196,8,1,'f7d48c')
    for x,dy in ((79,0),(94,-11)):
        for i in range(47):
            c.rect(x+math.sin(i*.15)*4,186+dy-i,3,1,shade('e9d9ae',-i))
    # Brass hurricane lantern. The glass, handle and wick share one silhouette.
    c.ellipse(285,197,107,19,'4d3326')
    path(c,[(303,153),(294,119),(303,88),(321,74),(342,74),(362,89),
            (370,119),(362,153)],'382f2a',5)
    path(c,[(303,153),(294,119),(303,88),(321,74),(342,74),(362,89),
            (370,119),(362,153)],'ce9954',2)
    c.rect(317,91,30,24,'473326')
    for x in range(320,346,6): c.rect(x,94,3,11,'996739')
    for x,y,w,h,col in ((309,104,46,81,'3b3931'),(312,108,40,74,'c88c43'),
                         (315,116,34,62,'ffcc68'),(320,126,24,50,'ffe599')):
        c.ellipse(x,y,w,h,col)
    c.poly([(332,128),(342,158),(337,168),(327,166),(324,157)],'fff8cf')
    c.rect(326,166,12,11,'a95d2a')
    for d in (-1,1):
        x=332+28*d
        path(c,[(x,112),(x+d*5,133),(x+d*5,166),(x,180)],'45372b',6)
        path(c,[(x,112),(x+d*5,133),(x+d*5,166),(x,180)],BRASS,2)
        c.line(332+18*d,126,332-16*d,174,'a97338',2)
    for y,w,h in ((86,34,7),(104,48,8),(111,62,9),(175,54,10),(183,66,18),(197,74,8)):
        c.rect(332-w//2,y,w,h,'49372a')
        c.rect(334-w//2,y+2,w-4,h-4,'9c6635')
        c.rect(335-w//2,y+2,w-6,2,'f0b95f')
        c.rect(337-w//2,y+4,5,h-6,'c98b40')
    c.ellipse(325,184,14,12,'5a3923')
    c.ellipse(327,185,10,9,BRASS)
    # A stitched book with a ribbon and a pencil resting on the right page.
    c.poly([(162,181),(301,184),(341,254),(158,269)],'523326')
    for offset,col in ((11,'273930'),(8,'557063'),(6,'ab7546'),(3,'ddba7d'),(1,'9f774e'),(0,'f4dea3')):
        c.poly([(159,180+offset),(188,173+offset),(226,179+offset),(261,172+offset),
                (296,176+offset),(325,238+offset),(280,237+offset),(246,248+offset),
                (202,243+offset),(151,253+offset)],col)
    path(c,[(225,179),(236,211),(246,248)],'ae8858',3)
    path(c,[(228,179),(238,211),(249,246)],'ffefbe',2)
    for i in range(9):
        y=186+i*6
        x=168-i//2
        c.line(x,y,214+i*2,y+1,'d5b77e')
        for j in range(4):
            start=x+2+j*11
            c.line(start,y-2,start+5+(i+j)%5,y-3,'8c6446')
        c.line(240+i*2,y-2,293+i*2,y-6,'dbbc84')
    c.poly([(255,242),(263,240),(272,267),(265,265),(262,272)],'a24d35')
    c.poly([(255,235),(259,222),(289,184),(294,184),(299,192),(267,230)],'c9a575')
    c.poly([(252,233),(257,218),(286,181),(291,181),(297,186),(297,190),(266,228)],INK)
    c.poly([(255,230),(258,219),(265,226)],'dc9960')
    c.poly([(255,230),(258,219),(261,222)],'ffe4ac')
    c.poly([(252,233),(254,226),(258,229)],'393031')
    c.poly([(258,218),(281,189),(290,196),(266,226)],'b66132')
    c.poly([(258,218),(281,189),(287,194),(263,223)],'eda43d')
    c.line(259,218,282,190,'ffe68d',2)
    c.poly([(281,189),(285,184),(294,191),(290,196)],'3c544f')
    c.line(282,189,289,195,'95a693',2)
    c.line(285,186,292,192,'b6c4a8',2)
    c.line(283,189,286,186,'fff2bf')
    c.poly([(286,184),(288,182),(291,182),(296,187),(295,190),(294,191)],'bd6452')
    c.line(287,184,290,183,'ffb38a',2)
    # Local amber lamplight and a gently shaded edge to the print.
    for y in range(c.h):
        for x in range(c.w):
            glow = max(0,1-math.hypot(x-332,y-148)/117)**2
            edge = max(0,math.hypot((x-196)/222,(y-138)/163)-.68)
            col = c.p[y*c.w+x]
            c.dot(x,y,tuple(max(0,min(255,round(v*(1-edge*.38)+k*glow)))
                            for v,k in zip(col,(81,45,7))))
    c.save('menu_pause')


def create(Canvas):
    pause_picture(Canvas)
    table(Canvas).save('home_table')
    strip = Canvas(44*12,39)
    for index in range(12):
        strip.blit(firebox(Canvas,math.tau*index/12),44*index,0,44,39)
    strip.save('home_fire')
    for level in range(3):
        suffix = str(level) if level else ''
        day = room(Canvas,level)
        day.save('room'+suffix)
        # Keep only the glass, so fading to moonlight leaves curtains, braces
        # and the timber frame at the same exposure as the rest of the room.
        evening = Canvas(768,448)
        window(evening,level,WOODS[level],night=True)
        glass = Canvas(132,112)
        for y in range(glass.h):
            for x in range(glass.w):
                i = (94+y)*day.w+264+x
                if evening.p[i] != day.p[i]:
                    glass.dot(x,y,evening.p[i])
        glass.save('home_night'+suffix)
        headboard(Canvas,level).save('headboard'+suffix)
        bed(Canvas,level,False).save('bed'+suffix)
        bed(Canvas,level,True).save('sleepbed'+suffix)
        cover = Canvas(114,48)
        quilt(cover,0,0,114,48,level)
        cover.save('blanket'+suffix)
        chest(Canvas,level).save('chest'+suffix)
        hearth(Canvas,level).save('stove'+suffix)
        board(Canvas,level).save('board'+suffix)
        mat = Canvas(88,30)
        rug(mat,44,4,84,21,level,True)
        mat.save('home_mat'+suffix)

