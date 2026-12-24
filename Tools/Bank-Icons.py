"""Village bank pixel art. Run Generate-Coastal-Art.py --bank-icons-only."""

INK = '402e33'
LIGHT = 'fff8cf'


def glint(c, x, y, r=2, color=LIGHT):
    c.line(x-r, y, x+r, y, color)
    c.line(x, y-r, x, y+r, color)
    if r >= 3:
        c.rect(x-1, y-1, 3, 3, color)


def savings(c):
    # Earthenware pig with a coin dropping into the slot.
    c.ellipse(5, 34, 31, 4, (62, 32, 27, 105))
    for x in (9, 24):
        c.rect(x, 28, 7, 9, INK)
        c.rect(x+1, 28, 5, 7, 'd15e62')
        c.rect(x+2, 30, 2, 5, 'ffa387')
    for color, width in [(INK, 3), ('ff9985', 1)]:
        tail = [(8,24),(4,22),(3,19),(5,18),(6,20),(4,22),(2,22),(1,20)]
        for a, b in zip(tail, tail[1:]):
            c.line(*a, *b, color, width)
    for x, y, w, h, color in [(5,11,30,23,INK),(7,12,26,20,'ba4d54'),
                              (7,12,26,18,'f78378'),(8,13,23,14,'ffab94')]:
        c.ellipse(x,y,w,h,color)
    c.poly([(22,16),(24,10),(31,8),(30,17)], INK)
    c.poly([(23,16),(25,11),(29,10),(28,16)], 'ffb69b')
    c.poly([(25,15),(28,11),(27,16)], 'd85b62')
    c.rect(12,14,10,2,INK)
    c.rect(13,16,8,1,'ffe8b5')
    c.ellipse(26,18,3,4,INK)
    c.dot(27,18,LIGHT)
    c.ellipse(23,22,5,3,'fb726a')
    c.ellipse(29,20,9,9,INK)
    c.ellipse(30,21,7,6,'fa877a')
    c.rect(31,22,5,1,'ffd6a1')
    for x in (32,35):
        c.rect(x,23,1,2,'803843')
    c.line(10,19,12,17,'ffedc5',2)
    c.rect(9,21,2,2,'ffdbb9')
    for offset, color in enumerate([INK,'c07126','ffdc54','e69a28','ffd04c']):
        size = 14-2*offset
        c.ellipse(10+offset,offset,size,size,color)
    c.rect(16,4,2,6,LIGHT)
    glint(c,13,4)
    glint(c,34,7,3)
    glint(c,5,11,2,'ffde67')


def rim(c, x, y, w, h, r, color):
    for j in range(h):
        d = max(0, r - min(j, h-1-j))
        cut = (0, 1, 1, 2, 3, 4, 6)[d]
        c.rect(x+cut, y+j, w-2*cut, 1, color)


# Outer bevel, metallic edge, sky, far coast, near coast, sea and reflections.
PALETTES = {
    'blue':  ('1b2641','8be7fb','4096ce','92e6e8','2873ac','1b548d','112f64','6adce9'),
    'gold':  ('603422','fff49a','efa72e','ffda5a','e3841f','a65520','68321f','ffc349'),
    'black': ('15121e','e9bb6c','242639','414465','545174','2a2b48','121426','bd965d'),
}


