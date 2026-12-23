"""파일 선택 창 효과음 두 개 (numpy 합성 — 저작권 걱정 없음).

  ui_newfile    새 파일 만들기: 맑은 오르골 · 종소리 네 음이 위로 굴러 올라가고 반짝이는 잔향 (≈1.5초)
  ui_gamestart  게임 시작: 낮은 북 같은 '쿵' + 금관 · 현악 같은 장조 화음이 부풀어 오르고 종이 얹힘 (≈4초)

결과: Assets/_Project/Resources/Audio/Sfx/ui_newfile.wav, ui_gamestart.wav
"""
import os, wave
import numpy as np

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Audio", "Sfx")
rng = np.random.default_rng(5)


def T(sec):
    return np.arange(int(SR * sec)) / SR


def note(n):                     # MIDI → Hz
    return 440.0 * 2 ** ((n - 69) / 12)


def bell(f, dur, decay=4.0, gain=1.0):
    t = T(dur)
    x = (np.sin(2 * np.pi * f * t) + 0.35 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t * 3)
         + 0.18 * np.sin(2 * np.pi * f * 3.01 * t) * np.exp(-t * 6) + 0.08 * np.sin(2 * np.pi * f * 4.2 * t) * np.exp(-t * 10))
    return x * np.exp(-t * decay) * np.minimum(1, t / 0.003) * gain


def place(buf, sig, at):
    i = int(at * SR)
    n = min(len(sig), len(buf) - i)
    buf[i:i + n] += sig[:n]


def lowpass(x, cutoff):
    """한 번 걸러 고음을 깎는 1차 필터 (벡터화: 지수 이동평균을 FFT 로)."""
    n = len(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    h = 1 / np.sqrt(1 + (f / cutoff) ** 2)
    return np.fft.irfft(np.fft.rfft(x) * h, n)


def reverb(x, wet=0.3, length=2.2):
    """지수로 사라지는 잡음 임펄스를 FFT 로 곱해 홀 울림."""
    t = T(length)
    ir = rng.normal(0, 1, len(t)) * np.exp(-t * 3.2)
    ir = lowpass(ir, 5000)
    ir /= np.sqrt((ir ** 2).sum())
    n = len(x) + len(ir)
    y = np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(ir, n), n)
    out = np.concatenate([x, np.zeros(len(ir))]) * (1 - wet) + y * wet * 2.2
    return out


def stereo(x, width=0.004):
    d = int(SR * width)
    l = x
    r = np.concatenate([np.zeros(d), x[:-d]])
    return np.stack([l, r * 0.97], 1)


def save(x, name, peak=0.8):
    if x.ndim == 1:
        x = stereo(x)
    fade = int(SR * 0.08)
    x[-fade:] *= np.linspace(1, 0, fade)[:, None]
    x = x / (np.abs(x).max() + 1e-9) * peak
    d = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name), "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
    print("  ", name, round(len(x) / SR, 2), "s")


def new_file():
    buf = np.zeros(int(SR * 1.4))
    for k, m in enumerate((76, 80, 83, 88)):              # E6 G#6 B6 E7 — 밝은 장조로 굴러 올라감
        place(buf, bell(note(m), 1.2, 4.5 + k, 0.8 - k * 0.1), 0.075 * k)
    t = T(0.9)
    shimmer = lowpass(rng.normal(0, 1, len(t)), 9000) - lowpass(rng.normal(0, 1, len(t)), 4000)
    shimmer *= np.exp(-((t - 0.35) / 0.25) ** 2) * 0.06    # 가운데서 살짝 피는 반짝임
    place(buf, shimmer, 0.15)
    return reverb(buf, 0.32, 1.6)


def game_start():
    dur = 3.2
    buf = np.zeros(int(SR * dur))
    t = T(dur)
    # 1) 낮은 '쿵' — 80→38Hz 로 떨어지는 사인 + 짧은 잡음 (북 가죽)
    f = 38 + 42 * np.exp(-t * 6)
    phase = 2 * np.pi * np.cumsum(f) / SR
    boom = np.sin(phase) * np.exp(-t * 1.6) * 1.1
    hit = lowpass(rng.normal(0, 1, len(t)), 900) * np.exp(-t * 18) * 0.9
    buf += boom + hit
    # 2) 금관 · 현악 장조 화음 (C3 G3 C4 E4 G4 C5) — 배음을 1/n 로 쌓고 살짝 어긋나게(합창), 부풀었다 남음
    env = np.minimum(1, t / 0.35) ** 1.5 * np.where(t < 1.6, 1.0, np.exp(-(t - 1.6) * 1.4))
    chord = np.zeros_like(t)
    for m, g in ((48, 0.9), (55, 0.7), (60, 0.8), (64, 0.6), (67, 0.55), (72, 0.4)):
        for det in (-0.12, 0.0, 0.11):
            fr = note(m + det)
            for h in range(1, 9):
                chord += g / h * np.sin(2 * np.pi * fr * h * t + rng.random() * 6) * (1 / 3)
    chord = lowpass(chord * env, 2600) * 0.16
    buf += chord
    # 3) 위에 종 두 개 (C6, G6) — 반짝
    place(buf, bell(note(84), 2.5, 2.0, 0.35), 0.06)
    place(buf, bell(note(91), 2.0, 2.6, 0.22), 0.14)
    return reverb(buf, 0.35, 2.6)


if __name__ == "__main__" and len(__import__("sys").argv) == 1:
    save(new_file(), "ui_newfile.wav", 0.7)
    save(game_start(), "ui_gamestart.wav", 0.85)
    print("ok")


# ── 타자 소리 (첫 연출에서 방 이름이 한 글자씩 써질 때) ──────────────────────────
#   python ArtSource/make_ui_start_sfx.py type
#   ui_type: 옛 타자기 글쇠 — 짧은 금속성 '탁' + 낮은 몸통 울림 + 아주 짧은 잔향 (≈0.18초)
def typewriter():
    dur = 0.22
    t = T(dur)
    buf = np.zeros(len(t))
    click = rng.normal(0, 1, len(t))
    click = lowpass(click, 7000) - lowpass(click, 1800)            # 1.8~7kHz 띠 — 글쇠 금속
    buf += click * np.exp(-t * 160) * 1.0
    body = np.sin(2 * np.pi * 180 * t) * np.exp(-t * 55) * 0.55      # 몸통 '퉁'
    buf += body
    ring = np.sin(2 * np.pi * 2350 * t) * np.exp(-t * 70) * 0.08      # 살짝 쇳소리
    buf += ring
    buf *= np.minimum(1, t / 0.0008)
    return reverb(buf, 0.12, 0.35)


if __name__ == "__main__":
    import sys
    if "type" in sys.argv:
        save(typewriter(), "ui_type.wav", 0.6)
