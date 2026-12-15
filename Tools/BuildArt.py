"""Pack the campaign below the original 2048 x 1024 art. Run with Pillow on macOS."""
import json
from pathlib import Path
import random
import re
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageColor

ROOT = Path(__file__).resolve().parents[1] / 'Assets' / 'SkyRelay'
ART = ROOT / 'Art'
sheet = Image.new('RGBA', (2048,2048))
sheet.paste(Image.open(ART / 'Sky.png').crop((0,0,2048,1024)))
frames = [f for f in json.loads((ART / 'Sky.json').read_text())['frames'] if f['y'] < 1024]
items = {}
r = random.Random(36)
ink = '#172243'
cream = '#fff8da'
gold = '#ffc440'
red = '#ec4d40'
navy = '#324375'
cyan = '#62fce4'

def start(w,h):
    global img,d
    img = Image.new('RGBA',(w,h)); d = ImageDraw.Draw(img)

def done(name,edge=0):
    layer = img
    if edge:
        layer = Image.new('RGBA',img.size,ink)
        layer.putalpha(img.getchannel('A').filter(ImageFilter.MaxFilter(2*edge+1)))
        layer.alpha_composite(img)
    items[name] = layer

def box(x,y,w,h,col): d.rectangle((x,y,x+w-1,y+h-1),fill=col)
def poly(col,*xy): d.polygon(xy,fill=col)
def line(col,*xy,w=1): d.line(xy,fill=col,width=w)
def circle(x,y,a,b,col): d.ellipse((x-a,y-b,x+a,y+b),fill=col)
def disc(x,y,radius,col): circle(x,y,radius,radius,col)
def ring(x,y,rad):
    for radius,k in [(rad,ink),(rad-2,'#b45033'),(rad-4,gold),(rad-6,ink),(rad-8,'#32608c')]:disc(x,y,radius,k)
    box(x-rad+5,y-3,3,6,cream);box(x+rad-7,y-3,3,6,cream)

# Three independent mechanical guardians share the same round mail beacon socket.
start(128,92)
for j in range(2):
    def limb(color,*pts):poly(color,*[128-v if j and i%2==0 else v for i,v in enumerate(pts)])
    limb(ink,45,50,19,55,7,73,12,78,28,64,43,66)
    limb('#d64438',44,53,20,58,9,73,28,60,43,62)
    limb(ink,55,63,35,72,33,83,38,86,46,76,59,75)
    limb('#fd7935',52,67,37,73,35,83,45,73)
    limb('#a32b50',34,39,20,50,7,43,3,23,9,9,16,27,27,12,33,26,30,31,45,43)
    limb('#f74937',31,35,19,45,8,39,4,23,9,11,16,31,26,15,30,26,23,35)
    limb('#ff9f3d',9,12,14,31,9,34,5,24)
    limb('#ffce56',26,16,29,26,25,29,21,26)
for x in (44,84):
    box(x-4,16,9,16,ink);disc(x,14,9,ink);disc(x,14,7,'#a93142');disc(x,13,5,gold);disc(x,13,3,ink);box(x-1,11,3,2,cream)
circle(64,47,35,27,'#852950');circle(64,41,33,23,red);circle(64,34,30,15,'#ff7438')
for x in (34,85):box(x,36,10,4,gold);box(x,43,10,4,'#932640')
poly(gold,52,21,56,12,62,18,67,10,74,20);ring(64,46,22);done('crab',2)
start(142,112)
for i in range(2):
    def feather(k,*pts):poly(k,*[142-v if i and j%2==0 else v for j,v in enumerate(pts)])
    feather('#42305e',47,48,8,18,6,45,23,81,47,89,56,66)
    for j in range(4):
        x=7+5*j;y=19+12*j
        feather(ink,x+41,y+27,x,y-3,x+6,y+24,x+25,y+40,x+43,y+35)
        feather(['#ca5c42','#fb9631','#f5c345','#ec8237'][j],x+40,y+27,x+2,y,x+8,y+22,x+26,y+37,x+41,y+32)
        feather(cream,x+33,y+25,x+3,y+1,x+7,y+10)
    feather('#803650',34,11,71,21,42,47);feather(gold,36,13,67,23,43,31)
circle(71,59,36,39,'#653062');circle(71,55,31,36,'#c9634b')
for x in (49,93):
    disc(x,34,19,ink);disc(x,34,16,gold);disc(x,34,13,'#e27833');disc(x,34,10,ink);disc(x,34,6,cyan);box(x-3,31,5,6,'#eefff1')
    for a in (-4,0,4):box(x+a,90,3,9,gold)
