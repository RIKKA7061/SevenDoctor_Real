"""시작 화면 아트 만들기 (2026-12 시안 title_mockup_source.webp 기준).

시안 그림에는 버튼·글자가 박혀 있어서 그대로 못 씁니다. 여기서:
  1) 배경: 2차 시안(title_target_v2.webp)에서 오른쪽 메뉴 자리와 'VER.' 글자를 메워 지운 1920x1080 → Art/UI/title_bg.png
  2) 아이콘·장식선: 시안에서 잘라 밝기로 알파를 뽑음        → Art/UI/title_ic_*.png, title_divider.png
  3) 버튼 틀: 양 끝이 뾰족한 육각 틀을 직접 그림 (평소/강조) → Art/UI/title_btn.png, title_btn_hi.png, title_lang.png
  1b) 덩굴 · 백합 · 로고 자리는 배경에서 지움 (그림은 make_title_layers.py 가 AI 레이어로 만듦)
  4) (꽃잎은 make_title_layers.py)
실행: python ArtSource/make_title_screen.py
"""
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
import os

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "title_mockup_source.webp")        # 아이콘 · 장식선을 잘라 오는 1차 시안
BG_SRC = os.path.join(HERE, "title_target_v2.webp")         # 배경 — 2차 시안 (창 빛줄기 · 랜턴 · 백합)
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Art", "UI")

CREAM = (242, 228, 222)
LILAC = (176, 148, 186)


def fill_region(a, x0, y0, x1, y1, feather=24):
    """사각형 안을 테두리 색으로 부드럽게 메웁니다 (가로·세로 보간 평균 + 가장자리 섞기)."""
    reg = a[y0:y1, x0:x1].copy()
    h, w = reg.shape[:2]
    band = 6
    left = a[y0:y1, x0 - band:x0].mean(1)
    right = a[y0:y1, x1:x1 + band].mean(1)
    top = a[y0 - band:y0, x0:x1].mean(0)
    bot = a[y1:y1 + band, x0:x1].mean(0)
    tx = np.linspace(0, 1, w)[None, :, None]
    ty = np.linspace(0, 1, h)[:, None, None]
    horiz = left[:, None, :] * (1 - tx) + right[:, None, :] * tx
    vert = top[None, :, :] * (1 - ty) + bot[None, :, :] * ty
    fill = (horiz + vert) / 2
    fill = np.asarray(Image.fromarray(fill.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(12))).astype(np.float32)
    # 가장자리는 원래 그림과 섞습니다
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.minimum.reduce([xx, yy, w - 1 - xx, h - 1 - yy]).astype(np.float32)
    m = np.clip(d / feather, 0, 1)[..., None]
    a[y0:y1, x0:x1] = reg * (1 - m) + fill * m


def _resize_f(arr, size):
    """float 배열 크기 바꾸기 (채널별 PIL 'F' 모드, 쌍선형)."""
    return np.dstack([np.asarray(Image.fromarray(arr[..., c].astype(np.float32), "F").resize(size, Image.BILINEAR))
                      for c in range(arr.shape[2])])


def push_pull(a, k):
    """구멍(k=0)을 주변 색으로 메웁니다. 절반씩 줄여 가며 구멍 없는 평균을 만들고, 다시 키우며 구멍만 채웁니다.
    큰 구멍 한가운데까지 바깥의 큰 색 흐름(빛줄기 밝기 등)이 자연스럽게 이어집니다."""
    h, w = k.shape
    if min(h, w) <= 4:
        wsum = k.sum()
        mean = (a * k[..., None]).sum((0, 1)) / max(wsum, 1e-6)
        return np.broadcast_to(mean, a.shape).copy()
    h2, w2 = (h + 1) // 2, (w + 1) // 2
    ap = np.zeros((h2 * 2, w2 * 2, a.shape[2]), np.float32); ap[:h, :w] = a
    kp = np.zeros((h2 * 2, w2 * 2), np.float32); kp[:h, :w] = k
    ka = (ap * kp[..., None]).reshape(h2, 2, w2, 2, -1).sum((1, 3))
    ks = kp.reshape(h2, 2, w2, 2).sum((1, 3))
    a2 = ka / np.maximum(ks, 1e-6)[..., None]
    k2 = np.clip(ks, 0, 1)
    up = _resize_f(push_pull(a2, k2), (w2 * 2, h2 * 2))[:h, :w]
    return a * k[..., None] + up * (1 - k[..., None])


