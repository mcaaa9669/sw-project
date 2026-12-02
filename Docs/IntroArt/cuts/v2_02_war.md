# v2_02_war — 나비의 등장, 평화의 푸른 파장

| 항목 | 내용 |
|---|---|
| 대본 | `Main Intro v2.txt` 둘째 컷 (2페이지: "오랜 전쟁을 끝낸 이가 있었으니..." → "두 색을 모두 가진 작은 고양이 한 마리가 전쟁을 끝냈습니다.") |
| 파일 | `Assets/Resources/Intro/v2_02_war.png` (288×162) |
| 세계 톤 | 빛의 세계(낮) 배경 + 영혼의 세계 색의 **푸른 파장** |
| 분위기 | 놀라움, 경이로움, 긴장이 풀리는 순간. 여전히 귀여운 동화체 |
| 주인공 | **등장 (정면, 공중에 떠 있음)** |
| 전환 | 대본에 `@cut v2_02_war cross` → v2_01 위로 겹쳐지며 나비가 나타남 (배경이 같아야 효과가 남) |

## 핵심 아이디어
**v2_01과 같은 배경·같은 인물 배치**에서 두 가지만 바뀐다.
1. 하늘 가운데에 나비가 나타난다.
2. 나비에게서 퍼진 **평화의 푸른 파장**이 두 왕국 전체를 감싸고, 모두의 표정이 분노에서 **놀람**으로 바뀐다.

→ 배경이 같으므로 **v2_01 완성 이미지를 편집해서** 만드는 것이 가장 좋다. 구도와 그림체가 그대로 이어지고,
게임에서 컷이 넘어갈 때 "같은 장면에 나비가 나타나는" 효과가 난다.

## 구도 (원본 스케치 기준)

```
┌─────────────────────────── 288 × 162 ───────────────────────────┐
│ [궁궐]   ～～파장～～       ✨ 나비 ✨       ～～파장～～   [성 탑] │
│          ～～～         정면, 공중에 뜸         ～～～            │
│   😲 황제               망토 펄럭, 방울          😲 국왕           │
│   눈 휘둥그레              │  │                 입 벌림, 굳음      │
│                     파장이 아래로 흘러내림                          │
│ ─ 황토 언덕 ─～～～～～   (강 자리)   ～～～～～─ 돌 성벽 ─        │
│  😮🐱 우와~ 치즈 병사  ～～ 파장이 병사들 감쌈 ～～  😮🐱 고등어 병사│
└───────────────────────────────────────────────────────────────────┘
```

- **나비가 화면 정중앙 위쪽**(위에서 1/3 지점), 두 왕 사이에 떠 있다. 가장 밝은 곳이 나비가 되게 해서 시선을 모은다.
- **파장의 흐름**: 나비를 중심으로 ① 위쪽 하늘에 큰 물결 아치 2개가 좌우로 퍼지고 ② 발 아래로 두 줄기가 흘러내려 강 자리를 따라 내려온 뒤 ③ 화면 아래에서 좌우로 갈라져 양쪽 병사들을 감싼다.
  → 원래 두 나라를 **가르던 강 자리를, 이어 주는 빛**이 대신하는 구도.
- 나비 주변에 짧은 빛살(스케치의 짧은 선들) = 등장 효과

## 디자인 구체화

### 나비 (정면 버전, 이 컷에서 처음 정면으로 등장)
- 스프라이트와 같은 디자인을 **정면**으로: 크림색 털, 왼쪽 눈가 주황 얼룩, 머리 위 회색 얼룩
- **귀 (스케치 기준)**: 정확히 2개. **화면 왼쪽 귀는 위로 곧게 서고, 화면 오른쪽 귀는 옆으로 비스듬히 누움** — 짝짝이 귀가 나비의 특징
- 눈은 감은 실눈 그대로, 대신 **눈썹을 진지하게** (단호한 표정)
- 장밋빛 망토가 바람에 펄럭이며 펼쳐지고, 아래로 두 다리가 늘어짐. 꼬리는 위로 S자
- 빨간 목걸이와 금방울이 가슴 가운데에서 빛남
- 몸 둘레로 시안 빛이 은은하게 번짐

