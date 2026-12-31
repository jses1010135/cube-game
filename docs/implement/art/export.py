"""輸出遊戲用的像素圖到 Assets/Art/Pixel（DEC-74）：python3 docs/implement/art/export.py

匯入設定由 ProjectBuilder.cs 的 ImportPixelArt 處理。改圖後重跑即可，檔名不變就不必重建預製物。
"""
import math
import random
import art
from art import (C, DAY, GRN, NIGHT, OUT, RED, ROOT, Image, ImageDraw, bigshachi, eye, lantern, new, outline,
                 roof, samurai, tenshu, town, umbrella, wall, wheel)

DEST = ROOT / 'Assets/Art/Pixel'
GRAY = dict(l=(224, 224, 230), m=(166, 168, 180), d=(104, 106, 124))
BONE = (255, 250, 230)
W, H = 480, 270


def save(name, im):
    im.save(DEST / (name + '.png'))


# ---- 武士 ----
def sway(im, k):
    """頭帶與後襬（圖的左側）逐欄上下擺動，越靠左擺越大。"""
    out = im.copy()
    for x in range(0, 27):
        dy = round(math.sin(k * math.pi / 2 + x * .35) * (27 - x) / 11)
        for y0, y1 in ((23, 36), (44, 57)):
            box = im.crop((x, y0, x + 1, y1))
            if y0 == 23 and x > 20:   # 斗笠邊緣不動
                continue
            if y0 == 44 and im.getpixel((x, 56))[3]:   # 踩在屋頂上的腳不動
                continue
            out.paste((0, 0, 0, 0), (x, y0, x + 1, y1))
            out.paste(box, (x, y0 + dy))
    return out


def wound(light):
    """側劈起手：刀收在身後。"""
    im = samurai('idle')
    d = ImageDraw.Draw(im)
    d.rectangle((47, 28, 71, 42), fill=(0, 0, 0, 0))   # 清掉前方的刀
    d.rectangle((43, 34, 47, 43), fill=(0, 0, 0, 0))
    d.line([(39, 38), (33, 39)], fill=C['kd'], width=6)   # 手臂橫在腰前
    d.line([(39, 38), (33, 39)], fill=C['kl'], width=4)
    d.line([(29, 39), (8, 42)], fill=OUT, width=4)
    d.line([(29, 39), (9, 42)], fill=light['m'], width=2)
    d.line([(28, 38), (9, 41)], fill=light['l'])
    d.rectangle((29, 37, 30, 41), fill=C['gold'])
    d.rectangle((31, 38, 33, 40), fill=C['skin'])
    return im


def hurt():
    """被擊中：身體後仰、手腳甩開、刀還握著。還沒加外框，墜落的各角度轉完再描邊。"""
    im = new(72, 72)
    d = ImageDraw.Draw(im)
    d.line([(36, 27), (42, 22), (47, 23), (51, 18)], fill=C['wh'], width=2)   # 頭帶被甩向前
    d.line([(37, 29), (44, 27), (49, 28)], fill=C['whd'])
    d.line([(33, 36), (24, 40), (17, 37)], fill=C['kd'], width=5)   # 後手
    d.rectangle((14, 35, 17, 38), fill=C['skin'])
    d.polygon([(33, 43), (42, 41), (52, 47), (56, 43), (59, 46), (53, 53), (43, 50)], fill=C['hak'])   # 兩腿往前踢
    d.polygon([(32, 44), (41, 45), (49, 56), (45, 59), (36, 53)], fill=C['hkl'])
    d.rectangle((57, 42, 60, 45), fill=C['obi'])
    d.rectangle((46, 58, 50, 60), fill=C['obi'])
    d.polygon([(25, 33), (36, 30), (43, 42), (31, 45)], fill=C['kim'])
    d.polygon([(25, 33), (28, 32), (34, 44), (31, 45)], fill=C['kd'])
    d.line([(32, 45), (43, 42)], fill=C['obi'], width=3)
    d.polygon([(22, 25), (32, 21), (36, 29), (26, 33)], fill=C['skin'])   # 仰起的臉
    d.line([(31, 24), (33, 26)], fill=OUT)
    d.line([(33, 24), (31, 26)], fill=OUT)
    d.rectangle((33, 28, 34, 29), fill=OUT)
    d.polygon([(11, 30), (16, 15), (18, 14), (36, 18)], fill=C['hat'])   # 斗笠往後掀
    d.polygon([(14, 24), (16, 15), (18, 14), (23, 17)], fill=C['hatl'])
    d.line([(11, 30), (36, 18)], fill=C['hatd'], width=2)
    d.line([(35, 34), (43, 31), (48, 34)], fill=C['kl'], width=4)   # 前手與鬆開的刀
    d.rectangle((47, 33, 50, 36), fill=C['skin'])
    d.line([(50, 34), (66, 26)], fill=C['steel'], width=2)
    d.line([(52, 32), (52, 36)], fill=C['gold'], width=2)
    return im


