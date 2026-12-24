"""Original pixel ornaments for the HOTO narration and guidance panels."""
from pathlib import Path
import runpy

Canvas = runpy.run_path(str(Path(__file__).with_name("Generate-Coastal-Art.py")))["Canvas"]
ink, umber, ochre, gold, glint = '452839','814535','ca7938','ffcb58','fff7ba'


def jewel(c,x,y,r,col):
    for i in range(-r,r+1):
        d = r-abs(i)
        c.rect(x-d,y+i,1+2*d,1,col)


def panel():
    c = Canvas(56,48)
    for i,(col,r) in enumerate([(ink,8),('6d3c31',7),('ffc66d',6),('ab5b32',6),
                                ('633e35',5),('f5b962',5),('fff8cd',5),('ffe6ac',4),
                                ('e0ad62',4),('ffefc8',4)]):
        for y in range(i,46-i):
            x = i+max(0,r-min(y-i,45-i-y))
            c.rect(x,y,56-2*x,1,col)
    c.rect(8,46,40,2,(35,13,20,150))
    for x,s in ((6,1),(49,-1)):
        for y,t in ((6,1),(39,-1)):
            c.line(x,y,x+s*9,y,ochre)
            c.line(x,y,x,y+t*9,ochre)
            for r,col in [(5,ink),(4,gold),(3,umber),(2,'31806a'),(1,'86cc8b')]:
                jewel(c,x+s*2,y+t*2,r,col)
            c.dot(x+s*2,y+t*2-1,glint)
            for a,b in [(16,6),(6,16)]:
                jewel(c,x+s*(a-6),y+t*(b-6),1,umber)
    c.save('story_frame')


def sprig():
    c = Canvas(34,38)
    c.line(6,34,25,6,ink,3)
    c.line(6,33,25,6,'9f7639')
    for x,y,s in [(11,26,1),(13,24,-1),(17,17,1),(20,15,-1),(24,9,1)]:
        c.poly([(x,y),(x+s*4,y-6),(x+s*11,y-7),(x+s*8,y-1),(x+s*3,y+1)],'294b3d')
        c.poly([(x+s*2,y-1),(x+s*5,y-5),(x+s*9,y-6),(x+s*6,y-2)],'73a44c')
        c.line(x+s*5,y-5,x+s*8,y-5,'c2d970')
    for x,y in [(11,23),(24,11)]:
        for i,j in [(0,-3),(-3,0),(3,0),(0,3)]:
            jewel(c,x+i,y+j,3,umber)
            jewel(c,x+i,y+j,2,'fffbe5')
        jewel(c,x,y,3,ochre)
        jewel(c,x,y,2,gold)
        c.dot(x-1,y-1,glint)
    c.save('story_sprig')


def pointer():
    c = Canvas(39,34)
    for i,col in enumerate((ink,ink,ochre,glint,gold,umber,ink,'297866','63c7a0')):
        x=3+i
        y=3+i
        c.poly([(x,y),(19,y+4),(38-x,y),(38-x,y+7-i//2),(19,28-i),(x,y+7-i//2)],col)
    c.line(7,7,18,10,'fffadc')
    c.line(8,13,19,23,gold)
    c.line(19,23,30,13,'f7a43a')
    for r,col in [(6,ink),(5,ochre),(4,gold),(3,'fffac4'),(2,'3ea57f')]:
        jewel(c,19,9,r,col)
    c.dot(18,8,'ffffff')
    for x,y,r in [(6,22,4),(31,24,3),(19,30,3)]:
        jewel(c,x,y,r,umber)
        jewel(c,x,y,r-1,gold)
        c.line(x,y-r+1,x,y+r-1,'fffabc')
        c.dot(x,y,'ffffff')
    c.save('story_pointer')


if __name__ == '__main__':
    panel()
    sprig()
    pointer()
