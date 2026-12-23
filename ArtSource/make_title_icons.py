"""시작 화면 메뉴 아이콘을 선명하게 다시 그립니다 (예전엔 시안에서 잘라 내 40px 남짓이라 흐릿했음).
8배로 그려 192px 로 줄임 → 화면 44px 에서 또렷. 흰색으로 그리고 색은 코드(Cream)가 입힘.
결과: Art/UI/title_ic_{play,book,branch,gear,power,globe,star,arrow}.png
"""
import os, math
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Art", "UI")
N = 192
S = 8
W = (255, 255, 255, 255)


def canvas():
    im = Image.new("RGBA", (N * S, N * S), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def P(x, y):
    return (x * N * S, y * N * S)


def lw(v):
    return int(v * N * S)


def finish(im, name):
    im.resize((N, N), Image.LANCZOS).save(os.path.join(OUT, f"title_ic_{name}.png"))


def rounded_poly(d, pts, r):
    """모서리가 둥근 다각형: 선을 굵게 그은 뒤 속을 채움."""
    d.polygon(pts, fill=W)
    d.line(pts + [pts[0]], fill=W, width=r * 2, joint="curve")
    for p in pts:
        d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=W)


def play():
    im, d = canvas()
    rounded_poly(d, [P(.3, .2), P(.3, .8), P(.8, .5)], lw(.05))
    finish(im, "play")


def gear():
    im, d = canvas()
    c = P(.5, .5)[0]
    teeth = 8
    pts = []
    for i in range(teeth * 4):
        a = 2 * math.pi * i / (teeth * 4) - math.pi / 2
        r = .44 if (i % 4) in (0, 1) else .33
        pts.append(P(.5 + r * math.cos(a), .5 + r * math.sin(a)))
    d.polygon(pts, fill=W)
    d.ellipse([c - lw(.335), c - lw(.335), c + lw(.335), c + lw(.335)], fill=W)
    d.ellipse([c - lw(.14), c - lw(.14), c + lw(.14), c + lw(.14)], fill=(0, 0, 0, 0))
    finish(im, "gear")


def star():
    im, d = canvas()
    pts = []
    for i in range(8):
        a = math.pi / 4 * i - math.pi / 2
        r = .47 if i % 2 == 0 else .1
        pts.append(P(.5 + r * math.cos(a), .5 + r * math.sin(a)))
    # 오목한 십자별: 꼭짓점 사이를 안쪽 곡선처럼 — 점을 더 촘촘히
    fine = []
    for i in range(8):
        a0 = math.pi / 4 * i - math.pi / 2
        for k in range(12):
            a = a0 + math.pi / 4 * k / 12
            t = abs(((a - (-math.pi / 2)) / (math.pi / 2)) % 1 - .5) * 2      # 1 at tips
            r = .08 + .39 * t ** 3.2
            fine.append(P(.5 + r * math.cos(a), .5 + r * math.sin(a)))
    d.polygon(fine, fill=W)
    finish(im, "star")


def power():
    im, d = canvas()
    w = lw(.085)
    d.arc([*P(.17, .19), *P(.83, .85)], -50, 230, fill=W, width=w)
    for a in (-50, 230):          # 호 끝을 둥글게
        x = .5 + .33 * math.cos(math.radians(a)) - .0
        y = .52 + .33 * math.sin(math.radians(a))
        cx, cy = P(x, y)
        cx -= w / 2 * math.cos(math.radians(a)); cy -= w / 2 * math.sin(math.radians(a))
        d.ellipse([cx - w / 2, cy - w / 2, cx + w / 2, cy + w / 2], fill=W)
    d.line([P(.5, .1), P(.5, .48)], fill=W, width=w)
    for y in (.1, .48):
        cx, cy = P(.5, y); d.ellipse([cx - w / 2, cy - w / 2, cx + w / 2, cy + w / 2], fill=W)
    finish(im, "power")


def globe():
    im, d = canvas()
    w = lw(.055)
    d.ellipse([*P(.1, .1), *P(.9, .9)], outline=W, width=w)
    d.ellipse([*P(.32, .1), *P(.68, .9)], outline=W, width=w)
    d.line([P(.5, .1), P(.5, .9)], fill=W, width=w)
    d.line([P(.1, .5), P(.9, .5)], fill=W, width=w)
    d.arc([*P(.16, .05), *P(.84, .42)], 20, 160, fill=W, width=w)
    d.arc([*P(.16, .58), *P(.84, .95)], 200, 340, fill=W, width=w)
    finish(im, "globe")


def book():
    im, d = canvas()
    w = lw(.055)
    for side in (-1, 1):
        x0, x1 = (.08, .48) if side < 0 else (.52, .92)
        pts = [P(x0, .24), P(x1, .24), P(x1, .8), P(x0, .8)] if False else None
        top = [P(.5, .26), P(.5 + side * .42, .2), P(.5 + side * .42, .76), P(.5, .82)]
        d.line(top + [top[0]], fill=W, width=w, joint="curve")
    d.line([P(.5, .26), P(.5, .82)], fill=W, width=w)
    finish(im, "book")


def branch():
    im, d = canvas()
    w = lw(.065)
    d.line([P(.3, .88), P(.3, .12)], fill=W, width=w)
    d.line([P(.3, .58), P(.62, .38), P(.7, .14)], fill=W, width=w, joint="curve")
    for (x, y) in ((.3, .12), (.7, .14), (.3, .88)):
        cx, cy = P(x, y); r = lw(.09)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=W)
    finish(im, "branch")


def arrow():
    im, d = canvas()
    w = lw(.09)
    d.line([P(.18, .34), P(.5, .66), P(.82, .34)], fill=W, width=w, joint="curve")
    for (x, y) in ((.18, .34), (.82, .34), (.5, .66)):
        cx, cy = P(x, y); d.ellipse([cx - w / 2, cy - w / 2, cx + w / 2, cy + w / 2], fill=W)
    finish(im, "arrow")


if __name__ == "__main__":
    for f in (play, gear, star, power, globe, book, branch, arrow):
        f()
    print("ok")
