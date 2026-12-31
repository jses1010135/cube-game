"""像素風參考圖的畫圖函式（DEC-74）。1 個圖上像素＝1 個像素點。需要 Pillow。"""
import math,random
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
W,H=480,270; OUT=(24,22,38)
ROOT=Path(__file__).resolve().parents[3]
FONT=str(ROOT/'Assets/Resources/Fonts/NotoSansTC-Regular.otf')
def new(w=W,h=H): return Image.new('RGBA',(w,h),(0,0,0,0))
def outline(im,c=OUT):
    a=im.getchannel('A').point(lambda v:255 if v>127 else 0); o=new(*im.size); s=Image.new('RGBA',im.size,c+(255,))
    for d in((1,0),(-1,0),(0,1),(0,-1)):
        t=new(*im.size); t.paste(s,d,a); o=Image.alpha_composite(o,t)
    return Image.alpha_composite(o,im)
def put(bg,im,x,y): bg.alpha_composite(im,(int(x),int(y))) if x>=0 and y>=0 else bg.alpha_composite(im.crop((max(0,-int(x)),max(0,-int(y)),im.width,im.height)),(max(0,int(x)),max(0,int(y))))
def text(bg,s,x,y,size=12,fill=(245,245,245),anchor='mm',shadow=OUT):
    d=ImageDraw.Draw(bg); d.fontmode='1'; f=ImageFont.truetype(FONT,size)
    if shadow:
        for dx,dy in((1,0),(-1,0),(0,1),(0,-1),(1,1)): d.text((x+dx,y+dy),s,font=f,fill=shadow,anchor=anchor)
    d.text((x,y),s,font=f,fill=fill,anchor=anchor)
RED=dict(l=(255,150,130),m=(226,59,59),d=(150,28,48)); GRN=dict(l=(150,235,140),m=(46,155,74),d=(18,92,62))
C=dict(hat=(228,186,92),hatl=(250,222,140),hatd=(170,120,52),skin=(240,196,152),skd=(200,146,110),kim=(66,96,176),kl=(104,140,216),kd=(40,56,116),hak=(52,54,82),hkl=(78,82,116),obi=(236,226,204),wh=(240,244,250),whd=(178,190,214),steel=(232,238,246),gold=(240,196,70))
def samurai(pose='idle',light=None,air=True):
    """72x72，身體中心在 (36,38)，朝右。"""
    im=new(72,72); d=ImageDraw.Draw(im)
    # 頭帶尾與衣襬往左飄
    d.line([(29,27),(24,25),(19,27),(14,24)],fill=C['wh'],width=2); d.line([(29,29),(24,30),(18,32)],fill=C['whd'],width=1)
    if air:
        d.polygon([(30,43),(41,43),(40,49),(33,53),(24,54),(17,51),(24,48)],fill=C['hak']); d.polygon([(37,44),(43,43),(47,49),(43,52),(37,49)],fill=C['hkl'])
        d.line([(20,51),(27,51),(33,48)],fill=C['hkl']); d.rectangle((14,51,17,53),fill=C['obi']); d.rectangle((44,51,48,52),fill=C['obi'])
    else:
        d.polygon([(29,43),(42,43),(46,56),(37,56),(36,48),(33,56),(23,56)],fill=C['hak']); d.line([(31,45),(27,55)],fill=C['hkl']); d.line([(40,45),(43,55)],fill=C['hkl'])
        d.rectangle((23,57,31,58),fill=C['obi']); d.rectangle((38,57,46,58),fill=C['obi'])
    d.polygon([(30,32),(41,32),(43,43),(28,43)],fill=C['kim']); d.polygon([(30,32),(33,32),(31,43),(28,43)],fill=C['kd']); d.line([(37,32),(39,37),(37,42)],fill=C['obi'])
    d.rectangle((28,41,43,43),fill=C['obi']); d.point([(41,42),(42,42)],fill=C['whd'])
    d.rectangle((31,24,42,31),fill=C['skin']); d.rectangle((31,24,33,31),fill=C['skd']); d.rectangle((38,26,43,27),fill=OUT); d.point((42,30),fill=C['skd'])
    d.polygon([(22,24),(36,14),(38,14),(51,24)],fill=C['hat']); d.polygon([(29,20),(36,14),(38,14),(39,20)],fill=C['hatl']); d.rectangle((21,24,52,25),fill=C['hatd']); d.line([(26,22),(48,22)],fill=C['hatd'])
    col=light['m'] if light else C['steel']; hi=light['l'] if light else (255,255,255)
    P={'idle':((37,37),(44,41),(62,30)),'up':((38,35),(44,28),(56,10)),'down':((38,37),(46,44),(59,59)),'side':((38,37),(48,38),(69,37))}[pose]
    s,h,t=P
    d.line([s,h],fill=C['kd'],width=6); d.line([s,h],fill=C['kl'],width=4)
    d.rectangle((h[0]-1,h[1]-1,h[0]+1,h[1]+1),fill=C['skin'])
    n=math.hypot(t[0]-h[0],t[1]-h[1]); u=((t[0]-h[0])/n,(t[1]-h[1])/n); g=(h[0]+u[0]*2,h[1]+u[1]*2)
    d.line([(h[0]-u[0]*4,h[1]-u[1]*4),h],fill=(60,44,60),width=2); d.line([g,t],fill=col,width=2)
    d.line([(g[0]-u[1]*2,g[1]+u[0]*2),(g[0]+u[1]*2,g[1]-u[0]*2)],fill=C['gold'],width=2); d.line([(g[0]+u[0]*3,g[1]+u[1]*3),t],fill=hi,width=1)
    return outline(im)
