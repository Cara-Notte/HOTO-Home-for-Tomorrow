"""Hand-drawn pixel sprites shared by the HOTO interface."""


def draw_clock_badges(Canvas):
    ink = '3c4134'
    glyphs = {
        'M': ('10001', '11011', '10101', '10101', '10001', '10001', '10001'),
        'I': ('111', '010', '010', '010', '010', '010', '111'),
        'N': ('1001', '1101', '1101', '1011', '1011', '1001', '1001'),
        'H': ('10001', '10001', '10001', '11111', '10001', '10001', '10001'),
    }
    for unit, name, badge_x in [('MIN', 'min', 15), ('H', 'hour', 23)]:
        c = Canvas(36, 36)
        c.rect(11, 2, 9, 5, ink)
        c.rect(12, 3, 7, 3, 'c99955')
        c.rect(14, 6, 3, 4, ink)
        c.line(23, 8, 26, 5, ink, 3)
        c.line(24, 7, 26, 5, 'ad854f')
        c.ellipse(2, 7, 28, 27, ink)
        c.ellipse(4, 9, 24, 23, 'b98446')
        c.ellipse(4, 9, 22, 21, 'e9bc73')
        c.ellipse(7, 12, 19, 18, ink)
        c.ellipse(8, 13, 17, 16, 'fff0cb')
        for x, y in [(15, 14), (9, 20), (21, 20), (15, 26)]:
            c.rect(x, y, 2, 2, '987d5a')
        c.line(15, 20, 19, 16, '567463', 2)
        c.rect(14, 19, 3, 3, ink)
        c.dot(15, 20, 'a3b58b')
        if unit == 'MIN':
            c.save('icon_stopwatch')
        c.rect(badge_x, 21, 35 - badge_x, 13, ink)
        c.rect(badge_x + 1, 22, 33 - badge_x, 11, 'e7be77')
        c.rect(badge_x + 1, 22, 33 - badge_x, 2, 'ffe6a7')
        x = badge_x + (3 if unit == 'MIN' else 4)
        for letter in unit:
            for y, bits in enumerate(glyphs[letter], 24):
                for dx, pixel in enumerate(bits):
                    if pixel == '1':
                        c.dot(x + dx, y, ink)
            x += len(glyphs[letter][0]) + 1
        c.save('icon_clock_' + name)


def draw_clock_plate(Canvas):
    c = Canvas(60, 32)
    edge = '4d3d30'
    brass = 'd4a461'
    paper = 'f5ddac'
    c.poly([(15, 2), (56, 2), (59, 5), (59, 27), (56, 30), (15, 30)], edge)
    c.poly([(16, 4), (55, 4), (57, 6), (57, 26), (55, 28), (16, 28)], brass)
    c.rect(18, 6, 37, 20, paper)
    c.line(18, 6, 54, 6, 'fff0ca')
    c.line(19, 25, 54, 25, 'dec18b')
    c.ellipse(0, 0, 32, 32, edge)
    c.ellipse(2, 2, 28, 28, 'b58148')
    c.ellipse(2, 2, 26, 26, brass)
    c.ellipse(5, 5, 22, 22, edge)
    c.ellipse(6, 6, 20, 20, paper)
    c.ellipse(7, 7, 18, 17, 'fff0ca')
    for x, y in [(15, 8), (22, 15), (15, 22), (8, 15)]:
        c.rect(x, y, 2, 2, '91704d')
    c.line(15, 15, 19, 11, '567463', 2)
    c.line(15, 15, 19, 18, edge)
    c.rect(14, 14, 3, 3, edge)
    c.dot(15, 15, 'a3b58b')
    c.save('icon_clock_plate')


