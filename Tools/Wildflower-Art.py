"""Small ground plants with distinct leaf shapes and flower heads."""
import random


def install(api):
    Canvas = api['Canvas']

    def fern():
        for key, seed, stems, flowers in [
            ('fern', 32, [(10, 24), (17, 14), (31, 7), (44, 13), (54, 20), (26, 17), (40, 20)], None),
            ('wild_daisies', 45, [(14, 17), (23, 23), (28, 9), (35, 16), (43, 11), (49, 24)], 'daisy'),
            ('coastal_heather', 51, [(12, 22), (21, 15), (29, 11), (36, 17), (42, 13), (53, 22)], 'heather'),
        ]:
            c = Canvas(64, 40)
            r = random.Random(seed)
            c.ellipse(12, 33, 41, 6, (51, 69, 41, 86))
            c.ellipse(21, 35, 23, 3, (51, 66, 39, 103))
            for i, (tip_x, tip_y) in enumerate(stems):
                root = 31 + r.randrange(-5, 6)
                bend_x = (root + tip_x) / 2 + r.randrange(-3, 4)
                bend_y = (tip_y + 36) / 2 + 1
                c.line(root, 36, bend_x, bend_y, '4f6b43')
                c.line(bend_x, bend_y, tip_x, tip_y, '6e854e')
                if flowers == 'heather':
                    tip_y += 4
                for j in range(3 if flowers else 5):
                    t = (j + 1) / (5 if flowers else 7)
                    x = root * (1 - t) ** 2 + 2 * bend_x * t * (1 - t) + tip_x * t ** 2
                    y = 36 * (1 - t) ** 2 + 2 * bend_y * t * (1 - t) + tip_y * t ** 2
                    dx = -1 if (j + i) % 2 else 1
                    width = r.randrange(4, 8) if not flowers else r.randrange(3, 7)
                    end_x, end_y = x + width * dx, y - r.randrange(2, 5)
                    c.poly([(x, y + 1), (x + dx * 2, y - 3), (end_x, end_y),
                            (end_x - dx, end_y + 2), (x + dx * 2, y + 1)], '4d6942')
                    c.line(x + dx, y - 1, end_x - dx, end_y, r.choice(['789354', '839b5c', '8c9f62']))
                    c.dot(end_x, end_y, 'a3ad71')
                if flowers == 'daisy':
                    c.ellipse(tip_x - 3, tip_y - 3, 7, 6, 'b6b883')
                    for dx, dy in [(-2, -1), (0, -2), (2, -1), (2, 1), (0, 2), (-2, 1)]:
                        c.dot(tip_x + dx, tip_y + dy, 'eee2b5')
                    c.dot(tip_x, tip_y, 'd2a65e')
                    c.dot(tip_x + 1, tip_y, 'aa884d')
                elif flowers == 'heather':
                    for j in range(3):
                        x = tip_x + (j % 2) * 2 - 1
                        y = tip_y - j * 2
                        c.ellipse(x - 2, y - 2, 5 - j, 4, '9a7183')
                        c.line(x - 1, y - 1, x + 1 - j, y - 1, 'd7a8ac')
            for x, y in [(12, 32), (17, 34), (43, 31), (47, 32), (54, 34)]:
                c.line(x, 36, x - 2, y, '6f8b50')
                c.dot(x - 2, y, 'adc082')
            c.save(key)

    api['fern'] = fern
