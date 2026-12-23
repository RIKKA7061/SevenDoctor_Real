# 시작 화면 연출용 AI 그림 프롬프트

시작 화면 배경(`ArtSource/title_target_v2.webp`)과 **같은 그림체 · 같은 구도**로 레이어를 따로 뽑기 위한 프롬프트입니다.
이미지 생성 AI에 **배경 그림을 참조 이미지로 같이 넣고** 쓰세요 (Midjourney `--cref/--sref`, GPT 이미지 편집, Nano Banana 등).

공통 규칙 (모든 프롬프트 끝에 붙이기):

```
same art style, same color palette and same lighting as the reference image,
soft anime-style digital painting, muted lavender and deep violet palette, warm candle accents,
isolated on a fully transparent background (PNG with alpha), no background, no text, no watermark, no frame,
high resolution, clean soft edges
```

> 투명 배경이 안 되는 툴이면 **순수 초록(#00FF00) 배경**으로 뽑아 주세요. 제가 키잉해서 투명하게 만듭니다.
> 받은 파일은 `ArtSource/` 에 넣고 알려 주시면 잘라서 연결합니다.

---

## 1. 로고 레이어 (3단계: 로고 둥실 · 별 반짝임에 필요) ★ 가장 중요

배경에서 로고를 깨끗이 떼어 낼 수 없어서(뒤 벽 · 빛과 섞여 있음) 따로 뽑아야 합니다. 2장이 필요합니다.

**1-A. 로고 본체 (별 빼고)**
```
The game logo "Rewind Manor" exactly as in the reference image: the elegant cream serif title text "Rewind Manor"
with the small rewind double-arrow, the subtitle "— A TIME PUZZLE —", the round arched window with the moonlit manor
silhouette inside, the thin circular ring, the silver hourglass on the left and the white lily at its base,
the two long four-pointed light stars above and below the ring.
WITHOUT the seven small colored gem stars on the right side of the ring.
Front view, centered, same proportions as the reference, 2048x2048,
isolated on a fully transparent background
```

**1-B. 일곱 개 보석 별 (따로따로)**
```
Seven small four-pointed gem stars from the reference logo, in a horizontal row with wide even spacing,
colors in this order: ruby red, amber gold, emerald green, magenta pink, silver grey, pale gold, sapphire blue.
Faceted crystal look with a soft inner glow, each star the same size, 2048x512,
isolated on a fully transparent background
```
→ 별마다 따로 반짝이게(시간차 발광) 만들 수 있습니다.

**1-C. (선택) 로고 뒤 빈 배경** — 로고 자리를 비운 배경. 없으면 제가 주변 색으로 메웁니다(약간 흐려짐).
```
The exact same scene as the reference image but with the logo, ring, hourglass, stars and lily completely removed,
showing only the dark violet study wall, bookshelf shadows and soft ambient light where the logo was,
same framing 16:9, 3840x2160
```

---

## 2. 바람 연출을 더 자연스럽게 (선택)

지금은 배경에서 밝기로 잎을 떼어 내서(가장자리가 살짝 뭉개질 수 있음) 그대로 흔들고 있습니다.
아래를 받으면 잎 가장자리가 선명해지고, 앞 · 뒤 두 겹으로 다르게 흔들 수 있습니다.

**2-A. 덩굴 (왼쪽 위에 매달린 잎)**
```
Hanging ivy vine with pale lavender heart-shaped leaves and thin dark stems, drooping from the top-left corner,
exactly matching the foliage in the top-left of the reference image, soft moonlight rim on the leaves,
1600x1400, isolated on a fully transparent background
```

**2-B. 백합 (오른쪽 아래, 흐린 앞 배경)**
```
Two soft out-of-focus pale lavender lily flowers with long petals and a few leaves, rising from the bottom edge,
matching the blurred foreground lilies in the bottom-right of the reference image, shallow depth of field blur,
1000x1000, isolated on a fully transparent background
```

**2-C. 꽃잎 낱장 6장 (날아다니는 꽃잎)**
```
Six single loose lily petals and small lavender leaves, each separate with wide spacing in a 3x2 grid,
different angles (flat, curled, side view), pale lavender, soft pink and ivory colors, slightly translucent,
gentle soft shading, 1536x1024, isolated on a fully transparent background
```
→ 지금은 제가 그린 단순한 물방울 꽃잎 3장입니다. 이걸 받으면 훨씬 그림과 어울립니다.

---

## 3. 빛을 더 그림답게 (선택)

**3-A. 창 빛줄기 (갓 레이)**
```
Volumetric god rays: soft diagonal beams of pale violet moonlight streaming down from an upper-right window,
three or four beams of different widths with dust haze, fading toward the bottom,
pure light only on a pure black background, 1024x2048
```
→ 검은 배경 그대로 주세요. 더하기 빛이라 검은색은 투명처럼 보입니다.

**3-B. 바닥 안개**
```
Thin low-lying mist / fog band, soft wispy horizontal shapes, pale lavender, seamless tileable horizontally,
pure white-lavender mist on a pure black background, 2048x512
```
→ 바닥 쪽에 천천히 흘러가게 깔 수 있습니다.

---

## 4. 시차 레이어 (4단계: 마우스 따라 살짝 움직이는 2.5D)

배경을 깊이별로 나눈 그림이 필요합니다. 같은 장면을 아래 5장으로 (모두 3840x2160, 같은 구도):

| 레이어 | 내용 | 배경 |
|---|---|---|
| L0 먼 배경 | 창 · 벽 · 책장 (가장 뒤) | 꽉 찬 그림 |
| L1 중간 | 책상 · 지구본 · 랜턴 · 잉크병 · 편지 | 투명 |
| L2 로고 | 1-A 와 같음 | 투명 |
| L3 앞 식물 | 덩굴 · 백합 | 투명 |
| L4 가장 앞 | 흐린 꽃잎 · 빛 알갱이 | 투명 |

```
Layer [L0~L4 이름] of a 2.5D parallax menu scene, exactly the same framing as the reference image,
containing ONLY: [위 표의 내용], everything else removed [and transparent],
16:9, 3840x2160
```

---

## 5. 로고에서 백합 빼기

지금 로고 왼쪽 아래(모래시계 받침)에 백합이 걸쳐 있습니다. 그냥 지우면 그 뒤의 모래시계 받침 · 고리 선 · 리본이 비어서,
**지금 로고 그림(`ArtSource/title_layers/logo.webp`)을 그대로 올리고 백합만 지워 달라고(인페인팅)** 하는 게 가장 깔끔합니다.
새로 그리게 하면 글씨 · 배치가 바뀌어서 쓸 수 없습니다 (예전 금박 그림처럼).

ChatGPT 이미지 · Gemini 처럼 '올린 그림 고치기' 가 되는 곳에 logo.webp 를 올리고:

```
Edit this exact image. Remove ONLY the white lily flower and its purple leaves at the
lower-left (in front of the hourglass base). Repaint what was hidden behind it so it
continues naturally: the hourglass's round pedestal, the curved purple ribbon, and the
thin cream ring line. Keep everything else pixel-identical: same "Rewind Manor" lettering,
same position, same size, same colors, same hourglass, same window and castle.
Keep the transparent background. Output PNG, same size (1254x1254).
```

받으면 `ArtSource/title_layers/logo.webp` 를 덮어쓰고 알려 주세요 (위치 · 크기가 그대로면 코드 수정 없이 바로 들어갑니다).

---

## 6. 연구실 그림체에 맞춘 새 로고 · 배경 (방향 바꾸기)

게임 본편(연구실 · 저택)은 **손그림 카툰 + 구리 · 황동 스팀펑크 타임머신** 그림체인데, 지금 시작 화면은
부드러운 애니 수채 + 촛불 · 편지(아날로그 미스터리) 라서 따로 놉니다. "타임머신을 만든 박사들의 이야기" 가
첫 화면에서 바로 읽히도록, **본편 연구실 그림을 참조 이미지로 넣고** 아래 두 장을 새로 받아 주세요.

참조로 넣을 그림: `Assets/_Project/Resources/Art/Backgrounds/bg_lab.png` (연구실 — 구리 타임머신, 시계 문자판, 파란 크리스털, 레버)

공통 규칙 (6-A · 6-B 끝에 붙이기 — 위쪽 공통 규칙 대신 이걸 씁니다):

```
match the reference image's art style exactly: hand-drawn cartoon illustration with bold ink outlines,
textured painterly shading, steampunk workshop look, copper and brass metal, rivets, pipes and gears,
warm amber bulb light mixed with cool teal crystal glow, slightly dark and mysterious mood,
high resolution, no watermark
```

**6-A. 로고 (투명 배경)** — 로고 자체가 '타임머신의 시계 문자판' 이 되게

```
Game title logo "Rewind Manor" with the subtitle "A TIME PUZZLE" underneath.
The logo is built around a round brass-and-copper clock dial taken from a steampunk time machine:
riveted copper rim, roman numerals, clock hands turning backwards (counter-clockwise arrow motif),
small gears peeking out from behind the rim, a glowing teal crystal at the top of the dial.
Seven small EMPTY round gem sockets evenly spaced along the right arc of the rim (no gems in them).
The title text "Rewind Manor" sits across the lower half of the dial in bold, slightly playful
hand-lettered serif with a cream fill, a dark brown ink outline and a thin brass edge — NO dark plate
or banner behind the letters. Small "rewind" double-arrow (◀◀) before "Manor".
Centered composition, square 1:1, 2048x2048, fully transparent background (PNG with alpha).
```

> 보석 별 7개는 지금 그림(`title_gem_0..6`)을 빈 홈에 끼워 넣습니다. 홈 위치는 받은 그림에서 제가 다시 잽니다.
> 글자 뒤에 판(어두운 바탕) 이 생기면 "no plate behind text" 를 한 번 더 강조해서 다시 뽑아 주세요.

**6-B. 시작 화면 배경 (16:9)** — 밤의 지하 연구실, 타임머신이 막 깨어나는 순간

```
Wide 16:9 title-screen background, 3840x2160. The same underground brick laboratory as the reference,
at night: arched brick ceiling, hanging pipes and cables, Edison bulbs mostly off (one warm bulb on the far left),
a chalkboard with faint time-travel equations, workbench with blueprints, brass tools and loose gears
in the lower-left foreground (no candles, no letters, no ink bottles).
The copper time machine stands in the center-left middle distance, half in shadow, its clock dial
replaced by a soft glowing teal ring of light (the logo will be placed over it), faint clockwork
light particles drifting up from it. Cool violet moonlight from a small barred window on the upper right.
Keep the upper-left two thirds calm and slightly darker (logo goes there) and the right third darker
and uncluttered (menu buttons go there, x 1260–1800 at 1920 width). No characters, no text, no UI.
```

**6-C. (선택) 따로 움직일 레이어 (투명 배경)** — 있으면 살아 움직이게 만듭니다

```
1) Three separate brass/copper gears with teeth and spokes, flat front view, each on transparent background
   (I will rotate them slowly behind the logo).
2) A glowing teal energy crystal, front view, transparent background (pulsing light).
3) Clock hands (hour and minute) in brass, separate, transparent background (they will turn backwards).
```

받으면 `ArtSource/title_layers/` 에 `logo_lab.png`, `bg_lab_title.png`, `gear_1~3.png`, `crystal.png`, `hands.png` 로 넣어 주세요.

---

## 7. 금빛 글자 로고 (시계 문자판 없는 버전 — 2026-12-23 시안)

시안처럼 로고를 글자 위주로 작게 두고, 뒤로 타임머신의 청록 고리가 보이게 바꿉니다.
시안 그림은 배경까지 한 장이라 로고만 떼어 낼 수 없어서, **로고만 투명 배경으로** 한 장 필요합니다.
시안 그림을 참조 이미지로 같이 넣어 주세요.

```
Game title logo, exactly like the logo in the reference image: "Rewind" on the first line and
"Manor" on the second line with a rewind double-arrow (◀◀) before "Manor", subtitle "A TIME PUZZLE"
underneath between two thin gold lines with small diamond tips. Bold flowing calligraphic serif letters
in brushed antique gold with a dark brown ink outline and subtle engraved texture, a long elegant gold
swoosh curling from the "d" of "Rewind" around the right side, three or four small four-pointed gold
sparkle stars around the letters.
DO NOT draw any gears or cogs (they will be added separately and animated),
no clock dial, no plate or banner behind the letters, no background.
Hand-drawn cartoon game-logo style matching the reference, wide composition 2:1, 2400x1200,
fully transparent background (PNG with alpha), no watermark.
```

> 톱니는 일부러 빼고 받습니다 — 이미 받은 톱니 그림(`title_gear_0..2`)을 시안의 톱니 자리에 놓고 천천히 돌립니다.
> 받으면 `ArtSource/title_layers/logo_gold.png` 로 넣어 주세요.
