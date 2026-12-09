# 엔딩 컷씬 — 다시 맺는 약조 (E01~E05)

| 항목 | 내용 |
|---|---|
| 대본 | `Assets/Data/Dialogue/Ending.txt` (5컷) |
| 재생 씬 | `Assets/Scenes/Main/Ending.unity` → 끝나면 `Title` |
| 그림 스타일 | 인트로 벽화풍을 **약하게** (A 트랙 픽셀 + 어둠·신화 요소만 벽화 느낌) — 기준: `Docs/AI-Image-Guidelines.md` |
| 연결 | E03은 E01과 같은 방의 가로 파노라마 / E04는 `S12_02_empty_town`과 같은 구도 / E05는 인트로 `V107_funeral`과 짝 |

## 진행 현황

| 컷 | 파일 | 상태 | 메모 |
|---|---|---|---|
| E01 | `E01_altar.png` | ✅ 있음 | 좋음. 금이 간 제단, 시안 균열, 가운데 소용돌이 |
| E02 | `E02_darkness.png` | ⚠️ 있음 | **나비가 회색 고양이로 그려짐** (크림색 바탕+주황 얼룩이어야 함). 왼쪽 픽셀 / 오른쪽 벽화(어둠) 분할은 "현실과 신화가 맞닿음"으로 좋음 |
| E03 | `E03_shell.png` | ⬜ 만들 것 | **3:1 가로 파노라마** (648×216), E01을 장소 참고로 |
| E04 | `E04_kingdom_return.png` | ⬜ 만들 것 | S12_02를 편집해서 |
| E05 | `E05_paradise.png` | ⬜ 만들 것 | V107 구도를 영혼계 버전으로 |

### E02 나비 고치기 (나비 부분만 선택해서 편집)
**첨부**: `nabi_reference_clean.png`
```
Change only the cat on the left: make her exactly like the attached Nabi reference — cream white fur (not grey), an orange patch around her eye, small grey spots on top of her head only, EXACTLY TWO EARS (the near ear sticks out sideways, the far ear points up), dusty rose cape, red collar with a golden bell.
Her face: eyes closed as thin, calm, almost straight lines (not squeezed shut), a tiny nearly neutral mouth. Serene and mysterious.
Keep her size, position, pose and the pixel style. Keep everything else unchanged.
```

---

## E03 `E03_shell` — 껍데기를 내려놓고, 거대한 균열을 꿰매다 (가로 파노라마)

**대본**: "[나비] 이 몸은... 원래 내 것이 아니었지." / "나비는 몸을 내려놓았다. 남은 것은 작은 껍데기 하나." / "영혼이 된 나비가 찢어진 경계를 한 땀 한 땀 꿰매기 시작했다."
**대본 줄**: `@cut E03_shell pan=14` → 1초 멈춘 뒤 14초 동안 왼쪽에서 오른쪽으로 카메라가 흐른다

> 게임 제목 **SHELL(껍데기)** 이 드러나는 핵심 컷. 왼쪽의 작은 껍데기에서 출발해, 화면을 가득 채우는 거대한 균열로 카메라가 흘러가며 규모와 위험을 보여준다.

**형식**: **3:1 가로 월페이퍼** → 최종 **648×216** (V203·V102와 같은 방식)

**구도 (왼쪽 → 오른쪽, 카메라가 흐르는 순서)**
```
┌──────────────────────────────── 3 : 1 ────────────────────────────────┐
│ [제단 계단]        ╱╲    거대한 균열 (천장~바닥)   ╱╲       [부서진 벽] │
│  🐈 빈 껍데기      ⚡  ░░░ 검은 공허 + 시안 소용돌이 ░░░ ⚡   돌덩이들이 │
│  (색 바램,        ⚡  ░░    떠오른 돌 파편들      ░░  ⚡   균열로      │
│   방울만 희미)     ╲╱  👻영혼 나비 (아주 작게)     ╲╱      빨려 들어감 │
│ 왼쪽 균열은 ━━━ 금실로 꿰매짐 ━━━▶  가운데는 꿰매는 중  ▶ 오른쪽은 열림  │
└────────────────────────────────────────────────────────────────────────┘
 [시작 화면]: 껍데기 + 꿰매진 금실                [끝 화면]: 균열의 크기와 위험
```