### 평화의 푸른 파장
- 색: 영혼 팔레트 — 시안 `#299e9d`, 밝은 `#abd1c9`, 가장자리 `#0e5d6d`
  → 나중에 나오는 **영혼계와 같은 색**이라, 나비의 힘이 영혼과 이어져 있다는 복선이 된다
- 모양: 반투명한 리본·물결 띠. 날카로운 번개가 아니라 **부드러운 곡선**
- 파장이 지나간 자리에 작은 빛 알갱이가 흩어짐

### 인물 표정 변화 (v2_01 → v2_02)
| 인물 | v2_01 | v2_02 |
|---|---|---|
| 치즈 황제 | 거만하게 노려봄 | 눈이 휘둥그레, 입을 벌리고 나비를 올려다봄 |
| 고등어 국왕 | 주먹을 들고 소리침 | 주먹을 내리고 굳음, 동그란 눈, 놀란 입 |
| 치즈 병사들 | 이를 드러냄 | 눈이 반짝, "우와~" 하는 감탄 표정, 창을 내림 |
| 고등어 병사들 | 털이 곤두섬 | 동그란 눈, 입 벌림, 방패를 내림 |

- (선택) 병사 한두 마리 손에서 **무기가 떨어지는** 모습 → "전쟁을 끝냈다"가 그림으로 바로 읽힘

### 빛
- 나비 주변이 가장 밝고, 양쪽 끝으로 갈수록 약간 어둡게 → 시선이 가운데로
- 양쪽 왕국 색(왼쪽 따뜻한 금빛 / 오른쪽 회청색)은 v2_01 그대로 유지

## 픽셀 크기 메모 (288×162 기준)
- 나비: 키 약 48~56px (게임 스프라이트보다 조금 큼, 이 컷의 주인공이므로)
- 파장 띠 두께: 4~8px, 안쪽은 밝게 바깥은 어둡게 2~3단 명암
- 놀란 표정은 **동그란 눈(2×2~3×3 흰 점) + 동그란 입**으로 과장

---

## ChatGPT 프롬프트

### A안 (추천) — v2_01 완성 이미지를 편집해서 만들기
**첨부**: `v2_01_kingdoms` 최종 이미지 + 이번 스케치 + `nabi_reference_clean.png`

```
Edit the first attached image (our v2_01_kingdoms cutscene) to create the next cutscene, v2_02_war.
Keep the background, buildings, river, colors, art style and the positions of all the cats exactly the same. Only change what is listed below.
The second attachment is my rough sketch of the new elements; its handwritten Korean labels are only notes — do not draw any text.
The third attachment shows Nabi's design.

CHANGES
1. NABI APPEARS: In the sky at the top center, between the two rulers, Nabi floats in midair, facing the viewer.
   - Same design as the reference: cream white fur, orange patch around one eye, small grey spots on top of her head, eyes closed as short curved lines, a dusty rose cape, a red collar with a golden bell in the middle of her chest.
   - EXACTLY TWO EARS: the ear on the left side of the image points straight up; the ear on the right side of the image sticks out sideways and droops. No other ears.
   - Serious, determined eyebrows. Her cape flutters open in the wind, her two small legs dangle below, and her tail curls up in an S shape.
   - Short rays of light burst around her. She is the brightest point in the image.
2. THE BLUE WAVE OF PEACE: soft, semi-transparent cyan ribbons of light (#299e9d with light #abd1c9 highlights) flow out from Nabi.
   - Two large wave arcs spread left and right across the sky.
   - Two streams flow down from her feet along the river and then split left and right at the bottom, gently wrapping around the soldiers of both kingdoms.
   - Small sparkles of light are scattered along the waves. Smooth curves, not lightning.
3. EVERYONE IS AMAZED (no more anger):
   - The Cheese Emperor looks up at Nabi with wide round eyes and an open mouth.
   - The Mackerel King lowers his fist and freezes with round eyes and an open mouth.
   - The soldiers on both sides look up in wonder with round shining eyes and open mouths, lowering their spears, swords and shields. One or two soldiers drop their weapons.
4. LIGHT: brightest around Nabi, slightly darker toward the left and right edges. Keep the warm left side and the cool grey-blue right side.

Cute storybook style, same pixel art style as before. Landscape, same framing as the first image. No text.
```

