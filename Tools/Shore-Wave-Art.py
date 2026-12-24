"""Sixteen hand-coloured, seamless surf cels and the rowboat water contact."""
import math
import random


def install(api):
    Canvas = api['Canvas']

    def shore_surf(coast):
        width, height, first_row = 640, 126, 166
        atlas = Canvas(width * 4, height * 4)
        rng = random.Random(1557)
        # These seeded marks break the crest into irregular glints. Their
        # positions travel with the wave, varying in length with perspective.
        ripples = [(rng.randrange(width), rng.randrange(11, 105), rng.randrange(4, 29),
                    rng.random() * math.tau) for _ in range(620)]
        bends = [(.54 * math.sin(x / 62) + .23 * math.sin(x / 16)) for x in range(width)]
        for frame in range(16):
            phase = math.tau * frame / 16
            c = Canvas(width, height)
            for y in range(9, height):
                scale = min(1, y / 90)
                offset = 8 * math.log1p(y / 20) - phase
                for x in range(coast[y + first_row]):
                    amount = math.sin(offset + bends[x])
                    gap = .52 + .20 * math.sin(x / 11 + y / 9) + .16 * math.sin(x / 5.3 - y / 8)
                    if amount > .85 and gap > .44:
                        color = (192, 215, 191, round((amount - .82) * (143 + 214 * scale)))
                    elif amount < -.23:
                        color = (58, 112, 105, round((-amount - .2) * (22 + 24 * scale)))
                    else:
                        continue
                    c.dot(x, y, color)

            for start, row, length, drift in ripples:
                y = row + round(math.sin(phase + drift) * (1 + row / 33))
                x = start + round(5 * math.cos(phase + drift))
                strength = max(0, math.sin(8 * math.log1p(row / 20) - phase + bends[start]))
                if strength > .35:
                    w = min(coast[y + first_row] - x, length)
                    if w > 0:
                        c.rect(x, y, w, 1, (211, 226, 200, round(strength * 99)))

            # Shallow foam pushes up the beach and breaks apart as it recedes.
            # The sand sprite covers the farthest inland travel of each surge.
            sweep = math.sin(phase)
            for x in range(10, 427):
                y = round(99 + 4 * math.sin(x / 47) + 2 * math.sin(x / 21) + 8 * sweep)
                if x >= coast[y + first_row] - 2:
                    continue
                lace = math.sin(x / 10.1 + phase) + .65 * math.sin(x / 4.3 - phase)
                if lace > -.90:
                    a = round(101 + 47 * math.cos(phase) + 20 * lace)
                    c.dot(x, y - 1, (148, 192, 169, a // 2))
                    c.dot(x, y, (209, 228, 199, a))
                    if lace > .50:
                        c.dot(x, y + 1, (225, 232, 205, a - 16))
            for y in range(height):
                dst = (frame // 4 * height + y) * atlas.w + frame % 4 * width
                src = y * width
                atlas.p[dst:dst + width] = c.p[src:src + width]
        atlas.save('shore_wave_atlas')

    def boat_wake():
        c = Canvas(180, 27)
        c.ellipse(13, 8, 153, 13, (49, 103, 96, 86))
        for x1, x2, depth, colour in [
            (4, 56, 11, (186, 214, 189, 145)), (124, 174, 11, (203, 224, 197, 138)),
            (13, 72, 16, (136, 185, 168, 173)), (94, 168, 16, (187, 217, 193, 186)),
            (25, 114, 21, (181, 211, 188, 120)), (122, 153, 20, (149, 194, 174, 140)),
        ]:
            for x in range(x1, x2):
                t = x / 180
                y = depth + round(1.8 * math.sin(t * math.pi))
                c.dot(x, y, colour)
        c.save('rowboat_wake')

    api.update(shore_surf=shore_surf, boat_wake=boat_wake)
