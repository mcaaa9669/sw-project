# 인트로 v1 — 신화·벽화 스타일 기준 (ChatGPT용)

v1(빛과 어둠의 신화) 7컷 전체에 쓰는 공통 기준. 컷별 프롬프트는 `cuts/v1_cuts.md`.

## 1. 레퍼런스에서 가져올 것

| 레퍼런스 | 가져올 요소 | 쓰는 컷 |
|---|---|---|
| 이집트 무덤 벽화 | **옆모습(측면)으로 줄지어 선 인물 행렬**, 평평한 색면, 금빛 황토 바탕, 위아래 장식 띠, 신은 크게 사람은 작게(위계 크기) | 1-2(1), 1-3, 1-7 |
| 고구려 고분벽화(수렵도) | **물결 띠처럼 겹친 산과 구름**, 달리는 동물의 역동적인 실루엣, 붓으로 그은 듯한 윤곽선, 빛바랜 황토 바탕 | 1-2(2), 1-3, 1-5 |
| 폼페이 프레스코 | 부드러운 파스텔 톤의 일상 장면, 회벽 질감, 가장자리의 은은한 갈라짐 | 1-3, 1-7 |
| 2D 애니메이션 꿈 장면 (붉은 단색 액션) | **빨강·검정 2색 고대비 실루엣**, 방사형 햇살 배경, 붓 터치 가장자리, 과감한 동작 | 1-4, 1-5, 1-6 |

> 작품명·캐릭터명은 프롬프트에 쓰지 않는다. 위 "가져올 요소"만 말로 풀어 쓴다.
> 레퍼런스 이미지는 **첨부해도 되지만 "구도·인물은 따라 하지 말고 색감·질감·평면성만 참고"** 라고 꼭 적는다.

## 1-1. 나비의 표정 규칙 ⭐
나비는 **은은하고 신비로운 분위기**가 특징인 캐릭터. 모든 컷에서 아래를 지킨다.

| 지킬 것 | 금지 |
|---|---|
| 눈: 가늘고 차분한 **거의 일자인 선** (명상하듯) | 위로 휜 웃는 눈 `^ ^` |
| 입: 아주 작고 거의 무표정, 미소는 **있는 듯 없는 듯** | 활짝 웃음, 벌린 입, `:3` 고양이 입, 볼 홍조 |
| 인상: 고요함, 아득함, 무언가 알고 있는 듯한 느낌 | 명랑함, 귀여운 척 |

결과물에서 나비가 웃고 있으면 얼굴만 선택(편집)해서:
```
Change only Nabi's face: eyes closed as thin, calm, almost straight lines (not happy arcs), a tiny nearly neutral mouth. Serene and mysterious, not smiling. Keep everything else.
```

## 2. 벽화 느낌 60% 조절표

| 벽화 쪽 60% (넣는다) | 게임 일러스트 쪽 40% (남긴다) |
|---|---|
| 평평한 색면, 명암은 2~3단계만 | 형태가 또렷하고 읽기 쉬운 실루엣 |
| 광물 안료 팔레트 (황토·적토·녹청·청금·먹·석회백) | 영혼 시안 빛, 금방울 빛 같은 **게임 포인트 색은 발광 유지** |
| 인물은 측면·정면의 단순한 자세, 장식 띠·물결 문양 | 나비의 디자인과 귀여운 비율은 그대로 |
| **회벽 질감은 은은하게**, 갈라짐은 가장자리에만 살짝 | 화면 전체가 낡아 보이지 않게, 중심부는 깨끗하게 |
| 원근 거의 없음, 겹쳐 쌓는 배치 | 그래도 전경·중경·배경 구분은 남김 |

- **벽화 느낌이 너무 강할 때**: `Reduce the mural effect: less plaster texture and cracks, cleaner shapes, more like a game illustration inspired by a mural.`
- **벽화 느낌이 너무 약할 때**: `Make it look more like an ancient wall painting: flatter colors, mineral pigment palette, faint plaster texture, figures in profile.`

## 3. 벽화 팔레트

| 이름 | HEX | 용도 |
|---|---|---|
| Lime White | `#efe6d2` | 빛, 흰 실루엣, 밝은 바탕 |
| Plaster | `#e3d3b0` | 회벽 바탕 |
| Yellow Ochre | `#c99a45` | 금빛 바탕, 땅 |
| Red Ochre | `#9b3b25` | 전쟁, 마왕, 붉은 하늘 |
| Terracotta | `#b8553a` | 동물 피부, 지붕 |
| Malachite | `#4f8a6b` | 풀, 들판 |
| Egyptian Blue | `#2f5f8a` | 강, 영혼 바다 |
| Lapis Deep | `#1f3558` | 밤, 어둠 |
| Umber | `#5a4030` | 윤곽선, 나무 |
| Carbon Black | `#1d1a17` | 어둠, 검은 실루엣 |
| Soul Cyan | `#299e9d` / `#abd1c9` | 영혼, 마물의 빛 (발광) |
| Bell Gold | `#e2c969` | 나비의 방울 빛 (발광) |

