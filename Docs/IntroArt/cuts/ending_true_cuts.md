# 진엔딩 컷씬 — 모인 빛, 살아 돌아온 나비 (T04~T06, 3장)

| 항목 | 내용 |
|---|---|
| 분기 | E01~E03 공통 → **코인을 전부 모으면(11개) 진엔딩**, 아니면 보통 엔딩(E04·E05) |
| 대본 | `Ending.txt`의 `@if allcoins` 쪽 — 대사 작성 완료 |
| 이야기 | 나비가 어둠이 되어 몸으로 균열을 덮으려던 순간, 모은 **금화들이 모여 금방울 모양 마개**가 되어 균열을 막는다 → 나비는 몸으로 돌아오고 → 모두가 나비를 반기는 왕국 → 햇살 아래 낮잠 |
| 대비 | 보통 엔딩: 아무도 기억 못 함(E04), 낙원에서 잠듦(E05) / 진엔딩: 모두가 기억함(T05), 현실 세계에서 낮잠(T06) |

| 컷 | 장면 | 만드는 법 | 새 구도 |
|---|---|---|---|
| **T04_seal** | 넓은 화면: 금방울 마개가 균열을 막고, 먹이 줄어들며 금가루로, 작은 나비가 계단 위에 | **콘티 첨부** `conti/T04_seal_conti.png` (E03을 장소 참고로) | 콘티 있음 |
| **T05_festival** | 모두가 나비를 반기는 왕국 | **S12_02를 편집** (E04와 같은 거리) | 필요 없음 |
| **T06_nap** | 언덕 위 나무 그늘에서 낮잠, 아래로 축제 중인 왕국 | **콘티 이미지 첨부** `conti/T06_nap_conti.png` | 콘티 있음 |

> 어둠으로 번졌던 나비가 몸으로 돌아오는 과정은 T04 한 장에 "되돌아오는 중"으로 담는다.

## 코인 설정 (게임 속 모습)
- `Assets/Art/gold.png`: 밝은 노란 금화, 가장자리 주황, 흰 하이라이트 한 점 (단순한 픽셀 금화)
- 총 **11개** → 그림에서도 11개 (아는 사람만 아는 디테일)
- 색: 금화 `#f3dc76` / 가장자리 `#e09a2a` / 빛 `#e2c969` (나비 방울과 같은 금빛)

## STYLE OVERRIDE (일러스트형) — 모든 프롬프트 맨 끝에 그대로 붙이기
```
STYLE OVERRIDE — follow these rules over your default illustration style:
- Do NOT use your usual polished digital-painting look. No warm yellow or sepia color cast: keep whites neutral and use only the palette I give.
- No airbrushed gradients, no glossy highlights, no 3D plastic volume, no depth of field — but DO use a clear light source, strong value contrast and simple cast shadows, like a finished hand-painted game illustration.
- No bloom, no lens flare, no sparkle stars, no bokeh, no vignette, no light haze — unless I ask for a specific glow, and then keep it inside that one object.
- Faces stay simple: dot or line eyes, no large shiny eyes, no eye highlights, no blush.
- Put fine detail only at the focal points (the character, the main effect) and keep the rest simpler. Avoid uniform line thickness, smooth vector curves and repeated identical shapes.
- Do not add extra objects, decorations or characters that I did not ask for.
- Follow my sketch's layout literally. Do not "improve", beautify or re-compose it.
```

---

## T04 `T04_seal` — 금빛 마개, 되돌아오는 어둠 (넓은 구도)

**대본 (이 그림 위에서 10페이지)**: 번져 가는 어둠이 나비를 지워 감 → 검게 물든 망토 속에서 금빛이 떠오름 → "마음의 조각이다" → 열한 개의 빛이 방울 닮은 마개가 됨 → "돌아가라, 작은 용사" → 번졌던 어둠이 몸으로 되돌아옴, 방울 소리
**대본 줄**: `@cut T04_seal` (E03 클로즈업에서 카메라가 물러난 넓은 화면 → 어두워졌다 밝아지는 기본 전환)
**콘티**: `Docs/IntroArt/cuts/conti/T04_seal_conti.png` — **반드시 첨부**

