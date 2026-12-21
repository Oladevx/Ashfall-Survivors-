from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np
from pathlib import Path
p=Path(__file__).resolve().parents[1]/'Assets/Resources/Ashfall/Forge'
rng=np.random.default_rng(3)
letters=[]
for k,l in enumerate('ASHFALL'):
 font=ImageFont.truetype(str(p/'Cinzel.ttf'),412 if k in (0,6) else 355)
 im=Image.new('L',(560,560));ImageDraw.Draw(im).text((24,4),l,font=font,fill=255);letters.append(im.crop(im.getbbox()))
mask=Image.new('L',(sum(im.width for im in letters)-54,400));x=0
for i,im in enumerate(letters):
 a=Image.new('L',mask.size);a.paste(im,(x,35 if i in (0,6) else 50));mask=Image.fromarray(np.maximum(a,mask));x+=im.width-[12,4,11,17,13,-3,0][i]
mask=mask.crop(mask.getbbox()).resize((1800,344),Image.Resampling.LANCZOS)
W,H=mask.size
def noise(n):return np.asarray(Image.fromarray(rng.normal(0,1,(H//n,W//n)).astype('f')).resize(mask.size,Image.Resampling.BICUBIC))
grit=noise(1)*11+noise(3)*10+noise(6)*6+noise(22)*6+noise(53)*6
metal=np.array([255,243,213])[None,None,:]-np.linspace(0,1,H)[:,None,None]**2*np.array([49,73,83])+grit[:,:,None]
scratches=Image.new('L',(W,H));draw=ImageDraw.Draw(scratches)
for _ in range(2100):
 x,y=rng.integers(0,W),rng.integers(0,H);n=rng.exponential(4);draw.line((x,y,x-n*.65,y+n),int(rng.integers(40,220)),width=int(rng.integers(1,4)))
art=Image.fromarray(metal.clip(0,255).astype('uint8'));art.putalpha(Image.fromarray((np.asarray(mask).astype('f')-np.asarray(scratches)-np.maximum(0,(-grit-29)*14)).clip(0,255).astype('uint8')))
canvas=Image.new('RGBA',(1800,515));canvas.paste(art)
f=ImageFont.truetype(str(p/'Cinzel.ttf'),126);dr=ImageDraw.Draw(canvas);text='SURVIVORS';spacing=49;w=sum(f.getlength(c) for c in text)+spacing*(len(text)-1);x=(1800-w)/2
for c in text:dr.text((x,355),c,font=f,fill='#e57943');x+=spacing+f.getlength(c)
for k in (1,-1):
 x=900-k*(w/2+45);y=439
 for s,d in [(0,13),(29,7)]:dr.polygon([(x-k*s-d,y),(x-k*s,y+d),(x-k*s+d,y),(x-k*s,y-d)],'#f39a57')
 dr.polygon([(x-38*k,y-3),(x-38*k,y+3),(900-890*k,y)],'#e38646')
canvas.save(p/'Ashfall.png');canvas.resize((600,172)).save('/tmp/title.png')
