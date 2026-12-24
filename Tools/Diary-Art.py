"""Build the point-sampled title diary atlas. Layout matches HotoUI.Journal.cs."""
from math import exp, hypot, sin
from pathlib import Path
from random import Random
import os
import sys

root = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(root / "Tools" / ".sprite-deps"))
from PIL import Image, ImageDraw, ImageFilter, ImageFont

art = Image.new("RGBA", (768, 544))
fonts = Path(os.environ.get("WINDIR", "C:/Windows")) / "Fonts"
face_size = (176, 251)
case_size = (192, 266)
hinge_column = 12


def rgba(red, green, blue, offset=0):
    return tuple(max(0, min(255, int(v + offset))) for v in (red, green, blue)) + (255,)


def stepped_mask(size, left=7, right=3):
    width, height = size
    image = Image.new("L", size)
    pixels = ImageDraw.Draw(image)
    for y in range(height):
        at_corner = min(y, height - 1 - y)
        l = max(0, left - at_corner * 2) if at_corner < left // 2 else max(0, left - at_corner - 1)
        r = max(0, right - at_corner)
        pixels.line((l, y, width - 1 - r, y), fill=255)
    return image


def cloth(size, color, seed):
    width, height = size
    image = Image.new("RGBA", size)
    rng = Random(seed)
    for y in range(height):
        for x in range(width):
            warp = (2 if (x + y) % 2 == 0 else -2) + (2 if (x - y * 3) % 7 < 2 else 0)
            light = 8 * (1 - y / height) - 4 * x / width + rng.choice((-2, -1, 0, 0, 0, 1, 3))
            light += 5 * exp(-((x - 12) / 10) ** 2) - 5 * exp(-((x - 5) / 2) ** 2)
            if y <= 1:
                light += 13
            if y >= height - 2 or x >= width - 2:
                light -= 19
            image.putpixel((x, y), rgba(*color, light + warp))
    image.putalpha(stepped_mask(size, left=6, right=3))
    return image


def bound_cloth():
    """Paint the board and the convex spine on the same cloth surface."""
    image = cloth(case_size, (68, 82, 52), 18)
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            fold = x - hinge_column
            roll = (-25 * exp(-((fold + 12) / 4.7) ** 2)
                    + 13 * exp(-((fold + 6) / 5.0) ** 2)
                    - 8 * exp(-((fold - 6) / 3.6) ** 2))
            if y >= face_size[1]:
                roll -= min(8, (y - face_size[1] + 1) * 1.4)
            elif y >= face_size[1] - 2:
                roll -= 11 * min(1, max(0, fold) / 9)
            r, g, b, alpha = pixels[x, y]
            pixels[x, y] = rgba(r, g, b, roll)[:3] + (alpha,)
    return image


def type_mask(text, font_name, size):
    font = ImageFont.truetype(str(fonts / font_name), size)
    left, top, right, bottom = font.getbbox(text)
    image = Image.new("L", (right - left, bottom - top))
    ImageDraw.Draw(image).text((-left, -top), text, font=font, fill=255)
    return image.crop(image.getbbox())


def stamp(surface, mask, center_x, y, color, seed):
    """Foil ink follows the cloth weave, including the stamped lower lip."""
    x = center_x - mask.width // 2
    surface.paste((42, 46, 29, 255), (x, y + 1, x + mask.width, y + 1 + mask.height), mask)
    rng = Random(seed)
    foil = Image.new("RGBA", mask.size)
    for row in range(foil.height):
        for col in range(foil.width):
            light = 7 - row * 10 / foil.height + rng.choice((-15, -7, 0, 0, 4, 7))
            foil.putpixel((col, row), rgba(*color, light))
    surface.paste(foil, (x, y), mask)


