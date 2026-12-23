"""팝업 창 UI 아트 만들기 (2026-12 UI 키트 시안 ui_kit_source.webp 기준).

시안 왼쪽의 '설정' 창을 씁니다 (언어 칸은 빼고 아래 칸을 올림 — 언어는 시작 화면에서만 고릅니다).
그래서 창 그림을 통째로 쓰고, 글자만 지워서 게임이 지금 언어로 다시 씁니다.
  popup_settings.png  설정 창 — 글자만 지움 (칸 테두리 · 아이콘 · 화살표는 그림 그대로)
  popup_frame.png     같은 창에서 안쪽을 전부 비운 것 — 게임 중 메뉴 창
  popup_btn*.png      키트의 버튼(기본 / 호버 / 선택 / 비활성)에서 글자를 지우고 메뉴 버튼 크기로 늘린 것
  popup_ic_*.png      아이콘 (새로고침 · X)
실행: python ArtSource/make_popup_ui.py
"""
from PIL import Image, ImageFilter
import numpy as np
import os

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "ui_kit_source.webp")
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Art", "UI")

SHEET_BG = np.array([24, 17, 31], np.float32)   # 시안 바탕색
PANEL = (30, 20, 690, 860)                       # 설정 창 영역 (시안 좌표)
CREAM = (242, 228, 222)

# 메뉴 버튼 크기 (빛 번짐 여백 포함 그림 크기)
BTN_W, BTN_H = 470, 70


def fill_region(a, x0, y0, x1, y1, feather=6, blur=4, vertical=False):
    """사각형 안을 테두리 색으로 메웁니다 (가로·세로 보간 평균 + 가장자리 섞기)."""
    reg = a[y0:y1, x0:x1].copy()
    h, w = reg.shape[:2]
    band = 4
    left = a[y0:y1, x0 - band:x0].mean(1)
    right = a[y0:y1, x1:x1 + band].mean(1)
    top = a[y0 - band:y0, x0:x1].mean(0)
    bot = a[y1:y1 + band, x0:x1].mean(0)
    tx = np.linspace(0, 1, w)[None, :, None]
    ty = np.linspace(0, 1, h)[:, None, None]
    vert = top[None] * (1 - ty) + bot[None] * ty
    horiz = left[:, None, :] * (1 - tx) + right[:, None, :] * tx
    # 버튼 안쪽은 좌우로 색이 변해서 위·아래 줄만으로 메웁니다 (가로 보간을 섞으면 가운데가 얼룩집니다)
    fill = vert if vertical else (horiz + vert) / 2
    if blur:
        fill = np.asarray(Image.fromarray(fill.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(blur))).astype(np.float32)
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.minimum.reduce([xx, yy, w - 1 - xx, h - 1 - yy]).astype(np.float32)
    m = np.clip(d / feather, 0, 1)[..., None]
    a[y0:y1, x0:x1] = reg * (1 - m) + fill * m


def dilate(m, n=1):
    for _ in range(n):
        o = m.copy()
        o[1:] |= m[:-1]; o[:-1] |= m[1:]; o[:, 1:] |= m[:, :-1]; o[:, :-1] |= m[:, 1:]
        m = o
    return m


def cut_out(a, tol=14):
    """테두리에서 이어지는 바탕색을 투명하게. 가장자리 1~2px 은 색 차이로 반투명."""
    d = np.sqrt(((a - SHEET_BG) ** 2).sum(2))
    cand = d < tol
    out = np.zeros(cand.shape, bool)
    out[0, :] = cand[0, :]; out[-1, :] = cand[-1, :]; out[:, 0] = cand[:, 0]; out[:, -1] = cand[:, -1]
    while True:
        nxt = dilate(out) & cand
        if (nxt == out).all():
            break
        out = nxt
    alpha = np.full(cand.shape, 255.0)
    alpha[out] = 0
    band = dilate(out, 2) & ~out
    alpha[band] = np.clip((d[band] - 6) / 40, 0, 1) * 255
    rgba = np.dstack([a, alpha]).clip(0, 255).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def key_light(a, box, pad=3):
    """밝은 아이콘을 어두운 바탕에서 떼어 냅니다. 알파 = 밝기 차이, 색은 크림색."""
    x0, y0, x1, y1 = box
    c = a[y0:y1, x0:x1]
    lum = c.mean(2)
    b = np.percentile(lum, 25)
    top = np.percentile(lum, 99.5)
    alpha = np.clip((lum - b - 8) / max(1, top - b - 8), 0, 1)
    out = np.zeros(c.shape[:2] + (4,), np.uint8)
    out[..., :3] = CREAM
    out[..., 3] = (alpha * 255).astype(np.uint8)
    im = Image.fromarray(out)
    bb = im.getbbox()
    return im.crop((bb[0] - pad, bb[1] - pad, bb[2] + pad, bb[3] + pad)) if bb else im


