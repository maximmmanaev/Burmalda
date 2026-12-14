from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import os
os.chdir(Path(__file__).parent)
def canvas(w,h):
    return Image.new('RGB',(w,h),'#1c1716')
def label(im,x,y,msg,size):
    try: font=ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf',size)
    except OSError: font=ImageFont.load_default()
    ImageDraw.Draw(im).text((x,y),msg,font=font,fill='#f2cf9d')
names=['Intact','Worn','Fissure','Split']
ab=canvas(1500,898)
mobile=canvas(360,492)
for k,prefix in enumerate(['A_','']):
    title=['A    /    PR 369','B    /    SCULTA  02'][k]
    label(ab,32,20+442*k,title,23)
    page=canvas(1080,1164)
    for i,name in enumerate(names):
        im=Image.open(prefix+name+'.png').convert('RGB')
        x,y=32+364*i,68+442*k
        ab.paste(im.resize((348,348),Image.Resampling.LANCZOS),(x,y))
        label(ab,x,y+354,name,18)
        x,y=24+524*(i%2),24+566*(i//2)
        page.paste(im.resize((508,508),Image.Resampling.LANCZOS),(x,y))
        label(page,x,y+515,name,23)
        for size,top in [(72,35),(48,290)]:
            side=round(size*1.18)
            y=top+k*(side+30)
            label(mobile,10,y-21,('A' if not k else 'B')+'   /   '+str(size)+' px',13)
            mobile.paste(im.resize((side,side),Image.Resampling.LANCZOS),(48+i*88-side//2,y))
    page.save(prefix+'Sheet.png')
ab.save('Comparison.png')
mobile.save('Mobile.png')
