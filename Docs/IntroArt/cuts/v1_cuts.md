# 인트로 v1 — 컷별 구체화와 ChatGPT 프롬프트

공통 기준: `../v1-mural-style.md`
- 모든 프롬프트 끝에 **STYLE OVERRIDE 블록**을 붙인다 (아래에서는 `[STYLE OVERRIDE]`로 표시)
- 모든 컷에 **해당 스케치를 첨부**한다. 스케치의 한글 메모는 그리지 말라고 프롬프트에 들어 있음
- 순서대로 만들고, 첫 컷이 마음에 들면 그 이미지를 이후 컷마다 "스타일 기준"으로 같이 첨부

## 등장 존재 고정 설정 (모든 컷 공통)

| 존재 | 고정 디자인 |
|---|---|
| **빛** | 석회백 `#efe6d2` 단색 실루엣, **검은 동그란 눈 2개**, 얼굴을 가로지르는 S자 곡선(음양 무늬), 구불구불 물결치는 긴 머리카락, 아래로 갈수록 퍼지는 긴 옷자락, 가는 다리 |
| **어둠** | 먹색 `#1d1a17` 단색 실루엣, **흰 동그란 눈 2개**, 얼굴의 곡선 무늬(빛과 반대 방향), **곧게 떨어지는 긴 생머리**, 바닥까지 끌리는 망토 |
| **영혼** | 형체 없는 반투명한 연기 덩어리, 시안 점 눈 2개, 꼬리처럼 흐르는 몸 |
| **마물** | 덜 빚어진 진흙 같은 들쭉날쭉한 실루엣, 몸속에 **시안 소용돌이(영혼)**, 한쪽만 빛나는 시안 눈, 시안 침 |
| **마왕** | 거대한 먹색 실루엣, 왕관 + 두 뿔, 날카로운 흰 눈, 박쥐 같은 날개, 붉은 기운 |
| **나비** | v1에서는 "작은 떠돌이 고양이". 디자인은 기존과 동일 (귀 2개, 실눈, 장밋빛 망토, 금방울) |
| **동물 주민** | 두 발로 걷는 다양한 동물 (쥐, 토끼, 고양이, 사자, 곰 등), 단순한 옷, 측면 자세 |

---

## 1-1 `V101_origin` — 태초의 빛과 어둠

**대본**: "태초에 이 땅에 빛과 어둠이 있었다." / "빛은 생명의 세계를, 어둠은 영혼의 세계를 만들었다."

**구도**
- 화면 왼쪽 40%: **빛**이 서 있고, 그 뒤로 **검은 소용돌이**가 감싼다
- 화면 오른쪽 40%: **어둠**이 서 있고, 그 뒤로 **흰 소용돌이**가 감싼다
- 두 소용돌이가 화면 가운데에서 맞물려 **거대한 음양 문양**처럼 보인다 (흰 안에 검정, 검정 안에 흰)
- 두 존재는 서로를 향해 몸을 살짝 틀고, 크기는 화면 높이의 약 70% (신이므로 크게)

**벽화 적용**: 소용돌이는 고구려 벽화의 **구름 물결 띠**처럼 여러 겹의 굵은 붓선, 바탕은 은은한 회벽 질감
**연출**: 대본 `zoom=1.06` → 천천히 다가가며 신화가 시작되는 느낌

