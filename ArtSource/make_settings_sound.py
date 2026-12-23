"""설정 창 그림에 소리 줄 두 개(배경음 · 효과음)를 더합니다.

  재료: ArtSource/popup_settings_v1.png (화면 모드 · 해상도 두 줄짜리 — make_popup_ui.py 결과를 보관한 것)
        Assets/.../Art/UI/popup_frame.png (칸이 없는 빈 창)
  결과: Assets/.../Art/UI/popup_settings.png  (네 줄 + 세이브 초기화 + 닫기)

  줄 윗변 y: 228 화면 모드 / 300 해상도 / 372 배경음 / 444 효과음 (각 64 높이)
  세이브 초기화 520~582, 설명 586~630, 닫기 682~744 — SettingsView 의 좌표와 같습니다.
  소리 줄은 ◀ ▶ 칸 대신 긴 칸 하나 (막대를 얹음), 왼쪽 아이콘은 음표 · 스피커를 직접 그립니다.
"""
import os
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
UI = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Art", "UI")
V1 = np.asarray(Image.open(os.path.join(HERE, "popup_settings_v1.png")).convert("RGBA")).astype(np.float32)
FRAME = np.asarray(Image.open(os.path.join(UI, "popup_frame.png")).convert("RGBA")).astype(np.float32)

X0, X1 = 56, 604          # 줄 띠 가로
ROW_TOP_V1 = 275          # v1 에서 첫 줄 윗변
RESET_TOP_V1 = 460
ICON_COLOR = (236, 205, 160)


def band(src, top, h, x0=X0, x1=X1):
    return src[top:top + h, x0:x1].copy()


def paste(dst, piece, top, x0=X0, feather=5):
    h, w = piece.shape[:2]
    m = np.ones((h, w), np.float32)
    for i in range(feather):
        f = (i + 1) / (feather + 1)
        m[i, :] *= f; m[h - 1 - i, :] *= f
        m[:, i] *= f; m[:, w - 1 - i] *= f
    region = dst[top:top + h, x0:x0 + w]
    region[...] = region * (1 - m[..., None]) + piece * m[..., None]


def long_slot(row):
    """◀ 값 ▶ 세 칸 → 긴 칸 하나: 가운데 칸(330~540)을 늘려 279~590 에 덮습니다."""
    r = row.copy()
    mid = Image.fromarray(r[:, 330 - X0:540 - X0].clip(0, 255).astype(np.uint8))
    wide = np.asarray(mid.resize((590 - 279, r.shape[0]), Image.LANCZOS)).astype(np.float32)
    r[:, 279 - X0:590 - X0] = wide
    return r


def clear_icon(row):
    """왼쪽 칸의 아이콘을 지움 — 같은 칸 안쪽 무늬로 덮음."""
    r = row.copy()
    patch = r[:, 190 - X0:236 - X0].copy()      # 아이콘 오른쪽 빈 곳
    r[:, 84 - X0:130 - X0] = patch
    return r


def draw_icon(kind, size=40):
    S = 4
    n = size * S
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = ICON_COLOR + (255,)
    lw = int(2.6 * S)
    if kind == "music":            # 음표 두 개 이음
        d.line([(n * 0.38, n * 0.72), (n * 0.38, n * 0.2)], fill=c, width=lw)
        d.line([(n * 0.78, n * 0.62), (n * 0.78, n * 0.12)], fill=c, width=lw)
        d.polygon([(n * 0.38, n * 0.2), (n * 0.78, n * 0.12), (n * 0.78, n * 0.24), (n * 0.38, n * 0.32)], fill=c)
        for cx, cy in ((n * 0.28, n * 0.74), (n * 0.68, n * 0.64)):
            d.ellipse([cx - n * 0.12, cy - n * 0.085, cx + n * 0.12, cy + n * 0.085], fill=c)
    else:                          # 스피커 + 소리 물결
        d.polygon([(n * 0.12, n * 0.38), (n * 0.3, n * 0.38), (n * 0.52, n * 0.18), (n * 0.52, n * 0.82),
                   (n * 0.3, n * 0.62), (n * 0.12, n * 0.62)], outline=c, width=lw)
        for r in (0.16, 0.3):
            bb = [n * (0.52 - r), n * (0.5 - r), n * (0.52 + r), n * (0.5 + r)]
            d.arc(bb, -45, 45, fill=c, width=lw)
    return np.asarray(im.resize((size, size), Image.LANCZOS)).astype(np.float32)


def put_icon(dst, icon, cx, cy):
    h, w = icon.shape[:2]
    x, y = int(cx - w / 2), int(cy - h / 2)
    a = icon[..., 3:4] / 255
    region = dst[y:y + h, x:x + w]
    region[..., :3] = region[..., :3] * (1 - a) + icon[..., :3] * a


if __name__ == "__main__":
    out = FRAME.copy()
    row_mode = band(V1, ROW_TOP_V1 - 4, 72)
    row_res = band(V1, ROW_TOP_V1 + 83 - 4, 72)
    paste(out, row_mode, 228 - 4)
    paste(out, row_res, 300 - 4)
    sound = long_slot(clear_icon(row_mode))
    paste(out, sound, 372 - 4)
    paste(out, sound, 444 - 4)
    put_icon(out, draw_icon("music"), 105, 372 + 32)
    put_icon(out, draw_icon("speaker"), 105, 444 + 32)
    paste(out, band(V1, RESET_TOP_V1 - 6, 74), 520 - 6)
    paste(out, band(V1, 662, 102, 128, 530), 662, 128)       # 닫기 버튼 (자리 그대로)
    Image.fromarray(out.clip(0, 255).astype(np.uint8), "RGBA").save(os.path.join(UI, "popup_settings.png"))
    print("ok")
