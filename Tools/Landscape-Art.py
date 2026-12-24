"""Coastal water, a single continuous shoreline, and layered woodland."""
import math
import random


def install(api):
    Canvas = api['Canvas']
    rgba = api['rgba']

    def outdoor_landscape(animate_shore=False):
        c = Canvas(3072, 336)
        water_random = random.Random(31103)

        def point(x, y):
            return ((x + 33) * 48, (6.5 - y) * 48)

        def profile(points):
            heights = []
            segment = 0
            for x in range(c.w):
                wx = x / 48 - 33
                while segment < len(points) - 2 and wx > points[segment + 1][0]:
                    segment += 1
                a, ya = points[segment]
                b, yb = points[segment + 1]
                t = max(0, min(1, (wx - a) / (b - a)))
                eased = (1 - math.cos(t * math.pi)) / 2
                heights.append(round(point(0, ya + (yb - ya) * eased)[1]))
            return heights

        # One coast edge serves all the terrain layers. The sand margin narrows
        # towards the headland, where the curve meets the distant waterline.
        tip_x, tip_y = point(-25.75, 3.04)
        coast = []
        beach_width = []
        for y in range(c.h):
            t = max(0, (y - tip_y) / (c.h - tip_y))
            coast.append(round(tip_x + 252 * t * (1.64 - .64 * t)))
            beach_width.append(round(1 + 8 * t))

        horizon = 167
        for y in range(horizon, c.h):
            t = (y - horizon) / (c.h - horizon)
            col = tuple(round(a + (b - a) * t) for a, b in zip((137, 174, 160), (82, 139, 129)))
            alpha = min(255, round((y - horizon + 1) / 10 * 255))
            c.rect(0, y, c.w, 1, (*col, alpha))
        for _ in range(1050):
            y = water_random.randrange(178, c.h)
            x = water_random.randrange(coast[y])
            w = min(coast[y] - x, water_random.randrange(2, 16))
            c.rect(x, y, w, 1, water_random.choice(['89afa0', '7eaa99', '9abca7', '769f95']))
        for island in [[(-32.5, 2.97), (-31.8, 3.12), (-31.1, 3.19), (-30.5, 3.10), (-29.9, 2.96)],
                       [(-29.5, 2.96), (-28.8, 3.12), (-28.2, 3.08), (-27.5, 2.96)]]:
            heights = profile(island)
            for x in range(round(point(*island[0])[0]), round(point(*island[-1])[0])):
                c.rect(x, heights[x], 1, horizon + 5 - heights[x], 'a9c0ac')

        far = profile([(-25.75, 3.04), (-23.9, 3.27), (-21.4, 3.38), (-18, 3.8),
                       (-15, 4.15), (-12, 4.25), (-9, 4.50), (-6.6, 4.95),
                       (-4.8, 5.25), (-3.74, 5.51), (-3.15, 5.65), (-2.6, 5.90),
                       (-2.20, 5.78), (-1.70, 5.52), (-.4, 5.25), (1.1, 5.15),
                       (2.72, 5.34), (3.5, 5.55), (4.02, 5.40), (4.52, 5.06), (5.7, 4.85), (8.8, 4.90), (12, 4.50),
                       (15, 4.75), (19, 4.35), (23, 4.60), (27, 4.10), (31, 4.50)])
        middle = profile([(-25.75, 3.03), (-23.9, 3.14), (-21.4, 3.24), (-18, 3.50),
                          (-15.4, 3.65), (-12, 3.45), (-8, 3.85), (-4.2, 4.10),
                          (-.3, 4.02), (3.4, 4.18), (7.4, 3.82), (12, 3.98),
                          (17, 3.60), (23, 3.93), (28, 3.55), (31, 3.70)])
        forest = profile([(-25.75, 2.98), (-23.9, 2.96), (-21.3, 2.97), (-18, 2.93),
                          (-14, 2.78), (-10, 2.50), (-6, 2.72), (-2, 2.55),
                          (2, 2.68), (7, 2.42), (12, 2.72), (18, 2.50),
                          (24, 2.70), (31, 2.53)])
        peaks = []
        for wx, left, right, height in [
            (-20.3, 90, 110, 60), (-9, 115, 155, 85), (-2.6, 145, 160, 143),
            (3.5, 105, 160, 107), (8.8, 115, 122, 82), (15, 108, 160, 90),
            (23, 128, 148, 82), (31, 107, 90, 73),
        ]:
            x = min(c.w - 1, round(point(wx, 0)[0]))
            peaks.append((x, x - left, x + right, height))
        api['paint_mountains'](c, far, coast, peaks)
        for heights, colour in [(middle, '9fb7a5'), (forest, '8daa90')]:
            colour = rgba(colour)
            for y, edge in enumerate(coast):
                for x in range(edge, c.w):
                    if y >= heights[x]:
                        c.p[y * c.w + x] = colour

        woods_random = random.Random(2719)

        def woodland(offset, spacing, scale, colours):
            shade, crown, lit, sparkle = colours
            trees = Canvas(c.w, c.h)
            floor = [c.h] * c.w
            for x in range(round(tip_x) + 2, c.w + spacing, spacing):
                x += woods_random.randrange(-2, 3)
                centre = min(c.w - 1, x)
                growth = min(1, max(0, x - tip_x) / 230)
                height = max(4, round(scale * (.47 + .53 * growth) * woods_random.uniform(.72, 1.24)))
                base = forest[centre] + round(offset * (.24 + .76 * growth))
                base += woods_random.randrange(-3, 4)
                if base >= c.h or x < coast[base] + beach_width[base] + 2:
                    continue
                top = base - height
                kind = woods_random.randrange(4)
                half = max(spacing * .65, height * ([.23, .29, .34, .40][kind]))
                left, right = round(x - half), round(x + half)
                for xx in range(max(0, left), min(c.w, right + 1)):
                    cover = int(height * (.14 + .10 * (1 - abs(x - xx) / half)))
                    floor[xx] = min(floor[xx], base - cover)
                if kind < 2:
                    lean = woods_random.choice([-1, 0, 1])
                    for step, width in [(.02, .39), (.23, .69), (.44, 1)]:
                        y = top + height * step
                        tip = (x + lean, y)
                        left_edge = (x - half * width, y + height * .48)
                        right_edge = (x + half * width, y + height * .52)
                        trees.poly([tip, left_edge, right_edge], shade)
                        trees.poly([tip, left_edge, (x + .5, y + height * .40)], crown)
                        if height >= 12:
                            trees.line(x - half * width * .62, y + height * .38,
                                       x - .5, y + height * .25, lit)
                    continue

                # Offset crown clusters with distinct small planes of light.
                lobes = [(-.82, .40, 1.51, .57), (-.57, .04, 1.13, .72), (-.10, .31, 1.13, .58)]
                if kind == 3:
                    lobes = [(-1, .33, 1.25, .64), (-.24, .25, 1.22, .67), (-.73, .10, 1.22, .54)]
                for dx, dy, width, depth in lobes:
                    u, v = x + dx * half, top + dy * height
                    w, h = half * width, height * depth
                    trees.ellipse(u, v, w, h, shade)
                    trees.ellipse(u + 1, v, w * .86, h * .69, crown)
                    if w >= 4:
                        trees.ellipse(u + 1, v + h * .11, w * .54, max(1, h * .27), lit)
                    if h >= 7 and w >= 5:
                        trees.dot(u + w * .29, v + h * .20, sparkle)

            base_colour = rgba(shade)
            for y in range(c.h):
                edge = coast[y] + beach_width[y]
                row = y * c.w
                for x in range(edge, c.w):
                    pixel = trees.p[row + x]
                    if pixel[3]:
                        c.p[row + x] = pixel
                    elif y >= floor[x]:
                        c.p[row + x] = base_colour

        for params in [
            (8, 5, 8, ('91aa94', '9ab199', 'a5baa0', 'aabea5')),
            (24, 6, 12, ('89a38d', '92aa90', '9eb499', 'a2b99e')),
            (38, 6, 14, ('829e87', '8da78c', '99b095', '9fb79c')),
            (52, 7, 16, ('7c9a83', '89a488', '94ae91', '9cb29a')),
            (67, 7, 17, ('76967e', '83a184', '90aa8d', '97b096')),
            (82, 8, 19, ('71917b', '7c9c80', '8ba68a', '93ae91')),
            (97, 8, 20, ('6b8d76', '79997d', '85a185', '8fac8e')),
            (111, 9, 20, ('678a72', '75967a', '83a084', '8ba88b')),
            (125, 9, 22, ('63866e', '709277', '7c9d80', '87a586')),
            (140, 9, 24, ('5e826a', '6c9074', '7a9b7c', '84a081')),
        ]:
            woodland(*params)

        # A fine strandline follows the exact same curve all the way to the sea.
        for y in range(round(tip_y), c.h):
            x, width = coast[y], beach_width[y]
            c.rect(x, y, width, 1, 'afbfa3')
            if width > 3:
                c.rect(x + width - 2, y, 2, 1, '9eb396')
            if y > tip_y + 20 and (y // 7) % 4 != 2:
                c.rect(x - 2, y, 2, 1, 'a1bcaa')
        c.save('world_landscape')
        gull_flight()
        if animate_shore:
            api['shore_surf'](coast)

    def gull_flight():
        width, height = 24, 16
        wing_positions = [-6, -3, 0, 3, 6]
        atlas = Canvas(width * len(wing_positions), height)
        for frame, lift in enumerate(wing_positions):
            gull = Canvas(width, height)
            near_tip, far_tip = 8 + .70 * lift, 6 + .56 * lift
            ink, wing, wing_light = '576c68', '83968e', 'a5b4a7'
            # Powder-grey wings and charcoal primaries over a pale, registered body.
            gull.poly([(12, 8), (15, 5.8 + .15 * lift), (18, far_tip - .6), (22, far_tip),
                       (22, far_tip + 1), (19, far_tip + 2.1), (16, 8.8 + .17 * lift), (13, 10)], ink)
            gull.poly([(13, 8), (16, 6.5 + .15 * lift), (18.5, far_tip + .1), (21, far_tip + .5),
                       (18, far_tip + 1.6), (15, 9)], wing)
            gull.dot(21, round(far_tip + .4), 'c3c9b7')

            gull.poly([(6, 8), (9, 7), (14, 7), (16, 5.6), (19, 5.6), (21, 7.3),
                       (18, 9), (14, 10.3), (10, 10.7), (6, 10), (3, 9.2)], ink)
            gull.poly([(7, 8.4), (10, 7.6), (14, 7.6), (16, 6.3), (19, 6.3), (20, 7.4),
                       (17, 8.8), (14, 9.6), (10, 10), (7, 9.5), (4, 9)], 'b4c2b1')
            gull.poly([(11, 8.1), (15, 7.6), (16, 6.3), (19, 6.1), (20, 6.9),
                       (18, 8.4), (15, 8.7), (12, 9.3)], 'e4e4cc')
            gull.dot(18, 6, '6c8278')
            gull.line(20, 7, 22, 7, 'ad965f')
            gull.dot(22, 7, '847b61')

            gull.poly([(14, 8), (10, 6 + .3 * lift), (7, near_tip - .8), (3, near_tip - .5),
                       (2, near_tip + .2), (4, near_tip + 1.5), (7, near_tip + 2.1),
                       (10, 9.5 + .3 * lift), (13, 10), (15, 9)], ink)
            gull.poly([(14, 8), (10, 6.8 + .3 * lift), (7, near_tip), (4, near_tip),
                       (6, near_tip + 1.1), (8, near_tip + 1.2), (11, 9.2 + .24 * lift), (13, 9.5)], wing_light)
            gull.dot(3, round(near_tip), 'd6d9c2')
            gull.line(6, round(near_tip + 1), 10, round(8.8 + .3 * lift), wing)
            atlas.blit(gull, frame * width, 0, width, height)
        atlas.save('gull_flight_atlas')

    def forest_verge():
        # Same 48px/world-unit grid and colours as the meadow. Irregular tufts
        # conceal the straight rear edge of the terrain behind the oak roots.
        c = Canvas(720, 48)
        r = random.Random(714)
        surface = []
        for x in range(c.w):
            rise = min(1, x / 100, (c.w - x) / 74)
            y = round(23 - rise * (9 + 3 * math.sin(x / 26) + 2 * math.sin(x / 11)))
            surface.append(y)
            c.rect(x, y, 1, 40 - y, '70894f')
        for x in range(6, c.w - 5, 2):
            y = surface[x]
            colour = r.choice(['718951', '6a844e', '7d9257', '81975c', '64834d'])
            c.line(x, y + 2, x + r.randrange(-3, 4), y - r.randrange(1, 7), colour)
        for _ in range(790):
            x = r.randrange(c.w)
            y = r.randrange(surface[x] + 2, 46)
            colour = r.choice(['68844e', '7b9156', '809555', '657d4c'])
            c.rect(x, y, r.randrange(2, 10), r.choice([1, 1, 2]), colour)
        for x in range(c.w):
            for y in range(c.h):
                edge = min(1, x / 65, (c.w - x) / 71, (c.h - y) / 15)
                if r.random() > edge:
                    c.p[y * c.w + x] = (0, 0, 0, 0)
        c.save('forest_verge')

    api['outdoor_landscape'] = outdoor_landscape
    api['forest_verge'] = forest_verge