**프롬프트** (첨부: 스케치 1-1)
```
Cutscene V101_origin — "In the beginning there were Light and Darkness."
Use the attached sketch as the exact layout. Its handwritten Korean notes are not part of the image — draw no text.

LEFT (about 40% of the width): LIGHT, a tall primordial being drawn as a flat lime-white (#efe6d2) silhouette. Two round black dot eyes. A single S-shaped curved line runs across its face like a yin-yang pattern. Long, wavy, flowing hair. A long robe that spreads out toward the bottom, and two thin legs below it. Behind LIGHT, a huge swirling vortex of BLACK (#1d1a17) brush-stroke bands curls around it.

RIGHT (about 40% of the width): DARKNESS, an equally tall being drawn as a flat carbon-black (#1d1a17) silhouette. Two round white dot eyes. A curved line across its face, mirroring LIGHT's. Long, perfectly straight hair falling to the ground and a cloak that drags on the floor. Behind DARKNESS, a huge swirling vortex of WHITE (#efe6d2) brush-stroke bands curls around it.

CENTER: the two vortices meet and interlock, so the whole picture reads like a giant yin-yang symbol — black swirls around the white being, white swirls around the black being.
The beings are about 70% of the image height and turn slightly toward each other. Calm, solemn, mythic.

Mural look: the swirls are drawn like the layered cloud bands of an ancient tomb mural — thick, slightly uneven brush strokes. A faint plaster wall texture over the whole image, light cracks only at the edges. Only black, white and a little Plaster (#e3d3b0) and Umber (#5a4030) — no other colors.
Landscape 16:9. No text.

[STYLE OVERRIDE]
```
**확인**: ☐ 음양처럼 읽히는가 ☐ 빛=흰몸·검은눈 / 어둠=검은몸·흰눈 ☐ 머리카락(빛=물결, 어둠=생머리) ☐ 색이 흑백+회벽뿐인가

---

## 1-2 `V102_worlds` — 생명의 세계와 영혼의 세계 (파노라마)

**대본**: "생명의 세계에는 갖가지 육신을 지닌 지성체가," / "영혼의 세계에는 형체 없는 마음들이 모여 사는 낙원이 만들어졌다."
→ 첫 페이지에 왼쪽(생명), 둘째 페이지에 오른쪽(영혼)이 보이도록 **왼쪽→오른쪽 카메라 이동** (`pan=12`)

**전체 구성 (32:9 = 16:9 두 장을 가로로 이어 붙임)**
```
┌──────────── (1) 생명의 세계 ────────────┬──────────── (2) 영혼의 세계 ────────────┐
│ 빛의 물결 머리카락(곡선)이 왼쪽 위에서    ║  어둠의 곧은 머리카락(직선)이 오른쪽 아래 │
│ 흘러내림, 빛의 손이 아래로 뻗음           ║  에서 올라옴, 어둠의 손이 위로 뻗음        │
│    🐭 🐰 🐱 🦁 🐻 …  (측면 행렬)          ║   👻 👻 🌀 👻  (소용돌이 도는 영혼들)     │
│ ───── 땅 ─────────────────────────────── ║ ～～ 푸른 물결, 바다 같은 바닥 ～～       │
│ 밝은 석회백·황토 바탕                     ║  어두운 청금·먹 바탕                      │
└───────────────────────────────────────────┴───────────────────────────────────────────┘
                                       ↑ 세로 장식 띠 (벽화 구획선 = 이음매 숨김)
```
- **연결 아이디어**: 벽화는 원래 여러 칸으로 나뉘어 있으니, 두 장 사이에 **세로 장식 띠(벽화 구획선)** 를 넣어 이음매를 자연스럽게 감춘다
- **빛의 손(왼쪽 위→아래)과 어둠의 손(오른쪽 아래→위)이 대각선으로 마주 보는 대칭 구도**
- 땅/바닥 높이를 두 장 모두 **화면 아래 25% 지점**에 맞춘다

**만드는 법 — A안 (먼저 시도)**: 한 장에 두 세계를 모두 그리게 한 뒤 **가로 띠로 잘라** 파노라마로 사용 (V203처럼)
**만드는 법 — B안**: (1)과 (2)를 각각 16:9로 만들고 이미지 편집기에서 **가로로 이어 붙이기** (두 장 모두 맞닿는 쪽 끝에 장식 띠가 있으므로 이음매가 띠 안에 숨는다)

