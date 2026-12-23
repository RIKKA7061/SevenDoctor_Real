# 소품 · 인물 다시 그리기 — AI 프롬프트와 파일 목록 (2026-12-23)

`게임_UI_AI_프롬프트.md` 의 **0번 공통 문장**과 같은 그림체입니다. 배경은 **투명 PNG**가 가장 좋고, 안 되면 #FF00FF 마젠타 단색이면 됩니다.

---

## 1. 기동 레버 (`Props/prop_lever.png`) ★

지금 레버는 회색 상자에 빨간 공이 달린 평범한 모양이라, 구리 타임머신과 어울리지 않습니다.
연구실 그림 속 타임머신 **오른쪽 바닥**에 서는 소품입니다. 화면에서는 약 **170×300 px**로 보이고, 원본은 **세로 1024 px** 이상이면 좋습니다.

```
Game prop sprite for a 2D mystery adventure game, hand-drawn cartoon style matching a cel-shaded steampunk laboratory background:
bold dark-brown outlines, flat shading with soft warm highlights.
A tall steampunk time-machine ignition lever standing on the floor, front three-quarter view.
Base: a heavy riveted copper-and-brass housing shaped like a small pedestal, with a curved slot on top,
a round pressure gauge with a needle on the front, two tiny indicator lamps (one amber, one cyan glowing softly),
and a small gear exposed on the side.
Lever arm: a polished brass rod angled back about 30 degrees, ending in a dark wooden handle grip with brass ferrules,
or a cut cyan crystal knob that glows faintly (same cyan as the time machine's crystal, #7FE3E8).
A thin braided cable runs from the base toward the left (cut off at the image edge).
Aged copper patina in the crevices, warm lamp light from upper left.
Tall portrait composition, the whole object visible with a little margin, no floor shadow, no background.
No text, no letters, no numbers, no watermark. Transparent background (or flat #FF00FF magenta background).
```

**두 장 받으면 더 좋은 것:** 레버를 당긴 장면이 있어서, 같은 레버로 **손잡이가 앞으로 당겨진 그림**도 한 장 받으면 당길 때 바꿔 끼울 수 있습니다. 위 프롬프트 끝에 아래 줄을 더해 주세요.

```
Same lever, same angle and size, but the lever arm pulled fully forward toward the viewer, both lamps glowing bright cyan, the gauge needle in the red.
```

---

## 2. 크로나를 매끈하게 — 먼저 해 본 것

크로나 테두리가 계단처럼 깨져 보인 건 그림 탓보다는 **가져오기 설정** 탓이 큽니다.
- 원본(700×1200)을 화면에서 약 절반 크기로 줄여 그리는데, 밉맵이 꺼져 있었습니다. 밉맵이 없으면 줄일 때 픽셀을 건너뛰어 테두리가 자글자글해집니다.
- 압축 때문에 굵은 선 가장자리에 얼룩도 생기고 있었습니다.

→ 인물 · 초상 · 얼굴 · 소품 · 로봇 · 증거 · UI 그림 130장을 **밉맵 + 트라이리니어**로 바꾸고, 인물 · 소품은 **무압축**으로 바꿨습니다.
**Unity에서 먼저 확인해 보세요.** 그래도 거칠면 아래 목록대로 다시 받으면 됩니다.

---

## 3. 다시 받을 때 — 크로나 파일 목록 (시트)

ChatGPT에 아래 표와 **지금 그림(`Portraits/doctor.png`)을 함께** 주세요. "이 캐릭터를 같은 포즈 · 같은 크기 · 같은 위치로, 더 깨끗한 선으로 다시 그려 달라"고 하면 됩니다.

| 파일 | 크기 | 내용 | 주의 |
|---|---|---|---|
| `Portraits/doctor.png` | 700×1200 | 정면 전신 (기본) | ★ 가장 많이 보임 |
| `Portraits/doctor_mouth.png` | 700×1200 | 입만 벌린 겹침 그림 (나머지는 투명) | 기본 그림과 **입 위치가 픽셀 단위로 같아야** 함 |
| `Portraits/doctor_side_left.png` | 700×1200 | 왼쪽을 보는 옆모습 | |
| `Portraits/doctor_side_left_mouth.png` | 700×1200 | 위의 입 겹침 | 위치 같게 |
| `Portraits/doctor_side_right.png` | 700×1200 | 오른쪽을 보는 옆모습 | |
| `Portraits/doctor_side_right_mouth.png` | 700×1200 | 위의 입 겹침 | 위치 같게 |
| `Portraits/doctor_back.png` | 700×1200 | 뒷모습 | |
| `Characters/doctor.png` | 700×1200 | 방에 서 있는 그림 | 초상과 같은 그림이면 같은 파일로 둬도 됨 |

**공통 조건 (ChatGPT에 같이 적기)**
- 캔버스 **700×1200**, 투명 배경, 발끝이 아래에서 같은 높이, 머리 위 여백도 같게 (파일마다 인물 위치가 달라지면 화면에서 튑니다)
- 선은 굵고 깨끗하게, 가장자리 계단 없이 (안티에일리어싱)
- 그림자 · 바닥 · 글자 없음

**입 겹침 그림이 어렵다면:** 입 그림은 빼고 기본 · 옆 · 뒤 4장만 받아도 됩니다. 그때는 말할 때 입이 안 움직이고, 나머지는 제가 맞춰 둡니다.

---

## 4. 나머지 배경 없는 그림

같은 방법으로 다시 받을 수 있는 그림들입니다. 크기는 지금 파일 크기이고, 더 크게 받아도 제가 줄입니다.

| 폴더 | 파일 | 크기 |
|---|---|---|
| Portraits | 다른 일곱 인물 (arrogance · greed · lust · pride · sloth · sorrow · wrath) — 각자 크로나와 같은 7장 구성 | 700×1200 |
| Characters | envy · greed · lust · pride · sloth · sorrow · wrath | 700×1200 |
| Faces | angry · normal · sad · sleepy · surprised (얼굴 겹침) | 700×1200 |
| Bot | bot_body + 얼굴 6종 (curious · happy · hint · normal · panic · sleepy) | 420×500 |
| Props | calendar · candles · clock · exit · gift · invitation · lever · marker · records · secret_stairs · token_doctor · trophy · vault · watch | 128~512 |

순서는 **레버 → 크로나 → 로봇 → 다른 인물** 을 추천합니다 (첫 화면에 보이는 순서).