def blur_fill(a, boxes, feather=28):
    """사각형들을 바깥 색으로 메우고(push_pull), 경계를 상자 바깥쪽으로 부드럽게 섞습니다."""
    h, w = a.shape[:2]
    keep = np.ones((h, w), np.float32)
    for x0, y0, x1, y1 in boxes:
        keep[y0:y1, x0:x1] = 0
    fill = push_pull(a, keep)
    # 메운 자리를 한 번 더 크게 흐려 얼룩을 없앱니다
    small = _resize_f(fill, (w // 8, h // 8))
    soft = _resize_f(small, (w, h))
    hole = 1 - keep
    m = Image.fromarray((hole * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(feather / 2))
    m = np.maximum(np.asarray(m).astype(np.float32) / 255, hole)[..., None]
    return a * (1 - m) + soft * m


# 바람에 흔들릴 식물 (2차 시안 좌표). 배경에서 떼어 따로 그림으로 만들고, 배경의 그 자리는 메웁니다.
#   poly  잘라낼 영역 (로고 · 모래시계는 안 들어가게)
#   box   그림으로 내보낼 사각형
#   lum   이 밝기 사이에서 서서히 불투명 (어두운 벽은 투명, 밝은 잎은 불투명)
FOLIAGE = {
    "ivy": dict(poly=[(0, 0), (500, 0), (500, 58), (232, 178), (152, 252), (146, 432), (0, 440)],
                box=(0, 0, 500, 440), lum=(58, 104)),
    "lily": dict(poly=[(1420, 714), (1672, 714), (1672, 941), (1420, 941)],
                 box=(1420, 690, 1672, 941), lum=(62, 100)),
}
SCALE = 1920 / 1672


def foliage_masks(a):
    """식물마다 부드러운 알파(0~1)."""
    lum = a.mean(2)
    out = {}
    for key, f in FOLIAGE.items():
        poly = Image.new("L", (a.shape[1], a.shape[0]), 0)
        ImageDraw.Draw(poly).polygon(f["poly"], fill=255)
        poly = np.asarray(poly.filter(ImageFilter.GaussianBlur(6))).astype(np.float32) / 255
        lo, hi = f["lum"]
        t = np.clip((lum - lo) / (hi - lo), 0, 1)
        out[key] = t * t * (3 - 2 * t) * poly
    return out


# 배경에 그려져 있던 로고 자리 (2차 시안 좌표). 로고는 따로 뽑은 그림(title_logo)을 위에 얹어 둥실 띄우므로
# 배경의 원래 로고는 지워야 겹쳐 보이지 않습니다.
OLD_RING = (663, 414, 301)                # 옛 로고 고리 (cx, cy, r) — 그림에서 맞춘 값
OLD_SPARKS = [(674, 40, 190), (625, 640, 830)]   # 위 · 아래 큰 십자 별: (x, 세로 위, 세로 아래) — 빛줄기 포함
OLD_LOGO_LEFT = (255, 240, 470, 700)      # 모래시계 · 백합 (랜턴은 안 건드림)
OLD_LOGO_SWOOSH = (160, 370, 262, 600)    # 모래시계를 감던 왼쪽 띠
NEW_LOGO_AT = (200, 32, 0.63)             # 새 로고를 얹는 자리 (x, y, 배율) — TitleLogo 와 같은 값


def erase_logo(a):
    """배경의 옛 로고를 지웁니다. 예전엔 큰 원을 통째로 메워서 고리 아래 바닥 빛까지 뿌옇게 번졌습니다.
    이제는 옛 로고가 '있던 자리' 만:
      · 고리 안쪽 → 어두운 벽 색 (로고가 얹히는 바탕이라 어두운 게 자연스러움, 바닥 빛이 번져 오지 않음)
      · 고리 선 · 보석 별 · 위아래 큰 별 · 모래시계 · 띠 → 주변 색으로 메움 (작은 구멍이라 티 안 남)
    고리 밖 바닥 · 벽은 원래 그림 그대로 둡니다."""
    h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    cx, cy, r = OLD_RING
    d = np.hypot(xx - cx, yy - cy)
    ang = np.degrees(np.arctan2(yy - cy, xx - cx))
    inner = d < r - 6
    hole = np.abs(d - r) < 18                                            # 고리 선
    hole |= (np.abs(d - r - 8) < 42) & (ang > -75) & (ang < 55)          # 보석 별 (오른쪽 호)
    for (sx, y0, y1) in OLD_SPARKS:                                      # 위아래 큰 십자 별 + 빛 (세로로 긴 모양)
        sy = (y0 + y1) / 2
        hole |= (np.abs(xx - sx) < 26) & (yy > y0) & (yy < y1)           # 세로 빛줄기
        hole |= ((xx - sx) / 70) ** 2 + ((yy - sy) / 60) ** 2 < 1        # 가운데 빛 번짐
    for (x0, y0, x1, y1) in (OLD_LOGO_LEFT, OLD_LOGO_SWOOSH):
        hole |= (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1)
    # 새 로고가 덮는 곳도 조금 넉넉히 (둥실 움직일 때 옛 로고가 비치지 않게)
    lx, ly, sc = NEW_LOGO_AT
    lg = Image.open(os.path.join(HERE, "title_layers", "logo.webp")).convert("RGBA")
    n = round(lg.width * sc)
    al = np.zeros((h, w), np.float32)
    la = np.asarray(lg.resize((n, n), Image.BILINEAR))[..., 3].astype(np.float32) / 255
    ys, ye = max(0, ly), min(h, ly + n)
    xs, xe = max(0, lx), min(w, lx + n)
    al[ys:ye, xs:xe] = la[ys - ly:ye - ly, xs - lx:xe - lx]
    hole |= np.asarray(Image.fromarray(((al > 0.05) * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(21))) > 0

    region = hole | inner
    m = Image.fromarray((region * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7))
    m = np.asarray(m.filter(ImageFilter.GaussianBlur(6))).astype(np.float32) / 255
    keep = (m < 0.02).astype(np.float32)
    filled = push_pull(a, keep)

    # 고리 안쪽은 어두운 벽 색으로 — 고리 바로 바깥 위쪽 벽(바닥 빛이 없는 곳)의 중간값
    ring_out = (d > r + 30) & (d < r + 90) & (yy < cy) & ~hole
    dark = np.median(a[ring_out], axis=0) * 0.9
    t = np.clip((r - d) / 60, 0, 1)[..., None]                           # 고리에서 안으로 60px 동안 서서히
    filled = filled * (1 - t * 0.85) + dark[None, None, :] * (t * 0.85)

    # 아래 큰 별 밑 바닥에 남은 세로 빛기둥: 양옆(별 빛이 안 닿는 곳) 색을 가로로 이어 그려 덮습니다
    sx, y0, y1 = OLD_SPARKS[1]
    W = 60
    xl, xr = sx - W - 10, sx + W + 10
    t = np.clip((np.arange(xl, xr + 1) - xl) / (xr - xl), 0, 1)[None, :, None]
    rows = slice(736, 812)   # 고리 팔 아래 ~ 책상 위 (그 위아래는 고리 선 · 책상이 걸려 옆 색을 못 씀)
    line = a[rows, xl:xl + 1] * (1 - t) + a[rows, xr:xr + 1] * t
    col_m = np.zeros((h, w), np.float32)
    col_m[rows, xl:xr + 1] = 1
    col_m = np.asarray(Image.fromarray((col_m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(14))).astype(np.float32) / 255
    over = filled.copy()
    over[rows, xl:xr + 1] = line
    m = np.maximum(m, col_m)
    filled = filled * (1 - col_m[..., None]) + over * col_m[..., None]

    rng = np.random.default_rng(7)
    filled = filled + rng.normal(0, 2.0, (h, w, 1)).astype(np.float32)   # 벽의 고운 결
    return a * (1 - m[..., None]) + filled * m[..., None]


def background():
    """2차 시안에서 오른쪽 메뉴(장식선 · 버튼 · 언어 칸)와 'VER.' 글자를 주변 색으로 메워 지웁니다.
    메뉴 자리를 지나던 창 빛줄기는 같이 흐려지는데, 게임에서 빛줄기(TitleLighting)를 다시 얹습니다.
    덩굴 · 백합은 떼어 title_fol_*.png 로 내보내고(TitleFoliage 가 흔듭니다), 배경의 그 자리는 메웁니다."""
    src = np.asarray(Image.open(BG_SRC).convert("RGB")).astype(np.float32)
    a = blur_fill(src, [(1090, 132, 1584, 722), (1500, 16, 1660, 64)])

    masks = foliage_masks(src)
    for key, m in masks.items():
        f = FOLIAGE[key]
        x0, y0, x1, y1 = f["box"]
        # (덩굴 · 백합 그림은 이제 AI 로 따로 뽑은 것을 씁니다 — make_title_layers.py. 여기선 배경 자리만 지웁니다.)
        # 배경에서는 잎 자리를 주변 색으로 (조금 넓게 — 흔들릴 때 가장자리가 비치지 않게)
        hole = Image.fromarray((np.clip(m * 3, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9))
        hole = np.asarray(hole.filter(ImageFilter.GaussianBlur(4))).astype(np.float32) / 255
        keep = (hole < 0.05).astype(np.float32)
        filled = push_pull(a, keep)
        a = a * (1 - hole[..., None]) + filled * hole[..., None]

    a = erase_logo(a)

    img = Image.fromarray(a.clip(0, 255).astype(np.uint8))
    img = img.resize((1920, 1080), Image.LANCZOS)
    img.save(os.path.join(OUT, "title_bg.png"))
    for key, f in FOLIAGE.items():
        x0, y0, x1, y1 = f["box"]
        print(f"  {key}: 화면 px ({x0 * SCALE:.0f}, {y0 * SCALE:.0f}) - ({x1 * SCALE:.0f}, {y1 * SCALE:.0f})")


def key_light(box, bg=None, pad=4):
    """밝은 그림(아이콘·선)을 어두운 바탕에서 떼어 냅니다. 알파 = 밝기 차이."""
    im = Image.open(SRC).convert("RGB").crop(box)
    a = np.asarray(im).astype(np.float32)
    lum = a.mean(2)
    b = np.percentile(lum, 20) if bg is None else bg
    top = np.percentile(lum, 99.5)
    alpha = np.clip((lum - b - 6) / max(1, (top - b - 6)), 0, 1)
    out = np.zeros(a.shape[:2] + (4,), np.uint8)
    out[..., :3] = CREAM
    out[..., 3] = (alpha * 255).astype(np.uint8)
    o = Image.fromarray(out)
    bb = o.getbbox()
    if bb:
        o = o.crop((max(0, bb[0] - pad), max(0, bb[1] - pad), min(o.width, bb[2] + pad), min(o.height, bb[3] + pad)))
    return o


def icons():
    boxes = {
        "play": (1165, 222, 1210, 268),
        "book": (1155, 320, 1215, 362),
        "branch": (1160, 408, 1212, 452),
        "gear": (1160, 497, 1214, 545),
        "power": (1164, 586, 1212, 634),
        "globe": (1144, 740, 1186, 778),
        "arrow": (1500, 748, 1530, 768),
    }
    # 아이콘은 make_title_icons.py 가 선명하게 새로 그립니다 (여기서 잘라 낸 건 흐릿해서 더는 저장하지 않음)
    key_light((1140, 140, 1500, 180)).save(os.path.join(OUT, "title_divider.png"))


def frame(w, h, hi, chamfer=34, sharp=False):
    """양 끝이 뾰족한 육각 버튼 틀. 4배로 그려서 줄입니다(가장자리 매끈하게)."""
    S = 4
    W, H = w * S, h * S
    c = chamfer * S
    m = 10 * S  # 빛 번짐 여백
    img = Image.new("RGBA", (W + 2 * m, H + 2 * m), (0, 0, 0, 0))
    pts = [(m + c, m), (m + W - c, m), (m + W, m + H // 2), (m + W - c, m + H), (m + c, m + H), (m, m + H // 2)]
    if sharp:  # 언어 칸: 모서리만 살짝 깎은 사각
        k = 6 * S
        pts = [(m + k, m), (m + W - k, m), (m + W, m + k), (m + W, m + H - k), (m + W - k, m + H), (m + k, m + H), (m, m + H - k), (m, m + k)]
    if hi:
        glow = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(glow).polygon(pts, outline=(235, 200, 240, 200), width=8 * S)
        img = Image.alpha_composite(img, glow.filter(ImageFilter.GaussianBlur(6 * S)))
    d = ImageDraw.Draw(img)
    fill = (112, 82, 124, 235) if hi else (40, 26, 48, 200)
    line = (236, 214, 236, 255) if hi else (150, 122, 160, 230)
    d.polygon(pts, fill=fill)
    d.polygon(pts, outline=line, width=int(2.2 * S))
    if hi:
        # 안쪽 가는 선 한 겹 더 (시안의 이중 테두리)
        i = 6 * S
        inner = [(x + (i if x < m + W / 2 else -i), y + (i if y < m + H / 2 else (-i if y > m + H / 2 else 0))) for x, y in pts]
        d.polygon(inner, outline=(236, 214, 236, 110), width=S)
    return img.resize((img.width // S, img.height // S), Image.LANCZOS)


def star(size=28, color=CREAM):
    S = 4
    n = size * S
    img = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    c = n / 2
    r, q = n / 2, n / 9
    pts = [(c, c - r), (c + q, c - q), (c + r, c), (c + q, c + q), (c, c + r), (c - q, c + q), (c - r, c), (c - q, c - q)]
    ImageDraw.Draw(img).polygon(pts, fill=color + (255,))
    return img.resize((size, size), Image.LANCZOS)


def petal(seed, base, tip):
    """꽃잎 한 장 (64x64). 물방울 모양에 뿌리 쪽 진하고 끝으로 갈수록 옅은 색, 가운데 가는 결."""
    S = 4
    n = 64 * S
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n          # 0~1
    # 아래(뿌리) 뾰족 · 위 둥근 물방울. 살짝 휘게
    bend = 0.06 * (rng.random() - 0.5) * 2
    cx = 0.5 + bend * (1 - yy) ** 2
    width = 0.34 * np.sin(np.clip(yy, 0, 1) * np.pi) ** 0.8 * (0.55 + 0.45 * yy)
    inside = np.abs(xx - cx) < width
    inside &= (yy > 0.06) & (yy < 0.97)
    edge = np.clip((width - np.abs(xx - cx)) * n / (3 * S), 0, 1)
    t = np.clip(1 - yy, 0, 1)[..., None]                         # 뿌리 쪽이 1
    col = np.array(tip, np.float32) * (1 - t) + np.array(base, np.float32) * t
    vein = np.exp(-((xx - cx) / 0.012) ** 2) * (yy > 0.3) * 0.18
    col = col * (1 - vein[..., None])
    alpha = inside * edge * (0.88 - 0.25 * (1 - yy))
    img = np.dstack([col, alpha[..., None] * 255]).clip(0, 255).astype(np.uint8)
    return Image.fromarray(img, "RGBA").resize((64, 64), Image.LANCZOS)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    background()
    icons()
    frame(520, 84, False).save(os.path.join(OUT, "title_btn.png"))
    frame(520, 84, True).save(os.path.join(OUT, "title_btn_hi.png"))
    frame(478, 62, False, sharp=True).save(os.path.join(OUT, "title_lang.png"))
    star().save(os.path.join(OUT, "title_star.png"))
    # 꽃잎은 AI 레이어(make_title_layers.py)로 바뀌었습니다. petal() 은 예비로 남겨 둡니다.
    print("ok")
