"""Hazy coastal ridges and layered cloud banks, at 48 pixels per world unit."""
import math
import random


def install(api):
    Canvas, rgba = api['Canvas'], api['rgba']

    def blend(a, b, amount):
        return tuple(round(x + (y - x) * amount) for x, y in zip(a, b))

    def celestial_discs():
        # The 42-pixel discs match the existing world diameters. The rest of
        # the canvas gives each glow room to fade before the sprite edge.
        sun = Canvas(64, 64)
        moon = Canvas(64, 64)
        rng = random.Random(5321)
        seas = [(-7, -5, 10, 7), (5, -9, 7, 5), (8, 1, 8, 9), (-2, 6, 5, 5)]
        craters = [(-7, 9, 4.6), (9, 9, 3.8), (13, -4, 3), (-13, -8, 2.9),
                   (2, 14, 2.5), (-12, 3, 2.3), (0, -14, 2.1), (5, 2, 1.6)]
        for y in range(64):
            for x in range(64):
                dx, dy = x - 31.5, y - 31.5
                radius = math.hypot(dx, dy)
                if radius >= 21:
                    glow = max(0, (32 - radius) / 11) ** 2
                    sun.dot(x, y, (255, 193, 102, round(28 * glow)))
                    moon.dot(x, y, (190, 218, 234, round(12 * glow)))
                    continue

                grain = rng.uniform(-1, 1)
                current = math.sin(dx * .39 + math.sin(dy * .27) * 1.6) * math.cos(dy * .42)
                warmth = min(1, max(0, (radius / 21) ** 3 * .78 + .12 * current + .045 * grain))
                solar = blend((255, 241, 185), (242, 170, 89), warmth)
                if 18.8 < radius < 20 and dy < -5:
                    solar = blend(solar, (255, 232, 164), .38)
                sun.dot(x, y, solar)

                sphere = math.sqrt(1 - (radius / 21) ** 2)
                light = .60 * sphere - (dx + dy) / 90 + grain * .055
                mare = max(1 - math.hypot((dx-cx) / w, (dy-cy) / h)
                           for cx, cy, w, h in seas)
                light -= max(0, min(1, mare * 2 + .10 * current)) * .31
                for cx, cy, width in craters:
                    u, v = (dx - cx) / width, (dy - cy) / width
                    edge = math.hypot(u, v)
                    if edge < .76:
                        light -= .14 - (u + v) * .10
                    elif edge < 1.04:
                        light += (u + v) * .20
                lunar = blend((111, 135, 156), (233, 239, 227), min(1, max(0, .27 + light)))
                moon.dot(x, y, lunar)
        sun.save('sky_sun')
        moon.save('sky_moon')

    def coastal_sky():
        c = Canvas(3072, 432)
        clouds = Canvas(c.w, c.h)
        r = random.Random(1917)
        stops = [(0, (145, 186, 192)), (91, (170, 199, 196)),
                 (185, (201, 216, 199)), (255, (223, 224, 191)),
                 (287, (203, 215, 187)), (432, (147, 173, 151))]
        for (a, upper), (b, lower) in zip(stops, stops[1:]):
            for y in range(a, b):
                t = (y - a) / (b - a)
                c.rect(0, y, c.w, 1, blend(upper, lower, t))
        c.save('landscape_sky_clear')

        def paint_cloud(x, y, colour, strength, opacity):
            i = y * c.w + x
            # The menu artwork uses the original baked sky. In gameplay the
            # same shapes cover the celestial sprites with their own opacity.
            c.p[i] = blend(c.p[i], colour, strength)
            behind = clouds.p[i]
            remainder = behind[3] / 255 * (1 - opacity)
            total = opacity + remainder
            if total > 0:
                rgb = tuple(round((front * opacity + back * remainder) / total)
                            for front, back in zip(colour[:3], behind[:3]))
                clouds.p[i] = (*rgb, round(total * 255))

        # Long, tapered strokes follow the wind. Fractional edge coverage
        # feathers each shape continuously from its core to its tips.
        wisps = [(18, 103, 120, 5, -7), (238, 127, 118, 4, -5), (535, 113, 107, 5, -8),
                 (715, 140, 127, 6, -9), (1032, 106, 179, 7, -11), (1208, 140, 92, 4, -3),
                 (1526, 116, 174, 8, -9), (1813, 123, 132, 5, -6), (2030, 103, 140, 6, -7),
                 (2246, 137, 133, 5, -9), (2567, 108, 166, 7, -10), (2880, 145, 143, 6, -8)]
        for left, base, width, height, rise in wisps:
            for dx in range(width):
                u = (dx + .5) / width
                taper = math.sin(math.pi * u)
                centre = base + rise * u + 1.8 * math.sin(math.tau * u)
                half = height * taper * (.35 + .12 * math.sin(8 * u))
                upper, lower = centre - half, centre + half
                x = left + dx
                for y in range(math.floor(upper), math.ceil(lower)):
                    coverage = min(lower, y + 1) - max(upper, y)
                    strength = coverage * (.15 + .29 * taper)
                    paint_cloud(x, y, (233, 234, 213, 255), strength, strength)

        # Individual cumulus banks with sunlit tops, cool undersides and broken
        # thin tails. Art spans the whole map, so clouds never tile across a seam.
        banks = [(92, 154, 140, 31), (348, 123, 151, 42), (621, 177, 103, 22),
                 (883, 133, 191, 41), (1162, 170, 127, 26), (1397, 121, 182, 43),
                 (1710, 161, 133, 36), (1914, 141, 161, 36), (2175, 174, 112, 27),
                 (2450, 132, 166, 44), (2758, 164, 179, 35), (3011, 120, 158, 39)]
        for cx, bottom, width, height in banks:
            outline = []
            left = cx - width // 2
            lobes = [(u, r.uniform(.14, .25), r.uniform(.47, .91))
                     for u in [.14, .26, .40, .53, .65, .76, .89]]
            for x in range(max(0, left), min(c.w, left + width)):
                u = (x - left) / width
                mass = max((math.sqrt(max(0, 1 - ((u - centre) / size) ** 2)) * lift
                            for centre, size, lift in lobes), default=0)
                tail = max(0, math.sin(math.pi * u)) ** .43
                cloud_top = round(bottom - height * mass * tail)
                cloud_bottom = round(bottom + (1.2 + 2 * math.sin(9 * u)) * tail)
                if cloud_top < cloud_bottom:
                    outline.append((x, cloud_top, cloud_bottom))
            for x, y0, y1 in outline:
                u = (x - left) / width
                for y in range(y0, y1):
                    depth = (y - y0) / max(1, y1 - y0)
                    colour = (238, 236, 211, 255) if depth < .35 else (226, 229, 209, 255)
                    if depth > .64:
                        fold = math.sin(x / 8) * .09 + math.sin(x / 18) * .09
                        colour = (203, 216, 201, 255) if depth + fold > .87 else (217, 225, 206, 255)
                    strength = min(.95, .52 + (y1 - y0) / 25) * (1 - .2 * u)
                    # A thick bank hides the disk in its core and softens it
                    # across the thinner tips and edges.
                    core = min(1, (y1 - y0) / 19, depth * 7, (1 - depth) * 7)
                    opacity = strength + (1 - strength) * core
                    paint_cloud(x, y, colour, strength, opacity)
        c.save('landscape_sky')
        clouds.save('landscape_clouds')

    def paint_mountains(c, heights, coast, peaks):
        # Joined faces fade into the haze at their feet. The ridge and
        # silhouette share the same profile as the terrain and sea mask.
        rocky = Canvas(c.w, c.h)
        mask = [False] * len(c.p)
        r = random.Random(5904)
        for y, edge in enumerate(coast):
            for x in range(edge, c.w):
                if y >= heights[x]:
                    fog = min(1, max(0, (y - 42) / 154))
                    rocky.p[y * c.w + x] = blend((139, 165, 159, 255), (177, 196, 177, 255), fog)
                    mask[y * c.w + x] = True
        for peak_x, left, right, height in peaks:
            crest = heights[peak_x]
            tip = (peak_x, crest)
            spur = (peak_x + height * .32, crest + height * .41)
            foot_y = crest + height
            rocky.poly([tip, (peak_x - height * .15, crest + height * .31),
                        (peak_x - height * .44, crest + height * .55), (left, foot_y),
                        (peak_x + height * .64, foot_y), spur], 'aabcb0')
            rocky.poly([tip, (peak_x + height * .25, crest + height * .20),
                        (peak_x + height * .71, crest + height * .40), (right, foot_y),
                        (peak_x + height * .64, foot_y), spur], '8daaa2')
            rocky.poly([(peak_x + height * .25, crest + height * .23),
                        (peak_x + height * .42, crest + height * .40),
                        (peak_x + height * .55, crest + height * .58),
                        (peak_x + height * .95, crest + height * .79),
                        (peak_x + height * .64, crest + height * .71)], '9ab3a8')
            rocky.poly([(peak_x - height * .08, crest + height * .22),
                        (peak_x - height * .44, crest + height * .55), (left + 18, foot_y - 5),
                        (peak_x - height * .39, crest + height * .68),
                        (peak_x - height * .19, crest + height * .49)], '96b1a7')
            rocky.line(peak_x + height * .18, crest + height * .23,
                       peak_x + height * .40, crest + height * .49, 'bcc9b6')

        for y, edge in enumerate(coast):
            fog = max(0, min(.91, (y - 51) / 102))
            for x in range(edge, c.w):
                i = y * c.w + x
                if mask[i]:
                    c.p[i] = blend(rocky.p[i], (178, 195, 177, 255), fog)
        # Little seams and fine scree flecks follow the faces and taper into haze.
        for _ in range(5050):
            x = r.randrange(430, c.w - 5)
            y = heights[x] + r.randrange(1, 88)
            i = y * c.w + x
            if y > 177 or not mask[i]:
                continue
            amount = r.choice([-5, -3, 4, 7])
            length = r.choice([1, 1, 2, 3, 4])
            for dx in range(length):
                row = y + dx // 2
                j = row * c.w + x + dx
                if mask[j]:
                    c.p[j] = tuple(max(0, min(255, v + amount)) for v in c.p[j][:3]) + (255,)

    api.update(coastal_sky=coastal_sky, paint_mountains=paint_mountains, celestial_discs=celestial_discs)