def tumble(k):
    """每 45 度一張，逆時針（往後翻）。繞身體中心 (36, 38) 轉。"""
    turned = hurt().rotate(45 * k, Image.NEAREST, center=(36, 38))
    return outline(turned)


# ---- 刀光 ----
def crescent(a0, a1, rx, ry, th, c, al):
    l = new(120, 120)
    d = ImageDraw.Draw(l)
    o, i = [], []
    for k in range(41):
        f = k / 40
        a = math.radians(a0 + (a1 - a0) * f)
        w = th * math.sin(math.pi * f ** 1.7) if 0 < f < 1 else 0
        o.append((60 + rx * math.cos(a), 60 + ry * math.sin(a)))
        i.append((60 + (rx - w) * math.cos(a), 60 + (ry - w * ry / rx) * math.sin(a)))
    d.polygon(o + i[::-1], fill=c + (al,))
    return l


def slash(kind, col, frame):
    a0, a1, rx, ry = {'down': (-92, 62, 35, 35), 'up': (92, -62, 35, 35), 'side': (-140, 42, 45, 14)}[kind]
    if frame == 0:
        a1 = a0 + (a1 - a0) * .4
    im = new(120, 120)
    g = 1 if a1 > a0 else -1
    for k in range({0: 0, 1: 3, 2: 2, 3: 1, 4: 0}[frame], 0, -1):
        q = k * 4.5
        lag = g * k * (24 if kind == 'side' else 19)
        im = Image.alpha_composite(im, crescent(a0 - lag * .6, a1 - lag, rx + q, ry + q, [0, 5, 4, 3][k], col['m'], [0, 217, 166, 115][k]))
    for start, th, c in ((0, 11, col['m']), (.25, 5, col['l']), (.5, 2, (255, 250, 240))):
        im = Image.alpha_composite(im, crescent(a0 + (a1 - a0) * start, a1, rx, ry, th, c, 255))
    return im


# ---- 傳送 ----
def ghost(k):
    src = samurai('idle').getchannel('A')
    r = random.Random(4)
    im = new(72, 72)
    for y in range(72):
        for x in range(72):
            if src.getpixel((x, y)) and r.random() < (.85, .5, .22)[k]:
                X, Y = x - r.randrange(0, 1 + k * 6), y - r.randrange(0, 1 + k * 3)
                c = r.choice([(255, 255, 255), (200, 232, 255), (96, 130, 206), (48, 72, 140)])
                if 0 <= X and 0 <= Y:
                    im.putpixel((X, Y), c + (255,))
    return im


def flash(k):
    im = new(84, 84)
    d = ImageDraw.Draw(im)
    long, short = ((22, 16), (38, 24), (30, 10))[k]
    fat = (6, 5, 2)[k]
    for a in range(0, 360, 45):
        q = long if a % 90 == 0 else short
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        d.polygon([(42 + q * ca, 42 + q * sa), (42 - fat * sa, 42 + fat * ca), (42 + fat * sa, 42 - fat * ca)], fill=(215, 240, 255))
    return outline(im, (70, 110, 180))


# ---- 新 BOSS ----
def tengu(c):
    """大天狗：三角外形，尖端朝左，長鼻、羽翼、白眉。"""
    im = new(96, 96)
    d = ImageDraw.Draw(im)
    for f in (1, -1):   # 上下兩片羽翼，羽尖朝後
        for k, (x, y) in enumerate(((72, 6), (83, 11), (90, 20), (92, 30), (88, 39))):
            Y = 48 - f * (48 - y)
            d.polygon([(56, 48 - f * 12), (x - 9, Y), (x, Y), (x - 1, Y + f * 7), (62, 48 + f * 2)], fill=(c['d'], c['m'])[k % 2])
            d.line([(60, 48 - f * 9), (x - 3, Y + f * 2)], fill=c['l'])
    d.polygon([(18, 48), (70, 20), (76, 48), (70, 76)], fill=c['m'])
    d.polygon([(18, 48), (70, 20), (71, 29), (34, 48)], fill=c['l'])
    d.polygon([(18, 48), (70, 76), (71, 68), (36, 50)], fill=c['d'])
    d.polygon([(44, 20), (58, 14), (60, 27), (48, 32)], fill=(44, 40, 58))   # 頭襟
    d.line([(46, 22), (58, 17)], fill=(96, 90, 120))
    d.polygon([(32, 41), (50, 33), (53, 37), (36, 45)], fill=BONE)   # 白眉
    d.ellipse((40, 40, 50, 49), fill=BONE)
    d.rectangle((41, 43, 44, 47), fill=OUT)
    d.polygon([(34, 47), (6, 41), (3, 45), (6, 49), (34, 54)], fill=c['m'])   # 長鼻
    d.line([(33, 48), (7, 42)], fill=c['l'], width=2)
    d.line([(33, 54), (8, 49)], fill=c['d'])
    d.polygon([(36, 58), (55, 57), (52, 63), (42, 63)], fill=OUT)   # 嘴
    for x in (40, 45, 50):
        d.rectangle((x, 58, x + 1, 60), fill=BONE)
    d.polygon([(44, 64), (58, 62), (62, 76), (56, 71), (52, 80), (49, 70)], fill=BONE)   # 白鬚
    return outline(im)


