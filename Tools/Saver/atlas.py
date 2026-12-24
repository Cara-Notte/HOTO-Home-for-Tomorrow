"""Pack existing HOTO textures and frame rects into the web player's single texture."""
import sys, json
from pathlib import Path
root = Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'Tools/.sprite-deps'))
from PIL import Image
art = root/'Assets/Hoto/Art/Resources'
dest = root/'SaverWeb/assets'
names = """house0 house1 house2 tree0 tree1 landscape ground menu_title_clouds menu_title_sky
sky_sun wild_daisies garden_fence_left garden_fence_right fern forest_logs bench
coast_landscape coast_sky rowboat fishbasket wave_foam gull_flight_atlas
town_market_back town_market_front town_workshop_back town_workshop_front
town_clinic_back town_clinic_front npc_merchant npc_carpenter npc_healer npc_banker
room room1 room2 bank_counter bed mom_bed_00 mom_bed_01 mom_full blanket stove
portrait_girl portrait_boy menu_victory_girl menu_victory_boy story_sprig
icon_coin icon_axe icon_wood icon_fish icon_fishing_rod icon_bank_savings icon_energy
icon_hammer icon_medicine icon_bank_deposit icon_bank_withdraw icon_bag icon_stove
icon_check icon_food icon_leaf icon_clock icon_help icon_health icon_pause""".split()
images = {}
for k in names:
    im = Image.open(art/'Coastal'/(k+'.png')).convert('RGBA')
    if k=='ground': im=im.crop((0,0,750,240))
    if k=='landscape': im=im.crop((580,0,1440,336))
    images[k]=im
sheet=Image.open(art/'Characters/characters-prepared.png')
for r,who in enumerate(('boy','girl')):
    for i,(action,count) in enumerate(zip(('idle','walk','chop','fish','interact'),(4,8,6,6,4))):
        top=(r*5+i)*176
        for n in range(count):
            frame=sheet.crop((n*192,top,n*192+192,top+176))
            images[f'{who}_{action}_{n}']=frame.resize((108,99),Image.Resampling.NEAREST)
# Fixed width, first-fit rows with padding for nearest sampling.
rows=[]
rects={}
height=0
for k,im in sorted(images.items(),key=lambda pair:-pair[1].height):
    w,h=im.size
    for row in rows:
        if row[0]+w<=2048: break
    else:
        row=[0,height]
        rows.append(row)
        height+=h+2
    rects[k]=[row[0],row[1],w,h]
    row[0]+=w+2
atlas=Image.new('RGBA',(2048,height))
for k,im in images.items(): atlas.paste(im,tuple(rects[k][:2]))
atlas.save(dest/'coast.webp',lossless=True,method=5)
(dest/'rects.json').write_text(json.dumps(rects,separators=(',',':')))
print(atlas.size, (dest/'coast.webp').stat().st_size)
