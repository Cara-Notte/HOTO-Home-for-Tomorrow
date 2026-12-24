"""Hand-joined cedar garden furniture and split-rail fences, drawn as pixel surfaces."""
import random


def install(api):
    Canvas = api['Canvas']

    def timber(c, points, seed, ramp=('99784f','c9a878','6e573d'), vertical=False):
        layer=Canvas(c.w,c.h)
        layer.poly(points,ramp[0])
        mask=layer.p[:]
        r=random.Random(seed)
        xs=[p[0] for p in points];ys=[p[1] for p in points]
        left,right=int(min(xs)),int(max(xs))
        top,bottom=int(min(ys)),int(max(ys))
        for _ in range(max(4,(right-left)*(bottom-top)//26)):
            x=r.randrange(left,max(left+1,right));y=r.randrange(top,max(top+1,bottom))
            colour=r.choice(ramp[1:])
            for i in range(r.randrange(2,10)):
                xx,yy=(x,y+i) if vertical else (x+i,y)
                if 0<=xx<c.w and 0<=yy<c.h and mask[yy*c.w+xx][3]:
                    layer.dot(xx,yy,colour)
        c.blit(layer,0,0,c.w,c.h)

    def line(c,points,col,width=1):
        for a,b in zip(points,points[1:]):c.line(*a,*b,col,width)

    def fence(name,seed):
        c=Canvas(240,108)
        posts=[14,66,118,170,222]
        # Rails enter the post faces at matching heights. Their narrow top planes
        # and underside shade describe depth without loose or diagonal braces.
        for row,levels in enumerate([[34,33,35,34,35],[65,64,66,65,65]]):
            for bay,(a,b) in enumerate(zip(posts,posts[1:])):
                ya,yb=levels[bay],levels[bay+1]
                pts=[(a,ya),(b,yb),(b,yb+10),(a,ya+10)]
                timber(c,pts,seed+bay+row*13,('9c815b','c2aa7d','796449'))
                c.poly([(a,ya-3),(b,yb-3),(b,yb),(a,ya)],'c8b38a')
                c.line(a,ya-3,b,yb-3,'e0cba0')
                c.line(a,ya+10,b,yb+10,'5f583e')
                # A small bark knot and a short split follow the grain.
                x=a+21+(seed+bay)%9;y=round((ya+yb)/2)+5
                c.ellipse(x,y,8,3,'746046');c.line(x+2,y+1,x+5,y+1,'bda172')
                c.line(x+7,y+2,x+15,y+3,'806a4b')
        for i,x in enumerate(posts):
            c.ellipse(x-10,97,22,7,(55,69,44,72))
            # Broad, chamfered posts with a narrow shaded return face.
            timber(c,[(x-7,15),(x+5,15),(x+5,99),(x-7,99)],seed+70+i,
                   ('aa8e63','d0b78a','806a4c'),True)
            c.poly([(x+5,15),(x+9,12),(x+9,96),(x+5,100)],'77644b')
            c.line(x+6,19,x+6,94,'99825b')
            c.poly([(x-7,15),(x-3,10),(x+6,10),(x+9,12),(x+5,16)],'d5bf94')
            c.line(x-6,15,x+4,15,'ead3a4')
            c.line(x-7,18,x-7,95,'c5ae7f')
            for y in [39+(i%2),70+(i%2)]:
                c.ellipse(x-3,y-2,4,4,'695a40');c.dot(x-2,y-1,'d7bf8c')
            c.ellipse(x-3,79-(i%3)*10,4,8,'816a49')
            c.line(x-1,81-(i%3)*10,x,84-(i%3)*10,'d2b889')
            c.line(x+2,88,x+2,98,'726349')
            # Weathering becomes darker at the buried foot; grass meets that edge.
            c.rect(x-6,96,11,4,'796d4d')
            c.line(x-8,100,x+7,100,'56633e')
            for dx,h in [(-9,5),(-5,3),(5,4),(9,6)]:
                c.line(x+dx,102,x+dx-1,102-h,'7d9052')
        c.save(name)

    def bench():
        c=Canvas(144,104)
        # Rear legs/uprights sit behind the seat and front frame.
        for x in [30,109]:
            c.ellipse(x-2,87,13,4,(51,66,43,90))
            timber(c,[(x-3,10),(x+3,10),(x+7,89),(x,89)],90+x,
                   ('786044','a98d5f','554c37'),True)
            c.line(x-2,12,x+1,85,'c4a577')
        # Three rounded, bevel-ended back boards with open gaps.
        for i,y in enumerate([14,28,42]):
            pts=[(18,y+2),(21,y),(123,y),(126,y+2),(126,y+10),(18,y+10)]
            timber(c,pts,310+i,('aa8353','d3ae78','795d3f'))
            c.line(21,y,122,y,'e1c18c')
            c.line(19,y+10,124,y+10,'5f5038')
            c.ellipse(52+i*21,y+4,8,3,'785c3c')
            c.line(54+i*21,y+5,57+i*21,y+5,'c49e69')
            for x in [31,113]:
                c.rect(x,y+4,2,2,'4b5546');c.dot(x,y+4,'b9b99b')
        # Side supports and stretcher join actual legs, leaving the underside open.
        for pts in [[(21,67),(34,61),(38,89),(32,89)],
                    [(113,61),(122,67),(122,99),(116,99)]]:
            timber(c,pts,733+pts[0][0],('6e553c','ab8959','4d4934'),True)
        c.rect(26,82,91,5,'72593e');c.rect(28,82,87,1,'b49865')
        # Three seat boards recede towards the backrest, with a thick front lip.
        for i,(y1,y2) in enumerate([(52,56),(57,61),(62,66)]):
            inset1=(66-y1)*.9;inset2=(66-y2)*.9
            pts=[(13+inset1,y1),(131-inset1,y1),(131-inset2,y2),(13+inset2,y2)]
            timber(c,pts,800+i,('bc9863','dfbf86','94754f'))
            c.line(14+inset1,y1,130-inset1,y1,'e4c996')
        timber(c,[(12,67),(132,67),(130,74),(14,74)],917,
               ('a27c4e','caa370','6f543a'))
        c.line(13,67,131,67,'e2bf86')
        # Front soles share the source contact line y=100.5.
        for x in [20,120]:
            c.ellipse(x-7,99,14,3,(47,63,40,95))
            timber(c,[(x-4,73),(x+4,73),(x+5,100),(x-5,100)],155+x,
                   ('967248','c3a170','68513a'),True)
            c.line(x-3,76,x-3,97,'d1af7b')
            c.rect(x-5,98,10,3,'4e4c35')
            c.rect(x-4,76,2,2,'4b5341')
        # Armrests have a top plane and supported uprights on both sides.
        for x in [19,123]:
            timber(c,[(x-2,51),(x+2,51),(x+2,68),(x-2,68)],270+x,
                   ('927046','c2a16c','68513a'),True)
        for pts in [[(14,46),(32,46),(36,49),(18,49)],
                    [(108,46),(126,46),(130,49),(112,49)]]:
            c.poly([(x,y+3) for x,y in pts],'70573c')
            timber(c,pts,965+pts[0][0],('b69361','dfbe87','8e704a'))
            c.line(*pts[0],*pts[1],'e6c995')
        c.save('bench')

    def garden_props():
        bench()
        fence('garden_fence_left',517)
        fence('garden_fence_right',691)

    api['bench']=bench
    api['garden_props']=garden_props
