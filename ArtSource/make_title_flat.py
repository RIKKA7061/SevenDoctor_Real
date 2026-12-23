"""단순한 시작 화면 (2026-12-23 — 사용자 시안 src_79 처럼 납작한 손그림 느낌).

  → Resources/Art/UI/title_flat_bg.png   (1920x1080, 배경 + 로고 + 테두리까지 한 장)
  → Resources/Art/UI/title_flat_btn.png / title_flat_btn_hi.png  (540x104, 양 끝이 뾰족한 육각 버튼)

  python -I ArtSource/make_title_flat.py

글꼴: ArtSource/fonts/caveat/Caveat.ttf (Google Fonts, SIL OFL — 그림으로 구워 넣으므로 게임에 글꼴 파일은 안 들어감)
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Art", "UI")
FONT = os.path.join(HERE, "fonts", "caveat", "Caveat.ttf")
W, H = 1920, 1080
SS = 2  # 2배로 그려서 줄여 가장자리를 매끈하게

WALL = (58, 38, 56)
WALL_DARK = (40, 26, 40)
CREAM = (232, 208, 184)
LINE = (196, 160, 140)


def font(size, weight=600):
    f = ImageFont.truetype(FONT, size)
    try:
        f.set_variation_by_axes([weight])
    except Exception:
        pass
    return f


def paper(w, h, seed=3, amount=10):
    """종이 결 — 고운 잡티 + 결 방향 얼룩."""
    rng = np.random.default_rng(seed)
    n = rng.normal(0, 1, (h, w))
    fine = Image.fromarray(np.uint8(np.clip(128 + n * 18, 0, 255)))
    coarse = Image.fromarray(np.uint8(np.clip(128 + rng.normal(0, 1, (h // 8, w // 8)) * 40, 0, 255))).resize((w, h), Image.BICUBIC)
    fibers = Image.fromarray(np.uint8(np.clip(128 + rng.normal(0, 1, (h // 2, w // 16)) * 30, 0, 255))).resize((w, h), Image.BICUBIC)
    m = (np.asarray(fine, np.float32) * 0.5 + np.asarray(coarse, np.float32) * 0.3 + np.asarray(fibers, np.float32) * 0.2) - 128
    return m / 128 * amount


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def background():
    S = SS
    w, h = W * S, H * S
    # 벽: 위가 살짝 밝고 아래 · 가장자리가 어두운 단순한 그라데이션
    y = np.linspace(0, 1, h)[:, None]
    x = np.linspace(-1, 1, w)[None, :]
    t = np.clip(0.15 + y * 0.55 + (x ** 2) * 0.25, 0, 1)
    base = np.zeros((h, w, 3), np.float32)
    for i in range(3):
        base[..., i] = WALL[i] + (WALL_DARK[i] - WALL[i]) * t
    img = Image.fromarray(np.uint8(base)).convert("RGBA")
    d = ImageDraw.Draw(img, "RGBA")

    # 바닥 — 아래 28% 를 조금 더 어둡게, 가는 줄눈 몇 개
    fy = int(h * 0.74)
    d.rectangle([0, fy, w, h], fill=(36, 24, 38, 255))
    for i, yy in enumerate([0.78, 0.835, 0.905]):
        d.line([(0, int(h * yy)), (w, int(h * yy))], fill=(28, 18, 30, 255), width=3 * S)
    for k in range(-6, 14):
        x0 = w * 0.5 + k * 230 * S
        d.line([(x0, fy), (w * 0.5 + (x0 - w * 0.5) * 1.9, h)], fill=(30, 20, 32, 200), width=2 * S)

    # 아치 창 (가운데 위 — 오른쪽 버튼 목록과 겹치지 않게)
    cx, top, ww, wh = int(w * 0.585), int(h * 0.06), int(170 * S), int(200 * S)
    glass = (178, 150, 205, 255)
    d.rectangle([cx - ww // 2 - 14 * S, top + ww // 2, cx + ww // 2 + 14 * S, top + wh + 10 * S], fill=(46, 30, 46, 255))
    d.pieslice([cx - ww // 2 - 14 * S, top - 14 * S, cx + ww // 2 + 14 * S, top + ww + 14 * S], 180, 360, fill=(46, 30, 46, 255))
    # 유리 모양 가림막 — 창살이 아치 밖으로 삐져나오지 않게
    mask = Image.new("L", (w, h), 0)
    md = ImageDraw.Draw(mask)
    md.rectangle([cx - ww // 2, top + ww // 2, cx + ww // 2, top + wh], fill=255)
    md.pieslice([cx - ww // 2, top, cx + ww // 2, top + ww], 180, 360, fill=255)
    win = Image.new("RGBA", (w, h), glass)
    wd = ImageDraw.Draw(win)
    bar = (70, 46, 72, 255)
    for k in (-1, 0, 1):
        xx = cx + k * ww // 4
        wd.line([(xx, top), (xx, top + wh)], fill=bar, width=8 * S)
    for yy in (top + int(ww * 0.22), top + ww // 2, top + ww // 2 + (wh - ww // 2) // 2):
        wd.line([(cx - ww // 2, yy), (cx + ww // 2, yy)], fill=bar, width=8 * S)
    win.putalpha(mask)
    img.alpha_composite(win)
    d = ImageDraw.Draw(img, "RGBA")

    # 창빛 — 창에서 왼쪽 아래 바닥으로 비스듬히
    beam = Image.new("L", (w, h), 0)
    bd = ImageDraw.Draw(beam)
    bd.polygon([(cx - ww // 2, top + ww // 3), (cx + ww // 2, top + wh),
                (int(w * 0.46), int(h * 0.93)), (int(w * 0.22), int(h * 0.80))], fill=70)
    beam = beam.filter(ImageFilter.GaussianBlur(30 * S))
    light = Image.new("RGBA", (w, h), (170, 140, 205, 0))
    light.putalpha(beam)
    img.alpha_composite(light)
    # 바닥에 떨어진 창 모양
    patch = Image.new("L", (w, h), 0)
    pd = ImageDraw.Draw(patch)
    px0, py0 = int(w * 0.24), int(h * 0.80)
    for r in range(2):
        for c in range(3):
            x1 = px0 + c * 95 * S + r * 40 * S
            y1 = py0 + r * 48 * S
            pd.polygon([(x1, y1), (x1 + 82 * S, y1), (x1 + 100 * S, y1 + 40 * S), (x1 + 18 * S, y1 + 40 * S)], fill=60)
    patch = patch.filter(ImageFilter.GaussianBlur(4 * S))
    pl = Image.new("RGBA", (w, h), (176, 146, 210, 0))
    pl.putalpha(patch)
    img.alpha_composite(pl)

    # 왼쪽 돌기둥 + 계단
    d = ImageDraw.Draw(img, "RGBA")
    d.rectangle([60 * S, 0, 150 * S, int(h * 0.86)], fill=(72, 50, 62, 255))
    for yy in range(80, 940, 120):
        d.line([(60 * S, yy * S), (150 * S, yy * S)], fill=(52, 34, 46, 255), width=3 * S)
    d.rectangle([150 * S, int(h * 0.80), 330 * S, int(h * 0.86)], fill=(54, 36, 50, 255))
    d.rectangle([150 * S, int(h * 0.74), 250 * S, int(h * 0.80)], fill=(60, 40, 55, 255))
    # 기둥 위 굽은 들보
    d.arc([60 * S, -300 * S, 700 * S, 500 * S], 180, 250, fill=(72, 50, 62, 255), width=40 * S)

    # 랜턴 (기둥에서 뻗은 쇠막대에 매달림)
    lx, ly = 236 * S, 230 * S
    glow = Image.new("L", (w, h), 0)
    ImageDraw.Draw(glow).ellipse([lx - 170 * S, ly - 130 * S, lx + 170 * S, ly + 210 * S], fill=120)
    glow = glow.filter(ImageFilter.GaussianBlur(60 * S))
    gl = Image.new("RGBA", (w, h), (245, 170, 90, 0))
    gl.putalpha(glow)
    img.alpha_composite(gl)
    d = ImageDraw.Draw(img, "RGBA")
    iron = (40, 26, 34, 255)
    d.line([(150 * S, 190 * S), (lx, 190 * S)], fill=iron, width=7 * S)
    d.line([(lx, 190 * S), (lx, ly - 52 * S)], fill=iron, width=4 * S)
    d.polygon([(lx - 30 * S, ly - 50 * S), (lx + 30 * S, ly - 50 * S), (lx + 22 * S, ly - 66 * S), (lx - 22 * S, ly - 66 * S)], fill=iron)
    d.rounded_rectangle([lx - 34 * S, ly - 50 * S, lx + 34 * S, ly + 58 * S], radius=8 * S, fill=(250, 214, 150, 255), outline=iron, width=6 * S)
    d.line([(lx, ly - 50 * S), (lx, ly + 58 * S)], fill=iron, width=4 * S)
    d.rectangle([lx - 26 * S, ly + 58 * S, lx + 26 * S, ly + 72 * S], fill=iron)

    # 종이 결
    a = np.asarray(img).astype(np.float32)
    g = paper(w, h)
    a[..., :3] = np.clip(a[..., :3] + g[..., None], 0, 255)
    img = Image.fromarray(np.uint8(a))
    return img


def frame(img):
    """가는 크림색 테두리 — 네 모서리가 안으로 파인 모양."""
    S = SS
    d = ImageDraw.Draw(img, "RGBA")
    m, r = 34 * S, 26 * S
    x0, y0, x1, y1 = m, m, W * S - m, H * S - m
    col = LINE + (200,)
    wdt = 3 * S
    d.line([(x0 + r, y0), (x1 - r, y0)], fill=col, width=wdt)
    d.line([(x0 + r, y1), (x1 - r, y1)], fill=col, width=wdt)
    d.line([(x0, y0 + r), (x0, y1 - r)], fill=col, width=wdt)
    d.line([(x1, y0 + r), (x1, y1 - r)], fill=col, width=wdt)
    for (cx, cy, a0) in ((x0, y0, 0), (x1, y0, 90), (x1, y1, 180), (x0, y1, 270)):
        d.arc([cx - r, cy - r, cx + r, cy + r], a0, a0 + 90, fill=col, width=wdt)


def logo(img):
    S = SS
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    ink = CREAM + (255,)

    # 시계 반원 (제목 위)
    ccx, ccy, cr = 760 * S, 400 * S, 150 * S
    d.arc([ccx - cr, ccy - cr, ccx + cr, ccy + cr], 200, 340, fill=ink, width=5 * S)
    for k in range(9):
        ang = math.radians(200 + k * 17.5)
        r0, r1 = cr - 22 * S, cr - 6 * S
        d.line([(ccx + r0 * math.cos(ang), ccy + r0 * math.sin(ang)), (ccx + r1 * math.cos(ang), ccy + r1 * math.sin(ang))], fill=ink, width=4 * S)
    d.line([(ccx, ccy - 8 * S), (ccx + 10 * S, ccy - 128 * S)], fill=ink, width=5 * S)
    d.line([(ccx, ccy - 8 * S), (ccx - 60 * S, ccy - 62 * S)], fill=ink, width=5 * S)
    d.ellipse([ccx - 8 * S, ccy - 16 * S, ccx + 8 * S, ccy], fill=ink)

    f1 = font(190 * S, 600)
    d.text((370 * S, 330 * S), "Rewind", font=f1, fill=ink)
    d.text((560 * S, 490 * S), "Manor", font=f1, fill=ink)
    # ◀◀ (되감기)
    for i in range(2):
        bx = 440 * S + i * 50 * S
        by = 620 * S
        d.polygon([(bx + 46 * S, by - 30 * S), (bx + 46 * S, by + 30 * S), (bx, by)], fill=ink)
    # 밑줄 붓선
    d.line([(560 * S, 720 * S), (1010 * S, 700 * S)], fill=ink, width=5 * S)

    # 리본 + 부제
    rib = (226, 198, 168, 255)
    rx0, rx1, ry0, ry1 = 470 * S, 900 * S, 742 * S, 812 * S
    d.polygon([(rx0 - 50 * S, ry0 + 14 * S), (rx0, ry0 + 6 * S), (rx0, ry1 + 6 * S), (rx0 - 50 * S, ry1 + 18 * S), (rx0 - 26 * S, (ry0 + ry1) // 2 + 14 * S)], fill=(196, 168, 140, 255))
    d.polygon([(rx1 + 50 * S, ry0 + 14 * S), (rx1, ry0 + 6 * S), (rx1, ry1 + 6 * S), (rx1 + 50 * S, ry1 + 18 * S), (rx1 + 26 * S, (ry0 + ry1) // 2 + 14 * S)], fill=(196, 168, 140, 255))
    d.polygon([(rx0, ry0), (rx1, ry0 - 6 * S), (rx1, ry1 - 6 * S), (rx0, ry1)], fill=rib)
    f2 = font(64 * S, 600)
    tw = d.textlength("A Time Puzzle", font=f2)
    d.text(((rx0 + rx1) / 2 - tw / 2, ry0 - 6 * S), "A Time Puzzle", font=f2, fill=(70, 44, 52, 255))

    # 아주 살짝 번진 그림자
    sh = layer.getchannel("A").filter(ImageFilter.GaussianBlur(6 * S))
    shadow = Image.new("RGBA", img.size, (20, 10, 20, 0))
    shadow.putalpha(sh.point(lambda v: v * 0.5))
    img.alpha_composite(shadow, (3 * S, 5 * S))
    img.alpha_composite(layer)


def button(hi):
    S = 4
    bw, bh, pad = 540 * S, 104 * S, 10 * S
    im = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    x0, y0, x1, y1 = pad, pad, bw - pad, bh - pad
    tip = 36 * S
    pts = [(x0, (y0 + y1) / 2), (x0 + tip, y0), (x1 - tip, y0), (x1, (y0 + y1) / 2), (x1 - tip, y1), (x0 + tip, y1)]
    fill = (92, 62, 84, 235) if hi else (66, 44, 62, 220)
    edge = (240, 214, 186, 255) if hi else (200, 168, 150, 255)
    if hi:
        glow = Image.new("L", im.size, 0)
        ImageDraw.Draw(glow).polygon(pts, fill=150)
        glow = glow.filter(ImageFilter.GaussianBlur(6 * S))
        g = Image.new("RGBA", im.size, (240, 200, 160, 0))
        g.putalpha(glow)
        im.alpha_composite(g)
        d = ImageDraw.Draw(im)
    d.polygon(pts, fill=fill)
    d.line(pts + [pts[0]], fill=edge, width=3 * S, joint="curve")
    # 종이 결을 버튼 안에도
    a = np.asarray(im).astype(np.float32)
    n = paper(bw, bh, seed=7 if hi else 5, amount=8)
    a[..., :3] = np.clip(a[..., :3] + n[..., None], 0, 255)
    im = Image.fromarray(np.uint8(a))
    return im.resize((540, 104), Image.LANCZOS)


def main():
    bg = background()
    logo(bg)
    frame(bg)
    bg = bg.resize((W, H), Image.LANCZOS)
    bg.convert("RGB").save(os.path.join(OUT, "title_flat_bg.png"))
    button(False).save(os.path.join(OUT, "title_flat_btn.png"))
    button(True).save(os.path.join(OUT, "title_flat_btn_hi.png"))
    print("ok")


if __name__ == "__main__":
    main()
