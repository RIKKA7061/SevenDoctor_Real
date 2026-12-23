"""시작 화면 — 연구실(스팀펑크 타임머신) 그림체 버전 (2026-12-23~).

재료 (ArtSource/title_layers/):
  logo_lab.webp      투명 로고 (구리 시계 문자판, 오른쪽 호에 빈 보석 홈 6개)
  bg_lab_title.webp  1672x941 지하 연구실 배경 (가운데 왼쪽에 타임머신 고리)
  lab_parts.webp     톱니 3개 · 크리스털 · 시곗바늘 2개 (투명)

결과 (Assets/_Project/Resources/Art/UI/):
  title_bg.png           1920x1080
  title_logo.png         1248 — 빈 홈을 하나 더 그려 7개 (박사 7명 보석)
  title_gear_0..2.png    돌아가는 톱니
  title_crystal.png      크리스털 (빛 맥박)
  title_hand_long/short  시곗바늘 (지금은 안 씀, 예비)

※ make_title_screen.py 는 예전(애니풍) 배경을 만들므로 다시 돌리면 title_bg.png 를 덮어씁니다 — 이 스크립트를 마지막에.
"""
import os
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "title_layers")
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Art", "UI")

# 로고(1254 기준) 보석 홈 — 그림에서 잰 가운데. 맨 앞 하나는 이 스크립트가 그려 넣은 것.
SOCKETS = [(773, 187), (868, 236), (953, 326), (1017, 425), (1038, 519), (1036, 617), (1018, 713)]


# 금빛 로고(logo_gold.webp 원본 px) 에 그려진 별 — 따로 떨어진 덩어리라 상자 안을 통째로 지움
GOLD_STARS = [(1205, 5, 1380, 190), (195, 520, 338, 700), (1484, 239, 1587, 349)]


def erase_boxes(im, boxes, pad=3):
    """상자 안에서 별 덩어리만 지웁니다. 상자째 지우면 옆의 ◀◀ 삼각형 끝까지 잘려서(2026-12-23),
    상자 가운데에서 시작해 이어진 픽셀(알파 > 20)만 따라가 지우고, 옅은 빛 테두리만 pad 만큼 더 지움."""
    import collections
    a = np.asarray(im).astype(np.float32)
    al = a[..., 3]
    h, w = al.shape
    solid = al > 20
    for (x0, y0, x1, y1) in boxes:
        sub = solid[y0:y1, x0:x1]
        cy, cx = (y1 - y0) // 2, (x1 - x0) // 2
        ys, xs = np.nonzero(sub)
        k = np.argmin((ys - cy) ** 2 + (xs - cx) ** 2)          # 가운데에 가장 가까운 별 픽셀에서 시작
        seed = (ys[k] + y0, xs[k] + x0)
        mask = np.zeros((h, w), bool)
        q = collections.deque([seed]); mask[seed] = True
        while q:
            y, x = q.popleft()
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    ny, nx = y + dy, x + dx
                    if y0 - pad <= ny < y1 + pad and x0 - pad <= nx < x1 + pad and solid[ny, nx] and not mask[ny, nx]:
                        mask[ny, nx] = True; q.append((ny, nx))
        grow = np.asarray(Image.fromarray(mask.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(2 * pad + 1))) > 0
        others = solid & ~mask
        a[..., 3][grow & ~others] = 0
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def smooth_edges(im):
    """테두리를 매끈하게:
    1) 거의 불투명(250~253) → 완전 불투명, 바깥 옅은 안개(30 미만) 제거
    2) 알파를 4배로 키워 살짝 흐린 뒤 문턱을 부드럽게 다시 세우고(계단 → 곡선) 원래 크기로
    3) 테두리 반투명 픽셀의 색은 안쪽 색으로 채움 (밝은 배경에 섞인 흰 테가 비치지 않게)"""
    a = np.asarray(im).astype(np.float32)
    al = np.clip((a[..., 3] - 30) / (248 - 30), 0, 1)
    h, w = al.shape
    big = Image.fromarray((al * 255).astype(np.uint8)).resize((w * 4, h * 4), Image.BICUBIC)
    big = np.asarray(big.filter(ImageFilter.GaussianBlur(5.0))).astype(np.float32) / 255
    big = np.clip((big - 0.5) * 1.7 + 0.5, 0, 1)                # 부드러운 문턱 (넓게 — 화면에서 계단이 안 보이게)
    al2 = np.asarray(Image.fromarray((big * 255).astype(np.uint8)).resize((w, h), Image.LANCZOS)).astype(np.float32)
    # 색 번짐 채우기: 불투명한 곳의 색을 바깥으로 몇 px 밀어 냄
    rgb = a[..., :3].copy()
    solid = (al > 0.9).astype(np.float32)
    acc = rgb * solid[..., None]; wgt = solid.copy()
    for r in (2, 4, 8):
        bl = lambda x: box_blur(x, r)
        cw = np.stack([bl(acc[..., c]) for c in range(3)], -1); ww = bl(wgt)
        fill = cw / np.maximum(ww, 1e-4)[..., None]
        m = (solid < 0.5) & (ww > 1e-3)
        rgb[m] = fill[m]
    out = np.dstack([rgb, al2])
    return Image.fromarray(out.clip(0, 255).astype(np.uint8), "RGBA")


