"""產生 docs/spec/images 的四張參考圖：python3 docs/implement/art/shots.py"""
from art import *
OUT_DIR=ROOT/'docs/spec/images'
# 1 開始畫面
bg,p=scene(castle=None,seed=2); near(bg,p,2)
put(bg,tenshu(p),318,120)
top=196
rf=new(); d=ImageDraw.Draw(rf); poly=[(30,top),(226,top),(262,246),(284,262),(284,270),(0,270),(0,258),(6,246)]
d.polygon(poly,fill=p['tile']); m=rf.getchannel('A')
for k in range(0,58): x=6+k*5; d.line([(128+(x-128)*.8,top+3),(128+(x-128)*1.35,270)],fill=p['td'])
for y in(214,234,256): d.line([(0,y),(300,y)],fill=p['tl']); d.line([(0,y+1),(300,y+1)],fill=p['td'])
rf.putalpha(Image.composite(rf.getchannel('A'),Image.new('L',(W,H),0),m)); bg.alpha_composite(outline(rf,p['td'])); d=ImageDraw.Draw(bg)
d.rectangle((26,top-4,230,top+2),fill=p['tl']); d.rectangle((26,top+2,230,top+3),fill=p['td']); d.line([(26,top-4),(230,top-4)],fill=(150,168,200))
put(bg,bigshachi(1),24,top-36); put(bg,bigshachi(-1),206,top-36)
bg.alpha_composite(Image.new('RGBA',(W,H),(10,12,34,140)))
sm=samurai('idle',air=False); dim=Image.new('RGBA',sm.size,(10,12,34,45)); dim.putalpha(sm.getchannel('A').point(lambda v:45 if v else 0)); sm=Image.alpha_composite(sm,dim); put(bg,sm,125-36,top-4-59)
d=ImageDraw.Draw(bg); d.rectangle((10,8,56,28),fill=(58,62,92),outline=(170,180,216)); text(bg,'設定',33,18,12,shadow=None)
text(bg,'飛行武士',270,72,32,(255,240,196)); text(bg,'最高分 128',270,104,12)
text(bg,'按任意處開始遊戲',240,236,16,(255,255,255))
big(bg).save(OUT_DIR/'pixel-start.png')
# 2 白天對局
bg,p=scene(seed=1); near(bg,p); windlines(bg,p,18,3)
fighter(bg,125,180,'down','down',RED); put(bg,lantern(RED),164,160); put(bg,umbrella(GRN),262,90); put(bg,wall(RED),352,160); put(bg,lantern(GRN),436,90)
hud(bg,86,860,128); pad(bg); big(bg).save(OUT_DIR/'pixel-day.png')
# 3 黑夜 BOSS
bg,p=scene(True,seed=1); near(bg,p); windlines(bg,p,24,7)
put(bg,wheel(GRN),232-48,180-48); fighter(bg,125,180,'side','side',GRN)
hud(bg,100,1000,128,2); pad(bg); big(bg).save(OUT_DIR/'pixel-boss.png')
# 4 動作表
sh=new(W,H); sh.paste(sky(DAY,False)); d=ImageDraw.Draw(sh); d.rectangle((0,0,W,H),fill=(126,188,240))
for i,(ps,k,n) in enumerate((('down','down','直劈 ↓'),('up','up','豎劈 ↑'),('side','side','側劈 →'))):
    for j,c in enumerate((RED,GRN)): fighter(sh,60+i*112,70+j*112,ps,k,c)
    text(sh,n,68+i*112,14,16)
teleport(sh,408,190,84); put(sh,samurai('idle'),408-36,84-38); text(sh,'換高 傳送',408,14,16); text(sh,'新位置',408,128,12); text(sh,'原位置殘影',408,232,12)
big(sh).save(OUT_DIR/'pixel-moves.png')