### A안 프롬프트 (첨부: 스케치 1-2(1), 1-2(2), 1-1 결과)
```
Cutscene V102_worlds — a very wide panoramic mural that the camera will pan across from left to right.
This image will be cropped into a 32:9 strip, so put ALL important content inside the middle horizontal band (from about 1/4 to 3/4 of the height). The top and bottom quarters will be cut off.
The two attached sketches are the LEFT half and the RIGHT half, in that order. Their Korean notes are not part of the image — draw no text.
LIGHT and DARKNESS must look exactly like in the attached first cutscene.

A vertical decorative border band (a mural panel divider with a simple repeating pattern) runs down the exact center, splitting the image into two mural panels.

LEFT PANEL — THE WORLD OF LIFE (bright):
- Background: warm lime-white (#efe6d2) and yellow ochre (#c99a45) plaster.
- From the top-left corner, LIGHT's long wavy hair flows diagonally down in big soft curves, and LIGHT's huge white hand reaches down gently from above, fingers relaxed, as if it has just created life.
- Below the hand, a procession of animal silhouettes walking on two legs toward the right, shown in side view like the people in an ancient Egyptian wall painting: a small mouse, a rabbit with long ears, a cat, a lion with a mane, a bear, and more fading out to the right. Each is a flat terracotta (#b8553a) or umber (#5a4030) silhouette with one simple dot eye. They grow in size from small to large.
- A single straight ground line at about 75% of the height.

RIGHT PANEL — THE WORLD OF SOULS (dark):
- Background: lapis deep (#1f3558) and carbon black (#1d1a17).
- From the bottom-right corner, DARKNESS's long straight hair rises diagonally in sharp parallel lines, and DARKNESS's huge black hand reaches up, open, as if holding the souls.
- In the center of the panel, a large spiral whirlpool. Around it float shapeless, ghost-like souls — smoky blobs with flowing tails and two small soul-cyan (#299e9d) dot eyes — circling the whirlpool peacefully.
- The bottom is a sea of stylized blue waves (#2f5f8a with #abd1c9 crests), drawn as layered wave bands like an ancient tomb mural. The ground line of the left panel continues as the sea surface at the same height.

LIGHT's hand (top-left reaching down) and DARKNESS's hand (bottom-right reaching up) mirror each other diagonally across the whole image.
Mood: creation, balance, wonder. Landscape. No text.

[STYLE OVERRIDE]
```
**후처리 (A안)**: 결과 1536×1024에서 가운데 **1536×432 띠**를 잘라 저장 (약 32:9)

### B안 프롬프트 (A안의 해상도가 부족할 때)
- (1) 생성: A안에서 **LEFT PANEL 부분만** + 첫 줄을 `Cutscene V102_worlds part 1 of 2 — the LEFT panel only. On the RIGHT edge, draw a full-height vertical decorative border band.` 로 바꿔서 요청
- (2) 생성: (1) 결과를 첨부하고 **RIGHT PANEL 부분만** + `Cutscene V102_worlds part 2 of 2 — the RIGHT panel only. It continues the attached part 1 to the right. On the LEFT edge, draw the same full-height vertical border band. Keep the same ground/sea line height and the same style.`
- 이어 붙이기: 두 장을 같은 높이로 맞추고 가로로 붙여 `V102_worlds.png`로 저장

**확인**: ☐ 왼쪽 밝음 / 오른쪽 어두움 ☐ 손 두 개가 대각선 대칭 ☐ 동물은 측면 행렬 ☐ 영혼에 시안 눈 ☐ 이음매가 장식 띠 안에 있음

---

## 1-3 `V103_kingdom` — 번영한 왕국

**대본**: "생명들은 번영하여 나라를 세웠고, 이 왕국엔 평화만이 가득할 줄 알았다..."