def cover(binding):
    image = binding.crop((hinge_column, 0, hinge_column + face_size[0], face_size[1]))
    # The rounded corner belongs to the outside of the wrap, not to the hinge.
    image.putalpha(stepped_mask(face_size, left=0))
    brush = ImageDraw.Draw(image)
    # The border is pressed into the cover cloth. The small corner marks are part of the stamping.
    brush.line([(18, 15), (16, 17), (16, 235), (18, 237), (160, 237), (162, 235),
                (162, 17), (160, 15), (18, 15)], fill=(48, 61, 39))
    brush.line([(20, 18), (159, 18), (159, 234), (20, 234), (20, 18)], fill=(133, 133, 75))
    for x, y, sx, sy in ((22, 20, 1, 1), (157, 20, -1, 1), (22, 232, 1, -1), (157, 232, -1, -1)):
        brush.line([(x, y + 9 * sy), (x, y + 3 * sy), (x + 3 * sx, y), (x + 9 * sx, y)],
                   fill=(154, 146, 86))
        brush.point((x + 4 * sx, y + 4 * sy), fill=(175, 159, 96))

    branch = (177, 155, 90)
    brush.line([(80, 49), (88, 46), (94, 41), (99, 39)], fill=branch)
    brush.polygon([(86, 47), (87, 43), (92, 39), (92, 44), (90, 47)], fill=branch)
    brush.polygon([(90, 46), (95, 46), (100, 44), (102, 40), (96, 41)], fill=branch)
    brush.line((85, 51, 95, 51), fill=(116, 117, 69))

    stamp(image, type_mask("HOTO", "georgiab.ttf", 40), 90, 64, (226, 203, 145), 21)
    stamp(image, type_mask("Home for Tomorrow", "georgia.ttf", 12), 90, 106, (233, 211, 153), 11)
    brush.line((59, 124, 85, 124), fill=(155, 143, 86))
    brush.line((95, 124, 121, 124), fill=(155, 143, 86))
    brush.polygon([(90, 122), (92, 124), (90, 126), (88, 124)], fill=(174, 153, 91))

    # The clasp covers this keeper when shut and uncovers it before the cover turns.
    brush.rounded_rectangle((107, 145, 118, 157), radius=2, fill=(62, 55, 31), outline=(41, 46, 29))
    brush.rectangle((108, 146, 116, 155), outline=(181, 146, 76))
    brush.line((109, 147, 115, 147), fill=(203, 175, 106))
    brush.rectangle((110, 149, 114, 153), fill=(43, 49, 33))
    return image


def lining():
    image = cloth(face_size, (62, 73, 46), 60)
    draw = ImageDraw.Draw(image)
    draw.line([(15, 12), (160, 12), (166, 16), (166, 237), (161, 240), (15, 240)], fill=(98, 104, 65))
    draw.line([(14, 14), (161, 14), (164, 17), (164, 236), (161, 238), (14, 238)], fill=(45, 57, 38))
    return image


def book_block(binding):
    image = binding.copy()
    draw = ImageDraw.Draw(image)
    draw.polygon([(12, 4), (184, 4), (189, 8), (189, 249), (12, 249), (12, 12)],
                 fill=(126, 101, 60))
    draw.polygon([(14, 5), (184, 5), (187, 9), (188, 249), (13, 249), (13, 11)],
                 fill=(221, 197, 146))
    rng = Random(195)
    for x, base in [(184, 8), (185, -7), (186, 2), (187, -14), (188, -21)]:
        for y in range(10, 250):
            draw.point((x, y), fill=rgba(204, 175, 120, base + rng.choice((-4, 0, 2, 3))))

    # Recess the rounded end of the paper inside the cloth that returns under it.
    paper_inset = (21, 18, 15, 13, 12, 12, 12, 13, 14, 16, 18, 21)
    paper_colors = (
        (169, 143, 96), (228, 204, 153), (194, 162, 109), (213, 188, 136),
        (172, 143, 93), (224, 197, 142), (186, 156, 106), (207, 176, 123),
        (135, 110, 69), (164, 134, 88), (119, 100, 65), (102, 87, 55)
    )
    for y, (start, color) in enumerate(zip(paper_inset, paper_colors), 250):
        end = 187 - max(0, y - 253)
        draw.line((start, y, end + 1, y), fill=(110, 93, 60))
        draw.line((start, y, end, y), fill=color)
        draw.point((start, y), fill=rgba(*color, -20))
        for _ in range(25):
            x = rng.randrange(start + 1, end - 2)
            draw.line((x, y, x + rng.randrange(1, 4), y), fill=rgba(*color, rng.choice((-11, 9))))

        # The crease and the soft highlight pick out opposite sides of the binding fold.
        draw.point((start - 1, y), fill=(49, 57, 36))
        highlight = 9 - abs(y - 256) * 1.4
        for x in range(start - 4, start - 1):
            r, g, b = image.getpixel((x, y))[:3]
            image.putpixel((x, y), rgba(r, g, b, highlight))
    draw.line((19, 262, 183, 262), fill=(102, 105, 64))
    draw.line((19, 264, 186, 264), fill=(37, 48, 34))
    return image


