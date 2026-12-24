"""Ground, paths and beach surfaces on the overworld pixel grid."""
import math
import random


def install(api):
    Canvas, rgba = api['Canvas'], api['rgba']
    ground_width = 3072

    def tones(colour, offsets):
        base = rgba(colour)[:3]
        return [tuple(max(0, min(255, channel + offset)) for channel in base) + (255,)
                for offset in offsets]

    def road_edges(x):
        centre = 104 + 5 * math.sin(x / 91) + 2 * math.sin(x / 38)
        width = 35 + 4 * math.sin(x / 119)
        return centre - width + 1.6 * math.sin(x / 13), centre + width + 1.8 * math.sin(x / 16)

    def tuft(c, r, x, y, size, pale=False, visible=True):
        shadow, stem, lit = ('788553', '9da36a', 'b6b77c') if pale else ('526a44', '829750', 'a9b46d')
        if visible:
            c.ellipse(x - size, y - 1, size * 2.2 + 2, max(2, size * .47), shadow)
        for offset in range(-size, size + 1, 2):
            tip = x + offset * 1.45 + r.randrange(-1, 2)
            height = r.randrange(max(2, size // 2), size + 3)
            if not visible:
                continue
            foot = x + offset * .48
            c.line(foot, y, tip, y - height, stem)
            c.dot(tip, y - height, lit)
            if height >= 6:
                c.dot(tip, y - height + 1, lit)

    def ground():
        c = Canvas(ground_width, 300)
        r = random.Random(248)
        grass_near = tones('657f4c', range(-13, 14))
        grass_far = tones('718854', range(-13, 14))
        dirt = tones('b4a47a', range(-15, 16))
        worn = tones('a19566', range(-12, 13))
        # Leave short grass at foundations and beneath each contact shadow.
        footprints = [(.1, -.12, 3.37), (12, .07, 2.57), (19, .03, 2.29), (26, .03, 2.55),
                      (5.5, -.1, 1.14), (-5.95, -.46, .76), (7.5, -.57, .79)]

        def taller_grass_fits(x, y):
            world_x, world_y = x / 48 - 33, .75 - y / 48
            return all(abs(world_x - centre) > radius + .13 or abs(world_y - foot) > .22
                       for centre, foot, radius in footprints)
        edges = [road_edges(x) for x in range(c.w)]
        swells = [(math.sin(x / 48) * 2.3 + math.sin(x / 21) * 1.2,
                   math.sin(x / 78) * 3.8 + math.cos(x / 16) * 1.5) for x in range(c.w)]
        for y in range(c.h):
            for x, (upper, lower) in enumerate(edges):
                distance = min(y - upper, lower - y)
                wave, field = swells[x]
                if distance > r.randrange(-4, 5):
                    if distance < 4:
                        color = worn[12 + r.randrange(-5, 6)]
                    else:
                        # A worn lane and irregular earth mottling, independent of the pixel grid.
                        rut = math.sin(y / 5.7 + wave * .47 + x / 59)
                        shade = round(field + 2.7 * rut + r.randrange(-3, 4))
                        color = dirt[15 + shade]
                else:
                    shade = round(wave + 3.2 * math.sin(y / 13 + x / 47) + r.randrange(-3, 4))
                    color = (grass_far if y < upper else grass_near)[13 + shade]
                c.p[y * c.w + x] = color

        for _ in range(3400):
            x, y = r.randrange(5, c.w - 6), r.randrange(5, c.h - 7)
            upper, lower = edges[x]
            if upper + 5 < y < lower - 6:
                w = r.choice([1, 2, 2, 3, 4])
                c.rect(x, y, w, 1, r.choice(['c3b58b', 'a39367', 'a99a70', 'c8b78a']))
                if w > 2 and r.random() < .38:
                    c.line(x, y + 1, x + w - 2, y + 1, '93865f')
            elif y < upper - 1 or y > lower + 3:
                if r.random() < .57 + .23 * math.sin(x / 37 + y / 19):
                    tuft(c, r, x, y, r.randrange(2, 7), visible=taller_grass_fits(x, y))
                else:
                    c.rect(x, y, r.randrange(2, 6), 1, r.choice(['829353', '596e44', '90a15d']))
        for _ in range(275):
            x = r.randrange(8, c.w - 8)
            y = round(r.choice(edges[x]) + r.randrange(-6, 7))
            c.ellipse(x, y, 5, 3, '898563')
            c.line(x + 1, y, x + 3, y, 'c1b389')
        for _ in range(135):
            x, y = r.randrange(8, c.w - 8), r.randrange(14, c.h - 10)
            if edges[x][0] - 7 < y < edges[x][1] + 8:
                continue
            flower_color = r.choice(['c5ba76', 'd9cb94', 'bdad79'])
            if not taller_grass_fits(x, y):
                continue
            c.line(x, y, x + 1, y - 4, '738448')
            c.rect(x - 1, y - 5, 3, 2, flower_color)
            c.dot(x, y - 5, 'e7d4a3')
            c.dot(x + 1, y - 2, 'a2a75e')
        c.save('ground')

    def beach_sand():
        c = Canvas(640, 300)
        r = random.Random(904)
        dry = tones('c9b887', range(-16, 17))
        damp = tones('afa37a', range(-11, 12))
        dune = tones('aba576', range(-14, 15))
        edge = [round(562 + 14 * math.sin(y / 39) + 5 * math.sin(y / 13) - y * .13) for y in range(c.h)]
        tide = [round(3 + 2 * math.sin(x / 43) + 1.4 * math.sin(x / 12)) for x in range(c.w)]
        for y, bank in enumerate(edge):
            for x in range(min(c.w, bank + 16)):
                depth = y - tide[x]
                if depth < 0 or x > bank + r.randrange(-10, 16):
                    continue
                ripple = math.sin(y / 3.9 + x / 66 + 1.3 * math.sin(x / 23))
                shade = round(r.randrange(-3, 4) + 3 * math.sin(x / 67 + y / 31) + ripple * 2)
                if depth < 2 + r.randrange(3):
                    color = rgba('e0d0a1')
                elif depth < 10 + r.randrange(8):
                    color = damp[11 + shade]
                elif x > bank - 13 + r.randrange(10):
                    color = dune[14 + shade]
                else:
                    color = dry[16 + shade]
                c.p[y * c.w + x] = color
        for _ in range(3800):
            x, y = r.randrange(4, 576), r.randrange(9, 298)
            if x >= edge[y] - 10:
                continue
            c.rect(x, y, r.choice([1, 1, 1, 2, 3]), 1, r.choice(['d2c292', 'bdad7e', 'dac79a', 'b2a276']))
        for _ in range(170):
            x, y = r.randrange(7, 578), r.randrange(14, 292)
            if x >= edge[y] - 7:
                continue
            w = r.randrange(2, 7)
            c.ellipse(x, y, w, 2, 'a4956d')
            c.line(x, y, x + w - 2, y, r.choice(['ddcba0', 'ccb891', 'aaa180']))
            if w > 4 and r.random() < .33:
                c.line(x + 1, y - 1, x + 3, y - 1, 'e2d1aa')
                c.dot(x + 2, y + 1, '897f60')
        for _ in range(106):
            y = r.randrange(15, 295)
            x = edge[y] + r.randrange(-13, 17)
            tuft(c, r, x, y, r.randrange(2, 6), pale=True)
        c.save('beach_sand')

    def village_cobbles():
        c = Canvas(1480, 180)
        r = random.Random(413)
        stones = [
            ('8e8b68', 'a6a181', 'c1b695'),
            ('94906f', 'ada687', 'c6b999'),
            ('9b8c69', 'b4a583', 'cbbb96'),
            ('878a70', 'a1a38a', 'bcb79a'),
        ]
        for row in range(12):
            x = 4 - (row % 2) * 7
            while x < c.w:
                width = r.randrange(8, 17)
                h = r.randrange(4, 8)
                y = 37 + row * 7 + r.randrange(-2, 3)
                ground_x = round((41.76 + x / 50) * 48)
                # The ground sprite reflects at its east edge in the bank lane.
                upper, lower = road_edges(min(ground_x, 2 * ground_width - 1 - ground_x))
                ground_y = .35 * 48 + y * 48 / 50
                margin = min(x / 42, (c.w - x) / 42, (ground_y - upper - 2) / 9, (lower - ground_y - 6) / 9)
                if r.random() < margin:
                    shade, fill, lit = r.choice(stones)
                    c.poly([(x + 2, y), (x + width - 2, y - 1), (x + width, y + 2),
                            (x + width - 1, y + h), (x + 2, y + h + 1), (x - 1, y + h - 2),
                            (x, y + 2)], shade)
                    c.poly([(x + 2, y), (x + width - 2, y), (x + width - 1, y + 2),
                            (x + width - 2, y + h - 1), (x + 2, y + h), (x, y + h - 2),
                            (x + 1, y + 2)], fill)
                    c.line(x + 2, y + 1, x + width - 3, y, lit)
                    c.dot(x + width // 2, y + h - 2, shade)
                x += width + r.randrange(1, 4)
        c.save('village_cobbles')

    api.update(ground=ground, beach_sand=beach_sand, village_cobbles=village_cobbles)
