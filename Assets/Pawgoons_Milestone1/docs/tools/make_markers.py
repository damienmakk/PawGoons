import random, math, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

PALETTE = ["#795B43", "#A8BE9D", "#E6B1B6", "#E8D4BA", "#FFF6E8", "#3F2E20", "#6E8F63", "#C9747E"]
SIZE = 1024
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"

def paw(d, cx, cy, s, fill):
    d.ellipse([cx-0.55*s, cy-0.1*s, cx+0.55*s, cy+0.65*s], fill=fill)
    for dx, dy, r in [(-0.75,-0.45,0.26),(-0.28,-0.85,0.28),(0.28,-0.85,0.28),(0.75,-0.45,0.26)]:
        d.ellipse([cx+dx*s-r*s, cy+dy*s-r*s, cx+dx*s+r*s, cy+dy*s+r*s], fill=fill)

def make(name, label, seed, bg):
    rnd = random.Random(seed)
    img = Image.new("RGB", (SIZE, SIZE), bg)
    d = ImageDraw.Draw(img, "RGBA")

    for _ in range(46):
        n = rnd.choice([3, 4, 5, 6])
        cx, cy = rnd.randint(0, SIZE), rnd.randint(0, SIZE)
        r = rnd.randint(70, 260)
        a0 = rnd.random() * 6.28
        pts = [(cx + r*rnd.uniform(.5,1)*math.cos(a0+i*6.28/n), cy + r*rnd.uniform(.5,1)*math.sin(a0+i*6.28/n)) for i in range(n)]
        d.polygon(pts, fill=rnd.choice(PALETTE) + "E6", outline="#3F2E20")

    for _ in range(26):
        cx, cy, r = rnd.randint(0, SIZE), rnd.randint(0, SIZE), rnd.randint(20, 90)
        d.ellipse([cx-r, cy-r, cx+r, cy+r], fill=rnd.choice(PALETTE) + "F0", outline="#3F2E20", width=rnd.randint(3, 8))

    for _ in range(40):
        d.line([rnd.randint(0,SIZE), rnd.randint(0,SIZE), rnd.randint(0,SIZE), rnd.randint(0,SIZE)],
               fill=rnd.choice(["#3F2E20", "#FFF6E8", "#795B43"]), width=rnd.randint(3, 9))

    for _ in range(900):
        x, y, r = rnd.randint(0,SIZE), rnd.randint(0,SIZE), rnd.randint(2, 7)
        d.ellipse([x-r, y-r, x+r, y+r], fill=rnd.choice(["#3F2E20", "#FFF6E8"]))

    paw(d, rnd.randint(250, 420), rnd.randint(250, 420), 120, "#3F2E20")
    paw(d, rnd.randint(250, 420), rnd.randint(250, 420), 90, "#FFF6E8") if False else None
    f = ImageFont.truetype(FONT, 78)
    tw = d.textlength(label, font=f)
    bx, by = rnd.randint(380, 520), rnd.randint(780, 860)
    d.rounded_rectangle([bx-30, by-20, bx+tw+30, by+110], 40, fill="#FFF6E8F2", outline="#3F2E20", width=8)
    d.text((bx, by), label, font=f, fill="#3F2E20")
    img.save(f"pkg/Assets/XR/Markers/{name}.png")

make("adoption_card", "ADOPT", 11, "#E8D4BA")
make("food_card", "FOOD", 22, "#A8BE9D")
make("toy_card", "TOY", 33, "#E6B1B6")
