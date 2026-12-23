"""음원 하나를 끊김 없는 반복용으로 — 끝 XF 초를 처음 XF 초에 겹쳐(같은 힘 크로스페이드) 이음매를 없앰.
  python ArtSource/make_loop.py <in.raw (48kHz 스테레오 f32le)> <out.wav> [겹칠 초=5] [앞에서 자를 초=0]
그 다음 ffmpeg 로 크기를 고르게 · 맞춰서 ogg 로 (make_title_bgm.py 첫머리의 -af 값과 같은 방식)."""
import sys, wave
import numpy as np

SR = 48000
a = np.fromfile(sys.argv[1], np.float32).reshape(-1, 2)
xf = float(sys.argv[3]) if len(sys.argv) > 3 else 5.0
head = float(sys.argv[4]) if len(sys.argv) > 4 else 0.0
a = a[int(head * SR):]
x = int(xf * SR)
n = len(a) - x
out = a[:n].copy()
t = np.linspace(0, np.pi / 2, x)[:, None]
out[:x] = a[:x] * np.sin(t) + a[n:n + x] * np.cos(t)
d = (np.clip(out, -1, 1) * 32767).astype(np.int16)
with wave.open(sys.argv[2], "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
print("ok", round(n / SR, 2), "s")

# concert-hall-tension-ambience (현재 로비 BGM, 2026-12-23):
#   ffmpeg -i 862285__qmtn__concert-hall-tension-ambience.wav -ar 48000 -ac 2 -f f32le hall.raw
#   python ArtSource/make_loop.py hall.raw hall_loop.wav 6
#   ffmpeg -i hall_loop.wav -af "acompressor=threshold=-34dB:ratio=6:knee=8:attack=300:release=2000:detection=rms,volume=9.5dB,alimiter=limit=0.7:attack=5:release=80" -c:a libvorbis -q:a 6 Assets/_Project/Resources/Audio/Bgm/bgm_title.ogg
