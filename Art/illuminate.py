"""Paint the HUD folio using the Alegreya variable font, and master the audio cues."""
import sys,random,struct,io,zipfile,shutil
from pathlib import Path
src=Path(__file__).parent/'Source'
sys.path.insert(0,str(src/'lib'))
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np
import soundfile as sf
dest=src.parents[1]/'MoonBucket/Assets/Resources/Grove'

rng=random.Random(811)
atlas=Image.new('RGBA',(2048,1024))
font=ImageFont.truetype(str(src.parent/'Alegreya.ttf'),60)
font.set_variation_by_axes([680])
adv=[]
for i in range(95):
    ch=chr(32+i)
    adv.append(font.getlength(ch))
    ImageDraw.Draw(atlas).text((80*(i%24)+5,96*(i//24)+66),ch,'white',font,anchor='ls')
def paper(w,h,light):
    im=Image.new('RGBA',(w,h));d=ImageDraw.Draw(im)
    for i,c in enumerate(['#140e1b','#69432d','#26192a','#efc380','#ce995b','#eed3a1'] if light else ['#100e1e','#231521','#795438','#e3ac61','#33212c','#241d2b']):
        a=3+i*2
        path=[(a+17,a),(a+3,a+7),(a+8,h*.34),(a,h*.61),(a+11,h-a-6),(a+18,h-a)]
        path+=[(x,h-a-rng.randint(0,4)) for x in range(24,w-25,9)]
        path+=[(w-a-18,h-a),(w-a-6,h-a-7),(w-a,h*.33),(w-a-9,h*.24),(w-a-6,a+5),(w-a-18,a)]
        path+=[(x,a+rng.randint(0,4)) for x in range(w-25,24,-9)]
        d.polygon(path,fill=c)
    for i in range(340 if light else 70):
        x=rng.randint(24,w-26);y=rng.randint(16,h-18)
        d.rectangle((x,y,x+rng.randint(1,5),y+1),fill=rng.choice(['#dcb781','#f5dda4'] if light else ['#322432','#2c222d']))
    for x in [31,w-31]:
        y=h//2
        d.polygon([(x-7,y),(x,y-11),(x+7,y),(x,y+11)],fill='#56352b' if light else '#ce995b')
        d.polygon([(x-3,y),(x,y-6),(x+3,y),(x,y+6)],fill='#fce3a6')
    return im
atlas.paste(paper(768,128,True),(0,400))
atlas.paste(paper(768,160,False),(0,530))
im=Image.new('RGBA',(128,128))
d=ImageDraw.Draw(im)
for w,c in [(14,'#211824'),(6,'#efce90')]:d.arc((19,8,109,104),160,380,fill=c,width=w)
d.polygon([(11,49),(117,49),(103,111),(63,120),(25,111)],fill='#cd8644',outline='#261926',width=6)
for i in range(1,6):d.line((10+i*18,56,25+i*13,109),'#6d3e31',3)
for y in (53,93):
    d.line((17,y,64,y+8,111,y),'#271827',15)
    d.line((17,y,64,y+8,111,y),'#ffc575',6)
d.ellipse((46,62,82,98),'#ffeb94','#492630',3)
d.ellipse((57,61,83,87),'#794332')
atlas.paste(im,(803,405))
for i in range(2):
    y,x=np.mgrid[-1:1:256j,-1:1:256j]
    alpha=np.clip((x*x+y*y)**1.8*.21 if i==0 else 1.05-(x+1)*.62,0,.95)
    tile=Image.new('RGBA',(256,256),(14,9,27,0));tile.putalpha(Image.fromarray((alpha*255).astype('uint8')))
    atlas.paste(tile,(1024+i*256,400))
ImageDraw.Draw(atlas).rectangle((1990,990,2010,1010),"white")
(dest/'vellum.bytes').write_bytes(struct.pack('<95f',*adv)+atlas.tobytes())
for pack,names in [('RPGsounds_Kenney','footstep00 footstep04 footstep07 chop knifeSlice creak1 creak3 handleCoins bookOpen cloth1 metalLatch'),('100-CC0-SFX_0','wooden_01 glass_02 gong_01 bell_02 hit_02 slam_03')]:
    z=zipfile.ZipFile(src/(pack+'.zip'))
    for name in names.split():
        data=z.read(('OGG/' if pack.startswith('RPG') else '')+name+'.ogg')
        (dest/(name+'.ogg')).write_bytes(data)
z=zipfile.ZipFile(src/'magic.zip')
for name,clip,limit in [('cast','Misc 02',.54),('launch','Wind effects 5',.72),('ward','Healing Full',4),('burst','Ice attack 2',.88),('doom','Fire impact 1',2.5)]:
    a,rate=sf.read(io.BytesIO(z.read(clip+'.wav')))
    if a.ndim==2:a=a.mean(axis=1)
    a=a[np.where(abs(a)>.008)[0][0]:][:int(rate*limit)]
    a*=.86/max(abs(a));n=int(rate*.14);a[-n:]*=np.linspace(1,0,n)
    sf.write(dest/(name+'.ogg'),a,rate)
for p in dest.glob('*.ogg'):
    a,r=sf.read(p)
    assert np.max(np.abs(a))>.01 and np.isfinite(a).all()
    print(p.stem,round(len(a)/r,2),round(float(np.sqrt((a**2).mean())),3))