ring(71,62,22);poly('#ff8522',62,35,81,35,71,45);poly(gold,61,34,81,34,72,39);done('owl',2)
start(184,111)
poly('#205887',104,50,138,49,163,36,171,57,128,82,93,83)
poly('#4f98c2',146,50,138,23,138,12,160,24,163,33,175,15,180,13,179,39,163,53)
poly(cyan,148,32,138,15,156,25,162,38,177,18,173,32,162,42)
circle(72,59,65,39,'#245386');circle(69,52,60,31,'#327abc');circle(64,43,52,19,'#5cbacf')
poly('#ecab65',7,62,24,73,69,78,127,67,110,90,69,99,36,93,14,79)
poly(cream,8,62,33,73,116,73,95,82,49,87,20,79)
for x in (24,33,42,51,60,69):line('#bc7453',x,74,x+6,86,w=2)
for x in [20,87,104]:
    disc(x,45,7,ink);disc(x,45,5,gold);disc(x,45,3,ink);box(x-2,44,3,2,cyan)
poly('#303d74',82,65,106,63,133,88,110,87,91,78);line(cyan,87,69,109,81,122,83,w=2)
box(47,14,45,14,'#914645');box(49,15,42,8,cream);box(53,12,34,4,gold)
for x in range(53,88,7):box(x,17,4,5,navy)
box(71,3,3,12,ink);poly(red,74,4,97,7,74,11);ring(51,55,24);done('whale',2)
start(22,22);disc(11,11,9,'#c7254c');disc(11,11,7,'#ff7337');disc(11,11,5,gold);disc(10,10,3,cream);done('orb',1)
start(32,26);poly('#b87855',2,6,8,2,22,4,29,6,29,21,25,23,2,21);box(2,5,27,16,'#ffdc7b');box(3,6,25,13,cream);line('#db7040',3,18,15,10,28,18,w=2);line(red,3,6,15,15,28,6,w=2);disc(15,14,3,red);box(14,12,2,2,gold);box(23,6,4,4,'#19afb2');done('mail',2)
start(23,23);poly('#c85524',11,1,14,7,21,9,16,14,17,21,11,18,5,21,6,14,1,9,8,7);poly(gold,11,1,14,7,21,9,15,13,16,19,11,16,6,19,7,13,2,9,9,8);poly(cream,11,2,11,11,4,9,9,8);done('medal',1)
start(20,22);disc(10,8,7,ink);disc(10,8,5,'#b7dbe4');disc(10,8,3,ink);box(2,8,16,12,ink);box(3,9,14,9,'#7b95b4');box(9,11,3,5,ink);done('lock',1)
start(58,24)
for x in range(0,58,14):
    poly(ink,x,22,x+7,1,x+14,22);poly(red,x+2,20,x+7,4,x+12,20);poly('#ffcb78',x+7,5,x+5,16,x+8,13)
box(1,20,56,3,ink);done('thorn')
for name,lo,hi in [('spring','#20a75e','#95f941'),('lift','#2564b2','#53f6ff'),('glass','#ad3d78','#ff91c3')]:
    start(48,22);poly(ink,0,0,47,0,47,14,42,20,5,20,0,15);box(1,2,46,11,lo);box(1,1,46,4,hi);box(4,2,40,1,cream)
    if name=='spring':
        for a in range(4,45,14):line(cream,a,12,a+5,7,a+10,12,w=2)
    elif name=='glass':
        for a in (4,22,34):line(cream,a,1,a+5,7,a+3,10,a+7,15)
    else:
        for a in range(5,42,9):box(a,7,5,3,hi);box(a,14,5,3,cyan)
    done(name)
