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
        # 머리 가닥 사이에 갇힌 종이를 찾을 때 쓰는 머리색 (hair_pockets)
        hair=[(183, 198, 228), (150, 170, 210), (205, 215, 238)], hair_dist=40,
        front=dict(box=(40, 30, 285, 585), holes=[(181, 445)]),   # 두 다리 사이
        side_left=dict(box=(488, 195, 630, 490)),
        back=dict(box=(650, 195, 780, 490), holes=[(705, 420)]),   # 두 다리 사이
    ),
    # 2026-12 새 스티커 시트 — 박사·교만·분노·오만·탐욕·색욕.
    "doctor": dict(
        sheet="doctor_sheet.webp",
        # 박사는 정수리의 흰 띠가 그림의 일부라 hair_pockets 를 쓰지 않습니다 (쓰면 머리 윗부분이 비어 보임).
        fit_width=True,              # 머리카락이 옆으로 길어서 캔버스 폭에 맞춰 조금 작게
        # 머리카락이 배경과 거의 같은 옅은 보라·흰색이라 기본값이면 머리 윗부분이 배경으로 지워집니다.
        # 배경 색에 아주 가까운 것만, 스티커 테두리는 거의 순백만 지웁니다.
        # 정수리의 흰 하이라이트도 배경·스티커와 같은 색이라, 외곽선의 작은 틈으로 지우개가 새어 들어가
        # 머리 윗부분이 지워졌습니다. 먹선을 3칸 두껍게 잡아 틈을 막습니다.
        bg_dist=16, sticker_lum=246, line_gap=3,
        front=dict(box=(30, 0, 570, 835)),   # 맨 위까지 — 정수리 외곽선이 y=20 근처라 잘리면 머리 윗부분이 지워집니다
        # 턴어라운드는 2등신이라 그대로 키우면 정면보다 머리가 훨씬 커집니다 — 정면 머리 크기에 맞춰 줄임
        side_left=dict(box=(790, 515, 965, 808), shrink=0.72),
        back=dict(box=(970, 515, 1180, 808), shrink=0.72),
    ),
    "pride": dict(
        sheet="pride_sheet.webp",
        # 머리 가닥 사이에 갇힌 종이를 찾을 때 쓰는 머리색 (hair_pockets)
        hair=[(134, 88, 67), (100, 61, 44), (165, 112, 85)],
        front=dict(box=(20, 10, 362, 738)),
        side_left=dict(box=(700, 278, 902, 688)),
        back=dict(box=(922, 278, 1112, 688)),
    ),
    "wrath": dict(
        sheet="wrath_sheet2.webp",
        # 머리 가닥 사이에 갇힌 종이를 찾을 때 쓰는 머리색 (hair_pockets)
        hair=[(196, 65, 64), (150, 40, 45), (225, 95, 85)],
        front=dict(box=(0, 95, 425, 962)),
        side_left=dict(box=(605, 562, 787, 938)),
        back=dict(box=(785, 562, 955, 938)),
    ),
    "arrogance": dict(
        sheet="arrogance_sheet2.webp",
        # 머리 가닥 사이에 갇힌 종이를 찾을 때 쓰는 머리색 (hair_pockets)
        hair=[(137, 137, 141), (160, 160, 165), (115, 115, 120)], hair_dist=35,
        front=dict(box=(78, 0, 352, 818)),
        side_left=dict(box=(575, 342, 748, 792)),
        back=dict(box=(788, 342, 928, 792)),
    ),
    "greed": dict(
        sheet="greed_sheet2.webp",
        # 머리 가닥 사이에 갇힌 종이를 찾을 때 쓰는 머리색 (hair_pockets)
        hair=[(240, 185, 74), (215, 160, 50), (250, 210, 110)],
        front=dict(box=(12, 78, 432, 978)),
        side_left=dict(box=(592, 552, 756, 942)),
        back=dict(box=(766, 552, 918, 942)),
    ),
    "lust": dict(
        sheet="lust_sheet2.webp",
        # 머리 가닥 사이에 갇힌 종이를 찾을 때 쓰는 머리색 (hair_pockets)
        hair=[(150, 45, 75), (110, 30, 55), (185, 70, 100)],
        front=dict(box=(0, 78, 362, 962)),
        side_left=dict(box=(692, 268, 882, 668)),
        back=dict(box=(948, 268, 1128, 668)),
    ),
}

PAPER = (253, 243, 230)   # 투명 배경으로 받은 시트는 이 종이색 위에 얹어서 자릅니다