---

## 4. ChatGPT 고유 그림체 억제 블록 ⭐ (모든 컷 프롬프트 맨 끝에 붙이기)

ChatGPT 기본 그림체의 특징 = **노란 세피아 필터, 에어브러시 그라데이션, 반짝이·블룸·빛번짐, 크고 반짝이는 눈, 과한 디테일, 매끈한 3D 입체감**. 아래 블록은 이걸 하나하나 금지한다.

```
STYLE OVERRIDE — follow these rules over your default illustration style:
- Do NOT use your usual polished digital-painting look. No warm yellow or sepia color cast: keep whites neutral and use only the palette I give.
- Flat color fills with at most 2–3 tones per color. No airbrushed gradients, no soft shading, no glossy highlights, no rim light, no 3D volume, no depth of field.
- No bloom, no lens flare, no sparkles, no bokeh, no vignette, no light haze — unless I ask for a specific glow, and then keep it inside that one object.
- Faces stay simple: dot or line eyes, no large shiny eyes, no eye highlights, no blush.
- Fewer details, bigger shapes. Leave calm empty areas. Do not add extra objects, decorations or characters that I did not ask for.
- About 30 colors in total. Do NOT draw it as pixel art — I will pixelate the finished image myself.
- Follow my sketch's layout literally. Do not "improve", beautify or re-compose it.

INTEGRATION — everything is painted on the same wall:
- Paint the characters and objects with the SAME pigments, brush texture and wear as the background, as if the whole picture was painted on one plaster wall at the same time.
- The plaster texture, faded spots and small cracks continue across the characters and objects too, not only the background.
- No dark or black outlines around objects. Use thin outlines in a slightly darker shade of the object's own color, or umber (#5a4030), the same as the background lines.
- Characters and objects have the same saturation and the same contrast as the background — nothing is brighter, cleaner or sharper than its surroundings, except the glowing magic I ask for.
- Pure white is not allowed: the lightest color is lime white (#efe6d2).
- Let objects overlap and touch the background shapes (grass, waves, clouds) instead of floating alone in empty space. No drop shadows, no sticker-like cut-out edges.
```

> 💡 ChatGPT가 "픽셀화는 하지 않겠다"고 답하는 건 위 줄을 그대로 따른 것(정상)이다.
> 생성 단계에서부터 픽셀 느낌을 보고 싶다면 그 줄을 아래로 바꾼다 (배경·캐릭터의 픽셀 크기를 반드시 같게):
> `- Render the WHOLE image — background, characters and objects alike — as pixel art with ONE uniform pixel size, as if the entire mural were painted at 384x216 and scaled up 4x. The plaster texture and cracks are made of the same pixels. No object may have finer pixels than the background.`

> ⚠️ 처음 버전에는 "visible square pixels(픽셀아트)" 줄이 있었는데, 이것 때문에 **캐릭터와 소품만 선명한 픽셀 스티커처럼** 그려지고 배경은 회벽 그림으로 그려져서 따로 놀았다. v1은 **벽화로 그리고, 픽셀화는 후처리에서 한 번에** 한다.

### 요소가 배경에서 튈 때 (이미 만든 이미지 고치기)
이미지를 첨부하고:
```
Repaint this image so that everything looks painted on the same old plaster wall at the same time.
Keep the composition and every element exactly where it is. Only change how they are painted:
- Remove the dark outlines around the coffin, the cat, the bouquets, the birds and the trees; use thin umber or same-color outlines like the background.
- Lower the saturation and contrast of the characters and objects to match the background.
- Run the plaster texture, faded patches and small cracks across the characters and objects too.
- Replace pure white with lime white (#efe6d2).
- Make the objects overlap the grass and wave bands a little so they don't look like stickers.
Do not add anything new.
```

### 그래도 기본 그림체가 묻어날 때 (추가 요청 문장)
| 증상 | 이렇게 말하기 |
|---|---|
| 전체가 노랗고 따뜻함 | `Remove the yellow color cast. Neutral white balance. Use the exact hex colors I listed.` |
| 매끈하고 반짝임 | `Make everything matte and flat. Remove all gradients, glow and sparkles.` |
| 캐릭터 눈이 크고 반짝임 | `Simplify the eyes to small dots or short lines with no highlights.` |
| 너무 빽빽함 | `Remove half of the small details. Keep only the shapes from my sketch.` |
| 고급 일러스트처럼 됨 | `Make it rougher and flatter, like a painted wall, not a digital illustration.` |