start(80,24);poly('#d65836',1,21,6,12,20,6,40,3,60,6,74,12,79,21,41,13);poly('#ffca37',4,17,20,7,40,4,60,7,75,17,40,10);line(cream,9,13,22,7,40,5,58,7,70,13,w=2);line(ink,8,17,36,23,72,17);done('wing',1)
start(83,91);disc(41,44,39,(86,218,255,65));d.ellipse((2,5,80,83),outline=cyan,width=3);d.arc((7,10,75,78),190,271,fill=cream,width=2);done('bubble')
start(70,70);disc(35,35,32,'#fff8d5');disc(35,35,29,'#ffe59d');disc(36,34,28,'#fffed2')
for x,y,v in [(21,44,8),(45,17,4),(47,54,6),(29,54,2),(19,31,3)]:disc(x,y,v,'#ffeab1')
done('moon')
# Long silhouettes: fishing village, conifers, workshop district. Horizontal repeat.
for scene in ['city','pines','yard']:
    start(384,110)
    for x in range(0,384,14):
        h=r.randint(20,65);y=109-h
        if scene=='pines':
            for n in range(3):
                a=x+r.randrange(14);b=y+r.randint(-35,18)
                for u in range(4):
                    z=b+u*13;w=8+u*2;poly('#215780',a,z,a-w,z+23,a+w,z+23);poly('#afe8ec',a,z,a-w+1,z+19,a,z+15,a+w-1,z+19)
                box(a-3,b+51,6,60,'#193f69')
        else:
            box(x,y,16,h+2,navy);box(x,y,11,h+2,'#503f6f');box(x+1,y-5,8,6,ink)
            if scene=='city':
                poly('#b6516a',x-3,y,x+6,y-10,x+17,y);line('#ffa463',x-2,y,x+6,y-10,x+9,y-6)
            else:
                box(x+8,y-19,6,24,ink);box(x+9,y-18,3,18,'#a96b72');box(x+7,y-18,8,2,gold)
            for v in range(y+3,107,7):
                for j in (2,8):box(x+j,v,3,3,r.choice([ink,'#ffb447','#ffda89',ink]))
    done(scene)
for k,palette in {'night':['131947','384e99','a480bd','5e79af','182961'],'rain':['102943','27708a','74bdb9','42848f','183053'],'snow':['1f67ac','89cee4','fed8ce','789dda','395787'],'aurora':['141d50','257e92','6fe2c0','518eb2','212458'],'dawn':['51459a','ff8d77','ffd588','ec8585','42306a']}.items():
    start(4,360)
    for y in range(360):
        i=0 if y<127 else 1 if y<226 else 2 if y<237 else 3
        a,b=[0,127,226,237,360][i:i+2];t=(y-a)/(b-a)
        box(0,y,4,1,tuple(int(u*(1-t)+v*t) for u,v in zip(*[ImageColor.getrgb('#'+c) for c in palette[i:i+2]])))
    done(k)
start(340,126)
import math
for x in range(340):
    y=round(75+28*math.sin(x*.025)+10*math.sin(.064*x));h=int(48+22*math.sin(x*.048));s=math.sin(x*math.pi/340)**.65
    for j in range(h):box(x,y-j,1,1,(80,255,191,int((1-j/h)**1.65*r.randrange(115,222)*s)))
done('veil')
# Retain only glyphs used by the campaign, so the application never needs a system Chinese font.
text=' ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789:.-/+!?'
for f in sorted((ROOT/'Levels').glob('*.json')):text+=f.read_text()
for f in sorted((ROOT/'Code').glob('*.cs')):text+=''.join(re.findall(r'"([^"\n]*)"',f.read_text()))
font=ImageFont.truetype('/System/Library/Fonts/STHeiti Medium.ttc',28,index=0)
for ch in sorted(set(text)):
    if ch.isspace() or ch in '{}"\\':continue
    start(32,32);d.text((16,16),ch,font=font,anchor='mm',fill='white');done('g:'+ch)
# Stable shelf packing. Both the frame index and the raw PNG use top-left coordinates.
x=0;y=1026;row=0
for key,s in sorted(items.items(),key=lambda kv: -kv[1].height):
    if x+s.width>2048:x=0;y+=row+2;row=0
    assert y+s.height<=2048, 'Atlas capacity exceeded'
    sheet.paste(s,(x,y));frames.append(dict(id=key,x=x,y=y,w=s.width,h=s.height));x+=s.width+2;row=max(row,s.height)
print(f'{len(frames)} frames, {y+row} / 2048 rows')
sheet.save(ART/'Sky.png',optimize=True)
(ART/'Sky.json').write_text('{"frames":[\n'+',\n'.join('  '+json.dumps(f,ensure_ascii=False,separators=(',',':')) for f in frames)+'\n]}\n')

def sprite(key):
    f = next(row for row in frames if row['id']==key)
    x,y = f['x'],f['y']
    return sheet.crop((x,y,x+f['w'],y+f['h']))

icon=sprite('sky').crop((0,0,224,224)).resize((64,64),Image.Resampling.NEAREST)
icon.alpha_composite(sprite('cloud1').resize((91,28),Image.Resampling.NEAREST),(-13,31))
icon.alpha_composite(sprite('pilot0').resize((116,96),Image.Resampling.NEAREST),(-31,3))
icon.alpha_composite(sprite('star'),(5,5))
icon.convert('RGB').resize((1024,1024),Image.Resampling.NEAREST).save(ART/'AppIcon.png')
