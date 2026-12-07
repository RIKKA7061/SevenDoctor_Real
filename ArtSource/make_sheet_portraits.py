# -*- coding: utf-8 -*-
"""
'스티커' 형식 캐릭터 시트에서 포트레이트를 뽑습니다.

    py -3 ArtSource/make_sheet_portraits.py            전부
    py -3 ArtSource/make_sheet_portraits.py sloth      고른 것만

시트 형식 (sheets/sloth_sheet.jpg, sheets/sorrow_sheet2.jpg):
    왼쪽에 큰 전신(흰 스티커 테두리), 위에 표정 머리 다섯, 가운데 판에 정면·옆·뒤 턴어라운드,
    오른쪽에 인게임 미리보기, 아래에 동작 모음.

    {키}.png             정면 — 왼쪽의 큰 전신 (해상도가 가장 높습니다)
    {키}_side_left.png   턴어라운드의 옆모습 (화면 왼쪽을 봄)
    {키}_side_right.png  위를 좌우 반전
    {키}_back.png        턴어라운드의 뒷모습

배경 지우기: 자른 칸의 테두리 색을 배경으로 보고, 테두리에서부터 '배경 색이거나 흰 스티커
테두리' 인 칸을 따라 칠합니다. 먹선(어두운 선)에서 멈추므로 흰 가운·크림색 천으로는 안
번집니다. 팔과 몸 사이처럼 선에 갇힌 배경은 holes 에 그 안의 한 점을 적어 줍니다.

좌표는 전부 시트 픽셀. 캔버스 배치는 make_portraits 와 같아서 다른 인물과 바닥선이 맞습니다.
다시 뽑으면 paint_mouths.py 와 gen_evidence.py 도 다시 돌리세요.
"""
import os, sys
import numpy as np
from PIL import Image, ImageOps

import cut_turnaround as ct
import make_portraits as mp

ROOT = os.path.dirname(os.path.abspath(__file__))
SHEETS = os.path.join(ROOT, "sheets")

BG_DIST = 46        # 배경 색과 이만큼 가까우면 배경 후보
STICKER_LUM = 200   # 흰 스티커 테두리: 이보다 밝고
STICKER_SAT = 40    #                  거의 무채색
LINE_LUM = 120      # 먹선. 칠하기가 여기서 멈춥니다
LINE_GAP = 1

# box = (x0, y0, x1, y1). 옆 그림·글자가 안 들어오게 잡습니다.
CHARACTERS = {
    "sloth": dict(
        sheet="sloth_sheet.jpg",
        front=dict(box=(0, 0, 252, 445)),
        side_left=dict(box=(458, 158, 605, 425)),
        back=dict(box=(612, 158, 762, 425)),
    ),
    "sorrow": dict(
        sheet="sorrow_sheet2.jpg",
        front=dict(box=(40, 30, 285, 585), holes=[(181, 445)]),   # 두 다리 사이
        side_left=dict(box=(488, 195, 630, 490)),
        back=dict(box=(650, 195, 780, 490), holes=[(705, 420)]),   # 두 다리 사이
    ),
}