def slash(kind,col):
    """96x96，中心 (48,48) 對齊身體中心。前緣最亮，殘影依序變淡變細。"""
    im=new(120,120); cx,cy=60,60
    def cres(a0,a1,rx,ry,th,c,al,lead):
        l=new(120,120); d=ImageDraw.Draw(l); N=40; o=[];i=[]
        for k in range(N+1):
            f=k/N; a=math.radians(a0+(a1-a0)*f); w=th*math.sin(math.pi*min(1,f**(1.7 if lead else .6)))if 0<f<1 else 0
            o.append((cx+rx*math.cos(a),cy+ry*math.sin(a))); i.append((cx+(rx-w)*math.cos(a),cy+(ry-w*ry/rx)*math.sin(a)))
        d.polygon(o+i[::-1],fill=c+(al,)); return l
    # 三道分開的弧光殘影（先畫舊的），再畫主弧
    a0,a1,rx,ry={'down':(-92,62,35,35),'up':(92,-62,35,35),'side':(-140,42,45,14)}[kind]; g=1 if a1>a0 else -1
    for k in(3,2,1):
        q=k*4.5; lag=g*k*(19 if kind!='side' else 24); im=Image.alpha_composite(im,cres(a0-lag*.6,a1-lag,rx+q,ry+q*(1 if kind!='side' else .95),[0,5,4,3][k],col['m'],[0,215,160,110][k],True))
    im=Image.alpha_composite(im,cres(a0,a1,rx,ry,11,col['m'],255,True)); im=Image.alpha_composite(im,cres(a0+(a1-a0)*.25,a1,rx,ry,5,col['l'],255,True)); im=Image.alpha_composite(im,cres(a0+(a1-a0)*.5,a1,rx,ry,2,(255,250,240),255,True))
    return im
def eye(d,x,y,r=3):
    d.ellipse((x-r,y-r,x+r,y+r),fill=(255,250,230)); d.rectangle((x-r+1,y-1,x-r+2,y+1),fill=OUT)
