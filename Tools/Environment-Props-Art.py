"""Coastal workboat, fishing stores and stacked woodland timber, in original pixel art."""
import math
import random


def install(api):
    Canvas = api['Canvas']

    def stroke(c, points, colour, width=1):
        for a, b in zip(points, points[1:]):
            c.line(*a, *b, colour, width)

    def grain(c, seed, vertical=False, density=34):
        """Texture only the existing surface; do not roughen its silhouette."""
        r = random.Random(seed)
        original = c.p[:]
        for _ in range(c.w*c.h//density):
            x, y = r.randrange(c.w), r.randrange(c.h)
            if not original[y*c.w+x][3]:
                continue
            base = original[y*c.w+x]
            change = r.choice([-15, -9, 10, 16])
            colour = tuple(max(0, min(255, v+change)) for v in base[:3])
            for i in range(r.randrange(2, 8)):
                xx, yy = (x, y+i) if vertical else (x+i, y)
                if xx < c.w and yy < c.h and original[yy*c.w+xx] == base:
                    c.dot(xx, yy, colour)

    def boat():
        c = Canvas(160, 82)
        # A shallow three-quarter view: aft gunwale, open bilge, seats, then near hull.
        outline = [(5,30),(17,23),(44,17),(117,17),(144,23),(155,30),
                   (147,48),(132,62),(111,69),(43,69),(23,58),(11,44)]
        c.poly(outline, '334e4b')
        c.poly([(9,30),(20,25),(45,20),(116,20),(141,26),(150,30),
                (129,44),(47,50),(22,41)], 'b19566')
        c.poly([(15,31),(25,27),(47,23),(115,23),(137,28),(145,31),
                (125,42),(48,46),(27,39)], '494d3d')
        floor = Canvas(160, 82)
        floor.poly([(27,32),(48,27),(114,27),(133,32),(119,40),(50,44)], '92724b')
        for y in range(29,45,4):
            floor.line(25,y,135,y-3,'b69a68')
        # Clip the floorboard strokes back to the bilge plane.
        floor_mask = Canvas(160, 82)
        floor_mask.poly([(27,32),(48,27),(114,27),(133,32),(119,40),(50,44)], 'ffffff')
        floor.p = [p if m[3] else (0,0,0,0) for p,m in zip(floor.p,floor_mask.p)]
        grain(floor, 401)
        c.blit(floor,0,0,160,82)
        for x in (37,73,121):
            stroke(c,[(x,25),(x+4,30),(x+3,42)],'63543d',2)
            stroke(c,[(x-1,25),(x+2,30),(x+1,41)],'c2a473')
        # Transverse thwarts join both sides; their thickness shades the interior.
        for points in [[(45,23),(54,23),(62,46),(51,47)],
                       [(105,23),(114,24),(106,44),(96,45)]]:
            c.poly([(x,y+3) for x,y in points], '5d503b')
            c.poly(points, 'c7a976')
            c.line(*points[0],*points[-1],'e1c695')
            c.line(points[0][0]+4,points[0][1]+3,points[-1][0]+4,points[-1][1]-2,'a5895c')
            for x,y in [points[0],points[-1]]:
                c.dot(x+3,y,'6b6550')
        # One complete oar is stowed inside, with a recognisable broad blade.
        c.line(63,29,126,29,'594e37',3)
        c.line(63,28,126,28,'d7b77e')
        c.poly([(124,26),(136,25),(142,28),(136,31),(124,30)],'b89861')
        c.line(126,27,137,27,'e0c28b')
        c.ellipse(23,27,15,8,'c4ab79');c.ellipse(26,29,9,4,'716044')
        c.ellipse(28,30,5,2,'bda274')
        hull = Canvas(160,82)
        hull.poly([(5,31),(22,40),(47,46),(115,42),(143,34),(155,30),
                   (147,48),(132,62),(111,69),(43,69),(23,58),(11,44)], '507b77')
        hull.poly([(12,43),(30,54),(48,61),(110,59),(132,52),(147,42),
                   (132,62),(111,69),(43,69),(23,58)], '416561')
        hull.poly([(25,53),(44,60),(65,60),(64,64),(43,65),(29,59)],'9b8259')
        grain(hull, 831, density=23)
        c.blit(hull,0,0,160,82)
        for line in [[(9,36),(25,46),(47,53),(112,50),(136,43),(151,35)],
                     [(16,46),(31,55),(48,61),(110,59),(130,53),(143,44)]]:
            stroke(c,line,'304f4d')
            stroke(c,[(x,y+1) for x,y in line],'71948a')
        stroke(c,[(27,59),(45,67),(111,67),(131,60)],'364f47',2)
        # The continuous rub rail describes the opening without exposed braces.
        stroke(c,[(6,30),(22,40),(47,47),(115,43),(143,35),(154,30)],'66553e',4)
        stroke(c,[(6,29),(22,39),(47,46),(115,42),(143,34),(154,29)],'d1b380',2)
        stroke(c,[(8,28),(22,25),(45,19),(116,19),(141,25),(153,29)],'dfc592')
        for x,y in [(24,45),(48,51),(79,50),(112,48),(136,41),(33,57),(59,63),(110,62)]:
            c.dot(x,y,'b6b998')
        for x,y in [(53,23),(104,43)]:
            c.rect(x,y,5,3,'455c53');c.rect(x+1,y,3,1,'c4c3a2')
        c.save('rowboat')

    def barrel():
        c = Canvas(64, 88)
        body = Canvas(c.w, c.h)
        wood = ['8a6b47', 'a07b4f', 'bb935c', 'c09b67', 'ad8553', '9d7449', '8b6542', '785a40', '664d37']
        for y in range(13, 81):
            t = (y - 13) / 68
            half = 21 + 6 * math.sin(t * math.pi)
            for x in range(round(32 - half), round(32 + half)):
                u = (x + .5 - (32 - half)) / (2 * half)
                stave = min(8, int(u * 9))
                colour = wood[stave]
                if u < .025 or u > .97 or (u * 9) % 1 < .14:
                    colour = '5e4a34'
                body.dot(x, y, colour)
        grain(body, 822, True, 19)
        c.ellipse(11, 72, 42, 11, '5e4a34')
        c.ellipse(13, 74, 38, 8, '927249')
        c.blit(body, 0, 0, c.w, c.h)
        for band in [25, 47, 70]:
            half = round(21 + 6 * math.sin((band - 13) / 68 * math.pi))
            for x in range(32 - half, 32 + half):
                curve = round(4 * (1 - ((x + .5 - 32) / half) ** 2))
                y = band + curve
                c.rect(x, y, 1, 5, '516962')
                c.dot(x, y, '8d9c89' if x < 37 else '6a8477')
                c.dot(x, y + 4, '374f49')
            for x in [32 - half + 7, 35, 32 + half - 6]:
                y = band + round(4 * (1 - ((x + .5 - 32) / half) ** 2))
                c.dot(x, y + 2, 'c1c1a0')
                c.dot(x, y + 3, '3b544d')
        c.ellipse(10, 5, 44, 17, '574832')
        c.ellipse(11, 6, 42, 14, 'cfb17d')
        top = Canvas(c.w, c.h)
        top.ellipse(14, 8, 36, 10, 'a98858')
        for y in [11, 14, 17]:
            for x in range(14, 51):
                if top.p[y * c.w + x][3]:
                    top.dot(x, y, '795f3c')
        grain(top, 186, density=30)
        c.blit(top, 0, 0, c.w, c.h)
        c.ellipse(35, 10, 7, 5, '775b3b')
        c.ellipse(36, 10, 5, 3, 'c5a470')
        c.line(19, 7, 43, 7, 'e3ca97')
        c.save('barrel')

    def crate():
        c = Canvas(88, 74)
        c.poly([(8, 21), (24, 8), (81, 8), (64, 21)], 'c3a576')
        c.poly([(64, 21), (81, 8), (81, 56), (64, 69)], '876844')
        c.rect(8, 21, 56, 48, 'ab8551')
        for x in [18, 29, 40, 51, 62]:
            c.line(x, 20, x + 16, 8, '8e7046')
            c.line(x - 1, 20, x + 15, 9, 'd1b686')
        for y in range(29, 64, 8):
            c.rect(9, y, 55, 1, '7e5f3e')
            c.rect(9, y + 1, 55, 1, 'b89360')
            c.line(64, y, 80, y - 12, '674f36')
            c.line(64, y + 1, 80, y - 11, '9c7b4f')
        grain(c, 995, density=18)
        for x in [8, 59]:
            c.rect(x, 21, 5, 48, 'b79561')
            c.rect(x + 1, 22, 1, 46, 'd7b782')
        for y in [21, 64]:
            c.rect(8, y, 56, 5, 'c3a16a')
            c.line(8, y, 63, y, 'e0bd86')
            c.line(9, y + 4, 63, y + 4, '876744')
            c.poly([(64, y), (81, y - 13), (81, y - 9), (64, y + 4)], 'a38355')
            c.line(64, y, 80, y - 12, 'c5a471')
        c.line(79, 14, 79, 55, 'b29460', 2)
        c.line(64, 24, 64, 68, 'd2b17a')
        c.ellipse(28, 41, 12, 5, '665b41')
        c.poly([(38, 43), (44, 39), (44, 46)], '665b41')
        c.dot(30, 42, 'c4a66b')
        for x, y in [(11, 23), (61, 23), (11, 66), (61, 66), (78, 13), (78, 55)]:
            c.dot(x, y, '555643')
            c.dot(x, y - 1, 'dbc99e')
        c.save('crate')


    def fish(c,x,y,w,h,left=False):
        fishart=Canvas(w+1,h+3)
        fishart.poly([(w-8,4),(w,1),(w-1,h),(w-8,h-3)],'648b88')
        fishart.ellipse(0,2,w-6,h-2,'426c6c')
        fishart.ellipse(1,2,w-9,h-4,'91b5ac')
        fishart.ellipse(2,3,w-12,3,'cfdbbf')
        fishart.poly([(9,3),(13,0),(18,3)],'6f9690')
        fishart.line(7,4,8,h-3,'5a8279')
        fishart.rect(3,4,2,2,'2d4f49');fishart.dot(3,4,'e7e3c6')
        fishart.line(12,h-3,w-10,h-3,'cfdbc1')
        for xx in range(12,w-9,4):fishart.dot(xx,6,'b0cab5')
        if not left:
            fishart.p=[fishart.p[yy*fishart.w+fishart.w-1-xx] for yy in range(fishart.h) for xx in range(fishart.w)]
        c.blit(fishart,x,y,fishart.w,fishart.h)

    def basket():
        c = Canvas(88, 72)
        # The front, opening and right side share a consistent perspective.
        c.poly([(8, 34), (23, 23), (81, 23), (66, 34)], 'a78455')
        c.poly([(14, 34), (26, 26), (75, 26), (63, 34)], '3c5b51')
        catch = Canvas(c.w, c.h)
        fish(catch, 25, 21, 34, 12, True)
        fish(catch, 42, 26, 28, 11)
        fish(catch, 17, 30, 35, 12, True)
        # Clip the exposed catch to the inside edges of the box.
        mask = Canvas(c.w, c.h)
        mask.poly([(13, 34), (19, 20), (27, 18), (76, 18), (75, 26), (63, 37), (13, 37)], 'ffffff')
        catch.p = [pixel if allowed[3] else (0, 0, 0, 0) for pixel, allowed in zip(catch.p, mask.p)]
        c.blit(catch, 0, 0, c.w, c.h)
        c.rect(8, 36, 58, 31, '956e45')
        for y in range(37, 65, 4):
            for x in range(10, 65):
                weave = (x + (2 if y % 8 == 1 else 0)) % 5
                if weave < 4:
                    c.dot(x, y, 'bb955d')
                    c.dot(x, y + 1, 'c6a46a' if weave < 2 else 'a27b50')
        c.poly([(66, 34), (81, 23), (81, 56), (66, 67)], '75573d')
        for y in range(38, 65, 4):
            c.line(67, y, 80, y - 10, 'a78453')
            c.line(67, y + 1, 80, y - 9, '86643e')
        for x in [10, 62]:
            c.rect(x, 38, 2, 27, 'd0ac74')
            c.rect(x + 2, 38, 1, 27, '79593a')
        c.rect(8, 33, 59, 5, 'bb945e')
        c.rect(8, 33, 59, 1, 'ddbd84')
        c.line(66, 33, 80, 23, 'd3b17b', 2)
        c.line(66, 37, 80, 27, 'a48154', 2)
        c.rect(9, 65, 57, 2, '694f35')
        c.line(66, 65, 80, 55, 'b3935e', 2)
        for x in [11, 63]:
            c.dot(x, 35, '614e34')
        c.save('fishbasket')

    def rocks():
        c = Canvas(128, 78)
        for polygon, top, bevel, face in [
            ([(43, 46), (50, 25), (68, 14), (96, 19), (111, 34), (109, 49), (94, 63), (55, 64)],
             [(49, 35), (68, 15), (95, 20), (106, 32), (86, 41), (58, 42)],
             [(86, 41), (106, 32), (110, 35), (108, 49), (94, 61), (86, 57)], '829184'),
            ([(9, 59), (18, 44), (30, 36), (53, 37), (68, 48), (63, 63), (52, 71), (20, 72)],
             [(17, 47), (30, 37), (51, 38), (64, 46), (51, 53), (28, 54)],
             [(51, 53), (64, 46), (67, 49), (62, 63), (52, 69)], '809285'),
            ([(69, 64), (80, 51), (95, 48), (111, 51), (120, 59), (117, 68), (106, 72), (82, 73)],
             [(76, 57), (95, 49), (110, 52), (118, 58), (101, 62), (88, 63)],
             [(101, 62), (118, 58), (119, 60), (116, 68), (106, 71)], '7e8d80'),
        ]:
            c.poly(polygon, '4f655d')
            c.poly(top, 'aeb9a4')
            c.poly(bevel, face)
            c.line(*top[1], *top[2], 'c0c6ad')
            c.line(*top[-2], *top[-1], '929f8b')
        grain(c, 612, density=15)
        stroke(c, [(55, 43), (61, 47), (59, 51), (64, 54)], '697c70')
        stroke(c, [(30, 55), (36, 59), (35, 63)], '435b53')
        c.save('shore_rocks')


    def log(c,x,y,length,r,seed):
        end=x+length
        body=Canvas(c.w,c.h)
        body.ellipse(x-3,y-r+1,8,r*2-2,'634b36')
        body.poly([(x,y-r),(end,y-r+2),(end+2,y+r),(x,y+r-2)],'75513b')
        body.poly([(x,y-r),(end,y-r+2),(end,y-r+5),(x,y-r+4)],'aa8053')
        body.poly([(x,y+r-5),(end,y+r-3),(end,y+r),(x,y+r-2)],'4f4233')
        grain(body,seed,density=17)
        c.blit(body,0,0,c.w,c.h)
        stroke(c,[(x+2,y-2),(x+length//3,y-3),(end-7,y)],'513f31')
        stroke(c,[(x+4,y+3),(x+length//2,y+2),(end-9,y+4)],'b18a5b')
        c.ellipse(x+length//3,y-4,8,4,'5a4432')
        c.line(x+length//3+2,y-2,x+length//3+5,y-2,'a47c50')
        c.ellipse(end-8,y-r+1,18,r*2,'483f30')
        c.ellipse(end-6,y-r+2,15,r*2-2,'c29d65')
        c.ellipse(end-4,y-r+4,11,r*2-6,'8f6d44')
        c.ellipse(end-3,y-r+5,9,r*2-8,'d4b17a')
        c.ellipse(end-1,y-r+7,5,max(3,r*2-12),'a7814e')
        c.dot(end+1,y+1,'715737')
        c.line(end+1,y+1,end+6,y+6,'7c603e')
        c.line(end-4,y-r+3,end-1,y-3,'7c603e')
        c.dot(end-2,y-r+2,'e6c58b')

    def logs():
        c=Canvas(112,80)
        # A compact patch of compressed earth belongs underneath the timber.
        # The bottom row shares one visible contact plane (source y=72.5).
        for end in [54,76,98]:
            c.ellipse(end-8,70,16,4,(54,61,39,105))
        for i,values in enumerate([(51,62,47,10),(33,62,43,10),(14,62,40,10),
                                   (45,44,42,10),(24,44,41,10),(33,26,43,11)]):
            log(c,*values,914+i)
        for x,y in [(12,75),(35,76),(91,75)]:
            c.poly([(x,y),(x+5,y-1),(x+8,y+1),(x+2,y+2)],'a07b4e')
            c.line(x+1,y,x+4,y,'d0ae73')
        for x in [17,46,83,105]:
            c.line(x,77,x-2,72,'7f9053')
            c.line(x,77,x+2,73,'96a064')
        c.save('forest_logs')

    def beach_props():
        barrel()
        crate()
        basket()
        rocks()

    def environment_props():
        boat()
        beach_props()
        logs()

    api['beach_props'] = beach_props
    api['environment_props']=environment_props
    api['forest_logs']=logs