**구도**
- 왼쪽 40%: **깃발이 꽂힌 성**(아치형 성문, 성벽 위 작은 탑들). 깃발은 바람에 펄럭이는 천에 단순한 해 문양
- 성 아래 오른쪽: 작은 집, 그 옆으로 **화면 아래로 흘러내리는 강**
- 오른쪽 50%: **비옥한 들판** — 가로 줄무늬처럼 층층이 쌓인 밭, 그 안에서 **농사짓는 동물들**
- 전경(아래): 성 앞을 오가는 **다양한 동물 주민들** (측면 자세)
- ⚠️ 이 컷은 **1-5에서 그대로 다시 쓰인다** (같은 구도에 전쟁 장면) → 건물 위치를 확실히 정해 두기

**벽화 적용**: 폼페이 프레스코의 **부드러운 파스텔 일상**, 밭과 언덕은 고구려 벽화의 물결 띠

**프롬프트** (첨부: 스케치 1-3, 스타일 기준 이미지)
```
Cutscene V103_kingdom — "The living prospered and built a kingdom; peace seemed to fill it forever."
Use the attached sketch as the exact layout. Its Korean notes are not part of the image — draw no text.

- LEFT (about 40%): a castle with a round-arched gate, crenellated walls and small towers. A tall flagpole rises from the top with a large cloth flag waving in the wind, decorated with a simple sun emblem (no letters).
- Below the castle, slightly right: a small house with a sloped roof. Next to it, a river flows from the middle of the image down to the bottom edge.
- RIGHT (about 50%): fertile farmland drawn as stacked horizontal strips of fields in malachite green (#4f8a6b) and yellow ochre (#c99a45), like the wavy layered bands of an ancient tomb mural. Animals walking on two legs work in the fields, hoeing and carrying baskets.
- FOREGROUND (bottom): various animal citizens on two legs — mice, rabbits, cats, lions, bears — walking, chatting and carrying goods in front of the castle, shown in simple side view.
- Sky: pale plaster (#e3d3b0) with a few stylized cloud bands.

Mood: prosperity, calm daily life, a little too perfect. Soft pastel colors like an ancient fresco of daily life, faint plaster texture.
Keep the castle, house and river positions clear and simple — this exact layout will be reused for a later scene.
Landscape 16:9. No text.

[STYLE OVERRIDE]
```
**확인**: ☐ 깃발에 글자 없음 ☐ 동물만 있고 사람 없음 ☐ 밭이 층층 띠 모양 ☐ 성·집·강 위치가 스케치와 같음

---

## 1-4 `V104_darkness` — 어둠이 빚어낸 마물

**대본**: "번영하는 빛의 세계와 고요한 어둠의 세계." / "이 모습에 … 질투한 어둠도, 생명을 만들어 보려 했다." / "그렇게 불완전한 생명체인 마물이 태어났다." / "마물들은 태생이 불완전하기에, 온전한 생명을 갈구했다."

**구도**
- 화면 가장자리에서 가운데로 모이는 **방사형 직선들** → 화면 안의 또 다른 액자(벽화 속 벽화)처럼 시선을 가운데로 모음
- 위 왼쪽과 아래 오른쪽에서 **어둠의 손 두 개**가 들어와 무언가를 빚는 중 (점토를 주무르듯)
- 가운데: 막 빚어진 **마물** — 늑대·쥐를 섞은 듯한 짐승, 윤곽이 들쭉날쭉 덜 완성됨, 몸속에 **시안 소용돌이(영혼)** 가 비침, 한쪽 눈만 시안으로 빛남, 입에서 시안 침이 떨어짐
- 분위기: 섬뜩하지만 불쌍함 (온전한 생명을 갈구하는 존재)

**벽화 + 붉은 애니메이션 적용**: 배경은 어두운 **먹·청금 2색**, 마물과 손은 붓 터치 가장자리의 실루엣, 시안만 발광
**연출**: `zoom=1.06` 천천히 다가감 (4페이지로 긴 컷)