| 구간 | 내용 |
|---|---|
| **왼쪽 25%** | E01의 제단 계단 끝. 맨 위 계단에 나비의 **빈 몸** — 웅크려 잠든 자세, 망토에 싸여 색이 바램, 금방울만 희미하게. 이쪽 벽의 작은 균열들은 **금빛 실로 깔끔하게 꿰매져** 있음 (이미 지나온 길) |
| **가운데 50%** | **거대한 균열** — E01의 둥근 소용돌이가 찢어져 커진 것. 천장부터 바닥까지 벽과 세계를 세로로 가른 들쭉날쭉한 틈. 안쪽은 **검은 공허**와 소용돌이치는 시안 에너지, 가장자리는 날카로운 돌 파편과 시안 섬광. 부서진 돌덩이들이 공중에 떠서 균열 쪽으로 빨려 들어감. 그 앞에 **영혼 나비가 아주 작게** 떠서 금빛 바늘로 균열 왼쪽 가장자리를 꿰매는 중 — 크기 대비로 위험과 용기를 보여줌 |
| **오른쪽 25%** | 아직 꿰매지지 않은 영역. 벽이 무너져 떨어져 나가고, 균열에서 뻗은 시안 금들이 벽 끝까지 퍼짐. 가장 어둡고 위험한 곳 (카메라가 멈추는 마지막 화면) |

- **진행 방향 = 카메라 방향**: 왼쪽(꿰매짐, 따뜻한 금빛) → 오른쪽(열림, 차가운 시안·검정). 카메라가 흐를수록 위험해짐
- **위험해 보이게**: 날카로운 가장자리, 빨려 들어가는 파편, 깊이를 알 수 없는 검은 공허, 균열에서 사방으로 번지는 금. 단, 빛나는 색은 **시안과 금빛 두 가지만** 유지 (빨강·보라 추가 금지)
- **웅장하게**: 균열이 화면 높이를 넘어 위아래가 잘릴 정도로 크고, 나비는 그 옆에서 손톱만 하게

**프롬프트** (첨부: `E01_altar.png` (장소·그림체) + `nabi_reference_clean.png`)
```
Cutscene E03_shell — a very wide panoramic wallpaper that the camera will pan across from left to right.
"Nabi laid down her body; only a small empty shell remained. As a soul, she began to stitch the torn boundary, stitch by stitch."
This image will be cropped into a 3:1 strip, so put ALL important content inside the middle horizontal band (from about 1/4 to 3/4 of the height). The top and bottom quarters will be cut off.
The place is the same ancient altar room as the first attached image (dark teal stone blocks, carved stairs, glowing cyan cracks) — keep its colors and pixel style. The second attachment shows Nabi's design.

FROM LEFT TO RIGHT:
1. LEFT 25% — THE SHELL: the end of the carved altar stairs. On the top step, Nabi's empty body lies curled up as if asleep, wrapped in her dusty rose cape. It looks hollow and faded — paler colors, as if the life has left it. Only her small golden bell still glows faintly. The small cracks in the wall around it are already closed with neat golden stitches (#e2c969), like sewn fabric.
2. CENTER 50% — THE GREAT RIFT: an enormous jagged tear splits the wall and the world from the ceiling to the floor, so tall that it goes beyond the top and bottom of the band. Inside it is a bottomless black void (#1d1a17) with swirling soul-cyan energy (#299e9d, #abd1c9). Its edges are sharp and broken, with cyan flashes. Broken stone blocks float in the air and are being pulled into it. It feels grand and dangerous.
   In front of the rift's left edge floats SOUL NABI, very small compared to the rift — the same silhouette in the SAME 3/4 side view facing right as the attached sprite, but made of translucent soul light (body #abd1c9, outline #299e9d), still wearing her rose cape and golden bell. EXACTLY TWO EARS: the near ear sticks out sideways, the far ear points up. Eyes closed as thin, calm, almost straight lines; a tiny, nearly neutral mouth — serene and mysterious, not smiling. A thin golden thread unwinds from her bell to a small needle of light in her paws, and she is sewing the rift's left edge closed with golden stitches.
3. RIGHT 25% — STILL OPEN: the wall is crumbling and falling apart; glowing cyan cracks spread from the rift to the far right edge. This is the darkest and most dangerous part.

The scene moves from warm and mended on the left (golden stitches) to cold, open and dangerous on the right (cyan and black).
The ONLY glowing colors are soul cyan and the golden thread/bell. No red, no purple.
Mood: awe, danger, quiet courage, sacrifice. Landscape. No text.

[STYLE OVERRIDE 블록 — Docs/AI-Image-Guidelines.md 4-3]
```