def cut(sheet, spec):
    x0, y0, x1, y1 = spec["box"]
    rgb = np.asarray(sheet.crop(spec["box"]))
    f = rgb.astype(np.float32)
    lum = ct.luminance(f)
    sat = rgb.max(axis=2).astype(np.int16) - rgb.min(axis=2).astype(np.int16)

    edge = np.concatenate([f[0], f[-1], f[:, 0], f[:, -1]])
    bg_col = np.median(edge, axis=0)
    near_bg = np.linalg.norm(f - bg_col, axis=2) < BG_DIST
    sticker = (lum > STICKER_LUM) & (sat < STICKER_SAT)
    line = lum < LINE_LUM
    for _ in range(LINE_GAP):
        line = ct.grow(line)
    border = np.zeros_like(line)
    border[0, :] = border[-1, :] = border[:, 0] = border[:, -1] = True
    if ct.luminance(bg_col[None, None])[0, 0] < LINE_LUM:
        # 검은 배경: 배경 자체가 먹선만큼 어두우니 먼저 배경 색만 칠하고, 거기서 흰 스티커
        # 테두리로 넘어갑니다. 스티커 안쪽의 먹선에서 멈춥니다.
        outer = ct.spread(border & near_bg, near_bg)
        line = (lum < LINE_LUM) & ~outer          # 검은 배경 자체는 선이 아닙니다
        for _ in range(LINE_GAP):
            line = ct.grow(line) & ~outer
        passable = outer | (sticker & ~line)
        bg = ct.spread(outer, passable)
    else:
        passable = (near_bg | sticker) & ~line
        bg = ct.spread(border & passable, passable)
    for _ in range(LINE_GAP + 1):          # 막느라 남긴 선 옆 한두 칸
        bg = bg | (ct.grow(bg) & (near_bg | sticker) & ~(lum < LINE_LUM - 40))

    for hx, hy in spec.get("holes", []):
        lx, ly = hx - x0, hy - y0
        seed = np.zeros_like(bg)
        seed[ly - 2:ly + 3, lx - 2:lx + 3] = True
        if ct.luminance(bg_col[None, None])[0, 0] < LINE_LUM:
            hole = np.linalg.norm(f - bg_col, axis=2) < 25   # 검은 배경 — 짙은 스타킹과 헷갈리지 않게 좁게
            line = ct.grow((lum < LINE_LUM) & ~hole) & ~hole
        else:
            hole = near_bg & ~(lum < LINE_LUM)
        if not (seed & hole).any():
            print(f"    경고: holes {(hx, hy)} 자리가 배경 색이 아닙니다. 건너뜁니다.")
            continue
        filled = ct.spread(seed & hole, hole)
        rim = sticker & ~line              # 구멍을 두른 흰 스티커 테두리까지
        bg |= filled | ct.spread(ct.grow(ct.grow(filled)) & rim, rim)

    # 가장 큰 덩어리(인물)만 남깁니다 — 칸 구석의 글자·장식 조각을 버리려고.
    fg = ~bg
    rows = np.nonzero(fg.any(axis=1))[0]
    cols = np.nonzero(fg.any(axis=0))[0]
    cy, cx = (rows.min() + rows.max()) // 2, (cols.min() + cols.max()) // 2
    ys, xs = np.nonzero(fg)
    k = np.argmin((ys - cy) ** 2 + (xs - cx) ** 2)
    seed = np.zeros_like(fg)
    seed[ys[k], xs[k]] = True
    fg = ct.spread(seed, fg)

    color, alpha = ct.soft_alpha(rgb, fg, float(np.median(lum[bg])) if bg.any() else 240.0)
    img = Image.fromarray(np.dstack([color, alpha * 255]).clip(0, 255).astype(np.uint8), "RGBA")
    return img, fg


def build(key, cfg):
    sheet = Image.open(os.path.join(SHEETS, cfg["sheet"])).convert("RGB")
    made = {}
    for pose in ("front", "side_left", "back"):
        img, fg = cut(sheet, cfg[pose])
        put = mp.placer(fg)
        made[pose] = put(img)
        if pose == "side_left":
            made["side_right"] = ImageOps.mirror(made[pose])

    os.makedirs(ct.OUT, exist_ok=True)
    for pose, img in made.items():
        name = key if pose == "front" else f"{key}_{pose}"
        img.save(os.path.join(ct.OUT, name + ".png"))
        print(f"  Portraits/{name}.png")


if __name__ == "__main__":
    wanted = sys.argv[1:] or list(CHARACTERS)
    for key in wanted:
        if key not in CHARACTERS:
            raise SystemExit(f"'{key}' 은 CHARACTERS 에 없습니다: {', '.join(CHARACTERS)}")
        print(f"{key}:")
        build(key, CHARACTERS[key])
