# 소품 · 인물 다시 그리기 — AI 프롬프트와 파일 목록 (2026-12-23)

`게임_UI_AI_프롬프트.md` 의 **0번 공통 문장**과 같은 그림체입니다. 배경은 **투명 PNG**가 가장 좋고, 안 되면 #FF00FF 마젠타 단색이면 됩니다.

---

## 1. 기동 레버 (`Props/prop_lever.png`) ★

지금 레버는 회색 상자에 빨간 공이 달린 평범한 모양이라, 구리 타임머신과 어울리지 않습니다.
연구실 그림 속 타임머신 **오른쪽 바닥**에 서는 소품입니다. 화면에서는 약 **170×300 px**로 보이고, 원본은 **세로 1024 px** 이상이면 좋습니다.

**연구실 그림에 맞춘 판 (2차):** 연구실 배경은 매끈한 셀 그림이 아니라 **잉크 펜 선이 살짝 거친 손그림 + 붓으로 칠한 듯한 탁한 색**입니다. 아래 프롬프트는 그 느낌과 타임머신의 리벳·구리판·청록 크리스털을 그대로 따라가도록 맞췄습니다. 연구실 그림(`bg_lab.png`)을 **참고 이미지로 같이 올리면** 훨씬 잘 맞습니다.

```
Single game prop sprite for a 2D hand-drawn mystery adventure game.
Match the attached basement laboratory background exactly: sketchy dark-brown ink linework with slightly uneven pen strokes,
painterly muted colors, soft grainy shading, dim warm tungsten lamp light from the upper left, cool cyan glow accents.
Subject: the floor-standing ignition lever of a copper steampunk time machine, front three-quarter view, eye level slightly above.
Base: a squat cylindrical copper pedestal built from the same riveted copper plates and brass bands as the time machine,
bolted to a small round iron floor plate with four bolts. On top, a brass collar with a curved guide slot.
Front: a small round brass pressure gauge with a cream dial and a black needle (no numbers), and below it two tiny glass indicator lamps,
one amber, one dark cyan. A short curved copper pipe on the side and one thick rubber cable leaving the base to the left, cut off at the image edge.
Lever arm: a thick brass rod tilted back about 25 degrees, ending in a worn dark-wood handle with brass ferrules,
topped by a small cut cyan crystal (same glowing cyan as the time machine's crystal, #7FE3E8) with a faint glow.
Wear and age: green patina in the seams, scratches, a few drips of oil, a paper tag tied with string to the arm (blank, no writing).
Tall portrait composition, about 1 : 1.8, the whole object visible with a small margin, no floor, no cast shadow, no room, no background.
No text, no letters, no numbers, no watermark. Transparent background (or flat #FF00FF magenta background).
```

**두 장 받으면 더 좋은 것:** 레버를 당긴 장면이 있어서, 같은 레버로 **손잡이가 앞으로 당겨진 그림**도 한 장 받으면 당길 때 바꿔 끼울 수 있습니다. 첫 그림을 참고 이미지로 넣고 아래를 쓰세요.

```
The exact same lever from the attached image, identical style, size, angle and framing.
Only change: the lever arm is pulled fully forward and down toward the viewer, the crystal and both indicator lamps glowing bright cyan,
the gauge needle pinned in the far right, a few small blue sparks around the guide slot.
Transparent background (or flat #FF00FF magenta background). No text.
```

<details><summary>예전 판 (셀 그림체)</summary>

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

</details>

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

---

## 5. 앞마당 저택 배경 (`Backgrounds/bg_front.png`) ★

지금 앞마당은 네모 도형으로 만든 임시 그림입니다. 연구실(`bg_lab.png`)과 같은 손그림 배경으로 바꿉니다.
**1920×1080** (16:9). 연구실 그림을 **참고 이미지로 같이 올리면** 그림체가 맞습니다.

게임 좌표에 맞춰야 하는 자리 (왼쪽 위가 0%):
- **현관문**: 가로 **53~60%**, 세로 **56~75%** — 문을 누르는 영역입니다. 문 아래 끝이 세로 75%.
- **바르톨라가 서는 자리**: 가로 **69~82%**, 세로 **43~81%** — 비워 두고, 발밑(세로 약 80%)은 평평한 돌길.
- **오른쪽 위**: HUD 아이콘 4개가 놓이니 하늘만 있게. **왼쪽 위**: 방 이름 글자가 놓이니 어둡게.

```
2D background art for a hand-drawn mystery adventure game, 1920x1080, 16:9.
Match the attached basement laboratory background exactly: sketchy dark-brown ink linework with slightly uneven pen strokes,
painterly muted colors, soft grainy shading, the same cartoon proportions and level of detail.
Scene: the front yard of an old, slightly crooked Victorian-gothic mansion at night, seen from the front lawn at standing eye level.
The mansion fills the middle of the image: three stories, a tall central tower with a pointed roof and a weather vane,
two lower side wings with steep slate roofs, crooked chimneys, dark timber and weathered stone walls with ivy climbing the corners.
Windows: most dark, five or six glowing warm amber, one small attic window glowing faint cyan.
Front door: a tall arched double wooden door with iron studs and a brass knocker, under a small porch roof with two thin pillars
and a hanging oil lantern casting warm light. The door is slightly right of center: horizontally from 53% to 60% of the image width,
its bottom edge at 75% of the image height, three short stone steps in front of it.
A flagstone path runs from the bottom center of the image to the steps, widening into a flat stone courtyard to the right of the door
(around 69% to 82% of the width), left empty for a character to stand.
Foreground: a low wrought-iron fence with a half-open gate at the bottom edge, overgrown hedges, a few dead leaves, an old stone bird bath on the left.
Sky: deep blue-violet night with a large pale full moon upper right behind thin clouds, a few bare tree branches framing the left edge.
Lighting: cool moonlight from the upper right, warm lantern and window light pools on the path, light fog low on the ground.
Keep the top-left corner dark and the top-right corner plain sky (UI goes there).
No people, no characters, no animals, no text, no letters, no signs, no watermark.
```

**받으면:** 파일을 보내 주시면 1920×1080 으로 맞춰 `bg_front.png` 를 바꾸고, 문 위치가 어긋나면 핫스팟 좌표를 그림에 맞게 고칩니다.