def skeleton(c):
    """骸骨武者：方形外形，兜、骷髏臉、鎧甲。"""
    im = new(96, 96)
    d = ImageDraw.Draw(im)
    for x0, x1 in ((15, 27), (68, 80)):   # 大袖
        d.rectangle((x0, 52, x1, 74), fill=c['m'])
        d.rectangle((x0, 52, x1, 53), fill=c['l'])
        for y in (58, 63, 68, 73):
            d.rectangle((x0, y, x1, y + 1), fill=c['d'])
    d.polygon([(26, 34), (69, 34), (77, 51), (18, 51)], fill=c['m'])   # 錣往外張
    d.rectangle((29, 50, 66, 75), fill=c['m'])
    d.pieslice((23, 14, 72, 56), 180, 360, fill=c['m'])   # 兜鉢
    d.arc((24, 15, 71, 56), 185, 270, fill=c['l'], width=2)
    for x, y in ((34, 20), (41, 17), (48, 16), (55, 17), (62, 20)):
        d.line([(x, y), (48 + (x - 48) * 1.25, 32)], fill=c['d'])
    d.polygon([(40, 24), (28, 14), (24, 4), (34, 10), (46, 20)], fill=C['gold'])   # 前立
    d.polygon([(55, 24), (67, 14), (71, 4), (61, 10), (49, 20)], fill=C['gold'])
    d.rectangle((19, 32, 76, 35), fill=c['d'])
    d.rectangle((19, 32, 76, 32), fill=c['l'])
    for y in (39, 44, 49):   # 錣
        o = (y - 34) // 2
        d.line([(26 - o, y), (29, y)], fill=c['d'])
        d.line([(66, y), (69 + o, y)], fill=c['d'])
    d.rectangle((31, 36, 64, 53), fill=BONE)
    d.rectangle((35, 54, 60, 59), fill=BONE)
    d.rectangle((31, 36, 64, 37), fill=(206, 196, 178))
    for x in (34, 51):
        d.rectangle((x, 40, x + 10, 48), fill=OUT)
        d.rectangle((x + 3, 43, x + 5, 45), fill=c['m'])
    d.polygon([(47, 48), (49, 48), (51, 53), (45, 53)], fill=OUT)
    for x in range(37, 60, 4):
        d.line([(x, 55), (x, 59)], fill=OUT)
    for y in (62, 66, 70):   # 胴
        d.rectangle((29, y, 66, y + 1), fill=c['d'])
        for x in range(32, 65, 6):
            d.point([(x, y - 1), (x + 1, y - 1)], fill=c['l'])
    return outline(im)


# ---- 背景 ----
def strip(w):
    return new(w, H)


def wrap(bg, im, x, y):
    """貼上並在左右邊界繞回，才能無縫重複。"""
    for dx in (-bg.width, 0, bg.width):
        if x + dx < bg.width and x + dx + im.width > 0:
            art.put(bg, im, x + dx, y)