def box_blur(x, r):
    """numpy 상자 흐림 (float 그대로)."""
    k = 2 * r + 1
    p = np.pad(x, r, mode="edge")
    c = np.cumsum(np.cumsum(p, 0), 1)
    c = np.pad(c, ((1, 0), (1, 0)))
    return (c[k:, k:] - c[:-k, k:] - c[k:, :-k] + c[:-k, :-k]) / (k * k)


def premul_resize(im, width):
    """알파를 곱한 채로 줄여서 가장자리에 검은 · 흰 테가 생기지 않게."""
    a = np.asarray(im).astype(np.float32) / 255
    pm = a.copy(); pm[..., :3] *= pm[..., 3:4]
    h = round(width * im.height / im.width)
    ch = [np.asarray(Image.fromarray((pm[..., c] * 255).astype(np.uint8)).resize((width, h), Image.LANCZOS)).astype(np.float32) / 255
          for c in range(4)]
    al = np.clip(ch[3], 0, 1)
    rgb = np.stack(ch[:3], -1) / np.maximum(al, 1e-4)[..., None]
    out = np.dstack([np.clip(rgb, 0, 1), al]) * 255
    return Image.fromarray(out.astype(np.uint8), "RGBA")


def fix_alpha(im):
    """AI 그림의 '거의 불투명(250~253)' 을 완전 불투명으로, 가장자리 옅은 띠는 걷어 냄."""
    a = np.asarray(im.convert("RGBA")).astype(np.float32)
    al = a[..., 3]
    al = np.clip((al - 30) / (248 - 30), 0, 1) * 255
    a[..., 3] = al
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def soften(im, r=0.8):
    a = np.asarray(im).astype(np.float32)
    al = Image.fromarray(a[..., 3].astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))
    a[..., 3] = np.minimum(a[..., 3], np.asarray(al).astype(np.float32) * 1.15)
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def add_socket(im, src, dst, r=44):
    """빈 홈 하나를 다른 자리에 복사 (둥근 마스크, 가장자리 부드럽게)."""
    a = np.asarray(im).astype(np.float32)
    sx, sy = src; dx, dy = dst
    patch = a[sy - r:sy + r, sx - r:sx + r].copy()
    yy, xx = np.mgrid[-r:r, -r:r]
    m = np.clip((r - np.hypot(xx, yy)) / 5, 0, 1)[..., None]
    region = a[dy - r:dy + r, dx - r:dx + r]
    region[...] = region * (1 - m) + patch * m
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def crop_alpha(im, box, size):
    p = im.crop(box)
    bb = p.getbbox()
    p = p.crop(bb)
    s = size / max(p.size)
    return p.resize((max(1, round(p.width * s)), max(1, round(p.height * s))), Image.LANCZOS)


def save(im, name):
    im.save(os.path.join(OUT, name))
    print("  ", name, im.size)


if __name__ == "__main__":
    bg = Image.open(os.path.join(SRC, "bg_lab_title.webp")).convert("RGB")
    save(bg.resize((1920, 1080), Image.LANCZOS), "title_bg.png")

    logo = fix_alpha(Image.open(os.path.join(SRC, "logo_lab.webp")))
    logo = add_socket(logo, SOCKETS[1], SOCKETS[0])
    save(soften(logo).resize((1248, 1248), Image.LANCZOS), "title_logo.png")

    # 금빛 글자 로고 (톱니 없음 — 톱니는 코드가 뒤에 놓고 돌림). 투명 여백을 잘라 내고 가로 1600 으로
    gold = Image.open(os.path.join(SRC, "logo_gold.webp")).convert("RGBA")
    gold = erase_boxes(gold, GOLD_STARS)                       # 그려진 금별 3개 지움 (사용자 요청)
    gold = smooth_edges(gold)
    gold = gold.crop(gold.getbbox())
    print("   gold bbox size", gold.size)
    save(premul_resize(gold, 1600), "title_logo_gold.png")

    parts = fix_alpha(Image.open(os.path.join(SRC, "lab_parts.webp")))
    boxes = {
        "title_gear_0.png": ((20, 130, 530, 640), 512),
        "title_gear_1.png": ((525, 180, 905, 590), 400),
        "title_gear_2.png": ((910, 210, 1250, 560), 340),
        "title_crystal.png": ((1290, 140, 1530, 640), 300),
        "title_hand_long.png": ((1660, 60, 1790, 630), 512),
        "title_hand_short.png": ((1795, 190, 1960, 630), 400),
    }
    for name, (box, size) in boxes.items():
        save(soften(crop_alpha(parts, box, size)), name)
    print("ok")
