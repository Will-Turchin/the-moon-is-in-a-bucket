"""Paint the HUD folio using the Alegreya variable font."""
import sys,math,random,struct
from pathlib import Path
src=Path(__file__).parent/'Source'
sys.path.insert(0,str(src/'lib'))
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np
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
# Research icons, one per Night.TechNames entry, then gem, lock, check and pair.
# Drawn on a 64 unit grid at four times size. Hud code reads them as 64 pixel cells from (1536,400).
class Sketch:
    ink='#261722';wood='#b16b42';dark='#824836';gold='#ffc35d';cream='#ffedbc'
    steel='#9fb0cc';ore='#d18cff';mint='#94f5cf';blue='#97e5ff'
    def __init__(self):
        self.im=Image.new('RGBA',(256,256));self.d=ImageDraw.Draw(self.im)
    def poly(self,pts,fill,edge=3):
        pts=[(x*4,y*4) for x,y in pts]
        if edge:self.d.line(pts+pts[:2],self.ink,edge*8,joint='curve')
        self.d.polygon(pts,fill)
    def line(self,pts,fill,w=4,edge=3):
        pts=[(x*4,y*4) for x,y in pts]
        for c,k in ([(self.ink,w+edge*2)] if edge else [])+[(fill,w)]:
            self.d.line(pts,c,int(k*4),joint='curve')
            for x,y in (pts[0],pts[-1]):self.d.ellipse((x-k*2,y-k*2,x+k*2,y+k*2),c)
    def disc(self,x,y,r,fill,edge=3):
        if edge:self.d.ellipse([4*v for v in (x-r-edge,y-r-edge,x+r+edge,y+r+edge)],self.ink)
        self.d.ellipse([4*v for v in (x-r,y-r,x+r,y+r)],fill)
    def arc(self,x,y,r,a,b,fill,w=4,edge=3):
        pts=[(x+r*math.cos(math.radians(a+(b-a)*i/40)),y+r*math.sin(math.radians(a+(b-a)*i/40))) for i in range(41)]
        self.line(pts,fill,w,edge)
    def gem(self,x,y,r,fill='#d18cff',light='#f3d4ff',edge=3):
        self.poly([(x-r*.72,y-r*.35),(x,y-r),(x+r*.72,y-r*.35),(x+r*.6,y+r*.5),(x,y+r),(x-r*.6,y+r*.5)],fill,edge)
        self.poly([(x-r*.72,y-r*.35),(x,y-r),(x,y+r*.1)],light,0)
    def fence(self,top=16):
        for x in (13,26,39,52):self.poly([(x-4,54),(x-4,top+5),(x,top),(x+4,top+5),(x+4,54)],self.wood)
        for y in (28,42):self.line([(8,y),(20,y+3),(32,y),(44,y+3),(56,y)],self.gold,4)
    def fork(self):
        self.line([(32,56),(32,38)],self.wood,7);self.line([(32,38),(18,28),(16,16)],self.wood,6)
        self.line([(32,38),(46,28),(48,16)],self.wood,6);self.line([(32,40),(32,54)],self.wood,7,0)
    def pick(self,metal,light):
        self.line([(16,54),(42,20)],self.wood,6)
        self.poly([(18,13),(34,9),(49,18),(56,33),(53,46),(47,33),(37,23),(27,17)],metal)
        self.poly([(18,13),(34,9),(49,18),(46,20),(33,13)],light,0)
    def down(self,x,y,r,fill):
        self.poly([(x-r*.4,y-r),(x+r*.4,y-r),(x+r*.4,y),(x+r,y),(x,y+r),(x-r,y),(x-r*.4,y)],fill)
    def shield(self,fill,light):
        self.poly([(32,8),(53,15),(51,36),(43,48),(32,56),(21,48),(13,36),(11,15)],fill)
        self.poly([(32,8),(32,56),(21,48),(13,36),(11,15)],light,0)
