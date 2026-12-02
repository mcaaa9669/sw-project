# SHELL 인트로 컷 — ChatGPT(이미지 생성) 스타일 기본 세팅

`NAI-style-guide.md`와 같은 기준을 ChatGPT용으로 옮긴 것.
테마·팔레트·후처리는 NAI 가이드와 동일하다 (`shell-palette.gpl` 공용).

## NAI와 다른 점

| | NAI | ChatGPT |
|---|---|---|
| 프롬프트 | 쉼표 태그 | **자연어 문장** (영어 권장, 한국어도 가능) |
| 부정 태그 | Undesired Content 칸 | 별도 칸 없음 → 프롬프트 안에 "Avoid: ..."로 적기 |
| 그림체 맞추기 | Vibe Transfer | **참고 이미지를 채팅에 직접 첨부** |
| 일관성 유지 | 시드·Vibe 고정 | **같은 대화방**에서 계속 생성 (앞에서 정한 스타일·캐릭터를 기억) |
| 비율 | 1344×768 지정 | 가로형 3:2(1536×1024)로 나옴 → 16:9로 잘라서 사용 |

## 사용 순서

1. **새 대화방**을 하나 만들고, 인트로 컷은 전부 그 방에서만 만든다.
2. **[1단계] 스타일 고정 메시지**를 참고 이미지와 함께 보낸다.
3. **[2단계] 캐릭터 시트**를 만들어 주인공 외형을 고정한다.
4. 이후 컷마다 **[3단계] 컷 요청 템플릿**에 장면 설명만 바꿔 보낸다.
5. 결과물은 NAI 가이드 5절과 같은 방법으로 후처리 (16:9로 자르기 → 288×162 → 팔레트로 색 정리).

---

## [1단계] 스타일 고정 메시지

**첨부 이미지**: `ShellTitleBackground.png`, `St1_Soul_Background.png`, Stage01 스크린샷, 소품 에셋 시트
(주인공 이미지는 여기서 넣지 않는다. 설정 스케치는 귀 각도가 스프라이트와 달라 AI가 헷갈리므로 쓰지 않는다 → 2단계 참고)

```
I'm making intro cutscene images for a 2D pixel-art platformer game. Please study the attached reference images and use this exact style for every image I ask for in this chat. Don't generate an image yet — just confirm the style rules back to me.

STYLE RULES
- 16-bit era pixel art with a consistent, visible pixel grid. It should look like it was drawn at about 288×162 pixels and scaled up with nearest-neighbor (crisp square pixels, no blur, no smooth gradients, no anti-aliasing).
- Soft pixel shading with dithering, limited color palette (about 32 colors), muted earthy tones.
- Nature is drawn like the references: rounded clumps of olive-green leaves, brown cobblestone soil with mossy grass tops, simple layered hills fading into the distance.
- Dark brown pixel outlines on characters only; backgrounds have no hard outlines.
- Storybook fantasy mood, calm and gentle, like a retro game's opening story.

TWO WORLDS (the game's main theme)
- World of Life (daytime): warm sunlight, golden-yellow and olive-green leaves, brown earth, pale blue sky with soft white clouds. Key colors: #d8d384, #95985b, #6f6d2f, #4b3621, #f3dc76, #94c8c9.
- World of Souls (night): deep navy-to-teal tones, glowing cyan plants, floating light particles, soft mist. Key colors: #299e9d, #0e5d6d, #05404e, #2477bc, #072645, #abd1c9.
- Accent colors: dusty rose #a25542, golden yellow #e2c969, deep red #591c09.

ALWAYS AVOID
Text, letters, logos, watermarks, UI, frames or borders, humans, realistic or 3D rendering, painterly brush strokes, smooth airbrushed gradients, neon or oversaturated colors, purple or pink skies.

FORMAT
Landscape images. Keep important content in the center so I can crop it to 16:9.
```

---

## [2단계] 주인공 고정 (⚠️ 귀 3개 문제 대응판)

**왜 귀가 3개가 됐나**: 스프라이트가 전부 **3/4 옆모습**이라 가까운 귀는 옆으로 누워 있고 먼 귀는 위로 서 있다.
그런데 프롬프트에는 "droopy ears that hang down to the sides(양옆으로 처진 귀)"라고 써 있고, 정면·뒷모습까지 요구했다.
AI가 "옆으로 처진 귀 2개 + 그림에 보이는 서 있는 귀 1개"를 합쳐 3개를 그린 것.
→ **정면/뒷모습을 만들게 하지 말고, 스프라이트와 같은 각도만** 요청한다. 귀는 개수와 위치를 숫자로 못박는다.

**준비**
- 기존 대화방은 버린다. (틀린 그림이 대화에 남아 있으면 계속 따라 그린다) → **새 대화방**
- 첨부는 2장만: `Docs/IntroArt/reference/nabi_reference_annotated.png`, `nabi_reference_clean.png`
  (스프라이트를 8배로 확대한 것. 작은 원본 시트보다 AI가 훨씬 잘 읽는다)

**2-1. 먼저 이해했는지 확인 (그림 그리지 않음)**
```
Look at the two attached images of my game character. Don't draw anything yet.
Describe her in detail: how many ears she has, where each ear is and which direction it points, her eyes, fur pattern, clothes, collar, and tail.
The labels in the annotated image are only explanations — never draw text.
```
→ 답변에서 귀가 2개, "가까운 귀는 옆으로 누움 / 먼 귀는 위로 섬"이라고 나오면 다음 단계로. 틀리게 말하면 그 부분만 바로잡아 준다.

