"""Crisp, clustered pixel cast. Called by Generate-Coastal-Art.py."""
INK='211e2b'
SKIN='ffe1af'
SHADE='eaa078'

def face(c,x,y,adult=False,blink=False):
    for dx in (0,10):
        if adult:
            c.rect(x+dx,y,6,1,INK)
            c.rect(x+dx+1,y+1,4,2,'fff4d8')
            c.rect(x+dx+3,y+1,2,2,'527d75')
            if blink:c.rect(x+dx,y,6,3,SKIN);c.rect(x+dx,y+1,6,1,INK)
        else:
            c.rect(x+dx,y,7,7,INK);c.rect(x+dx+1,y+2,5,6,'fff4d8')
            c.rect(x+dx+2,y+2,3,5,'b96545');c.rect(x+dx+2,y+5,3,2,'f5bb62')
            c.rect(x+dx+2,y+1,2,2,'ffffff')
    c.rect(x-1,y+7,3,2,'efac8f');c.rect(x+15,y+7,3,2,'efac8f')
    c.rect(x+8,y+9,2,1,'bc705b')

def child(Canvas):
    for girl in (False,True):
        suffix='girl' if girl else 'boy'
        hair='ef9b60' if girl else 'b77645'; shadow='ae4d50' if girl else '754338'; light='ffd486'
        c=Canvas(32,36)
        c.poly([(9,1),(22,1),(28,5),(31,13),(30,25),(25,30),(7,30),(1,23),(1,12),(4,5)],INK)
        if girl:
            c.poly([(3,17),(29,17),(30,32),(25,35),(21,33),(9,35),(2,32)],INK)
            c.rect(4,18,24,14,shadow);c.rect(5,20,4,11,hair);c.rect(24,20,3,11,hair)
        c.poly([(6,12),(26,12),(28,20),(25,28),(20,30),(11,30),(5,25),(4,19)],SHADE)
        c.poly([(7,13),(25,13),(26,24),(22,28),(11,28),(6,24)],SKIN)
        face(c,7,17)
        c.poly([(2,15),(4,7),(10,3),(22,3),(27,7),(29,15),(26,19),(24,12),(19,16),(17,12),(12,17),(10,14),(6,18)],shadow)
        c.poly([(3,13),(5,7),(10,3),(22,3),(27,8),(28,14),(24,14),(24,10),(19,14),(18,10),(12,14),(11,11),(7,15)],hair)
        c.rect(8,6,5,2,light);c.rect(18,5,4,2,light);c.rect(24,8,2,2,light)
        if girl:
            c.rect(25,12,5,3,'7c456b');c.rect(26,13,3,1,'f8bc83')
        c.save('head_'+suffix)
        c=Canvas(28,32); base='60aed3' if girl else '6aa68d'; dark='46668e' if girl else '3e6a67'; bright='9bdbe3' if girl else 'a4d2a0'
        c.poly([(8,1),(19,1),(25,5),(26,13),(22,16),(23,30),(4,30),(5,16),(1,13),(2,5)],INK)
        c.poly([(8,3),(19,3),(23,6),(24,12),(20,14),(21,28),(6,28),(7,14),(3,12),(4,6)],dark)
        c.rect(8,8,12,17,base);c.rect(7,9,3,14,bright);c.rect(7,25,14,2,base)
        c.poly([(7,3),(13,5),(20,3),(18,8),(14,7),(10,9)],'fff3cf')
        c.rect(13,7,3,6,'ca6465');c.rect(14,8,1,3,'ffa486')
        if not girl:
            c.line(20,9,8,25,'e8b76f',2);c.rect(16,19,7,8,INK);c.rect(17,20,5,5,'ba784b');c.rect(17,20,5,2,'edbd78')
        c.save('body_'+suffix)
        c=Canvas(10,28);c.poly([(2,0),(7,0),(9,5),(8,24),(6,27),(2,26),(0,20),(1,5)],INK)
        c.rect(2,3,5,14,dark);c.rect(2,3,3,12,base);c.rect(2,17,5,7,SHADE);c.rect(2,17,3,5,SKIN);c.save('arm_'+suffix)
    c=Canvas(14,28);c.rect(2,0,9,26,INK);c.rect(3,1,7,17,'526782');c.rect(3,1,3,16,'7d99ae');c.rect(3,18,6,4,SKIN);c.rect(1,23,12,4,INK);c.rect(3,23,8,2,'735574');c.save('leg')
    c=Canvas(32,18);c.poly([(6,0),(25,0),(31,16),(1,16)],INK);c.poly([(7,1),(24,1),(28,14),(4,14)],'46668e');c.poly([(9,1),(22,1),(24,11),(7,11)],'60aed3');c.rect(5,12,22,2,'87c8df');c.save('skirt')


def install(ns):
    # Only the playable children are overridden. Adult art stays in the coastal generator.
    ns['child'] = lambda: child(ns['Canvas'])
