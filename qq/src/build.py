import ctypes as c,struct,zlib,io,uuid,xml.etree.ElementTree as E
from PIL import Image as I,ImageDraw as D,ImageFont as F
from pathlib import Path
P=c.c_void_p;W=c.c_wchar_p;U=c.c_uint32
def call(o,n,t,*args):
 v=c.cast(o,c.POINTER(c.POINTER(P)))[0][n]
 assert c.WINFUNCTYPE(U,P,*t)(v)(o,*args)==0
def pack(files,path):
 obj=P();tmp=path.with_suffix('.ole').resolve()
 c.OleDLL('ole32').StgCreateDocfile(W(str(tmp)),0x1012,0,c.byref(obj))
 for n,b in files.items():
  s=P();call(obj,3,[W,U,U,U,P],n,0x1012,0,0,c.byref(s))
  w=U();call(s,4,[P,U,P],b,len(b),c.byref(w));assert w.value==len(b)
  call(s,2,[])
 call(obj,9,[U],0);call(obj,2,[])
 data=tmp.read_bytes();raw=struct.pack('<4sIII260x',b'FSPQ',1,0,len(data))+data
 body=zlib.compress(raw)
 path.write_bytes(struct.pack('<4sII',b'SYPQ',zlib.crc32(body),len(raw))+body)
def setm(ctrl,k,*v):
 a=ctrl.findall(f"CTRL_PROPE/MEMBER[@name='{k}']/ATTRIBUTE")
 assert len(a)==len(v)
 for x,y in zip(a,v):x.set('value',str(y))
def png(seq):
 b=io.BytesIO();seq[0].save(b,'PNG',save_all=len(seq)>1,append_images=seq[1:],duration=80,loop=0);return b.getvalue()
from PIL import Image as I,ImageDraw as D,ImageFont as F
import numpy as np, math,zipfile,io,configparser
from scipy import ndimage as nd
from pathlib import Path
BASE=Path(__file__).resolve().parent
src=I.open(BASE/'source.png').convert('RGBA')
a=np.asarray(src)[:,:,:3].min(2)
bg=nd.binary_fill_holes(a<175)
# remove enclosed white spaces in the hair
mask=bg & ~nd.binary_opening(a>248,iterations=6)

mask[2570:, :545]=False
mask[2570:, 858:]=False
src.putalpha(I.fromarray(mask.astype('uint8')*255))
S=3
def paste(im,p,x,y,w):
 im.alpha_composite(p.resize((round(w*S),round(p.height*w*S/p.width)),1),(round(x*S),round(y*S)))
def rot(p):return p.transpose(I.Transpose.ROTATE_270)
tail=rot(src.crop((875,2130,1250,2555)))
feet=rot(src.crop((465,2250,886,2620)))
head=src.crop((200,0,1230,810))
hair=src.crop((200,810,1230,1750))
D.Draw(hair).polygon([(285,0),(729,0),(729,620),(729,940),(285,940)],0)
hair=rot(hair)
hair.putalpha(I.fromarray((np.array(hair.getchannel('A'))*np.clip((np.arange(940)-310)/420,0,1)).astype('uint8')))
def star(im,x,y,r):
 d=D.Draw(im)
 p=[((x+u*r)*S,(y+v*r)*S) for u,v in [(0,-1.2),(.29,-.32),(1,0),(.29,.3),(0,1.2),(-.3,.3),(-1,0),(-.29,-.32)]]
 d.polygon(p,'#ffdfa0','#402655',width=3)
 d.polygon([(x*S,y*S),p[2],p[3],p[4]],'#e69af4')
 d.line([p[0],(x*S,y*S),p[6]],'white',2)
# Rotate about the collar. Blend back to the original at the paws.
def sway(h,t):
 w,hgt=1030,810
 def sample(x,y):
  a=math.radians(2.25)*math.sin(t)*min(1,max(0,(640-y)/130))
  u,v=x-510,y-590
  dx=u*(math.cos(a)-1)+v*math.sin(a)
  dy=v*(math.cos(a)-1)-u*math.sin(a)
  for side,cx,phase in [(-1,249,0),(1,750,math.pi*.65)]:
   weight=max(0,1-((x-cx)/195)**2-((y-80)/204)**2)**2
   flick=math.sin(2*t-phase-.35)*.56+math.sin(t-phase-.2)*.44
   dx+=side*weight*24*flick
   dy+=weight*16*flick
  return x+dx,y+dy
 mesh=[]
 for y in range(0,hgt,30):
  for x in range(0,w,30):
   r=min(w,x+30); b=y+30
   mesh.append(((x,y,r,b),sample(x,y)+sample(x,b)+sample(r,b)+sample(r,y)))
 return h.transform(h.size,I.Transform.MESH,mesh,I.Resampling.BICUBIC)
from PIL import ImageFilter
def crisp(img):
 rgb=img.convert('RGB').filter(ImageFilter.UnsharpMask(radius=.85,percent=75,threshold=3))
 rgb.putalpha(img.getchannel('A'))
 return rgb
