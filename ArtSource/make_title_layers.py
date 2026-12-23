"""시작 화면 연출 레이어 — 사용자가 AI 로 뽑아 준 그림(ArtSource/title_layers/*.webp)을 게임용으로 다듬습니다.

  logo.webp   (투명)  → Art/UI/title_logo.png        로고 본체 (보석 별 없음)
  stars.webp  (투명)  → Art/UI/title_gem_0~6.png     보석 별 7개를 하나씩 잘라 냄
  ivy.webp    (투명)  → Art/UI/title_fol_ivy.png     왼쪽 위 덩굴
  lily.webp   (투명)  → Art/UI/title_fol_lily.png    오른쪽 아래 흐린 백합 (빈 위쪽은 잘라 냄)
  petals.webp (투명)  → Art/UI/title_petal_0~5.png   날리는 꽃잎 · 잎 6장
  rays.webp   (검정)  → Art/UI/title_rays.png        창 빛줄기 (더하기 빛 — 검정은 투명처럼 보임)
  mist.webp   (검정)  → Art/UI/title_mist.png        바닥 안개 (좌우가 이어지게 만들어 흘려 보냄)
  (직접 생성)          → Art/FX/title_glow.png        띠 없는 부드러운 빛 (로고 · 별 · 보석 뒤)

그림은 자르거나 줄이기만 하고 다시 그리지 않습니다.
"""
import os
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "title_layers")
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Art", "UI")


def load(name):
    return Image.open(os.path.join(SRC, name))


def save(im, name):
    im.save(os.path.join(OUT, name))


def fit(im, longest):
    s = longest / max(im.size)
    return im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)


def bbox(im, thr=8, pad=6):
    a = np.asarray(im)[..., 3]
    ys, xs = np.nonzero(a > thr)
    return (max(0, xs.min() - pad), max(0, ys.min() - pad),
            min(im.width, xs.max() + 1 + pad), min(im.height, ys.max() + 1 + pad))