def card(c, tier):
    edge, foil, sky, haze, far, near, sea, light = PALETTES[tier]
    rim(c,0,1,96,59,6,edge)
    rim(c,0,0,96,58,6,edge)
    rim(c,2,2,92,54,5,foil)
    rim(c,3,3,90,52,4,sky)
    # A tiny scene across the card face, changing with the tier.
    c.rect(3,20,90,16,haze)
    c.rect(3,16,90,2,haze)
    if tier == 'black':
        c.ellipse(57,6,19,19,foil)
        c.ellipse(62,4,17,17,sky)
        for x,y in [(45,11),(50,15),(76,10),(85,14),(34,7),(8,14),(81,6),(54,6)]:
            c.dot(x,y,LIGHT)
        glint(c,79,12)
        glint(c,51,9)
    else:
        c.ellipse(59,7,22,22, 'ffef8a' if tier == 'blue' else 'fff7bd')
        for x, y in [(35,12),(44,9),(81,15)]:
            c.line(x,y,x+3,y+2,edge)
            c.line(x+3,y+2,x+6,y-1,edge)
        c.rect(52,19,15,1,LIGHT)
        c.rect(73,16,14,1,LIGHT)
    c.poly([(3,17),(30,25),(41,19),(48,23),(58,17),(74,30),(93,12),(93,38),(3,38)],far)
    c.poly([(3,19),(27,26),(36,23),(48,31),(58,26),(71,32),(86,21),(93,20),(93,40),(3,40)],near)
    if tier == 'gold':
        c.poly([(29,36),(53,10),(78,36)],near)
        c.poly([(53,10),(78,36),(59,36)],edge)
        c.poly([(43,21),(53,10),(63,21),(56,18),(54,22),(50,17)],LIGHT)
    elif tier == 'black':
        for x,h in [(42,12),(50,18),(56,9),(77,12),(85,20),(90,9)]:
            for i in range(3):
                y = 34-h+4*i
                c.poly([(x,y),(x-3-i,y+8),(x+3+i,y+8)],sea)
    rim(c,3,33,90,22,4,sea)
    c.rect(3,33,90,5,sea)
    for x,y,w in [(38,35,9),(54,37,6),(64,34,14),(66,36,9),(69,38,4),(80,40,8),(33,40,4)]:
        c.rect(x,y,w,1,light)
    if tier == 'blue':
        c.poly([(50,32),(63,12),(63,32)],LIGHT)
        c.poly([(65,18),(72,32),(65,32)],'fff1a4')
        c.poly([(48,33),(75,33),(71,36),(52,36)],'b85831')
        c.rect(49,33,25,1,LIGHT)
    # Inlaid chip with etched contacts and a contactless mark.
    rim(c,9,16,21,17,3,edge)
    rim(c,10,17,19,15,2,'e9a839')
    rim(c,10,17,18,13,2,'ffde79')
    c.rect(11,18,16,2,LIGHT)
    for x in (15,23):
        c.rect(x,17,1,15,'95612a')
    for y in (21,27):
        for x in (10,24):
            c.rect(x,y,5,1,'95612a')
    c.rect(16,20,7,1,'95612a')
    c.rect(16,28,7,1,'95612a')
    for i in range(3):
        x = 33+3*i
        c.line(x,22-i,x+1+i,24,LIGHT)
        c.line(x+1+i,24,x,26+i,LIGHT)
    c.rect(10,8,15,2,foil)
    c.rect(27,8,4,2,foil)
    for group in range(4):
        for n in range(4):
            x = 10+group*20+n*4
            c.rect(x,45,2,4,edge)
            c.rect(x,44,2,4,LIGHT if tier != 'black' else foil)
    glint(c,8,6,3)
    glint(c,88,51,2)


def small_card(c, tier, badge):
    edge, foil, sky, haze, far, near, sea, light = PALETTES[tier]
    if badge == 'upgrade':
        rim(c,6,3,33,23,3,INK)
        rim(c,8,5,29,19,2,'ffda76')
        c.rect(9,6,26,1,LIGHT)
    rim(c,1,9,35,24,4,edge)
    rim(c,3,11,31,20,3,foil)
    rim(c,4,12,29,18,2,sky)
    c.poly([(4,23),(15,22),(32,12),(33,26),(4,26)],near)
    c.rect(4,25,29,4,sea)
    c.rect(6,15,10,8,edge)
    c.rect(7,16,8,6,'ffdd65')
    c.rect(8,16,6,1,LIGHT)
    c.rect(10,17,1,5,'bb6d31')
    c.rect(7,19,8,1,'bb6d31')
    for x in range(6,26,5):
        c.rect(x,26,3,2,LIGHT)
    glint(c,25,15)
    glint(c,6,10,3)
    plus = badge == 'apply'
    for i, color in enumerate([INK,INK,LIGHT,'207757' if plus else '995320','45b77b' if plus else 'f3a42b']):
        c.ellipse(20+i,19+i,19-2*i,19-2*i,color)
    if plus:
        c.rect(28,23,3,11,LIGHT)
        c.rect(24,27,11,3,LIGHT)
    elif badge == 'upgrade':
        c.rect(28,27,3,6,LIGHT)
        c.poly([(23,29),(29.5,22),(36,29)],LIGHT)
    else:
        c.line(25,28,28,31,LIGHT,2)
        c.line(28,31,34,25,LIGHT,2)


def coin(c, x, y):
    for i, color in enumerate((INK, 'a35224', 'fff390', 'e69825', 'ffcd39')):
        c.ellipse(x+i, y+i, 16-2*i, 16-2*i, color)
    c.rect(x+7, y+4, 2, 8, 'ce761f')
    c.rect(x+8, y+5, 2, 6, LIGHT)
    glint(c, x+4, y+4)


def transfer_arrow(c, up):
    # Mirrored silhouettes keep the direction readable at small sizes.
    def arrow(points, color):
        c.poly([(x, 20-y if up else y) for x,y in points], color)
    arrow([(25,1),(34,1),(34,9),(39,9),(39,11),(30,20),(29,20),(20,11),(20,9),(25,9)], INK)
    arrow([(27,3),(32,3),(32,11),(37,11),(29.5,18),(22,11),(27,11)], '65ceff' if up else '62e799')
    arrow([(30,3),(32,3),(32,11),(37,11),(29.5,18)], '3383d3' if up else '21945a')
    arrow([(27,3),(28,3),(28,12),(25,12),(24,11),(27,11)], LIGHT)


