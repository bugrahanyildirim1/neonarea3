from PIL import Image, ImageDraw, ImageFont, ImageFilter
import math
W, H = 1280, 720
F = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
FB = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
fs = max(14, H//30)
def font(sz, bold=False): return ImageFont.truetype(FB if bold else F, sz)
def c(r, g, b, a=1.0): return (int(r*255), int(g*255), int(b*255), int(a*255))
BG = c(.03, .035, .07); FLOOR = c(.08, .09, .15); WALL = c(.3, .5, 1)
PCOL = c(.3, .9, 1); ECOL = c(1, .35, .4)
ORTHO = max(5.2, (8.5+.8)/(W/H)); PPU = H/(2*ORTHO)
def wp(x, y): return (W/2 + x*PPU, H/2 - y*PPU)
def text_c(d, y, s, f, col):
    w = d.textlength(s, font=f); d.text(((W-w)/2, y), s, font=f, fill=col)

def arena(img):
    d = ImageDraw.Draw(img, "RGBA")
    d.rectangle([0, 0, W, H], fill=BG)
    x0, y0 = wp(-8.5, 4.5); x1, y1 = wp(8.5, -4.5)
    d.rectangle([x0, y0, x1, y1], fill=FLOOR)
    t = .15*PPU/2
    d.rectangle([x0-t, y0-t, x1+t, y0+t], fill=WALL); d.rectangle([x0-t, y1-t, x1+t, y1+t], fill=WALL)
    d.rectangle([x0-t, y0-t, x0+t, y1+t], fill=WALL); d.rectangle([x1-t, y0-t, x1+t, y1+t], fill=WALL)
    return d

def glow(img, pos, r, col):
    g = Image.new("RGBA", img.size, (0, 0, 0, 0)); gd = ImageDraw.Draw(g)
    x, y = wp(*pos); R = r*PPU
    gd.ellipse([x-R, y-R, x+R, y+R], fill=col)
    g = g.filter(ImageFilter.GaussianBlur(R*.6)); img.alpha_composite(g)

def circle(d, pos, diam, col):
    x, y = wp(*pos); R = diam*PPU/2; d.ellipse([x-R, y-R, x+R, y+R], fill=col)
def square(d, pos, size, col):
    x, y = wp(*pos); R = size*PPU/2; d.rectangle([x-R, y-R, x+R, y+R], fill=col)

def hud(img, php, ehp, info, extra=None):
    d = ImageDraw.Draw(img, "RGBA")
    bw, bh, m = W*.25, H*.03, W*.02
    f = font(fs); sm = font(max(11, fs*2//3))
    d.text((m + bw/2 - d.textlength("Oyuncu", font=f)/2, m*.5), "Oyuncu", font=f, fill=(255, 255, 255, 255))
    d.text((W-m-bw/2 - d.textlength("Yapay Zeka", font=f)/2, m*.5), "Yapay Zeka", font=f, fill=(255, 255, 255, 255))
    for x, frac, col in [(m, php/6, PCOL), (W-m-bw, ehp/10, ECOL)]:
        y = m*.5 + bh*1.4
        d.rectangle([x, y, x+bw, y+bh], fill=(2, 3, 8, 255)); d.rectangle([x, y, x+bw*frac, y+bh], fill=col)
    text_c(d, H*.095, info, sm, c(.75, .8, .9))
    if extra: text_c(d, H*.13, extra, sm, c(.75, .8, .9))

def save(img, name): img.convert("RGB").save(name); print(name)

# ---------- 1) oynanis ----------
img = Image.new("RGBA", (W, H)); d = arena(img)
# bomb + explosion warning
glow(img, (-1.2, -1.4), 1.2, (255, 150, 30, 70)); d = ImageDraw.Draw(img, "RGBA")
circle(d, (-1.2, -1.4), .78, c(1, .78, .45))
# bullets
for p in [(-3.9, .55), (-2.6, .62), (2.2, .35), (3.1, .15)]:
    glow(img, p, .5, (100, 240, 255, 90) if p[0] < 0 else (255, 90, 110, 90))
d = ImageDraw.Draw(img, "RGBA")
for p in [(-3.9, .55), (-2.6, .62)]: circle(d, p, .3, c(.4, .95, 1))
for p in [(2.2, .35), (3.1, .15)]: circle(d, p, .3, c(1, .35, .4))
# characters
glow(img, (-5.6, .8), 1.4, (80, 230, 255, 70)); glow(img, (4.4, .9), 1.6, (255, 80, 100, 80))
d = ImageDraw.Draw(img, "RGBA")
square(d, (-5.6, .8), .8, PCOL); circle(d, (4.4, .9), 1.0, ECOL)
hud(img, 4, 7, "Tur 37   |   YZ 21 - 15 Oyuncu   |   Son 10 turda YZ başarısı: %70   |   Keşif (ε): %5   |   Eğitim adımı: 4382")
save(img, "screenshot-1.png")

# ---------- 2) ana menu ----------
img = Image.new("RGBA", (W, H), BG); d = ImageDraw.Draw(img, "RGBA")
d.rectangle([0, 0, W, H], fill=BG)
text_c(d, H*.05, "NEON ARENA", font(fs*3, True), c(.4, .95, 1))
text_c(d, H*.19, "Öğrenen Rakip: yapay zeka seninle birlikte gelişir", font(fs), (255, 255, 255, 255))
bw, bh = min(W*.75, H*1.1), H*.07; x = (W-bw)/2; y = H*.29; gap = H*.095
items = [("Eğitimsiz Model ile Başla", "Rakip sıfırdan, rastgele hamlelerle başlar. Eğitimli modelin üzerine yazılmaz."),
         ("Ön Eğitimli Model ile Başla", "Rakip önceden öğrendiği stratejilerle başlar ve oynadıkça gelişmeye devam eder."),
         ("Hızlı Eğitim Modu (Bot Oyuncu, 4x)", "Bot oyuncuya karşı kendini hızla eğitir; sonuç eğitimli model dosyasına kaydedilir."),
         ("Çıkış", None)]
for t, sub in items:
    d.rounded_rectangle([x, y, x+bw, y+bh], radius=4, fill=(70, 74, 88, 255), outline=(20, 22, 30, 255))
    text_c(d, y + bh/2 - fs*.7, t, font(fs, True), (255, 255, 255, 255))
    if sub: text_c(d, y + bh + 2, sub, font(max(11, fs*2//3)), c(.75, .8, .9))
    y += gap
text_c(d, H*.93, "WASD / Oklar: hareket   |   Fare sol tık / Boşluk: ateş   |   Esc: duraklat   |   F12: ekran görüntüsü", font(max(11, fs*2//3)), c(.75, .8, .9))
save(img, "screenshot-2.png")

# ---------- 3) duraklatma ----------
img = Image.new("RGBA", (W, H)); d = arena(img)
glow(img, (-4.2, -1.0), 1.4, (80, 230, 255, 70)); glow(img, (3.0, 1.8), 1.6, (255, 80, 100, 80)); d = ImageDraw.Draw(img, "RGBA")
square(d, (-4.2, -1.0), .8, PCOL); circle(d, (3.0, 1.8), 1.0, ECOL)
hud(img, 5, 8, "Tur 12   |   YZ 6 - 5 Oyuncu   |   Son 10 turda YZ başarısı: %60   |   Keşif (ε): %18   |   Eğitim adımı: 1520")
img.alpha_composite(Image.new('RGBA', (W, H), (0, 0, 0, 166))); d = ImageDraw.Draw(img, 'RGBA')
text_c(d, H*.18, "DURAKLATILDI", font(fs*3, True), c(.4, .95, 1))
bw, bh = min(W*.6, H*.8), H*.08; x = (W-bw)/2; y = H*.4
for t in ["Devam Et", "Ana Menü", "Çıkış"]:
    d.rounded_rectangle([x, y, x+bw, y+bh], radius=4, fill=(70, 74, 88, 255), outline=(20, 22, 30, 255))
    text_c(d, y + bh/2 - fs*.7, t, font(fs, True), (255, 255, 255, 255)); y += H*.11
save(img, "screenshot-3.png")
