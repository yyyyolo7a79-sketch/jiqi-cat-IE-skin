from PIL import Image as I,ImageDraw as D,ImageFont as F
import numpy as np, math,zipfile,io,configparser,os
from scipy import ndimage as nd
from pathlib import Path
_src_path = Path(os.environ.get('SOURCE_PNG', '')) if os.environ.get('SOURCE_PNG') else Path(__file__).resolve().parents[2] / 'qq' / 'src' / 'source.png'
if not _src_path.is_file():
 _src_path = Path(__file__).resolve().parent / 'source.png'
src=I.open(_src_path).convert('RGBA')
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
def face(h):
 a=h.copy()
 D.Draw(a).polygon([(0,490),(140,490),(167,530),(220,488),(253,543),(303,578),(350,583),(407,602),(475,611),(550,610),(627,599),(689,578),(740,551),(787,496),(842,536),(930,467),(1030,480),(1030,810),(0,810)],0)
 D.Draw(a).rectangle((888,125,1030,287),0)
 return a.crop((140,0,968,621))
portraits=[]
def frame(k):
 t=k*math.pi/16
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
 h=head.copy()
 if k in (17,18,19):
  q=D.Draw(h)
  for x,y in [(418,487),(599,469)]:
   q.ellipse((x-42,y-43,x+41,y+48),'#fff2ea')
   q.arc((x-39,y-26,x+39,y+16),6,174,'#21102a',9)
 h=sway(h,t)
 portraits.append(crisp(face(h).transpose(I.Transpose.FLIP_LEFT_RIGHT).transpose(I.Transpose.ROTATE_90).resize((87,121),1)))
 paste(im,rot(h),312,2,105)
 for x,y,r,j in [(47,41,9,0),(47,101,9,1),(24,24,4,2),(312,38,6,3),(312,104,8,4),(411,99,5,5),(405,10,4,6)]:
  star(im,x,y,r*(1+.31*math.sin(t*2-j)))
 for x in [62,74,80,284,294,304]:
  for y in [39,104]:
   r=1.6+1.5*math.sin(t*2-x/10)
   d.ellipse(((x-r)*S,(y-r)*S,(x+r)*S,(y+r)*S),'#fffbd8')
 return crisp(im.resize((420,144),1))
frames=[frame(k) for k in range(32)]
font=lambda n:F.truetype('C:/Windows/Fonts/msyhbd.ttc',n)
def preview(i):
 p=I.new('RGB',i.size,'#e9e7fa');p.paste(i,mask=i)
 d=D.Draw(p)
 d.text((115,46),"ji'qi",font=font(15),fill='#432854')
 for x,s in zip([115,164,213,262,311],['1.极其','2.机器','3.及其','4.集齐','5.记起']):
  d.text((x,72),s,font=font(15),fill='#ad3879' if x==115 else '#554180')
 return p
frames=[i.transpose(I.Transpose.FLIP_LEFT_RIGHT) for i in frames]
preview(frames[0]).save('test.png')
preview(frames[18]).save('blink.png')

def anim(f,seq,fmt):
 seq[0].save(f,format=fmt,save_all=True,append_images=seq[1:],duration=80,loop=0)
def stretch(i,w):
 p=I.new('RGBA',(w,144))
 p.paste(i.crop((0,0,158,144)))
 p.paste(i.crop((158,0,335,144)).resize((w-243,144)),(158,0))
 p.paste(i.crop((335,0,420,144)),(w-85,0))
 return p
def vpanel(i):
 p=I.new('RGBA',(212,224))
 d=D.Draw(p)
 for n,c in enumerate(['#241633','#8e79bd','#ffdfb5','#fff4f5']):
  j=2*n
  d.rounded_rectangle((80+j,33+j,206-j,219-j),18-j,c)
 d.line((98,68,196,68),'#ddc9ed')
 p.alpha_composite(portraits[index[id(i)]],(2,8))
 return p
index={id(i):k for k,i in enumerate(frames)}
def bar():
 p=I.new('RGBA',(158,56))
 d=D.Draw(p)
 d.rounded_rectangle((31,10,156,46),18,'#fff2f7','#59437e',2)
 p.alpha_composite(crisp(face(head).resize((74,53),1)),(0,0))
 return p
def button(t,j):
 p=I.new('RGBA',(24,24))
 d=D.Draw(p)
 d.ellipse((0,0,23,23),['#efe6fc','#fdd7ea','#63488d'][j])
 d.text((12,11),t,font=font(16),anchor='mm',fill=['#543677','#a23670','white'][j])
 return p
