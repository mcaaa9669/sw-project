# 엔딩 컷씬 — 다시 맺는 약조 (E01~E05)

| 항목 | 내용 |
|---|---|
| 대본 | `Assets/Data/Dialogue/Ending.txt` (5컷) |
| 재생 씬 | `Assets/Scenes/Main/Ending.unity` → 끝나면 `Title` |
| 그림 스타일 | 인트로 벽화풍을 **약하게** (A 트랙 픽셀 + 어둠·신화 요소만 벽화 느낌) — 기준: `Docs/AI-Image-Guidelines.md` |
| 연결 | E02는 E01 장소의 가로 파노라마 / E03은 E01과 같은 방 / E04는 `S12_02_empty_town`과 같은 구도 / E05는 인트로 `V107_funeral`과 짝 |

> 🔀 **분기**: E01~E03은 공통. 코인을 모두 모으면 E03 이후 **진엔딩(T04~T08)**, 아니면 이 문서의 **보통 엔딩(E04·E05)**. 진엔딩 이미지는 `ending_true_cuts.md`.

## 진행 현황

| 컷 | 파일 | 상태 | 메모 |
|---|---|---|---|
| E01 | `E01_altar.png` | ✅ 있음 | 좋음. 금이 간 제단, 시안 균열, 가운데 소용돌이 |
| E02 | `E02_darkness.png` | 🔄 다시 만들 것 | **3:1 가로 파노라마** (648×216). 픽셀(나비)/벽화(어둠) 반반 + 거대한 균열. 지금 이미지는 그림체 참고용 (나비가 회색이었던 것도 함께 수정) |
| E03 | `E03_shell.png` | ⬜ 만들 것 | **사용자 콘티** — 어둠을 닮아 가며 먹처럼 번져 균열을 덮는 나비 |
| E04 | `E04_kingdom_return.png` | ⬜ 만들 것 | S12_02를 편집해서 |
| E05 | `E05_paradise.png` | ⬜ 만들 것 | V107 구도를 영혼계 버전으로 |

---

## E02 `E02_darkness` — 거대한 균열 너머의 어둠 (가로 파노라마)

**대본**: "[???] 잘 와 주었다, 작은 용사." / "[나비] ...역시 너였구나. 어둠." / "[어둠] 약조가 닳았다. 나는 산 것에 닿을 수 없어." / "[어둠] 생명이면서 영혼인 너만이 이 틈을 꿰맬 수 있다."
**대본 줄**: `@cut E02_darkness pan=14` → 1초 멈춘 뒤 14초 동안 왼쪽에서 오른쪽으로 카메라가 흐른다

> 기존 E02(왼쪽 픽셀 / 오른쪽 벽화)의 아이디어를 키운 버전. **현실(픽셀)과 신화(벽화)가 거대한 균열을 경계로 반반** 맞닿는다.
> 첫 대사 "[???]"에서는 나비만 보이고, 카메라가 흐르며 균열 → 어둠이 드러난다.

**형식**: **3:1 가로 월페이퍼** → 최종 **648×216** (V203·V102와 같은 방식)

**구도 (왼쪽 → 오른쪽)**
```
┌───────────────────────────────────── 3 : 1 ─────────────────────────────────────┐
│ ▓▓ 픽셀 스프라이트 일러스트 (현실) ▓▓ ╱╲  거대한 균열  ╱╲ ░░ 신화 벽화풍 (어둠) ░░ │
│  금 간 청록 돌벽 (E01의 방)          ⚡ 검은 공허      ⚡  청금색 회벽 바탕       │
│  시안 균열이 벽을 타고 균열로 향함   ⚡ 시안 소용돌이  ⚡   거대한 어둠의 실루엣  │
│        🐈 나비 (작게, 오른쪽을 봄)   ⚡ 빨려 드는 파편 ⚡   흰 눈, 곧은 머리칼,   │
│  픽셀 블록이 균열 쪽에서 부서짐 ──▶  ╲╱ (경계 = 균열)╲╱ ◀── 붓 터치 금빛 곡선  │
└──────────────────────────────────────────────────────────────────────────────────┘
 [시작 화면] 나비와 금 간 벽          [가운데] 균열의 규모           [끝 화면] 어둠
```

