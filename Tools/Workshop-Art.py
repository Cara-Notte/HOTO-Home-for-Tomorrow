"""Finished joiner's workshop: cedar, iron, supported tools and stored lumber."""
import random


def create(api):
    Canvas = api['Canvas']

    def wood(c,x,y,w,h,seed,vertical=False,ramp=('9b744a','c7a273','705539')):
        r=random.Random(seed)
        c.rect(x,y,w,h,ramp[0])
        c.rect(x,y,1 if vertical else w,h if vertical else 1,ramp[1])
        c.rect(x+w-1 if vertical else x,y if vertical else y+h-1,1 if vertical else w,h if vertical else 1,ramp[2])
        for _ in range(max(2,w*h//28)):
            xx,yy=r.randrange(x+1,x+max(2,w-1)),r.randrange(y+1,y+max(2,h-1))
            if vertical:
                c.line(xx,yy,xx,min(y+h-2,yy+r.randrange(2,9)),r.choice(ramp[1:]))
            else:
                c.line(xx,yy,min(x+w-2,xx+r.randrange(3,12)),yy,r.choice(ramp[1:]))
        if w>15 and h>5:
            c.ellipse(x+w//3,y+h//2,5,2,ramp[2])
            c.dot(x+w//3+2,y+h//2,ramp[1])

    def bolt(c,x,y):
        c.rect(x,y,2,2,'414b3b')
        c.dot(x,y,'d3c49b')

    def plank_plane(c,points,seed):
        layer=Canvas(256,248)
        layer.poly(points,'ffffff')
        r=random.Random(seed)
        for y in range(248):
            row=y//8
            for x in range(256):
                if not layer.p[y*256+x][3]:
                    continue
                col=['a48a5e','af9365','9b8056'][row%3]
                if y%8==0:
                    col='d0b382'
                elif y%8==7:
                    col='796346'
                elif r.random()<.10:
                    col='bba071' if y%2 else '8a704c'
                layer.dot(x,y,col)
        c.blit(layer,0,0,256,248)

    def shingles(c,points,seed):
        layer=Canvas(256,248)
        layer.poly(points,'ffffff')
        r=random.Random(seed)
        for y in range(248):
            for x in range(256):
                if not layer.p[y*256+x][3]:
                    continue
                row=y//6
                u=(x+(6 if row%2 else 0))%12
                col=['846a4c','98794f','8f704a'][(x//12+row)%3]
                if y%6==0 or u==0:
                    col='594d38'
                elif y%6==1:
                    col='c4a875'
                elif u in [3,8] and r.random()<.3:
                    col='b09362'
                layer.dot(x,y,col)
        c.blit(layer,0,0,256,248)
        # Trim stays inside the same polygon, so every roof edge is a single,
        # consistent pixel staircase rather than several misaligned strokes.
        mask=Canvas(256,248)
        mask.poly(points,'ffffff')
        for y in range(2,246):
            for x in range(2,254):
                if not mask.p[y*256+x][3]:
                    continue
                if any(not mask.p[(y+dy)*256+x+dx][3] for dx,dy in [(-1,0),(1,0),(0,-1),(0,1)]):
                    c.dot(x,y,'544a36')
                elif any(not mask.p[(y+dy)*256+x+dx][3] for dx,dy in [(-2,0),(2,0),(0,-2),(0,2)]):
                    c.dot(x,y,'d2b17b')

    def peg(c,x,y):
        # A screwed-in iron peg with an upturned end touches each tool's handle/head.
        bolt(c,x-1,y-1)
        c.line(x,y,x+4,y,'3e4939',2)
        c.line(x+4,y,x+4,y-3,'858e75',2)

    def tool_board(c,x,w,seed):
        c.rect(x-1,132,w+2,62,'484d35')
        wood(c,x,133,w,60,seed,True,('a58b60','c4aa79','7b6846'))
        for yy in range(139,190,6):
            for xx in range(x+5,x+w-3,6):
                c.dot(xx,yy,'5c5c3e')
        for xx in [x+1,x+w-3]:
            bolt(c,xx,134)
            bolt(c,xx,189)
        wood(c,x-1,193,w+2,4,seed+1)

    def plane_icon(c,x,y,bg):
        c.poly([(x,y+9),(x+4,y+6),(x+25,y+6),(x+28,y+11),(x+26,y+14),(x+2,y+14)],'394e40')
        wood(c,x+3,y+8,22,4,912,ramp=('b78d55','e0bc82','80613d'))
        c.rect(x+1,y+13,26,2,'aebba0')
        c.ellipse(x+18,y,8,10,'956b43')
        c.ellipse(x+20,y+2,4,6,bg)
        c.ellipse(x+3,y+3,6,5,'b38a54')
        c.rect(x+5,y+7,2,2,'82623f')
        c.line(x+12,y+7,x+15,y+2,'c8cfb3',2)

    def trade_mark(c,x,y,w,h):
        # Two separate, high-contrast silhouettes: a T-headed hammer and handled
        # hand saw. No grain, tiny highlights or simulated perspective in the mark.
        mark=Canvas(40,32)
        mark.rect(6,9,6,21,'334d3e')
        mark.rect(8,10,2,19,'e3bb78')
        mark.rect(1,3,17,8,'334d3e')
        mark.rect(2,4,15,6,'eee3bc')
        mark.rect(25,1,14,11,'334d3e')
        mark.rect(26,2,12,9,'deb77b')
        mark.rect(29,4,6,5,(0,0,0,0))
        mark.poly([(26,12),(38,12),(32,30),(20,30)],'334d3e')
        mark.poly([(27,13),(36,13),(31,28),(22,28)],'eee3bc')
        for yy,xx in [(16,24),(21,22),(26,20)]:
            mark.poly([(xx,yy),(xx-2,yy+3),(xx+2,yy+3)],'334d3e')
        c.blit(mark,x,y,w,h)

    def workshop():
        c=Canvas(256,248)
        for i,y in enumerate(range(112,235,8)):
            wood(c,33,y,180,8,300+i,ramp=('9c8056','c5a574','735d41'))
        c.poly([(212,118),(236,118),(236,226),(212,239)],'64583e')
        for x in range(215,235,6):
            c.line(x,120,x,237-(x-212)*.5,'94784f',4)
            c.line(x,120,x,237-(x-212)*.5,'b79b67')
        plank_plane(c,[(24,124),(129,43),(234,124)],448)
        # One balanced gable, one mask and matched eaves keep the outline tidy.
        shingles(c,[(17,112),(129,28),(241,112),(235,123),(129,44),(23,123)],712)
        wood(c,32,112,192,7,333)
        # Framed louver vent and bolted name board belong to the filled gable.
        c.rect(112,76,33,19,'635a3e')
        wood(c,113,77,31,17,408)
        c.rect(117,80,23,11,'4d5137')
        for y in [81,85,89]:
            c.rect(117,y,23,2,'b79d69')
            c.rect(118,y,21,1,'d1b884')
        bolt(c,114,78)
        bolt(c,141,90)
        wood(c,85,99,89,18,433)
        c.rect(89,103,81,10,'e5d2a7')
        for x in [87,171]:
            for y in [101,114]:
                bolt(c,x,y)
        # Capture actual structure before the recessed wall and tool racks: no
        # backing is allowed to clip the owner's hair below the header.
        foreground=Canvas(256,248)
        foreground.p=list(c.p)
        c.rect(49,124,152,80,'504b36')
        c.rect(54,129,142,74,'69734e')
        c.rect(54,129,142,6,'464d35')
        for x in range(57,196,11):
            c.rect(x,136,1,65,'7b8058')
        c.poly([(54,135),(61,141),(61,203),(54,203)],'535e3e')
        for x in [33,204]:
            wood(c,x,119,8,115,x+40,True)
            bolt(c,x+3,124)
            bolt(c,x+3,229)
        tool_board(c,54,38,550)
        # Hammer and chisel are smaller and physically hung on individual pegs.
        peg(c,62,144)
        wood(c,64,151,4,29,615,True,ramp=('b28c54','dfbc80','795e39'))
        c.poly([(58,145),(71,145),(75,148),(74,152),(58,151)],'687c6b')
        c.rect(59,146,12,2,'c0c8a6')
        c.rect(58,150,15,2,'455f4e')
        peg(c,80,148)
        wood(c,80,148,6,14,620,True,ramp=('ae8050','d4ac70','735235'))
        c.rect(82,162,3,17,'abbba0')
        c.line(82,163,82,177,'e0dfbc')
        c.poly([(82,179),(85,179),(84,183)],'6d8b77')
        # A handled saw hangs from its grip on the right rack.
        tool_board(c,173,28,644)
        peg(c,184,143)
        c.ellipse(179,142,18,11,'725236')
        c.ellipse(181,143,14,8,'b58a54')
        c.ellipse(185,145,8,4,'414e36')
        c.poly([(181,152),(194,152),(189,184),(176,184)],'829b89')
        c.poly([(183,154),(192,154),(187,181),(180,181)],'c0c9a7')
        for y in range(155,184,4):
            x=181-(y-152)//6
            c.poly([(x,y),(x-3,y+3),(x+1,y+3)],'c9d0af')
        # Stored boards rest on a side rack, held by a retaining rail.
        for x in [216,241]:
            wood(c,x,143,4,91,710+x,True,ramp=('79603e','a68a59','584c33'))
        for x,top in [(222,146),(231,157)]:
            wood(c,x,top,7,229-top,760+x,True,ramp=('b89963','dfc38b','8b7149'))
        wood(c,215,174,31,4,787)
        wood(c,215,229,33,5,788)
        bolt(c,217,175)
        bolt(c,243,175)
        c.rect(29,234,184,10,'665e47')
        for x in range(31,210,21):
            c.rect(x,236,18,6,'aaa080')
            c.rect(x+1,236,16,1,'d0bc93')
        c.poly([(213,234),(239,222),(239,231),(213,244)],'7f8063')
        c.save('town_workshop_back')
        top=Canvas(256,248)
        top.p[:120*256]=foreground.p[:120*256]
        top.save('town_workshop_roof')

        c=Canvas(256,84)
        for x in [7,38]:
            c.ellipse(x-1,81,9,3,(52,63,43,95))
        # Continuous exterior half-wall under the work ledge, with no drawer
        # fronts, handles, inset panels or framed furniture badge.
        c.poly([(212,37),(237,28),(237,74),(212,81)],'6b5337')
        for x in [224,230]:
            c.line(x,37,x,75,'9c8053')
        for i,y in enumerate(range(37,78,8)):
            wood(c,33,y,179,8,820+i)
        trade_mark(c,108,42,40,32)
        wood(c,29,78,185,5,904,ramp=('78603e','b09560','544b33'))
        # Top plane is wider at the front; work pieces sit on its surface.
        c.poly([(42,24),(202,24),(220,34),(28,34)],'cba773')
        for y in [26,29,32]:
            c.line(42-(y-24)*1.4,y,202+(y-24)*1.8,y,'a58051')
        c.line(42,24,202,24,'ead0a0',2)
        wood(c,28,34,192,5,910,ramp=('b98d58','daba83','775b39'))
        # A real hand plane rests on the bench, with the sole at y=30.
        plane_icon(c,51,15,'cba773')
        # Small chisels sit in a shallow wood tray instead of floating above it.
        c.poly([(175,26),(199,26),(204,31),(171,31)],'83643e')
        c.line(177,27,191,28,'b6c4a6',2)
        c.rect(191,26,8,4,'a47c49')
        c.line(173,31,203,31,'d3b37e')
        for x,y in [(84,30),(91,28),(155,31)]:
            c.ellipse(x,y,5,2,'e0bd83')
            c.dot(x+2,y,'9b794c')
        # Bound, stacked lumber rests on low pallet feet at ground level.
        for x in [7,38]:
            wood(c,x,78,7,5,x+918,True,ramp=('735b39','ae8c58','4e4932'))
        for j,y in enumerate([48,54,60,66,72]):
            x=3+(3 if j%2 else 0)
            c.poly([(x+3,y-2),(x+42,y-2),(x+45,y),(x,y)],'d6b883')
            wood(c,x,y,45,6,930+j,ramp=('af8a55','dbb981','7c633f'))
            c.ellipse(x+3,y+1,7,3,'b9a06b')
            c.line(x+4,y+2,x+8,y+2,'796440')
        for x in [16,38]:
            c.rect(x,48,2,30,'5a6549')
            c.rect(x,64,3,3,'a8ae87')
        c.save('town_workshop_front')
        hours()

    def hours():
        c=Canvas(72,100)
        for x in [7,61]:
            wood(c,x,7,5,91,x+950,True,ramp=('795d39','b5945b','554b32'))
        wood(c,4,6,65,7,988)
        # Two short iron links connect the board to its own grounded frame.
        for x in [23,53]:
            c.line(x,13,x,27,'4a5641',2)
            c.line(x+1,14,x+1,26,'a5ad84')
            bolt(c,x-1,10)
        c.rect(12,26,49,58,'5b4d33')
        for j,y in enumerate(range(28,82,9)):
            wood(c,14,y,45,9,1001+j,ramp=('bf9b64','dcc18b','a08051'))
        wood(c,12,26,49,4,1018)
        wood(c,12,81,49,4,1019)
        trade_mark(c,23,29,28,24)
        # A rubbed, pale wood field keeps the live text clear of heavy grain.
        c.rect(16,55,41,24,'d1b17a')
        c.line(17,55,55,55,'e4cb96')
        c.line(20,78,53,78,'b49561')
        for x in [15,57]:
            bolt(c,x,28)
            bolt(c,x,81)
        c.save('workshop_hours')

    return workshop
