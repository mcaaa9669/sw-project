# v2_01_kingdoms — 두 고양이 왕국의 대립

| 항목 | 내용 |
|---|---|
| 대본 | `Main Intro v2.txt` 첫 컷 (3페이지: 사이가 나쁜 왕국 → 치즈/고등어 소개 → 오랜 전쟁) |
| 파일 | `Assets/Resources/Intro/v2_01_kingdoms.png` (288×162) |
| 세계 톤 | 빛의 세계(낮). 단, 좌우 색 온도를 갈라서 대립을 보여줌 |
| 분위기 | 동화책 같은 귀여운 긴장감. 화났지만 무섭지 않게 (내레이션이 "~습니다" 체) |
| 주인공 | 등장 안 함 |

## 구도 (원본 스케치 기준)

```
┌─────────────────────────── 288 × 162 ───────────────────────────┐
│ [동양풍 궁궐 지붕]              하늘              [서양 성 탑 지붕] │
│  곡선 기와, 왼쪽 위 잘림                              오른쪽 위 잘림 │
│        👑황제(치즈)                         👑국왕(고등어)          │
│        궁궐 단 위, 팔짱/소매            ~~강~~   성벽 위, 주먹 들고  │
│        오른쪽을 노려봄                ~~S자~~   홀(지팡이) 듦       │
│   ── 따뜻한 황토 언덕 ──╮        ~~~~        ╭── 회색 돌 성벽 ──    │
│                          ╰ 강이 화면 가운데를 ╯                    │
│  🐱🐱 치즈 병사 (가깝게, 크게)   위→아래로 가름   🐱🐱 고등어 병사    │
│  하단에 잘림, 오른쪽을 노려봄                   하단에 잘림, 왼쪽 노려봄 │
└───────────────────────────────────────────────────────────────────┘
```

- **좌우 4:2:4 분할**: 왼쪽 40% 치즈 왕국 / 가운데 20% 구불구불한 강 / 오른쪽 40% 고등어 왕국
- **시선 대각선**: 위쪽에서는 왕 둘이, 아래쪽에서는 병사들이 강을 사이에 두고 서로 노려본다 → X자 긴장선
- **원근**: 왕은 중경(작게, 높은 곳), 병사는 전경(크게, 화면 아래에서 잘림)
- **가장 중요한 정보**(두 왕의 얼굴과 색)는 위쪽 2/3에 둔다. 그림 칸은 대사창에 가리지 않지만, 아래쪽 병사는 잘려도 괜찮은 요소로 둔다.

## 디자인 구체화

### 치즈 왕국 (왼쪽 · 동양풍)
- **건물**: 처마 끝이 위로 휜 곡선 기와지붕 궁궐(누각). 붉은 기둥, 금색 장식. 왼쪽 위에서 잘려 일부만 보임
- **땅**: 따뜻한 황토색 흙, 노랗게 물든 나무 몇 그루
- **깃발**: 주황색 깃발에 둥근 발자국 문양 (글자 없음)
- **황제**: 주황 얼룩무늬 고양이(치즈 태비), 면류관(윗면이 평평하고 앞뒤로 구슬줄이 늘어진 관), 넓은 소매의 금빛 주황 곤룡포풍 예복. 두 발로 서서 소매 속에 팔을 넣고 거만하게 오른쪽을 노려봄
- **병사**: 치즈 태비 고양이 2~3마리, 챙 넓은 군모, 붉은 조끼 갑옷, 창. 눈썹을 찌푸리고 이를 드러냄

### 고등어 왕국 (오른쪽 · 서양풍)
- **건물**: 회청색 돌로 쌓은 성벽과 원뿔 지붕 탑. 오른쪽 위에서 잘림
- **땅**: 회색 자갈과 차가운 녹색 풀
- **깃발**: 남색 깃발에 물고기뼈 문양 (글자 없음)
- **국왕**: 회색 고등어 태비 고양이, 금관, 흰 털이 달린 남색 망토, 왕홀(위가 둥근 지팡이). 성벽 위에서 한 손 주먹을 치켜들고 왼쪽을 향해 소리침
- **병사**: 고등어 태비 고양이 2~3마리, 둥근 철투구, 둥근 방패와 검. 꼬리털이 바짝 섬

### 가운데
- 하늘에서 내려온 S자 강이 두 나라를 가름. 햇빛에 반짝이는 하늘색
- (선택) 강 위에 반쯤 부서진 작은 나무다리 → "사소한 다툼"의 흔적

### 색 (팔레트 `shell-palette.gpl` 기준)
| 영역 | 색 |
|---|---|
| 하늘(공통) | Sky Pale `#94c8c9` → Sky Blue `#459abb` |
| 왼쪽 치즈 | Sun Gold `#f3dc76`, Warm Cream `#fde2a4`, Calico Orange `#cca981`, 기둥 Flag Red `#591c09`/`#804319` |
| 오른쪽 고등어 | Stone `#545450`, Stone Dark `#464646`, Night Mid `#115280`(망토·깃발), Leaf Shadow `#6f6d2f` |
| 강 | Sky Blue `#459abb` + Soul Mist `#abd1c9` 반짝임 |

## 픽셀 크기 메모 (288×162 기준)
- 왕: 키 약 32~40px. 얼굴이 10px 정도라 **눈썹과 입 모양을 과장**해야 표정이 읽힌다
- 전경 병사: 머리만 약 30px, 몸은 화면 아래에서 잘림
- 모든 고양이는 **귀가 정확히 2개, 머리 위에 하나씩** (귀 3개 문제 예방)

