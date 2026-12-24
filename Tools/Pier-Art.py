"""A timber pier with outboard pilings and a ramp resting on the sand."""
import random


def install(api):
    Canvas = api['Canvas']

    def pier():
        c = Canvas(224, 160)
        r = random.Random(291)

        def edges(y):
            t = (y - 8) / 123
            return round(63 - 46 * t), round(158 + 48 * t)

        c.poly([(63, 8), (158, 8), (207, 132), (197, 137), (26, 137), (17, 132)], '61583d')
        for y in range(9, 132):
            x1, x2 = edges(y)
            course = (y - 9) // 9
            offset = (y - 9) % 9
            face = ['ad9568', 'bea77a', 'b5a074', 'bda678'][course % 4]
            c.rect(x1 + 2, y, x2 - x1 - 4, 1, '766549' if offset == 8 else 'cfb887' if offset == 0 else face)
            if 1 < offset < 8:
                for _ in range(3):
                    x = r.randrange(x1 + 4, x2 - 9)
                    c.rect(x, y, r.randrange(3, 9), 1, r.choice(['a68d62', 'bba477', 'c7b183']))
            if offset == 4:
                for x in (x1 + 6, x2 - 8):
                    c.rect(x, y, 2, 2, '70634b')
                    c.dot(x, y, '908363')
        c.line(63, 8, 17, 131, '796449', 4)
        c.line(158, 8, 206, 131, '796449', 4)
        c.line(64, 9, 20, 131, 'd0b786', 2)
        c.line(157, 9, 203, 131, 'c0a576', 2)
        c.line(64, 9, 157, 9, 'e0c38f', 2)
        # The shore end is a low chamfer with a sand-coloured contact shadow.
        c.poly([(17, 131), (206, 131), (202, 135), (21, 135)], 'ad9468')
        c.line(19, 131, 204, 131, 'd2b989')
        c.line(24, 135, 199, 135, '887553')
        for x in range(26, 199):
            if r.random() < .61:
                c.dot(x, 136 + r.randrange(2), 'a99b72')
        c.save('pier')

        c = Canvas(224, 160)
        # These piles are behind the deck, beyond its outside edges and
        # entirely seaward of the first visible beach texels.
        for x, y in [(49, 15), (167, 16)]:
            c.ellipse(x - 5, 32, 19, 5, '759f93')
            c.line(x - 4, 34, x + 14, 34, '9dbca7')
            c.line(x - 1, 36, x + 12, 36, '89b09d')
            c.rect(x, y + 2, 8, 17, '655c46')
            c.rect(x + 1, y + 3, 3, 15, 'a79165')
            c.ellipse(x, y, 8, 4, 'c2ac7c')
            c.dot(x + 3, y + 1, 'e1c795')
            c.line(x - 1, y + 9, x + 8, y + 9, '728276')
            c.line(x - 1, y + 10, x + 8, y + 10, '4c6053')
        c.save('pier_front')

    api['pier'] = pier