def paper(size, left=False):
    image = Image.new("RGBA", size)
    width, height = size
    rng = Random(97 if left else 87)
    ink = (243, 225, 184) if left else (249, 234, 198)
    for y in range(height):
        for x in range(width):
            crease = 48 * exp(-x / 2.9) + 12 * exp(-x / 12)
            outer = 7 * exp(-((width - x - 1) / 4) ** 2)
            dim = -crease - outer + 3 * sin(y / height * 3) - y * 6 / height
            grain = rng.choice((-5, -3, -2, 0, 0, 0, 0, 1, 2, 3))
            image.putpixel((x, y), rgba(*ink, dim + grain))
    draw = ImageDraw.Draw(image)
    if left:
        for y in (71, 93, 115, 137, 159, 181):
            draw.line((20, y, width - 20, y), fill=(224, 204, 157))
        # A small inked sprig on the lower outer corner leaves the facing page mostly empty.
        sprig = (170, 156, 107)
        draw.line([(155, 215), (147, 214), (141, 210), (136, 203), (132, 194)], fill=sprig)
        draw.polygon([(134, 198), (130, 196), (127, 189), (131, 191), (134, 195)], fill=(189, 174, 121))
        draw.polygon([(137, 204), (137, 199), (140, 195), (141, 199), (139, 204)], fill=(183, 169, 114))
        draw.polygon([(140, 209), (134, 209), (129, 204), (134, 204), (138, 207)], fill=(199, 182, 128))
        draw.polygon([(145, 212), (145, 207), (149, 202), (149, 206), (147, 211)], fill=(183, 169, 114))
        draw.polygon([(148, 214), (145, 218), (138, 219), (141, 216), (145, 214)], fill=(197, 179, 124))
    draw.line((4, height - 1, width - 4, height - 1), fill=(175, 148, 96))
    draw.line((8, height - 2, width - 5, height - 2), fill=(231, 203, 150))
    mask = stepped_mask(size, left=1, right=4)
    image.putalpha(mask)
    return image


def strap():
    image = Image.new("RGBA", (72, 20))
    mask = Image.new("L", image.size)
    ImageDraw.Draw(mask).polygon([(0, 7), (6, 4), (67, 4), (71, 7), (71, 15),
                                  (68, 17), (7, 17), (0, 14)], fill=255)
    leather = cloth(image.size, (79, 84, 51), 42)
    image.paste(leather, mask=mask)
    draw = ImageDraw.Draw(image)
    draw.line((5, 5, 69, 5), fill=(121, 111, 67))
    draw.line((4, 16, 68, 16), fill=(44, 50, 34))
    for x in range(13, 69, 4):
        draw.point((x, 7), fill=(156, 138, 81))
        draw.point((x + 1, 14), fill=(126, 110, 66))
    draw.polygon([(60, 2), (63, 2), (65, 4), (65, 16), (63, 18), (60, 18),
                  (59, 16), (59, 4)], fill=(90, 66, 35))
    draw.line([(60, 16), (60, 4), (62, 3), (63, 4)], fill=(232, 201, 126), width=1)
    draw.line((62, 4, 62, 15), fill=(193, 151, 73))
    draw.line((63, 6, 63, 16), fill=(141, 102, 49))
    draw.point((60, 16), fill=(210, 169, 93))
    return image