---

## ChatGPT 프롬프트

**첨부**: 원본 스케치 이미지 (+ 1단계에서 스타일을 고정한 같은 대화방에서 요청)

```
Intro cutscene image: v2_01_kingdoms — two cat kingdoms that hate each other.
Follow the composition of the attached rough sketch. The handwritten Korean labels in the sketch are only notes — do not draw any text.

World: World of Life, bright daytime. The left half has warm golden-orange light and the right half has cool grey-blue tones, showing two rival nations.

Layout (left 40% / center 20% / right 40%):
- LEFT — the Cheese Kingdom, East Asian style: a palace with curved, upturned tiled roofs, red pillars and gold ornaments, partly cut off at the top-left edge; warm ochre ground; an orange banner with a simple paw-print emblem.
  On the palace terrace stands the CHEESE EMPEROR: an orange tabby cat standing on two legs, wearing a flat-topped imperial crown with strings of beads hanging in front and behind, and a wide-sleeved golden-orange royal robe. His paws are hidden in his sleeves; he glares proudly to the right.
- CENTER — a winding S-shaped river runs from the top to the bottom of the image and separates the two kingdoms, sparkling light blue in the sun.
- RIGHT — the Mackerel Kingdom, European style: a grey-blue stone castle wall with a round tower and a cone-shaped roof, partly cut off at the top-right edge; grey cobblestones; a navy banner with a fish-bone emblem.
  On top of the castle wall stands the MACKEREL KING: a grey mackerel tabby cat standing on two legs, wearing a gold crown and a navy cape with white fur trim, holding a scepter with a round top. He raises one fist and shouts to the left.
- FOREGROUND (bottom, larger and closer to the camera, cut off by the bottom edge): on the left, 2–3 orange tabby soldier cats with wide-brimmed hats, red vests and spears; on the right, 2–3 grey tabby soldier cats with round iron helmets, round shields and swords. Both groups glare at each other across the river.

The kings and the soldiers glare at each other diagonally across the river, making an X-shaped line of tension.
Every cat has exactly two ears on top of its head. Cute, chibi, storybook style: the cats look angry but not scary — furrowed brows, puffed fur, no blood, no actual fighting.
Camera: wide shot, slightly high angle.
Mood: cute rivalry, tension, storybook.
Nabi: not in this image.
Use the same style rules as before. Landscape, important content in the center for a 16:9 crop. No text.
```

**잘 안 나올 때 추가 요청**
- 강이 안 보임 → `Make the winding river in the center more visible; it must clearly divide the left and right halves.`
- 양쪽 색이 비슷함 → `Make the left side clearly warm golden-orange and the right side clearly cool grey-blue.`
- 너무 진지하거나 무서움 → `Make the cats rounder and cuter, like a children's picture book. Angry but funny.`
- 고양이가 너무 많음 → `Only one ruler and two or three soldiers on each side.`

---

## NAI 프롬프트 (V4.5, 캐릭터 프롬프트 4칸 사용)

**Base Prompt**
```
pixel art, 16-bit, retro game cutscene, fantasy storybook, scenery, soft pixel shading, limited color palette, muted earthy colors, clean pixel clusters, no humans, no text, daytime, pale blue sky, wide shot, high angle, split composition, two rival kingdoms, left side warm golden orange tones, east asian palace, curved tiled roof, red pillars, orange banner, right side cool grey blue tones, european stone castle, castle wall, round tower, conical roof, navy banner, winding river in the center, river dividing the land, cute rivalry, tension, animal focus, multiple cats, chibi
```

**Character 1 — 치즈 황제** (위치: 왼쪽 위 B2 근처)
```
orange tabby cat, bipedal, chibi, flat-topped imperial crown with hanging bead strings, wide-sleeved golden orange royal robe, hands in sleeves, proud, glaring, looking to the side, standing on palace terrace
```
**Character 2 — 고등어 국왕** (위치: 오른쪽 위 D2 근처)
```
grey mackerel tabby cat, bipedal, chibi, gold crown, navy cape with white fur trim, holding scepter, raised fist, shouting, angry, standing on castle wall
```
**Character 3 — 치즈 병사들** (위치: 왼쪽 아래 B4~B5)
```
orange tabby cats, soldiers, bipedal, chibi, wide-brimmed hat, red vest, holding spear, angry, furrowed brows, upper body, foreground
```
**Character 4 — 고등어 병사들** (위치: 오른쪽 아래 D4~D5)
```
grey tabby cats, soldiers, bipedal, chibi, round iron helmet, round shield, sword, angry, puffed fur, upper body, foreground
```

**Undesired Content** (공통 부정 태그 + 이 컷 전용)
```
blurry, smooth gradient, anti-aliasing, 3d, realistic, painterly, text, letters, watermark, signature, logo, ui, frame, border, human, extra ears, three ears, extra limbs, deformed, blood, gore, fighting, oversaturated, neon colors, purple
```
- 크기 1344×768, Vibe Transfer: 타이틀 배경 0.4 + 소품 에셋 시트 0.3
- NAI는 원본 스케치 구도를 직접 따라 하기 어렵다. 구도를 맞추려면 스케치를 **Image2Image**(Strength 0.75~0.85)에 넣고 위 프롬프트로 생성한다
