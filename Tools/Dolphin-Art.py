"""Draw the breaching dolphin and the two sprays on HOTO's 48 px/unit grid.

Run with Python 3. The matching registration and frame timing are in HotoDolphins.cs.
"""
import math
from pathlib import Path
import runpy


Canvas = runpy.run_path(str(Path(__file__).with_name('Generate-Coastal-Art.py')))['Canvas']

BODY_WIDTH, BODY_HEIGHT, BODY_COLUMNS, BODY_FRAMES = 92, 112, 8, 44
BODY_WATERLINE, BODY_DEPTH, BODY_RISE, BODY_TRAVEL = 36, 32, 43, 190
SPRAY_WIDTH, SPRAY_HEIGHT, SPRAY_COLUMNS, SPRAY_FRAMES = 112, 58, 8, 20
SPRAY_WATERLINE = 12


def dolphin(tail_pitch):
    art = Canvas(78, 44)
    outline, shadow, mid = '385563', '4e7180', '668b96'
    bright, pale, belly = '80a3a6', 'a7bfc0', 'c0d2c8'

    # The far flipper and the fork of the near fluke read behind the body.
    art.poly([(50, 24), (54, 27), (53, 30), (47, 34), (43, 34), (45, 30)], outline)
    art.poly([(51, 25), (53, 27), (50, 30), (45, 33), (47, 29)], shadow)
    art.poly([(15, 23), (9, 21 + tail_pitch), (5, 16 + tail_pitch), (7, 15 + tail_pitch),
              (12, 17 + tail_pitch), (18, 21), (21, 24)], outline)
    art.poly([(9, 19 + tail_pitch), (7, 16 + tail_pitch), (12, 18 + tail_pitch), (17, 22)], mid)

    # Crescent dorsal fin, forward melon, long jaw and narrowing tail stock.
    art.poly([(31, 18), (34, 14), (35, 10), (33, 6), (35, 6), (39, 8), (43, 12),
              (45, 15), (49, 14), (56, 13), (62, 14), (66, 16), (68, 19), (70, 21),
              (75, 21), (76, 23), (73, 25), (66, 25), (62, 24), (57, 28), (51, 31),
              (43, 31), (35, 29), (29, 27), (23, 26), (17, 26 + tail_pitch * .4),
              (13, 30 + tail_pitch), (9, 33 + tail_pitch), (5, 33 + tail_pitch),
              (7, 30 + tail_pitch), (10, 26 + tail_pitch), (8, 24 + tail_pitch),
              (3, 23 + tail_pitch), (3, 21 + tail_pitch), (10, 21 + tail_pitch),
              (16, 22 + tail_pitch * .4), (23, 21), (28, 20)], outline)
    art.poly([(33, 17), (36, 13), (36, 10), (35, 8), (39, 10), (42, 13),
              (44, 16), (49, 15), (56, 14), (62, 15), (65, 17), (67, 20), (69, 22),
              (74, 22), (73, 24), (66, 24), (62, 23), (56, 27), (50, 30),
              (43, 30), (35, 28), (29, 26), (23, 25), (17, 25 + tail_pitch * .4),
              (12, 29 + tail_pitch), (8, 31 + tail_pitch), (10, 27 + tail_pitch),
              (12, 25 + tail_pitch), (9, 23 + tail_pitch), (5, 22 + tail_pitch),
              (11, 22 + tail_pitch), (16, 23 + tail_pitch * .4), (23, 22), (29, 20)], mid)
    art.poly([(35, 15), (36, 10), (35, 8), (39, 10), (43, 15), (40, 16), (37, 18)], shadow)
    art.line(37, 10, 40, 13, bright)
    art.poly([(17, 24), (27, 23), (35, 20), (46, 17), (54, 15), (61, 16),
              (65, 18), (64, 19), (57, 17), (48, 18), (41, 21), (30, 23), (25, 25)], bright)
    art.poly([(22, 24), (33, 23), (42, 22), (47, 21), (54, 20), (60, 21), (65, 23),
              (72, 23), (70, 24), (65, 24), (62, 23), (56, 27), (50, 30),
              (43, 30), (35, 28), (29, 26)], pale)
    art.poly([(33, 26), (43, 25), (51, 24), (57, 24), (63, 23), (56, 27),
              (50, 29), (43, 29), (38, 28)], belly)
    art.poly([(45, 24), (51, 25), (50, 29), (46, 33), (39, 37), (38, 36),
              (42, 30), (42, 26)], outline)
    art.poly([(45, 25), (49, 26), (48, 29), (45, 32), (40, 35), (43, 30), (44, 27)], shadow)
    art.line(46, 26, 44, 30, bright)

    art.line(52, 16, 55, 16, pale)
    art.line(55, 16, 59, 16, pale)
    art.line(63, 18, 66, 19, pale)
    art.line(56, 23, 62, 22, (120, 156, 160, 255))
    art.line(63, 22, 66, 23, outline)
    art.line(65, 23, 72, 23, outline)
    art.rect(61, 19, 2, 2, '263f4c')
    art.dot(61, 19, 'dae4d2')
    art.line(53, 14, 55, 14, '517884')
    art.line(23, 22, 28, 21, bright)
    art.dot(32, 24, '97b4b3')
    art.dot(35, 23, '97b4b3')
    return art


