# v2_03_peace — 절벽 위의 나비, 평화로워진 두 왕국 (가로 이동 컷)

| 항목 | 내용 |
|---|---|
| 대본 | `Main Intro v2.txt` 셋째 컷 (2페이지: "신비한 힘을 가진 삼색냥이 '나비'." → "나비는 두 왕국의 사이를 중재하고는 오래도록 평화를 지켰습니다.") |
| 대본 줄 | `@cut V203_peace_bg pan=10 fg=V203_peace_fg` |
| 파일 ① 배경 | `Assets/Art/CutScene/V203_peace_bg.png` — **486×162 (3:1 파노라마)** |
| 파일 ② 전경 | `Assets/Art/CutScene/V203_peace_fg.png` — **288×162, 투명 배경 PNG** |
| 세계 톤 | 빛의 세계(맑은 낮), 오른쪽 끝으로 갈수록 햇살이 강해짐 |
| 분위기 | 평화, 조화, 따뜻함, 잔잔한 감동 |
| 주인공 | 등장 (전경, 3/4 옆모습, 절벽 위에서 두 왕국을 내려다봄) |

## 연출 방식 (카메라 고정 + 배경만 이동)

```
 배경 V203_peace_bg (486×162) ─ 왼쪽 → 오른쪽으로 카메라가 이동 (10초)
 ┌──────────────────────────────────────────────────────────────────┐
 │ 구름      ☁           ☁          ☁                      ☀ 해   │
 │      (절벽 아래 계곡)   [치즈 궁궐]─🌉─[고등어 성]   들판·언덕  ☀  │
 │                         두 색 고양이들이 어울림       밝은 햇살   │
 └──────────────────────────────────────────────────────────────────┘
 [ 시작 화면 0~288 ]                         [ 끝 화면 198~486 ]

 전경 V203_peace_fg (288×162, 투명) ─ 카메라에 붙어 고정
 ┌──────────────── 288 × 162 ────────────────┐
 │  나비(3/4 옆모습, 크게)                    │
 │  눈 감고 고요한 표정, 망토·귀가 바람에 날림 …투명…│
 │▓▓ 절벽 끝 ▓▓                               │
 └────────────────────────────────────────────┘
```

- 게임에서는 그림 칸(288×162 → 1152×648)이 고정되어 있고, 그 안에서 **배경만 왼쪽으로 흘러가** 카메라가 오른쪽으로 이동하는 것처럼 보인다.
- 전경(나비+절벽)은 칸에 고정 → 나비가 풍경을 바라보는 동안 세상이 지나가는 느낌 (패럴랙스).
- 1초 멈춘 뒤 10초 동안 부드럽게 출발·도착하고, 끝나면 **해가 보이는 오른쪽 끝**에서 멈춘다.
- 이동 속도는 대본에서 `pan=10` 숫자로 조절 (2페이지 읽는 시간에 맞춰 8~14초 권장).

## 배경 구체화 (486×162, 왼쪽→오른쪽 순서)

| 구간 (가로 px) | 내용 | 비고 |
|---|---|---|
| **0 ~ 120** | 절벽 아래로 펼쳐지는 먼 계곡과 하늘, 구름 | 처음에 **나비 뒤에 가려지는 부분** → 중요한 것을 두지 않기 |
| **120 ~ 330** | **나란히 선 두 왕국**: 왼쪽 치즈 궁궐(곡선 기와, 붉은 기둥) + 오른쪽 고등어 성(돌 성벽, 원뿔 탑). 두 나라 사이의 강에 **새로 놓인 튼튼한 다리**. 주황 깃발과 남색 깃발이 나란히 걸림. 치즈냥·고등어냥이 섞여서 시장을 보고 산책하고 뛰어놂 | 이 컷의 주인공 장면. v2_01과 **같은 건물 디자인** 유지 |
| **330 ~ 486** | 넓은 들판, 노란 꽃밭, 완만한 언덕, 오른쪽 위에 **해**와 퍼지는 햇살 | 이동이 끝나는 마지막 화면 |

- 위쪽 1/3: 하늘과 길쭉한 구름 (스케치처럼 가로로 길게)
- 지평선은 세로 약 100px 높이 (아래쪽에 땅과 마을이 충분히 보이게)
- v2_01의 **부서진 다리 → 새 다리**, **노려보던 병사들 → 함께 노는 고양이들**로 "평화"가 그림으로 읽히게
- 색: 빛의 세계 팔레트. 왼쪽은 약간 서늘한 하늘색 → 오른쪽 해 쪽으로 갈수록 금빛·크림색이 강해짐

## 전경 구체화 (288×162, 투명 배경)

- **나비**: 화면 왼쪽 약 35%, 머리부터 가슴까지 크게 (키 기준 약 110~130px, 아래는 화면 밖으로 잘림)
  - **스프라이트와 같은 3/4 옆모습, 오른쪽을 바라봄** → `nabi_reference_clean.png` 각도 그대로라 AI가 따라 하기 쉽다
  - 귀: 가까운 귀는 옆으로 누워 바람에 살짝 날리고, 먼 귀는 위로 섬 (정확히 2개)
  - 눈 감은 실눈 + **거의 무표정에 가까운 고요한 입** (웃지 않음, 신비롭게 평화를 바라보는 표정)
  - 장밋빛 망토와 목 주변 털이 오른쪽에서 부는 바람에 뒤로(왼쪽으로) 날림
  - 빨간 목걸이 금방울에 햇빛이 한 점 반짝
- **절벽**: 왼쪽 아래 구석에 바위 절벽 끝과 풀 몇 포기 (Stage 타일처럼 자갈 흙 + 이끼 낀 풀 윗면)
- 나머지는 **완전 투명**
- (선택) 망토가 날리는 2프레임을 만들면 `V203_peace_fg/01.png, 02.png` 폴더로 넣고 대본에 `3`을 추가 → 초당 3번 펄럭임
  예) `@cut V203_peace_bg pan=10 fg=V203_peace_fg 3`

