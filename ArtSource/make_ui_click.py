"""UI 클릭 소리 — 시계 태엽 느낌 (numpy 로 직접 합성, 저작권 걱정 없음).

  A clockwork   톱니가 걸리는 '틱-' + 작은 되튐 '틱' (탈진기). 금속 울림이 짧게 남음.
  B chime       태엽 '틱' 뒤에 오르골 한 음이 은은하게 (가장 화사함)
  C winding     태엽 감는 '드르륵' 2~3번 (버튼보다 '확인' 같은 큰 동작에 어울림)
  D pocketwatch 회중시계 뚜껑이 '찰칵' 닫히는 소리 (경첩 스프링 울림)
  E woodtick    괘종시계 나무 몸통의 낮고 따뜻한 '톡' (가장 차분함)
  F comb        오르골 빗살을 튕기는 두 음 '띵-딩' (가장 음악적)
  G crystal     유리 · 크리스털을 살짝 두드린 맑은 '팅'
  H lockkey     오래된 자물쇠에 열쇠가 '철컥' 도는 소리 (묵직함)

결과: ArtSource/sfx/ui_click_{a,b,c}.wav, 그리고 고른 것을 Resources/Audio/Sfx/ui_click.wav 로 복사.
  python ArtSource/make_ui_click.py [a|b|c]   (기본 a, 게임에는 h 사용 중)
"""
import os, sys, wave, shutil
import numpy as np

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "sfx")
GAME = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "Audio", "Sfx", "ui_click.wav")
rng = np.random.default_rng(11)


def t_of(sec):
    return np.arange(int(SR * sec)) / SR


def metal_tick(gain=1.0, pitch=1.0, dur=0.09):
    """작은 금속 톱니가 부딪는 소리: 어긋난(비정수배) 울림 몇 개 + 아주 짧은 잡음 어택."""
    t = t_of(dur)
    parts = [(2350, 0.55, 70), (3720, 0.38, 95), (5480, 0.22, 130), (7900, 0.12, 180), (1180, 0.25, 50)]
    x = sum(a * np.sin(2 * np.pi * f * pitch * t + rng.random() * 6) * np.exp(-t * d) for f, a, d in parts)
    click = rng.normal(0, 1, len(t)) * np.exp(-t * 900) * 0.6
    # 잡음을 고음만 남김 (1차 차분)
    click = np.diff(np.concatenate([[0], click]))
    x = x + click
    x *= np.minimum(1, t / 0.0008)
    return x * gain


def place(buf, sig, at):
    i = int(at * SR)
    n = min(len(sig), len(buf) - i)
    buf[i:i + n] += sig[:n]


def room(x, mix=0.16):
    """작은 나무 방 울림 — 짧은 지연 몇 개를 더하는 아주 가벼운 잔향."""
    y = x.copy()
    for ms, g in ((11, 0.5), (17, 0.4), (23, 0.33), (31, 0.27), (43, 0.2), (59, 0.14), (79, 0.09)):
        d = int(SR * ms / 1000)
        y[d:] += x[:-d] * g * mix * 3
    return y


def lowpass(x, k=0.35):
    y = np.empty_like(x); acc = 0.0
    for i, v in enumerate(x):
        acc += k * (v - acc); y[i] = acc
    return y


def soft_body(dur, f=420):
    t = t_of(dur)
    return np.sin(2 * np.pi * f * t) * np.exp(-t * 60) * 0.35


def variant_a():
    buf = np.zeros(int(SR * 0.28))
    place(buf, metal_tick(1.0, 1.0) + np.pad(soft_body(0.06), (0, int(SR * 0.09) - int(SR * 0.06))), 0.0)
    place(buf, metal_tick(0.38, 1.12, 0.06), 0.034)          # 탈진기 되튐
    return room(buf)


def variant_b():
    buf = np.zeros(int(SR * 0.75))
    place(buf, metal_tick(0.8, 1.0), 0.0)
    place(buf, metal_tick(0.3, 1.12, 0.06), 0.03)
    t = t_of(0.7)
    # 오르골 한 음 (G6 근처) — 기음 + 3배 · 5.4배 배음, 부드럽게 사라짐
    f = 1568
    bell = (np.sin(2 * np.pi * f * t) * 0.5 + np.sin(2 * np.pi * f * 3.0 * t) * 0.12 * np.exp(-t * 9)
            + np.sin(2 * np.pi * f * 5.4 * t) * 0.05 * np.exp(-t * 16))
    bell *= np.exp(-t * 6.5) * np.minimum(1, t / 0.004)
    place(buf, bell * 0.55, 0.012)
    return room(buf, 0.2)


