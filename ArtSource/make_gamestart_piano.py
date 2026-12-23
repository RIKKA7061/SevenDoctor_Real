"""게임 시작 소리 = 낮은 시네마틱 피아노 첫 타 (sam_kamau-low-end-cinematic-piano-oneshots).

원본은 네 번 친 소리가 이어진 27초 — 첫 타(0~6.6초)만 씁니다.
처음 '궁~' 하는 부분이 크고 묵직해서, 앞쪽 1초 남짓만 이퀄라이저를 깎고(저음 · 고음 선반) 살짝 눌렀다가
뒤로 갈수록 원래 소리로 자연스럽게 돌아오게 섞습니다.

  python -I ArtSource/make_gamestart_piano.py <원본 mp3> <출력 wav>
"""
import subprocess, sys, wave
import numpy as np

FF = "C:/Users/hdgeh/AppData/Local/Microsoft/WinGet/Packages/Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe/ffmpeg-9.0.2-full_build/bin/ffmpeg.exe"
SR = 44100
src, out = sys.argv[1], sys.argv[2]

raw = subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-t", "6.6", "-i", src,
                      "-ac", "2", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
x = np.frombuffer(raw, np.float32).reshape(-1, 2).astype(np.float64)
n = len(x)
t = np.arange(n) / SR

# 깎은 판: 50~250Hz 묵직한 '궁' -7dB, 2kHz 위 딱딱한 타건 -4dB, 그 사이 약간 -2dB
f = np.fft.rfftfreq(n, 1 / SR)
def db(v): return 10 ** (v / 20)
low = 1 / (1 + (f / 260) ** 4)            # 260Hz 아래 비중
high = 1 / (1 + (2000 / np.maximum(f, 1)) ** 4)
gain = db(-7) * low + db(-4) * high + db(-2) * (1 - low - high).clip(0)
soft = np.stack([np.fft.irfft(np.fft.rfft(x[:, c]) * gain, n) for c in range(2)], 1)

# 앞 0.45초는 깎은 판만, 1.6초까지 원래 소리로 서서히 (코사인 곡선)
w = np.clip((t - 0.45) / (1.6 - 0.45), 0, 1)
w = 0.5 - 0.5 * np.cos(np.pi * w)
y = soft * (1 - w)[:, None] + x * w[:, None]

# 타건 순간 살짝 둥글게 (처음 25ms 부드럽게 올라옴) + 끝 1.2초 페이드
y *= np.minimum(1, t / 0.025)[:, None]
fade = int(SR * 1.2)
y[-fade:] *= np.linspace(1, 0, fade)[:, None] ** 2

y = y / np.abs(y).max() * db(-4.5)          # 꼭대기 -4.5dB (예전 합성 시작음보다 낮게)
d = (y * 32767).astype(np.int16)
with wave.open(out, "wb") as wv:
    wv.setnchannels(2); wv.setsampwidth(2); wv.setframerate(SR); wv.writeframes(d.tobytes())

def rms(a, b):
    s = y[int(a * SR):int(b * SR)]
    return round(20 * np.log10(np.sqrt((s ** 2).mean()) + 1e-9), 1)
print("rms 0-0.5:", rms(0, .5), " 0.5-1.5:", rms(.5, 1.5), " 1.5-3:", rms(1.5, 3), " len", round(n / SR, 2))
