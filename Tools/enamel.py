from PIL import Image,ImageDraw,ImageFilter,ImageOps
from pathlib import Path
import numpy as np
p=Path(__file__).resolve().parents[1]/'Assets/Resources/Ashfall/Forge'
r=np.random.default_rng(81)
N=2048
def noise(k):return np.asarray(Image.fromarray(r.normal(0,1,(k,k)).astype('f')).resize((N,N),Image.Resampling.BICUBIC))
y,x=np.mgrid[-1024:1024,-1024:1024].astype('f')
u=x+noise(84)*1.3;v=y+noise(97)*1.4
d=np.hypot(u,v);a=np.arctan2(v,u)
f=94+noise(10)*11+noise(50)*6+noise(210)*4+noise(720)*5+noise(N)*7
for X,Y in [(u,v),(u-520,v-340),(u+520,v+340),(u-510,v+475),(u+580,v-510)]:
 D=np.hypot(X,Y);A=np.arctan2(Y,X);R=239 if X is u else 147
 groove=np.minimum(D%28,(A*np.maximum(1,np.round(D/56))*6.0)%(np.pi*2)*4)
 f+=np.where(D<R,np.where(groove<1.7,-26,np.where(groove<3,19,8))+8*np.cos(8*A),0)
 for radius in (R,R+7,R-35): f+=np.where(abs(D-radius)<2,38,0)-np.where(abs(D-radius+4)<2,25,0)
for i in range(20):
 z=i*np.pi/10; h=np.abs(u*np.sin(z)-v*np.cos(z)+noise(45)*3+noise(162)*1.4)
 f-=np.where((h<1.6)&(d>270)&(d<780),14,0)
img=ImageOps.colorize(Image.fromarray(f.clip(0,255).astype('uint8')),'#101322','#efe2cc',mid='#827e80');dr=ImageDraw.Draw(img,'RGBA')
for i in range(9700):
 X,Y=r.integers(0,2048,2);s=r.uniform(.5,4);dr.polygon([(X-s,Y),(X+s,Y+s/2),(X,Y+s)],fill=(23,22,35,95));dr.line([(X-s,Y),(X,Y-1)],fill=(237,221,192,86))
for X,Y in [(-11,7),(13,9),(18,5),(-18,-9),(9,-16),(25,-13),(-28,15)]:
 for radius in range(62,0,-2):
  i,j=1024-20.48*X,1024-20.48*Y;dr.ellipse((i-radius,j-radius,i+radius,j+radius),fill=(13,8,16,6))
img.save(p/'stone.jpg',quality=93)
for key,base in [('seal',(139,36,20)),('vellum',(24,25,32)),('brass',(68,47,36))]:
 im=Image.new('RGBA',(256,128));draw=ImageDraw.Draw(im);px=im.load()
 for j in range(128):
  for i in range(256):
   t=min(i,255-i)+min(j,127-j)
   if t<11:continue
   k=r.normal(0,3)+12*(1-j/64)+6*np.cos((i+j)*.07)
   px[i,j]=tuple(int(v+k) for v in base)+(250,)
 for offset,c in [(1,'#b7925d'),(5,'#725336')]:
  i=offset;j=255-i;h=127-i;l=13;draw.line([(i,l),(l,i),(255-l,i),(j,l),(j,127-l),(255-l,h),(l,h),(i,127-l),(i,l)],c,1)
 for i in [12,243]:
  for j in [12,115]:draw.polygon([(i-4,j),(i,j-4),(i+4,j),(i,j+4)],'#ecc27e')
 im.save(p/(key+'.png'))
y,x=np.mgrid[-128:128,-128:128]/128;d=np.hypot(x,y);a=np.arctan2(y,x)
for name,val in [('glow',np.maximum(0,1-d)**2.5),('omen',np.where(d<1,.13+.84*(abs(d-.96)<.026)+.47*(abs(d-.81)<.012)+.53*(abs(d-.88)<.065*np.maximum(0,np.cos(a*16))**8),0)),('bar',np.clip(1.1-abs(y-.22)*.48,0,1))]:
 tex=Image.new('RGBA',(256,256),'white');tex.putalpha(Image.fromarray((val.clip(0,1)*255).astype('uint8')));tex.save(p/(name+'.png'))