# 설정 창 안에서 지울 글자 자리 (창 좌표 = 시안 좌표 - (30,20))
TEXT_SPOTS = [
    (240, 112, 420, 186),   # 제목 '설정'
    (130, 245, 535, 288),   # 언어  '언어  한국어 / English'  (지구본 · ▼ 은 남김)
    (132, 330, 268, 372),   # '화면 모드'
    (335, 330, 535, 372),   # '창 모드'
    (132, 412, 268, 455),   # '해상도'
    (335, 412, 535, 455),   # '1920 × 1080'
    (200, 507, 470, 554),   # 세이브 초기화 (아이콘 포함 — 게임이 따로 놓습니다)
    (80, 574, 580, 619),    # 아래 설명 줄
    (245, 688, 425, 736),   # 닫기 (X 포함)
]
# 메뉴용으로 안쪽을 통째로 비울 자리
BLANK_SPOTS = [
    (56, 222, 604, 622),
    (134, 664, 522, 756),
]


def panel(spots, name, save=True):
    a = np.asarray(Image.open(SRC).convert("RGB")).astype(np.float32)
    ox, oy = PANEL[0], PANEL[1]
    for x0, y0, x1, y1 in spots:
        big = (x1 - x0) > 300 and (y1 - y0) > 80
        # 큰 자리는 가장자리를 짧게 섞습니다 — 길게 섞으면 지운 칸 테두리가 흐릿하게 비칩니다
        button_face = (y0, y1) in ((507, 554), (688, 736))
        fill_region(a, x0 + ox, y0 + oy, x1 + ox, y1 + oy, feather=3 if big else 6, blur=10 if big else 4,
                    vertical=button_face)
    crop = a[PANEL[1]:PANEL[3], PANEL[0]:PANEL[2]]
    im = cut_out(crop)
    if save:
        im.save(os.path.join(OUT, name))
    return im


# 설정 창에서 언어 칸을 뺍니다 (언어는 시작 화면의 언어 버튼에서만 고릅니다, 2026-12).
# 빈 창 위에, 화면 모드 칸부터 설명 줄까지(창 좌표 y 309~628)를 SETTINGS_SHIFT 만큼 올려 붙입니다.
# 언어 칸 하나(83px)만큼 다 올리면 아래가 휑해서, 절반쯤 올려 위아래 여백을 맞춥니다.
SETTINGS_SHIFT = 42
MOVE_BAND = (40, 309, 620, 628)
CLOSE_BAND = (128, 662, 530, 764)


def settings_without_language():
    full = panel(TEXT_SPOTS, "", save=False)
    blank = panel(BLANK_SPOTS + [TEXT_SPOTS[0]], "", save=False)
    out = blank.copy()

    def paste(box, dy):
        x0, y0, x1, y1 = box
        band = full.crop(box)
        # 가장자리 10px 은 서서히 섞어 이음매가 안 보이게
        mask = np.ones((y1 - y0, x1 - x0), np.float32)
        f = 10
        ramp = np.linspace(0, 1, f)
        mask[:f] *= ramp[:, None]
        mask[-f:] *= ramp[::-1][:, None]
        mask[:, :f] *= ramp[None, :]
        mask[:, -f:] *= ramp[::-1][None, :]
        alpha = (np.asarray(band)[..., 3].astype(np.float32) * mask).astype(np.uint8)
        band.putalpha(Image.fromarray(alpha))
        out.alpha_composite(band, (x0, y0 + dy))

    paste(MOVE_BAND, -SETTINGS_SHIFT)
    paste(CLOSE_BAND, 0)          # 닫기 버튼은 제자리 그대로
    out.save(os.path.join(OUT, "popup_settings.png"))


def button(box, name, text_box):
    a = np.asarray(Image.open(SRC).convert("RGB")).astype(np.float32)
    fill_region(a, *text_box, feather=6, blur=4, vertical=True)
    x0, y0, x1, y1 = box
    im = cut_out(a[y0:y1, x0:x1])
    # 높이를 맞춰 키운 뒤 가운데만 늘립니다 (양 끝 장식 · 별은 그대로)
    k = BTN_H / im.height
    im = im.resize((round(im.width * k), BTN_H), Image.LANCZOS)
    cap = 56
    left, right = im.crop((0, 0, cap, BTN_H)), im.crop((im.width - cap, 0, im.width, BTN_H))
    mid = im.crop((cap, 0, im.width - cap, BTN_H)).resize((BTN_W - 2 * cap, BTN_H), Image.LANCZOS)
    out = Image.new("RGBA", (BTN_W, BTN_H))
    out.paste(left, (0, 0)); out.paste(mid, (cap, 0)); out.paste(right, (BTN_W - cap, 0))
    out.save(os.path.join(OUT, name))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    settings_without_language()
    panel(BLANK_SPOTS + [TEXT_SPOTS[0]], "popup_frame.png")
    button((731, 362, 946, 432), "popup_btn.png", (800, 380, 880, 414))
    button((966, 362, 1190, 432), "popup_btn_hi.png", (1035, 380, 1115, 414))
    button((722, 437, 958, 509), "popup_btn_sel.png", (800, 455, 880, 490))
    button((966, 437, 1184, 509), "popup_btn_off.png", (1035, 455, 1115, 490))
    a = np.asarray(Image.open(SRC).convert("RGB")).astype(np.float32)
    key_light(a, (1298, 572, 1352, 628)).save(os.path.join(OUT, "popup_ic_refresh.png"))
    key_light(a, (1378, 576, 1424, 624)).save(os.path.join(OUT, "popup_ic_close.png"))
    print("ok")