def pieces(im, thr=10, min_px=400):
    """투명 그림에서 따로 떨어진 덩어리들의 사각형 (위→아래, 왼쪽→오른쪽)."""
    a = np.asarray(im)[..., 3] > thr
    h, w = a.shape
    seen = np.zeros_like(a)
    boxes = []
    for y0 in range(0, h, 3):
        for x0 in range(0, w, 3):
            if not a[y0, x0] or seen[y0, x0]:
                continue
            stack = [(y0, x0)]
            seen[y0, x0] = True
            xs, ys = [], []
            while stack:
                y, x = stack.pop()
                xs.append(x); ys.append(y)
                for ny, nx in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
                    if 0 <= ny < h and 0 <= nx < w and a[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        stack.append((ny, nx))
            if len(xs) >= min_px:
                boxes.append((min(xs), min(ys), max(xs) + 1, max(ys) + 1))
    boxes.sort(key=lambda b: (round(b[1] / 200), b[0]))
    return boxes


def padded(im, box, pad=8):
    x0, y0, x1, y1 = box
    return im.crop((max(0, x0 - pad), max(0, y0 - pad), min(im.width, x1 + pad), min(im.height, y1 + pad)))


def seamless_x(im, overlap):
    """왼쪽 끝과 오른쪽 끝을 겹쳐 섞어 좌우로 이어 붙여도 이음매가 없게."""
    a = np.asarray(im).astype(np.float32)
    w = a.shape[1]
    t = np.linspace(0, 1, overlap)[None, :, None]
    head, tail = a[:, :overlap], a[:, w - overlap:]
    blend = tail * (1 - t) + head * t
    out = np.concatenate([blend, a[:, overlap:w - overlap]], axis=1)
    return Image.fromarray(out.clip(0, 255).astype(np.uint8))


def remove_text_plate(im):
    """로고 글자 뒤에 깔린 어두운 판(울퉁불퉁한 짙은 보라 바탕)을 걷어 냅니다.
    · 창 아래(y 520~600 에서 서서히) 의 어두운 픽셀만 투명하게 — 창 · 성 실루엣은 그대로
    · 크림색 글자 · 줄 바로 옆 4px 의 어두운 테두리는 남김 (글자가 배경에 묻히지 않게 '테두리만')
    · 모래시계(왼쪽, x < 440) 는 건드리지 않음"""
    a = np.asarray(im).astype(np.float32)
    lum = a[..., :3].mean(2)
    h, w = lum.shape
    cream = Image.fromarray(((lum > 165) & (a[..., 3] > 128)).astype(np.uint8) * 255)
    near = np.asarray(cream.filter(ImageFilter.MaxFilter(9))).astype(np.float32) / 255
    near = np.asarray(Image.fromarray((near * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5))).astype(np.float32) / 255
    dark = np.clip((100 - lum) / 35, 0, 1)                       # 어두울수록 1
    yy, xx = np.mgrid[0:h, 0:w]
    below = np.clip((yy - 520) / 80, 0, 1)                       # 창 아래로 갈수록 1
    side = np.clip((xx - 440) / 30, 0, 1)                        # 모래시계 쪽은 0
    cut = dark * below * side * (1 - near)
    a[..., 3] *= 1 - cut
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def soften(im, radius=0.9):
    """가장자리를 부드럽게: 알파를 아주 살짝 흐리고(계단 없애기), 반투명 가장자리의 색은 안쪽 색으로 채워
    (어두운 · 흰 테두리 띠가 생기지 않게) 둡니다. 그림 안쪽은 그대로."""
    a = np.asarray(im).astype(np.float32)
    rgb, al = a[..., :3], a[..., 3] / 255
    al_b = np.asarray(Image.fromarray((al * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(radius))).astype(np.float32) / 255
    # 가장자리 색: 알파로 가중한 평균색 (주변 불투명 픽셀 색)
    def blur(x, r):
        return np.asarray(Image.fromarray(x.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32)
    w = blur(al * 255, 3) / 255 + 1e-4
    fill = np.dstack([blur(rgb[..., c] * al, 3) for c in range(3)]) / w[..., None]
    k = np.clip(al * 1.6, 0, 1)[..., None]               # 불투명할수록 원래 색
    rgb2 = rgb * k + fill * (1 - k)
    out = np.dstack([rgb2, al_b * 255]).clip(0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def sheen(w=128, h=512):
    """로고 위를 지나가는 광택 띠 — 가운데가 밝고 양옆으로 부드럽게 사라지는 세로 띠, 위아래 끝도 흐림.
    → Art/FX/title_sheen.png"""
    x = np.linspace(-1, 1, w)[None, :]
    y = np.linspace(-1, 1, h)[:, None]
    a = np.exp(-(x / 0.38) ** 2) * np.clip(1 - np.abs(y) ** 4, 0, 1)
    a = np.clip(np.round(a * 255 + np.random.default_rng(5).uniform(-0.8, 0.8, a.shape)), 0, 255).astype(np.uint8)
    img = np.dstack([np.full_like(a, 255)] * 3 + [a])
    Image.fromarray(img, "RGBA").save(os.path.join(OUT, "..", "FX", "title_sheen.png"))


def soft_glow(n=512, seed=3):
    """크게 늘려도 계단(동심원 띠)이 안 보이는 부드러운 빛 — 가우스 꼴로 줄어 가장자리에서 정확히 0,
    알파에 아주 옅은 무작위(디더링)를 섞어 8비트 단계가 원으로 드러나지 않게 합니다.
    → Art/FX/title_glow.png (FX 폴더라 무압축으로 들어감)"""
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float64)
    r = np.hypot(xx - (n - 1) / 2, yy - (n - 1) / 2) / (n / 2)
    a = np.exp(-r * r * 4.0) * np.clip(1 - r, 0, 1) ** 1.5
    a = a / a.max() * 255
    a = a + np.random.default_rng(seed).uniform(-0.5, 0.5, a.shape) * 1.6
    a = np.clip(np.round(a), 0, 255).astype(np.uint8)
    a[r >= 1] = 0
    img = np.dstack([np.full_like(a, 255)] * 3 + [a])
    Image.fromarray(img, "RGBA").save(os.path.join(OUT, "..", "FX", "title_glow.png"))


if __name__ == "__main__":
    soft_glow()
    sheen()
    logo = soften(remove_text_plate(load("logo.webp").convert("RGBA")))
    save(logo.resize((1248, 1248), Image.LANCZOS), "title_logo.png")   # 원본 1254 그대로에 가깝게 (줄이면 글자가 뭉개짐)

    stars = load("stars.webp").convert("RGBA")
    boxes = pieces(stars)
    assert len(boxes) == 7, f"보석 별이 7개가 아님: {len(boxes)}"
    for i, b in enumerate(sorted(boxes, key=lambda b: b[0])):
        save(fit(soften(padded(stars, b, 10)), 160), f"title_gem_{i}.png")

    ivy = soften(load("ivy.webp").convert("RGBA"))
    save(fit(ivy, 1340), "title_fol_ivy.png")   # 원본 크기 그대로

    lily = soften(load("lily.webp").convert("RGBA"))
    x0, y0, x1, y1 = bbox(lily, pad=4)
    lily = lily.crop((0, y0, lily.width, lily.height))   # 위쪽 빈 곳만 잘라 냄 (오른쪽 · 아래는 화면 끝에 붙음)
    save(fit(lily, 768), "title_fol_lily.png")
    print("lily crop top", y0, "->", lily.size)

    petals = load("petals.webp").convert("RGBA")
    pb = pieces(petals)
    assert len(pb) == 6, f"꽃잎이 6장이 아님: {len(pb)}"
    for i, b in enumerate(pb):
        save(fit(soften(padded(petals, b, 8)), 128), f"title_petal_{i}.png")

    rays = load("rays.webp").convert("RGB").resize((512, 1024), Image.LANCZOS)
    # 그림 오른쪽 · 위 끝이 가장 밝아서 화면에 놓으면 세로 선처럼 잘려 보입니다 → 끝을 부드럽게 어둡게
    r = np.asarray(rays).astype(np.float32)
    h, w = r.shape[:2]
    fx = np.clip((w - 1 - np.arange(w)) / (w * 0.28), 0, 1)
    fy = np.clip(np.arange(h) / (h * 0.06), 0, 1)
    fade = (fy[:, None] * (fx * fx * (3 - 2 * fx))[None, :])[..., None]
    save(Image.fromarray((r * fade).clip(0, 255).astype(np.uint8)), "title_rays.png")

    mist = load("mist.webp").convert("RGB")
    mist = seamless_x(mist, 300)
    save(mist.resize((1024, round(1024 * mist.height / mist.width)), Image.LANCZOS), "title_mist.png")
    print("ok")
