# 게임 화면 UI — AI 그림 프롬프트 (2026-12-23)

목표: 게임 속 UI를 **글자 대신 아이콘** 위주로 바꾸고, 윗줄 판넬 없이 배경 그림이 위까지 보이게 합니다.
대화창은 연구실 그림체(손으로 그린 굵은 외곽선, 구리·놋쇠 스팀펑크, 짙은 보라)에 맞춘 장식 틀로 바꿉니다.

- 윗줄 판넬은 코드에서 이미 뺐습니다. 방 이름은 왼쪽 위에 테두리 글자로 남아 있습니다.
- 그림이 오면 제가 잘라서 `Resources/Art/UI/` 에 넣고 코드에 연결합니다.
- **배경은 투명 PNG**가 가장 좋습니다. 투명이 안 되는 도구라면 **단색 배경(#FF00FF 마젠타)** 위에 그려 주세요. 제가 따냅니다.
- 그림 안에 **글자를 넣지 마세요.** 이름이나 대사는 게임이 따로 씁니다.

---

## 0. 모든 그림에 공통으로 붙일 문장 (스타일 고정)

```
Game UI asset for a 2D mystery adventure game set in an underground steampunk time-machine laboratory.
Hand-drawn cartoon style matching a cel-shaded background: bold dark-brown outlines, flat shading with soft highlights.
Materials: aged copper and polished brass with tiny rivets and small gear motifs, inlaid with deep plum-purple enamel (#2A1A33 to #3D2647).
Accent glow: a little soft cyan crystal light (#7FE3E8) used sparingly. Warm lamp-lit highlights on the metal edges.
Elegant, slightly mysterious, not cluttered. Clean silhouette, crisp edges, readable at small size.
No text, no letters, no numbers, no watermark. Isolated on a transparent background (or flat #FF00FF magenta background).
Front view, flat orthographic, no perspective, no drop shadow outside the object.
```

---

## 1. 오른쪽 위 아이콘 버튼 4개 ★ 가장 중요

시안 이미지처럼 **둥근 모서리 사각 틀 안에 아이콘 하나**씩 들어갑니다. 틀은 넷 다 똑같고 안의 아이콘만 다릅니다.

| 파일 이름 | 하는 일 | 아이콘 |
|---|---|---|
| `hud_btn_menu` | 메뉴 (설정 · 저장 · 타이틀로) | 톱니바퀴 |
| `hud_btn_log` | 대화 기록 | 펼친 책 |
| `hud_btn_map` | 지도 | 접힌 지도 |
| `hud_btn_notebook` | 수첩 (증거) | 문서 + 돋보기 |

한 장에 넷을 나란히 그려도 되고, 따로따로 그려도 됩니다. 크기는 버튼 하나에 **512×512** 이상이면 좋습니다.

```
[공통 문장 0]
A set of four square icon buttons with rounded corners, arranged in a single row with equal spacing, all four using the exact same frame.
Frame: a thick ornate brass bezel with a thin copper inner rim, four tiny rivets at the corners, small filigree notches at the middle of each side, deep plum-purple enamel face.
Icons inside, centered, cream-gold metal (#F2D9A6) with dark outlines, large and bold so they read at 64 pixels:
1) a cogwheel gear (settings/menu),
2) an open book (dialogue log),
3) a folded treasure map with a dotted route (map),
4) a sheet of paper with a magnifying glass over it (evidence notebook).
Consistent line weight and lighting across all four. Icon fills about 60% of the face.
```

**마우스 올렸을 때 그림 (선택):** 같은 프롬프트에 아래 줄을 더해 한 번 더 뽑으면, 마우스를 올렸을 때 그 그림으로 서서히 바뀌게 합니다. 없으면 코드로 살짝 밝혀서 처리합니다.

```
Same four buttons, hover state: the brass bezel glows warmly, the icon is brighter, a faint cyan rim light around the enamel face.
```

**증거 개수 표시:** 수첩 버튼 오른쪽 아래에 작은 숫자 배지를 코드로 붙일 예정입니다. 배지 그림도 원하면 함께 뽑아 주세요.

```
[공통 문장 0]
A tiny round badge, brass ring with a cyan enamel center, empty in the middle (no number), 128x128.
```

---

## 2. 대화창 틀 ★ 가장 중요

화면 아래쪽 가로로 긴 창입니다 (게임에서는 약 **1820×300 px**). 가운데가 늘어나도 깨지지 않게 **장식은 네 모서리와 가운데 아래에만** 두고, 긴 변은 단순하게 해 주세요.

```
[공통 문장 0]
A wide horizontal dialogue box frame for a visual novel, aspect ratio about 6:1, filling the canvas width.
Thin double border of brass and copper with small ornate corner pieces (curled filigree with a tiny gear at each corner).
At the bottom center of the border, a small brass hourglass emblem breaking the line.
Long edges kept simple and uniform so the frame can be stretched horizontally (9-slice friendly).
Interior: deep plum-purple, slightly translucent feeling, very subtle faint pattern of gears and clock hands at 8% opacity, darker toward the bottom.
Plenty of empty space inside for two or three lines of text. No text.
```

---

## 3. 이름표

대화창 왼쪽 위에 걸치는 이름표입니다 (게임에서는 약 **330×70 px**). 왼쪽 끝에 작은 톱니 문장이 있고, 오른쪽은 리본처럼 뾰족하게 끝납니다.

```
[공통 문장 0]
A horizontal name plate banner for a character name, aspect ratio about 5:1.
Left end: a round brass medallion with a small gear and crossed clock hands engraved.
Body: a plum-purple enamel ribbon with a thin brass edge, the right end cut into a pointed arrow shape.
Empty center for a name. No text.
```

---

## 4. 작은 부품 (선택)

```
[공통 문장 0]
Small UI parts sheet, each isolated with spacing:
1) a downward pointing triangle "next" indicator in cream-gold with a soft glow (64x64),
2) a thin horizontal brass divider line with a tiny gear in the middle (512x32).
```

---

## 그림 받은 뒤 제가 할 일

1. 투명 처리 · 자르기 · 크기 맞추기 (`ArtSource/` 에 원본, `Resources/Art/UI/` 에 게임용)
2. 윗줄 글자 버튼 4개를 아이콘 버튼으로 교체 (마우스 올리면 이름이 작은 말풍선으로 뜨게)
3. 대화창 · 이름표 · ▼ 를 새 그림으로 교체 (이름표 색은 인물 대사색을 살짝 섞음)
4. 증거 개수는 수첩 버튼 위 작은 배지로

---

# 2차 — 증거 노트 · 대화 기록 · 도우미 로봇 (2026-12-23)

세 창 모두 지금은 단색 네모 상자입니다. 대화창과 같은 집안(구리 · 놋쇠 틀 + 짙은 보라 안쪽)으로 맞춥니다.
**공통 문장 0** 을 맨 앞에 붙이고, 아래 문장을 이어 붙이세요. 안쪽은 비워 두세요 — 목록과 글자는 게임이 씁니다.

## 5. 증거 노트 ★

화면 가운데 큰 창 (게임 속 1520×880). 왼쪽은 증거 카드 목록, 오른쪽은 고른 증거의 그림과 설명입니다.

**5-1. 노트 판 (가로 3:1.75, 1600×920 이상)**
```
[공통 문장 0]
A large open detective's casebook used as a full-screen game panel, landscape (aspect 1.74:1).
Two pages side by side inside a brass-and-copper frame with riveted corners and small gear ornaments at the four corners.
Left page slightly wider (56%), right page 44%, separated by a thin brass spine with a tiny clock gear in the middle.
Page surfaces are dark plum-purple leather-paper with very subtle grid lines, mostly plain so text stays readable.
A small empty brass title plate at the top-left of the left page. Empty space inside both pages.
```

**5-2. 증거 카드 칸 (240×96 비율 2.5:1, 512×205)**  — 목록의 한 칸. 기본 / 골랐을 때 두 장
```
[공통 문장 0]
Two small horizontal card slots side by side for a game inventory list, aspect 2.5:1 each.
Left: a dark plum card with a thin brass border and a small square brass-framed icon window on its left end, empty.
Right: the same card in its selected state — brighter brass border with a soft warm-gold glow around the edge.
Empty inside, no icons, no text.
```

**5-3. 증거 그림 액자 (정사각, 512×512)**  — 오른쪽 위, 증거 그림이 들어가는 자리
```
[공통 문장 0]
A square ornate brass picture frame with a magnifying-glass motif at the bottom-right corner and tiny rivets,
transparent empty center (the inside must be fully transparent), thin dark-plum inner bevel.
```

## 6. 대화 기록

화면 가운데 큰 창 (게임 속 1520×940), 위에서 아래로 대사가 쌓이고 오른쪽에 스크롤 막대가 있습니다.

**6-1. 기록 판 (1.62:1, 1600×990 이상)**
```
[공통 문장 0]
A wide unrolled scroll of dark plum-purple parchment stretched in a brass-and-copper frame, used as a large game panel, aspect 1.62:1 (landscape).
Top and bottom edges are brass rollers with small gear caps at both ends. A small empty brass title plate at the top center.
A thin vertical brass rail along the right inner edge for a scrollbar. Plain, readable inside, very subtle paper texture.
```

**6-2. 스크롤 손잡이 + 줄 구분선 (한 장에 따로따로)**
```
[공통 문장 0]
Small UI parts sheet, each isolated with spacing:
1) a vertical brass scrollbar handle shaped like a small pressure-gauge slider with a cyan crystal dot in the middle (32x128),
2) a very thin horizontal divider line in faded brass with tiny dots at the ends (1024x16).
```

## 7. 도우미 로봇 (말풍선 · 메뉴 창)

**7-1. 말풍선 (게임 속 660×150, 4.4:1 — 1320×300)**  — 로봇의 **왼쪽 위**에 뜹니다. 꼬리는 **오른쪽 아래**
```
[공통 문장 0]
A wide speech bubble for a small helper robot, aspect 4.4:1, rounded rectangle made of thin brass with a dark plum-purple glass inside (slightly translucent look).
A short pointed tail at the bottom-right corner pointing down-right toward the robot.
Small rivets on the corners and a tiny antenna-signal motif (three small arcs) at the top-left edge, glowing soft cyan.
Empty inside.
```

**7-2. 로봇 메뉴 창 (게임 속 520×470 — 1040×940)**  — 로봇을 누르면 뜨는 창. 위에 로봇 얼굴, 아래 버튼 2개
```
[공통 문장 0]
A compact vertical control panel for a helper robot, aspect 1.1:1, brass and copper casing with rounded corners, riveted edges,
a round porthole window at the top center (empty, transparent inside) where the robot's face will show,
two small cyan indicator lights on either side of the porthole, dark plum-purple metal face plate below with empty space.
```

**7-3. 메뉴 버튼 (게임 속 400×76, 5.3:1 — 800×150)**  — 기본 / 마우스 올렸을 때 두 장
```
[공통 문장 0]
Two wide pill-shaped buttons stacked with spacing, aspect 5.3:1 each.
Top: dark plum enamel button with a thin brass rim. Bottom: the same button in hover state, brighter brass rim and a soft cyan glow along the edge.
Empty inside, no icons, no text.
```

**7-4. 닫기 버튼 (세 창 공통, 128×128)**
```
[공통 문장 0]
A small round brass button with a dark plum center and a crossed "X" made of two thin brass rods, soft rim highlight.
```

## 2차 그림 받은 뒤 제가 할 일

1. 투명 처리 · 자르기 → `Resources/Art/UI/nb_*` (노트), `log_*` (기록), `bot_*` (로봇), `ui_close`
2. 노트: 판 · 카드 칸(고름 표시) · 그림 액자 · 닫기 아이콘으로 교체, 제목은 이름판 위에
3. 기록: 판 · 스크롤 손잡이 · 줄 구분선 교체, 화자 이름은 인물 대사색
4. 로봇: 말풍선(꼬리 방향 맞춤) · 메뉴 창(얼굴은 둥근 창 안) · 버튼 2개 교체