def clover_clasp():
    image = Image.new("RGBA", (36, 38))
    draw = ImageDraw.Draw(image)
    # Eyelet and a flattened rivet link the clover to the moving cloth strap.
    draw.line([(25, 16), (28, 10), (28, 6), (31, 4), (34, 5), (35, 8), (32, 13),
               (28, 17)], fill=(93, 68, 38), width=3)
    draw.line([(26, 15), (29, 9), (29, 6), (32, 4), (34, 6), (34, 8), (31, 12)],
              fill=(216, 179, 99))
    outline = [(17, 12), (14, 7), (11, 5), (8, 5), (5, 7), (3, 11), (4, 15),
               (7, 18), (12, 20), (7, 22), (4, 25), (4, 29), (6, 32), (9, 34),
               (13, 33), (16, 30), (18, 26), (20, 30), (23, 33), (27, 33),
               (30, 31), (32, 27), (31, 24), (28, 21), (24, 19), (29, 17),
               (31, 14), (31, 10), (29, 7), (26, 5), (22, 5), (19, 8)]
    draw.polygon([(x, y + 2) for x, y in outline], fill=(56, 49, 33))
    mask = Image.new("L", image.size)
    ImageDraw.Draw(mask).polygon(outline, fill=255)
    rim = mask.filter(ImageFilter.MinFilter(3))
    enamel = rim.filter(ImageFilter.MinFilter(3))
    image.paste((96, 69, 38), mask=mask)
    image.paste((208, 171, 92), mask=rim)
    rng = Random(118)
    for y in range(image.height):
        for x in range(image.width):
            if enamel.getpixel((x, y)):
                light = 49 - x * 0.76 - y * .84 + rng.choice((-11, -6, 0, 0, 0, 4, 7))
                image.putpixel((x, y), rgba(181, 143, 72, light))
    draw.line([(5, 13), (5, 10), (8, 7), (11, 7), (13, 8)], fill=(248, 226, 157))
    draw.line([(20, 10), (23, 7), (26, 7), (27, 8)], fill=(237, 212, 139))
    draw.line([(8, 23), (12, 21)], fill=(238, 212, 135))
    draw.line([(23, 31), (26, 31), (29, 28)], fill=(126, 98, 51))
    draw.line([(18, 14), (17, 17), (14, 18)], fill=(219, 181, 101))
    draw.line([(20, 24), (22, 26), (25, 27)], fill=(149, 114, 58))
    draw.ellipse((15, 17, 20, 22), fill=(99, 72, 39))
    draw.rectangle((17, 20, 18, 24), fill=(81, 64, 41))
    draw.line((17, 25, 20, 25), fill=(204, 166, 89))
    return image


def flat_stamp(text, name, size, frame, color):
    mask = type_mask(text, name, size)
    image = Image.new("RGBA", frame)
    origin = ((frame[0] - mask.width) // 2, (frame[1] - mask.height) // 2)
    image.paste(color, (*origin, origin[0] + mask.width, origin[1] + mask.height), mask)
    return image


def forest():
    width, height = 128, 192
    image = Image.new("RGBA", (width, height))
    rng = Random(198)
    for y in range(height):
        for x in range(width):
            radius = hypot((x / (width - 1) - .49) * 1.10, (y / (height - 1) - .43))
            light = max(0, 1 - radius * 1.54) ** 1.33
            noise = rng.choice((-2, -1, 0, 0, 0, 1, 2))
            image.putpixel((x, y), (int(19 + 23 * light) + noise, int(35 + 24 * light) + noise,
                                    int(28 + 12 * light) + noise, 255))
    return image


def ground_shadow():
    size = 72
    image = Image.new("L", (size, size))
    ImageDraw.Draw(image).rounded_rectangle((12, 12, 59, 59), radius=12, fill=189)
    image = image.filter(ImageFilter.GaussianBlur(5))
    tinted = Image.new("RGBA", image.size, (8, 14, 9))
    tinted.putalpha(image)
    return tinted


def paper_shadow():
    image = Image.new("RGBA", (72, 4))
    draw = ImageDraw.Draw(image)
    for x in range(image.width):
        alpha = int(157 * (1 - x / (image.width - 1)) ** 2.1)
        draw.line((x, 0, x, 3), fill=(48, 45, 24, alpha))
    return image


binding = bound_cloth()
for origin, layer in [
    ((0, 0), cover(binding)),
    ((178, 0), lining()),
    ((356, 0), book_block(binding)),
    ((550, 0), paper((176, 249))),
    ((0, 270), paper((172, 249), left=True)),
    ((202, 270), strap()),
    ((202, 292), clover_clasp()),
    ((242, 294), flat_stamp("Open Journal", "georgiab.ttf", 11, (84, 14), (255, 231, 170, 255))),
    ((202, 337), flat_stamp("HOTO", "georgiab.ttf", 22, (74, 17), (58, 64, 39, 255))),
    ((328, 270), forest()),
    ((460, 270), ground_shadow()),
    ((460, 346), paper_shadow()),
]:
    art.paste(layer, origin)

art.save(root / "Assets" / "Hoto" / "Art" / "Resources" / "Coastal" / "title_diary.png")
