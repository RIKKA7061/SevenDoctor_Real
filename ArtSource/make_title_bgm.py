"""로비 BGM = 낡은 연구실 분위기 음악(old-lab) + 증기 시계 째깍 소리(steampunk clock) 를 섞은 끊김 없는 반복.

  python ArtSource/make_title_bgm.py <lab.raw> <clock.raw> <out.wav>
  그 다음 ffmpeg: -af "acompressor=threshold=-28dB:ratio=10:knee=8:attack=300:release=2000:detection=rms,volume=3dB,alimiter=limit=0.7:attack=5:release=80"   (큰 부분을 눌러 고르게) -c:a libvorbis -q:a 6 → Audio/Bgm/bgm_title.ogg
  (raw = ffmpeg 로 48kHz 스테레오 f32le 로 푼 것)

  · 연구실 음악: 앞뒤 무음을 잘라 내고, 끝 4초를 처음 4초에 겹쳐(크로스페이드) 이음매가 없게
  · 시계: 20초 반복 소리를 정확히 20초 단위로 이어 붙임 — 전체 길이를 정수 초로 맞춰 째깍 박자가 이음매에서도 일정
  · 시계는 뒤에서 은은하게(-9dB, 고음 조금 깎음), 음악이 주인공
"""
import sys
import numpy as np

SR = 48000
CLOCK_GAIN = 0.0   # 시계 째깍 소리 크기 — 0 = 뺌 (2026-12-23 시끄럽다고 해서 뺌)
lab = np.fromfile(sys.argv[1], np.float32).reshape(-1, 2)
clock = np.fromfile(sys.argv[2], np.float32).reshape(-1, 2)

START, LOOP, XF = 2.7, 145.0, 4.0                         # 초
n, x, s0 = int(LOOP * SR), int(XF * SR), int(START * SR)
a = lab[s0:s0 + n + x]
bed = a[:n].copy()
t = np.linspace(0, np.pi / 2, x)[:, None]
bed[:x] = a[:x] * np.sin(t) + a[n:n + x] * np.cos(t)      # 같은 힘으로 이어지는 크로스페이드

def lfilter_1pole(y, k):
    """1차 저역 통과를 빠르게 (블록 누적)."""
    out = np.empty_like(y); acc = 0.0
    for i in range(0, len(y), 4096):
        blk = y[i:i + 4096]
        for j, v in enumerate(blk):
            acc += k * (v - acc); out[i + j] = acc
    return out


unit = clock[:int(20.0 * SR)]
tick = np.tile(unit, (int(np.ceil(n / len(unit))), 1))[:n]
# 고음 살짝 깎기 (1차 저역 통과)
k = 0.45
for c in range(2):
    y = tick[:, c]; acc = 0.0
    out = np.empty_like(y)
    tick[:, c] = lfilter_1pole(y, k)

mix = bed / (np.sqrt((bed ** 2).mean()) + 1e-9) * 0.12 + tick / (np.sqrt((tick ** 2).mean()) + 1e-9) * 0.12 * CLOCK_GAIN
peak = np.abs(mix).max()
if peak > 0.89:
    mix *= 0.89 / peak
import wave
d = (np.clip(mix, -1, 1) * 32767).astype(np.int16)
with wave.open(sys.argv[3], "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
print("ok", len(mix) / SR, "s, peak", peak)