| 구간 | 그림체 | 내용 |
|---|---|---|
| **왼쪽 40%** | **픽셀 스프라이트 일러스트** (E01과 같은 청록 돌벽) | 금 간 돌벽과 바닥. 시안 균열들이 벽을 타고 가운데 균열로 모여듦. 바닥에 **나비가 작게** 서서 오른쪽을 바라봄 (스프라이트와 같은 3/4 옆모습, 게임 화면 속 캐릭터 크기 느낌) |
| **가운데 20%** | 두 그림체가 **찢어지며 섞이는 경계** | **거대한 균열** — 천장부터 바닥까지, 위아래가 잘릴 만큼 큼. 안쪽은 끝없는 검은 공허와 소용돌이치는 시안 에너지. 날카로운 가장자리, 공중에 떠서 빨려 드는 돌 파편. 왼쪽 가장자리는 픽셀 블록이 부서져 떨어지고, 오른쪽 가장자리는 벽화의 회벽이 종이처럼 찢겨 나감 |
| **오른쪽 40%** | **신화 벽화풍** (청금·먹·황토 금빛 선, 회벽 질감) | 화면 높이를 가득 채우는 **어둠** — 먹색 실루엣, 흰 동그란 눈 2개, 얼굴의 곡선 무늬, 바닥까지 흐르는 곧은 머리칼. 주변에 붓으로 그은 금빛(황토) 곡선과 작은 빛 점들. 몸을 숙여 균열 너머의 나비를 내려다봄 |

- **크기 대비**: 나비 키 = 화면 높이의 약 1/5, 어둠 = 화면 높이 이상 → 신과 작은 고양이
- **위험과 웅장함**: 균열은 둥근 포털이 아니라 **세계를 가른 상처**. 빛나는 색은 시안과 금빛만
- **두 그림체의 비율**: 픽셀 쪽과 벽화 쪽이 정확히 반반, 균열이 그 경계

**프롬프트** (첨부: 현재 `E02_darkness.png` (그림체 분할 참고) + `E01_altar.png` (왼쪽 장소) + `nabi_reference_clean.png`)
```
Cutscene E02_darkness — a very wide panoramic wallpaper that the camera will pan across from left to right.
"Welcome, little hero." — "...So it was you. Darkness." — "The promise has worn thin. I cannot touch the living. Only you, both life and soul, can mend this rift."
This image will be cropped into a 3:1 strip, so put ALL important content inside the middle horizontal band (from about 1/4 to 3/4 of the height). The top and bottom quarters will be cut off.

The image is split exactly in half into TWO ART STYLES, and a gigantic rift is the border between them — like the first attached image, but much wider and grander.

LEFT HALF — PIXEL ART (the real world), in the style and place of the second attached image (E01: dark teal stone blocks, glowing cyan cracks):
- A cracked stone wall and floor. Glowing cyan cracks run across the wall and gather toward the rift in the center.
- NABI stands small on the floor, about one fifth of the band's height, looking to the right at the rift. She looks exactly like the third attached sprite: cream white fur (NOT grey), an orange patch around her eye, small grey spots on top of her head only, EXACTLY TWO EARS (the near ear sticks out sideways, the far ear points up), dusty rose cape, red collar with a golden bell. Same 3/4 side view facing right. Eyes closed as thin, calm, almost straight lines; a tiny, nearly neutral mouth — serene and mysterious, not smiling.

CENTER — THE GREAT RIFT (about 20% of the width):
- An enormous jagged tear that splits the world from the ceiling to the floor, so tall it goes beyond the top and bottom of the band. Inside is a bottomless black void (#1d1a17) with swirling soul-cyan energy (#299e9d, #abd1c9).
- Sharp, broken edges with cyan flashes. Broken stone fragments float in the air and are being pulled into it. It must look grand and dangerous — a wound in the world, not a round portal.
- On its left edge, pixel stone blocks crumble and fall into it. On its right edge, the painted plaster of the mural tears away like paper.

RIGHT HALF — ANCIENT MYTH MURAL (like the right side of the first attached image):
- A lapis-deep (#1f3558) painted plaster background with faint wall texture.
- DARKNESS fills the whole height: a huge carbon-black (#1d1a17) silhouette with two round white dot eyes and a curved line across its face, long perfectly straight hair flowing down to the floor. It leans forward and looks down across the rift at the tiny cat.
- Flowing golden-ochre (#c99a45) brush-stroke curves and small light dots swirl around it, painted like a wall painting — flat colors, no pixels.

Contrast: a tiny pixel cat versus a gigantic painted god, separated by a dangerous rift.
The ONLY glowing colors are soul cyan and the bell's gold. No red, no purple.
Mood: awe, danger, a solemn meeting of the real world and the myth. Landscape. No text.

[STYLE OVERRIDE 블록 — Docs/AI-Image-Guidelines.md 4-3, 단 INTEGRATION 문단은 빼고 붙이기 (이 컷은 일부러 두 그림체를 나눔)]
```