> 클로즈업에서는 ChatGPT가 나비 얼굴을 자꾸 다르게 그려서, **카메라를 뒤로 뺀 넓은 구도**로 바꿨다. 주인공은 **금빛 마개와 되돌아오는 먹**, 나비는 계단 위에 작게 (게임 스프라이트 크기). 최종 384×216에서 나비가 약 40px이라, 필요하면 실제 스프라이트를 붙여도 어색하지 않다.

**구도 (콘티 기준)**
```
   금으로 메워진 균열들 — 깨진 도자기를 금으로 이은 것처럼 (끝에만 시안)
              [ 금방울 모양 마개 ]   ← 포털 자리, 화면의 주인공
   ～ 넓적한 먹 붓 자국이 나비 쪽으로 줄어들며 돌아옴 (금빛 테두리, 끝은 금가루) ～
                  🐈 나비 (작게)
   · 금화 11개: 왼쪽 아래에서 시작해 마개로 빨려 드는 고르지 않은 나선 ·
   ▓▓▓▓▓▓▓▓ 제단 계단 (E01·E03과 같은 방) ▓▓▓▓▓▓▓▓
```

**프롬프트** (첨부: ① `T04_seal_conti.png` ② `E03_shell.png` 결과 ③ `Assets/Art/gold.png` ④ `nabi_reference_clean.png`)
```
Cutscene T04_seal — "The coins she had gathered rose from the darkness, melted into one, and became a seal stronger than any sacrifice. The darkness that had spread from her flowed back into her small body."
Use the first attached image as the EXACT layout. It is a rough layout sketch: its text labels, lines and arrows are only notes — do not draw any text, labels, lines or arrows.
The place is the same dark teal stone altar room as the second attached image (E03), seen from farther back: a wide shot showing the whole wall and the altar stairs. Same pixel style, same dark teal stone colors.

- MAIN FOCUS — THE GOLDEN PLUG: where the portal was, high on the wall above the stairs, a large, heavy golden plug seals the rift. It is shaped like Nabi's collar bell (see her bell in the fourth attachment), set deep into a thick golden rim in the wall: a rounded dome on top, a horizontal groove around the middle, a wide lip at the bottom, and a small slit near the bottom. Solid gold metal: #f3dc76, rim and lip #e09a2a, shadows #a8741e. It is the brightest and most detailed thing in the image.
- THE MENDED RIFT: the cracks that spread across the wall from the plug are filled with gold, like broken pottery repaired with gold (kintsugi): each crack becomes a raised, slightly uneven seam of solid gold that follows the jagged crack line exactly, thicker where the crack was wide, with thin golden hairline branches. It looks like the wall was mended and is now more beautiful for its scars. No stitches, no thread. Only the far ends of a few cracks at the edges of the image still glow soul cyan (#299e9d).
- THE INK RETURNING: a few broad, uneven strokes of black ink — the same rough hand-painted brush style as the ink in the second attached image — stretch out from Nabi to both sides, but they are shrinking back toward her. Golden light runs along their edges, and their outer tips crumble into fine golden dust. They no longer cover the walls.
- NABI: small in the frame, about the size of a game sprite, floating just above the top step of the altar, below the plug, facing the viewer. She looks exactly like the fourth attached sprite: a round, soft cat head, cream white fur, orange patch around one eye, small grey spots on top of her head, EXACTLY TWO EARS (one sticking out sideways, one pointing up), a small rounded dusty rose cape (#a25542), red collar, golden bell. Eyes closed as thin calm lines. Only the very bottom of her cape still trails a little black ink. Draw her as a simple pixel sprite with chunky pixels and a 1-pixel dark outline — no extra detail.
- THE COINS: exactly 11 small golden pixel coins like the third attached sprite (bright yellow, orange rim, one white highlight) travel along ONE uneven spiral path that starts at the lower left, passes around Nabi and flows into the golden plug. Different distances and sizes, some face-on, some edge-on, two of them melting into the plug. NOT evenly spaced, NOT a circle, NOT a clock face.
- LIGHT: the plug is the main light source. Warm gold light falls down onto Nabi, the top steps and the nearby wall, with soft cast shadows of the stairs; the room around it stays dark teal and falls into shadow toward the edges and the floor.

Mood: relief, a quiet miracle, the danger has passed. Landscape 16:9. No text.

STYLE OVERRIDE — follow these rules over your default illustration style:
- Do NOT use your usual polished digital-painting look. NO yellow or sepia tint over the whole image: the stone walls, stairs and floor stay dark teal. Gold appears only on the plug, the gold-filled cracks, the coins, the ink edges and the bell.
- No airbrushed gradients, no glossy highlights, no 3D plastic volume, no depth of field — but DO use a clear light source, strong value contrast and simple cast shadows, like a finished hand-painted game illustration.
- No bloom haze, no lens flare, no sparkle stars, no bokeh, no vignette.
- No perfect symmetry: the ink strokes, cracks and coins are uneven and different on each side.
- Put fine detail only on the plug and the ink edges; keep the walls, stairs and Nabi simple.
- Do not add extra objects or characters. Follow the layout sketch literally.
```