def frame(k):
 t=k*math.tau/56
 im=I.new('RGBA',(420*S,144*S))
 d=D.Draw(im)
 paste(im,tail.rotate(13*math.sin(t),3,center=(135,5)),7,99,47)
 im.alpha_composite(feet.resize((54*S,71*S),1),(5*S,36*S))
 im.alpha_composite(hair.resize((76*S,133*S),1),(236*S,2*S))
 for y,b,c in [(36,107,'#221533'),(38,105,'#7562a4'),(41,102,'#ffdbb4'),(42,101,'#a48bcd'),(43,100,'#fff4f5')]:
  d.rounded_rectangle((45*S,y*S,346*S,b*S),12*S,c)
  if y==43:d.rectangle((44*S,47*S,62*S,96*S),c)
 for x in range(57,303):
  u=(1+math.cos(t-x/43))/2
  for y in [39,103]:
   d.rectangle((x*S,y*S,(x+1)*S,(y+2)*S),(int(132+113*u),int(131+34*u),243))
 d.line((59*S,68*S,300*S,68*S),'#dbc6e4',2)
 if k==0:paste(im,rot(sway(head,0)),312,2,105)
 for x,y,r,j in [(47,41,9,0),(47,101,9,1),(24,24,4,2),(312,38,6,3),(312,104,8,4),(411,99,5,5),(405,10,4,6)]:
  star(im,x,y,r*(1+.31*math.sin(t*2-j)))
 for x in [62,74,80,284,294,304]:
  for y in [39,104]:
   r=1.6+1.5*math.sin(t*2-x/10)
   d.ellipse(((x-r)*S,(y-r)*S,(x+r)*S,(y+r)*S),'#fffbd8')
 return crisp(im.resize((420,144),1))
frames=[frame(k) for k in range(56)]
frames=[i.transpose(I.Transpose.FLIP_LEFT_RIGHT) for i in frames]

wide=frames
a=BASE/'assets'
frames=[I.open(a/'分0.png').convert('RGBA')]
import copy
def chunk(k,b):return struct.pack('>I',len(b))+k+b+struct.pack('>I',zlib.crc32(k+b))
def anim(seq):
 imgs=seq
 w,h=imgs[0].size
 data=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+chunk(b'acTL',struct.pack('>II',len(imgs),0))
 j=0
 for k,i in enumerate(imgs):
  data+=chunk(b'fcTL',struct.pack('>IIIIIHHBB',j,w,h,0,0,40,1000,0,0));j+=1
  raw=png([i]);pos=8;payload=b''
  while pos<len(raw):
   l=struct.unpack_from('>I',raw,pos)[0]
   if raw[pos+4:pos+8]==b'IDAT':payload+=raw[pos+8:pos+8+l]
   pos+=12+l
  if k:data+=chunk(b'fdAT',struct.pack('>I',j)+payload);j+=1
  else:data+=chunk(b'IDAT',payload)
 return data+chunk(b'IEND',b'')
files={p.name:p.read_bytes() for p in a.iterdir()}
box=E.parse(next(a.glob('*unite*xml'))).find(".//CONTROL[@class='ImageBox']")
def layer(c,seq):
 # QQ repositions the left ImageBox when expanding candidates.
 base=seq[0].copy()
 files['u1.png']=anim([i.crop((365,0,420,144)) for i in seq])
 base.paste((0,0,0,0),(365,0,420,144))
 b=copy.deepcopy(box)
 setm(b,'Name','新建图片框-2')
 setm(b,'Size',55,144)
 setm(b,'Location',6,0,0)
 setm(b,'Stretch',0,0,0,0,0)
 setm(b,'PY_IMAGEBOX_BKGROUND','u1.png','')
 c.find('CTRL_CHILD').append(b)
 return png([base])
name='极其猫条·星眠 1.9.1'
files={p.name:p.read_bytes() for p in a.iterdir()}
for p in a.glob('*.xml'):
 root=E.parse(p).getroot()
 if 'info' in p.name:root.find('FILE').attrib.update(name=name,guid=str(uuid.uuid5(uuid.NAMESPACE_DNS,name)).upper(),description='横排 · 支持多行候选 · 固定猫头与动态尾巴')
 if 'unite' in p.name:files['横.png']=layer(root.find('CONTROL'),wide)
 if 'divide' in p.name:
  _,b,g,u,v=list(root.iter('CONTROL'))
  setm(b,'TextOutMargin',87,43,70,45);setm(b,'Stretch',0,116,106,63,1)
  for ctrl,x in [(u,65),(v,53)]:setm(ctrl,'Location',6,x,46)
  files['分0.png']=png(frames[:1])
 files[p.name]=b'<?xml version="1.0" encoding="utf-8" standalone="yes" ?>\r\n'+E.tostring(root,encoding='utf-8')
import tempfile
with tempfile.TemporaryDirectory(dir=BASE) as td:
 out=Path(td)/(name+'.qpys')
 pack(files,out)
 with zipfile.ZipFile(Path(td)/'Release.zip','w',zipfile.ZIP_DEFLATED) as z:
  z.write(out,out.name)
  z.write(BASE.parent/'使用教程.txt','使用教程.txt')
 Path(td,'Release.zip').replace('Release.zip')