**잘 안 나올 때**
- 그림체가 한쪽으로 섞임 → `Keep the two styles strictly separate: the left half is crisp pixel art, the right half is a flat painted mural with no pixels. The rift is the border.`
- 균열이 작거나 둥근 포털 → `Make the rift much bigger: a jagged vertical tear from the ceiling to the floor, with a black void inside. A wound in the world, not a portal.`
- 나비가 회색 / 귀가 틀림 → 나비만 선택(편집) 후 `Make her exactly like the attached Nabi reference: cream white fur, orange eye patch, two ears (near ear sideways, far ear up), rose cape, golden bell. Calm closed eyes.`
- 어둠이 작음 → `Make Darkness fill the whole height of the right half, leaning over the rift.`
- 내용이 위아래로 퍼짐 → `Keep Nabi, the rift's center and Darkness's face inside the middle horizontal band.`

**후처리**: 가운데 **1536×512 띠** 자르기 → **Height 216**으로 줄이기 (648×216) → 색 정리. 회벽 단계(4·5)는 **하지 않는다** (픽셀 쪽까지 벽 질감이 생김)

**확인**: ☐ 왼쪽 픽셀 / 오른쪽 벽화 반반 ☐ 균열이 경계이자 가장 위험한 곳 ☐ 나비는 크림색·귀 2개·무표정, 작게 ☐ 어둠이 화면 높이를 채움 ☐ 빛나는 색은 시안·금빛뿐

### E02 다듬기 (1차 결과 → 완성도 올리기)

**1차 결과의 답답함 원인**
| 원인 | 보이는 증상 |
|---|---|
| 빛이 없음 | 화면 전체가 비슷한 중간 밝기 → 어디를 봐야 할지 모르고 납작함 |
| 기계적인 곡선 | 어둠의 머리칼이 같은 굵기의 평행 줄무늬, 금빛 리본이 벡터처럼 매끈하고 굵기가 일정 (ChatGPT 특유의 클립아트 느낌) |
| 대칭 소용돌이 | 균열이 가운데 정렬된 나선형 → 장식처럼 보이고 깊이·위험이 없음 |
| 반복 패턴 | 벽돌과 찢긴 종이 조각이 같은 모양으로 반복 |
| 지나친 평면 지시 | STYLE OVERRIDE의 "2~3톤, 디테일 줄이기"가 광택을 없애는 대신 그림을 밋밋하게 만듦 |

→ 해결: **구도는 그대로 두고 편집**으로, "광택 금지"는 유지하되 **빛·명암·깊이·손맛**을 추가 지시한다.
> 최종 크기(648×216)에서는 작은 디테일이 대부분 사라진다. 완성도는 **빛과 명암 대비, 실루엣**에서 나온다.