**프롬프트** (첨부: 스케치 1-4, 붉은 애니메이션 레퍼런스, 스타일 기준 이미지)
```
Cutscene V104_darkness — "Jealous of the world of life, Darkness tried to create life too. So the imperfect monsters were born."
Use the attached sketch as the exact layout. Its Korean notes are not part of the image — draw no text.
From the attached red animation frame, take ONLY the high-contrast two-color silhouette style and the rough brush-edged shapes. Do not copy its characters or composition.

- FRAME: straight lines radiate from the image edges toward the center, forming a rough inner frame, like a sacred panel within a wall painting.
- Two huge hands of DARKNESS (flat carbon black #1d1a17 with a thin umber outline) enter from the top-left and the bottom-right, shaping something between them like a sculptor kneading clay.
- CENTER: the newly made MONSTER, a beast that looks like a mix of a wolf and a rat, crouching. Its outline is jagged and unfinished, with broken spikes, as if the clay was not shaped properly. Inside its dark body, a soul-cyan (#299e9d) spiral glows like a trapped soul. Only one eye is open, glowing cyan. Cyan drool drips from its jaw.
- BACKGROUND: lapis deep (#1f3558) and carbon black only, with a faint plaster texture.

Mood: eerie, sad and hungry — a creature that longs to be truly alive. The ONLY glowing color is the cyan inside the monster.
Landscape 16:9. No text.

[STYLE OVERRIDE]
```
**확인**: ☐ 손 2개가 빚는 동작 ☐ 마물 윤곽이 덜 완성된 느낌 ☐ 몸속 시안 소용돌이 ☐ 시안 외에 빛나는 것 없음

---

## 1-5 `V105_invasion` — 마왕의 침공

**대본**: "마물들의 왕인 마왕은 왕국을 침공했고, 마왕과 왕국의 전쟁은 오래 이어졌다." / "그 기나긴 전쟁을 끝낸 존재는 아무도 예상하지 못한 존재였으니..."

**구도 — 1-3과 같은 장소, 같은 구도**
- 왼쪽: 같은 성과 깃발 (깃발은 찢기고 그을림). 성벽 위에서 **왕관 쓴 왕(동물)** 이 칼을 들고 앞을 가리키며 전쟁을 지휘
- 아래: 같은 강 → **"다들 대피"**: 주민들이 짐을 들고 성 쪽으로 피난. 밭과 농사 장면은 사라짐 (스케치에서 지운 부분)
- 오른쪽 위: **암흑의 오라**가 하늘을 덮으며 흘러들어옴, 그 뒤에 거대한 **마왕**(왕관 + 두 뿔, 날카로운 흰 눈)
- 오른쪽 중간: **불완전한 형태의 마물들** — 시안 눈을 가진 일그러진 고양이형, 덩어리형, 새부리형 실루엣들이 왕국으로 몰려옴
- 오른쪽 아래: **망가지는 땅** — 비옥했던 밭이 갈라지고, 틈 사이로 시안 빛이 새어 나옴

**벽화 + 붉은 애니메이션 적용**: 하늘은 **적토 `#9b3b25`·먹 2색**의 극적인 대비, 1-3의 파스텔 톤이 붉게 물든 버전
**만드는 법**: **1-3 결과를 편집해서** 만들면 장소가 그대로 이어진다

