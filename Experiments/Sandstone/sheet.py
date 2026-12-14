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
sheet=canvas(1120,1190)
mobile=canvas(360,277)
for i,n in enumerate(('Intact','Worn','Fissure','Split')):
    im=Image.open(n+'.png').convert('RGB')
    x,y=32+536*(i%2),28+578*(i//2)
    sheet.paste(im.resize((520,520),Image.Resampling.LANCZOS),(x,y))
    label(sheet,x,y+530,'0'+str(i+1)+'   /   '+n.upper(),21)
    for size,top in [(72,39),(48,168)]:
        side=round(size*1.18)
        cx=48+i*88
        mobile.paste(im.resize((side,side),Image.Resampling.LANCZOS),(cx-side//2,top))
        label(mobile,cx-7,top+side+3,'0'+str(i+1),12)
        label(mobile,12,top-24,str(size)+' px',14)
sheet.save('Sheet.png')
mobile.save('Mobile.png')