**다듬기 프롬프트** (1차 결과 이미지를 첨부해서 같은 방에서)
```
Refine the attached image into a finished, high-quality game key illustration. Keep the composition, the two-style split, Nabi's design, size and position, and Darkness's pose exactly as they are. Improve only the rendering:

LIGHTING (the most important change)
- The rift is the main light source. Its cyan light spills onto both sides: the stone blocks near the rift are lit cyan and the light fades into deep shadow toward the far left edge; the mural plaster near the rift's right edge also catches cyan light.
- Nabi gets a thin cyan rim light on the side facing the rift and casts a long soft shadow to the left on the floor. Her golden bell catches one small highlight.
- Darkness's face and the edge of her hair closest to the rift are touched by faint cyan reflected light.
- Clear value hierarchy: the darkest area is the inside of the void, the brightest areas are the rift's edges and Nabi. Everything else stays in the mid-to-dark range.

THE RIFT
- Make it asymmetric and deep, not a centered decorative spiral: an irregular vertical wound with layered depth — the energy inside gets smaller and darker as it goes deeper.
- Fragments of BOTH worlds are being pulled in: pixel stone blocks from the left and torn scraps of painted plaster from the right, at different sizes and angles, some overlapping the edges.
- Small cyan sparks and dust drift from both sides toward the rift, showing the pull.

THE MURAL SIDE
- Paint Darkness's hair as hand-painted strands of varying width that taper and split, some strands pulled toward the rift by its force — not evenly spaced parallel stripes.
- The golden-ochre lines should look brushed by hand with gold-leaf texture: varying thickness, dry-brush edges, small breaks and chips. Not smooth vector ribbons of equal width.
- Add faint aged-pigment texture and a few flaked spots on the plaster.

THE PIXEL SIDE
- Vary the stone blocks: different sizes, a few carved meander patterns like the altar, some blocks cracked or lifting toward the rift. Avoid a repeated brick pattern.
- Add a little depth: a few broken stone fragments in the foreground as dark silhouettes at the bottom edge.

AVOID
Uniform line thickness, perfectly smooth vector curves, symmetrical decorative swirls, evenly spread detail, repeated identical shapes, a clip-art look. Also still no glossy highlights, no bloom haze, no lens flare, no sparkle stars, no yellow color cast.
No text.
```

**한 번에 안 되면 나눠서** (같은 이미지에 순서대로 편집 요청)
1. 빛만: 위 프롬프트의 `LIGHTING` 문단만 보내기 (효과가 가장 큼)
2. 균열만 선택(편집) → `THE RIFT` 문단
3. 어둠 쪽만 선택(편집) → `THE MURAL SIDE` 문단

**앞으로 이런 "일러스트형" 컷에 쓰는 STYLE OVERRIDE 변형** (원래 블록의 둘째·다섯째 줄을 아래로 교체)
```
- No airbrushed gradients, no glossy highlights, no 3D plastic volume, no depth of field — but DO use a clear light source, strong value contrast and simple cast shadows, like a finished hand-painted game illustration.
- Put fine detail only at the focal points (the character, the main effect) and keep the rest simpler. Avoid uniform line thickness, smooth vector curves and repeated identical shapes.
```


---

## E03 `E03_shell` — 어둠을 닮아 가며 균열을 덮는 나비

**대본**: "[나비] 이 몸은... 원래 내 것이 아니었지." / "나비는 몸을 내려놓았다. 남은 것은 작은 껍데기 하나." / "틈이 메워지고, 새어나오던 푸른 빛과 빨려들어간 금빛들이 다시 제자리를 찾아간다."
**콘티**: 사용자 스케치 (정면의 나비가 포털 위에 떠서, 몸과 망토가 먹처럼 사방으로 번져 시안 균열을 덮음)

**장면**: 포털 바로 위에 떠 있는 나비의 몸이 **어둠처럼 검게 물들며 먹물처럼 번져 나간다.** 형태가 일그러지며 퍼지는 몸이 갈라진 푸른 영혼계 균열 위에 **검은 먹을 덧칠하듯** 덮어 간다. 나비는 어둠을 닮아 가서 **두 눈을 뜨고**, 그 눈은 어둠처럼 **동그랗고 하얗게만** 빛난다. 망토는 검게 퍼지고, 금방울만 금빛으로 빛난다.