### B안 — 처음부터 새로 만들기 (A안이 잘 안 될 때)
```
Intro cutscene image: v2_02_war — the little hero ends the war.
Follow the composition of the attached rough sketch. The handwritten Korean labels are only notes — do not draw any text.
Same setting as the previous image: the East Asian style Cheese Kingdom palace on the left (warm golden-orange), the European style Mackerel Kingdom castle on the right (cool grey-blue), the Cheese Emperor on the left terrace, the Mackerel King on the right castle wall, and soldier cats of both kingdoms in the foreground at the bottom.

[A안의 CHANGES 1~4를 그대로 붙여넣기]

Camera: wide shot, slightly high angle.
Mood: wonder, awe, the moment the tension melts away.
Use the same style rules as before. Landscape, important content in the center for a 16:9 crop. No text.
```

### 잘 안 나올 때
- 배경이 바뀜 → `Keep everything from the first image unchanged except Nabi, the blue waves and the facial expressions.`
- 나비 귀가 3개 / 귀 모양이 다름 → 나비 부분만 선택(편집) 후 `Exactly two ears: left ear straight up, right ear sideways and drooping. Remove any other ears.`
- 파장이 번개처럼 날카로움 → `Make the waves soft, flowing, semi-transparent ribbons of light, like silk in water.`
- 파장이 그림을 너무 가림 → `Make the waves thinner and more transparent so the cats and buildings are clearly visible.`
- 나비가 너무 작음 → `Make Nabi bigger; she should be the clear focal point at the top center.`

---

## NAI 프롬프트 (V4.5)

NAI는 편집 기능이 약하므로 **v2_01 결과를 Image2Image(Strength 0.55~0.65)** 에 넣고, 가운데 위쪽은 **Inpaint**로 나비만 그리는 2단계를 추천.

**Base Prompt**
```
pixel art, 16-bit, retro game cutscene, fantasy storybook, scenery, soft pixel shading, limited color palette, no text, daytime, wide shot, high angle, split composition, east asian palace on left, warm golden orange tones, european stone castle on right, cool grey blue tones, glowing cyan light ribbons, flowing waves of light, magic aura spreading over both sides, light particles, sparkles, light rays, center glow, surprised cats, awe, multiple cats, chibi
```
**Character 1 — 나비** (위치: 가운데 위 C2)
```
calico cat, small cat, bipedal, chibi, floating in midair, facing viewer, cream white fur, orange patch around eye, grey spots on head, two ears, one ear up one ear sideways, closed eyes, serious eyebrows, determined, dusty rose cape fluttering, red collar, golden jingle bell, tail curled up, cyan glowing aura, light rays
```
**Character 2 — 치즈 황제** (B2~B3)
```
orange tabby cat, bipedal, chibi, flat-topped imperial crown with bead strings, golden orange royal robe, surprised, wide eyes, open mouth, looking up
```
**Character 3 — 고등어 국왕** (D2~D3)
```
grey mackerel tabby cat, bipedal, chibi, gold crown, navy cape, scepter, surprised, wide eyes, open mouth, frozen
```
**Character 4 — 병사들** (B5, D5)
```
orange tabby cats and grey tabby cats, soldiers, chibi, looking up, sparkling eyes, open mouth, amazed, lowering weapons, dropping spear
```
**Undesired Content**
```
blurry, smooth gradient, anti-aliasing, 3d, realistic, painterly, text, letters, watermark, logo, ui, frame, border, human, extra ears, three ears, extra limbs, deformed, lightning, explosion, fire, blood, angry, oversaturated, neon colors, purple
```