def cloud(p, w, seed, far):
    r = random.Random(seed)
    h = w // 3
    im = new(w + 8, h + 28)
    base = h + 20
    a, b, c = (p['f1'], p['f1'], p['f2']) if far else (p['c1'], p['c2'], p['c3'])
    blobs = [(r.randrange(h // 2, w - h // 2), r.randrange(h // 5, h // 2 + 2)) for _ in range(7 + w // 16)]
    d = ImageDraw.Draw(im)
    for col, dy, s in ((c, 3, 0), (b, 1, 1), (a, -2, 3)):
        for x, q in blobs:
            if q - s > 1:
                d.ellipse((x - q + s, base - q - q + s + dy, x + q - s, base - s + dy), fill=col)
    d.rectangle((0, base + 1, im.width, im.height), fill=(0, 0, 0, 0))
    return im.crop((0, 0, im.width, base + 1))   # 底邊就是圖的下緣


def clouds(p, items, far):
    im = strip(960)
    for seed, (x, bottom, w) in enumerate(items):
        c = cloud(p, w, seed + (40 if far else 7), far)
        wrap(im, c, x, bottom - c.height)
    return im


FAR = [(20, 150, 70), (150, 118, 54), (260, 166, 84), (400, 130, 60), (520, 158, 76), (640, 112, 50), (730, 170, 90), (872, 136, 64)]
NEAR = [(0, 68, 96), (214, 62, 84), (430, 70, 100), (640, 60, 78), (800, 69, 98),
        (60, 274, 130), (330, 278, 150), (590, 272, 120), (780, 280, 156)]


def mountains(p):
    im = strip(W)
    ImageDraw.Draw(im).polygon([(0, 218), (40, 212), (90, 220), (150, 204), (220, 218), (290, 206), (360, 220), (430, 208), (480, 218), (480, 270), (0, 270)], fill=p['far'])
    return im


def town_strip(p):
    """每排從 0 開始、寬度補到剛好 960，左右相接。"""
    im = strip(960)
    r = random.Random(4)
    for row, (by, sc) in enumerate(((232, .8), (244, 1), (258, 1.25))):
        x, first = -10 * row, -10 * row
        while x < 960 + first:
            hw = int(r.randrange(15, 28) * sc)
            left = 960 + first - x
            if left < 2 * hw + 30 * sc:
                hw = max(6, round(left / 2))
            h = int(r.randrange(8, 11) * sc)
            y = by - r.randrange(5)
            house = strip(2 * hw + 20)
            d = ImageDraw.Draw(house)
            d.rectangle((13, y + h, 2 * hw + 7, H), fill=p['wall'] if row else p['wd'])
            for q in range(17, 2 * hw + 3, 8):
                d.rectangle((q, y + h + 4, q + 3, y + h + 7), fill=p['win'])
            roof(d, 10 + hw, y, hw, h, p, 3)
            wrap(im, house, x - 10, 0)
            x += 2 * hw
    return im


def stars():
    im = strip(W)
    d = ImageDraw.Draw(im)
    r = random.Random(5)
    for _ in range(70):
        d.point((r.randrange(W), r.randrange(30, 190)), fill=r.choice([(255, 255, 255), (150, 166, 220)]))
    for x, y in ((60, 60), (300, 52), (196, 84), (452, 120)):
        d.line([(x - 2, y), (x + 2, y)], fill='white')
        d.line([(x, y - 2), (x, y + 2)], fill='white')
    return im


def sky(p):
    im = strip(W)
    d = ImageDraw.Draw(im)
    hs = [0, 62, 116, 164, 206, 270]
    for k, c in enumerate(p['sky']):
        d.rectangle((0, hs[k], W, hs[k + 1]), fill=c)
        if k:
            for y, st in ((hs[k] - 1, 2), (hs[k] - 3, 4)):
                for x in range((y // 2) % 2 * st // 2, W, st):
                    d.point((x, y), fill=c)
    return im


def sun():
    im = new(44, 44)
    d = ImageDraw.Draw(im)
    d.ellipse((6, 6, 38, 38), fill=(255, 244, 190))
    d.ellipse((10, 10, 34, 34), fill=(255, 252, 230))
    return im


def moon():
    im = new(44, 44)
    d = ImageDraw.Draw(im)
    d.ellipse((1, 1, 43, 43), fill=(250, 240, 200))
    d.ellipse((5, 1, 43, 39), fill=(255, 250, 226))
    for x, y, q in ((13, 17, 4), (27, 27, 3), (25, 11, 2)):
        d.ellipse((x - q, y - q, x + q, y + q), fill=(232, 218, 176))
    return im


def big_roof():
    """開場的大屋頂。圖寬 320，圖上 x＝畫面 x＋32；屋脊上緣在圖上 y 42。"""
    p, top, o = DAY, 46, 32
    im = new(320, 120)
    d = ImageDraw.Draw(im)
    poly = [(30 + o, top), (226 + o, top), (262 + o, top + 50), (284 + o, top + 66), (284 + o, 119), (-28 + o, 119), (-28 + o, top + 66), (-6 + o, top + 50)]
    d.polygon(poly, fill=p['tile'])
    mask = im.getchannel('A')
    for k in range(-8, 66):
        x = 6 + k * 5
        d.line([(128 + o + (x - 128) * .8, top + 3), (128 + o + (x - 128) * 1.35, 120)], fill=p['td'])
    for y in (top + 18, top + 38, top + 60):
        d.line([(0, y), (320, y)], fill=p['tl'])
        d.line([(0, y + 1), (320, y + 1)], fill=p['td'])
    im.putalpha(Image.composite(im.getchannel('A'), Image.new('L', im.size, 0), mask))
    im = outline(im, p['td'])
    d = ImageDraw.Draw(im)
    d.rectangle((26 + o, top - 4, 230 + o, top + 2), fill=p['tl'])
    d.rectangle((26 + o, top + 2, 230 + o, top + 3), fill=p['td'])
    d.line([(26 + o, top - 4), (230 + o, top - 4)], fill=(150, 168, 200))
    art.put(im, bigshachi(1), 24 + o, top - 36)
    art.put(im, bigshachi(-1), 206 + o, top - 36)
    return im


def heal_ring(k):
    """回血光環：橢圓環由腳往頭升起。後半圈被身體擋住，看起來是繞著人。顏色比綠色刀光淺，外加白色亮邊。"""
    im = new(72, 72)
    y = 62 - k * 8
    fade = 255 if k < 5 else (190, 110)[k - 5]
    mint, white = (110, 245, 160, fade), (235, 255, 240, fade)
    box = (10, y - 7, 62, y + 7)
    back, front = new(72, 72), new(72, 72)
    for l, a0, a1 in ((back, 180, 360), (front, 0, 180)):
        d = ImageDraw.Draw(l)
        d.arc(box, a0, a1, fill=mint, width=3)
        d.arc((11, y - 6, 61, y + 6), a0, a1, fill=white, width=1)
    body = samurai('idle', air=True).getchannel('A')
    back.paste((0, 0, 0, 0), (0, 0), body)
    im.alpha_composite(back)
    im.alpha_composite(front)
    d = ImageDraw.Draw(im)
    for x, dy in ((13, 14), (57, 20), (24, 24)):  # 光點跟在環下面
        if 4 < y + dy < 68:
            d.rectangle((x, y + dy - 1, x, y + dy + 1), fill=mint)
            d.rectangle((x - 1, y + dy, x + 1, y + dy), fill=mint)
    return outline(im, (24, 92, 70)) if k < 5 else im


def heart():
    im = new(9, 9)
    for y, row in enumerate(('.##...##.', '####.####', '#########', '#########', '#########', '.#######.', '..#####..', '...###...', '....#....')):
        for x, c in enumerate(row):
            if c == '#':
                im.putpixel((x, y), (255, 255, 255, 255))
    return im


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    for k in range(4):
        save(f'ronin_idle_{k}', sway(samurai('idle', air=False), k))
        save(f'ronin_air_{k}', sway(samurai('idle'), k))
    for k in range(8):
        save(f'ronin_fall_{k}', tumble(k))
    for cn, c in (('red', RED), ('green', GRN)):
        for kind, start in (('down', 'up'), ('up', 'down'), ('side', None)):
            save(f'ronin_{kind}_0_{cn}', samurai(start, c) if start else wound(c))
            save(f'ronin_{kind}_1_{cn}', samurai(kind, c))
            for f in range(5):
                save(f'slash_{kind}_{cn}_{f}', slash(kind, c, f))
        for n, fn in (('lantern', lantern), ('umbrella', umbrella), ('wall', wall)):
            save(f'{n}_{cn}', fn(c))
    for cn, c in (('gray', GRAY), ('red', RED), ('green', GRN)):
        for n, fn in (('wheel', wheel), ('tengu', tengu), ('skeleton', skeleton)):
            save(f'{n}_{cn}', fn(c))
    for k in range(3):
        save(f'teleport_ghost_{k}', ghost(k))
        save(f'teleport_flash_{k}', flash(k))
    for tn, p in (('day', DAY), ('night', NIGHT)):
        save(f'sky_{tn}', sky(p))
        save(f'mountains_{tn}', mountains(p))
        save(f'clouds_far_{tn}', clouds(p, FAR, True))
        save(f'castle_{tn}', tenshu(p))
        save(f'town_{tn}', town_strip(p))
        save(f'clouds_near_{tn}', clouds(p, NEAR, False))
    save('stars', stars())
    save('sun', sun())
    save('moon', moon())
    save('roof', big_roof())
    save('heart', heart())
    for k in range(7):
        save(f'heal_ring_{k}', heal_ring(k))
    save('white', Image.new('RGBA', (1, 1), 'white'))


if __name__ == '__main__':
    main()