**구도 (콘티 기준)**
- **가운데**: 정면을 보고 떠 있는 나비. 뒤에 시안 **타원형 포털**(나비 몸을 감싸는 후광처럼)
- **나비의 몸**: 머리와 얼굴 윤곽은 아직 고양이지만, 몸통과 망토는 아래로 갈수록 **먹물처럼 풀어져** 형태가 일그러짐
- **양옆·아래**: 망토와 몸이 **붓으로 휘두른 먹 자국**처럼 화면 가장자리까지 번져 나가며, 그 아래 깔린 **시안 균열들을 덮는 중** → 먹이 지나간 곳은 균열 빛이 꺼지고, 아직 닿지 않은 곳은 시안으로 빛남
- **위쪽**: 균열과 먹 자국이 위로도 뻗어 화면 전체가 갈라지고 덮이는 느낌
- **얼굴**: 하얀 동그란 눈 2개 (어둠과 같은 눈), 그 외 표정 없음
- **방울**: 가슴의 금방울이 화면에서 유일한 따뜻한 빛
- **귀** (콘티 기준): 화면 왼쪽 귀는 옆으로 뻗고, 오른쪽 귀는 위로 섬 — 정확히 2개

**그림체**: 배경(돌벽·균열·포털)은 **E01과 같은 픽셀**, 나비에게서 번져 나가는 먹은 **E02의 어둠과 같은 벽화·먹 붓 터치** → 나비가 신화(어둠) 쪽으로 넘어가는 순간이 그림체로도 보인다

> ⚠️ 이 컷만 **나비 표정 규칙의 예외**: 눈을 뜬다 (하얀 동그란 눈). 웃지 않는 것은 그대로.

**프롬프트** (첨부: ① 콘티 스케치 ② `E01_altar.png` ③ `E02_darkness.png` 결과 ④ `nabi_reference_clean.png`)
```
Cutscene E03_shell — "This body was never truly mine." Nabi gives herself up: her body spreads into darkness like black ink and covers the torn rift.
Use the first attached sketch as the EXACT layout. It is a rough sketch; draw no lines from it literally and no text.

SETTING (pixel art, like the second attached image E01): the dark teal stone altar room. Behind Nabi, the swirling cyan portal has become a tall oval of soul light, and glowing cyan cracks (#299e9d, #abd1c9) split the stone wall in every direction from it, all the way to the edges of the image.

NABI, floating in the center directly in front of the portal, facing the viewer:
- Her head is still clearly Nabi from the fourth attached sprite — EXACTLY TWO EARS: the ear on the left side of the image sticks out sideways, the ear on the right side points straight up. Small grey spots on top of her head, an orange patch around one eye, red collar.
- But she is turning into Darkness: her fur and her cape are being stained carbon black (#1d1a17) from the body downward, like black ink soaking into paper. Only her head keeps a little of its cream color, fading into black at the neck.
- HER EYES ARE OPEN: two perfectly round, plain white dots glowing softly, exactly like the eyes of Darkness in the third attached image. No pupils, no other facial expression, no mouth line.
- Her golden bell (#e2c969) on her chest glows clearly — the only warm light in the image.
- Below the chest, her body and cape lose their shape: they unravel and distort into flowing black ink.

THE INK SPREADING OVER THE RIFT:
- From her body, her cape spreads out to the left, right and downward as huge sweeping strokes of black ink, like brushstrokes on an ancient wall painting (the same brush style as Darkness in the third attached image: ink-black shapes with rough dry-brush edges, a few thin golden-ochre #c99a45 lines).
- The ink is painting over the glowing cyan cracks: where the ink has passed, the cracks are covered and their light is gone; where it has not reached yet, the cracks still glow cyan. Thin cyan light leaks out at the edges of the ink.
- The ink strokes follow the directions of the cracks, radiating from her toward every edge, as if she is covering the whole rift with herself.

STYLE MIX: the room, wall and cracks are pixel art; the ink spreading from Nabi is a painted mural brush style. Nabi is the point where the two meet.
LIGHT: the cyan portal behind her gives a cold rim light around her head and ears; the golden bell is the warm center; everything covered by ink falls into deep shadow.

Mood: sacrifice, eerie beauty, quiet resolve — a small cat becoming something vast. Landscape 16:9 (extend the ink strokes and cracks to fill the wider frame). No text.

STYLE OVERRIDE — follow these rules over your default illustration style:
- Do NOT use your usual polished digital-painting look. No warm yellow or sepia color cast. Use only the colors I give: dark teal stone, soul cyan, carbon black ink, golden-ochre lines, and the gold bell.
- No airbrushed gradients, no glossy highlights, no 3D plastic volume, no depth of field — but DO use a clear light source, strong value contrast and simple cast shadows, like a finished hand-painted game illustration.
- No bloom haze, no lens flare, no sparkle stars, no bokeh, no vignette.
- The ink must look hand-painted: strokes of varying width that taper and split, dry-brush edges and drips. No smooth vector curves of equal width, no symmetrical decorative swirls.
- Put fine detail only at the focal points (Nabi's face, the bell, the ink edges over the cracks) and keep the rest simpler.
- Follow the layout sketch literally. Do not re-compose it.
```

