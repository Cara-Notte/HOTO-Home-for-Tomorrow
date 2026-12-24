"""Textured coastal market with supported displays and contained merchandise."""
import math
import random


def create(api):
    Canvas = api['Canvas']

    def wood(c, x, y, w, h, vertical=False, seed=1, ramp=('987047', 'c09a66', '77583a')):
        r = random.Random(seed)
        c.rect(x, y, w, h, ramp[0])
        c.rect(x, y, 1 if vertical else w, h if vertical else 1, ramp[1])
        c.rect(x+w-1 if vertical else x, y if vertical else y+h-1, 1 if vertical else w, h if vertical else 1, ramp[2])
        for _ in range(max(2, w*h//30)):
            xx = r.randrange(x+1, max(x+2, x+w-1))
            yy = r.randrange(y+1, max(y+2, y+h-1))
            length = r.randrange(2, 10)
            if vertical:
                c.line(xx, yy, xx, min(y+h-2, yy+length), r.choice(ramp[1:]))
            else:
                c.line(xx, yy, min(x+w-2, xx+length), yy, r.choice(ramp[1:]))
        if w >= 13 and h >= 13:
            xx, yy = x+w//2, y+h//2
            c.ellipse(xx-2, yy-1, 3 if vertical else 5, 6 if vertical else 3, ramp[2])
            c.dot(xx, yy, ramp[1])

    def woven(c, x, y, w, h):
        c.poly([(x, y), (x+w, y), (x+w-3, y+h), (x+3, y+h)], '735334')
        for yy in range(y+2, y+h-1):
            inset = 1+round((yy-y)/max(1, h)*2)
            c.rect(x+inset, yy, w-2*inset, 1, 'ac834e' if yy%4 < 2 else '8b653c')
            for xx in range(x+3+(3 if yy//4%2 else 0), x+w-3, 6):
                if (yy-y)%4 < 3:
                    c.dot(xx, yy, 'd2ad70')
        c.line(x+4, y+h-2, x+w-4, y+h-2, '604d33', 2)

    def fruit(c, x, y, kind):
        ramp = [('a84e39', 'd17a50', 'ecab70'), ('748646', 'a6b76b', 'd1cf8a'), ('b18136', 'd4ad51', 'ebce80')][kind%3]
        c.ellipse(x, y, 8, 9, ramp[0])
        c.ellipse(x+1, y, 6, 7, ramp[1])
        c.rect(x+2, y+1, 2, 2, ramp[2])
        c.line(x+4, y, x+5, y-2, '52643b')
        c.line(x+5, y-1, x+7, y, '78924b')

    def produce(c, x, top, w, h, seed):
        # Contents are drawn before the front rim, so they sit inside the basket.
        c.ellipse(x, top-3, w, 8, '594c32')
        c.ellipse(x+2, top-2, w-4, 5, '7e6f3e')
        for j in range((w-7)//8):
            fruit(c, x+4+j*8, top-8-(j%2)*2, seed+j)
        woven(c, x, top+2, w, h-2)
        c.ellipse(x-1, top-1, w+2, 5, 'd1ad72')
        c.ellipse(x+2, top, w-4, 2, '9a7548')
        c.line(x+1, top+3, x+w-1, top+3, 'e1bf88')

    def shelf(c, x, top, seed):
        for xx in [x+3, x+39]:
            wood(c, xx, top-16, 4, 22, True, seed+xx, ('776044', 'a38a60', '584d35'))
        wood(c, x, top, 47, 6, seed=seed)
        for xx in [x+4, x+37]:
            wood(c, xx, top+6, 6, 5, True, seed+xx)
            c.dot(xx+2, top+2, '514c35')
        c.rect(x+4, top-1, 39, 1, '4e4c32')
        produce(c, x+4, top-18, 38, 18, seed)

    def canopy():
        c = Canvas(256, 248)
        # Posts start below the cloth; there are no exposed spars or hanging cords.
        for xx in [27, 220]:
            wood(c, xx, 119, 8, 121, True, 57+xx)
        r = random.Random(971)
        for i in range(12):
            left, right = 32+i*16, 32+(i+1)*16
            lower_left, lower_right = 9+i*19.75, 9+(i+1)*19.75
            layer = Canvas(256, 248)
            layer.poly([(left, 56), (right, 56), (lower_right, 112), (lower_left, 112)], 'ffffff')
            ramp = ('a86c4a', 'c58a5d', '845337', 'b57a50') if i%2 else ('dcc395', 'f0dcb2', 'b29a73', 'e5cda2')
            for yy in range(56, 113):
                t = (yy-56)/56
                a, b = left*(1-t)+lower_left*t, right*(1-t)+lower_right*t
                for xx in range(max(0, math.floor(a)), min(256, math.ceil(b))):
                    if not layer.p[yy*256+xx][3]:
                        continue
                    u = (xx-a)/max(1, b-a)
                    col = ramp[1] if .10 < u < .23 else ramp[2] if u > .87 else ramp[0]
                    if (xx+yy*2)%11 == 0 and yy%3 == 0:
                        col = ramp[3]
                    if yy%17 == 0 and .28 < u < .72 and r.random() < .35:
                        col = ramp[1]
                    layer.dot(xx, yy, col)
            c.blit(layer, 0, 0, 256, 248)
            x = lower_left
            c.rect(x, 111, 20, 5, ramp[2])
            c.ellipse(x, 112, 20, 11, ramp[0])
            c.line(x+3, 117, x+16, 117, ramp[1])
            for xx in range(round(x)+3, round(x)+17, 4):
                c.dot(xx, 120, ramp[2])
        c.rect(31, 54, 194, 3, 'b48d60')
        c.rect(33, 54, 190, 1, 'dec18f')
        # The sign is nailed against the front valance rather than suspended.
        c.rect(83, 104, 93, 19, '514a34')
        wood(c, 85, 106, 89, 15, seed=815, ramp=('ac8756', 'd1b07a', '785d3e'))
        c.rect(89, 109, 81, 9, 'e5d2a8')
        for xx in [87, 172]:
            for yy in [108, 119]:
                c.dot(xx, yy, '4c5140')
                c.dot(xx+1, yy, 'b8b794')
        return c

    def market():
        foreground = canopy()
        c = Canvas(256, 248)
        for yy in range(119, 238):
            for xx in range(35, 222):
                fold = (xx-35)%21
                col = '516c50' if fold < 3 else '7b8b5d' if 4 <= fold <= 6 else '637c53'
                if yy%5 == 0 and xx%4 == 0:
                    col = '6c8257'
                c.dot(xx, yy, col)
        c.blit(foreground, 0, 0, 256, 248)
        shelf(c, 35, 176, 41)
        shelf(c, 174, 176, 82)
        c.save('town_market_back')
        top = Canvas(256, 248)
        top.p[:134*256] = foreground.p[:134*256]
        top.save('town_market_roof')
        c = Canvas(256, 84)
        c.ellipse(6, 77, 34, 4, (52, 63, 43, 95))
        c.ellipse(214, 80, 37, 4, (52, 63, 43, 95))
        # Continuous vertical boards, with no inset cabinet frames or mid-rail.
        for i, xx in enumerate(range(31, 224, 12)):
            ramp = [('a17b50', 'c29e6a', '7b5e3e'), ('ae8656', 'd0ad75', '876440'), ('987348', 'bfa06a', '70563a')][i%3]
            wood(c, xx, 37, min(12, 224-xx), 42, True, 127+i, ramp)
            for yy in [41, 74]:
                c.dot(xx+5, yy, '5a5139')
                c.dot(xx+6, yy, 'b4ac83')
        # A visible top plane leaves a safe margin in front of each produce tray.
        c.poly([(36, 26), (219, 26), (230, 34), (26, 34)], 'd5b37c')
        for yy in [28, 31, 33]:
            c.line(36-(yy-26), yy, 219+(yy-26), yy, 'b18c59')
        wood(c, 26, 34, 205, 4, seed=118, ramp=('bc955f', 'e0bc83', '82633e'))
        c.rect(31, 78, 193, 2, '6d593c')
        produce(c, 43, 16, 40, 14, 0)
        produce(c, 174, 16, 40, 14, 1)
        # Loaves in a ground-supported hamper. The front wicker and rim overlap
        # the lower loaves; no merchandise is drawn over the basket front.
        c.ellipse(2, 43, 43, 11, '614d33')
        c.ellipse(5, 45, 37, 7, '917449')
        for j, xx in enumerate([8, 19, 29]):
            yy = 42+j%2*2
            c.ellipse(xx, yy, 10, 16, 'b28246')
            c.ellipse(xx+1, yy, 8, 13, 'ddba7b')
            for d in [3, 7]:
                c.line(xx+2, yy+d, xx+6, yy+d+2, 'f1d39b')
        woven(c, 2, 54, 43, 25)
        c.line(3, 53, 43, 53, 'dbb981', 3)
        c.line(3, 55, 43, 55, '85633c')
        c.line(4, 49, 4, 55, 'd4b17a', 2)
        c.line(43, 49, 43, 55, 'd4b17a', 2)
        # Horizontal fish in a recessed ice box; the rim masks their lower edges.
        c.poly([(218, 43), (247, 43), (254, 55), (211, 55)], '95764d')
        c.poly([(220, 45), (245, 45), (250, 53), (215, 53)], '4d7265')
        for xx, yy in [(219, 47), (237, 46), (225, 51), (245, 51)]:
            c.poly([(xx, yy), (xx+3, yy-1), (xx+5, yy+2), (xx+1, yy+3)], 'bed1c0')
        for xx, yy in [(220, 46), (231, 49)]:
            c.ellipse(xx, yy, 14, 5, '6d958b')
            c.line(xx+3, yy+1, xx+11, yy+1, 'd0dbcb', 2)
            c.poly([(xx+1, yy+2), (xx-3, yy), (xx-3, yy+5)], '779d91')
            c.dot(xx+11, yy+1, '3c5147')
        for i, yy in enumerate(range(56, 78, 7)):
            wood(c, 211, yy, 43, 7, seed=330+i, ramp=('91805a', 'c1b17d', '665d41'))
        wood(c, 210, 53, 45, 4, seed=349, ramp=('c1a673', 'ead09b', '796440'))
        c.line(216, 44, 212, 53, 'd0b885', 2)
        c.line(247, 44, 253, 53, 'd0b885', 2)
        c.save('town_market_front')
        hours()

    def hours():
        c = Canvas(72, 100)
        for x, dx in [(12, -5), (59, 5)]:
            c.line(x, 28, x+dx, 97, '5b4b32', 5)
            c.line(x-1, 28, x+dx-1, 96, 'aa8554', 2)
        wood(c, 7, 18, 58, 66, True, 410, ('795b3b', 'ad8855', '51462f'))
        c.rect(11, 22, 50, 58, '344f40')
        for yy in range(24, 79, 3):
            for xx in range(13+(yy%4), 60, 9):
                c.dot(xx, yy, '3b5845')
        produce(c, 23, 43, 27, 12, 0)
        for xx in [10, 62]:
            for yy in [21, 81]:
                c.dot(xx, yy, 'd1bd8c')
                c.dot(xx+1, yy+1, '464a35')
        for i in range(8):
            x = 3+i*8
            ramp = ('aa7950', 'dfc797') if i%2 else ('e0c79a', 'f0dfb9')
            c.rect(x, 11, 8, 10, ramp[0])
            c.rect(x+1, 12, 2, 8, ramp[1])
            c.ellipse(x, 18, 8, 5, ramp[0])
        c.line(3, 11, 67, 11, 'd2b789')
        c.save('market_hours')

    return market