ini="""[General]
skin_name=极其猫条·星眠轻摇 1.2
skin_version=1.2
skin_author=PC
skin_info=星光摇尾 · 横卧猫条
[Display]
font_size=16
font_ch=微软雅黑
font_en=Microsoft YaHei
pinyin_color=0x542843
zhongwen_first_color=0x7938ad
zhongwen_color=0x804155
comphint_color=0xa66882
use_gdip=1
aero=0
glow=0
LargeFontSupport=1
[Scheme_H1]
pic=cat.png
layout_horizontal=0,158,85
layout_vertical=0,142,1
pinyin_marge=47,0,115,62
zhongwen_marge=7,49,115,62
[Scheme_V1]
pic=vertical.png
layout_horizontal=0,102,32
layout_vertical=0,140,25
pinyin_marge=47,0,98,20
zhongwen_marge=7,17,98,20
[StatusBar]
pic=bar.png
"""
assets={}
for j,(key,labels) in enumerate([('cn_en','中英A'),('biaodian','。，'),('menu','≡')]):
 ini+=f'{key}_display=1\n{key}_pos={71+27*j},16\n'
 for k,suffix in enumerate(['','_hover','_down']):
  files=[]
  for m,t in enumerate(labels):
   name=f'b{j}{k}{m}.png'
   assets[name]=button(t,k)
   files.append(name)
  ini+=key+suffix+'='+','.join(files)+'\n'
assets['bar.png']=bar()
def png(seq):
 b=io.BytesIO()
 if isinstance(seq,list):anim(b,seq,'PNG')
 else:seq.save(b,'PNG')
 return b.getvalue()
out=Path('极其猫条·星眠轻摇 1.2.ssf')
with zipfile.ZipFile(out,'w',8) as z:
 z.writestr('skin.ini',ini.replace('\n','\r\n').encode('utf16'))
 for n,p in assets.items():z.writestr(n,png(p))
 z.writestr('cat.png',png(frames))
 z.writestr('vertical.png',png([vpanel(i) for i in frames]))
with zipfile.ZipFile(out) as z:
 assert z.testzip() is None
 cfg=configparser.ConfigParser()
 cfg.read_string(z.read('skin.ini').decode('utf16'))
 for sec in cfg.sections():
  for v in cfg[sec].values():
   for f in v.split(','):
    if f.endswith('.png'):assert f in z.namelist()
 for n in z.namelist():
  if n.endswith('.png'):
   pic=I.open(io.BytesIO(z.read(n)))
   if n in ('cat.png','vertical.png'):
    assert pic.n_frames==32 and pic.info['loop']==0
    for k in range(32):
     pic.seek(k)
     assert pic.convert('RGBA').tobytes()==(frames[k] if n=='cat.png' else vpanel(frames[k])).tobytes()
   else:pic.load()
 print(len(z.namelist()),out.stat().st_size)
anim('preview.gif',[preview(i) for i in frames],'GIF')
vpanel(frames[0]).save('v.png')
bar().save('bar.png')

sheet=I.new('RGB',(760,288),'#eeeaf7')
for j,w in enumerate((278,735)):
 for f in frames:
  q=stretch(f,w)
  assert q.crop((0,0,158,144)).tobytes()==f.crop((0,0,158,144)).tobytes()
  assert q.crop((w-85,0,w,144)).tobytes()==f.crop((335,0,420,144)).tobytes()
 sheet.paste(q,(10,j*144),q)
sheet.save('widths.png')
with I.open('preview.gif') as gif:assert gif.n_frames==32
print('32 frames, widths OK')

samples=I.new('RGB',(840,288),'#e9e7fa')
for j,k in enumerate((0,8,18,24)):
 samples.paste(preview(frames[k]),(420*(j%2),144*(j//2)))
samples.save('samples.png')
top,bottom=map(int,cfg['Scheme_H1']['layout_vertical'].split(',')[1:])
for f in frames:
 assert not f.crop((0,top,420,144)).getbbox(),f.getbbox()
 for height in (144,156,185):
  p=I.new('RGBA',(420,height))
  p.paste(f.crop((0,0,420,top)))
  p.paste(f.crop((0,top,420,144-bottom)).resize((420,height-top-bottom)),(0,top))
  p.paste(f.crop((0,144-bottom,420,144)),(0,height-bottom))
  assert p.crop((0,0,420,144)).tobytes()==f.tobytes()
for box in [(12,27,37,48),(10,89,38,112),(45,49,69,85),(115,46,356,93)]:
 print(box,len(set(i.crop(box).tobytes() for i in frames)))
print('vertical stretch OK')

panel=vpanel(frames[0])
assert panel.crop((0,133,80,224)).getbbox() is None
b=bar()
for j,n in enumerate(('b000.png','b100.png','b200.png')):
 b.alpha_composite(assets[n],(71+j*27,16))
sheet=I.new('RGB',(650,234),'#34343c')
sheet.paste(b,(135,13),b)
sheet.paste(frames[0],(5,79),frames[0])
sheet.paste(panel,(430,0),panel)
d=D.Draw(sheet)
for x,y,t in [(120,126,"z'g'jian'ge"),(120,154,'1.这个间隔    2.中国价格    3.最关键'),(528,47,'vtub'),(528,75,'1.vtub'),(528,100,'2.vtube'),(528,125,'3.vtu'),(528,150,'4.v'),(528,175,'5.V')]:
 d.text((x,y),t,font=font(15),fill='#543677')
sheet.resize((975,351),1).save('check.png')

for f in frames:
 v=vpanel(f)
 assert v.crop((0,133,80,224)).getbbox() is None
 assert f.getpixel((200,98))[3]==255
assert len(set(f.crop((115,46,356,93)).tobytes() for f in frames))==1
print('All 32 frames: transparent below portrait, stable text region')