**잘 안 나올 때** (해당 부분만 선택해서 편집)
- 나비가 그냥 검은 고양이가 됨 (번지지 않음) → `Below her chest, her body and cape must unravel into huge flowing black ink strokes that spread to the edges of the image. Only her head keeps a cat shape.`
- 눈이 고양이 눈·동공이 있음 → `Her eyes are two plain round white dots with no pupils, exactly like Darkness's eyes.`
- 귀가 3개 / 틀림 → `Exactly two ears: the left one sticks out sideways, the right one points straight up.`
- 먹이 균열을 덮지 않고 따로 놂 → `The ink strokes must lie over the cyan cracks and cover them; the cracks still glow only where the ink has not reached.`
- 먹이 매끈한 벡터 곡선 → `Make the ink look hand-painted with a brush: varying width, dry-brush edges, splits and drips.`
- 방울이 안 보임 → `Make her golden bell clearly visible and glowing on her chest.`

**확인**: ☐ 정면의 나비, 뒤에 시안 타원 포털 ☐ 머리는 나비, 몸·망토는 먹으로 번짐 ☐ 하얀 동그란 눈 (동공 없음) ☐ 먹이 균열을 덮는 중 ☐ 금방울이 유일한 따뜻한 빛 ☐ 귀 2개

> 🔀 진엔딩 T04는 이 E03을 바탕으로 편집한다 → E03이 완성되면 T04 프롬프트를 이 장면에 맞게 다시 쓴다 (금화가 모여들어 먹으로 변해 가던 나비를 되돌리고, 마개가 대신 균열을 막는 흐름).

---

## E04 `E04_kingdom_return` — 돌아온 생명들, 기억되지 않은 고양이

> ⭐ **CHARACTER OVERRIDE** — 주민·동물이 나오는 컷(E04, T05)은 STYLE OVERRIDE 뒤에 이 블록도 붙인다. ChatGPT는 동물 캐릭터를 큰 머리·웃는 입·매끈한 선의 동화책 마스코트로, 배경보다 고해상도로 그려서 그림체가 가장 티 난다.
```
CHARACTER OVERRIDE — draw every animal character as a small in-game pixel sprite, NOT as a storybook illustration:
- Same coarse pixel size as the background, chunky pixels, a 1-pixel dark brown outline, like the attached game sprite. No fine line art, no higher detail than the background.
- Small: an adult is about one eighth of the image height; children are smaller.
- Simple proportions: the head is about one third of the body. No big round heads, no plush-toy or mascot look.
- Faces: only two tiny dot eyes. No mouth, no smile, no open mouth, no eyebrows, no blush, no expressions.
- Poses: calm and ordinary, mostly side or back view, arms down. No waving, cheering, jumping or dancing.
- Colors: muted, the same palette and brightness as the background, at most 3 tones per character, no white highlights.
- Species are recognizable only by silhouette: ears, mane, tail.
```
> 함께 첨부: `Docs/IntroArt/reference/nabi_reference_clean.png` (게임 스프라이트 그림체 기준)