**잘 안 나올 때**
- 균열이 작거나 둥근 소용돌이로 나옴 → `Make the rift much bigger: a jagged vertical tear from the ceiling to the floor, wider than a third of the image, with a black void inside. It must look dangerous, not like a portal.`
- 나비가 너무 큼 → `Make Soul Nabi tiny next to the rift, about one tenth of the rift's height.`
- 빈 몸과 영혼 나비가 구분이 안 됨 → `The body on the stairs is solid and faded; the floating Nabi is translucent glowing soul light.`
- 내용이 위아래로 퍼짐 → `Keep the shell, Nabi and the rift's center inside the middle horizontal band; the top and bottom quarters are only wall and floor.`

**후처리**: 결과 1536×1024에서 가운데 **1536×512 띠**를 잘라 → **Height 216**으로 줄이기 (648×216) → 색 정리 (`Aseprite-guide.md` 2-B·6단계)

**확인**: ☐ 왼쪽 껍데기·금실 → 오른쪽 열린 균열 순서 ☐ 균열이 화면 높이를 넘을 만큼 큼 ☐ 영혼 나비는 아주 작고 반투명 ☐ 빛나는 색은 시안·금빛뿐 ☐ 귀 2개·무표정

---

## E04 `E04_kingdom_return` — 돌아온 생명들, 기억되지 않은 고양이

**대본**: "빛이 하나둘 돌아오고, 텅 비었던 왕국에 다시 소리가 차올랐다." / "아무도 기억하지 못했다. 한 마리 고양이가 다녀갔다는 것을."

**구도 (S12_02_empty_town과 같은 거리)**
- **나비는 빼고**, 그 자리에 다시 **살아 있는 주민들**: 두 발로 걷는 다양한 동물(쥐, 토끼, 고양이, 사자, 곰 등)이 거리를 걷고, 빵 가게 앞에서 빵을 고르고, 분수에 물이 흐르고, 아이들이 뛰어놂
- 하늘에서 **작은 시안 빛 알갱이들**이 마지막으로 내려와 주민들과 집 안으로 스며드는 중 (돌아오는 생명의 빛)
- 쓰러져 있던 바구니는 세워져 있고, 열려 있던 문 앞에 주인이 서 있음
- **아무도 모르는 흔적 (선택 ⭐)**: 화면 앞쪽 돌바닥에 **금빛 실로 꿰맨 작은 이음매** 하나 — S12_03에서 갈라졌던 땅이 꿰매진 자리. 주민 누구도 쳐다보지 않음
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
5. A SECRET TRACE: on the cobblestones in the foreground, a small seam neatly sewn with golden thread (#e2c969), where the ground had once been torn. Nobody looks at it.
6. LIGHT: a slightly brighter, warmer afternoon than the original, with warm light in the windows.

Mood: life returning, warmth, a little bittersweet. Landscape 16:9, same framing as the attached image. No text.

[STYLE OVERRIDE 블록]
```
**확인**: ☐ 거리·건물 위치가 S12_02와 같음 ☐ 나비 없음 ☐ 주민은 동물만 ☐ 금실 이음매가 작고 눈에 띄지 않게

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
1. 후처리 (`Docs/IntroArt/Aseprite-guide.md`, A 트랙 순서): **384×216**으로 줄이기 (E03만 **648×216**) → 40~48색. E01·E02도 아직 원본 크기(1672×941)라 같이 처리 권장
2. `Assets/Art/CutScene/`에 대본과 같은 이름으로 저장
3. Ending 씬 `Main Intro` 오브젝트의 **Cut Images 목록**에 E03~E05 추가 (E01·E02는 등록됨)
4. (선택) 대본 연출 옵션
   - E04는 S12_02와 짝이므로 그대로 / E05는 마지막이라 `@cut E05_paradise` 그대로
   - 마지막 문장 뒤 여운을 원하면 대본 끝에 `@cut none` 한 줄 추가 → 검은 화면 후 타이틀