def variant_c():
    buf = np.zeros(int(SR * 0.3))
    for k, at in enumerate((0.0, 0.045, 0.09)):
        place(buf, metal_tick(0.75 - k * 0.12, 0.92 + k * 0.05, 0.05), at)
        place(buf, metal_tick(0.22, 1.2, 0.03), at + 0.016)
    return room(buf)


def pluck(f, dur, decay=7.0, bright=1.0):
    """오르골 빗살: 기음 + 비정수 배음, 배음은 빨리 사라짐."""
    t = t_of(dur)
    x = (np.sin(2 * np.pi * f * t) + 0.25 * bright * np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t * 14)
         + 0.1 * bright * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t * 25))
    return x * np.exp(-t * decay) * np.minimum(1, t / 0.002)


def variant_d():
    buf = np.zeros(int(SR * 0.4))
    place(buf, metal_tick(0.5, 0.8, 0.05), 0.0)                 # 걸쇠가 닿음
    snap = metal_tick(1.0, 0.68, 0.12) + soft_body(0.12, 300) * 1.4
    place(buf, snap, 0.022)                                      # 찰칵
    t = t_of(0.3)
    spring = np.sin(2 * np.pi * 2900 * t + 3 * np.sin(2 * np.pi * 37 * t)) * np.exp(-t * 18) * 0.12
    place(buf, spring, 0.03)                                     # 스프링이 잠깐 떨림
    return room(buf, 0.18)


def variant_e():
    buf = np.zeros(int(SR * 0.3))
    t = t_of(0.2)
    body = (np.sin(2 * np.pi * 610 * t) * np.exp(-t * 45) * 0.8 + np.sin(2 * np.pi * 1340 * t) * np.exp(-t * 70) * 0.4
            + np.sin(2 * np.pi * 230 * t) * np.exp(-t * 30) * 0.5)
    knock = np.diff(np.concatenate([[0], rng.normal(0, 1, len(t))])) * np.exp(-t * 700) * 0.35
    place(buf, (body + knock) * np.minimum(1, t / 0.001), 0.0)
    place(buf, metal_tick(0.12, 0.9, 0.04), 0.0)                # 아주 옅은 금속
    return room(lowpass(buf, 0.4), 0.22)


def variant_f():
    buf = np.zeros(int(SR * 0.8))
    place(buf, pluck(1760, 0.7, 7.5) * 0.7, 0.0)                # A6
    place(buf, pluck(2637, 0.6, 9.0) * 0.45, 0.075)              # E7 (5도 위)
    place(buf, metal_tick(0.15, 1.1, 0.03), 0.0)
    return room(buf, 0.22)


def variant_g():
    buf = np.zeros(int(SR * 0.7))
    t = t_of(0.65)
    f = 2093
    glass = (np.sin(2 * np.pi * f * t) * 0.6 + np.sin(2 * np.pi * f * 2.32 * t) * 0.25 * np.exp(-t * 6)
             + np.sin(2 * np.pi * f * 4.25 * t) * 0.12 * np.exp(-t * 12))
    glass *= np.exp(-t * 5.5) * (1 + 0.05 * np.sin(2 * np.pi * 5 * t)) * np.minimum(1, t / 0.001)
    tap = np.diff(np.concatenate([[0], rng.normal(0, 1, len(t))])) * np.exp(-t * 1500) * 0.25
    place(buf, glass + tap, 0.0)
    return room(buf, 0.25)


def variant_h():
    buf = np.zeros(int(SR * 0.35))
    place(buf, metal_tick(0.35, 0.6, 0.05), 0.0)                 # 열쇠가 걸림
    clunk = metal_tick(1.0, 0.42, 0.14) + soft_body(0.14, 180) * 2.2 + soft_body(0.14, 95) * 1.2
    place(buf, clunk, 0.05)                                       # 철컥
    place(buf, metal_tick(0.3, 0.55, 0.05), 0.085)               # 되튐
    return room(lowpass(buf, 0.45), 0.2)


def save(x, path):
    x = lowpass(x, 0.55)                  # 너무 쨍한 끝을 살짝 깎음
    x = x / (np.abs(x).max() + 1e-9) * 0.62
    fade = int(SR * 0.02)
    x[-fade:] *= np.linspace(1, 0, fade)
    d = (x * 32767).astype(np.int16)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name, fn in (("a", variant_a), ("b", variant_b), ("c", variant_c),
                     ("d", variant_d), ("e", variant_e), ("f", variant_f), ("g", variant_g), ("h", variant_h)):
        save(fn(), os.path.join(OUT, f"ui_click_{name}.wav"))
    pick = (sys.argv[1] if len(sys.argv) > 1 else "a").lower()
    shutil.copyfile(os.path.join(OUT, f"ui_click_{pick}.wav"), GAME)
    print("ok ->", pick)
