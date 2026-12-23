"""게임 화면 UI 그림 자르기 (사용자 AI 시안 → Resources/Art/UI/hud_*).

  src_66  아이콘 버튼 4개 + 둥근 배지  → hud_btn_menu / log / map / notebook (256), hud_badge (128)
  src_67  대화창 틀                    → hud_dialogue (가운데를 늘려 화면 비율 1824:296 에 맞춤 — 모서리 · 모래시계는 그대로)
  src_68  이름표                       → hud_nameplate
  src_69  ▼ · 구분선                   → hud_next, hud_divider

원본은 이미 투명 배경. 덩어리(연결 요소)로 나눠 자릅니다.
  python -I ArtSource/make_hud.py
"""
import os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "hud")
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Art", "UI")


def load(i):
    return Image.open(os.path.join(SRC, f"src_{i}.webp")).convert("RGBA")


def components(im, thr=24, grow=6):
    """알파가 있는 덩어리의 바깥 상자들 (가까운 건 붙여서)."""
    a = np.asarray(im)[..., 3] > thr
    h, w = a.shape
    # 살짝 부풀려 가까운 조각(빛 번짐)을 한 덩어리로
    m = a.copy()
    for _ in range(grow):
        m[1:] |= m[:-1]; m[:-1] |= m[1:]; m[:, 1:] |= m[:, :-1]; m[:, :-1] |= m[:, 1:]
    lab = np.zeros((h, w), np.int32)
    boxes = []
    cur = 0
    for y0 in range(0, h, 3):
        for x0 in range(0, w, 3):
            if not m[y0, x0] or lab[y0, x0]:
                continue
            cur += 1
            stack = [(y0, x0)]
            lab[y0, x0] = cur
            ys, xs = [y0], [x0]
            while stack:
                y, x = stack.pop()
                for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    ny, nx = y + dy, x + dx
                    if 0 <= ny < h and 0 <= nx < w and m[ny, nx] and not lab[ny, nx]:
                        lab[ny, nx] = cur
                        stack.append((ny, nx))
                        ys.append(ny); xs.append(nx)
            if len(ys) > 400:
                boxes.append((min(xs), min(ys), max(xs) + 1, max(ys) + 1))
    return boxes


def crop_tight(im, box, pad=4):
    x0, y0, x1, y1 = box
    sub = im.crop((max(0, x0 - pad), max(0, y0 - pad), min(im.width, x1 + pad), min(im.height, y1 + pad)))
    bb = sub.getchannel("A").point(lambda v: 255 if v > 6 else 0).getbbox()
    return sub.crop(bb) if bb else sub


def fit_square(im, size):
    s = size / max(im.size)
    r = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
    c = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    c.alpha_composite(r, ((size - r.width) // 2, (size - r.height) // 2))
    return c


def save(im, name):
    im.save(os.path.join(OUT, name + ".png"))
    print("  ", name, im.size)


def widen(im, target_w, cuts=(0.33, 0.67)):
    """가로로 늘이기: 장식 없는 두 곳에서 세로 한 줄을 되풀이해 넣어 모서리 · 가운데 장식은 그대로 둡니다."""
    a = np.asarray(im)
    extra = target_w - im.width
    if extra <= 0:
        return im
    parts, last = [], 0
    per = [extra // len(cuts) + (1 if i < extra % len(cuts) else 0) for i in range(len(cuts))]
    for c, n in zip(cuts, per):
        x = int(im.width * c)
        parts.append(a[:, last:x])
        col = a[:, x - 2:x + 2].astype(np.float32).mean(1, keepdims=True)   # 4줄 평균 — 결 무늬 반복이 덜 보이게
        parts.append(np.repeat(col, n, 1).astype(np.uint8))
        last = x
    parts.append(a[:, last:])
    return Image.fromarray(np.concatenate(parts, 1))


if __name__ == "__main__":
    # 1) 아이콘 버튼 · 배지
    im = load(66)
    boxes = components(im)
    big = sorted([b for b in boxes if (b[2] - b[0]) > 250], key=lambda b: (b[1] > 520, b[0]))
    names = ["hud_btn_menu", "hud_btn_log", "hud_btn_map", "hud_btn_notebook", "hud_badge"]
    assert len(big) == 5, big
    for n, b in zip(names, big):
        save(fit_square(crop_tight(im, b), 128 if n == "hud_badge" else 256), n)

    # 2) 대화창 — 화면에서 1824×296 (비율 6.16)
    im = crop_tight(load(67), (0, 0, 2000, 667), 0)
    target = round(im.height * 1824 / 296)
    save(widen(im, target), "hud_dialogue")

    # 3) 이름표
    save(crop_tight(load(68), (0, 0, 2000, 667), 0), "hud_nameplate")

    # 4) ▼ · 구분선
    im = load(69)
    boxes = sorted(components(im), key=lambda b: b[1])
    save(crop_tight(im, boxes[0]), "hud_next")
    save(crop_tight(im, boxes[-1]), "hud_divider")

    # 게임에서 쓰는 크기로 줄이기 (텍스처 최대 2048 안쪽, 화면 크기의 1~1.3배)
    for n, w in (("hud_dialogue", 2048), ("hud_nameplate", 900), ("hud_divider", 1024), ("hud_next", 96)):
        p = os.path.join(OUT, n + ".png")
        im = Image.open(p)
        im.resize((w, round(im.height * w / im.width)), Image.LANCZOS).save(p)
        print("  resize", n, w)
