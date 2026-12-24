"""Shared HOTO popup. Nine-slice borders are in half-resolution pixels."""
import runpy
from pathlib import Path
from math import sin, sqrt

Canvas = runpy.run_path(str(Path(__file__).with_name('Generate-Coastal-Art.py')))['Canvas']
w, h = 180, 84
c = Canvas(w, h)
for y in range(h):
    for x in range(w):
        dx, dy = min(x,w-1-x), min(y,h-1-y)
        edge = min(dx,dy)
        if max(dx,dy)<10:
            edge = 10-sqrt((10-dx)**2+(10-dy)**2)
        if edge < 0:
            continue
        if edge < 1: col = '422735'
        elif edge < 2: col = '9b5936' if y>h-8 else 'cd8750'
        elif edge < 3: col = 'f5c77c'
        elif edge < 4: col = '6e3a29'
        elif y < 36:
            g = int(5*sin(y*.64+sin(x*.08+y*.4)) + 2*sin(x*.2+y*2))
            col = (131-y+g,79-y//2+g,45-y//3+g)
            if edge==4: col = 'a76839'
            if edge==6: col = '80452c'
        elif y<42:
            col = ['512d27','b87840','ffdc87','be773c','71412d','d8aa70'][y-36]
        elif edge < 5: col = 'd59b5b'
        elif edge < 6: col = 'ffe9ad'
        elif edge < 8: col = 'f4d9a4'
        elif edge == 8: col = 'dbb278'
        else:
            d = max(0,7-min(y-42,edge-9))
            col = (253-d,239-d*2,203-d*3)
        c.dot(x,y,col)


def diamond(x,y,r,col):
    for t in range(-r,r+1):
        a=r-abs(t)
        c.rect(x-a,y+t,a*2+1,1,col)


for x,s in [(8,1),(w-9,-1)]:
    for y,t in [(8,1),(h-9,-1)]:
        for r in range(6):
            diamond(x,y,5-r,('583125','e59c4b','ffdc80','375b42','72ba85','fff8b4')[r])
        if t == -1:
            c.line(x+5*s,y,x+16*s,y,'dda459')
            c.line(x,y+5*t,x,y+16*t,'dda459')
            diamond(x+15*s,y,1,'ffc676')
            diamond(x,y+15*t,1,'ffc676')
    for r,col in [(5,'60321f'),(4,'cc8448'),(3,'ffdb84'),(2,'985731'),(1,'ffe6a9')]:
        diamond(x,38,r,col)
    for i in range(1,4):
        diamond(x+(i*5+2)*s,38,1,'fff0ba')
c.save('popup_frame')
