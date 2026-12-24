"""Original coastal oaks with rounded bark, branch collars and grounded root flares."""
import math
import random


def install(api):
    Canvas=api['Canvas']

    def stroke(c,points,colour,width=1):
        for a,b in zip(points,points[1:]):c.line(*a,*b,colour,width)

    def nearest(path,x,y):
        best=None
        for a,b in zip(path,path[1:]):
            dx,dy=b[0]-a[0],b[1]-a[1]
            t=max(0,min(1,((x-a[0])*dx+(y-a[1])*dy)/max(1,dx*dx+dy*dy)))
            px,py=a[0]+t*dx,a[1]+t*dy
            distance=(x-px)**2+(y-py)**2
            length=math.hypot(dx,dy)
            nx,ny=dy/length,-dx/length
            if nx<0 or (abs(nx)<.01 and ny<0):nx,ny=-nx,-ny
            signed=(x-px)*nx+(y-py)*ny
            radius=a[2]+(b[2]-a[2])*t
            if best is None or distance<best[0]:best=(distance,signed/max(1,radius))
        return best[1]

    def wood(c,points,path,seed):
        surface=Canvas(c.w,c.h);surface.poly(points,'ffffff')
        mask=surface.p[:]
        r=random.Random(seed)
        # Broad light-to-shade clusters wrap around the trunk and each branch.
        ramp=['5b5039','ae9469','a48a60','91774f','806746','705b40','5b503b','484734']
        for y in range(c.h):
            for x in range(c.w):
                if not mask[y*c.w+x][3]:continue
                u=max(0,min(.999,(nearest(path,x+.5,y+.5)+1)/2))
                index=min(len(ramp)-1,int(u*len(ramp)))
                surface.dot(x,y,ramp[index])
        # Broken plates and short splinters follow the vertical bark grain.
        opaque=[(i%c.w,i//c.w) for i,p in enumerate(mask) if p[3]]
        for _ in range(len(opaque)//13):
            x,y=r.choice(opaque)
            colour=r.choice(['8c7654','a28b63','6d5d42','b39c71'])
            width=r.choice([1,1,2,3]);height=r.randrange(2,8)
            for yy in range(y,min(c.h,y+height)):
                xx=x+(1 if yy-y>height*.65 and r.random()<.35 else 0)
                for dx in range(width):
                    if xx+dx<c.w and mask[yy*c.w+xx+dx][3]:surface.dot(xx+dx,yy,colour)
        c.blit(surface,0,0,c.w,c.h)
        return mask

    def foliage(seed,variant):
        r=random.Random(seed*219)
        crown=Canvas(160,220)
        # Restore the saved rounded crown silhouettes, retaining current colour
        # and surface-lighting treatment inside those exact profiles.
        lobes=[(14,52,66,61),(52,14,72,75),(90,48,58,72),(28,90,92,55),(6,83,55,42)]
        if variant:lobes=[(12,48,66,64),(48,16,77,76),(91,45,59,73),(30,88,94,57),(7,83,53,43)]
        for x,y,w,h in lobes:
            crown.ellipse(x,y,w,h,'ffffff')
            crown.ellipse(x+1,y-4,w-5,h-8,'ffffff')
            crown.ellipse(x+4,y-4,w-17,h-19,'ffffff')
            crown.ellipse(x+7,y-1,w-29,h-30,'ffffff')
        mask=crown.p[:]
        grids={}
        for scale in [13,27]:
            grids[scale]={(gx,gy):r.random() for gx in range(15) for gy in range(20)}
        grids[7]={(gx,gy):r.random() for gx in range(25) for gy in range(34)}

        def noise(x,y,scale):
            gx,gy=int(x//scale),int(y//scale)
            u,v=x/scale-gx,y/scale-gy
            u=u*u*(3-2*u);v=v*v*(3-2*v)
            g=grids[scale]
            return (g[gx,gy]*(1-u)+g[gx+1,gy]*u)*(1-v)+(g[gx,gy+1]*(1-u)+g[gx+1,gy+1]*u)*v

        # Broad bough undersides support the lit leaf surfaces above them.
        shade=Canvas(160,220)
        for plane in [[(28,73),(40,68),(53,72),(66,68),(75,73),(85,67),
                       (102,64),(118,69),(115,75),(99,76),(84,82),(71,78),(55,81),(40,78)],
                      [(17,106),(30,100),(44,104),(56,103),(68,111),(76,110),
                       (74,117),(60,115),(46,119),(31,113)],
                      [(90,111),(103,107),(117,110),(130,103),(142,104),
                       (136,114),(121,120),(105,117),(95,121)]]:
            if variant:plane=[(x,y+4 if x<85 else y-3) for x,y in plane]
            shade.poly(plane,'ffffff')
        # Connected, warped bough surfaces provide volume inside the existing
        # irregular silhouette. Shading comes from their slopes and overlaps.
        boughs=[(86,36,29,24,19),(45,63,31,23,20),(116,65,31,26,18),
                (78,84,37,26,24),(29,104,25,18,17),(117,110,30,23,22),
                (78,129,34,19,19)]
        if variant:
            boughs=[(88,40,28,22,20),(48,65,32,25,18),(120,67,29,24,23),
                    (84,90,37,26,25),(28,107,26,21,19),(117,114,28,22,19),
                    (72,130,30,18,19)]
        heights=[0.0]*(160*220)
        for y in range(5,159):
            for x in range(1,159):
                nx,ny=(x-80)/78,(y-81)/77
                base=14*math.sqrt(max(.015,1-nx*nx-ny*ny))
                warp_x=(noise(x,y,27)-.5)*11
                warp_y=(noise(x+2,y+1,13)-.5)*5
                raised=0
                for cx,cy,rx,ry,height in boughs:
                    q=((x+warp_x-cx)/rx)**2+((y+warp_y-cy)/ry)**2
                    raised+=height*math.exp(-q*2.1)
                heights[y*160+x]=base+raised+(noise(x,y,13)-.5)*3.2+(noise(x,y,7)-.5)*2.4
        palette=['284834','35583a','476b3d','5a7d43','70924d',
                 '88a65c','9fba70','b4ca83','c3d292']
        light_length=math.sqrt(.55**2+.65**2+.75**2)
        tones=[-1]*(160*220)
        for y in range(9,153):
            for x in range(4,157):
                if not mask[y*160+x][3]:continue
                nx=(heights[y*160+x-2]-heights[y*160+x+2])*.25
                ny=(heights[(y-2)*160+x]-heights[(y+2)*160+x])*.25
                normal_length=math.sqrt(nx*nx+ny*ny+1)
                diffuse=max(0,(-.55*nx-.65*ny+.75)/(normal_length*light_length))
                light=.23+.61*diffuse+(noise(x,y,13)-.5)*.045
                if shade.p[y*160+x][3]:light-=.035
                here=heights[y*160+x]
                neighbours=(heights[y*160+x-3]+heights[y*160+x+3]+
                            heights[(y-3)*160+x]+heights[(y+3)*160+x])*.25
                light-=min(.10,max(0,neighbours-here)*.08)
                # A raised bough casts a cool shadow onto foliage below/right.
                for dx,dy,rise in [(3,4,3.5),(6,8,7),(9,12,10.5)]:
                    if x>=dx and y>=dy and mask[(y-dy)*160+x-dx][3] and heights[(y-dy)*160+x-dx]>here+rise:
                        light*=.78
                        break
                if not mask[(y-2)*160+x-2][3]:light+=.035
                if not mask[(y+2)*160+x+1][3]:light-=.06
                tone=max(0,min(len(palette)-1,int(light*8.1)))
                tones[y*160+x]=tone
                crown.dot(x,y,palette[tone])
        # Individual leaves are grouped into small directional sprays, clipped to
        # the crown. Their shades follow the supporting mass, not random confetti.
        pixels=[(i%160,i//160) for i,p in enumerate(mask) if p[3]]
        for _ in range(215):
            x,y=r.choice(pixels)
            direction=r.choice([-1,1])
            for j,(dx,dy) in enumerate([(0,0),(3,-2),(6,-1),(1,3),(5,3)]):
                xx,yy=x+dx*direction,y+dy
                if not (4<=xx<155 and 9<=yy<150):continue
                tone=tones[yy*160+xx]
                if tone<0:continue
                leaf=Canvas(160,220)
                leaf.poly([(xx,yy),(xx+2,yy-1),(xx+4,yy),(xx+2,yy+2),(xx,yy+1)],
                          palette[max(0,min(len(palette)-1,tone+(1 if j<3 else -1)))])
                for ly in range(max(0,yy-1),min(220,yy+3)):
                    for lx in range(max(0,xx),min(160,xx+5)):
                        if mask[ly*160+lx][3] and leaf.p[ly*160+lx][3]:crown.dot(lx,ly,leaf.p[ly*160+lx])
        return crown

    def tree(seed):
        variant=seed%2
        r=random.Random(seed*71)
        c=Canvas(160,220)
        # Earth contact is beneath the wood, so root tips sit in it.
        c.ellipse(53,205,62,10,(57,69,43,90))
        c.ellipse(65,207,39,6,(47,59,36,130))
        if not variant:
            main=[(55,211),(64,203),(70,191),(72,169),(71,142),(69,119),
                  (66,100),(71,91),(77,105),(78,86),(77,70),(82,64),(87,82),
                  (86,108),(87,134),(90,167),(93,191),(100,203),(113,211),
                  (100,212),(88,205),(84,212),(77,212),(77,202),(66,212)]
            path=[(81,73,4),(80,108,7),(80,141,10),(82,173,11),(84,196,14),(84,210,25)]
            branches=[([(76,159),(61,139),(44,115),(34,109),(37,103),(48,108),(65,128),(81,146)],
                       [(78,152,6),(59,132,5),(44,111,4),(36,107,3)]),
                      ([(84,140),(96,121),(113,104),(128,100),(130,94),(122,93),(110,98),(94,112),(82,126)],
                       [(85,134,6),(98,116,5),(113,101,4),(128,96,3)])]
        else:
            main=[(56,212),(65,201),(70,185),(69,169),(73,144),(76,119),
                  (75,103),(69,88),(72,82),(80,92),(82,71),(87,62),(91,65),
                  (87,94),(88,117),(87,140),(86,160),(88,184),(96,201),
                  (111,211),(99,212),(88,205),(83,212),(75,212),(76,202),(66,212)]
            path=[(87,68,4),(82,107,7),(80,140,9),(78,174,11),(83,198,14),(83,211,25)]
            branches=[([(76,155),(63,135),(48,126),(38,110),(43,106),(53,119),(67,126),(81,141)],
                       [(78,149,6),(63,131,5),(50,123,4),(41,109,3)]),
                      ([(84,142),(99,127),(107,108),(119,98),(127,95),(124,89),(115,94),(102,104),(94,121),(81,128)],
                       [(84,135,6),(98,123,5),(105,108,4),(123,94,3)])]
        for i,(shape,branchpath) in enumerate(branches):wood(c,shape,branchpath,seed*13+i)
        mask=wood(c,main,path,seed*31)
        details=Canvas(160,220)
        # Uneven, interrupted furrows bend with the trunk, rather than forming boards.
        for lane,u in enumerate([-.68,-.39,-.08,.25,.57,.78]):
            y=112+r.randrange(0,12)
            while y<207:
                end=min(209,y+r.randrange(7,20))
                points=[]
                for yy in range(y,end+1):
                    a,b=next(((a,b) for a,b in zip(path,path[1:]) if a[1]<=yy<=b[1]),(path[-2],path[-1]))
                    t=(yy-a[1])/max(1,b[1]-a[1]);cx=a[0]+(b[0]-a[0])*t;radius=a[2]+(b[2]-a[2])*t
                    xx=cx+u*radius+math.sin(yy*.22+lane*1.7)*.7
                    points.append((xx,yy))
                stroke(details,points,'554b35',2 if lane in [1,4] and y>170 else 1)
                if lane%2==0:stroke(details,[(x-1,y) for x,y in points],'b69c70')
                if end-y>12:
                    x,yy=points[len(points)//2]
                    details.line(x,yy,x+2,yy+4,'5d4e37')
                y=end+r.randrange(3,10)
        # Branch collars wrap into the main stem, with dark pockets underneath.
        stroke(details,[(72,145),(77,149),(81,150)],'baa071')
        stroke(details,[(72,147),(76,152),(80,153)],'554a34')
        stroke(details,[(83,128),(87,132),(91,134)],'a48a5f')
        if variant:
            stroke(details,[(87,151),(84,156),(85,163),(89,166)],'c0a473')
        else:
            stroke(details,[(74,178),(75,187),(72,193)],'ba9d6b')
        # Buttress ridges separate the roots; all terminate at the soil contact.
        stroke(details,[(78,187),(75,197),(66,208),(59,211)],'b2996b',2)
        stroke(details,[(81,193),(82,205),(79,211)],'aa8b5e',2)
        stroke(details,[(87,188),(91,199),(104,210)],'b3996b',2)
        stroke(details,[(76,194),(78,201),(75,209)],'554a34')
        stroke(details,[(88,197),(93,205),(100,211)],'4f4733',2)
        # Lichen and moss occur in small patches, leaving the bark readable.
        for i in range(34):
            x=r.randrange(69,100);y=r.randrange(180,213)
            details.rect(x,y,r.choice([1,2,3]),r.choice([1,2,4]),r.choice(['66764b','7c8753','8e9461']))
        for x,y in [(73,150),(88,179),(76,196)]:
            details.rect(x,y,2,3,'a4a077');details.dot(x+2,y+1,'bbb48a')
        details.p=[p if m[3] else (0,0,0,0) for p,m in zip(details.p,mask)]
        c.blit(details,0,0,160,220)
        crown=foliage(seed,variant)
        c.blit(crown,0,0,160,220)
        for x,h in [(60,5),(66,7),(96,6),(105,5),(112,4)]:
            c.line(x,214,x-2,214-h,'718549')
            c.line(x,214,x+2,211-h,'8a9657')
        c.save('tree'+str(variant))

    def owl_perch():
        bough=Canvas(50,32)
        rim=[(1,19),(10,17),(17,14),(21,10),(25,10),(28,9),(42,9),(47,6),(48,8),
             (44,14),(37,15),(30,15),(25,18),(15,23),(9,28),(1,29)]
        wood(bough,rim,[(1,24,6),(13,20,5),(23,15,4),(36,12,3),(47,8,2)],93)
        stroke(bough,[(2,21),(13,19),(20,15),(26,13),(34,12),(42,12)],'b39a70')
        stroke(bough,[(9,24),(19,20),(26,16),(34,13)],'554835')
        stroke(bough,[(17,18),(22,17),(25,14),(30,14)],'a0845f')
        stroke(bough,[(25,10),(30,10),(35,10),(40,10)],'aaa474')
        for x,y in [(21,12),(23,11),(27,10),(40,10),(41,11)]: bough.dot(x,y,'798457')
        bough.save('oak_owl_perch')

    api['tree']=tree
    api['owl_perch']=owl_perch