---

## ChatGPT 프롬프트

같은 대화방(스타일 고정)에서 **두 번 따로** 생성한다.

### ① 배경 파노라마
**첨부**: 이번 스케치 + `v2_01_kingdoms` 최종 이미지 (건물 디자인 참고)

```
Intro cutscene image: V203_peace_bg — a wide panoramic background of the two kingdoms living in peace.
This image will be cropped into a very wide 3:1 strip and the camera will pan across it from left to right, so:
- Put ALL important content inside the middle horizontal band of the image (from about 1/4 to 3/4 of the height). The top and bottom quarters will be cut off.
- The scene must read clearly from left to right as one continuous landscape.
The attached sketch shows the idea (its Korean labels are only notes — draw no text). Draw ONLY the background: no main character and no cliff in the foreground.
Use the same palace and castle designs as in the attached v2_01 image.

From LEFT to RIGHT:
1. Left 25%: open sky with long, flat, horizontal clouds above a distant valley seen from high above. Keep this part simple and calm (a character will cover it later).
2. Middle 45%: the two kingdoms standing side by side in harmony. On the left, the Cheese Kingdom's East Asian style palace with curved tiled roofs and red pillars; on the right, the Mackerel Kingdom's grey stone castle with a round tower. Between them a sturdy new bridge crosses the river. Orange and navy banners hang together. Orange tabby cats and grey tabby cats walk, shop and play together in the streets and on the bridge.
3. Right 30%: wide green fields, yellow flower meadows and gentle hills. At the far right end, the sun shines in the upper part of the sky with soft rays of light.

World: World of Life, clear daytime. The light gets warmer and more golden toward the sun on the right.
Camera: very wide shot, seen from a high cliff, slightly high angle.
Mood: peace, harmony, warmth.
Every cat has exactly two ears. Cute storybook style, same pixel art style as before. No text.
```
**후처리**: 결과(1536×1024)에서 가운데 **1536×512 띠**를 잘라 → **486×162**로 축소 → 팔레트 정리

### ② 전경 (나비 + 절벽)
**첨부**: `nabi_reference_clean.png` + 이번 스케치

```
Intro cutscene image: V203_peace_fg — a foreground layer with a TRANSPARENT background.
This layer will be placed on top of a moving background, so everything except Nabi and the cliff must be fully transparent.

- NABI, large in the left third of the image: head and upper body only, cut off by the bottom edge. Same design and the SAME 3/4 side view facing right as the attached sprite — copy it closely.
  - EXACTLY TWO EARS: the near ear sticks out sideways and flutters slightly in the wind; the far ear points straight up. No other ears.
  - Eyes closed as thin, calm, almost straight lines (not happy upward arcs); a tiny, nearly neutral mouth with at most the faintest hint of a smile. Serene and mysterious, never cheerful.
  - Her dusty rose cape and the fur around her neck blow back to the left in a breeze coming from the right.
  - Red collar with a golden bell that catches a small glint of sunlight.
  - She is gazing out to the right, over a peaceful land.
- CLIFF: in the bottom-left corner, the edge of a rocky cliff with cobblestone soil, a mossy grass top and a few grass tufts, like the game's ground tiles.
- Everything else: fully transparent. No sky, no background, no text.
Same pixel art style as before. Landscape 16:9 framing.
```
**후처리**: 16:9로 자르기 → **288×162**로 축소 → 팔레트 정리 → 투명 PNG로 저장
- 투명 배경으로 안 나오면 `Make the background a single flat bright green color (#00FF00).` 로 다시 요청 → Aseprite 마법봉으로 초록 삭제

### 잘 안 나올 때
- 배경에 나비가 그려짐 → `Remove the character. Background landscape only.`
- 두 왕국이 화면 중앙 띠를 벗어남 → `Move the kingdoms and the sun into the middle horizontal band; keep the top and bottom quarters plain sky and grass.`
- 해가 안 보임 → `Show the sun clearly at the far right of the image, inside the middle band.`
- 전경 나비가 정면으로 그려짐 → `3/4 side view facing right, exactly like the attached sprite.`

---

## NAI 프롬프트 (V4.5)

### ① 배경 — 크기 **1536×512** (Custom, 3:1 그대로 생성 가능)
**Base Prompt**
```
pixel art, 16-bit, retro game cutscene, fantasy storybook, scenery, panorama, very wide shot, high angle, from cliff, no humans, no text, daytime, clear sky, long horizontal clouds, east asian palace and european stone castle side by side, new wooden bridge over river, orange banners and navy banners together, many small cats walking together, town market, green fields, yellow flower meadow, rolling hills, sun on the right, sunbeams, warm golden light, peaceful, harmony
```
**Undesired Content**: 공통 부정 태그 + `character focus, close-up, cliff in foreground`
- Vibe Transfer: v2_01 결과 0.4 + 타이틀 배경 0.3

### ② 전경 — 크기 1344×768 → 288×162
**Base Prompt**
```
pixel art, 16-bit, retro game cutscene, no text, simple background, green background, cliff edge in bottom left corner, mossy grass, cobblestone soil, wind
```
**Character 1 — 나비** (위치: 왼쪽 B3)
```
calico cat, bipedal, chibi, upper body, from side, three-quarter view, facing right, cream white fur, orange patch around eye, grey spots on head, two ears, near ear sideways, far ear up, closed eyes, expressionless, serene, mysterious, dusty rose cape blowing in wind, red collar, golden jingle bell, looking afar, peaceful
```
- 초록 배경은 Aseprite에서 지워 투명으로 만든다
