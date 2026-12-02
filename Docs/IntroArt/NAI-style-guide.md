# SHELL 인트로 컷 — NovelAI 스타일 기본 세팅

인트로 컷 이미지를 NovelAI(NAI Diffusion V4.5)로 만들 때 쓰는 공통 기준.
컷별 프롬프트는 **[공통 베이스] + [세계 톤 1개] + [장면 태그]** 로 조립한다.

---

## 1. 테마 정리 (참고 이미지에서 뽑은 것)

| 구분 | 특징 | 핵심 색 |
|---|---|---|
| **그림체** | 16-bit풍 픽셀아트, 부드러운 명암, 채도 낮은 흙빛 톤, 둥근 잎 덩어리, 자갈 흙. 강한 외곽선은 캐릭터에만 | — |
| **빛의 세계** (생명/낮/Stage) | 올리브 녹색 잎, 갈색 자갈 흙, 크림·금색 햇빛, 옅은 하늘색 | `#d8d384` `#95985b` `#6f6d2f` `#4b3621` `#f3dc76` `#94c8c9` |
| **영혼의 세계** (밤/어둠/영혼계) | 짙은 남색~청록, 시안 발광 식물, 떠다니는 빛 알갱이, 안개 | `#299e9d` `#0e5d6d` `#05404e` `#2477bc` `#072645` `#abd1c9` |
| **포인트** | 주인공 망토의 탁한 장밋빛, 빨간 목걸이와 금방울, 붉은 깃발, 금빛 별 | `#a25542` `#bb826a` `#591c09` `#e2c969` |
| **타이틀 구도** | 왼쪽 = 따뜻한 빛의 세계 / 오른쪽 = 푸른 영혼의 세계, 가운데에서 그라데이션 | — |

> 전체 팔레트: `Docs/IntroArt/shell-palette.gpl` (Aseprite / GIMP에서 불러오기)

**주인공 (삼색 고양이 '나비')**
크림색 바탕 + 왼쪽 눈 주위 주황 얼룩 + 머리·귀 회색 얼룩, 처진 큰 귀, 실눈(감은 듯한 눈),
몸 전체를 덮어 다리만 보이는 탁한 장밋빛 망토, 빨간 목걸이와 노란 방울, 끝이 회색인 흰 꼬리, 두 발로 섬.

---

## 2. 생성 설정

| 항목 | 값 | 이유 |
|---|---|---|
| 모델 | NAI Diffusion V4.5 Full | 캐릭터 프롬프트 분리, 자연어 이해가 좋음 |
| 해상도 | **1344 × 768** (Custom) | 16:9에 가까움 → 나중에 288×162로 축소 |
| Steps | 28 | 기본값 |
| Prompt Guidance | 5 ~ 6 | 너무 높으면 색이 탁해지고 과포화 |
| Guidance Rescale | 0 ~ 0.2 | |
| Sampler | Euler Ancestral | 기본값 |
| Quality Tags 자동 추가 | ON | |
| Undesired Content 프리셋 | Heavy | 아래 부정 태그와 함께 사용 |

**Vibe Transfer (그림체 맞추기, 가장 중요)**
아래 이미지를 Vibe Transfer에 넣으면 프롬프트만 쓸 때보다 톤이 훨씬 잘 맞는다.

| 이미지 | Reference Strength | Information Extracted | 쓰는 경우 |
|---|---|---|---|
| `Assets/Art/TitleScreen/ShellTitleBackground.png` | 0.45 | 0.7 | 모든 컷 (기본) |
| `Assets/Art/Background/St1_Soul_Background.png` | 0.4 | 0.7 | 영혼계·밤 컷 |
| 에셋 소품 시트 / Stage01 스크린샷 | 0.3 | 0.5 | 마을·왕국·장례식 컷 |

- Strength를 0.6 이상으로 올리면 구도까지 따라 하니 0.3~0.5로 유지한다.
- 주인공이 나오는 컷: 캐릭터 시트를 V4.5의 캐릭터 참조 기능(플랜에 있을 경우)에 넣으면 외형이 더 일정하게 나온다.

---

## 3. 프롬프트 블록

### [공통 베이스] — 모든 컷의 Base Prompt 맨 앞
```
pixel art, 16-bit, retro game cutscene, fantasy storybook, scenery, soft pixel shading, limited color palette, muted earthy colors, clean pixel clusters, rounded leaf clumps, cobblestone soil, gentle atmospheric perspective, no humans, no text
```