**프롬프트** (첨부: V103_kingdom 결과 + 스케치 1-5 + 붉은 애니메이션 레퍼런스)
```
Edit the first attached image (V103_kingdom) to create cutscene V105_invasion — "The Demon King, ruler of the monsters, invaded the kingdom, and the war lasted for a long time."
Keep the castle, the house and the river in the same positions and the same style. The second attachment is my sketch of the changes; its Korean notes are not part of the image — draw no text. From the third attachment, take ONLY the dramatic red-and-black two-color contrast. Do not copy its characters.

CHANGES:
1. SKY: the calm sky turns into dramatic red ochre (#9b3b25) and carbon black (#1d1a17). From the top-right, a huge wave of dark aura pours in like black smoke shaped as long flowing banners.
2. DEMON KING: in the top-right corner, behind the aura, a gigantic carbon-black silhouette with a jagged crown and two horns, sharp white eyes, and a bat-like wing spreading across the top edge.
3. MONSTERS: across the right half, imperfect, misshapen monsters march toward the kingdom — a twisted cat-like beast, lumpy blob creatures and one with a long bird-like beak. All are dark silhouettes with glowing soul-cyan (#299e9d) eyes.
4. DYING LAND: the fertile fields on the right are gone. The ground is cracked and barren, with soul-cyan light leaking from the cracks in the bottom-right.
5. THE KING: on the castle wall, a crowned animal king raises a sword and points toward the monsters, commanding his army.
6. EVACUATION: the farmers are gone. Animal citizens carry bundles and flee along the river toward the castle gate.
7. The castle flag is torn and scorched at its edges.

Mood: war, dread, drama. Keep the mural flatness: flat silhouettes, rough brush edges, faint plaster texture. The only glowing color is the cyan of the monsters.
Landscape 16:9, same framing as the first image. No text.

[STYLE OVERRIDE]
```
**확인**: ☐ 성·강 위치가 1-3과 같음 ☐ 마왕은 왕관+뿔 ☐ 마물 시안 눈 ☐ 땅의 시안 균열 ☐ 밭과 농사 장면이 사라짐

---

## 1-6 `V106_hero` — 작은 떠돌이 고양이

**대본**: "작은 떠돌이 고양이 한 마리가 마왕을 물리친 것이다." / "그녀는 생명임에도 영혼의 마음을 가지고 있기에, 마물들을 쉽게 무찌를 수 있었다." / "그렇게 마왕을 물리치며 어둠에게 약조했다." / "모든 생명들이 스러지면, 영혼이 되어 영혼계의 낙원에서 안식을 취하겠노라고."

**구도**
- 왼쪽 아래: **절벽** 끝에 선 **나비** (스프라이트와 같은 3/4 옆모습, 오른쪽을 봄, 눈 감고 고요하고 신비로운 표정 — 웃지 않음)
- 가운데: 나비의 **금방울**에서 퍼지는 **따스한 빛** — 동심원 + 방사형 빛줄기
- 오른쪽: 화면을 가로지르는 **마왕의 거대한 손**(발톱)이 나비를 향해 뻗지만, 빛 앞에서 멈춤. 오른쪽 위 가장자리에 마왕의 날개
- 위쪽: 빛을 받은 **마물들이 시안 불꽃처럼 녹아내리며 물러남** (위로 흩어지는 시안 연기)
- 대비: **작은 나비 vs 거대한 손**, 따뜻한 금빛 vs 차가운 시안·먹

**벽화 + 붉은 애니메이션 적용**: 금방울에서 퍼지는 **방사형 햇살**(붉은 애니메이션의 햇살 배경을 금빛으로), 마물·마왕은 먹색 실루엣

**프롬프트** (첨부: 스케치 1-6, `nabi_reference_clean.png`, 붉은 애니메이션 레퍼런스, V105 결과)
```
Cutscene V106_hero — "A small stray cat defeated the Demon King."
Use the first attached sketch as the exact layout. Its Korean notes are not part of the image — draw no text.
From the red animation frame, take ONLY the radiating sunburst background and the two-color silhouette contrast — but make the sunburst golden. The Demon King and the monsters must match the attached V105 image.

- BOTTOM-LEFT: the edge of a rocky cliff. NABI stands on it, small, in the SAME 3/4 side view facing right as the attached sprite. EXACTLY TWO EARS: the near ear sticks out sideways, the far ear points up. Eyes closed as thin, calm, almost straight lines (not happy upward arcs); a tiny, nearly neutral mouth with at most the faintest hint of a smile. Serene and mysterious, never cheerful. Dusty rose cape, red collar.
- CENTER: her golden bell shines with a warm light (#e2c969 and #efe6d2) — concentric rings of light around the bell and long golden rays radiating outward across the whole image like a sunburst.
- RIGHT: the Demon King's gigantic clawed hand (carbon black #1d1a17) reaches across the image toward Nabi but stops right in front of the light, its fingers curling back. Part of the Demon King's bat-like wing fills the top-right edge.
- TOP: the monsters are melting in the golden light — their dark bodies dissolve into soul-cyan (#299e9d) flames and smoke that drift upward and away, retreating.

Contrast: a tiny calm cat versus a giant dark hand; warm gold versus cold cyan and black.
Mood: quiet power, awe, the turning point of the myth. Mural flatness: flat silhouettes, rough brush edges, faint plaster texture.
Landscape 16:9. No text.

[STYLE OVERRIDE]
```
**확인**: ☐ 나비 귀 2개·3/4 옆모습 ☐ 방울 빛이 가장 밝음 ☐ 손이 빛 앞에서 멈춤 ☐ 마물이 시안 불꽃으로 녹음