def deposit(c):
    # A coin entering the top of a small enamel safe.
    for x in (6,26):
        c.rect(x,34,6,5,INK)
        c.rect(x+1,36,4,2,'876051')
    for i,color in enumerate([INK,'213746','8ee1d8','43888c']):
        rim(c,2+i,13+i,33-2*i,24-2*i,4-i,color)
    rim(c,7,18,22,15,2,INK)
    rim(c,8,19,20,13,1,'275963')
    c.rect(9,20,18,11,'43888c')
    for y in (20,28):
        c.rect(5,y,5,4,INK)
        c.rect(6,y+1,3,2,'b2e9d5')
    for i,color in enumerate((INK,'d5842f','ffe07b','834733')):
        c.ellipse(13+i,20+i,11-2*i,11-2*i,color)
    c.line(18,25,21,22,LIGHT,2)
    c.rect(25,24,2,4,INK)
    c.rect(7,15,16,2,INK)
    coin(c,7,0)
    transfer_arrow(c,False)
    glint(c,5,18)


def withdraw(c):
    # Leather wallet with stitched trim and a brass snap.
    rim(c,2,13,32,24,4,INK)
    rim(c,4,15,28,20,3,'93462e')
    c.rect(6,16,25,2,'ffd78e')
    coin(c,7,1)
    rim(c,3,18,32,19,3,INK)
    rim(c,5,20,28,15,2,'af4e2d')
    c.rect(5,20,26,4,'ee984f')
    c.rect(6,24,26,9,'d47338')
    for x in range(7,31,4):
        for y in (21,33):
            c.rect(x,y,2,1,'ffce80')
    rim(c,21,23,17,9,3,INK)
    rim(c,23,24,13,6,2,'90402f')
    c.ellipse(24,24,6,6,'ef9820')
    c.ellipse(25,24,4,4,'ffdc65')
    c.rect(25,25,2,2,LIGHT)
    transfer_arrow(c,True)
    glint(c,5,16)


def borrow(c):
    # A blue cuff and an open palm under a stack of coins.
    for y in (15,11,7):
        rim(c,5,y,17,7,2,INK)
        c.rect(7,y+1,13,4,'e99b24')
        c.rect(7,y+1,13,1,'fff899')
        for x in (9,12,16):
            c.rect(x,y+2,1,3,'ffdf53')
    coin(c,17,3)
    glint(c,8,4,3)
    glint(c,36,11)
    c.poly([(6,24),(13,20),(23,20),(27,24),(35,19),(39,21),(39,25),
            (27,35),(8,35)],INK)
    c.poly([(8,25),(14,22),(22,22),(25,25),(20,25),(18,27),(26,27),
            (35,21),(37,22),(37,24),(26,33),(8,33)],'e58c59')
    c.poly([(9,26),(14,22),(22,22),(24,24),(17,24),(15,28),(26,28),
            (35,21),(37,22),(26,31),(9,31)],'ffcb89')
    c.rect(12,24,5,1,LIGHT)
    rim(c,1,21,11,17,2,INK)
    c.rect(3,23,7,13,'3353a0')
    c.rect(3,23,7,8,'508ed0')
    c.rect(4,23,5,2,'96e7ff')
    c.rect(6,32,2,2,'ffe085')


def repay(c):
    # Paid receipt with a folded corner and green approval seal.
    c.poly([(6,1),(25,1),(34,10),(34,36),(6,36)],INK)
    c.poly([(8,3),(24,3),(32,11),(32,34),(8,34)],'e6b573')
    c.rect(8,3,15,29,LIGHT)
    c.rect(21,12,9,19,LIGHT)
    c.poly([(23,2),(32,11),(23,11)],'985332')
    c.poly([(24,4),(30,10),(24,10)],'ffd984')
    c.rect(11,7,9,3,'a64b31')
    for y,w in [(13,16),(16,13),(19,9)]:
        c.rect(11,y,w,1,'926348')
    coin(c,1,21)
    for i,color in enumerate((INK,'25574b','aff5ab','42bd70','289561')):
        c.ellipse(17+i,17+i,21-2*i,21-2*i,color)
    c.line(22,27,26,31,LIGHT,3)
    c.line(26,31,33,24,LIGHT,3)
    glint(c,35,14)


def create(api):
    Canvas = api['Canvas']
    for draw in (savings, deposit, withdraw, borrow, repay):
        icon = Canvas(40,40)
        draw(icon)
        icon.save('icon_bank_'+draw.__name__)
    for tier in PALETTES:
        face = Canvas(96,60)
        card(face,tier)
        face.save('bank_card_'+tier)
    for name, tier, badge in [('apply','blue','apply'), ('upgrade_blue','blue','upgrade'),
                              ('upgrade_gold','gold','upgrade'), ('black','black','active')]:
        icon = Canvas(40,40)
        small_card(icon,tier,badge)
        icon.save('icon_bank_'+name)