**대본**: "빛이 하나둘 돌아오고, 텅 비었던 왕국에 다시 소리가 차올랐다." / "아무도 기억하지 못했다. 한 마리 고양이가 다녀갔다는 것을."

**구도 (S12_02_empty_town과 같은 거리)**
- **나비는 빼고**, 그 자리에 다시 **살아 있는 주민들**: 두 발로 걷는 다양한 동물(쥐, 토끼, 고양이, 사자, 곰 등)이 거리를 걷고, 빵 가게 앞에서 빵을 고르고, 분수에 물이 흐르고, 아이들이 뛰어놂
- 하늘에서 **작은 시안 빛 알갱이들**이 마지막으로 내려와 주민들과 집 안으로 스며드는 중 (돌아오는 생명의 빛)
- 쓰러져 있던 바구니는 세워져 있고, 열려 있던 문 앞에 주인이 서 있음
- **아무도 모르는 흔적 (선택 ⭐)**: 화면 앞쪽 돌바닥에 **금으로 메운 작은 균열 자국** 하나 (깨진 도자기를 금으로 이은 것처럼) — S12_03에서 갈라졌던 땅이 꿰매진 자리. 주민 누구도 쳐다보지 않음
- 빛: S12_02보다 밝고 따뜻한 오후, 창문에 불빛
- S12_02 → E04가 **"비었던 왕국 → 다시 채워진 왕국"** 의 대비가 되도록 배경·건물 위치는 완전히 같게

**프롬프트** (첨부: `S12_02_empty_town.png`)
```
Edit the attached image (S12_02_empty_town) to create cutscene E04_kingdom_return — "Light returned one by one, and the empty kingdom filled with sound again. No one remembered that a little cat had passed through."
Keep the street, houses, castle, fountain, trees, camera angle and pixel style exactly the same. Only change what is listed below.

1. REMOVE the calico cat in the middle of the street. She is not in this image.
2. LIFE RETURNS: the street is busy again with animal citizens walking on two legs — mice, rabbits, cats, lions, bears and others in simple clothes. Some choose bread at the bakery stall, some chat by the fountain, children run along the street, and someone stands at the open door on the right. Every cat has exactly two ears.
3. The fountain has flowing water. The fallen basket is standing upright again.
4. RETURNING LIGHT: a few small soul-cyan (#abd1c9) light particles drift down from the sky and softly sink into the people and the houses — the last of the life coming home.
5. A SECRET TRACE: on the cobblestones in the foreground, a small crack filled with gold (#e2c969), like broken pottery repaired with gold, where the ground had once been torn. Nobody looks at it.
6. LIGHT: a slightly brighter, warmer afternoon than the original, with warm light in the windows.

Mood: life returning, warmth, a little bittersweet. Landscape 16:9, same framing as the attached image. No text.

[STYLE OVERRIDE 블록]
```
**확인**: ☐ 거리·건물 위치가 S12_02와 같음 ☐ 나비 없음 ☐ 주민은 동물만 ☐ 금으로 메운 균열 자국이 작고 눈에 띄지 않게

---

## E05 `E05_paradise` — 다시 낙원에서 눈을 감다

**대본**: "[어둠] 이번 약조는... 조금 더 오래가겠지." / "[나비] 응. 이번엔 내가 지켜볼 테니까." / "그리고 나비는, 다시 낙원에서 눈을 감았다."

