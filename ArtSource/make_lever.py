"""기동 레버 두 장(올린 것 / 당긴 것)을 게임용 PNG 로 만듭니다.

두 그림은 같은 캔버스에 같은 자리로 그려져 있으므로, 둘을 합친 테두리로 똑같이 잘라야
당길 때 바꿔 끼워도 받침대가 움직이지 않습니다.
  · 몸통 알파가 252~253 으로 살짝 비쳐 보여서 245 이상은 255 로 올립니다
  · 알파 1~4 의 잡티는 지웁니다
  · 세로 1024 px 로 줄입니다 (화면에서는 약 330 px)
"""
import os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "lever")
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Art", "Props")
PAIRS = [("src_lever_up.webp", "prop_lever.png"), ("src_lever_on.webp", "prop_lever_on.png")]
PAD, HEIGHT = 6, 1024

ims = [np.array(Image.open(os.path.join(SRC, s)).convert("RGBA")) for s, _ in PAIRS]
x0, y0, x1, y1 = 10**9, 10**9, 0, 0
for a in ims:
    ys, xs = np.where(a[:, :, 3] > 8)
    x0, y0 = min(x0, xs.min()), min(y0, ys.min())
    x1, y1 = max(x1, xs.max()), max(y1, ys.max())
h_, w_ = ims[0].shape[:2]
x0, y0 = max(0, x0 - PAD), max(0, y0 - PAD)
x1, y1 = min(w_, x1 + PAD + 1), min(h_, y1 + PAD + 1)

for a, (_, name) in zip(ims, PAIRS):
    a = a.copy()
    al = a[:, :, 3]
    al[al >= 245] = 255
    al[al <= 4] = 0
    a[al == 0, :3] = 0
    im = Image.fromarray(a[y0:y1, x0:x1])
    w = round(im.width * HEIGHT / im.height)
    im = im.resize((w, HEIGHT), Image.LANCZOS)
    im.save(os.path.join(OUT, name))
    print(name, im.size)
print("aspect w/h =", (x1 - x0) / (y1 - y0))
