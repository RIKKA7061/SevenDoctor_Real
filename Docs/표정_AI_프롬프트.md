# 인물 표정 — AI 프롬프트와 원조 시트 (2026-12-23)

대화창의 인물 그림은 지금 인물마다 **정면 한 장**이라, 대사 표의 `표정` 칸(angry · sad …)이 그림에 안 나옵니다.
인물마다 **같은 그림에서 얼굴만 바꾼 그림**을 받으면, 게임이 대사의 `표정` 칸을 보고 그 그림으로 바꿔 끼웁니다.

> 핵심: **새로 그리게 하지 말고, 지금 그림을 "고치게" 하세요.** 몸 · 자세 · 크기가 그대로여야 바꿔 끼웠을 때 몸이 튀지 않습니다.
> ChatGPT / Gemini 처럼 **이미지를 올리고 고쳐 달라고 할 수 있는 곳**에서 쓰세요.

---

## 0. 올릴 파일 — 원조 시트 폴더

`ArtSource/expressions/` 에 인물마다 폴더를 만들어 두었습니다. 한 표정을 만들 때마다 **A 와 B 를 같이** 올리면 됩니다.

| 폴더 | 인물 | A — 고칠 그림 (먼저 올리기) | B — 원조 시트 (참고용) |
|---|---|---|---|
| `1_크로나` | 크로나 (주인공) | `A_원본_doctor.png` | `B_원조시트_doctor.webp` |
| `2_베엘라` | 베엘라 (교만) | `A_원본_pride.png` | `B_원조시트_pride.webp` |
| `3_바르톨라` | 바르톨라 (나태) | `A_원본_sloth.png` | `B_원조시트_sloth.jpg` |
| `4_스테파니` | 스테파니 (분노) | `A_원본_wrath.png` | `B_원조시트_wrath.webp` (+ 시트2) |
| `5_아리스` | 아리스 (슬픔) | `A_원본_sorrow.png` | `B_원조시트_sorrow.webp` (+ 시트2) |
| `6_레이` | 레이 (오만) | `A_원본_arrogance.png` | `B_원조시트_arrogance.webp` (+ 시트2) |
| `7_베르나` | 베르나 (탐욕) | `A_원본_greed.png` | `B_원조시트_greed.webp` (+ 시트2) |
| `8_지안나` | 지안나 (색욕) | `A_원본_lust.png` | `B_원조시트_lust.webp` (+ 시트2) |

- A 는 게임에 들어 있는 정면 그림을 **흰 바탕**으로 뽑은 것입니다 (700×1200). AI 가 흰 바탕을 가장 덜 망가뜨립니다.
- B 는 처음 받았던 캐릭터 시트입니다. 시트 위쪽에 표정 얼굴들이 그려져 있어서 **그 인물다운 표정**을 잡는 데 씁니다.
- `0_전체_원본_한눈에.png` — 여덟 명을 한 장에 모은 것 (누가 누구인지 확인용).

---

## 1. 공통 프롬프트 — 표정 하나 만들기

A, B 를 올리고 아래를 붙여 넣은 뒤, `<<표정>>` 자리에 **2번 표의 영어 문장**을 넣으세요.

```
Edit the FIRST attached image. Keep everything else exactly identical:
same character, same pose, same outfit, same hair, same hands, same proportions, same line art thickness, same colors,
same image size and same position on the canvas, plain white background.
Change ONLY the face — eyebrows, eyes, mouth, and small face marks — to this expression:
<<표정>>
Use the SECOND attached image (this character's original character sheet) only as a reference for how this character's face
and expressions are drawn. Keep the same chibi cartoon style with thick dark outlines and flat colors.
Do not move or redraw the head, hair, body or hands. No text, no speech bubbles, no background.
```

**잘 안 될 때 덧붙이는 말**
- 몸까지 다시 그려 버리면: `This is an inpainting edit of the face only. Everything below the chin must stay pixel-identical.`
- 그림이 작아지거나 옮겨지면: `Output must be 700x1200 with the character in the exact same place as the input.`
- 그림체가 바뀌면: `Match the line art and coloring of the first image exactly, do not make it more detailed or more realistic.`

## 1-1. (선택) 말하는 입 — 같은 표정에서 입만 벌리기

지금 게임은 말할 때 **벌린 입 그림**을 깜빡여서 입이 움직이게 합니다. 표정마다 한 장씩 더 받으면 그 표정으로 말할 때도 입이 움직입니다.
**방금 만든 표정 그림**을 올리고:

```
Edit the attached image. Keep everything exactly identical, same size and position, white background.
Change ONLY the mouth: open it slightly as if in the middle of saying a word, keeping the same emotion.
```

안 받아도 됩니다. 없으면 그 표정일 때는 입이 다문 채로 나옵니다.

---

## 2. 표정 목록 — 영어 문장