def cut(sheet, spec):
    x0, y0, x1, y1 = spec["box"]
    rgb = np.asarray(sheet.crop(spec["box"]))
    f = rgb.astype(np.float32)
    lum = ct.luminance(f)
    sat = rgb.max(axis=2).astype(np.int16) - rgb.min(axis=2).astype(np.int16)

    edge = np.concatenate([f[0], f[-1], f[:, 0], f[:, -1]])
    bg_col = np.median(edge, axis=0)
    near_bg = np.linalg.norm(f - bg_col, axis=2) < spec.get("bg_dist", BG_DIST)
    sticker = (lum > spec.get("sticker_lum", STICKER_LUM)) & (sat < STICKER_SAT)
    gap = spec.get("line_gap", LINE_GAP)
    line = lum < LINE_LUM
    for _ in range(gap):
        line = ct.grow(line)
    border = np.zeros_like(line)
    border[0, :] = border[-1, :] = border[:, 0] = border[:, -1] = True
    if ct.luminance(bg_col[None, None])[0, 0] < LINE_LUM:
        # 검은 배경: 배경 자체가 먹선만큼 어두우니 먼저 배경 색만 칠하고, 거기서 흰 스티커
        # 테두리로 넘어갑니다. 스티커 안쪽의 먹선에서 멈춥니다.
        outer = ct.spread(border & near_bg, near_bg)
        line = (lum < LINE_LUM) & ~outer          # 검은 배경 자체는 선이 아닙니다
        for _ in range(gap):
            line = ct.grow(line) & ~outer
        passable = outer | (sticker & ~line)
        bg = ct.spread(outer, passable)
    else:
        passable = (near_bg | sticker) & ~line
        bg = ct.spread(border & passable, passable)
    for _ in range(gap + 1):               # 막느라 남긴 선 옆 한두 칸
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

    if spec.get("hair"):
        bg |= hair_pockets(f, lum, bg, near_bg | sticker, spec["hair"], spec.get("hair_dist", 60))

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


POCKET_MAX = 2500      # 이보다 큰 종이색 덩어리는 흰 옷일 가능성이 커서 손대지 않습니다 (시트 픽셀)
POCKET_RING = (3, 10)  # 덩어리 바깥 이 거리 사이(먹선 너머)의 색을 봅니다
POCKET_LUM = 244       # 이보다 밝고
POCKET_SAT = 10        # 거의 무채색인 것만 후보
POCKET_HAIR = 0.75     # 그 둘레의 이만큼이 머리색이면 '머리 가닥 사이로 보이는 배경' 으로 봅니다


def hair_pockets(f, lum, bg, paperish, hair, hair_dist):
    """머리 가닥 사이에 갇힌 종이(하얀 초승달 모양). 외곽선 안이라 배경 지우기가 못 닿습니다.
    둘레가 대부분 머리색인 작은 종이색 덩어리만 배경으로 돌립니다 — 흰 가운은 둘레가 옷·피부라 남습니다."""
    from collections import deque
    sat = f.max(axis=2) - f.min(axis=2)
    # 갇힌 건 흰 스티커 테두리 쪽이라 거의 순백입니다. 피부·크림색 가운은 이보다 어둡거나 색이 있어서 빠집니다.
    pocket = paperish & ~bg & (lum >= POCKET_LUM) & (sat < POCKET_SAT)
    refs = np.array(hair, np.float32)
    is_hair = np.min(np.linalg.norm(f[..., None, :] - refs[None, None], axis=3), axis=2) < hair_dist
    usable = ~bg & (lum >= LINE_LUM) & ~pocket
    out = np.zeros_like(bg)
    seen = np.zeros_like(bg)
    h, w = bg.shape
    for y0, x0 in zip(*np.nonzero(pocket)):
        if seen[y0, x0]:
            continue
        q = deque([(y0, x0)]); seen[y0, x0] = True; pts = []
        while q:
            y, x = q.popleft(); pts.append((y, x))
            if len(pts) > POCKET_MAX:
                break
            for ny, nx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
                if 0 <= ny < h and 0 <= nx < w and pocket[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True; q.append((ny, nx))
        if len(pts) > POCKET_MAX or len(pts) < 6:
            continue
        pts = np.array(pts)
        r = POCKET_RING[1] + 1
        ya, xa = max(pts[:, 0].min() - r, 0), max(pts[:, 1].min() - r, 0)
        yb, xb = min(pts[:, 0].max() + r + 1, h), min(pts[:, 1].max() + r + 1, w)
        m = np.zeros((yb - ya, xb - xa), bool)
        m[pts[:, 0] - ya, pts[:, 1] - xa] = True
        inner = m.copy()
        for _ in range(POCKET_RING[0]):
            inner = ct.grow(inner)
        outer = inner.copy()
        for _ in range(POCKET_RING[1] - POCKET_RING[0]):
            outer = ct.grow(outer)
        ring = outer & ~inner & usable[ya:yb, xa:xb]
        if ring.sum() < 8:
            continue
        if (ring & is_hair[ya:yb, xa:xb]).sum() / ring.sum() >= POCKET_HAIR:
            out[pts[:, 0], pts[:, 1]] = True
    return out


def build(key, cfg):
    sheet = Image.open(os.path.join(SHEETS, cfg["sheet"]))
    if sheet.mode in ("RGBA", "LA", "P"):
        paper = Image.new("RGBA", sheet.size, PAPER + (255,))
        paper.alpha_composite(sheet.convert("RGBA"))
        sheet = paper
    sheet = sheet.convert("RGB")
    made = {}
    for pose in ("front", "side_left", "back"):
        spec = dict(cfg[pose])
        for k in ("bg_dist", "sticker_lum", "line_gap", "hair", "hair_dist"):      # 시트 전체에 주는 값 (방향별로 주면 그게 우선)
            if k in cfg:
                spec.setdefault(k, cfg[k])
        img, fg = cut(sheet, spec)
        put = mp.placer(fg, fit_width=cfg.get("fit_width", False), shrink=cfg[pose].get("shrink", 1.0))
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