def icons():
    s=[Sketch() for _ in range(23)]
    s[0].fence()
    a=s[1];a.poly([(25,40),(25,14),(32,7),(39,14),(39,40)],a.wood)
    for p in ([(27,38),(20,47),(9,50)],[(37,38),(44,47),(55,50)],[(32,38),(32,56)],[(29,40),(24,55)],[(35,40),(40,55)]):a.line(p,a.wood,4)
    a.line([(25,24),(39,24)],a.gold,4)
    a=s[2];a.poly([(32,54)]+[(32+44*math.sin(math.radians(t)),54-44*math.cos(math.radians(t))) for t in range(-36,37,6)],a.gold)
    a.poly([(32,54)]+[(32+44*math.sin(math.radians(t)),54-44*math.cos(math.radians(t))) for t in range(-12,13,6)],a.cream,0)
    a.disc(32,52,5,a.wood)
    a=s[3];a.fork();a.poly([(37,4),(22,24),(31,25),(27,40),(43,19),(34,18)],a.gold)
    a=s[4];a.shield('#48a79a',a.mint);a.disc(32,30,11,a.cream);a.disc(37,27,9,'#48a79a',0)
    a=s[5];a.poly([(25,9),(39,9),(39,21),(51,34),(50,47),(41,55),(23,55),(14,47),(13,34),(25,21)],'#5b6fa8')
    a.poly([(16,36),(48,36),(47,46),(40,52),(24,52),(17,46)],a.mint,0);a.line([(23,10),(41,10)],a.gold,5);a.disc(26,43,3,a.cream,0);a.disc(37,40,2,a.cream,0)
    a=s[6];a.arc(32,22,12,180,360,a.dark,4);a.poly([(12,23),(52,23),(55,51),(49,56),(15,56),(9,51)],a.wood)
    a.poly([(12,23),(52,23),(49,37),(32,42),(15,37)],a.gold);a.gem(32,40,8)
    a=s[7];a.line([(8,53),(56,53)],a.wood,7);a.gem(32,38,9);a.down(32,17,11,a.gold)
    s[8].pick(Sketch.steel,'#dfe9fa')
    a=s[9];a.poly([(5,32),(18,18),(32,13),(46,18),(59,32),(46,46),(32,51),(18,46)],a.cream);a.disc(32,32,14,'#6d53a8',0);a.gem(32,32,11,edge=0)
    a=s[10];a.line([(32,16),(32,34)],a.cream,3);a.disc(32,15,9,a.gold);a.disc(32,15,3,a.ink,0)
    a.poly([(22,34),(42,34),(50,56),(14,56)],a.steel);a.poly([(22,34),(30,34),(25,56),(14,56)],'#dfe9fa',0)
    a=s[11];pts=[]
    for i in range(32):
        r=25 if i%4<2 else 18;t=math.radians(i*11.25);pts.append((32+r*math.cos(t),32+r*math.sin(t)))
    a.poly(pts,a.gold);a.disc(32,32,8,a.ink,0);a.arc(32,32,13,190,280,a.cream,3,0)
    a=s[12];a.fork();a.line([(16,16),(32,25),(48,16)],a.cream,3);a.disc(32,20,10,a.steel);a.disc(29,17,3,'#ffffff',0)
    a=s[13];a.fence(22);a.arc(32,40,29,200,340,a.mint,5)
    a=s[14];a.gem(22,20,10);a.gem(41,19,11,a.blue,'#e2f8ff');a.poly([(8,28),(56,28),(53,55),(11,55)],a.wood)
    a.line([(9,33),(55,33)],a.gold,4);a.line([(12,46),(52,46)],a.dark,3,0)
    a=s[15];a.disc(32,51,6,a.dark);a.poly([(32,8),(44,14),(47,34),(55,47),(9,47),(17,34),(20,14)],a.gold);a.poly([(32,8),(28,47),(9,47),(17,34),(20,14)],a.cream,0)
    a=s[16];a.pick('#7fa9ff','#e6f0ff');a.disc(18,34,9,a.cream);a.disc(22,31,8,a.ink,0)
    a=s[17];a.poly([(14,10),(50,10),(50,22),(14,22)],a.wood);a.poly([(16,22),(48,22),(32,57)],a.steel)
    for y,w in ((29,12),(37,8),(45,4)):a.line([(32-w,y),(32+w,y-4)],a.ink,3,0)
    a.line([(16,16),(48,16)],a.gold,4,0)
    a=s[18];a.line([(16,8),(16,52)],a.gold,3);a.line([(48,8),(48,52)],a.gold,3);a.line([(9,52),(55,52)],a.wood,7);a.line([(14,10),(50,10)],a.wood,5);a.down(32,31,12,a.mint)
    s[19].gem(32,32,26,edge=4)
    a=s[20];a.arc(32,27,12,180,360,a.cream,5);a.poly([(14,28),(50,28),(50,54),(14,54)],a.cream);a.disc(32,39,4,a.ink,0);a.line([(32,40),(32,47)],a.ink,3,0)
    s[21].line([(13,34),(26,48),(51,17)],Sketch.mint,8,4)
    a=s[22]
    for x,c in ((44,a.blue),(21,a.gold)):a.disc(x,22,9,c);a.poly([(x-14,54),(x-11,40),(x,35),(x+11,40),(x+14,54)],c)
    return [a.im.resize((64,64),Image.LANCZOS) for a in s]
for i,im in enumerate(icons()):atlas.paste(im,(1536+i%7*64,400+i//7*64))
ImageDraw.Draw(atlas).rectangle((1990,990,2010,1010),"white")
(dest/'vellum.bytes').write_bytes(struct.pack('<95f',*adv)+atlas.tobytes())
