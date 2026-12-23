"""2차 UI 그림 자르기 (사용자 AI 시안 → Resources/Art/UI/).

  src_70 노트 판          → nb_panel
  src_71 증거 카드 칸 2장  → nb_card, nb_card_sel
  src_72 증거 그림 액자    → nb_picframe (가운데 투명)
  src_73 기록 판          → log_panel
  src_74 스크롤 손잡이 · 구분선 → log_handle, log_divider
  src_75 로봇 말풍선       → bot_bubble
  src_76 로봇 메뉴 창      → bot_menu (둥근 창 투명)
  src_77 메뉴 버튼 2장     → bot_btn, bot_btn_hover
  src_78 닫기 버튼 (검은 배경) → ui_close
  src_79 시작 화면 참고 그림 (자르지 않음)

  python -I ArtSource/make_hud2.py
"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_hud as H

H.SRC = os.path.join(H.HERE, "hud2")

def solid(im):
    a = np.array(im); m = a[..., 3] >= 245; a[..., 3][m] = 255
    return Image.fromarray(a)

def fit_w(im, w):
    return im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)

def parts(i, n):
    im = H.load(i)
    boxes = sorted(H.components(im), key=lambda b: (b[0] + b[1] * 0.2))
    boxes = sorted(boxes, key=lambda b: -(b[2]-b[0])*(b[3]-b[1]))[:n]
    return im, boxes

def key_black(im):
    """검은 바깥을 모서리에서부터 채워 투명하게 (부드러운 가장자리)."""
    a = np.array(im.convert("RGBA")).astype(np.float32)
    lum = a[..., :3].max(axis=2)
    h, w = lum.shape
    seen = np.zeros((h, w), bool); stack = [(0, 0), (0, w-1), (h-1, 0), (h-1, w-1)]
    while stack:
        y, x = stack.pop()
        if y < 0 or x < 0 or y >= h or x >= w or seen[y, x] or lum[y, x] > 40: continue
        seen[y, x] = True
        stack += [(y+1, x), (y-1, x), (y, x+1), (y, x-1)]
    alpha = np.where(seen, np.clip((lum - 8) / 32, 0, 1) * 255, 255)
    a[..., 3] = alpha
    return Image.fromarray(a.astype(np.uint8))

def main():
    H.save(solid(fit_w(H.crop_tight(H.load(70), (0, 0, 99999, 99999)), 1600)), "nb_panel")
    im, bx = parts(71, 2); bx.sort(key=lambda b: b[0])
    for b, n in zip(bx, ("nb_card", "nb_card_sel")): H.save(solid(fit_w(H.crop_tight(im, b, 4), 600)), n)
    H.save(solid(fit_w(H.crop_tight(H.load(72), (0, 0, 99999, 99999)), 640)), "nb_picframe")
    H.save(solid(fit_w(H.crop_tight(H.load(73), (0, 0, 99999, 99999)), 1600)), "log_panel")
    im, bx = parts(74, 2); bx.sort(key=lambda b: b[0])
    h = H.crop_tight(im, bx[0]); H.save(solid(h.resize((round(h.width * 256 / h.height), 256), Image.LANCZOS)), "log_handle")
    H.save(solid(fit_w(H.crop_tight(im, bx[1]), 1024)), "log_divider")
    H.save(solid(fit_w(H.crop_tight(H.load(75), (0, 0, 99999, 99999)), 1320)), "bot_bubble")
    H.save(solid(fit_w(H.crop_tight(H.load(76), (0, 0, 99999, 99999)), 1040)), "bot_menu")
    im, bx = parts(77, 2); bx.sort(key=lambda b: b[1])
    for b, n in zip(bx, ("bot_btn", "bot_btn_hover")): H.save(solid(fit_w(H.crop_tight(im, b, 4), 800)), n)
    c = key_black(Image.open(os.path.join(H.SRC, "src_78.webp")))
    H.save(H.fit_square(H.crop_tight(c, (0, 0, 99999, 99999)), 128), "ui_close")

if __name__ == "__main__":
    main()