**구도 (인트로 V107의 영혼계 버전 — 처음과 끝이 맞물림)**
- V107처럼 **위에서 내려다보는 시점, 가운데에 나비**. 하지만 관이 아니라 **영혼계 낙원의 흰 꽃밭** 위에 웅크려 누워 있음
- 나비는 **영혼의 모습**(E03의 반투명 시안 몸) — 망토와 금방울은 그대로, 방울에서 아주 은은한 금빛
- **어둠의 커다란 손**(먹색, 벽화풍)이 화면 오른쪽 위에서 내려와 나비 주위를 **감싸듯 지켜봄** — 위협이 아니라 보호 (V107의 "빛과 어둠의 손" 연출과 이어짐). 왼쪽 위에는 빛의 손이 아주 희미하게 (선택)
- 주변: 꼬리를 흘리며 떠다니는 **영혼들**(시안 점 눈), 바닥 아래쪽엔 인트로 V102의 **푸른 물결 띠**
- 위쪽 구석: V107처럼 나뭇가지와 **흰 새** — 이번엔 시안 빛을 띤 영혼계의 새
- 색: 영혼의 세계(남색·청록·시안) + 흰 꽃(라임 화이트) + 금방울 한 점. **인트로 V107(따뜻한 낮)과 색만 반대**인 짝

**프롬프트** (첨부: `V107_funeral.png` + `E03_shell` 결과 + `nabi_reference_clean.png`)
```
Cutscene E05_paradise — "And Nabi closed her eyes in paradise once again."
Use the first attached image (V107_funeral) as the composition reference: the same high angle looking down, Nabi in the center, flowers around her, tree branches and birds in the top corners. But this time it is the World of Souls, at night, and there is no coffin and no cross.

- CENTER: Nabi in her SOUL form, as in the second attached image — translucent soul light (body #abd1c9, outline #299e9d), still wearing her dusty rose cape and red collar, her golden bell glowing very softly. She lies curled up asleep on a bed of white flowers (#efe6d2). EXACTLY TWO EARS. Eyes closed as thin, calm, almost straight lines; a tiny, nearly neutral mouth — serene and peaceful, not smiling.
- DARKNESS'S HAND: a huge carbon-black (#1d1a17) hand, painted like an ancient mural, reaches down gently from the top-right and curves around her like a protective shelter — watching over her, not threatening. Optionally, a very faint white hand of LIGHT from the top-left.
- SOULS: a few shapeless, ghost-like souls with flowing tails and two small cyan dot eyes float calmly around the flower bed.
- BOTTOM: layered wave bands of a calm blue sea (#2f5f8a with #abd1c9 crests), like an ancient mural.
- TOP CORNERS: tree branches with dark teal leaves, and a white bird glowing faintly cyan on each side.
- COLORS: deep navy (#072645), teal (#0e5d6d), soul cyan (#299e9d, #abd1c9), white flowers, and one point of gold from the bell. It is the night-time, soul-world mirror of the attached daytime funeral.

Mood: eternal rest, a promise kept, quiet and tender. Landscape 16:9. No text.

[STYLE OVERRIDE 블록]
```
**확인**: ☐ V107과 같은 구도 ☐ 관·십자가 없음 ☐ 나비는 반투명 영혼 + 망토·방울 ☐ 어둠의 손이 보호하듯 ☐ 귀 2개·무표정

---

## 만든 뒤 할 일
1. 후처리 (`Docs/IntroArt/Aseprite-guide.md`, A 트랙 순서): **384×216**으로 줄이기 (E02만 **648×216**) → 40~48색. E01·E02도 아직 원본 크기(1672×941)라 같이 처리 권장
2. `Assets/Art/CutScene/`에 대본과 같은 이름으로 저장
3. Ending 씬 `Main Intro` 오브젝트의 **Cut Images 목록**에 E03~E05 추가 (E01·E02는 등록됨)
4. (선택) 대본 연출 옵션
   - E04는 S12_02와 짝이므로 그대로 / E05는 마지막이라 `@cut E05_paradise` 그대로
   - 마지막 문장 뒤 여운을 원하면 대본 끝에 `@cut none` 한 줄 추가 → 검은 화면 후 타이틀
