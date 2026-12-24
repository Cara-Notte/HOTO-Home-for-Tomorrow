"""Coastal clinic: finished materials, mounted signs and supported medicine."""
import math
import random


def create(api):
    Canvas = api['Canvas']

    def wood(c, x, y, w, h, seed, vertical=False, ramp=('97794f', 'c4a877', '6e5d42')):
        r = random.Random(seed)
        c.rect(x, y, w, h, ramp[0])
        c.rect(x, y, 1 if vertical else w, h if vertical else 1, ramp[1])
        c.rect(x+w-1 if vertical else x, y if vertical else y+h-1, 1 if vertical else w, h if vertical else 1, ramp[2])
        for _ in range(max(2, w*h//38)):
            xx, yy = r.randrange(x+1, x+max(2,w-1)), r.randrange(y+1, y+max(2,h-1))
            if vertical:
                c.line(xx, yy, xx, min(y+h-2, yy+r.randrange(2,8)), r.choice(ramp[1:]))
            else:
                c.line(xx, yy, min(x+w-2, xx+r.randrange(2,9)), yy, r.choice(ramp[1:]))

    def medical_cross(c, cx, cy, span, bar, ink='39755c'):
        # Odd dimensions give four exactly equal arms and integer-pixel symmetry.
        assert span % 2 == bar % 2 == 1 and span > bar
        half, stem = span//2, bar//2
        c.rect(cx-stem, cy-half, bar, span, ink)
        c.rect(cx-half, cy-stem, span, bar, ink)

    def facade_edges(c, top, height):
        # Identical columns in both sprite layers keep the blue-green corner
        # lines continuous from the eaves through the lower wall to the ground.
        c.rect(20,top,3,height,'73988b')
        c.rect(23,top,2,height,'c7cdb0')
        c.rect(231,top,2,height,'c7cdb0')
        c.rect(233,top,3,height,'73988b')

    def masonry_base(c, top):
        c.rect(25,top,206,18,'8d9a80')
        for row,y in enumerate([top+2,top+10]):
            for x in range(25-(12 if row else 0),231,24):
                left=max(25,x+1)
                right=min(230,x+22)
                c.rect(left,y,right-left+1,6,'b4b79a' if (x//24)%2 else 'c2bea0')
                c.rect(left,y,max(1,right-left),1,'ddd6b3')
                c.rect(left+2,y+4,max(0,right-left-4),1,'a5ac91')

    def bottle(c, x, base, h, tint, width=8):
        top = base-h
        c.rect(x+2, top, width-4, 3, 'c4a571')
        c.rect(x+2, top, width-4, 1, 'ead3a2')
        c.rect(x+2, top+3, width-4, 2, '668b79')
        c.poly([(x+2,top+4),(x+width-2,top+4),(x+width,top+7),
                (x+width,base),(x,base),(x,top+7)], '3f5d51')
        c.rect(x+1, top+7, width-2, h-8, tint)
        c.rect(x+2, top+7, 1, max(2,h-10), 'c3d5b7')
        c.rect(x+2, base-7, width-3, 4, 'eadfbd')
        c.rect(x+3, base-6, max(1,width-5), 1, 'a0926d')
        c.rect(x+1, base-1, width-2, 1, '526c56')

    def cabinet(c, x, width, seed):
        # Recessed backboard and continuous uprights connect both shelves to the wall.
        c.rect(x-1, 130, width+2, 62, '354d40')
        wood(c, x, 131, width, 59, seed, True, ('879178','aab298','626e57'))
        for xx in [x, x+width-3]:
            wood(c, xx, 130, 3, 62, seed+xx, True)
        wood(c, x, 130, width, 4, seed+1)
        for row, base in enumerate([155, 182]):
            c.rect(x+3, base-1, width-6, 1, '4b5742')
            wood(c, x+1, base, width-2, 4, seed+row+2)
            for xx in [x+3, x+width-8]:
                wood(c, xx, base+4, 4, 4, seed+xx+row, True)
            bottle(c, x+5, base, 17-row*2, '89aa91' if row == 0 else 'b49a64')
            bottle(c, x+18, base, 13+row*2, '819f9f', 9)
        for xx in [x+1, x+width-2]:
            c.dot(xx, 132, 'ded0a0')
            c.dot(xx, 189, '4f5137')

    def window(c, x):
        c.ellipse(x, 102, 21, 25, '768973')
        c.rect(x, 114, 21, 68, '768973')
        c.ellipse(x+2, 104, 17, 23, 'ece0bd')
        c.rect(x+2, 115, 17, 64, 'ece0bd')
        c.ellipse(x+5, 108, 11, 20, '7eaaa0')
        c.rect(x+5, 117, 11, 57, '93b7a6')
        c.poly([(x+6,118),(x+9,113),(x+9,149),(x+6,154)], 'c8dac3')
        c.poly([(x+12,140),(x+15,135),(x+15,159),(x+12,164)], 'b5d0bb')
        c.rect(x+9, 109, 3, 66, 'e0d3ac')
        for yy in [130,153]:
            c.rect(x+5, yy, 11, 3, 'e8d9b3')
            c.rect(x+5, yy+2, 11, 1, 'b1b69b')
        wood(c, x-1, 180, 23, 4, x+99, ramp=('a4b096','d4d3b3','778a70'))

    def clinic():
        c = Canvas(256, 248)
        # Continuous plaster and quiet corner bands leave clear wall around windows.
        c.rect(20, 77, 216, 168, 'b5baa0')
        r = random.Random(138)
        for y in range(81,235):
            for x in range(25,231):
                col = 'e2d7b5'
                if (x*7+y*13)%71 == 0:
                    col = r.choice(['d4ccaa','eee1bf','dcd3b0'])
                c.dot(x,y,col)
        facade_edges(c,86,159)
        # Individual lapped green slate tiles, clipped to the hipped roof.
        mask = Canvas(256,248)
        mask.poly([(16,80),(44,36),(212,36),(240,80)], 'ffffff')
        for y in range(35,82):
            for x in range(15,243):
                if not mask.p[y*256+x][3]:
                    continue
                row = (y-36)//7
                u = (x+6*(row%2))%14
                v = (y-36)%7
                col = ['628b7c','6e9581','587f73'][(x//14+row)%3]
                if v == 0 or u == 0:
                    col = '3d6257'
                elif v == 1 and 1 < u < 12:
                    col = 'a0b49a'
                elif v == 5 and u > 2:
                    col = '4b7266'
                c.dot(x,y,col)
        c.rect(44,35,168,3,'b6c2a2')
        wood(c,16,80,224,6,212,ramp=('a1b194','d4d3b0','687f67'))
        c.rect(25,86,206,4,'9eac8d')
        window(c,34)
        window(c,201)
        c.rect(66,124,124,80,'50654f')
        c.rect(70,128,116,73,'829479')
        c.rect(70,128,116,6,'61765c')
        for x in range(73,186,12):
            c.rect(x,135,1,65,'8c9d7f')
        cabinet(c,71,31,410)
        cabinet(c,154,31,510)
        # The top plaque contains the centred clinic name only.
        c.rect(82,96,92,26,'657e63')
        c.rect(85,99,86,20,'eee0b9')
        for x in [83,172]:
            for y in [97,120]:
                c.dot(x,y,'4d6350')
                c.dot(x+1,y,'e1cca0')
        masonry_base(c,227)
        facade_edges(c,86,159)
        c.save('town_clinic_back')
        top = Canvas(256,248)
        top.p[:123*256] = c.p[:123*256]
        top.save('town_clinic_roof')

        c = Canvas(256,84)
        # A service-window sill above a continuous plaster wall, with no doors,
        # drawer fronts, pulls or raised medallions.
        c.rect(20,32,216,50,'e2d7b5')
        for y in range(35,80):
            for x in range(25,231):
                if (x*7+y*13)%71==0:
                    c.dot(x,y,'d4ccaa')
        # Straight frontal sill, matching the centred service opening.
        c.rect(62,25,132,4,'e9dbb6')
        for x,y in [(75,26),(110,27),(176,26),(86,27)]:
            c.rect(x,y,3,1,'c4c7a5')
        wood(c,62,29,132,4,810,ramp=('c8c8a4','f0e0b9','8e9f83'))
        medical_cross(c,128,49,21,5)
        c.rect(25,62,206,3,'a3b197')
        masonry_base(c,64)
        facade_edges(c,32,50)
        c.save('town_clinic_front')
        hours()
        props()

    def hours():
        c = Canvas(72,100)
        for x in [12,56]:
            wood(c,x,73,5,25,x+12,True,('829979','c1c9a2','5a795f'))
        c.poly([(12,14),(60,14),(67,22),(67,81),(61,88),(11,88),(5,81),(5,22)],'587962')
        c.poly([(13,17),(59,17),(64,23),(64,80),(59,85),(13,85),(8,80),(8,23)],'bcc6a5')
        c.poly([(15,21),(57,21),(60,26),(60,78),(56,81),(16,81),(12,77),(12,27)],'e6dfbd')
        for y in range(25,79,8):
            for x in range(16+(y%3),58,13):
                c.dot(x,y,'d9d7b4')
        medical_cross(c,36,38,19,5)
        for x in [11,61]:
            for y in [23,80]:
                c.dot(x,y,'776c44')
                c.dot(x+1,y,'d7c28e')
        c.line(15,18,57,18,'f5eac7')
        c.save('clinic_hours')

    def props():
        # Separate, foot-anchored sprites with the bottom pixel at their ground plane.
        c=Canvas(48,64)
        c.poly([(7,42),(41,42),(36,61),(13,61)],'9e744e')
        c.poly([(9,44),(24,44),(22,60),(14,60)],'bd9263')
        c.rect(12,60,25,4,'715a3d')
        c.ellipse(5,38,38,8,'c3a16d')
        c.ellipse(9,39,30,4,'4d5136')
        c.line(24,41,23,14,'4e6c42',2)
        for bx,by,tx,ty in [(24,37,10,32),(24,32,38,27),(23,27,10,20),
                            (23,22,35,13),(23,18,20,5)]:
            dx,dy=tx-bx,ty-by
            length=math.hypot(dx,dy)
            nx,ny=-dy/length,dx/length
            left=(bx+dx*.4+nx*4,by+dy*.4+ny*4)
            right=(bx+dx*.65-nx*4,by+dy*.65-ny*4)
            c.poly([(bx,by),left,(tx,ty),right],'527b46')
            c.poly([(bx,by),left,(tx,ty)],'89a861')
            c.line(bx,by,tx,ty,'b1c47b')
        c.save('clinic_herb_pot')
        c=Canvas(48,48)
        c.poly([(5,18),(35,18),(44,13),(14,13)],'b3c19e')
        c.rect(5,19,31,25,'64866c')
        c.poly([(36,19),(44,14),(44,39),(36,44)],'486b55')
        c.rect(5,18,31,4,'c4c9a3')
        c.line(36,19,44,14,'dde0bb',2)
        for x in [8,30]:
            c.rect(x,22,3,4,'b8a06b')
            c.rect(x,43,4,5,'405d48')
        medical_cross(c,20,32,13,3,'f2e7c6')
        c.save('clinic_medical_chest')

    return clinic