def lantern(c):
    im=new(40,40); d=ImageDraw.Draw(im); d.ellipse((9,9,31,31),fill=c['m']); d.ellipse((9,9,31,31),outline=c['d']); d.chord((11,10,27,24),150,300,fill=c['l'])
    for y in(14,19,24): d.line([(11,y),(30,y)],fill=c['d'])
    d.rectangle((15,6,25,9),fill=(70,58,72)); d.rectangle((15,31,25,33),fill=(70,58,72)); eye(d,16,17); d.rectangle((11,23,22,27),fill=OUT); d.point([(13,23),(17,23),(21,23)],fill='white')
    d.polygon([(13,26),(18,26),(15,33),(11,34)],fill=c['l']); return outline(im)
def umbrella(c):
    im=new(40,40); d=ImageDraw.Draw(im); d.polygon([(6,20),(30,7),(30,33)],fill=c['m']); d.polygon([(6,20),(30,7),(30,15)],fill=c['l'])
    for y in(13,20,27): d.line([(6,20),(30,y)],fill=c['d'])
    d.line([(30,7),(30,33)],fill=c['d'],width=2); d.rectangle((31,19,37,21),fill=(120,84,60)); eye(d,20,18); d.rectangle((17,24,23,26),fill=OUT); return outline(im)
def wall(c):
    im=new(40,40); d=ImageDraw.Draw(im); d.rectangle((9,9,31,31),fill=c['m']); d.rectangle((9,9,31,11),fill=c['l'])
    for y in(16,23,30): d.line([(9,y),(31,y)],fill=c['d'])
    for x,y in((16,12),(25,12),(12,24),(21,24),(28,17)): d.line([(x,y),(x,y+5)],fill=c['d'])
    eye(d,15,18); eye(d,24,18); d.rectangle((13,25,25,27),fill=OUT); return outline(im)
def wheel(c):
    im=new(96,96); d=ImageDraw.Draw(im); m=48; rnd=random.Random(3)
    for k in range(18):
        a=math.radians(k*20); r=29+rnd.choice((3,6,9)); p=[(m+27*math.cos(a-.16),m+27*math.sin(a-.16)),(m+r*math.cos(a+.22),m+r*math.sin(a+.22)),(m+27*math.cos(a+.16),m+27*math.sin(a+.16))]; d.polygon(p,fill=c['l'])
    d.ellipse((21,21,75,75),fill=c['d']); d.ellipse((23,23,73,73),fill=c['m'])
    for k in range(12):
        a=math.radians(k*30+8); d.line([(m+15*math.cos(a),m+15*math.sin(a)),(m+24*math.cos(a),m+24*math.sin(a))],fill=c['d'],width=3)
    d.arc((25,25,71,71),180,290,fill=c['l'],width=2); d.ellipse((30,30,66,66),fill=c['d']); d.ellipse((32,32,64,64),fill=c['m'])
    d.polygon([(34,39),(44,43),(44,45),(34,43)],fill=OUT); d.polygon([(61,39),(51,43),(51,45),(61,43)],fill=OUT); eye(d,40,46,3); eye(d,55,46,3); d.rectangle((46,48,48,51),fill=c['d'])
    d.rectangle((36,53,59,60),fill=OUT)
    for x in range(37,59,4): d.rectangle((x,53,x+1,55),fill=(255,250,230)); d.rectangle((x+2,58,x+3,60),fill=(255,250,230))
    return outline(im)