---

## 1-7 `V107_funeral` — 안식 (조문객 없는 장례식)

**대본**: "그렇게 고양이 용사가 만든 세상의 규칙에 따라, 모든 생명들은 삶이 끝나면 영혼이 되어 낙원으로 향했다." / "현실계와 영혼계는 유기적으로 연결되었고, 그녀 또한 … 안식을 취하고 있었다." / "세상은 그렇게 균형을 지켜 영원토록 평화로울 줄 알았으나..."

**구도**: v2의 `V204_funeral`과 **같은 구도**에서
- **빼는 것**: 아래쪽 조문객 고양이들, 두 왕 (주변 인물 전부)
- **남기는 것**: 가운데 세로 관, 흰 꽃 속에 누운 나비(앞발에 흰 꽃 한 송이), 나무 십자가, 양옆 추모꽃, 위쪽 나뭇가지와 흰 새, 햇살
- **바꾸는 것**: 화풍을 v1 벽화 스타일로 (평평한 색면, 회벽 질감, 장식 띠)
- 조문객이 빠진 아래쪽은 **흰 꽃밭과 풀**로 채움 → 더 고요하고 신화적인 "안식"
- (선택) 관 양옆에 **빛(왼쪽 위)과 어둠(오른쪽 위)의 손**이 아주 흐리게 관을 감싸듯 → 1-1·1-2와 이어지는 마무리

**프롬프트 — V204 결과가 있을 때** (첨부: V204_funeral 결과 + 스타일 기준 이미지)
```
Edit the first attached image (a funeral scene) to create cutscene V107_funeral.
Keep the same composition: the vertical open coffin in the center filled with white flowers, Nabi lying in it with a white flower in her folded paws, the wooden cross at the head of the coffin, the memorial flowers on both sides, the tree branches and white birds at the top corners.

CHANGES:
1. REMOVE ALL OTHER CHARACTERS: no mourners, no kings, no other cats at all. Only Nabi remains.
2. Fill the empty bottom area with a calm meadow of white flowers and grass.
3. Repaint the whole image in the style of the second attached image: an ancient wall painting — flat color areas, mineral pigment palette, faint plaster texture, decorative wavy bands for the clouds.
4. OPTIONAL: very faintly, the huge hand of LIGHT (white) from the top-left and the hand of DARKNESS (black) from the top-right curve around the coffin, as if gently holding it.

Mood: eternal rest, balance, quiet. Bright but solemn. Nabi: EXACTLY TWO EARS. Eyes closed as thin, calm, almost straight lines (not happy upward arcs); a tiny, nearly neutral mouth with at most the faintest hint of a smile. Serene and mysterious, never cheerful — at peace, as if only sleeping. No ":3" mouth, no happy arcs for eyes.
Landscape 16:9. No text.

[STYLE OVERRIDE]
```
**프롬프트 — V204가 아직 없을 때**: `v2_04_funeral.md`의 ChatGPT 프롬프트에서 FOREGROUND(조문객·두 왕) 문단을 지우고, 위 CHANGES 2~4를 붙여서 요청
**확인**: ☐ 나비 외 인물 없음 ☐ 관이 세로·가운데 ☐ 벽화 질감 ☐ 귀 2개