### 효과 좋은 사용 팁
1. **첫 컷이 마음에 들면 그 이미지를 "스타일 기준"으로 계속 첨부**: `Match the style of the attached image exactly (colors, flatness, texture). Only the content changes.`
2. 스케치는 항상 첨부하고 `Use the attached sketch as the exact layout.`
3. 새 대화방에서 **이 문서의 1단계 스타일 메시지 → 컷 순서대로** 진행 (v2 대화방과 섞지 않기 — 그림체가 섞임)

---

## 5. 1단계: v1 대화방 스타일 고정 메시지

**첨부**: 벽화 레퍼런스 3장(이집트, 고구려, 폼페이) + `nabi_reference_clean.png`
(붉은 애니메이션 레퍼런스는 1-4~1-6 컷에서만 따로 첨부)

```
I'm making the opening story cutscenes for a 2D game. The theme is an ancient myth told as a wall painting. Don't draw yet — confirm the style rules back to me.

STYLE: about 60% ancient mural, 40% clean retro game illustration.
- From the attached murals, take ONLY: flat color areas, the mineral pigment palette, figures shown in simple side or front poses, decorative wavy bands for mountains, clouds and water, and a faint plaster wall texture. Do not copy their people, clothes, symbols or compositions.
- Keep it readable like a game: clear silhouettes, clean center areas, plaster cracks only lightly near the edges.
- Characters are animals that walk on two legs, drawn simply, with no humans.
- Glowing magic (cyan soul light, golden bell light) stays bright and clean, as the only glowing things in the image.

PALETTE: Lime White #efe6d2, Plaster #e3d3b0, Yellow Ochre #c99a45, Red Ochre #9b3b25, Terracotta #b8553a, Malachite #4f8a6b, Egyptian Blue #2f5f8a, Lapis Deep #1f3558, Umber #5a4030, Carbon Black #1d1a17, Soul Cyan #299e9d and #abd1c9, Bell Gold #e2c969.

THE HERO "Nabi" (attached): a small calico cat walking on two legs — cream white fur, an orange patch around one eye, small grey spots on her head, EXACTLY TWO EARS (one sticks out sideways, one points up), a dusty rose cape covering her body, a red collar with a golden bell.
NABI'S EXPRESSION (always): serene and mysterious, never cheerful. Eyes closed as thin, calm, almost straight lines — not happy upward arcs. A tiny, nearly neutral mouth with at most the faintest hint of a smile. No grin, no open mouth, no ":3" cat mouth, no blush. She looks calm and distant, as if she knows something others don't.

FORMAT: landscape 16:9, no text, no letters, no hieroglyphs.

[여기에 4. STYLE OVERRIDE 블록 붙여넣기]
```

## 6. 파일 이름과 대본 연결

| 컷 | 파일 (`Assets/Art/CutScene/`) | 크기 | 대본 |
|---|---|---|---|
| 1-1 | `V101_origin.png` | 16:9 | `@cut V101_origin zoom=1.06` |
| 1-2 | `V102_worlds.png` | **32:9 파노라마** (두 장 이어 붙임) | `@cut V102_worlds pan=12` |
| 1-3 | `V103_kingdom.png` | 16:9 | `@cut V103_kingdom` |
| 1-4 | `V104_darkness.png` | 16:9 | `@cut V104_darkness zoom=1.06` |
| 1-5 | `V105_invasion.png` | 16:9 | `@cut V105_invasion` |
| 1-6 | `V106_hero.png` | 16:9 | `@cut V106_hero` |
| 1-7 | `V107_funeral.png` | 16:9 | `@cut V107_funeral` |

---

## 7. 후처리로 하나로 묶기 (AI 결과 → 게임용)

프롬프트로 다 못 맞춘 차이는 **이미지 전체에 같은 처리를 한 번에** 걸면 하나로 묶인다. (요소마다가 아니라 "한 장 전체"에 거는 것이 핵심)

| 순서 | 처리 | 효과 |
|---|---|---|
| 1 | 채도 약 85%, 대비 약 90% | 튀는 색과 진한 외곽선이 가라앉음 |
| 2 | 회벽색(`#e3d3b0`)을 10% 정도 전체에 섞기 | 모든 요소가 같은 벽 색을 공유 |
| 3 | 회벽 질감(노이즈)을 곱하기(Multiply)로 전체에 얹기 | 캐릭터 위에도 벽 질감이 생김 |
| 4 | 384×216으로 줄이기 + 40색으로 줄이기 | 배경과 캐릭터의 **픽셀 크기와 색 수가 똑같아짐** |

Aseprite라면: 3까지는 레이어(질감 레이어를 Multiply, 불투명도 20~30%)로 하고, `Sprite > Sprite Size`(384×216) → `Sprite > Color Mode > Indexed` 순서.