**잘 안 나올 때** (해당 부분만 선택해서 편집)
- 화면이 누렇게 물듦 → `Remove the yellow tint. The walls, stairs and floor are dark teal; gold only on the plug, gold-filled cracks, coins, ink edges and bell.`
- 마개가 원판·방패 → `The plug must be shaped like a big golden bell set into the wall: rounded dome, horizontal groove, wide lip at the bottom, small slit.`
- 금화가 원형으로 고르게 배치됨 → `Put the 11 coins on one uneven spiral from the lower left into the plug, at different distances and sizes. Not a circle.`
- 먹이 다리·거미처럼 보임 → `The ink is a few broad, flat brushstrokes like wings of ink, not thin legs. They taper and crumble into golden dust.`
- 나비가 커지거나 날렵해짐 → `Make Nabi small, like a simple game sprite: round soft head, small rounded cape, chunky pixels. Exactly like the attached sprite.`
- 라벨·화살표가 그려짐 → `Remove all text, labels, lines and arrows.`

**확인**: ☐ 넓은 화면, E03과 같은 방 ☐ 마개가 가장 밝고 큰 주인공, 방울 모양 ☐ 균열은 바느질이 아니라 금으로 메운 자국 ☐ 벽이 청록 그대로 (누렇지 않음) ☐ 먹이 줄어들며 금가루로 ☐ 나비는 작은 스프라이트, 실눈 ☐ 금화 11개가 나선으로 ☐ 대칭 아님
---

## T05 `T05_festival` — 모두가 기억하는 왕국

**대본 (5페이지)**: "빛이 하나둘 돌아오고…" → "그리고 이번엔, 모두가 기억했다." → 아이·빵집 주인이 반김 → "[나비] ...고마워."

**바뀌는 것 (S12_02 기준, 거리·건물·카메라는 그대로)**
- 거리 가운데의 나비는 그대로 두고, 그 주위로 **주민들이 모여 반김**
- 두 발로 걷는 다양한 동물 주민, 아이들이 옆에서 뜀, 빵집 주인이 빵을 건넴, 꽃다발을 든 주민
- 집 사이에 **금빛 깃발·화환**, 꽃잎, 흐르는 분수, 세워진 바구니, 창마다 불빛
- 분수 꼭대기와 성 깃발에 **금방울 문양**
- 나비 표정: 웃지 않음. 고개를 살짝 숙인 편안한 모습 (기뻐하는 건 주민들)

**프롬프트** (첨부: `S12_02_empty_town.png` + `nabi_reference_clean.png`)
```
Edit the first attached image (S12_02_empty_town) to create cutscene T05_festival — "Everyone came back. And this time, everyone remembered the little cat."
Keep the street, houses, castle, fountain, trees, camera angle and pixel style exactly the same. Only change what is listed below.

1. NABI stays in the middle of the street where she is now, same design as the attached sprite (cream white fur, orange eye patch, EXACTLY TWO EARS — near ear sideways, far ear up — dusty rose cape, red collar, golden bell). Her head is tilted down slightly, calm and content. Eyes closed as thin, calm, almost straight lines; a tiny, nearly neutral mouth — serene, not smiling.
2. CITIZENS: the street is full of happy animal citizens walking on two legs — mice, rabbits, cats, lions, bears and others in simple clothes — gathered around Nabi. Children run beside her, the baker holds out a loaf of bread to her, someone offers a small bouquet of flowers. They are the ones smiling and cheering. Every cat has exactly two ears.
3. FESTIVAL: small golden pennants and flower garlands hang between the houses, and a few flower petals drift through the air. The fountain flows, the fallen basket is upright and full again, and warm light glows in every window.
4. A golden bell emblem decorates the top of the fountain and the castle flag.
5. LIGHT: a bright, clear, warm afternoon with soft shadows.

Mood: joy, homecoming, everyone together. Landscape 16:9, same framing as the first image. No text.

[STYLE OVERRIDE (일러스트형) 블록]
```
**확인**: ☐ 거리·건물 위치가 S12_02와 같음 ☐ 나비는 무표정·고개 살짝 숙임 ☐ 주민이 나비를 반김 ☐ 금방울 문양 ☐ 동물만

