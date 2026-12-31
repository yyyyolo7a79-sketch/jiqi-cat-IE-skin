from pathlib import Path
from PIL import Image
im=Image.open('sprites.png').convert('RGBa')
with open('WeaselTSF/starcat.bin','wb') as f:
 for k in range(72):
  x,y=k%8*320,k//8*260
  tile=im.crop((x,y,x+320,y+260)).resize((240,195),Image.Resampling.LANCZOS)
  r,g,b,a=tile.split()
  f.write(Image.merge('RGBA',(b,g,r,a)).tobytes())
p=Path('weasel.props.template').read_text()
for k,v in dict(BOOST_ROOT='$(SolutionDir)..\\boost_1_84_0',PLATFORM_TOOLSET='v143',VERSION_MAJOR='0',VERSION_MINOR='18',VERSION_PATCH='0',PRODUCT_VERSION='0.18.0.0',FILE_VERSION='0.18.0.0').items():p=p.replace('$'+k,v)
Path('weasel.props').write_text(p)