| 키 | 뜻 | `<<표정>>` 에 넣을 문장 |
|---|---|---|
| `angry` | 화남 | angry: eyebrows sharply angled down toward the center, eyes narrowed in a glare, mouth a tight frown with clenched teeth, a small red anger mark on the forehead |
| `furious` | 폭발 | furious: eyebrows slammed down, eyes wide and blazing with tiny pupils, mouth wide open shouting with sharp teeth, two red anger marks, face flushed |
| `sad` | 슬픔 | sad: eyebrows tilted up in the middle, eyes half-lidded and looking down with watery shine, mouth a small trembling frown |
| `crying` | 울음 | crying: eyes squeezed shut, big tears streaming down both cheeks, eyebrows tilted up, mouth open in a small sob |
| `surprised` | 놀람 | surprised: eyebrows raised high, eyes wide open with small pupils, mouth a small open "o", a tiny exclamation-style shock line near the head |
| `confident` | 확신 · 자신만만 | confident: one eyebrow slightly raised, eyes sharp and focused straight ahead, a small knowing smirk — the face of someone who has just figured out the truth |
| `smile` | 웃음 | smiling: relaxed eyebrows, eyes gently curved like crescents, a warm closed-mouth smile, light pink blush |
| `worried` | 곤란 · 당황 | worried: eyebrows tilted up, eyes glancing to the side, mouth a small wavy line, one drop of sweat on the cheek |
| `thinking` | 생각 | thinking: one eyebrow lowered and one raised, eyes looking up and to the side, mouth pursed to one side |
| `smug` | 깔봄 · 우쭐 | smug: half-lidded eyes looking down, one eyebrow raised, a thin one-sided smirk, chin slightly up in attitude only (do not move the head) |
| `cold` | 차가운 미소 | cold: half-lidded empty eyes, flat eyebrows, a faint thin smile with no warmth, slightly shadowed eyes |
| `sleepy` | 졸림 | sleepy: heavy half-closed droopy eyes, relaxed eyebrows, small open yawning mouth, a tiny "z" mark is allowed near the head |
| `annoyed` | 짜증 | annoyed: flat lowered eyebrows, eyes rolled slightly to the side, mouth a flat sideways line |

---

## 3. 인물별로 받을 표정 (★ = 대사에 이미 쓰고 있음, 먼저)

대사 수가 많은 순서입니다. **크로나 → 베엘라 → 바르톨라** 만 먼저 해도 체감이 큽니다.

| 순서 | 인물 | 지금 그림 | 받을 표정 |
|---|---|---|---|
| 1 | 크로나 (대사 69줄) | 무표정 | ★`surprised` ★`sad` · `angry` · `confident` · `thinking` · `worried` · `smile` |
| 2 | 베엘라 (26줄) | 살짝 미소 | ★`sad` ★`angry` ★`surprised` · `cold` · `crying` · `smile` |
| 3 | 바르톨라 (11줄) | 졸린 얼굴 (= sleepy) | ★`sad` · `surprised` · `smile` · `annoyed` |
| 4 | 베르나 (7줄) | 욕심 가득 웃음 | ★`angry` ★`sad` · `surprised` · `confident` |
| 5 | 레이 (6줄) | 무표정 | ★`surprised` · `smug` · `annoyed` · `sad` |
| 6 | 스테파니 (5줄) | 화남 (= angry) | `furious` · `surprised` · `sad` · `worried` |
| 7 | 아리스 (5줄) | 슬픔 (= sad) | `crying` · `surprised` · `smile` · `worried` |
| 8 | 지안나 (4줄) | 여유로운 미소 | `smug` · `surprised` · `sad` · `angry` |

**인물에 맞게 한 줄 더 붙이면 좋은 것**
- 크로나 `confident`: `...like a detective pointing out the culprit, eyes glinting.`
- 베엘라 `cold`: `...the calm, chilling face of the true culprit.` (범인 정체가 드러날 때)
- 바르톨라: 모든 표정에 `keep the sleepy heavy eyelids a little even in this expression.`
- 스테파니 · 아리스: 지금 그림이 이미 화남 · 슬픔이라, 그 얼굴은 다시 안 만들어도 됩니다.

모두 합치면 표정 **37장** (+ 말하는 입 같은 수).

---

## 4. 보내는 방법

- 파일 이름은 몰라도 됩니다. **"크로나 surprised"** 처럼 누구의 어떤 표정인지만 같이 적어 주세요.
- 바탕은 흰색 그대로 보내면 됩니다 — 배경을 지우고, 원본과 겹쳐 위치를 맞추는 건 제가 합니다.
- 게임 안 이름은 `Portraits/{키}_{표정}.png` (예: `doctor_surprised.png`), 말하는 입은 `{키}_{표정}_mouth.png` 로 넣습니다.
- 받으면 게임이 대사 표의 `표정` 칸대로 그림을 바꾸도록 코드도 같이 붙입니다. 그림이 없는 표정은 지금처럼 기본 그림으로 나옵니다.