def draw_workshop_icons(Canvas):
    from math import cos, sin, pi
    ink, iron, light = '323e41', '768890', 'd1ddd6'
    wood, grain = '9d643c', 'dcaa65'

    def handle(c, a, b):
        c.line(*a, *b, ink, 6)
        c.line(*a, *b, wood, 4)
        c.line(a[0]-1, a[1], b[0]-1, b[1], grain)

    c = Canvas(36, 36)
    handle(c, (6, 30), (23, 11))
    c.poly([(10,7),(16,2),(22,4),(23,7),(29,11),(33,12),(33,17),(28,22),(24,19),(25,16),(19,11),(13,12)], ink)
    c.poly([(12,7),(17,4),(21,5),(21,8),(28,13),(31,14),(27,19),(26,17),(27,15),(19,9),(14,10)], iron)
    c.line(17,5,28,13,light,2)
    c.save('icon_hammer')

    c = Canvas(36, 36)
    def gear(radius, color):
        pts = []
        for i in range(8):
            for fraction, scale in [(0,.77),(.18,.77),(.26,1),(.65,1),(.73,.77)]:
                a = (i+fraction)*pi/4
                pts.append((15+radius*scale*cos(a),15+radius*scale*sin(a)))
        c.poly(pts,color)
    gear(15,ink)
    gear(13,iron)
    c.ellipse(7,7,16,16,light)
    c.ellipse(9,9,12,12,ink)
    c.ellipse(11,11,8,8,(0,0,0,0))
    c.ellipse(17,17,18,18,'294633')
    c.ellipse(19,19,14,14,'5b9d4a')
    c.poly([(21,26),(26,20),(32,26),(28,26),(28,31),(24,31),(24,26)],'e5f5bc')
    c.save('icon_gear_upgrade')

    c = Canvas(36,36)
    c.rect(22,2,7,12,ink)
    c.rect(24,3,3,9,iron)
    c.rect(6,11,25,20,ink)
    c.rect(7,29,4,5,ink)
    c.rect(25,29,4,5,ink)
    c.rect(8,14,21,14,iron)
    c.rect(5,10,27,4,ink)
    c.rect(7,10,22,2,light)
    c.rect(11,16,14,10,ink)
    c.poly([(13,24),(14,19),(17,21),(19,16),(22,20),(22,24)],'d87538')
    c.poly([(16,24),(19,20),(20,24)],'ffe29a')
    c.rect(26,17,2,3,light)
    c.save('icon_stove')

    c = Canvas(36,36)
    for a,b in [((5,30),(13,16)),((13,16),(21,7)),((21,7),(29,4))]:
        c.line(*a,*b,ink,4)
        c.line(*a,*b,grain,2)
    c.line(5,31,10,22,wood,5)
    c.ellipse(9,21,7,7,ink)
    c.ellipse(10,22,4,4,iron)
    c.line(29,6,30,24,light)
    c.line(30,24,30,28,ink,2)
    c.line(30,28,27,30,ink,2)
    c.line(27,30,25,27,ink,2)
    c.ellipse(28,18,5,6,'be603e')
    c.rect(28,18,4,2,'f5deae')
    c.save('icon_fishing_rod')

    c = Canvas(36,36)
    handle(c,(8,31),(22,6))
    c.poly([(12,6),(17,3),(21,6),(24,6),(27,3),(31,5),(33,10),(32,16),(28,21),(23,23),(23,17),(20,13),(16,11),(12,11)],ink)
    c.poly([(14,7),(17,5),(22,8),(26,7),(29,5),(31,9),(30,15),(26,20),(25,16),(21,11),(15,10)],iron)
    c.poly([(29,6),(31,9),(30,15),(26,20),(25,17),(28,13)],light)
    c.save('icon_axe')