### [세계 톤] — 컷 분위기에 맞춰 1개만 추가
**빛의 세계 (생명·낮·왕국)**
```
daytime, warm sunlight, golden light, olive green foliage, yellow-green leaves, brown earth, pale blue sky, soft white clouds, cozy, peaceful
```
**영혼의 세계 (밤·안식·낙원)**
```
night, deep blue and teal tones, cyan glow, bioluminescent plants, floating light particles, sparkles, soft mist, dreamy, calm, quiet
```
**어둠 (마물·마왕·질투)**
```
dark, ominous, black silhouettes, shadow creatures, glowing cyan eyes, dim teal light, smoke, heavy shadows, low key lighting
```
**빛과 어둠 대비 (v1 태초·타이틀풍)**
```
split composition, left side warm golden daylight, right side deep blue night, glowing cyan particles, gradient sky, symmetry, mythic
```

### [주인공] — V4.5 Character Prompt 칸에 넣기
```
calico cat, small cat, bipedal, chibi proportions, cream white fur, orange patch around left eye, grey patches on head and ear, large droopy ears, closed eyes, expressionless, serene, mysterious, tiny mouth, dusty rose poncho covering whole body, only legs visible, red collar, small golden jingle bell, white tail with grey tip, dark brown pixel outline
```
- 뒷모습: 맨 앞에 `from behind, back view,` 를 추가한다.
- 멀리 작게 나올 때: `small figure, distant,` 를 추가하고 캐릭터 태그는 앞쪽 5~6개만 남긴다.
- 고양이 무리(왕국 백성): `many cats, crowd of cats, cats wearing simple medieval clothes`
  - 치즈냥: `orange tabby cat`
  - 고등어냥: `grey tabby cat, mackerel tabby`

### [Undesired Content] — 공통 부정 태그
```
smile, grin, :3, ^_^, happy, open mouth, blush, blurry, smooth gradient, anti-aliasing, high detail painting, 3d, realistic, photorealistic, oil painting, watercolor, sketch, jpeg artifacts, noise, chromatic aberration, text, letters, watermark, signature, logo, ui, frame, border, letterbox, human, anime girl, extra limbs, extra tail, deformed, neon colors, oversaturated, purple, pink sky
```

### 강조 문법 (V4.5)
- `1.3::cyan glow::` → 1.3배 강조, `0.7::clouds::` → 약하게
- `{tag}` = 약 1.05배, `[tag]` = 약 0.95배

---

## 4. 확인용 테스트 프롬프트

**A. 캐릭터 시트 (외형 고정용)** — 1024×1024, Vibe Transfer 없이
```
Base: pixel art, 16-bit, character sheet, multiple views, front view, side view, back view, simple white background, no humans, no text
Character: (위 [주인공] 블록)
```

**B. 스타일 테스트 컷 (낮잠 자는 용사)** — 1344×768, Vibe: 타이틀 배경 0.45
```
Base: (공통 베이스), (영혼의 세계), wide shot, big old tree on a grassy hill, sleeping under the tree, white flowers, glowing particles drifting
Character: (주인공 블록), lying down, curled up, sleeping
```
이 두 장이 게임 화면과 어울리면 기준 확정 → 이후 컷은 장면 태그만 바꾼다.

---

## 5. 후처리 (AI 이미지 → 게임용 픽셀아트)

NAI 결과물은 "픽셀아트처럼 보이는" 그림이라 픽셀 격자가 고르지 않다. 아래 순서로 정리한다.

1. **16:9로 자르기**: 1344×768 → 1344×756 (위아래 6px씩)
2. **축소**: 288×162 (Nearest Neighbor). 디테일이 뭉개지면 384×216.
3. **색 줄이기**: Aseprite에서 `shell-palette.gpl`을 불러오고 `Sprite > Color Mode > Indexed`
4. **손보기**: 튀는 점, 뭉개진 눈·얼굴 정리. 특히 주인공의 얼룩 위치와 방울 색을 확인
5. **저장**: 축소한 크기 그대로 PNG로 `Assets/Resources/Intro/컷이름.png` 에 저장
   (게임에서 1152×648 칸에 4배로 확대되고 Point 필터가 자동 적용됨)

> 288×162 기준이면 게임 속 주인공 스프라이트(약 40px)와 비슷한 비율로 맞출 수 있다.