# ---- 背景 ----
DAY=dict(sky=[(74,144,220),(98,166,232),(126,188,240),(160,210,246),(196,228,248)],c1=(255,255,255),c2=(222,236,250),c3=(180,206,236),f1=(214,234,250),f2=(190,218,244),wall=(240,236,224),wd=(204,200,200),tile=(84,100,132),tl=(118,136,168),td=(56,68,98),win=(70,72,92),far=(136,170,210),stone=(150,150,160),sd=(116,116,130),line=(255,255,255))
NIGHT=dict(sky=[(14,16,44),(20,24,60),(28,34,78),(38,48,98),(54,66,120)],c1=(120,134,186),c2=(88,100,154),c3=(62,72,122),f1=(52,62,114),f2=(44,54,102),wall=(128,132,166),wd=(94,98,136),tile=(42,48,82),tl=(66,76,118),td=(26,30,58),win=(255,206,96),far=(34,42,86),stone=(70,74,108),sd=(52,56,88),line=(170,190,240))
def sky(p,night):
    im=new(); d=ImageDraw.Draw(im); n=len(p['sky']); hs=[0,62,116,164,206,270]
    for k in range(n):
        d.rectangle((0,hs[k],W,hs[k+1]),fill=p['sky'][k])
        if k:   # 交界用網點過渡
            for y,st in((hs[k]-1,2),(hs[k]-3,4)):
                for x in range((y//2)%2*st//2,W,st): d.point((x,y),fill=p['sky'][k])
    if night:
        r=random.Random(5)
        for _ in range(70):
            x,y=r.randrange(W),r.randrange(30,190); d.point((x,y),fill=r.choice([(255,255,255),(150,166,220)]))
        for x,y in((60,60),(300,52),(196,84),(452,120)): d.line([(x-2,y),(x+2,y)],fill='white'); d.line([(x,y-2),(x,y+2)],fill='white')
        d.ellipse((376,40,418,82),fill=(250,240,200)); d.ellipse((380,40,418,78),fill=(255,250,226))
        for x,y,q in((388,56,4),(402,66,3),(400,50,2)): d.ellipse((x-q,y-q,x+q,y+q),fill=(232,218,176))
    else: d.ellipse((384,42,416,74),fill=(255,244,190)); d.ellipse((388,46,412,70),fill=(255,252,230))
    return im
def cloud(p,w,seed,far=False):
    r=random.Random(seed); h=w//3; im=new(w+8,h+8); a,b,c=(p['f1'],p['f1'],p['f2']) if far else (p['c1'],p['c2'],p['c3'])
    bl=[(r.randrange(h//2,w-h//2),r.randrange(h//5,h//2+2)) for _ in range(7+w//16)]
    for col,dy,s in((c,3,0),(b,1,1),(a,-2,3)):
        d=ImageDraw.Draw(im)
        for x,q in bl:
            q2=q-s
            if q2>1: d.ellipse((x-q2,h-q-q2+dy,x+q2,h-q+q2+dy),fill=col)
    d=ImageDraw.Draw(im); d.rectangle((0,h+1,w+8,h+8),fill=(0,0,0,0)); return im
def roof(d,cx,y,hw,h,p,over=6):
    """一層入母屋屋頂：上緣窄、簷口寬並上翹。"""
    tw=int(hw*.62); d.polygon([(cx-tw,y),(cx+tw,y),(cx+hw-4,y+h-2),(cx+hw+over,y+h-5),(cx+hw+over,y+h-2),(cx+hw-2,y+h+1),(cx-hw+2,y+h+1),(cx-hw-over,y+h-2),(cx-hw-over,y+h-5),(cx-hw+4,y+h-2)],fill=p['tile'])
    for k in range(-hw+3,hw-2,4):
        d.line([(cx+k*tw/hw,y+1),(cx+k,y+h-1)],fill=p['td'])
    d.line([(cx-tw,y),(cx+tw,y)],fill=p['tl'],width=2); d.line([(cx-hw+2,y+h),(cx+hw-2,y+h)],fill=p['tl'])
def gable(d,cx,y,w,h,p):
    d.polygon([(cx,y),(cx-w,y+h),(cx+w,y+h)],fill=p['tl']); d.polygon([(cx,y+3),(cx-w+4,y+h),(cx+w-4,y+h)],fill=p['wall']); d.rectangle((cx-1,y+h-4,cx+1,y+h-2),fill=C['gold'])
def shachi(d,x,y,f=1):
    d.polygon([(x,y),(x+4*f,y),(x+5*f,y-4),(x+2*f,y-7),(x+3*f,y-10),(x-1*f,y-9),(x-1*f,y-4)],fill=C['gold']); d.point((x+3*f,y-2),fill=OUT)
def bigshachi(f):
    im=new(26,34); d=ImageDraw.Draw(im); g,gl,gd=C['gold'],(255,232,140),(180,128,40)
    d.polygon([(6,32),(17,32),(19,26),(16,20),(13,14),(15,8),(21,3),(14,4),(11,1),(10,7),(6,4),(8,11),(6,18),(5,26)],fill=g); d.line([(7,28),(8,19),(11,12)],fill=gl,width=2)
    for y in(17,21,25): d.line([(11,y),(16,y+1)],fill=gd)
    d.polygon([(16,22),(22,20),(18,26)],fill=gd); d.rectangle((14,28,15,29),fill=OUT); d.line([(12,31),(18,31)],fill=gd)
    im=outline(im); return im if f>0 else im.transpose(Image.FLIP_LEFT_RIGHT)
def tenshu(p,s=1.0):
    im=new(190,190); d=ImageDraw.Draw(im); cx=95; y=14; hw=26
    for lv in range(4):
        h=[17,14,14,15][lv]; roof(d,cx,y,hw,h,p); 
        if lv==0: shachi(d,cx-15,y,-1); shachi(d,cx+15,y,1); gable(d,cx,y+2,10,13,p)
        if lv==2: gable(d,cx-16,y-3,13,15,p); gable(d,cx+16,y-3,13,15,p)
        ww=hw-3; wy=y+h+2; wh=[15,14,17,16][lv]; d.rectangle((cx-ww,wy,cx+ww,wy+wh),fill=p['wall']); d.rectangle((cx-ww,wy,cx+ww,wy+2),fill=p['wd']); d.rectangle((cx-ww,wy,cx-ww+3,wy+wh),fill=p['wd'])
        for x in range(cx-ww+7,cx+ww-5,9): d.rectangle((x,wy+5,x+3,wy+10),fill=p['win'])
        y=wy+wh-2; hw+=13
    d.polygon([(cx-hw+10,y+2),(cx+hw-10,y+2),(cx+hw+2,190),(cx-hw-2,190)],fill=p['stone']); r=random.Random(2)
    for yy in range(int(y)+6,190,7):
        d.line([(cx-hw+8,yy),(cx+hw-8,yy)],fill=p['sd'])
        for _ in range(9): x=r.randrange(cx-hw+10,cx+hw-10); d.line([(x,yy),(x,yy+6)],fill=p['sd'])
    return outline(im,p['td'])
def town(p,seed):
    im=new(); d=ImageDraw.Draw(im); r=random.Random(seed)
    for row,(by,sc) in enumerate(((232,.8),(244,1),(258,1.25))):
        x=-20-r.randrange(20)
        while x<W+30:
            hw=int(r.randrange(15,28)*sc); h=int(r.randrange(8,11)*sc); y=by-r.randrange(5); d.rectangle((x+3,y+h,x+2*hw-3,H),fill=p['wall'] if row else p['wd'])
            for q in range(x+7,x+2*hw-7,8): d.rectangle((q,y+h+4,q+3,y+h+7),fill=p['win'])
            roof(d,x+hw,y,hw,h,p,3); x+=2*hw+r.randrange(-6,5)
    return im
def scene(night=False,wind=16,seed=1,castle=(300,150)):
    p=NIGHT if night else DAY; bg=sky(p,night); r=random.Random(seed)
    d=ImageDraw.Draw(bg); d.polygon([(0,226),(40,212),(90,220),(150,204),(220,218),(290,206),(360,220),(430,208),(480,218),(480,270),(0,270)],fill=p['far'])
    for x,y,w in((20,120,70),(150,92,54),(260,132,84),(400,104,60)): put(bg,cloud(p,w,x+seed,True),x,y)
    if castle: put(bg,tenshu(p),*castle)
    bg.alpha_composite(town(p,seed+3))
    return bg,p
def near(bg,p,seed=1):
    for x,y,w,s in((-24,34,110,1),(214,30,92,2),(410,36,100,3),(60,232,150,4),(330,236,170,5)): put(bg,cloud(p,w,s+seed*10),x,y)
def windlines(bg,p,n,seed=1):
    l=new(); d=ImageDraw.Draw(l); r=random.Random(seed)
    for _ in range(n):
        x,y,w=r.randrange(-20,W),r.randrange(34,224),r.randrange(24,80); d.line([(x,y),(x+w,y)],fill=p['line']+(150,)); d.line([(x+w//3,y+1),(x+w*2//3,y+1)],fill=p['line']+(80,))
    bg.alpha_composite(l)
def hud(bg,score,m,best,lives=3):
    d=ImageDraw.Draw(bg); d.rectangle((0,0,W,27),fill=(28,28,40)); d.line([(0,27),(W,27)],fill=C['gold']); d.line([(0,28),(W,28)],fill=OUT)
    d.rectangle((10,6,46,22),fill=(58,62,92),outline=(150,160,200)); text(bg,'暫停',28,14,12,shadow=None)
    text(bg,f'分數 {score}',190,14,12,(255,236,170)); text(bg,f'{m} m',246,14,12); text(bg,f'最高分 {best}',306,14,12)
    for k in range(3):
        x=430+k*14; d.polygon([(x,11),(x+2,9),(x+4,11),(x+6,9),(x+8,11),(x+8,14),(x+4,18),(x,14)],fill=(250,250,255) if k<lives else (70,72,90))
def pad(bg):
    d=ImageDraw.Draw(bg); l=new(); q=ImageDraw.Draw(l)
    for (x,y,w,h),t,c in(((10,100,46,90),'換高',(230,234,245)),((372,190,46,42),'紅',RED['l']),((424,190,46,42),'綠',GRN['l'])):
        q.rectangle((x,y,x+w,y+h),fill=(28,28,40,120),outline=c+(255,)); q.rectangle((x+1,y+1,x+w-1,y+h-1),outline=OUT+(160,))
    bg.alpha_composite(l); text(bg,'換高',33,145,12); text(bg,'紅',395,211,16,RED['l']); text(bg,'綠',447,211,16,GRN['l'])
def fighter(bg,x,y,pose,kind,col):
    if kind: put(bg,slash(kind,col),x-60,y-60)
    put(bg,samurai(pose,col),x-36,y-38)
def teleport(bg,x,y0,y1):
    g=samurai('idle').getchannel('A'); r=random.Random(4); l=new(); 
    for yy in range(72):
        for xx in range(72):
            if g.getpixel((xx,yy))>0 and r.random()<(.75 if xx>30 else .5): 
                X=x-36+xx-(0 if xx>34 else r.randrange(0,9)); Y=y0-38+yy
                if 0<=X<W and 0<=Y<H: l.putpixel((X,Y),r.choice([(255,255,255,255),(200,232,255,255),(96,130,206,255),(48,72,140,255)]))
    bg.alpha_composite(l)
    s=new(); d=ImageDraw.Draw(s)
    for a in range(0,360,45):
        q=30 if a%90==0 else 20; ca,sa=math.cos(math.radians(a)),math.sin(math.radians(a)); d.polygon([(x+q*ca,y1+q*sa),(x-4*sa,y1+4*ca),(x+4*sa,y1-4*ca)],fill=(215,240,255,255))
    bg.alpha_composite(outline(s,(70,110,180)))
def big(im,n=4): return im.convert('RGB').resize((im.width*n,im.height*n),Image.NEAREST)