def draw_icons(Canvas):
    draw_workshop_icons(Canvas)
    # The dark outline and top-left highlights follow the coastal world art.
    ink = '354137'
    cream = 'fff0cb'

    def sprite(name):
        canvas = Canvas(36, 36)
        icons[name] = canvas
        return canvas

    icons = {}

    c = sprite('health')
    c.poly([(18, 32), (5, 19), (3, 14), (4, 9), (8, 5), (13, 4), (18, 8),
            (23, 4), (28, 5), (32, 9), (33, 15), (31, 20)], ink)
    c.poly([(18, 29), (7, 18), (5, 13), (7, 9), (10, 7), (13, 6), (18, 11),
            (23, 6), (28, 7), (31, 11), (31, 16), (28, 20)], 'a44d43')
    c.poly([(17, 26), (8, 17), (6, 13), (8, 9), (12, 7), (18, 12), (23, 7),
            (27, 8), (29, 11), (28, 16), (21, 23)], 'd97e64')
    c.line(9, 12, 12, 10, 'ffd0a9', 2)
    c.dot(8, 14, 'f5ac8c')

    c = sprite('hunger')
    c.line(19, 19, 29, 29, ink, 8)
    c.ellipse(26, 23, 8, 9, ink)
    c.ellipse(23, 27, 8, 7, ink)
    c.line(19, 19, 29, 29, 'c7ad83', 4)
    c.ellipse(28, 25, 4, 5, cream)
    c.ellipse(25, 29, 4, 3, cream)
    c.poly([(3, 11), (7, 6), (14, 3), (20, 4), (25, 8), (27, 14), (24, 20),
            (18, 25), (11, 27), (6, 24), (3, 19)], ink)
    c.poly([(5, 12), (9, 7), (15, 5), (20, 6), (24, 10), (25, 15), (22, 20),
            (17, 23), (11, 25), (7, 22), (5, 18)], '9d5937')
    c.poly([(6, 12), (10, 8), (15, 6), (20, 7), (23, 11), (22, 16), (17, 21),
            (11, 23), (7, 20)], 'd69350')
    c.line(9, 12, 15, 9, 'ffd295', 2)
    c.rect(14, 15, 2, 2, 'ae673d')

    c = sprite('energy')
    c.poly([(18, 2), (30, 2), (23, 14), (32, 14), (12, 34), (14, 21), (5, 21)], ink)
    c.poly([(19, 4), (26, 4), (19, 16), (28, 16), (15, 29), (17, 19), (9, 19)], 'd7993c')
    c.poly([(19, 4), (24, 4), (17, 17), (23, 17), (17, 24), (18, 18), (10, 18)], 'f6ca69')
    c.line(18, 6, 12, 15, cream, 2)

    c = sprite('coin')
    c.ellipse(2, 2, 32, 32, '574533')
    c.ellipse(4, 4, 28, 28, 'a36a31')
    c.ellipse(4, 4, 25, 25, 'ffdb81')
    c.ellipse(7, 7, 20, 20, 'ad7437')
    c.ellipse(9, 8, 17, 17, 'e3a84e')
    c.poly([(17, 10), (23, 16), (17, 23), (11, 17)], '8a552d')
    c.poly([(17, 11), (21, 16), (17, 21), (13, 16)], cream)
    c.line(8, 9, 12, 6, 'fff0b4', 2)
    c.line(22, 29, 27, 25, 'd08e41', 2)

    c = sprite('bag')
    c.ellipse(10, 2, 16, 14, '4c3a30')
    c.ellipse(13, 4, 10, 9, 'b8814e')
    c.ellipse(14, 6, 8, 7, (0, 0, 0, 0))
    c.poly([(7, 9), (29, 9), (32, 14), (33, 29), (30, 33), (6, 33), (3, 29), (4, 14)], '4c3a30')
    c.poly([(7, 11), (28, 11), (30, 15), (31, 28), (28, 31), (7, 31), (5, 28), (6, 15)], 'ac743f')
    c.poly([(8, 11), (27, 11), (30, 15), (28, 20), (23, 22), (12, 22), (7, 20), (5, 16)], '805434')
    c.poly([(8, 11), (27, 11), (29, 15), (26, 19), (22, 20), (12, 20), (8, 18), (6, 15)], 'd7a466')
    c.line(9, 13, 26, 13, 'f2c78b', 2)
    c.rect(15, 18, 7, 9, '634530')
    c.rect(16, 20, 5, 5, 'ebc475')
    c.rect(17, 21, 3, 2, '85613a')
    c.rect(9, 27, 4, 2, 'd19757')
    c.rect(24, 27, 4, 2, 'd19757')

    c = sprite('clock')
    c.ellipse(2, 2, 32, 32, ink)
    c.ellipse(4, 4, 28, 28, 'af8951')
    c.ellipse(6, 6, 24, 24, 'e7c989')
    c.ellipse(8, 8, 20, 20, cream)
    for x, y in [(17, 9), (25, 17), (17, 25), (9, 17)]:
        c.rect(x, y, 2, 2, '9d8056')
    c.line(18, 12, 18, 18, ink, 2)
    c.line(18, 18, 23, 21, ink, 2)
    c.rect(17, 17, 2, 2, 'c5734f')

    c = sprite('leaf')
    c.line(5, 32, 16, 21, ink, 3)
    c.poly([(9, 28), (6, 23), (6, 17), (9, 11), (14, 7), (21, 5), (32, 4),
            (30, 16), (27, 22), (23, 26), (16, 29)], '354333')
    c.poly([(10, 26), (8, 22), (8, 17), (11, 12), (15, 9), (22, 7), (30, 6),
            (28, 16), (25, 21), (21, 25), (16, 27)], '729156')
    c.poly([(10, 24), (9, 19), (11, 13), (15, 10), (21, 8), (29, 7), (24, 13),
            (19, 16), (17, 21)], 'a8bc75')
    c.line(6, 31, 26, 10, 'dbe2a1', 2)
    c.line(13, 23, 12, 16, 'd2db96')
    c.line(17, 19, 23, 20, 'd2db96')
    c.line(20, 16, 20, 11, 'd2db96')
    c.line(23, 13, 26, 14, 'd2db96')

    c = sprite('home')
    c.rect(24, 5, 6, 11, ink)
    c.rect(25, 6, 4, 7, 'ac7050')
    c.rect(6, 16, 25, 15, ink)
    c.rect(8, 16, 21, 13, 'e0bd83')
    c.line(9, 21, 28, 21, 'c99c63')
    c.line(9, 26, 28, 26, 'c99c63')
    c.poly([(2, 16), (17, 4), (20, 4), (34, 16), (32, 20), (4, 20)], ink)
    c.poly([(5, 16), (18, 6), (31, 16), (31, 18), (6, 18)], 'a65f4c')
    c.line(8, 15, 18, 7, 'e9a47d', 2)
    c.line(20, 11, 25, 15, 'c17a5e')
    c.rect(17, 21, 7, 9, '56523b')
    c.rect(18, 22, 5, 7, '7b6746')
    c.dot(22, 26, 'ead49c')
    c.rect(10, 21, 5, 5, '665b43')
    c.rect(11, 22, 3, 3, 'ffdc89')
    c.line(5, 31, 31, 31, '4f6042', 2)

    c = sprite('wood')
    c.poly([(4, 13), (23, 5), (28, 6), (33, 11), (33, 16), (28, 20), (9, 24), (4, 21)], '4e3e30')
    c.poly([(8, 14), (24, 7), (28, 8), (31, 12), (30, 16), (10, 22)], '9d7147')
    c.line(10, 15, 25, 9, 'c08c55', 2)
    c.ellipse(4, 13, 10, 11, '563f2e')
    c.ellipse(5, 14, 7, 8, 'd5a870')
    c.ellipse(7, 16, 4, 5, 'aa774b')
    c.poly([(9, 23), (27, 13), (32, 14), (34, 17), (34, 23), (31, 26), (15, 32), (9, 30)], '4e3e30')
    c.poly([(12, 23), (28, 15), (32, 16), (32, 22), (29, 24), (15, 30)], 'a36f45')
    c.line(16, 24, 29, 17, 'd29b60', 2)
    c.line(20, 26, 30, 21, '765337', 2)
    c.ellipse(9, 22, 10, 10, '563f2e')
    c.ellipse(10, 23, 8, 8, 'f1c78b')
    c.ellipse(12, 25, 5, 4, 'b98352')
    c.dot(14, 27, 'f7d4a1')

    c = sprite('fish')
    c.poly([(12, 14), (15, 7), (24, 9), (26, 14), (19, 17)], '3c5144')
    c.poly([(15, 13), (17, 9), (23, 11), (23, 14)], '95aa85')
    c.poly([(2, 13), (10, 16), (15, 13), (21, 11), (27, 12), (31, 15), (34, 20),
            (31, 23), (25, 26), (18, 26), (10, 22), (2, 25), (5, 19)], ink)
    c.poly([(5, 16), (10, 18), (16, 15), (22, 13), (27, 14), (31, 17), (32, 20),
            (29, 23), (24, 24), (18, 24), (10, 20), (5, 22), (7, 19)], '638b7c')
    c.poly([(11, 19), (17, 18), (23, 17), (30, 18), (32, 20), (28, 23), (19, 24)], 'bfd4b2')
    c.line(15, 17, 22, 15, 'a4c0a0', 2)
    c.poly([(19, 20), (24, 21), (20, 24), (16, 24)], '4e7567')
    c.rect(27, 16, 3, 3, cream)
    c.rect(28, 17, 2, 2, ink)
    c.dot(30, 21, '516653')

    c = sprite('food')
    c.poly([(3, 16), (33, 16), (32, 22), (29, 28), (24, 31), (12, 31), (7, 28), (4, 23)], '533f32')
    c.poly([(5, 18), (31, 18), (30, 23), (27, 27), (23, 29), (13, 29), (8, 26)], 'a76345')
    c.poly([(6, 20), (27, 21), (24, 25), (20, 27), (12, 27), (8, 24)], 'db9467')
    c.ellipse(3, 10, 30, 15, '533f32')
    c.ellipse(5, 11, 26, 12, 'edc48b')
    c.ellipse(7, 13, 22, 8, 'a76339')
    c.ellipse(8, 13, 18, 6, 'df9c53')
    c.rect(11, 15, 4, 3, 'f9d581')
    c.rect(20, 16, 4, 3, 'f3c56b')
    c.line(16, 17, 20, 12, '5d794b', 2)
    c.line(17, 15, 17, 12, '9caf5c', 2)
    c.line(11, 8, 13, 5, 'bba379', 2)
    c.line(21, 8, 23, 4, 'bba379', 2)

    c = sprite('medicine')
    c.poly([(11, 3), (25, 3), (25, 10), (24, 12), (28, 15), (29, 18), (29, 29),
            (26, 32), (10, 32), (7, 29), (7, 18), (8, 15), (12, 12), (11, 10)], ink)
    c.rect(13, 5, 10, 5, 'b89156')
    c.line(14, 6, 21, 6, 'e5c381')
    c.rect(14, 10, 8, 5, '678e7c')
    c.poly([(10, 16), (14, 14), (22, 14), (26, 17), (27, 19), (27, 28),
            (25, 30), (11, 30), (9, 28), (9, 19)], '5e8272')
    c.line(11, 18, 14, 16, 'bdceb1', 2)
    c.rect(11, 19, 14, 9, cream)
    c.rect(17, 20, 3, 7, 'a95549')
    c.rect(15, 22, 7, 3, 'a95549')

    c = sprite('pause')
    for x in (7, 21):
        c.poly([(x+2, 5), (x+8, 5), (x+10, 7), (x+10, 29), (x+8, 31),
                (x+2, 31), (x, 29), (x, 7)], ink)
        c.rect(x+2, 7, 6, 22, 'b78d51')
        c.rect(x+2, 7, 3, 19, 'f3d28b')

    c = sprite('help')
    c.poly([(2, 8), (9, 6), (15, 7), (18, 9), (21, 7), (27, 6), (34, 8),
            (34, 28), (26, 27), (21, 28), (18, 30), (15, 28), (10, 27), (2, 28)], ink)
    c.poly([(4, 9), (10, 8), (15, 9), (18, 11), (21, 9), (26, 8), (32, 9),
            (32, 25), (25, 24), (18, 27), (11, 24), (4, 25)], 'c9985c')
    c.poly([(5, 10), (10, 9), (15, 10), (17, 12), (17, 25), (12, 23), (5, 23)], cream)
    c.poly([(19, 12), (22, 10), (27, 9), (31, 10), (31, 23), (25, 23), (19, 25)], 'efd9a7')
    for y in (14, 18):
        c.line(8, y, 14, y+1, '9b895e', 2)
        c.line(22, y+1, 28, y, '9b895e', 2)
    c.poly([(25, 9), (29, 9), (29, 21), (27, 19), (25, 21)], 'a15b46')

    def stroke(canvas, x1, y1, x2, y2, color=ink, width=5):
        canvas.line(x1, y1, x2, y2, color, width)
        radius = width // 2
        canvas.ellipse(x1-radius, y1-radius, width, width, color)
        canvas.ellipse(x2-radius, y2-radius, width, width, color)

    c = sprite('close')
    stroke(c, 9, 9, 26, 26)
    stroke(c, 26, 9, 9, 26)

    for name in ('minus', 'plus'):
        c = sprite(name)
        stroke(c, 7, 17, 28, 17)
        if name == 'plus':
            stroke(c, 17, 7, 17, 28)

    for name, tip, arms in [('expand', 23, 12), ('collapse', 12, 23)]:
        c = sprite(name)
        stroke(c, 7, arms, 17, tip)
        stroke(c, 17, tip, 28, arms)

    c = sprite('check')
    stroke(c, 7, 18, 14, 25, cream, 6)
    stroke(c, 14, 25, 29, 10, cream, 6)

    c = sprite('urgent')
    stroke(c, 17, 6, 17, 20, cream, 6)
    c.ellipse(14, 25, 7, 7, cream)

    for name, canvas in icons.items():
        canvas.save('icon_' + name)
    draw_clock_badges(Canvas)
    draw_clock_plate(Canvas)