---

## T06 `T06_nap` — 햇살 아래 낮잠 (마지막 컷)

**대본 (3페이지)**: "따스한 햇살 아래, 나비는 느긋하게 낮잠에 들었다." → "[나비] 약속대로, 지켜볼게. ...여기서." → "이번엔 눈을 떠도, 이곳일 것이다."
> 인트로의 "낮잠에서 깨어보니 영혼계가 아니었다"와 수미상관. 보통 엔딩 E05(영혼계 밤)와 정반대의 낮.

**콘티**: `Docs/IntroArt/cuts/conti/T06_nap_conti.png` — **반드시 첨부**
```
 [큰 나무 (왼쪽 위를 덮음)]                         ☀ 해 (오른쪽 위)
   가지 위 흰 새 두 마리
 [언덕 위 그늘] 🐈 웅크려 잠든 나비 (작게)
 ═══ 풀 언덕 (왼쪽 60%) ═══╲   멀리 아래: 지붕들·성·금빛 깃발 줄 (오른쪽 아래)
```

**프롬프트** (첨부: `T06_nap_conti.png` + `nabi_reference_clean.png` + **T05 결과** (왕국 모습 참고))
```
Cutscene T06_nap — "Under the warm sun of the living world, Nabi took a long, quiet nap. This time, when she opens her eyes, she will still be here."
Use the first attached image as the EXACT layout. It is a rough layout sketch; its text labels are only notes — do not draw any text, labels, lines or arrows.

- LEFT: a big old tree on top of a grassy hill. Its leafy crown (olive green #95985b and yellow-green #d8d384, shadows #6f6d2f) covers the top-left of the image. Two small white birds sit on a branch.
- UNDER THE TREE: in the cool shade at the roots, NABI is curled up asleep, small in the frame, exactly like the second attached sprite: cream white fur, orange eye patch, small grey spots on her head, EXACTLY TWO EARS (one lying sideways, one pointing up), dusty rose cape, red collar. Her golden bell catches one small point of sunlight. Eyes closed as thin, calm, almost straight lines; a tiny, nearly neutral mouth — peaceful.
- RIGHT, FAR BELOW: the same kingdom as in the third attached image, seen from the hill — small rooftops, the castle, and strings of golden festival pennants. Soft and slightly hazy with distance.
- TOP RIGHT: the sun with gentle rays, pale blue sky (#94c8c9) with a few soft clouds.
- LIGHT: warm golden afternoon sunlight from the top right; dappled light through the leaves falls on the grass around Nabi; the tree casts a soft shadow over her.
- No cyan soul light anywhere — this is the living world.

Mood: peace, warmth, a promise fulfilled, a long happy nap. Landscape 16:9. No text.

[STYLE OVERRIDE (일러스트형) 블록]
```
**확인**: ☐ 콘티 배치 그대로 (나무 왼쪽, 나비 그늘, 왕국 오른쪽 아래, 해 오른쪽 위) ☐ 라벨·화살표가 그려지지 않음 ☐ 나비는 작고 살아 있는 몸 ☐ 시안 빛 없음

---

## 만든 뒤 할 일
1. 후처리: Aseprite A 트랙 순서로 **384×216** (회벽 단계 없음)
2. `Assets/Art/CutScene/`에 `T04_seal`, `T05_festival`, `T06_nap` 이름으로 저장
3. Ending 씬 `Main Intro`의 **Cut Images 목록**에 추가 (요청하면 등록해 줌)
