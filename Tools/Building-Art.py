"""Distinct coastal businesses and structural house progression.

Installed by Generate-Coastal-Art.py; uses its deterministic, code-authored pixel
canvas. All stages keep the same front-door threshold and source dimensions.
"""
import random
import runpy
from pathlib import Path


def install(api):
    Canvas = api['Canvas']
    window = api['window']
    market = runpy.run_path(str(Path(__file__).with_name('Market-Art.py')))['create'](api)
    clinic = runpy.run_path(str(Path(__file__).with_name('Clinic-Art.py')))['create'](api)
    workshop = runpy.run_path(str(Path(__file__).with_name('Workshop-Art.py')))['create'](api)

    def timber(c, x, y, w, h, color='886341'):
        c.rect(x, y, w, h, '453f32')
        c.rect(x+1, y+1, w-2, h-2, color)
        r = random.Random(x * 101 + y)
        if w > h:
            c.rect(x+2, y+1, w-4, 1, 'd0ad72')
            c.rect(x+5, y+h-3, w-11, 1, '6f5036')
            for _ in range(w//13):
                c.rect(x+r.randrange(3, w-7), y+r.randrange(2, h-1), r.randrange(2, 6), 1, '967656')
        else:
            c.rect(x+1, y+2, 2, h-4, 'c1a06a')
            c.rect(x+w-3, y+5, 1, h-10, '665038')
            for _ in range(h//9):
                c.rect(x+r.randrange(2, w-1), y+r.randrange(3, h-6), 1, r.randrange(2, 6), '947857')

    def siding(c, x, y, w, h, palette, seed=71):
        r = random.Random(seed)
        c.rect(x, y, w, h, '494334')
        for yy in range(y+2, y+h-1, 8):
            course_height = min(7, y+h-yy-1)
            seams = [x+2, *range(x+r.randrange(38, 73), x+w-15, 76), x+w-2]
            for left, right in zip(seams, seams[1:]):
                c.rect(left, yy, right-left-1, course_height, palette[0])
                c.rect(left+1, yy, right-left-3, 1, palette[1])
                c.rect(left+1, yy+course_height-1, right-left-2, 1, palette[2])
                if course_height < 5:
                    continue
                for _ in range((right-left)//9):
                    xx = r.randrange(left+2, right-4)
                    grain_width = min(r.randrange(3, 20), right-xx-1)
                    c.rect(xx, yy+r.randrange(1, course_height-1), grain_width, 1, r.choice(palette[1:]))
                c.dot(left+2, yy+3, '675642')
                c.dot(right-3, yy+3, '675642')

    def roof(c, points, palette, seed=21, worn=False):
        layer = Canvas(c.w, c.h)
        layer.poly(points, palette[0])
        base, light, dark = map(api['rgba'], palette)
        r = random.Random(seed)
        # Give each shingle its own tone, then shade its lip and narrow side.
        tiles = {}
        for yy in range(c.h):
            for xx in range(c.w):
                i = yy*c.w+xx
                if not layer.p[i][3]:
                    continue
                row, lip = divmod(yy, 7)
                column, edge = divmod(xx + 8 * (row % 2), 17)
                tile = (row, column)
                if tile not in tiles:
                    offset = r.randrange(-11, 9) if worn else r.randrange(-6, 6)
                    tiles[tile] = tuple(channel + offset for channel in base[:3]) + (255,)
                color = tiles[tile]
                if edge == 16 or lip == 6:
                    color = dark
                elif (lip == 4 and 2 < edge < 14) or (edge == 0 and 0 < lip < 5):
                    color = light
                elif worn and r.random() < .11:
                    color = r.choice([light, dark, color])
                layer.p[i] = color
        c.blit(layer, 0, 0, c.w, c.h)
        for a, b in zip(points, points[1:]+points[:1]):
            c.line(*a, *b, '454638', 3)

    def foundation(c, left, right, top, worn=False):
        c.rect(left, top, right-left, 245-top, '514d40')
        r = random.Random(44)
        for yy in range(top+2, 244, 7):
            start = left+1
            while start < right-3:
                end = min(right-1, start+r.randrange(10, 24))
                stone = r.choice(['a29b80', 'b6ac8c', '8a8d77', 'a89c86'])
                c.poly([(start, yy+1), (start+2, yy), (end-2, yy), (end, yy+2),
                        (end-1, yy+5), (start+1, yy+5)], stone)
                c.rect(start+2, yy+1, max(0, end-start-5), 1, 'c9bd9b')
                c.rect(start+2, yy+4, max(0, end-start-4), 1, '797b65')
                if worn and end-start > 7:
                    c.rect(start+3, yy+3, r.randrange(2, end-start-4), 2, '6c7751')
                start = end+1

    def chimney(c, top, worn=False):
        c.rect(263, top, 29, 165-top, '55594b')
        r = random.Random(89)
        for row, yy in enumerate(range(top+3, 165, 8)):
            seam = 270 + 9 * (row % 2)
            for left, right in [(264, seam), (seam+1, 285)]:
                c.rect(left, yy, right-left, 7, r.choice(['838473', '7a7d6d', '92917d']))
                c.rect(left+1, yy+1, right-left-2, 1, 'a6a591')
                c.rect(left+2, yy+5, right-left-3, 1, '6c7061')
            c.rect(285, yy, 6, 7, '67695b')
        c.poly([(258, top-1), (263, top-5), (291, top-5),
                (296, top-1), (293, top+4), (260, top+4)], 'a4a48a' if worn else 'b9b398')
        c.rect(264, top-4, 26, 2, '474e44')
        c.rect(260, top+2, 34, 2, '717765')
        if worn:
            c.line(288, top+6, 284, top+12, '4c5549')
            c.line(284, top+12, 288, top+19, '4c5549')

    def door(c, top, finish=False, damaged=False):
        timber(c, 164, top-3, 57, 232-top, 'dfc899' if finish else 'ab8959')
        c.rect(169, top+2, 47, 227-top, '56776a' if finish else '806344')
        for xx in range(172, 215, 8):
            c.rect(xx, top+4, 1, 222-top, '759182' if finish else 'a48356')
        c.rect(176, top+8, 33, 27, '343f34')
        c.rect(179, top+11, 27, 21, 'e4cf99' if not damaged else '8d9478')
        c.rect(191, top+9, 2, 26, '655c43')
        c.rect(177, top+20, 31, 2, '655c43')
        c.rect(177, top+45, 31, max(7, 215-top-45), '3f5b50' if finish else '655038')
        c.rect(180, top+48, 25, max(4, 212-top-45), '648574' if finish else '95734b')
        c.rect(207, 190, 3, 7, '3c4335')
        c.rect(207, 189, 4, 3, 'e7bd68')
        if damaged:
            c.rect(169, top+4, 3, 223-top, '504737')
            for yy in [top+10, 213]:
                c.rect(169, yy, 10, 4, '3f4941')
                c.dot(176, yy+1, '89877a')
            c.line(176, 219, 211, 204, '4f4734', 6)
            c.line(177, 218, 211, 203, 'b09970', 4)
            c.line(179, 216, 209, 203, '645b45')
        for xx, yy, ww, col in [(158, 228, 69, 'cab690'), (151, 234, 83, '99957c'), (144, 241, 97, 'b2ac8b')]:
            c.rect(xx, yy, ww, 6, col)
            c.rect(xx, yy+4, ww, 2, '6a705b')
            c.rect(xx+2, yy, ww-4, 1, 'd2c39d')
            if damaged:
                c.line(xx+ww-14, yy, xx+ww-10, yy+3, '6b6b55')

    def shutter(c, x, y, h, color='527b70'):
        timber(c, x, y, 11, h, color)
        for yy in range(y+5, y+h-2, 6):
            c.rect(x+2, yy, 7, 1, 'a4b59a')

    def flowers(c, x, y, width=44):
        timber(c, x, y, width, 10)
        for i in range(9):
            xx = x+3+i*(width-6)//9
            yy = y-4-(i%3)*3
            c.line(xx, y+1, xx, yy, '4c6b42', 2)
            c.ellipse(xx-4, yy+1, 7, 4, '7b9457')
            c.rect(xx-1, yy-2, 4, 4, ['e4bc79', 'c77960', 'e8d8a8'][i%3])
            c.dot(xx, yy-1, 'f4d99b')

    def lamp(c, x, y):
        c.line(x, y, x, y+16, '454b38', 2)
        c.line(x, y, x+10, y, '454b38', 2)
        c.rect(x+4, y+4, 11, 16, '424d3d')
        c.rect(x+6, y+6, 7, 10, 'f0d391')
        c.rect(x+9, y+6, 1, 10, 'b99b65')
        c.rect(x+3, y+19, 13, 3, '5d6548')

    def fascia(c, points, color):
        for (x1, y1), (x2, y2) in zip(points, points[1:]):
            c.line(x1, y1+2, x2, y2+2, '373d33', 7)
            c.line(x1, y1, x2, y2, color, 4)
            c.line(x1, y1-2, x2, y2-2, 'd3b987')
            length = x2-x1
            for x in range(x1+12, x2-4, 23):
                y = round(y1 + (y2-y1) * (x-x1) / length)
                c.line(x, y-1, x+3, y, '65563d')

    def boards(c, points, color):
        for (x1, y1), (x2, y2) in points:
            c.line(x1, y1+2, x2, y2+2, '524735', 8)
            c.line(x1, y1, x2, y2, color, 6)
            c.line(x1+2, y1-2, x2-2, y2-2, 'c6a87a')
            c.line(x1+7, y1, x2-9, round(y2+(y1-y2)*.18), '8a7152')
            c.dot(x1+2, y1, '48483e')
            c.dot(x2-2, y2, '48483e')

    def house(level):
        c = Canvas(384, 256)
        if level == 0:
            chimney(c, 64, worn=True)
            siding(c, 76, 140, 232, 91, ['a28d6c', 'bcaa84', '796850'])
            foundation(c, 70, 314, 230, worn=True)
            c.poly([(76, 148), (308, 147), (308, 170), (269, 167), (196, 161),
                    (133, 171), (76, 171)], '595745')
            ridge = [(47, 149), (106, 112), (172, 72), (191, 75), (242, 102), (334, 148)]
            eave = [(50, 155), (84, 159), (127, 157), (173, 154), (206, 151),
                    (248, 156), (288, 155), (328, 159)]
            roof(c, ridge + eave[::-1], ['71785d', '8e9673', '4e5a46'], worn=True)
            # Broken shingle edges expose laths over a recessed roof cavity.
            for points in [[(102, 131), (112, 121), (124, 120), (129, 114),
                            (137, 116), (143, 128), (137, 132), (137, 138), (112, 144)],
                           [(231, 113), (241, 113), (246, 118), (257, 121),
                            (268, 137), (252, 135), (245, 131), (233, 130)]]:
                c.poly(points, '333e35')
            for x, y, width in [(108, 133, 32), (114, 139, 20), (234, 122, 21), (237, 128, 25)]:
                c.line(x, y, x+width, y-2, '766747', 3)
                c.line(x+1, y-1, x+width, y-3, 'a48d62')
            c.line(123, 124, 126, 139, '504c37', 3)
            c.line(245, 120, 250, 132, '544c36', 3)
            # A short row of mismatched repair shingles follows the lower right slope.
            for x, y in [(270, 130), (285, 137), (299, 144)]:
                c.poly([(x, y), (x+12, y+2), (x+15, y+8), (x, y+7)], '78634a')
                c.line(x+1, y+1, x+10, y+3, 'aa8a60')
            fascia(c, ridge, '9b845d')
            fascia(c, eave, '8b7856')
            for x, y in [(80, 162), (108, 162), (137, 160), (267, 160), (297, 161)]:
                c.poly([(x, y), (x+7, y-1), (x+6, y+7), (x+1, y+8)], '77634a')
                c.dot(x+2, y+4, 'b1946b')
            timber(c, 77, 166, 8, 64, '76654b')
            timber(c, 299, 164, 8, 66, '756951')
            for x, y in [(101, 175), (249, 172)]:
                window(c, x, y, 36, 30, False)
                c.rect(x+2, y+2, 32, 25, '556b60')
                c.poly([(x+2, y+4), (x+16, y+4), (x+7, y+15), (x+2, y+15)], '859582')
                c.line(x+18, y+9, x+11, y+22, 'a7ac94')
                c.line(x+16, y+13, x+22, y+20, '353f37')
                c.rect(x+17, y+1, 2, 28, '6d624d')
            shutter(c, 87, 172, 39, '586f61')
            # A loose shutter hangs crooked. The chipped paint exposes the
            # cedar stiles around recessed louvres and a split lower rail.
            c.poly([(285, 174), (296, 171), (302, 208), (290, 213)], '413e34')
            c.poly([(286, 175), (297, 173), (301, 206), (291, 210)], '84704f')
            c.poly([(288, 177), (296, 175), (300, 205), (292, 208)], '526d5b')
            c.line(296, 176, 300, 204, '9b9a70')
            for y in range(180, 204, 4):
                left = 289 + (y-180)//8
                c.line(left, y+1, left+6, y-1, '354f45', 2)
                c.line(left, y, left+5, y-1, '7d9072')
            c.line(292, 207, 299, 204, 'b49a6b', 2)
            c.line(295, 206, 298, 208, '514c39')
            c.line(298, 188, 298, 193, 'b19a6a')
            boards(c, [((96, 199), (141, 182)), ((98, 183), (139, 205))], 'a58961')
            boards(c, [((246, 187), (289, 183)), ((246, 203), (290, 191))], 'a38d68')
            for x, y in [(287, 178), (290, 201)]:
                c.line(x-2, y, x+4, y-1, '414944', 2)
                c.dot(x+2, y-1, 'a29c78')
            c.line(253, 186, 266, 185, '755d45')
            c.line(268, 196, 280, 193, '755d45')
            c.dot(277, 194, 'bda471')
            door(c, 163, damaged=True)
            # Replaced clapboards, green staining, and weeds at the rubble footing.
            for x, y, width in [(89, 218, 45), (224, 173, 20), (247, 225, 45)]:
                c.rect(x, y, width, 5, '78634c')
                c.rect(x+1, y, width-2, 1, 'a78d63')
                c.dot(x+3, y+2, '534d3c')
                c.dot(x+width-4, y+2, '534d3c')
            r = random.Random(76)
            for x, y in [(79, 235), (94, 242), (121, 239), (267, 242), (301, 236), (312, 244)]:
                for _ in range(9):
                    c.rect(x+r.randrange(-8, 8), y+r.randrange(-3, 4), r.randrange(2, 6), 1,
                           r.choice(['566948', '718055', '899061']))
                if x in (79, 94, 301, 312):
                    for blade in range(5):
                        c.line(x, y+3, x+(blade-2)*3, y-r.randrange(4, 11),
                               r.choice(['566846', '718457', '889163']))
        elif level == 1:
            # First repair: broader/taller house, a complete clay roof and usable windows.
            chimney(c, 37)
            siding(c, 48, 120, 288, 110, ['bba075', 'd2b889', '9b815a'])
            foundation(c, 43, 341, 228)
            roof(c, [(25, 125), (191, 40), (359, 125), (352, 136),
                     (192, 56), (32, 136)], ['ab7553', 'cf9768', '795840'])
            # The full triangular roof carries distinct clay shingle courses.
            roof(c, [(34, 122), (192, 45), (350, 122)], ['a77351', 'cf996d', '76573f'])
            fascia(c, [(26, 125), (192, 40), (359, 125)], 'c7a575')
            timber(c, 48, 128, 288, 8, 'dbc18d')
            c.rect(56, 136, 271, 3, '8a6e52')
            for x in range(65, 322, 28):
                c.poly([(x, 135), (x+8, 135), (x+6, 143), (x+1, 143)], '98754e')
                c.rect(x+1, 137, 2, 5, 'c19d69')
            for xx in [49, 328]:
                timber(c, xx, 136, 7, 92, 'd4b987')
            c.ellipse(178, 84, 28, 28, '534f3b')
            c.ellipse(182, 88, 20, 20, 'd2c497')
            c.rect(191, 88, 2, 20, '73684b')
            c.rect(182, 97, 20, 2, '73684b')
            c.line(184, 94, 187, 91, 'e6d5a6', 2)
            door(c, 148)
            for xx in [79, 264]:
                window(c, xx, 156, 40, 43)
                shutter(c, xx-14, 153, 49)
                shutter(c, xx+43, 153, 49)
                timber(c, xx-3, 211, 47, 7, 'b79867')
                for support in (xx+2, xx+33):
                    c.poly([(support, 218), (support+8, 218), (support+2, 225)], '7c6147')
            lamp(c, 231, 148)
        else:
            # Final home: a high slate roof, large dormer and full covered veranda.
            chimney(c, 22)
            siding(c, 35, 117, 314, 112, ['dfc79d', 'f1dcb3', 'c4ac83'])
            foundation(c, 26, 358, 227)
            roof(c, [(12, 132), (191, 14), (372, 132), (364, 143),
                     (191, 32), (20, 143)], ['4c7168', '7d9b85', '384f49'])
            roof(c, [(23, 130), (192, 21), (361, 130)], ['51786c', '89a58b', '3c5a51'])
            fascia(c, [(13, 131), (192, 14), (371, 131)], 'bba780')
            # Prominent lit dormer breaks the roof silhouette and adds living space.
            siding(c, 139, 69, 108, 61, ['dbc49a', 'f1dbad', 'b79f78'])
            roof(c, [(125, 77), (192, 35), (259, 77), (255, 84),
                     (192, 49), (130, 84)], ['527b6e', '91ab90', '3a584d'])
            fascia(c, [(126, 77), (192, 35), (258, 77)], 'c6b18c')
            window(c, 165, 81, 54, 36)
            shutter(c, 149, 79, 41)
            shutter(c, 223, 79, 41)
            timber(c, 34, 133, 316, 8, 'e9d4aa')
            door(c, 150, finish=True)
            for xx in [66, 275]:
                window(c, xx, 166, 41, 35)
                shutter(c, xx-13, 164, 42)
                shutter(c, xx+44, 164, 42)
                flowers(c, xx-2, 215, 46)
            # Wide porch roof, cream posts and open rails frame the unchanged entrance.
            roof(c, [(34, 140), (349, 140), (366, 164), (18, 164)],
                 ['628577', 'a0b298', '425f53'])
            timber(c, 18, 163, 348, 8, 'e1cda4')
            c.rect(36, 171, 310, 4, '9e8768')
            for xx in [29, 134, 244, 346]:
                timber(c, xx, 169, 9, 64, 'e8d4ae')
                c.rect(xx+2, 179, 2, 46, 'eee0bc')
                c.rect(xx-3, 174, 15, 4, 'c1ae88')
                c.rect(xx-3, 228, 15, 6, 'a9a78d')
            for left, right in [(38, 133), (253, 345)]:
                for x in range(left, right, 12):
                    c.line(x, 228, x-3, 231, '907761')
                for xx in range(left+7, right-3, 12):
                    timber(c, xx, 212, 4, 18, 'e2ceaa')
                timber(c, left, 208, right-left, 5, 'e8d5af')
                timber(c, left, 228, right-left, 4, 'c8b38d')
            lamp(c, 145, 173)
            lamp(c, 227, 173)
            for xx in [29, 349]:
                for j in range(11):
                    yy = 183+j*4
                    c.ellipse(xx-3+(3 if j%2 else -3), yy, 8, 5, '6f8c55')
                    if j%3 == 0:
                        c.rect(xx, yy, 3, 3, 'd4a477')
        c.save('house'+str(level))

    def town_building(kind):
        return {'market': market, 'clinic': clinic, 'workshop': workshop}[kind]()

    api['house'] = house
    api['town_building'] = town_building