**2-2. 같은 각도로 다시 그리기**
```
Now redraw this exact character as a clean, larger pixel-art illustration, in the SAME 3/4 side view facing right, standing on a plain white background. Copy the attached sprite as closely as possible; only make it cleaner and more detailed.

Strict rules:
- She has EXACTLY TWO ears. Ear 1 (the near ear, on the left of the head in the image) sticks out sideways and droops slightly. Ear 2 (the far ear) points straight up from the back of the head. No other ears anywhere.
- Eyes closed as thin, calm, almost straight lines (not happy upward arcs); a tiny, nearly neutral mouth with at most the faintest hint of a smile. Serene and mysterious, never cheerful. No grin, no open mouth, no ":3" cat mouth, no blush.
- Cream white fur; orange patch around the visible eye; small grey-brown spots on top of the head.
- Dusty rose poncho covering the body, only the legs show. Red collar with a golden bell at the front.
- Thin tail curling up behind her, white with orange and grey spots.
- No text, no labels, no extra characters.
From now on, call this character "Nabi" and keep this design in every image.
```

**2-3. 결과에 문제가 있을 때 — 말로 고치지 말고 "편집(선택)" 기능 사용**
1. 생성된 이미지를 클릭 → 편집(브러시로 영역 선택) 모드
2. 잘못된 귀만 칠하고 → `Remove this extra ear and fill it with the background.`
3. 전체를 다시 그리게 하면 다른 곳이 또 바뀌므로, **고칠 부분만 선택해서** 수정한다.

> 마음에 드는 결과가 나오면 "이 디자인으로 확정. 앞으로 Nabi는 이 모습 그대로." 라고 말해둔다.
> 컷 요청할 때마다 확정 이미지를 같이 첨부하면 가장 안정적이다.

**✅ 가장 확실한 방법: 주인공은 AI에게 맡기지 않기**
인트로 컷(288×162)에서 주인공은 게임 스프라이트(64px 칸, 키 약 45px)와 거의 같은 크기다.
→ AI로는 **배경만** 만들고(`Nabi: not in this image`), Aseprite에서 **실제 스프라이트를 붙여 넣는다.**
스프라이트 시트에 서기·걷기·웅크려 자기 프레임이 다 있어서 대부분의 컷을 이걸로 만들 수 있고,
게임 속 캐릭터와 100% 똑같다. 뒷모습처럼 시트에 없는 자세만 직접 그리거나 AI+편집으로 만든다.

---

## [3단계] 컷 요청 템플릿

```
Intro cutscene image: [컷 이름]
World: [World of Life / World of Souls / Darkness / Light and Darkness split]
Scene: [무엇이 어디에 있는지 1~3문장]
Camera: [wide shot / medium shot / close-up], [eye level / low angle / high angle]
Mood: [분위기 2~3단어]
Nabi: [등장 안 함 / 위치·자세·방향]
Use the same style rules as before. Landscape, important content in the center for a 16:9 crop. No text.
```

### 세계 톤 문장 (World 줄 대신 길게 쓰고 싶을 때)
- **World of Life**: `Warm daytime light, golden sun, olive and yellow-green leaves, brown earth, pale blue sky, peaceful and cozy.`
- **World of Souls**: `Night in deep blue and teal, glowing cyan plants and floating light particles, soft mist, dreamy and quiet.`
- **Darkness**: `Ominous and dim; black silhouettes of shadow creatures with glowing cyan eyes, smoke, heavy shadows, little light.`
- **Light and Darkness split**: `Split composition: the left half is warm golden daylight, the right half is deep blue night with cyan glowing particles, blending in the middle like the game's title screen.`

### 등장 고양이 문장
- 치즈냥 왕국 사람들: `orange tabby cats wearing simple medieval clothes`
- 고등어냥 왕국 사람들: `grey mackerel tabby cats wearing simple medieval clothes`
- 멀리 작게 나오는 Nabi: `Nabi appears small in the distance, recognizable by her rose cape and golden bell.`

---

## 확인용 테스트 (스타일 확정용)

```
Intro cutscene image: style test
World: World of Souls
Scene: A big old tree stands on a gentle grassy hill under a starry night sky. White flowers and glowing cyan particles drift around it.
Camera: wide shot, eye level
Mood: peaceful, dreamy, quiet
Nabi: curled up asleep among the roots of the tree, small in the frame
Use the same style rules as before. Landscape, important content in the center for a 16:9 crop. No text.
```

## 수정 요청 예시 (결과가 어긋날 때)

| 문제 | 이렇게 말하기 |
|---|---|
| 픽셀이 흐리거나 너무 촘촘함 | `Make the pixels bigger and crisper, like a 288×162 image scaled up 4x. No blur.` |
| 색이 너무 쨍함 | `Reduce saturation and use the muted earthy palette from the references.` |
| 그림체가 참고와 다름 | `Match the attached title background more closely: leaf shapes, soil texture, color tones.` |
| 주인공 외형이 바뀜 | (확정 시트 첨부) `Keep Nabi exactly like this sheet: droopy ears, closed eyes as calm thin lines, a serene, mysterious face with no smile, rose cape, golden bell.` |
| 글자가 들어감 | `Remove all text and letters.` |
| 일부만 고치고 싶음 | 이미지에서 해당 부분을 선택(편집 기능)한 뒤 `Change only this part: ...` |