def breach_frame(frame):
    t = frame / (BODY_FRAMES - 1)
    lift = -BODY_DEPTH + (BODY_DEPTH + BODY_RISE) * 4 * t * (1 - t)
    angle = math.atan(4 * (BODY_DEPTH + BODY_RISE) * (1 - 2 * t) / BODY_TRAVEL)
    cos, sin = math.cos(angle), math.sin(angle)
    body = dolphin(round(3 * math.sin(2 * math.pi * t - .3)))
    cel = Canvas(BODY_WIDTH, BODY_HEIGHT)
    water = BODY_HEIGHT - BODY_WATERLINE
    for y in range(water):
        for x in range(BODY_WIDTH):
            dx, dy = x + .5 - BODY_WIDTH / 2, y + .5 - (water - lift)
            sx = math.floor(body.w / 2 + dx * cos - dy * sin)
            sy = math.floor(body.h / 2 + dx * sin + dy * cos)
            if 0 <= sx < body.w and 0 <= sy < body.h:
                cel.p[y * BODY_WIDTH + x] = body.p[sy * body.w + sx]
    return cel


# Each droplet follows its own ballistic path, with larger drops at the base.
DROPS = [(-31, 20, .02, 3), (-23, 28, .05, 2), (-18, 36, .03, 2), (-12, 23, .02, 3),
         (-6, 40, .06, 2), (1, 33, .01, 3), (6, 24, .09, 2), (10, 37, .04, 2),
         (15, 29, .06, 3), (21, 24, .03, 2), (28, 18, .07, 2), (34, 14, .12, 2)]


def spray_frame(t, impact):
    cel = Canvas(SPRAY_WIDTH, SPRAY_HEIGHT)
    centre, water = SPRAY_WIDTH / 2, SPRAY_HEIGHT - SPRAY_WATERLINE
    strength = 1 if impact else .76
    fade = (1 - t) ** .78
    foam = (232, 243, 223, round(245 * fade))
    foam_shade = (164, 201, 190, round(210 * fade))
    water_shade = (102, 158, 149, round(164 * fade))

    # An expanding broken ellipse keeps a residual wake after the water falls.
    for offset, opacity in ((0, 1), (.24, .55)):
        ring = t - offset
        if ring <= 0:
            continue
        spread = (7 + 42 * ring ** .64) * strength
        height = (1.3 + 5.8 * ring) * strength
        for start, end in ((.1, 1.25), (1.48, 2.36), (2.6, 3.12), (3.38, 4.53), (4.7, 5.12), (5.4, 6.05)):
            count = math.ceil(spread * (end - start))
            for i in range(count):
                angle = start + (end - start) * i / count
                ink = foam if math.sin(angle) > .1 else foam_shade
                cel.dot(round(centre + spread * math.cos(angle)), round(water + height * math.sin(angle)),
                        (*ink[:3], round(ink[3] * opacity)))

    sheet = math.sin(math.pi * min(t / .64, 1))
    if sheet > .04:
        height = (3 + 24 * sheet) * strength
        spread = (6 + 14 * t) * strength
        x, y = centre, water + 1
        cel.poly([(x - spread * 1.3, y), (x - spread, y - height * .34), (x - spread * 1.05, y - height * .60),
                  (x - spread * .53, y - height * .49), (x - spread * .32, y - height * .80),
                  (x + spread * .18, y - height * .56), (x + spread * .66, y - height),
                  (x + spread * .78, y - height * .63), (x + spread, y - height * .69),
                  (x + spread * 1.20, y - height * .32), (x + spread * 1.63, y)], water_shade)
        cel.poly([(x - spread * 1.15, y), (x - spread * .71, y - height * .31), (x - spread * .82, y - height * .50),
                  (x - spread * .40, y - height * .30), (x - spread * .27, y - height * .61),
                  (x + spread * .23, y - height * .40), (x + spread * .60, y - height * .77),
                  (x + spread * .71, y - height * .49), (x + spread, y - height * .58),
                  (x + spread * 1.02, y - height * .28), (x + spread * 1.48, y)], foam_shade)
        cel.line(x - spread * .92, y - 1, x - spread * .48, y - 3, foam)
        cel.line(x + spread * .21, y - 2, x + spread * .7, y - height * .47, foam)
        cel.line(x + spread * .76, y - 1, x + spread * 1.25, y, foam)

    for index, (horizontal, height, delay, size) in enumerate(DROPS):
        flight = (t - delay) / (.60 + .035 * (index % 5))
        if 0 < flight < 1:
            x = centre + horizontal * strength * (.15 + flight)
            y = water - 4 * flight * (1 - flight) * height * strength
            cel.ellipse(x - size / 2, y, size, size, foam_shade)
            cel.dot(round(x), round(y), foam)
    return cel


def build_atlas(width, height, columns, frames, draw, key):
    atlas = Canvas(width * columns, height * math.ceil(frames / columns))
    for frame in range(frames):
        atlas.blit(draw(frame), frame % columns * width, frame // columns * height, width, height)
    atlas.save(key)


if __name__ == '__main__':
    build_atlas(BODY_WIDTH, BODY_HEIGHT, BODY_COLUMNS, BODY_FRAMES, breach_frame, 'dolphin_breach_atlas')
    build_atlas(SPRAY_WIDTH, SPRAY_HEIGHT, SPRAY_COLUMNS, SPRAY_FRAMES * 2,
                lambda frame: spray_frame((frame % SPRAY_FRAMES + 1) / (SPRAY_FRAMES + 1), frame >= SPRAY_FRAMES),
                'dolphin_spray_atlas')
