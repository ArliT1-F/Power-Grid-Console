import numpy as np, cairocffi as cairo
from PIL import Image, ImageFilter
import pathlib
R=str(pathlib.Path(__file__).resolve().parents[2])
south=Image.open(R+'/Textures/Things/Building/EnergeticsApplied/PowerManagementConsole_south.png')
east=Image.open(R+'/Textures/Things/Building/EnergeticsApplied/PowerManagementConsole_east.png')

# Gizmo icon (vanilla gizmos commonly reuse the building's own art) and mod icon
south.resize((128,128),Image.LANCZOS).save(R+'/Textures/UI/EnergeticsApplied/OpenConsole.png')
south.resize((64,64),Image.LANCZOS).save(R+'/About/ModIcon.png')

W,H=640,360
rng=np.random.default_rng(4)
# concrete-tile floor with soft noise and 64px grid seams (2x scale -> 128px tiles shown as 64)
g=np.full((H,W,3),(96,92,86),np.float32)+rng.normal(0,4,(H,W,1))
for x in range(0,W,64): g[:,x:x+2]*=0.82
for y in range(0,H,64): g[y:y+2,:]*=0.82
img=Image.fromarray(np.clip(g,0,255).astype(np.uint8)).convert('RGBA')
# conduit runs (simple dark pipe like vanilla's hidden conduit look)
surf=cairo.ImageSurface(cairo.FORMAT_ARGB32,W,H); c=cairo.Context(surf)
c.set_line_cap(cairo.LINE_CAP_ROUND)
for lw,col in [(12,(0.05,0.05,0.05)),(7,(0.30,0.30,0.30)),(3,(0.45,0.45,0.45))]:
    c.set_line_width(lw); c.set_source_rgb(*col)
    c.move_to(150,40); c.line_to(150,0); c.stroke()
    c.move_to(-10,40); c.line_to(330,40); c.stroke()
buf=np.frombuffer(surf.get_data(),np.uint8).reshape(H,W,4)[...,[2,1,0,3]]
img.alpha_composite(Image.fromarray(buf.copy(),'RGBA'))
# drop shadow + console at 2x
big=south.resize((320,320),Image.LANCZOS)
sh=Image.new('RGBA',big.size,(0,0,0,0)); sh.putalpha(big.split()[3].point(lambda a:int(a*0.45)))
sh=sh.filter(ImageFilter.GaussianBlur(8))
img.alpha_composite(sh,(-4,42)); img.alpha_composite(big,(-10,30))
small=east.resize((160,160),Image.LANCZOS); img.alpha_composite(small,(222,196))

# right side: dark panel with title, in the console's palette
surf=cairo.ImageSurface(cairo.FORMAT_ARGB32,W,H); c=cairo.Context(surf)
g2=cairo.LinearGradient(330,0,640,0); g2.add_color_stop_rgba(0,0.07,0.07,0.07,0.0); g2.add_color_stop_rgba(0.18,0.07,0.07,0.07,0.86); g2.add_color_stop_rgba(1,0.07,0.07,0.07,0.92)
c.set_source(g2); c.rectangle(330,0,310,H); c.fill()
c.set_source_rgb(0.79,0.64,0.25); c.rectangle(384,92,4,104); c.fill()
c.select_font_face('DejaVu Sans',cairo.FONT_SLANT_NORMAL,cairo.FONT_WEIGHT_BOLD)
c.set_font_size(34); c.set_source_rgb(0.92,0.90,0.86); c.move_to(398,128); c.show_text('Energetics'); c.move_to(398,166); c.show_text('Applied')
c.select_font_face('DejaVu Sans',cairo.FONT_SLANT_NORMAL,cairo.FONT_WEIGHT_NORMAL)
c.set_font_size(14); c.set_source_rgb(0.79,0.64,0.25); c.move_to(398,190); c.show_text('Power Management Console')
c.set_font_size(11.5); c.set_source_rgb(0.72,0.70,0.66)
for i,t in enumerate(['Monitor every device on your grid','Switch devices on/off instantly','Battery storage & power alerts']):
    c.arc(404,236+i*24,3,0,6.3); c.fill(); c.move_to(414,240+i*24); c.show_text(t)
buf=np.frombuffer(surf.get_data(),np.uint8).reshape(H,W,4)[...,[2,1,0,3]].copy()
a=buf[...,3:4].astype(np.float32)/255; buf[...,:3]=np.where(a>0,np.clip(buf[...,:3]/np.maximum(a,1e-6),0,255),0)
img.alpha_composite(Image.fromarray(buf.astype(np.uint8),'RGBA'))
img.convert('RGB').save(R+'/About/Preview.png')
print('ok')
