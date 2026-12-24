"""Canvases for the village bank, painted on the coastal world's pixel grid."""

import math
import random


def create(api):
    Canvas = api['Canvas']
    ink = '454c3d'
    gold = 'd4b678'
    light_gold = 'f1d79a'
    shadow_gold = '8b6947'

    def timber(c, x, y, w, h, seed, vertical=False, tint=('846347', 'a27e56', '6d503b')):
        randomizer = random.Random(seed)
        c.rect(x, y, w, h, tint[0])
        c.rect(x, y, 1 if vertical else w, h if vertical else 1, tint[1])
        c.rect(x + w - 1 if vertical else x, y if vertical else y + h - 1,
               1 if vertical else w, h if vertical else 1, tint[2])
        for _ in range(w * h // 31):
            px = randomizer.randrange(x + 1, x + w)
            py = randomizer.randrange(y + 1, y + h)
            length = randomizer.randrange(3, 13)
            grain = randomizer.choice(tint[1:])
            if vertical:
                c.line(px, py, px, min(y + h - 2, py + length), grain)
            else:
                c.line(px, py, min(x + w - 2, px + length), py, grain)

    def arch(c, x, y, w, h, color):
        radius = w / 2
        crown = min(h, math.ceil(radius))
        for row in range(crown):
            distance = radius - row - .5
            inset = math.ceil(radius - math.sqrt(radius * radius - distance * distance))
            c.rect(x + inset, y + row, w - 2 * inset, 1, color)
        c.rect(x, y + crown, w, h - crown, color)

    def coin(c, cx, cy, radius):
        size = 2 * radius + 1
        c.ellipse(cx - radius, cy - radius, size, size, shadow_gold)
        c.ellipse(cx - radius + 1, cy - radius, size - 2, size - 2, light_gold)
        c.ellipse(cx - radius + 3, cy - radius + 2, size - 6, size - 5, gold)
        c.ellipse(cx - radius + 4, cy - radius + 3, size - 8, size - 7, shadow_gold)
        c.ellipse(cx - radius + 4, cy - radius + 4, size - 8, size - 8, gold)
        # Three stamped petals share one stem.
        c.line(cx, cy + radius // 2, cx, cy - radius // 2, shadow_gold)
        for side in (-1, 1):
            c.line(cx, cy + 2, cx + side * max(2, radius // 3), cy - 1, shadow_gold)
            c.dot(cx + side * max(2, radius // 3), cy - 2, light_gold)
        c.dot(cx, cy - radius // 2, light_gold)

    def bank_lettering(c, center_x, top, scale, layers):
        # Bold block capitals with hand-shaped counters and diagonal strokes.
        letters = (
            ('1111100', '1100110', '1100110', '1111100', '1100110', '1100011', '1100110', '1111100'),
            ('0011000', '0111100', '0111100', '1100110', '1100110', '1111110', '1100110', '1100110'),
            ('1100011', '1110011', '1110011', '1101011', '1101011', '1100111', '1100111', '1100011'),
            ('1100110', '1101100', '1111000', '1110000', '1111000', '1101100', '1100110', '1100011'),
        )
        advance = 9
        left = center_x - (advance * (len(letters) - 1) + len(letters[-1][0])) * scale // 2
        for ox, oy, color in layers:
            for index, glyph in enumerate(letters):
                for y, row in enumerate(glyph):
                    for x, pixel in enumerate(row):
                        if pixel == '1':
                            c.rect(left + (index * advance + x) * scale + ox, top + y * scale + oy, scale, scale, color)

    def window(c, x, y, w, h, seed):
        arch(c, x - 2, y, w + 4, h + 1, '888978')
        arch(c, x, y + 2, w, h - 2, 'f1dfb5')
        arch(c, x + 3, y + 6, w - 6, h - 8, '536d68')
        arch(c, x + 6, y + 9, w - 12, h - 12, '86a6a0')
        sway = w // 6
        for start in (h // 3, h // 2 + 12):
            c.poly([(x + 7, y + start + sway), (x + w - 7, y + start),
                    (x + w - 7, y + start + 8), (x + 7, y + start + sway + 8)], 'b5c8af')
        c.rect(x + w // 2 - 1, y + 9, 3, h - 11, 'd9bf91')
        c.rect(x + w // 2 - 1, y + 9, 1, h - 11, 'efdbad')
        for dy in (h // 2 - 2, h * 3 // 4):
            c.rect(x + 6, y + dy, w - 12, 3, 'ded0a8')
        timber(c, x - 5, y + h - 1, w + 10, 5, seed, tint=('a29c7e', 'd3c6a0', '797a67'))

    def lamp(c, x, y, size=1):
        def box(dx, dy, w, h, color):
            c.rect(x + dx * size, y + dy * size, w * size, h * size, color)

        box(-4, -2, 8, 12, '747363')
        box(-2, 0, 4, 14, ink)
        box(-7, 12, 14, 3, '584c3c')
        box(-6, 15, 12, 14, '565143')
        box(-4, 16, 8, 11, 'e5b86e')
        box(-3, 17, 6, 6, light_gold)
        box(-1, 15, 2, 14, 'a17f54')
        box(-7, 28, 14, 3, '584c3c')
        box(-4, 30, 8, 2, shadow_gold)

    def exterior():
        c = Canvas(288, 264)
        rng = random.Random(6451)
        # Ashlar stone courses, masonry corners, and a shadow beneath the roof.
        c.rect(25, 91, 238, 160, '998d72')
        courses = ('cdc0a0', 'cabd9d', 'c5b698', 'd4c6a7', 'c7bb9e')
        for row, y in enumerate(range(94, 247, 13)):
            for x in range(25 - row % 2 * 17, 263, 34):
                left, right = max(25, x + 1), min(263, x + 34)
                c.rect(left, y, right - left, 12, rng.choice(courses))
                c.rect(left + 1, y + 1, right - left - 2, 1, 'ded0af')
                if right - left > 5:
                    c.rect(left + 2, y + 10, rng.randrange(2, right - left - 2), 1, 'b6a88b')
        for _ in range(180):
            c.dot(rng.randrange(27, 261), rng.randrange(100, 240), rng.choice(courses))
        for x in (25, 247):
            c.rect(x, 93, 16, 156, 'b1a487')
            for y in range(100, 242, 17):
                c.rect(x + 1, y, 14, 14, 'ded2b0')
                c.rect(x + 2, y + 1, 12, 1, 'f0dfba')
                c.rect(x + 2, y + 12, 12, 2, 'c1b69a')
        c.rect(24, 239, 240, 12, '8a8570')
        for x in range(26, 261, 24):
            c.rect(x, 241, min(22, 262 - x), 8, rng.choice(('a6a58e', 'b1ae94', 'bcb69b')))
            c.rect(x, 241, min(22, 262 - x), 1, 'c7c0a1')

        # Patinated copper standing seams follow the slope toward the eaves.
        roof = Canvas(c.w, c.h)
        roof.poly([(15, 91), (50, 40), (238, 40), (273, 91)], 'ffffff')
        copper = ('627c72', '6b877b', '718c7d', '678278', '798f7d')
        for y in range(40, 92):
            slope = (y - 40) / 51
            for x in range(14, 274):
                if not roof.p[y * roof.w + x][3]:
                    continue
                seam_x = (x - 144) / (1 + .35 * slope) + 144
                panel = math.floor(seam_x / 13)
                seam = math.floor(seam_x) % 13
                color = copper[panel % len(copper)]
                if seam == 0 or y in (56, 73, 90):
                    color = '49665d'
                elif seam == 1 or y in (41, 57, 74):
                    color = 'a4af91'
                elif rng.random() < .043:
                    color = rng.choice(('759583', '849580', '5f796d'))
                c.dot(x, y, color)
        c.rect(51, 38, 186, 3, 'a9ae92')
        c.rect(16, 92, 256, 6, '596453')
        c.rect(18, 91, 252, 2, 'c0b58f')
        c.rect(25, 98, 238, 3, 'a29a7f')
        for x in range(27, 268, 12):
            c.rect(x, 98, 5, 4, '85816b')
            c.rect(x, 98, 5, 1, 'b2a382')
        c.rect(25, 102, 238, 3, 'a99d7d')

        # The compact projecting pediment holds an inlaid brass seal.
        c.poly([(94, 97), (144, 51), (194, 97)], '506257')
        c.poly([(100, 94), (144, 57), (188, 94)], 'a6aa90')
        c.poly([(106, 92), (144, 63), (182, 92)], 'ddd1ad')
        c.line(95, 95, 144, 52, 'c9bea1', 2)
        c.line(144, 52, 193, 95, '899982', 2)
        c.rect(96, 94, 96, 5, '7d8872')
        coin(c, 144, 82, 10)
        # Cut the name into the center stone course. The lower lip catches
        # sunlight while the upper lip and inset face sit in shadow.
        bank_lettering(c, 144, 104, 2, ((1, 2, 'f0e1bb'), (-1, -1, '938570'), (0, 0, '615543')))
        for x in (51, 196):
            window(c, x, 138, 41, 77, x)
            c.rect(x - 3, 219, 47, 3, 'b0a185')
            c.rect(x + 3, 222, 35, 4, 'b3aa8e')
        lamp(c, 97, 154)
        lamp(c, 191, 154)
        # The first step and shallow apron are integral to the wall footing.
        c.poly([(97, 237), (191, 237), (197, 248), (91, 248)], 'c9b798')
        c.rect(91, 248, 106, 4, '948974')
        c.poly([(91, 252), (197, 252), (202, 257), (86, 257)], 'c7b999')
        c.rect(86, 257, 116, 2, '807b66')
        c.save('town_bank')

        # Independent, precisely registered highlight target for the front doors.
        door = Canvas(88, 139)
        arch(door, 4, 15, 80, 119, '817860')
        arch(door, 7, 15, 74, 117, 'd0bc97')
        arch(door, 11, 19, 66, 110, '665745')
        arch(door, 14, 22, 60, 106, '6f6046')
        arch(door, 17, 25, 54, 101, '8e7652')
        for x in (19, 46):
            timber(door, x, 59, 23, 63, x, True, ('8b6c4a', 'b49262', '6f563d'))
            for y, h in ((64, 30), (99, 18)):
                door.rect(x + 3, y, 17, h, '70573e')
                door.rect(x + 4, y + 1, 15, h - 2, 'b08a59')
                timber(door, x + 5, y + 2, 13, h - 4, x * y, True)
        arch(door, 20, 28, 48, 29, '58746a')
        door.poly([(23, 46), (48, 31), (62, 36), (62, 44), (42, 55), (22, 55)], '93afa0')
        for x in (34, 43, 53):
            door.rect(x, 33 if x != 43 else 29, 2, 24 if x != 43 else 28, gold)
        door.rect(18, 56, 52, 3, shadow_gold)
        door.rect(20, 56, 48, 1, light_gold)
        door.rect(43, 57, 2, 70, '4c4939')
        for x in (39, 47):
            door.rect(x - 1, 93, 4, 9, shadow_gold)
            door.ellipse(x - 2, 94, 5, 4, light_gold)
            door.dot(x, 100, '574737')
        door.rect(9, 128, 70, 4, 'a6997c')
        door.rect(10, 128, 68, 1, 'dac7a2')
        door.save('town_bank_door')

    def vault(c):
        x, crown, bottom = 384, 120, 275
        # Common center and inset on both axes keep every rim intact at the crown.
        for inset, color in ((0, '574f43'), (2, 'ad9f85'), (7, 'd1c5ab'),
                             (10, '857e70'), (13, '4a5049'), (16, 'a8aaa0'),
                             (20, '68756e'), (24, '333e38'), (27, '60776b')):
            arch(c, x - 67 + inset, crown + inset, 134 - 2 * inset, bottom - crown - inset, color)
        for degrees in range(15, 180, 25):
            angle = math.radians(degrees)
            px, py = round(x + math.cos(angle) * 49), round(crown + 67 - math.sin(angle) * 49)
            c.ellipse(px - 2, py - 2, 5, 5, '48534c')
            c.line(px - 1, py - 1, px + 1, py - 1, 'c3c3ad')
        for side in (-1, 1):
            for y in (204, 232, 258):
                px = x + side * 49
                c.ellipse(px - 2, y - 2, 5, 5, '48534c')
                c.dot(px - 1, y - 1, 'd1c8ae')
        for y in (193, 233):
            c.rect(x - 47, y, 18, 12, '343d36')
            c.rect(x - 46, y + 1, 15, 8, '5d6961')
            c.rect(x - 45, y + 1, 13, 2, '9b9e8c')
            c.line(x - 42, y + 2, x - 42, y + 8, '414b42')
        c.line(x - 31, 182, x + 19, 158, '718477')
        c.line(x - 34, 190, x + 5, 170, '6b8173')
        c.line(x + 34, 186, x + 34, 263, '79877a')
        c.line(x - 27, 261, x + 33, 261, '4c665a')

        hub_x, hub_y = x + 15, 203
        for radius, color in ((20, '35443b'), (18, '8b6c43'), (16, 'e9c985'),
                              (13, 'a17d4b'), (11, '4c6255')):
            c.ellipse(hub_x - radius, hub_y - radius, radius * 2, radius * 2, color)
        for step in range(5):
            direction = (step / 5 - .25) * math.tau
            ex, ey = hub_x + 14 * math.cos(direction), hub_y + 14 * math.sin(direction)
            c.line(hub_x, hub_y + 1, ex, ey + 1, shadow_gold, 3)
            c.line(hub_x, hub_y, ex, ey, light_gold, 2)
        c.ellipse(hub_x - 5, hub_y - 5, 10, 10, shadow_gold)
        c.ellipse(hub_x - 4, hub_y - 4, 8, 7, gold)
        c.dot(hub_x - 1, hub_y - 2, light_gold)
        timber(c, x - 66, bottom - 5, 132, 7, 490, tint=('8e8776', 'c0b49b', '514f41'))

    def casework(c, x, y, seed):
        rng = random.Random(seed)
        wood = ('7d5e43', 'b39465', '534838')
        # The outer casing is flush with the stone. Shadows stop at the recess.
        timber(c, x, y, 84, 146, seed, True, wood)
        timber(c, x + 7, y + 10, 70, 105, seed + 1, True, ('62513e', '907152', '403c31'))
        for shelf, row in enumerate((y + 43, y + 77, y + 111)):
            c.rect(x + 8, row - 29, 68, 4, '493f32')
            cursor = x + 10
            if (seed + shelf) % 2:
                for i in range(3):
                    c.rect(cursor + i, row - 5 - 5 * i, 16, 5, ('786544', 'c5b58d', '987451')[i])
                    c.line(cursor + i + 2, row - 3 - 5 * i, cursor + i + 13, row - 3 - 5 * i, 'dac8a0')
                cursor += 21
            while cursor < x + 68:
                width = rng.randrange(5, 11)
                h = rng.randrange(13, 28)
                spine = rng.choice(('9c6e52', '7f8b68', '69827b', 'ab8c58', '797251', '947459'))
                c.rect(cursor, row - h, width, h, '4f4736')
                c.rect(cursor, row - h, width - 1, h - 1, spine)
                c.line(cursor, row - h + 1, cursor, row - 2, 'baa37b')
                c.line(cursor + 1, row - h + 3, cursor + width - 2, row - h + 3, 'c6aa72')
                c.rect(cursor + 2, row - 8, width - 4, 3, 'b9a482')
                cursor += width + rng.randrange(0, 3)
            timber(c, x + 5, row, 74, 5, row + seed, tint=wood)
        for left in (x + 7, x + 43):
            timber(c, left, y + 119, 34, 20, left, tint=('9d7951', 'c0a173', '5b4936'))
            c.rect(left + 3, y + 122, 28, 13, '795d45')
            c.rect(left + 4, y + 123, 26, 10, '987650')
            c.ellipse(left + 13, y + 126, 8, 4, '594831')
            c.line(left + 15, y + 126, left + 19, y + 126, light_gold)
        for height in (0, 144):
            timber(c, x, y + height, 84, 6, seed + height, tint=wood)
        for left in (x + 4, x + 79):
            c.dot(left, y + 3, gold)
            c.dot(left, y + 146, shadow_gold)

    def sconce(c, x, y, lit):
        # Warm glass against a burnished backplate with a visible wall mount.
        if lit:
            glow = Canvas(66, 81)
            for inset, alpha in ((0, 9), (6, 14), (12, 23), (18, 38), (23, 58)):
                glow.ellipse(inset, inset, 66 - inset * 2, 81 - inset * 2, (244, 193, 105, alpha))
            c.blit(glow, x - 33, y - 10, 66, 81)
        c.ellipse(x - 9, y + 3, 22, 41, '96815d')
        arch(c, x - 10, y, 20, 39, '554b39')
        arch(c, x - 8, y + 2, 16, 34, '8b734c')
        c.line(x - 6, y + 9, x - 6, y + 25, 'c1a16a')
        c.ellipse(x - 3, y + 7, 6, 6, shadow_gold)
        c.dot(x - 1, y + 8, light_gold)
        c.line(x, y + 9, x, y + 22, ink, 3)
        c.poly([(x - 15, y + 27), (x - 6, y + 20), (x + 6, y + 20), (x + 15, y + 27)], '594d38')
        c.line(x - 10, y + 24, x + 9, y + 24, 'b08d55')
        c.poly([(x - 13, y + 28), (x + 13, y + 28), (x + 9, y + 49), (x - 9, y + 49)], '5e513b')
        c.poly([(x - 10, y + 30), (x + 10, y + 30), (x + 7, y + 46), (x - 7, y + 46)], 'e7b667' if lit else '394043')
        c.poly([(x - 5, y + 30), (x + 6, y + 30), (x + 4, y + 45), (x - 4, y + 44)], 'f6db99' if lit else '515d60')
        c.line(x - 8, y + 31, x - 5, y + 45, 'fae8b8' if lit else '86908b')
        c.line(x + 2, y + 29, x + 2, y + 47, '9d7543' if lit else '393632', 2)
        c.line(x - 12, y + 28, x + 12, y + 28, 'b79c67')
        c.line(x - 9, y + 48, x + 9, y + 48, 'd7b477', 2)
        c.ellipse(x - 4, y + 48, 8, 7, '705a3f')
        c.dot(x - 1, y + 51, gold)

    def lobby(lit=True):
        c = Canvas(768, 448, '2c3933')
        rng = random.Random(500)
        c.rect(20, 21, 728, 253, 'aa9a7b')
        for row, y in enumerate(range(37, 224, 27)):
            x = 20 - (38 if row % 2 else 0)
            while x < 748:
                span = rng.randrange(65, 93)
                left, right = max(20, x), min(748, x + span)
                if right - left < 3:
                    break
                c.rect(left, y, right - left, 26, rng.choice(('c4b38f', 'c9ba98', 'd1c29e', 'cdbd9b', 'c6b796')))
                c.line(left + 1, y + 1, right - 2, y + 1, 'd7c8a5')
                c.line(left + 1, y + 25, right - 1, y + 25, 'b6a485')
                for _ in range(max(0, (right - left) // 3)):
                    tx, ty = rng.randrange(left, right), rng.randrange(y + 2, y + 24)
                    c.rect(tx, ty, min(right - tx, rng.randrange(1, 5)), 1,
                           rng.choice(('c3b491', 'd2c29f', 'cebc97', 'cdbc98')))
                x += span + 1
        timber(c, 20, 22, 728, 10, 24, tint=('69543f', 'a28864', '4d432f'))
        timber(c, 20, 32, 728, 7, 30, tint=('997852', 'c8a978', '65513b'))
        for x in range(26, 740, 13):
            c.rect(x, 36, 6, 4, '735a41')
            c.rect(x, 36, 6, 1, 'b49263')
        c.rect(20, 218, 728, 55, '657056')
        for x in range(23, 733, 49):
            width = min(46, 745 - x)
            timber(c, x, 224, width, 46, x, True, ('768165', 'a5a186', '515e4a'))
            c.rect(x + 4, 230, width - 8, 33, '515e4a')
            timber(c, x + 6, 231, width - 12, 30, x + 2, True, ('81896b', '9da184', '687057'))
        timber(c, 20, 215, 728, 8, 42, tint=('ad9365', 'd7b782', '756448'))
        timber(c, 20, 269, 728, 9, 43, tint=('6b674d', 'b0a17b', '4c5040'))
        for x in (22, 258, 497, 731):
            timber(c, x, 40, 15, 231, x, True, ('8b6c4e', 'b29a71', '5f503c'))
            c.line(x + 6, 55, x + 6, 257, '9e8159')
            for y in (39, 252):
                timber(c, x - 2, y, 19, 12, x + y, tint=('82694a', 'b69a6c', '594b39'))
        for x in (145, 548):
            window(c, x, 91, 76, 104, x)
        casework(c, 40, 114, 185)
        casework(c, 644, 114, 194)
        for x in (302, 466):
            sconce(c, x, 147, lit)
        vault(c)

        # Burnished brass frame, dark enamel and a raised gold name.
        c.poly([(287, 56), (297, 50), (322, 50), (331, 44), (437, 44), (446, 50), (471, 50),
                (481, 56), (481, 84), (471, 90), (297, 90), (287, 84)], '7a6545')
        c.poly([(290, 55), (298, 51), (324, 51), (332, 46), (436, 46), (444, 51), (470, 51),
                (478, 55), (478, 81), (470, 86), (298, 86), (290, 81)], 'cda466')
        c.poly([(294, 57), (300, 54), (325, 54), (334, 49), (434, 49), (443, 54), (468, 54),
                (474, 57), (474, 79), (468, 82), (300, 82), (294, 79)], '82704d')
        c.poly([(297, 58), (301, 56), (326, 56), (335, 51), (433, 51), (442, 56), (467, 56),
                (471, 58), (471, 78), (467, 80), (301, 80), (297, 78)], '40584a')
        c.line(334, 46, 434, 46, light_gold)
        c.line(300, 52, 323, 52, 'edc887')
        c.line(445, 52, 468, 52, 'edc887')
        c.line(301, 79, 467, 79, '597364')
        coin(c, 312, 68, 8)
        coin(c, 456, 68, 8)
        bank_lettering(c, 384, 54, 3, ((1, 2, '293d34'), (0, -1, 'f6dda4'), (0, 0, 'd9b779')))
        for x in (184, 583):
            c.line(x - 8, 70, x, 55, '746249')
            c.line(x, 55, x + 8, 70, '746249')
            c.dot(x, 55, shadow_gold)
            timber(c, x - 17, 64, 34, 22, x, tint=('735e47', 'b79a68', '574635'))
            c.rect(x - 13, 68, 26, 14, 'e0cd9f')
            for y in (71, 74, 77):
                c.line(x - 9, y, x + 5, y, 'ab9472')
            c.rect(x + 6, 75, 4, 4, '8c6b49')

        # Broad, alternating planks and perspective taper on the woven runner.
        c.rect(20, 278, 728, 162, '8c7555')
        for row, y in enumerate(range(278, 441, 13)):
            for x in range(20 - row % 3 * 36, 748, 112):
                l, r = max(20, x + 1), min(747, x + 111)
                fill = rng.choice(('a88e62', 'a78b60', 'ae9167', 'b0986c', 'a68b60'))
                if r - l > 4:
                    timber(c, l, y, r - l, 12, x + y, tint=(fill, 'bea478', '997d54'))
        c.rect(20, 440, 728, 6, '514f40')
        c.rect(20, 440, 728, 2, '8f7952')
        c.poly([(319, 301), (449, 301), (470, 390), (298, 390)], '756354')
        c.poly([(322, 304), (446, 304), (466, 387), (302, 387)], 'c2a06b')
        c.poly([(327, 307), (441, 307), (460, 383), (308, 383)], '7e9074')
        for y in range(312, 383, 3):
            edge = (y - 307) * .25
            c.line(round(328 - edge), y, round(440 + edge), y, '87987a')
        for x in range(305, 466, 5):
            c.line(x, 388, x - 1, 394, 'beaa7a')
        for y in (330, 360):
            for x in (360, 384, 408):
                c.poly([(x - 5, y), (x, y - 5), (x + 5, y), (x, y + 5)], 'cab589')
                c.dot(x, y, '738269')
        c.save('bank_room' if lit else 'bank_room_unlit')

    def ledger(c):
        # Offset leather boards and staggered page edges make the spread
        # read as a bound book before the ruling and entries are visible.
        c.poly([(23, 22), (34, 11), (54, 9), (64, 12), (88, 8), (103, 17),
                (105, 26), (70, 35), (60, 35), (22, 29)], '5f4a38')
        c.poly([(23, 20), (35, 10), (55, 10), (64, 13), (86, 8), (100, 15),
                (102, 25), (68, 32), (61, 33), (23, 27)], '875b47')
        c.poly([(25, 19), (37, 9), (51, 7), (63, 12), (85, 7), (98, 14),
                (99, 24), (67, 30), (61, 31), (25, 26)], 'c8ad7e')
        c.line(27, 24, 61, 29, 'ece0ba')
        c.line(66, 28, 97, 22, 'f0dfb2')
        c.line(27, 26, 60, 30, '9e835c')
        c.line(68, 29, 98, 24, 'a38b64')
        c.poly([(26, 21), (35, 11), (46, 8), (55, 9), (63, 13),
                (61, 28), (50, 24), (36, 22)], 'eddbad')
        c.poly([(64, 13), (75, 9), (85, 8), (96, 14),
                (98, 20), (84, 22), (73, 25), (64, 28)], 'f3e4bb')
        c.line(36, 12, 46, 9, 'f9edc9')
        c.line(68, 13, 85, 9, 'faf0cc')
        c.line(62, 14, 60, 27, 'c3a678', 2)
        c.line(64, 14, 63, 27, 'b19165')
        c.line(44, 12, 39, 20, 'be8c6c')
        c.line(83, 12, 87, 20, 'c79676')
        for x, y in ((39, 13), (37, 16), (35, 19)):
            c.line(x, y, x + 18, y + 3, 'c3ad82')
            c.line(x + 6, y + 1, x + 11, y + 2, '827558')
            c.dot(x + 15, y + 2, '827558')
        for x, y in ((69, 16), (68, 19), (67, 22)):
            c.line(x, y, x + 20, y - 4, 'cbb78d')
            c.line(x + 2, y, x + 7, y - 1, '847759')
            c.line(x + 14, y - 3, x + 17, y - 4, '847759')
        c.poly([(64, 27), (68, 26), (71, 37), (70, 42), (67, 39), (65, 41)], 'a55c4d')
        c.line(66, 28, 69, 38, 'cb8667')

        c.ellipse(108, 20, 12, 8, '80623f')
        c.ellipse(109, 17, 10, 9, '485849')
        c.ellipse(110, 17, 8, 4, '8d9a7f')
        c.ellipse(112, 18, 4, 2, '333e37')
        c.line(114, 18, 127, 5, 'c7ab74')
        c.poly([(121, 11), (122, 6), (131, 2), (129, 6), (126, 10), (121, 13)], 'e8dec2')
        c.line(122, 11, 129, 4, 'b9ab86')

    def furnishings():
        c = Canvas(228, 74)
        c.rect(9, 32, 210, 39, '543f31')
        timber(c, 12, 37, 204, 28, 14, tint=('876347', 'a88458', '674936'))
        for x in (18, 82, 146):
            c.poly([(x, 40), (x + 60, 40), (x + 60, 61), (x + 57, 64), (x + 3, 64), (x, 61)], '624a37')
            c.rect(x + 2, 41, 56, 21, 'be975e')
            c.rect(x + 4, 43, 52, 17, '725338')
            timber(c, x + 6, 44, 48, 14, x, tint=('9a7550', 'b48d5b', '856345'))
            c.line(x + 7, 45, x + 52, 45, 'c49d6b')
            c.line(x + 5, 61, x + 54, 61, 'd0a974')
        for x in (9, 78, 142, 212):
            timber(c, x, 36, 6, 31, x, True, ('7b5940', 'ad865a', '5e4734'))
            c.rect(x + 1, 39, 2, 2, 'd5b67f')
            c.rect(x + 1, 62, 2, 2, 'c7a570')
        timber(c, 7, 65, 214, 7, 67, tint=('74543c', 'ba905e', '513d30'))
        c.line(10, 69, 217, 69, '9e744e')
        for x in (12, 207):
            c.rect(x, 70, 9, 4, '564235')
            c.rect(x + 1, 72, 6, 1, 'b8925e')
        c.poly([(3, 29), (14, 19), (213, 19), (225, 29)], 'ba945f')
        c.poly([(11, 27), (18, 21), (209, 21), (218, 27)], 'c3a06b')
        c.line(18, 21, 209, 21, 'd2b17c')
        c.line(11, 26, 154, 26, 'b08755')
        timber(c, 3, 28, 222, 8, 60, tint=('987047', 'd6ad77', '59432f'))
        c.line(5, 32, 222, 32, 'c39a66')
        c.ellipse(103, 43, 23, 19, '725236')
        coin(c, 114, 52, 8)
        ledger(c)

        # Brass balance scales with tray chains and a pair of coin stacks.
        c.rect(176, 6, 3, 16, shadow_gold)
        c.rect(177, 6, 1, 16, light_gold)
        c.line(165, 7, 191, 7, light_gold)
        c.ellipse(175, 3, 5, 5, gold)
        for x in (166, 190):
            c.line(x, 8, x - 5, 17, shadow_gold)
            c.line(x, 8, x + 5, 17, shadow_gold)
            c.ellipse(x - 6, 16, 12, 4, gold)
            c.rect(x - 4, 17, 8, 1, light_gold)
        c.ellipse(170, 21, 15, 4, shadow_gold)
        c.rect(172, 21, 10, 2, gold)
        for x, top in ((199, 21), (205, 19)):
            c.rect(x, top, 6, 26 - top, shadow_gold)
            c.rect(x, top, 6, 1, light_gold)
            c.rect(x + 1, top + 2, 4, 1, gold)
        c.save('bank_counter')

        c = Canvas(142, 76)
        for x in (15, 117):
            timber(c, x, 61, 9, 14, x, True, ('6c4e3a', 'a58158', '483b31'))
            c.rect(x + 1, 72, 7, 2, 'c2a375')
        c.poly([(3, 42), (12, 23), (17, 12), (33, 8), (108, 8), (126, 12), (136, 42),
                (139, 59), (132, 67), (10, 67), (3, 61)], '553f39')
        c.poly([(11, 39), (18, 15), (33, 10), (107, 10), (123, 15), (132, 39)], '9d6654')
        c.poly([(20, 17), (33, 13), (108, 13), (122, 18), (118, 36), (24, 36)], 'ad775f')
        c.line(24, 17, 37, 14, 'c69b7d')
        c.line(37, 14, 106, 14, 'c39778')
        c.line(26, 34, 116, 34, '7c5045')
        for y, offset in ((20, 0), (28, 9)):
            for x in range(34 + offset, 113, 18):
                c.poly([(x - 5, y), (x, y - 4), (x + 5, y), (x, y + 4)], 'a5715e')
                c.dot(x, y, '68483d')
                c.dot(x, y - 1, 'cc9c79')
        c.rect(9, 51, 124, 13, '825347')
        c.line(12, 63, 129, 63, 'ac7660')
        c.poly([(25, 37), (117, 37), (125, 50), (18, 50)], 'bb8a6f')
        c.poly([(18, 50), (125, 50), (121, 57), (22, 57)], '9d6654')
        c.line(25, 38, 116, 38, 'c99679')
        c.line(21, 50, 123, 50, 'd2aa86')
        c.line(25, 55, 118, 55, 'b48066')
        for arm, direction in ((14, 1), (127, -1)):
            c.poly([(arm - direction * 9, 35), (arm, 29), (arm + direction * 7, 35),
                    (arm + direction * 5, 61), (arm - direction * 10, 62)], '8d5b4e')
            c.ellipse(arm - 10, 30, 20, 14, 'b47e65')
            c.ellipse(arm - 7, 32, 13, 9, 'be8b70')
            c.line(arm - 5, 34, arm + 4, 34, 'cca987')
            c.line(arm - direction * 7, 44, arm - direction * 7, 56, 'a16d58')
        c.save('bank_lobby_sofa')

        c = Canvas(92, 30)
        c.poly([(10, 4), (82, 4), (90, 24), (2, 24)], '655b48')
        c.poly([(12, 6), (80, 6), (87, 23), (5, 23)], 'b79c67')
        c.poly([(14, 8), (78, 8), (82, 21), (10, 21)], '7b8768')
        for y in (10, 13, 16, 19):
            c.line(13 - (y - 10) // 3, y, 79 + (y - 10) // 3, y, '909779')
        for x in range(8, 90, 4):
            c.line(x, 24, x - 1, 27, 'baa379')
        for x in (36, 46, 56):
            c.poly([(x - 2, 14), (x, 11), (x + 2, 14), (x, 17)], light_gold)
        c.save('bank_exit_mat')

    def hours_sign():
        c = Canvas(72, 100)
        wood = ('785a41', 'ad8a5e', '524436')
        for x in (7, 58):
            timber(c, x, 12, 7, 88, x, True, wood)
            c.rect(x - 1, 94, 9, 5, '625747')
            c.line(x, 94, x + 6, 94, '9a805b')
        c.poly([(3, 16), (10, 12), (18, 12), (21, 7), (50, 7), (54, 12),
                (62, 12), (68, 16), (68, 82), (65, 88), (7, 88), (3, 82)], '4b5143')
        c.poly([(6, 17), (12, 15), (20, 15), (24, 10), (47, 10), (51, 15),
                (60, 15), (65, 17), (65, 82), (62, 85), (10, 85), (6, 82)], '88957b')
        timber(c, 10, 18, 52, 63, 541, True, ('b09160', 'd1b27b', '785f48'))
        c.rect(14, 24, 44, 53, 'dfcda2')
        c.line(14, 76, 57, 76, 'c1aa7a')
        c.line(14, 24, 57, 24, 'f2dfb1')
        c.line(16, 49, 55, 49, 'b49f75')
        coin(c, 36, 36, 8)
        for x in (11, 60):
            for y in (20, 79):
                c.ellipse(x - 1, y - 1, 3, 3, shadow_gold)
                c.dot(x - 1, y - 1, light_gold)
        c.save('bank_hours')

    exterior()
    lobby()
    lobby(False)
    furnishings()
    hours_sign()
