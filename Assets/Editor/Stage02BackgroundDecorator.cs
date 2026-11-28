using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
using Random = System.Random;

// Stage02 배경 꾸미기 (통합 도구) — 메뉴: Tools > Stage02 > 배경 꾸미기
//
// 창에서 값을 정하고 [적용 / 갱신]을 누르면 열린 씬의 배경을 한 번에 만들거나 다시 만듦.
//   1. 바탕: BGTilemap이 있으면 백업(프리팹 + 비활성 BGTilemap_Backup) 후 Tiled 스프라이트로 교체.
//            이미 교체돼 있으면 바탕 이미지·색만 갱신
//            (이음새 없는 벽돌 이미지를 SpriteRenderer Tiled 모드로 반복. 타일로 자르면 156.75px이라 줄이 생김)
//   2. 오버레이: 반복 없는 밝기 변화(그레이톤만) + 얼룩 + 가장자리 비네트 (BGOverlay_Grime)
//   3. 장식: 장식 레이어 이미지(투명 배경에 문양·이끼만 그린 1장)를 조각별로 자동 분리해서
//            "화면 하나에 몇 개 보이게" 기준으로 고르게 흩뿌림 (BGDecorations)
//            - 화면 크기를 칸으로 나눠 칸마다 하나씩 무작위 위치에 놓으므로 어느 화면에서든 장식이 보임
//            - 장식 레이어가 이음새를 넘어가는 조각도 이어 붙여서 하나로 분리함
//            - 분리된 조각은 Assets/Art/Background/Generated/Decor에 PNG로 저장 (레이어 이미지가 바뀔 때만 다시 만듦)
//   4. 시트 정리 (창 아래쪽, 씬과 무관): 지형·구조물 스프라이트 시트의 배경 제거 찌꺼기·흩어진 점·흰 테두리를 지우고
//            조각별로 다시 슬라이스한 정리본을 Generated/Sheets/<이름>_Clean.png로 만듦 (원본은 그대로)
//   5. 타일 교체 (창 맨 아래): 기존 Cainos 타일셋과 같은 배치로 다시 그린 그림으로 새 타일을 만들고
//            열린 씬의 모든 Tilemap에서 기존 타일 → 새 타일로 한 번에 교체 (칠한 배치·충돌 모양은 그대로, 원본 타일은 안 건드림)
// 정렬 순서: 배경(기존 -3) < 장식(+1) < 오버레이(+2)
// 다시 적용하면 장식은 지우고 새로 배치함. 손으로 옮긴 장식은 사라지니 마음에 들면 더 누르지 말 것.
// 설정은 이 컴퓨터의 EditorPrefs에 저장됨 (다른 작업자와 공유되지 않음, 결과물은 씬에 저장됨)
public class Stage02BackgroundDecorator : EditorWindow
{
    const string TilemapName = "BGTilemap";
    const string BackupName = "BGTilemap_Backup";
    const string BgName = "BGSprite_DungeonWallEdited";
    const string OverlayName = "BGOverlay_Grime";
    const string DecorRootName = "BGDecorations";

    const string BackgroundFolder = "Assets/Art/Background";
    const string BackupFolder = BackgroundFolder + "/Backup";
    const string BackupPrefabPath = BackupFolder + "/BGTilemap_Backup.prefab";
    const string GeneratedFolder = BackgroundFolder + "/Generated";
    const string OverlayTexturePath = GeneratedFolder + "/Stage02_BGOverlay.png";
    const string PieceFolder = GeneratedFolder + "/Decor";

    const string PrefsKey = "Stage02BackgroundDecorator.Settings";
    const string PieceCacheKey = "Stage02BackgroundDecorator.PieceCache";

    // 오버레이 색: 무채색(그레이톤)만 사용. 색감 넣지 말 것 (세기는 창의 불투명도로 조절)
    static readonly Color GrimeColor = new Color(0.03f, 0.03f, 0.03f, 1f);  // 얼룩·비네트 (거의 검정)
    static readonly Color LightGray = new Color(0.75f, 0.75f, 0.75f, 1f);  // 밝은 곳: 밝은 회색
    static readonly Color DarkGray = new Color(0.12f, 0.12f, 0.12f, 1f);   // 어두운 곳: 어두운 회색
    const int OverlayPixelsPerUnit = 16;

    [Serializable]
    class Settings
    {
        // 바탕
        public string baseTexturePath = BackgroundFolder + "/Dungeon Wall Edited.png";
        public float repeatWorldSize = 8f;
        public Color backgroundTint = new Color(0.7f, 0.7f, 0.76f, 1f);

        // 오버레이
        public bool useOverlay = true;
        public int overlaySeed = 2026;
        public float overlayMaxAlpha = 0.6f;
        public float vignetteWidth = 3.5f;
        public float blotchScale = 7f;
        public float blotchStrength = 0.45f;
        public float variationScale = 11f;
        public float lightAlpha = 0.08f;
        public float darkAlpha = 0.28f;

        // 장식
        public bool useDecorations = true;
        public string decorTexturePath = BackgroundFolder + "/Decorations/Dungeon Wall Plain.png";
        public int decorSeed = 7;
        public Vector2 screenSize = new Vector2(25.6f, 14.4f);
        public float bigPerScreen = 2f;
        public float smallPerScreen = 10f;
        public float bigThreshold = 1.2f;
        public int groupDistancePx = 12;
        public int minPiecePx = 12;
        public float decorScale = 1f;
        public float scaleJitter = 0.15f;
        public float brightnessMin = 0.8f;
        public bool randomFlip = true;

        // 시트 정리 (지형·구조물 스프라이트 시트)
        public List<string> sheetPaths = new List<string>
        {
            BackgroundFolder + "/Dungeon Platfom Edited.png",
            BackgroundFolder + "/Dungeon Extra Edited.png",
        };
        public int sheetAlphaCut = 40;
        public int sheetMinIslandPx = 64;
        public bool sheetDefringe = true;
        public int sheetSliceGroupPx = 3;
        public int sheetMinSlicePx = 8;
        public float sheetPixelsPerUnit = 100f;

        // 타일 교체 (기존 타일셋 그림 → 새 그림, 칠해진 배치는 그대로)
        public List<TileSwapPair> tilePairs = new List<TileSwapPair>
        {
            new TileSwapPair
            {
                oldTexture = CainosFolder + "/Texture/TX Tileset - Dungeon Ground.png",
                newTexture = GeneratedFolder + "/Sheets/Dungeon Platfom Edited_Clean.png",
                clipToOldShape = false,
            },
            new TileSwapPair
            {
                oldTexture = CainosFolder + "/Texture/TX Tileset - Dungeon Ground Extra.png",
                newTexture = GeneratedFolder + "/Sheets/Dungeon Extra Edited_Clean.png",
                clipToOldShape = true,
            },
        };
        public string paletteSourcePath = CainosFolder + "/Tileset Pallete/TP Dungeon Ground.prefab";
        public int flattenRadiusPx = 10;          // 기존 32px 타일 기준. 이보다 큰 밝기·색 얼룩을 지움

        // 지형 음영 (칠해진 지형 모양 전체를 보고 안쪽일수록 어둡게, 타일 경계와 무관하게 이어짐)
        public float shadeMaxAlpha = 0.55f;
        public float shadeDepth = 3f;             // 가장자리에서 이만큼(칸) 들어가면 가장 어두움
        public float shadeNoise = 0.5f;           // 얼룩 섞기 (0 = 매끈한 그라데이션)
        public float shadeNoiseScale = 5f;        // 얼룩 크기 (칸)
        public int shadePxPerCell = 8;
        public string shadeExclude = "Toggle,Moving";   // 이름에 이 단어가 들어간 Tilemap은 제외 (켜졌다 꺼지거나 움직이는 것)
    }

    [Serializable]
    class TileSwapPair
    {
        public bool enabled = true;
        public string oldTexture = "";
        public string newTexture = "";
        public bool clipToOldShape;
        public int artMode = ArtOld;          // 0 기존 그림 그대로 / 1 기존 그림 + 새 그림 색감 / 2 새 그림
        public float recolorStrength = 1f;
        public bool removeBakedShading = false;  // 타일 속 얼룩 흐리게 (완전히 지워지지는 않음, 실험 기능)
    }

    const string CainosFolder = "Assets/Cainos/Pixel Art Platformer - Dungeon";
    const int ArtOld = 0, ArtRecolor = 1, ArtNew = 2;
    static readonly string[] ArtModeNames = { "기존 그림 그대로", "기존 그림 + 새 그림 색감", "새 그림" };

    Settings s;
    Vector2 scroll;
    bool foldOverlay = true, foldDecor = true, foldSheet = true, foldTiles = true;

    [MenuItem("Tools/Stage02/배경 꾸미기")]
    static void Open() => GetWindow<Stage02BackgroundDecorator>("Stage02 배경");

    void OnEnable() => s = LoadSettings();
    void OnDisable() => SaveSettings();

    static Settings LoadSettings()
    {
        var settings = new Settings();
        string json = EditorPrefs.GetString(PrefsKey, "");
        if (!string.IsNullOrEmpty(json))
            JsonUtility.FromJsonOverwrite(json, settings);
        return settings;
    }

    void SaveSettings()
    {
        if (s != null)
            EditorPrefs.SetString(PrefsKey, JsonUtility.ToJson(s));
    }

    // ───────────────────────── 창 UI ─────────────────────────

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.HelpBox(
            "열린 씬의 배경에 적용합니다. [적용 / 갱신]을 다시 누르면 오버레이·장식을 지우고 새로 만듭니다.\n" +
            "결과를 확인한 뒤 씬을 저장하세요. Ctrl+Z로 한 번에 되돌릴 수 있습니다.", MessageType.Info);

        EditorGUI.BeginChangeCheck();

        Section("바탕");
        s.baseTexturePath = TextureField(new GUIContent("바탕 이미지", "상하좌우가 이어지는 벽돌 이미지 (장식 없는 것)"), s.baseTexturePath);
        s.repeatWorldSize = EditorGUILayout.FloatField(new GUIContent("이미지 한 장 크기 (유닛)", "벽돌 크기. 기존 Cainos 배경과 같은 크기는 8"), s.repeatWorldSize);
        using (new EditorGUILayout.HorizontalScope())
        {
            s.backgroundTint = EditorGUILayout.ColorField(new GUIContent("배경 색", "낮출수록 배경이 뒤로 물러나 보임"), s.backgroundTint);
            if (GUILayout.Button(new GUIContent("씬 값", "씬의 배경 스프라이트 색을 가져옴"), GUILayout.Width(50)))
                PullTintFromScene();
        }

        EditorGUILayout.Space();
        s.useOverlay = EditorGUILayout.ToggleLeft("오버레이 (얼룩·밝기 변화·비네트)", s.useOverlay, EditorStyles.boldLabel);
        if (s.useOverlay && (foldOverlay = EditorGUILayout.Foldout(foldOverlay, "오버레이 설정", true)))
        {
            EditorGUI.indentLevel++;
            s.overlaySeed = EditorGUILayout.IntField(new GUIContent("시드", "바꾸면 얼룩 배치가 달라짐"), s.overlaySeed);
            s.overlayMaxAlpha = EditorGUILayout.Slider(new GUIContent("얼룩·비네트 최대 진하기"), s.overlayMaxAlpha, 0f, 1f);
            s.blotchStrength = EditorGUILayout.Slider(new GUIContent("얼룩 양"), s.blotchStrength, 0f, 1f);
            s.blotchScale = EditorGUILayout.FloatField(new GUIContent("얼룩 크기 (유닛)", "바탕 반복 크기와 다르게 두면 반복이 덜 보임"), s.blotchScale);
            s.vignetteWidth = EditorGUILayout.FloatField(new GUIContent("가장자리 어둡게 폭 (유닛)"), s.vignetteWidth);
            s.variationScale = EditorGUILayout.FloatField(new GUIContent("밝기 변화 크기 (유닛)"), s.variationScale);
            s.lightAlpha = EditorGUILayout.Slider(new GUIContent("밝은 곳 (밝은 회색) 세기"), s.lightAlpha, 0f, 0.5f);
            s.darkAlpha = EditorGUILayout.Slider(new GUIContent("어두운 곳 (어두운 회색) 세기"), s.darkAlpha, 0f, 0.6f);
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.Space();
        s.useDecorations = EditorGUILayout.ToggleLeft("장식 흩뿌리기 (문양·이끼)", s.useDecorations, EditorStyles.boldLabel);
        if (s.useDecorations && (foldDecor = EditorGUILayout.Foldout(foldDecor, "장식 설정", true)))
        {
            EditorGUI.indentLevel++;
            s.decorTexturePath = TextureField(new GUIContent("장식 레이어 이미지",
                "투명 배경에 문양·이끼만 있는 이미지 한 장. 조각별로 자동 분리됨. 바탕과 같은 해상도(1254)로 만들 것"), s.decorTexturePath);
            s.decorSeed = EditorGUILayout.IntField(new GUIContent("시드", "바꾸면 배치가 달라짐"), s.decorSeed);

            using (new EditorGUILayout.HorizontalScope())
            {
                s.screenSize = EditorGUILayout.Vector2Field(new GUIContent("화면 크기 (유닛)", "게임 화면 하나가 보여주는 크기. 이 크기 기준으로 개수를 맞춤"), s.screenSize);
                if (GUILayout.Button(new GUIContent("카메라", "씬의 카메라에서 화면 크기를 가져옴 (16:9 기준)"), GUILayout.Width(60)))
                    PullScreenSizeFromCamera();
            }
            s.bigPerScreen = EditorGUILayout.Slider(new GUIContent("화면당 큰 장식 수", "문양처럼 큰 장식이 한 화면에 대략 몇 개 보일지"), s.bigPerScreen, 0f, 8f);
            s.smallPerScreen = EditorGUILayout.Slider(new GUIContent("화면당 작은 장식 수", "이끼·점처럼 작은 장식이 한 화면에 대략 몇 개 보일지"), s.smallPerScreen, 0f, 40f);
            s.bigThreshold = EditorGUILayout.FloatField(new GUIContent("큰 장식 기준 (유닛)", "가로·세로 중 긴 쪽이 이 크기 이상이면 큰 장식"), s.bigThreshold);
            s.decorScale = EditorGUILayout.FloatField(new GUIContent("장식 크기 배율"), s.decorScale);
            s.scaleJitter = EditorGUILayout.Slider(new GUIContent("크기 무작위 (±)"), s.scaleJitter, 0f, 0.5f);
            s.brightnessMin = EditorGUILayout.Slider(new GUIContent("밝기 무작위 최소"), s.brightnessMin, 0.3f, 1f);
            s.randomFlip = EditorGUILayout.Toggle(new GUIContent("좌우 반전 섞기"), s.randomFlip);
            s.groupDistancePx = EditorGUILayout.IntSlider(new GUIContent("조각 묶음 거리 (px)", "이 거리 안에 있는 조각은 하나의 장식으로 묶음 (이끼+금 등)"), s.groupDistancePx, 0, 64);
            s.minPiecePx = EditorGUILayout.IntSlider(new GUIContent("최소 조각 크기 (px)", "이보다 작은 조각은 버림"), s.minPiecePx, 1, 128);
            EditorGUI.indentLevel--;
        }

        if (EditorGUI.EndChangeCheck())
            SaveSettings();

        EditorGUILayout.Space(10);
        if (GUILayout.Button("적용 / 갱신", GUILayout.Height(32)))
            Apply();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("장식·오버레이 지우기"))
                RemoveExtras();
            if (GUILayout.Button("기존 타일맵으로 되돌리기"))
                RevertToTilemap();
        }

        // ── 시트 정리 (씬과 무관, 에셋만 만듦) ──
        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        if (foldSheet = EditorGUILayout.Foldout(foldSheet, "시트 정리 (지형·구조물 스프라이트 시트)", true, EditorStyles.foldoutHeader))
        {
            EditorGUILayout.HelpBox(
                "배경을 지운 뒤 남은 거의 투명한 찌꺼기·흩어진 점·흰 테두리를 지우고 조각별로 다시 슬라이스합니다.\n" +
                "원본은 그대로 두고 정리본을 Generated/Sheets/<이름>_Clean.png로 만듭니다 (다시 누르면 덮어씀, 이미 쓰고 있는 조각 연결은 이름이 같으면 유지).", MessageType.None);

            EditorGUI.BeginChangeCheck();
            for (int i = 0; i < s.sheetPaths.Count; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    s.sheetPaths[i] = TextureField(new GUIContent($"시트 {i + 1}"), s.sheetPaths[i]);
                    if (GUILayout.Button("−", GUILayout.Width(22)))
                    {
                        s.sheetPaths.RemoveAt(i);
                        break;
                    }
                }
            }
            if (GUILayout.Button("+ 시트 추가", GUILayout.Width(100)))
                s.sheetPaths.Add("");

            s.sheetAlphaCut = EditorGUILayout.IntSlider(new GUIContent("찌꺼기 기준 투명도", "이보다 투명한 픽셀은 지움 (0~255). 테두리가 남으면 올리고, 조각 가장자리가 깎이면 내림"), s.sheetAlphaCut, 0, 200);
            s.sheetMinIslandPx = EditorGUILayout.IntSlider(new GUIContent("흩어진 점 최대 크기 (px²)", "이 넓이보다 작은 떨어진 덩어리는 지움"), s.sheetMinIslandPx, 0, 2000);
            s.sheetDefringe = EditorGUILayout.Toggle(new GUIContent("흰 테두리 빼기", "반투명 가장자리 색을 안쪽 벽돌 색으로 바꿈 (어두운 배경에서 흰 테두리가 비치는 것 방지)"), s.sheetDefringe);
            s.sheetSliceGroupPx = EditorGUILayout.IntSlider(new GUIContent("슬라이스 묶음 거리 (px)", "이 거리 안의 덩어리는 한 조각으로"), s.sheetSliceGroupPx, 0, 32);
            s.sheetMinSlicePx = EditorGUILayout.IntSlider(new GUIContent("최소 조각 크기 (px)"), s.sheetMinSlicePx, 1, 128);
            s.sheetPixelsPerUnit = EditorGUILayout.FloatField(new GUIContent("Pixels Per Unit", "작을수록 조각이 크게 보임. 지금 원본은 100 (벽돌 약 0.75유닛)"), s.sheetPixelsPerUnit);
            if (EditorGUI.EndChangeCheck())
                SaveSettings();

            if (GUILayout.Button("정리본 만들기 + 슬라이스", GUILayout.Height(26)))
                CleanSheets();
        }

        // ── 타일 교체 ──
        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        if (foldTiles = EditorGUILayout.Foldout(foldTiles, "타일 교체 (칠해진 타일의 그림만 새 그림으로)", true, EditorStyles.foldoutHeader))
        {
            EditorGUILayout.HelpBox(
                "기존 타일셋과 배치가 같은 새 그림으로 타일을 만들고, 열린 씬의 모든 Tilemap에서 기존 타일을 새 타일로 한 번에 바꿉니다.\n" +
                "· 원본 Cainos 타일·팔레트는 건드리지 않음 (다른 스테이지 영향 없음). 새 타일·팔레트는 Generated/Tiles에 생성\n" +
                "· 충돌 모양은 기존 타일 것을 그대로 복사 → 판정이 바뀌지 않음\n" +
                "· 색감만 맞추기(권장): 기존 타일 모양 그대로 밝기·색만 새 그림처럼 / 끄면 새 그림을 2배 해상도(타일당 64px)로 잘라 씀", MessageType.None);

            EditorGUI.BeginChangeCheck();
            for (int i = 0; i < s.tilePairs.Count; i++)
            {
                TileSwapPair pair = s.tilePairs[i];
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        pair.enabled = EditorGUILayout.ToggleLeft($"교체 {i + 1}", pair.enabled, EditorStyles.boldLabel);
                        if (GUILayout.Button("−", GUILayout.Width(22)))
                        {
                            s.tilePairs.RemoveAt(i);
                            break;
                        }
                    }
                    pair.oldTexture = TextureField(new GUIContent("기존 타일셋 그림", "지금 타일이 쓰고 있는 텍스처 (Cainos)"), pair.oldTexture);
                    pair.newTexture = TextureField(new GUIContent("새 그림", "같은 배치로 다시 그린 그림 (정리본 권장)"), pair.newTexture);
                    pair.removeBakedShading = EditorGUILayout.Toggle(new GUIContent("타일 속 얼룩 흐리게 (실험)",
                        "타일마다 구워진 어두운·붉은 얼룩을 지워서 밝기·색을 고르게 함. 이게 남아 있으면 칠한 지형이 네모 조각으로 끊겨 보임"), pair.removeBakedShading);
                    pair.artMode = EditorGUILayout.Popup(new GUIContent("타일 그림",
                        "기존 그림 그대로: Cainos 그림 유지 (얼룩 지우기만 적용)\n" +
                        "기존 그림 + 새 그림 색감: 모양·벽돌 배치는 기존, 밝기·색만 새 그림처럼\n" +
                        "새 그림: 새 그림을 잘라 씀 → 새 그림이 타일 격자(칸마다 같은 벽돌 줄 높이)에 맞게 그려져 있어야 함"),
                        pair.artMode, ArtModeNames);
                    if (pair.artMode == ArtRecolor)
                        pair.recolorStrength = EditorGUILayout.Slider(new GUIContent("색감 맞추기 세기"), pair.recolorStrength, 0f, 1f);
                    else if (pair.artMode == ArtNew)
                        pair.clipToOldShape = EditorGUILayout.Toggle(new GUIContent("기존 실루엣으로 자르기",
                        "새 그림 중 기존 타일 모양 밖으로 나간 부분을 잘라냄. 새 그림의 외곽이 기존과 다를 때 보이는 모양과 충돌 모양을 맞춤"), pair.clipToOldShape);
                }
            }
            if (GUILayout.Button("+ 교체 추가", GUILayout.Width(100)))
                s.tilePairs.Add(new TileSwapPair());
            s.paletteSourcePath = PrefabField(new GUIContent("복사할 타일 팔레트", "이 팔레트를 복사해서 새 타일로 바꾼 팔레트를 만듦 (Tile Palette 창에서 선택해 이어서 칠하기용)"), s.paletteSourcePath);
            if (EditorGUI.EndChangeCheck())
                SaveSettings();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("새 타일 만들기 + 씬 타일 교체", GUILayout.Height(26)))
                    SwapTiles(false);
                if (GUILayout.Button("씬 타일 되돌리기", GUILayout.Height(26), GUILayout.Width(120)))
                    SwapTiles(true);
            }

            // 지형 음영
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("지형 음영 (타일 경계와 무관하게 이어지는 안쪽 어둠·얼룩)", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            s.flattenRadiusPx = EditorGUILayout.IntSlider(new GUIContent("타일 속 얼룩 지우기 범위 (px)",
                "교체할 때 '타일 속 얼룩 지우기'가 켜져 있으면, 이보다 큰 밝기·색 덩어리를 지움 (기존 32px 타일 기준). 벽돌 무늬까지 흐려지면 올리기"), s.flattenRadiusPx, 4, 32);
            s.shadeMaxAlpha = EditorGUILayout.Slider(new GUIContent("음영 최대 진하기"), s.shadeMaxAlpha, 0f, 1f);
            s.shadeDepth = EditorGUILayout.Slider(new GUIContent("음영 깊이 (칸)", "가장자리에서 이만큼 들어가면 가장 어두움"), s.shadeDepth, 0.5f, 10f);
            s.shadeNoise = EditorGUILayout.Slider(new GUIContent("얼룩 섞기"), s.shadeNoise, 0f, 1f);
            s.shadeNoiseScale = EditorGUILayout.Slider(new GUIContent("얼룩 크기 (칸)"), s.shadeNoiseScale, 1f, 20f);
            s.shadeExclude = EditorGUILayout.TextField(new GUIContent("제외할 Tilemap 이름", "쉼표로 구분. 이름에 이 단어가 있으면 음영을 안 만듦 (켜졌다 꺼지거나 움직이는 타일맵)"), s.shadeExclude);
            if (EditorGUI.EndChangeCheck())
                SaveSettings();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("지형 음영 만들기 / 갱신", GUILayout.Height(26)))
                    BuildTerrainShades(false);
                if (GUILayout.Button("지형 음영 지우기", GUILayout.Height(26), GUILayout.Width(120)))
                    BuildTerrainShades(true);
            }
        }

        EditorGUILayout.Space(8);
        if (GUILayout.Button("설정 기본값으로"))
        {
            s = new Settings();
            SaveSettings();
        }

        EditorGUILayout.EndScrollView();
    }

    static void Section(string title)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
    }

    static string TextureField(GUIContent label, string path)
    {
        var tex = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        tex = (Texture2D)EditorGUILayout.ObjectField(label, tex, typeof(Texture2D), false);
        return tex != null ? AssetDatabase.GetAssetPath(tex) : "";
    }

    void PullTintFromScene()
    {
        GameObject bgGo = FindInScene(BgName);
        if (bgGo != null && bgGo.TryGetComponent(out SpriteRenderer bg))
        {
            s.backgroundTint = bg.color;
            SaveSettings();
        }
    }

    void PullScreenSizeFromCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();
        if (cam == null || !cam.orthographic)
        {
            EditorUtility.DisplayDialog("배경 꾸미기", "씬에서 Orthographic 카메라를 찾지 못했습니다.", "확인");
            return;
        }
        float h = cam.orthographicSize * 2f;
        s.screenSize = new Vector2(h * 16f / 9f, h);
        SaveSettings();
    }

    // ───────────────────────── 적용 ─────────────────────────

    void Apply()
    {
        SaveSettings();
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Stage02 배경 꾸미기");
        int undoGroup = Undo.GetCurrentGroup();

        Sprite baseSprite = PrepareTiledSprite(s.baseTexturePath, s.repeatWorldSize);
        if (baseSprite == null)
        {
            EditorUtility.DisplayDialog("배경 꾸미기", $"바탕 이미지 '{s.baseTexturePath}'를 불러오지 못했습니다.", "확인");
            return;
        }

        SpriteRenderer bg = EnsureBackgroundSprite(baseSprite);
        if (bg == null) return;

        Undo.RecordObject(bg, "Stage02 배경 꾸미기");
        Vector2 keepSize = bg.size;   // 스프라이트를 바꿔도 깔린 영역은 그대로
        bg.sprite = baseSprite;
        bg.size = keepSize;
        bg.color = s.backgroundTint;

        string overlayInfo = "끔";
        if (s.useOverlay) overlayInfo = ApplyOverlay(bg);
        else DestroyInScene(OverlayName);

        string decorInfo = "끔";
        if (s.useDecorations) decorInfo = ApplyDecorations(bg);
        else DestroyInScene(DecorRootName);

        EditorSceneManager.MarkSceneDirty(bg.gameObject.scene);
        Undo.CollapseUndoOperations(undoGroup);
        Debug.Log($"[배경 꾸미기] 적용 완료. 영역 {bg.bounds.size.x:0.#}x{bg.bounds.size.y:0.#} / 오버레이: {overlayInfo} / 장식: {decorInfo}");
    }

    // 배경 스프라이트를 찾거나, 없으면 BGTilemap을 백업하고 새로 만듦
    static SpriteRenderer EnsureBackgroundSprite(Sprite sprite)
    {
        GameObject bgGo = FindInScene(BgName);
        if (bgGo != null && bgGo.TryGetComponent(out SpriteRenderer existing))
            return existing;

        GameObject tilemapGo = FindInScene(TilemapName);
        if (tilemapGo == null || !tilemapGo.TryGetComponent(out Tilemap tilemap))
        {
            EditorUtility.DisplayDialog("배경 꾸미기", $"열린 씬에서 '{BgName}'나 '{TilemapName}'를 찾지 못했습니다.", "확인");
            return null;
        }

        // 백업 프리팹 (타일 배치가 그대로 들어 있음)
        if (!AssetDatabase.IsValidFolder(BackupFolder))
            AssetDatabase.CreateFolder(BackgroundFolder, "Backup");
        PrefabUtility.SaveAsPrefabAsset(tilemapGo, BackupPrefabPath, out bool saved);
        if (!saved)
        {
            EditorUtility.DisplayDialog("배경 꾸미기", "타일맵 백업 프리팹 저장에 실패해서 중단했습니다.", "확인");
            return null;
        }

        // 타일이 칠해진 영역
        Vector3Int min = new Vector3Int(int.MaxValue, int.MaxValue, 0);
        Vector3Int max = new Vector3Int(int.MinValue, int.MinValue, 0);
        bool any = false;
        foreach (Vector3Int pos in tilemap.cellBounds.allPositionsWithin)
        {
            if (!tilemap.HasTile(pos)) continue;
            any = true;
            min = Vector3Int.Min(min, new Vector3Int(pos.x, pos.y, 0));
            max = Vector3Int.Max(max, new Vector3Int(pos.x + 1, pos.y + 1, 0));
        }
        if (!any)
        {
            EditorUtility.DisplayDialog("배경 꾸미기", $"'{TilemapName}'에 칠해진 타일이 없습니다.", "확인");
            return null;
        }
        Vector3 worldMin = tilemap.CellToWorld(min);
        Vector3 worldMax = tilemap.CellToWorld(max);
        Vector3 center = (worldMin + worldMax) * 0.5f;

        var go = new GameObject(BgName);
        Undo.RegisterCreatedObjectUndo(go, "Stage02 배경 꾸미기");
        go.layer = tilemapGo.layer;
        go.transform.SetParent(tilemapGo.transform.parent, false);
        go.transform.SetSiblingIndex(tilemapGo.transform.GetSiblingIndex());
        go.transform.position = new Vector3(center.x, center.y, tilemapGo.transform.position.z);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = new Vector2(Mathf.Abs(worldMax.x - worldMin.x), Mathf.Abs(worldMax.y - worldMin.y));
        if (tilemapGo.TryGetComponent(out TilemapRenderer oldRenderer))
        {
            sr.sharedMaterial = oldRenderer.sharedMaterial;
            sr.sortingLayerID = oldRenderer.sortingLayerID;
            sr.sortingOrder = oldRenderer.sortingOrder;
            sr.maskInteraction = oldRenderer.maskInteraction;
        }

        // 기존 타일맵은 지우지 않고 비활성화
        Undo.RecordObject(tilemapGo, "Stage02 배경 꾸미기");
        tilemapGo.name = BackupName;
        tilemapGo.SetActive(false);
        Debug.Log($"[배경 꾸미기] {TilemapName}을 백업했습니다: {BackupPrefabPath} + 씬 안의 '{BackupName}'(비활성)");
        return sr;
    }

    // ───────────────────────── 오버레이 ─────────────────────────

    string ApplyOverlay(SpriteRenderer bg)
    {
        Vector2 area = bg.bounds.size;
        Sprite sprite = CreateOverlaySprite(area);
        if (sprite == null)
        {
            Debug.LogWarning("[배경 꾸미기] 오버레이 텍스처를 만들지 못했습니다.");
            return "실패";
        }

        GameObject go = FindInScene(OverlayName);
        if (go == null)
        {
            go = new GameObject(OverlayName);
            Undo.RegisterCreatedObjectUndo(go, "Stage02 배경 꾸미기");
            go.transform.SetParent(bg.transform.parent, false);
        }
        else
        {
            Undo.RecordObject(go.transform, "Stage02 배경 꾸미기");
        }
        go.layer = bg.gameObject.layer;
        go.transform.position = bg.bounds.center;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        bool newRenderer = !go.TryGetComponent(out SpriteRenderer sr);
        if (newRenderer)
            sr = Undo.AddComponent<SpriteRenderer>(go);
        Undo.RecordObject(sr, "Stage02 배경 꾸미기");
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Simple;
        if (newRenderer)
            sr.color = Color.white;   // 갱신 때는 인스펙터에서 바꾼 색·투명도 유지
        CopySorting(bg, sr, 2);
        return "적용";
    }

    // 반복 없는 밝기 변화(아래층, 회색) + 얼룩·비네트(위층)를 알파로 구워 PNG로 저장
    Sprite CreateOverlaySprite(Vector2 area)
    {
        int width = Mathf.Clamp(Mathf.CeilToInt(area.x * OverlayPixelsPerUnit), 16, 4096);
        int height = Mathf.Clamp(Mathf.CeilToInt(area.y * OverlayPixelsPerUnit), 16, 4096);
        float ppuX = width / area.x;
        float ppuY = height / area.y;

        var rng = new Random(s.overlaySeed);
        Vector2 o1 = new Vector2(rng.Next(0, 10000), rng.Next(0, 10000));
        Vector2 o2 = new Vector2(rng.Next(0, 10000), rng.Next(0, 10000));
        Vector2 o3 = new Vector2(rng.Next(0, 10000), rng.Next(0, 10000));
        float blotchScale = Mathf.Max(0.1f, s.blotchScale);
        float variationScale = Mathf.Max(0.1f, s.variationScale);
        float vignetteWidth = Mathf.Max(0.01f, s.vignetteWidth);

        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            float wy = (y + 0.5f) / ppuY;
            for (int x = 0; x < width; x++)
            {
                float wx = (x + 0.5f) / ppuX;

                // 가장자리 (위·아래 강하게, 좌우 약하게)
                float edgeY = Mathf.Min(wy, area.y - wy);
                float edgeX = Mathf.Min(wx, area.x - wx);
                float vignette = Mathf.Max(
                    1f - Mathf.SmoothStep(0f, 1f, edgeY / vignetteWidth),
                    0.6f * (1f - Mathf.SmoothStep(0f, 1f, edgeX / (vignetteWidth * 1.5f))));

                // 얼룩
                float n = Fbm(wx / blotchScale + o1.x, wy / blotchScale + o1.y);
                float blotch = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.78f, n));
                float fine = Fbm(wx / (blotchScale * 0.3f) + o2.x, wy / (blotchScale * 0.3f) + o2.y);
                blotch = Mathf.Clamp01(blotch + (fine - 0.5f) * 0.25f) * s.blotchStrength;

                // 아래층: 넓은 밝기 변화 (회색만)
                float v = Fbm(wx / variationScale + o3.x, wy / variationScale + o3.y);
                v = Mathf.Clamp(Mathf.InverseLerp(0.3f, 0.7f, v) * 2f - 1f, -1f, 1f);
                Color under = v >= 0f ? LightGray : DarkGray;
                under.a = v >= 0f ? v * s.lightAlpha : -v * s.darkAlpha;

                // 위층: 얼룩 + 비네트
                Color top = GrimeColor;
                top.a = s.overlayMaxAlpha * Mathf.Clamp01(1f - (1f - vignette) * (1f - blotch));

                pixels[y * width + x] = AlphaOver(top, under);
            }
        }

        EnsureFolder(GeneratedFolder);
        WritePng(OverlayTexturePath, width, height, pixels);

        var importer = AssetImporter.GetAtPath(OverlayTexturePath) as TextureImporter;
        if (importer == null) return null;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 4096;
        importer.spritePixelsPerUnit = ppuX;   // 텍스처 한 장 = 배경 영역 크기
        SetMeshAndPivot(importer, SpriteMeshType.FullRect);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(OverlayTexturePath);
    }

    // ───────────────────────── 장식 ─────────────────────────

    string ApplyDecorations(SpriteRenderer bg)
    {
        float ppu = bg.sprite.pixelsPerUnit;
        List<Sprite> pieces = GetDecorPieces(s.decorTexturePath, ppu);
        if (pieces == null || pieces.Count == 0)
        {
            Debug.LogWarning($"[배경 꾸미기] 장식 레이어 '{s.decorTexturePath}'에서 장식 조각을 찾지 못했습니다. (투명 배경 PNG인지 확인)");
            return "조각 없음";
        }

        DestroyInScene(DecorRootName);
        var root = new GameObject(DecorRootName);
        root.layer = bg.gameObject.layer;
        root.transform.SetParent(bg.transform.parent, false);
        root.transform.SetSiblingIndex(bg.transform.GetSiblingIndex() + 1);
        root.transform.position = Vector3.zero;

        var bigs = new List<Sprite>();
        var smalls = new List<Sprite>();
        foreach (Sprite p in pieces)
        {
            Vector3 size = p.bounds.size * s.decorScale;
            (Mathf.Max(size.x, size.y) >= s.bigThreshold ? bigs : smalls).Add(p);
        }

        var rng = new Random(s.decorSeed);
        var placed = new List<Placed>();
        Bounds area = bg.bounds;
        Rect rect = Rect.MinMaxRect(area.min.x + 0.3f, area.min.y + 0.3f, area.max.x - 0.3f, area.max.y - 0.3f);

        int bigCount = ScatterOnGrid(root, bg, bigs, s.bigPerScreen, true, rect, rng, placed);
        int smallCount = ScatterOnGrid(root, bg, smalls, s.smallPerScreen, false, rect, rng, placed);
        Undo.RegisterCreatedObjectUndo(root, "Stage02 배경 꾸미기");   // 자식까지 다 만든 뒤 등록
        return $"큰 장식 {bigCount}개({bigs.Count}종), 작은 장식 {smallCount}개({smalls.Count}종)";
    }

    struct Placed
    {
        public Vector2 pos;
        public float radius;
        public bool big;
    }

    // 화면 크기를 "화면당 개수"만큼의 칸으로 나누고 칸마다 하나씩 무작위 위치에 배치
    // → 화면이 어디에 있든 대략 정한 개수만큼 보임 (영역이 아무리 커도 화면 기준 밀도 유지)
    int ScatterOnGrid(GameObject root, SpriteRenderer bg, List<Sprite> sprites, float perScreen, bool big,
                      Rect rect, Random rng, List<Placed> placed)
    {
        if (sprites.Count == 0 || perScreen <= 0f) return 0;

        Vector2 screen = new Vector2(Mathf.Max(1f, s.screenSize.x), Mathf.Max(1f, s.screenSize.y));
        Vector2 cell = screen / Mathf.Sqrt(perScreen);
        int cols = Mathf.Max(1, Mathf.RoundToInt(rect.width / cell.x));
        int rows = Mathf.Max(1, Mathf.RoundToInt(rect.height / cell.y));
        cell = new Vector2(rect.width / cols, rect.height / rows);
        float bigSpacing = 0.5f * Mathf.Min(cell.x, cell.y);   // 큰 장식끼리 너무 붙지 않게

        var bag = new List<Sprite>();   // 모든 종류가 고르게 나오도록 섞은 주머니에서 꺼냄
        int count = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                Sprite sprite = NextFromBag(bag, sprites, rng);
                float scale = s.decorScale * (1f + Range(rng, -s.scaleJitter, s.scaleJitter));
                float radius = sprite.bounds.extents.magnitude * scale * 0.8f;

                for (int attempt = 0; attempt < 15; attempt++)
                {
                    Vector2 pos = new Vector2(
                        rect.xMin + (c + Range(rng, 0.1f, 0.9f)) * cell.x,
                        rect.yMin + (r + Range(rng, 0.1f, 0.9f)) * cell.y);

                    bool ok = true;
                    foreach (Placed p in placed)
                    {
                        float d = Vector2.Distance(pos, p.pos);
                        if (d < radius + p.radius + 0.2f || (big && p.big && d < bigSpacing))
                        {
                            ok = false;
                            break;
                        }
                    }
                    if (!ok) continue;

                    placed.Add(new Placed { pos = pos, radius = radius, big = big });
                    CreateDecor(root, bg, sprite, pos, scale, rng);
                    count++;
                    break;
                }
            }
        }
        return count;
    }

    void CreateDecor(GameObject root, SpriteRenderer bg, Sprite sprite, Vector2 pos, float scale, Random rng)
    {
        var go = new GameObject(sprite.name);
        go.layer = root.layer;
        go.transform.SetParent(root.transform, false);
        go.transform.position = new Vector3(pos.x, pos.y, bg.transform.position.z);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.flipX = s.randomFlip && rng.NextDouble() < 0.5;
        float b = Mathf.Lerp(s.brightnessMin, 1f, (float)rng.NextDouble());
        sr.color = new Color(bg.color.r * b, bg.color.g * b, bg.color.b * b, 1f);   // 배경 색조에 맞춤
        CopySorting(bg, sr, 1);
    }

    static Sprite NextFromBag(List<Sprite> bag, List<Sprite> all, Random rng)
    {
        if (bag.Count == 0)
        {
            bag.AddRange(all);
            for (int i = bag.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (bag[i], bag[j]) = (bag[j], bag[i]);
            }
        }
        Sprite s = bag[bag.Count - 1];
        bag.RemoveAt(bag.Count - 1);
        return s;
    }

    // 장식 레이어를 조각으로 나눈 스프라이트 목록 (레이어·설정이 그대로면 저장된 조각 재사용)
    List<Sprite> GetDecorPieces(string layerPath, float ppu)
    {
        if (string.IsNullOrEmpty(layerPath) || !File.Exists(layerPath)) return null;

        string cacheKey = $"{AssetDatabase.AssetPathToGUID(layerPath)}|{File.GetLastWriteTimeUtc(layerPath).Ticks}|{s.groupDistancePx}|{s.minPiecePx}|{ppu}";
        if (EditorPrefs.GetString(PieceCacheKey, "") == cacheKey)
        {
            List<Sprite> cached = LoadPieceSprites();
            if (cached.Count > 0) return cached;
        }

        int written = ExtractPieces(layerPath, ppu);
        if (written == 0) return null;
        EditorPrefs.SetString(PieceCacheKey, cacheKey);
        return LoadPieceSprites();
    }

    static List<Sprite> LoadPieceSprites()
    {
        var result = new List<Sprite>();
        if (!AssetDatabase.IsValidFolder(PieceFolder)) return result;
        var paths = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PieceFolder }))
            paths.Add(AssetDatabase.GUIDToAssetPath(guid));
        paths.Sort(StringComparer.Ordinal);
        foreach (string path in paths)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) result.Add(sprite);
        }
        return result;
    }

    // 장식 레이어(이음새 없는 이미지)를 2x2로 이어 붙인 뒤 연결된 부분끼리 묶어서 조각으로 저장
    // - 2x2로 붙이므로 이미지 경계를 넘어가는 장식도 끊기지 않고 하나로 나옴
    // - 같은 장식이 2x2 안에 여러 번 나오므로, 첫 칸에서 시작하고 바깥 테두리에 닿지 않는 것만 사용
    int ExtractPieces(string layerPath, float ppu)
    {
        var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!src.LoadImage(File.ReadAllBytes(layerPath)))
        {
            DestroyImmediate(src);
            return 0;
        }
        int w = src.width, h = src.height;
        Color32[] px = src.GetPixels32();
        DestroyImmediate(src);

        int tw = w * 2, th = h * 2;
        const byte alphaMin = 16;
        Color32 At(int x, int y) => px[(y % h) * w + (x % w)];

        // 1. 보이는 픽셀 + 묶음 거리만큼 넓힌 영역
        var mask = new bool[tw * th];
        for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
                mask[y * tw + x] = At(x, y).a > alphaMin;
        bool[] grown = Dilate(mask, tw, th, Mathf.CeilToInt(s.groupDistancePx * 0.5f));

        // 2. 연결된 영역끼리 번호 매기기 (8방향)
        var label = new int[tw * th];
        var stack = new Stack<int>();
        var boxes = new List<RectInt>();   // 실제 보이는 픽셀 기준 범위
        int next = 0;
        for (int start = 0; start < label.Length; start++)
        {
            if (!grown[start] || label[start] != 0) continue;
            next++;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            label[start] = next;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                int x = i % tw, y = i / tw;
                if (mask[i])
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
                for (int dy = -1; dy <= 1; dy++)
                {
                    int ny = y + dy;
                    if (ny < 0 || ny >= th) continue;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        if (nx < 0 || nx >= tw) continue;
                        int n = ny * tw + nx;
                        if (grown[n] && label[n] == 0)
                        {
                            label[n] = next;
                            stack.Push(n);
                        }
                    }
                }
            }
            boxes.Add(maxX < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1));
        }

        // 3. 조각 고르기 + PNG 저장
        EnsureFolder(GeneratedFolder);
        EnsureFolder(PieceFolder);
        string baseName = Path.GetFileNameWithoutExtension(layerPath).Replace(' ', '_');
        var writtenPaths = new HashSet<string>();
        const int pad = 2;
        int index = 0;

        for (int id = 1; id <= next; id++)
        {
            RectInt box = boxes[id - 1];
            if (box.width == 0) continue;
            // 2x2 중 첫 칸에서 시작하는 사본만 (같은 장식 중복 방지), 바깥 테두리에 닿으면 잘린 사본이므로 제외
            if (box.xMin < 1 || box.xMin > w || box.yMin < 1 || box.yMin > h) continue;
            if (box.xMax >= tw - 1 || box.yMax >= th - 1) continue;
            if (box.width >= w || box.height >= h) continue;
            if (Mathf.Max(box.width, box.height) < s.minPiecePx) continue;

            int x0 = Mathf.Max(0, box.xMin - pad), y0 = Mathf.Max(0, box.yMin - pad);
            int x1 = Mathf.Min(tw, box.xMax + pad), y1 = Mathf.Min(th, box.yMax + pad);
            int cw = x1 - x0, ch = y1 - y0;
            var crop = new Color32[cw * ch];
            for (int y = 0; y < ch; y++)
            {
                for (int x = 0; x < cw; x++)
                {
                    int gx = x0 + x, gy = y0 + y;
                    crop[y * cw + x] = label[gy * tw + gx] == id ? At(gx, gy) : new Color32(0, 0, 0, 0);
                }
            }

            string path = $"{PieceFolder}/{baseName}_{index:000}.png";
            WritePng(path, cw, ch, crop);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;   // 바탕과 같은 비율
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                SetMeshAndPivot(importer, SpriteMeshType.Tight);
                importer.SaveAndReimport();
            }
            writtenPaths.Add(path);
            index++;
        }

        // 이전에 만들었는데 이번엔 없는 조각 정리
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PieceFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!writtenPaths.Contains(path))
                AssetDatabase.DeleteAsset(path);
        }

        Debug.Log($"[배경 꾸미기] 장식 레이어에서 조각 {index}개를 분리했습니다: {PieceFolder}");
        return index;
    }

    // 정사각형 범위로 넓히기 (가로 → 세로 순서, 구간 합으로 계산)
    static bool[] Dilate(bool[] src, int w, int h, int r)
    {
        if (r <= 0) return (bool[])src.Clone();
        var tmp = new bool[w * h];
        var dst = new bool[w * h];
        for (int y = 0; y < h; y++)
        {
            int count = 0;
            for (int x = 0; x <= Mathf.Min(r, w - 1); x++) if (src[y * w + x]) count++;
            for (int x = 0; x < w; x++)
            {
                tmp[y * w + x] = count > 0;
                int add = x + r + 1, remove = x - r;
                if (add < w && src[y * w + add]) count++;
                if (remove >= 0 && src[y * w + remove]) count--;
            }
        }
        for (int x = 0; x < w; x++)
        {
            int count = 0;
            for (int y = 0; y <= Mathf.Min(r, h - 1); y++) if (tmp[y * w + x]) count++;
            for (int y = 0; y < h; y++)
            {
                dst[y * w + x] = count > 0;
                int add = y + r + 1, remove = y - r;
                if (add < h && tmp[add * w + x]) count++;
                if (remove >= 0 && tmp[remove * w + x]) count--;
            }
        }
        return dst;
    }

    // ───────────────────────── 시트 정리 ─────────────────────────

    const string SheetFolder = GeneratedFolder + "/Sheets";

    void CleanSheets()
    {
        SaveSettings();
        var report = new List<string>();
        foreach (string path in s.sheetPaths)
        {
            if (string.IsNullOrEmpty(path)) continue;
            report.Add(CleanSheet(path));
        }
        AssetDatabase.Refresh();
        string msg = report.Count == 0 ? "정리할 시트가 없습니다." : string.Join("\n", report);
        Debug.Log("[시트 정리]\n" + msg);
        EditorUtility.DisplayDialog("시트 정리", msg, "확인");
    }

    string CleanSheet(string srcPath)
    {
        if (!File.Exists(srcPath)) return $"{srcPath}: 파일 없음";

        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(File.ReadAllBytes(srcPath)))
        {
            DestroyImmediate(tex);
            return $"{srcPath}: 읽기 실패";
        }
        int w = tex.width, h = tex.height;
        Color32[] px = tex.GetPixels32();
        DestroyImmediate(tex);
        int n = w * h;

        // 1. 거의 투명한 찌꺼기 지우기 + 남은 투명도를 0~255로 다시 펼침 (가장자리가 갑자기 딱딱해지지 않게)
        int cut = Mathf.Clamp(s.sheetAlphaCut, 0, 254);
        int faintRemoved = 0;
        for (int i = 0; i < n; i++)
        {
            int a = px[i].a;
            if (a == 0) continue;
            if (a < cut)
            {
                px[i] = new Color32(0, 0, 0, 0);
                faintRemoved++;
            }
            else if (cut > 0)
            {
                px[i].a = (byte)Mathf.Clamp(Mathf.RoundToInt((a - cut) * 255f / (255 - cut)), 1, 255);
            }
        }

        // 2. 떨어져 있는 작은 점 지우기
        var label = new int[n];
        var stack = new Stack<int>();
        var members = new List<int>();
        int islandsRemoved = 0;
        int next = 0;
        for (int start = 0; start < n; start++)
        {
            if (px[start].a == 0 || label[start] != 0) continue;
            next++;
            members.Clear();
            label[start] = next;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                members.Add(i);
                int x = i % w, y = i / w;
                for (int dy = -1; dy <= 1; dy++)
                {
                    int ny = y + dy;
                    if (ny < 0 || ny >= h) continue;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        if (nx < 0 || nx >= w) continue;
                        int k = ny * w + nx;
                        if (px[k].a != 0 && label[k] == 0)
                        {
                            label[k] = next;
                            stack.Push(k);
                        }
                    }
                }
            }
            if (members.Count < s.sheetMinIslandPx)
            {
                foreach (int i in members) px[i] = new Color32(0, 0, 0, 0);
                islandsRemoved++;
            }
        }

        // 3. 흰 테두리 빼기: 반투명 가장자리 색을 옆의 불투명 픽셀 색 평균으로 (안쪽에서 바깥으로 3겹)
        if (s.sheetDefringe)
        {
            var solid = new bool[n];
            for (int i = 0; i < n; i++) solid[i] = px[i].a >= 250;
            var fixedNow = new List<int>();
            for (int pass = 0; pass < 3; pass++)
            {
                fixedNow.Clear();
                for (int i = 0; i < n; i++)
                {
                    if (px[i].a == 0 || solid[i]) continue;
                    int x = i % w, y = i / w;
                    int r = 0, g = 0, b = 0, count = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int ny = y + dy;
                        if (ny < 0 || ny >= h) continue;
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx;
                            if (nx < 0 || nx >= w) continue;
                            int k = ny * w + nx;
                            if (!solid[k]) continue;
                            r += px[k].r; g += px[k].g; b += px[k].b; count++;
                        }
                    }
                    if (count == 0) continue;
                    // 원래 색보다 밝아지지는 않게 (어두운 테두리는 그대로)
                    px[i].r = (byte)Mathf.Min(px[i].r, r / count);
                    px[i].g = (byte)Mathf.Min(px[i].g, g / count);
                    px[i].b = (byte)Mathf.Min(px[i].b, b / count);
                    fixedNow.Add(i);
                }
                foreach (int i in fixedNow) solid[i] = true;   // 다음 겹은 방금 고친 픽셀 색을 이어받음
            }
        }

        // 4. 정리본 저장
        EnsureFolder(SheetFolder);
        string sheetName = Path.GetFileNameWithoutExtension(srcPath);
        string outPath = $"{SheetFolder}/{sheetName}_Clean.png";
        WritePng(outPath, w, h, px);

        // 5. 조각 영역 찾기 (묶음 거리만큼 넓혀서 연결된 덩어리 = 한 조각)
        var mask = new bool[n];
        for (int i = 0; i < n; i++) mask[i] = px[i].a != 0;
        bool[] grown = Dilate(mask, w, h, Mathf.CeilToInt(s.sheetSliceGroupPx * 0.5f));
        Array.Clear(label, 0, n);
        var rects = new List<RectInt>();
        next = 0;
        for (int start = 0; start < n; start++)
        {
            if (!grown[start] || label[start] != 0) continue;
            next++;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            label[start] = next;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                int x = i % w, y = i / w;
                if (mask[i])
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
                for (int dy = -1; dy <= 1; dy++)
                {
                    int ny = y + dy;
                    if (ny < 0 || ny >= h) continue;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        if (nx < 0 || nx >= w) continue;
                        int k = ny * w + nx;
                        if (grown[k] && label[k] == 0)
                        {
                            label[k] = next;
                            stack.Push(k);
                        }
                    }
                }
            }
            if (maxX < 0) continue;
            if (Mathf.Max(maxX - minX + 1, maxY - minY + 1) < s.sheetMinSlicePx) continue;
            rects.Add(new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1));
        }
        // 위→아래, 왼→오 순서로 이름 붙이기 (텍스처 좌표는 아래가 0이라 y 큰 것부터)
        rects.Sort((a, b) =>
        {
            int rowA = (h - a.yMax) / 32, rowB = (h - b.yMax) / 32;
            return rowA != rowB ? rowA.CompareTo(rowB) : a.xMin.CompareTo(b.xMin);
        });

        // 6. 임포트 설정 + 슬라이스
        var importer = AssetImporter.GetAtPath(outPath) as TextureImporter;
        if (importer == null) return $"{sheetName}: 임포트 실패";
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = Mathf.Max(1f, s.sheetPixelsPerUnit);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;   // 1254px은 4의 배수가 아님
        importer.maxTextureSize = 2048;
        SetSpriteRects(importer, sheetName + "_Clean", rects, w, h);
        importer.SaveAndReimport();

        return $"{sheetName}: 찌꺼기 {faintRemoved:N0}px, 흩어진 점 {islandsRemoved}개 지움 → 조각 {rects.Count}개 ({outPath})";
    }

    // 슬라이스 적용. 같은 이름의 조각은 기존 ID를 이어 써서 이미 배치한 스프라이트 연결이 끊기지 않게 함
    // (Unity 6에서는 SpriteRect·SpriteNameFileIdPair가 UnityEditor 네임스페이스에 있음. 데이터 제공자만 U2D.Sprites 패키지)
    static void SetSpriteRects(TextureImporter importer, string baseName, List<RectInt> rects, int w, int h)
    {
        var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        var oldIds = new Dictionary<string, GUID>();
        foreach (var old in provider.GetSpriteRects())
            oldIds[old.name] = old.spriteID;

        const int pad = 1;
        var spriteRects = new SpriteRect[rects.Count];
        var pairs = new List<SpriteNameFileIdPair>();
        for (int i = 0; i < rects.Count; i++)
        {
            RectInt r = rects[i];
            int x0 = Mathf.Max(0, r.xMin - pad), y0 = Mathf.Max(0, r.yMin - pad);
            int x1 = Mathf.Min(w, r.xMax + pad), y1 = Mathf.Min(h, r.yMax + pad);
            string spriteName = $"{baseName}_{i:00}";
            var rect = new SpriteRect
            {
                name = spriteName,
                rect = new Rect(x0, y0, x1 - x0, y1 - y0),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                spriteID = oldIds.TryGetValue(spriteName, out GUID id) ? id : GUID.Generate(),
            };
            spriteRects[i] = rect;
            pairs.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
        }

        provider.SetSpriteRects(spriteRects);
        var nameIds = provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>();
        nameIds?.SetNameFileIdPairs(pairs);
        provider.Apply();
    }

    // ───────────────────────── 타일 교체 ─────────────────────────

    const string TileFolder = GeneratedFolder + "/Tiles";
    const string TileAssetFolder = TileFolder + "/TileAssets";
    const int TileScale = 2;   // 새 타일 해상도 = 기존 × 2 (32px → 64px)

    static string PrefabField(GUIContent label, string path)
    {
        var go = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
        go = (GameObject)EditorGUILayout.ObjectField(label, go, typeof(GameObject), false);
        return go != null ? AssetDatabase.GetAssetPath(go) : "";
    }

    // revert = false: 새 타일 생성 + 씬의 기존 타일 → 새 타일 / revert = true: 씬의 새 타일 → 기존 타일
    void SwapTiles(bool revert)
    {
        SaveSettings();
        var map = new Dictionary<TileBase, TileBase>();   // 기존 → 새
        var report = new List<string>();

        try
        {
            int total = s.tilePairs.Count;
            for (int i = 0; i < total; i++)
            {
                TileSwapPair pair = s.tilePairs[i];
                if (!pair.enabled || string.IsNullOrEmpty(pair.oldTexture)) continue;
                EditorUtility.DisplayProgressBar("타일 교체", Path.GetFileName(pair.oldTexture), (float)i / total);
                report.Add(revert ? CollectExistingTiles(pair, map) : BuildNewTiles(pair, map));
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        if (map.Count == 0)
        {
            EditorUtility.DisplayDialog("타일 교체", "교체할 타일이 없습니다.\n" + string.Join("\n", report), "확인");
            return;
        }

        // 팔레트 (새로 만들 때만)
        if (!revert)
            report.Add(BuildPalette(map));

        // 열린 씬의 모든 Tilemap (비활성 포함)
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(revert ? "Stage02 타일 되돌리기" : "Stage02 타일 교체");
        int tilemapCount = 0;
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Tilemap tilemap in root.GetComponentsInChildren<Tilemap>(true))
            {
                bool recorded = false;
                foreach (var kv in map)
                {
                    TileBase from = revert ? kv.Value : kv.Key;
                    TileBase to = revert ? kv.Key : kv.Value;
                    if (!tilemap.ContainsTile(from)) continue;
                    if (!recorded)
                    {
                        Undo.RegisterCompleteObjectUndo(tilemap, "Stage02 타일 교체");
                        recorded = true;
                        tilemapCount++;
                    }
                    tilemap.SwapTile(from, to);
                }
                if (recorded)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tilemap);
            }
        }
        MarkActiveSceneDirty();

        report.Add($"씬에서 Tilemap {tilemapCount}개의 타일을 {(revert ? "기존 타일로 되돌림" : "새 타일로 교체")}");
        string msg = string.Join("\n", report);
        Debug.Log("[타일 교체]\n" + msg);
        EditorUtility.DisplayDialog("타일 교체", msg + "\n\n확인 후 씬을 저장하세요. (Ctrl+Z로 되돌리기 가능)", "확인");
    }

    static string NewTexturePath(string oldTexture) =>
        $"{TileFolder}/{Path.GetFileNameWithoutExtension(oldTexture)}_Stage02.png";

    static string NewTileAssetPath(Tile oldTile) => $"{TileAssetFolder}/{oldTile.name}_Stage02.asset";

    // 기존 텍스처를 쓰는 Tile 에셋들 (같은 에셋 팩 폴더 안에서 찾음)
    static List<Tile> FindTilesUsing(string oldTexture)
    {
        var result = new List<Tile>();
        string packFolder = Path.GetDirectoryName(Path.GetDirectoryName(oldTexture)).Replace('\\', '/');
        foreach (string guid in AssetDatabase.FindAssets("t:Tile", new[] { packFolder }))
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GUIDToAssetPath(guid));
            if (tile != null && tile.sprite != null && AssetDatabase.GetAssetPath(tile.sprite) == oldTexture)
                result.Add(tile);
        }
        return result;
    }

    // 되돌리기용: 이미 만들어진 새 타일과 짝 맞추기
    static string CollectExistingTiles(TileSwapPair pair, Dictionary<TileBase, TileBase> map)
    {
        int count = 0;
        foreach (Tile oldTile in FindTilesUsing(pair.oldTexture))
        {
            var newTile = AssetDatabase.LoadAssetAtPath<Tile>(NewTileAssetPath(oldTile));
            if (newTile == null) continue;
            map[oldTile] = newTile;
            count++;
        }
        return $"{Path.GetFileName(pair.oldTexture)}: 되돌릴 타일 {count}종";
    }

    string BuildNewTiles(TileSwapPair pair, Dictionary<TileBase, TileBase> map)
    {
        string label = Path.GetFileName(pair.oldTexture);
        bool needNew = pair.artMode != ArtOld;   // 기존 그림 그대로면 새 그림 필요 없음
        if (!File.Exists(pair.oldTexture) || (needNew && (string.IsNullOrEmpty(pair.newTexture) || !File.Exists(pair.newTexture))))
            return $"{label}: 텍스처 파일을 찾지 못함";
        if (!(AssetImporter.GetAtPath(pair.oldTexture) is TextureImporter oldImporter))
            return $"{label}: 기존 텍스처 임포터 없음";

        // 1. 타일 그림 만들기
        Color32[] oldPx = ReadPng(pair.oldTexture, out int ow, out int oh);
        int nw = 0, nh = 0;
        Color32[] newPx = needNew ? ReadPng(pair.newTexture, out nw, out nh) : null;
        if (oldPx == null || (needNew && newPx == null)) return $"{label}: 이미지 읽기 실패";

        // 색감만 맞추기: 기존 그림(모양·벽돌 배치 그대로)을 새 그림의 밝기·색 분포에 맞춰 다시 칠함 → 이음매가 어긋나지 않음
        // 새 그림 사용: 새 그림을 기존 × TileScale 해상도로 맞춰 씀 (새 그림이 타일 격자에 맞게 그려져 있어야 함)
        int scale = pair.artMode == ArtNew ? TileScale : 1;
        int tw = ow * scale, th = oh * scale;
        Color32[] outPx = pair.artMode switch
        {
            ArtNew => Resample(newPx, nw, nh, tw, th),
            ArtRecolor => Recolor(oldPx, newPx, pair.recolorStrength),
            _ => (Color32[])oldPx.Clone(),
        };
        if (pair.artMode == ArtNew && pair.clipToOldShape)
        {
            for (int y = 0; y < th; y++)
            {
                for (int x = 0; x < tw; x++)
                {
                    byte oldA = oldPx[(y / scale) * ow + (x / scale)].a;
                    int i = y * tw + x;
                    if (oldA < outPx[i].a) outPx[i].a = oldA;
                }
            }
        }

        // 타일 안에 구워진 얼룩(어두운·붉은 그라데이션) 지우기 → 어떤 타일끼리 붙여도 밝기·색이 같아서 네모로 끊겨 보이지 않음
        // (얼룩·깊이감은 "지형 음영"이 칠해진 모양 전체를 보고 이어지게 따로 그림)
        if (pair.removeBakedShading)
            outPx = FlattenBakedShading(outPx, tw, th, Mathf.RoundToInt(s.flattenRadiusPx * scale));

        EnsureFolder(TileFolder);
        string newPath = NewTexturePath(pair.oldTexture);
        WritePng(newPath, tw, th, outPx);

        // 2. 기존 슬라이스·충돌 모양을 그대로 (크기만 × TileScale) 복사
        var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
        factory.Init();
        var oldProvider = factory.GetSpriteEditorDataProviderFromObject(oldImporter);
        oldProvider.InitSpriteEditorDataProvider();
        SpriteRect[] oldRects = oldProvider.GetSpriteRects();
        var oldPhysics = oldProvider.GetDataProvider<UnityEditor.U2D.Sprites.ISpritePhysicsOutlineDataProvider>();

        var oldSprites = new Dictionary<string, Sprite>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(pair.oldTexture))
            if (asset is Sprite sp) oldSprites[sp.name] = sp;

        var newImporter = AssetImporter.GetAtPath(newPath) as TextureImporter;
        if (newImporter == null) return $"{label}: 새 텍스처 임포트 실패";
        newImporter.textureType = TextureImporterType.Sprite;
        newImporter.spriteImportMode = SpriteImportMode.Multiple;
        newImporter.spritePixelsPerUnit = oldImporter.spritePixelsPerUnit * scale;   // 타일 1칸 = 기존과 같은 1유닛
        newImporter.alphaIsTransparency = true;
        newImporter.mipmapEnabled = false;
        newImporter.wrapMode = TextureWrapMode.Clamp;
        newImporter.filterMode = pair.artMode == ArtNew ? FilterMode.Bilinear : oldImporter.filterMode;   // 기존 그림이면 기존처럼 픽셀 선명하게
        newImporter.textureCompression = TextureImporterCompression.Uncompressed;
        newImporter.maxTextureSize = 2048;
        SetMeshAndPivot(newImporter, SpriteMeshType.FullRect);   // 타일 사이 틈 방지
        newImporter.SaveAndReimport();

        var newProvider = factory.GetSpriteEditorDataProviderFromObject(newImporter);
        newProvider.InitSpriteEditorDataProvider();
        var keepIds = new Dictionary<string, GUID>();
        foreach (SpriteRect r in newProvider.GetSpriteRects())
            keepIds[r.name] = r.spriteID;

        var newRects = new SpriteRect[oldRects.Length];
        var pairs = new List<SpriteNameFileIdPair>();
        var outlines = new List<(GUID id, List<Vector2[]> shape)>();
        for (int i = 0; i < oldRects.Length; i++)
        {
            SpriteRect o = oldRects[i];
            var r = new SpriteRect
            {
                name = o.name,
                rect = new Rect(o.rect.x * scale, o.rect.y * scale, o.rect.width * scale, o.rect.height * scale),
                alignment = o.alignment,
                pivot = o.pivot,
                border = o.border * scale,
                spriteID = keepIds.TryGetValue(o.name, out GUID id) ? id : GUID.Generate(),
            };
            newRects[i] = r;
            pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));

            // 충돌 모양: 직접 그린 모양이 있으면 그것, 없으면 자동 생성된 모양을 가져와서 × scale
            List<Vector2[]> shape = oldPhysics?.GetOutlines(o.spriteID);
            if ((shape == null || shape.Count == 0) && oldSprites.TryGetValue(o.name, out Sprite oldSprite))
                shape = GeneratedPhysicsShape(oldSprite);
            if (shape != null && shape.Count > 0)
            {
                var scaled = new List<Vector2[]>();
                foreach (Vector2[] path in shape)
                {
                    var p = new Vector2[path.Length];
                    for (int k = 0; k < path.Length; k++) p[k] = path[k] * scale;
                    scaled.Add(p);
                }
                outlines.Add((r.spriteID, scaled));
            }
        }

        newProvider.SetSpriteRects(newRects);
        newProvider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(pairs);
        var newPhysics = newProvider.GetDataProvider<UnityEditor.U2D.Sprites.ISpritePhysicsOutlineDataProvider>();
        if (newPhysics != null)
        {
            foreach (var (outlineId, shape) in outlines)
            {
                newPhysics.SetOutlines(outlineId, shape);
                newPhysics.SetTessellationDetail(outlineId, 0f);
            }
        }
        newProvider.Apply();
        newImporter.SaveAndReimport();

        var newSprites = new Dictionary<string, Sprite>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(newPath))
            if (asset is Sprite sp) newSprites[sp.name] = sp;

        // 3. 기존 Tile 에셋을 복사해서 새 스프라이트로 (충돌 종류·색·플래그 등은 그대로)
        EnsureFolder(TileAssetFolder);
        int tileCount = 0;
        foreach (Tile oldTile in FindTilesUsing(pair.oldTexture))
        {
            if (!newSprites.TryGetValue(oldTile.sprite.name, out Sprite newSprite)) continue;

            string tilePath = NewTileAssetPath(oldTile);
            var newTile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (newTile == null)
            {
                newTile = Object.Instantiate(oldTile);
                newTile.name = Path.GetFileNameWithoutExtension(tilePath);
                newTile.sprite = newSprite;
                AssetDatabase.CreateAsset(newTile, tilePath);
            }
            else
            {
                EditorUtility.CopySerialized(oldTile, newTile);   // GUID는 유지 (이미 칠한 곳 연결 유지)
                newTile.name = Path.GetFileNameWithoutExtension(tilePath);
                newTile.sprite = newSprite;
                EditorUtility.SetDirty(newTile);
            }
            map[oldTile] = newTile;
            tileCount++;
        }
        AssetDatabase.SaveAssets();

        return $"{label}: 스프라이트 {newRects.Length}개, 충돌 모양 {outlines.Count}개 복사, 타일 {tileCount}종 → {newPath}";
    }

    // 자동 생성된 충돌 모양(유닛, 피벗 기준) → 스프라이트 편집기 좌표(픽셀, 영역 중심 기준)
    static List<Vector2[]> GeneratedPhysicsShape(Sprite sprite)
    {
        var result = new List<Vector2[]>();
        int count = sprite.GetPhysicsShapeCount();
        var points = new List<Vector2>();
        Vector2 pivotFromCenter = sprite.pivot - sprite.rect.size * 0.5f;
        for (int i = 0; i < count; i++)
        {
            points.Clear();
            sprite.GetPhysicsShape(i, points);
            var path = new Vector2[points.Count];
            for (int k = 0; k < points.Count; k++)
                path[k] = points[k] * sprite.pixelsPerUnit + pivotFromCenter;
            result.Add(path);
        }
        return result;
    }

    // 원본 팔레트를 복사해서 새 타일로 바꾼 팔레트 만들기
    static string BuildPalette(Dictionary<TileBase, TileBase> map)
    {
        Settings settings = LoadSettings();
        string src = settings.paletteSourcePath;
        if (string.IsNullOrEmpty(src) || AssetDatabase.LoadAssetAtPath<GameObject>(src) == null)
            return "팔레트: 복사할 팔레트가 없어 건너뜀";

        string dst = $"{TileFolder}/{Path.GetFileNameWithoutExtension(src)} Stage02.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(dst) == null && !AssetDatabase.CopyAsset(src, dst))
            return "팔레트: 복사 실패";

        GameObject contents = PrefabUtility.LoadPrefabContents(dst);
        int swapped = 0;
        foreach (Tilemap tilemap in contents.GetComponentsInChildren<Tilemap>(true))
        {
            // 원본 팔레트에서 다시 시작하는 게 아니라 복사본을 갱신하므로, 기존/새 어느 쪽이 있어도 새 타일로
            foreach (var kv in map)
            {
                if (!tilemap.ContainsTile(kv.Key)) continue;
                tilemap.SwapTile(kv.Key, kv.Value);
                swapped++;
            }
        }
        PrefabUtility.SaveAsPrefabAsset(contents, dst);
        PrefabUtility.UnloadPrefabContents(contents);
        return $"팔레트: {dst} (타일 {swapped}종 교체) — Tile Palette 창에서 이 팔레트를 골라 이어서 칠하면 됨";
    }

    static Color32[] ReadPng(string path, out int w, out int h)
    {
        w = h = 0;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(File.ReadAllBytes(path)))
        {
            DestroyImmediate(tex);
            return null;
        }
        w = tex.width;
        h = tex.height;
        Color32[] px = tex.GetPixels32();
        DestroyImmediate(tex);
        return px;
    }

    // 알파를 곱한 상태로 이중선형 보간 (투명한 곳 색이 가장자리로 번지지 않게)
    static Color32[] Resample(Color32[] src, int sw, int sh, int dw, int dh)
    {
        var dst = new Color32[dw * dh];
        float sx = (float)sw / dw, sy = (float)sh / dh;
        for (int y = 0; y < dh; y++)
        {
            float fy = Mathf.Clamp((y + 0.5f) * sy - 0.5f, 0f, sh - 1);
            int y0 = (int)fy, y1 = Mathf.Min(y0 + 1, sh - 1);
            float ty = fy - y0;
            for (int x = 0; x < dw; x++)
            {
                float fx = Mathf.Clamp((x + 0.5f) * sx - 0.5f, 0f, sw - 1);
                int x0 = (int)fx, x1 = Mathf.Min(x0 + 1, sw - 1);
                float tx = fx - x0;

                Vector4 c = Premul(src[y0 * sw + x0]) * ((1 - tx) * (1 - ty))
                          + Premul(src[y0 * sw + x1]) * (tx * (1 - ty))
                          + Premul(src[y1 * sw + x0]) * ((1 - tx) * ty)
                          + Premul(src[y1 * sw + x1]) * (tx * ty);
                float a = c.w;
                dst[y * dw + x] = a <= 0.001f
                    ? new Color32(0, 0, 0, 0)
                    : new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(c.x / a), 0, 255),
                                  (byte)Mathf.Clamp(Mathf.RoundToInt(c.y / a), 0, 255),
                                  (byte)Mathf.Clamp(Mathf.RoundToInt(c.z / a), 0, 255),
                                  (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
            }
        }
        return dst;
    }

    // 기존 그림의 밝기·색 분포를 새 그림에 맞춤 (모양·알파·픽셀 위치는 그대로)
    // - 밝기: 히스토그램 매칭 (기존 밝기 순위 → 새 그림에서 같은 순위의 밝기)
    // - 색: 회색에서 벗어난 정도(채도)의 평균·크기를 새 그림에 맞춤 (기존 붉은 얼룩 → 새 그림의 무채색 계열로)
    static Color32[] Recolor(Color32[] oldPx, Color32[] newPx, float strength)
    {
        static float Luma(Color32 c) => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;

        void Stats(Color32[] px, int[] hist, out Vector3 chromaMean, out float chromaSize)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (Color32 c in px)
            {
                if (c.a < 200) continue;
                float l = Luma(c);
                hist[Mathf.Clamp(Mathf.RoundToInt(l), 0, 255)]++;
                sum += new Vector3(c.r - l, c.g - l, c.b - l);
                n++;
            }
            chromaMean = n > 0 ? sum / n : Vector3.zero;
            double sq = 0;
            foreach (Color32 c in px)
            {
                if (c.a < 200) continue;
                float l = Luma(c);
                sq += (new Vector3(c.r - l, c.g - l, c.b - l) - chromaMean).sqrMagnitude;
            }
            chromaSize = n > 0 ? Mathf.Sqrt((float)(sq / n)) : 0f;
        }

        var oldHist = new int[256];
        var newHist = new int[256];
        Stats(oldPx, oldHist, out Vector3 oldMean, out float oldSize);
        Stats(newPx, newHist, out Vector3 newMean, out float newSize);
        float chromaScale = oldSize > 0.001f ? newSize / oldSize : 1f;

        // 밝기 대응표
        var lut = new float[256];
        long oldTotal = 0, newTotal = 0;
        foreach (int v in oldHist) oldTotal += v;
        foreach (int v in newHist) newTotal += v;
        long oldCum = 0, newCum = 0;
        int j = 0;
        for (int i = 0; i < 256; i++)
        {
            oldCum += oldHist[i];
            double target = oldTotal > 0 ? (double)oldCum / oldTotal : 0;
            while (j < 255 && newTotal > 0 && (double)(newCum + newHist[j]) / newTotal < target)
                newCum += newHist[j++];
            lut[i] = j;
        }

        var result = new Color32[oldPx.Length];
        for (int i = 0; i < oldPx.Length; i++)
        {
            Color32 c = oldPx[i];
            if (c.a == 0)
            {
                result[i] = c;
                continue;
            }
            float l = Luma(c);
            float l2 = Mathf.Lerp(lut[Mathf.Clamp((int)l, 0, 254)], lut[Mathf.Clamp((int)l + 1, 0, 255)], l - Mathf.Floor(l));
            Vector3 chroma = new Vector3(c.r - l, c.g - l, c.b - l);
            Vector3 chroma2 = (chroma - oldMean) * chromaScale + newMean;
            Vector3 rgb = new Vector3(l2, l2, l2) + chroma2;
            Vector3 orig = new Vector3(c.r, c.g, c.b);
            rgb = Vector3.Lerp(orig, rgb, strength);
            result[i] = new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(rgb.x), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(rgb.y), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(rgb.z), 0, 255),
                c.a);
        }
        return result;
    }

    static Vector4 Premul(Color32 c)
    {
        float a = c.a / 255f;
        return new Vector4(c.r * a, c.g * a, c.b * a, a);
    }

    // 타일 시트에서 큰 밝기·색 덩어리(구워진 얼룩)를 지움. 벽돌·줄눈처럼 작은 무늬는 남김
    // 불투명한 부분만 보고 흐린 "동네 평균색"을 구한 뒤, 그 평균이 시트 전체의 밝은 벽돌 색이 되도록 픽셀마다 채널별로 보정
    static Color32[] FlattenBakedShading(Color32[] px, int w, int h, int radius)
    {
        int n = w * h;
        var weight = new float[n];
        var r = new float[n];
        var g = new float[n];
        var b = new float[n];
        for (int i = 0; i < n; i++)
        {
            float a = px[i].a >= 200 ? 1f : 0f;   // 반투명 가장자리는 평균에서 제외
            weight[i] = a;
            r[i] = px[i].r * a;
            g[i] = px[i].g * a;
            b[i] = px[i].b * a;
        }
        float[] bw = BlurMasked(weight, w, h, radius);
        float[] br = BlurMasked(r, w, h, radius);
        float[] bg = BlurMasked(g, w, h, radius);
        float[] bb = BlurMasked(b, w, h, radius);

        // 목표색: 동네 평균 밝기가 상위 절반인 곳(얼룩 없는 벽돌)의 평균
        var lum = new List<float>();
        for (int i = 0; i < n; i++)
            if (weight[i] > 0f && bw[i] > 0.2f)
                lum.Add((br[i] * 0.299f + bg[i] * 0.587f + bb[i] * 0.114f) / bw[i]);
        if (lum.Count == 0) return px;
        lum.Sort();
        float median = lum[lum.Count / 2];
        double tr = 0, tg = 0, tb = 0;
        int count = 0;
        for (int i = 0; i < n; i++)
        {
            if (weight[i] <= 0f || bw[i] <= 0.2f) continue;
            float l = (br[i] * 0.299f + bg[i] * 0.587f + bb[i] * 0.114f) / bw[i];
            if (l < median) continue;
            tr += br[i] / bw[i];
            tg += bg[i] / bw[i];
            tb += bb[i] / bw[i];
            count++;
        }
        float targetR = (float)(tr / count), targetG = (float)(tg / count), targetB = (float)(tb / count);

        var result = new Color32[n];
        for (int i = 0; i < n; i++)
        {
            Color32 c = px[i];
            if (c.a == 0 || bw[i] <= 0.05f)
            {
                result[i] = c;
                continue;
            }
            float mr = Mathf.Max(1f, br[i] / bw[i]), mg = Mathf.Max(1f, bg[i] / bw[i]), mb = Mathf.Max(1f, bb[i] / bw[i]);
            result[i] = new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * Mathf.Clamp(targetR / mr, 0.85f, 3f)), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * Mathf.Clamp(targetG / mg, 0.85f, 3f)), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * Mathf.Clamp(targetB / mb, 0.85f, 3f)), 0, 255),
                c.a);
        }
        return result;
    }

    // 박스 블러 3번 (가로·세로, 경계는 잘림)
    static float[] BlurMasked(float[] src, int w, int h, int r)
    {
        float[] a = (float[])src.Clone();
        var tmp = new float[w * h];
        for (int pass = 0; pass < 3; pass++)
        {
            BoxBlurClamp(a, tmp, w, h, r, true);
            BoxBlurClamp(tmp, a, w, h, r, false);
        }
        return a;
    }

    static void BoxBlurClamp(float[] src, float[] dst, int w, int h, int r, bool horizontal)
    {
        int lines = horizontal ? h : w, len = horizontal ? w : h;
        for (int line = 0; line < lines; line++)
        {
            int Index(int k) => horizontal ? line * w + k : k * w + line;
            float sum = 0f;
            for (int k = 0; k <= Mathf.Min(r, len - 1); k++) sum += src[Index(k)];
            for (int k = 0; k < len; k++)
            {
                dst[Index(k)] = sum / (r * 2 + 1);
                int add = k + r + 1, remove = k - r;
                if (add < len) sum += src[Index(add)];
                if (remove >= 0) sum -= src[Index(remove)];
            }
        }
    }

    // ───────────────────────── 지형 음영 ─────────────────────────
    // 칠해진 지형 모양 전체를 보고, 가장자리에서 안쪽으로 들어갈수록 어둡게 + 얼룩을 섞은 그림을 Tilemap 위에 한 장으로 덮음
    // 타일 단위가 아니라 모양 단위라서 칸 경계에서 끊기지 않음. Tilemap의 자식(TerrainShade)이라 같이 움직임

    const string ShadeName = "TerrainShade";
    const string ShadeFolder = GeneratedFolder + "/TerrainShade";

    void BuildTerrainShades(bool remove)
    {
        SaveSettings();
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(remove ? "Stage02 지형 음영 지우기" : "Stage02 지형 음영");
        var excludes = new List<string>();
        foreach (string word in s.shadeExclude.Split(','))
            if (!string.IsNullOrWhiteSpace(word)) excludes.Add(word.Trim());

        var tilemaps = new List<Tilemap>();
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            tilemaps.AddRange(root.GetComponentsInChildren<Tilemap>(true));

        int made = 0, removed = 0;
        try
        {
            for (int t = 0; t < tilemaps.Count; t++)
            {
                Tilemap tm = tilemaps[t];
                Transform old = tm.transform.Find(ShadeName);
                if (old != null)
                {
                    Undo.DestroyObjectImmediate(old.gameObject);
                    removed++;
                }
                if (remove) continue;
                if (excludes.Exists(word => tm.name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                if (!tm.TryGetComponent(out TilemapRenderer tr)) continue;

                EditorUtility.DisplayProgressBar("지형 음영", tm.name, (float)t / tilemaps.Count);
                if (BuildShade(tm, tr)) made++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        MarkActiveSceneDirty();
        Debug.Log(remove ? $"[지형 음영] {removed}개 지움" : $"[지형 음영] Tilemap {made}개에 음영 생성 (제외: {s.shadeExclude})");
    }

    bool BuildShade(Tilemap tm, TilemapRenderer tr)
    {
        BoundsInt b = tm.cellBounds;
        const int pad = 1;
        int cw = b.size.x + pad * 2, ch = b.size.y + pad * 2;
        if (b.size.x <= 0 || b.size.y <= 0) return false;

        int R = Mathf.Clamp(s.shadePxPerCell, 2, 32);
        int W = cw * R, H = ch * R;
        if (W > 8192 || H > 8192) return false;

        var cellFilled = new bool[cw * ch];
        bool any = false;
        for (int y = 0; y < b.size.y; y++)
            for (int x = 0; x < b.size.x; x++)
                if (tm.HasTile(new Vector3Int(b.xMin + x, b.yMin + y, b.zMin)))
                    any = cellFilled[(y + pad) * cw + (x + pad)] = true;
        if (!any) return false;

        // 픽셀 단위 거리 (빈 칸까지, 3-4 챔퍼 거리)
        var d = new int[W * H];
        const int Inf = 1 << 28;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                d[y * W + x] = cellFilled[(y / R) * cw + (x / R)] ? Inf : 0;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (d[i] == 0) continue;
                int v = d[i];
                if (x > 0) v = Mathf.Min(v, d[i - 1] + 3);
                if (y > 0)
                {
                    v = Mathf.Min(v, d[i - W] + 3);
                    if (x > 0) v = Mathf.Min(v, d[i - W - 1] + 4);
                    if (x < W - 1) v = Mathf.Min(v, d[i - W + 1] + 4);
                }
                d[i] = v;
            }
        for (int y = H - 1; y >= 0; y--)
            for (int x = W - 1; x >= 0; x--)
            {
                int i = y * W + x;
                if (d[i] == 0) continue;
                int v = d[i];
                if (x < W - 1) v = Mathf.Min(v, d[i + 1] + 3);
                if (y < H - 1)
                {
                    v = Mathf.Min(v, d[i + W] + 3);
                    if (x < W - 1) v = Mathf.Min(v, d[i + W + 1] + 4);
                    if (x > 0) v = Mathf.Min(v, d[i + W - 1] + 4);
                }
                d[i] = v;
            }

        // 위치별 얼룩 (월드 좌표 기준이라 옆 Tilemap과도 자연스럽게 이어짐)
        Vector3 origin = tm.CellToWorld(new Vector3Int(b.xMin - pad, b.yMin - pad, b.zMin));
        Vector3 cell = tm.layoutGrid != null ? tm.layoutGrid.cellSize : Vector3.one;
        float depth = Mathf.Max(0.6f, s.shadeDepth);
        float noiseScale = Mathf.Max(0.5f, s.shadeNoiseScale);
        var px = new Color32[W * H];
        byte gray = 8;
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (d[i] == 0) continue;
                float dist = d[i] / 3f / R;   // 칸 단위
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, depth, dist));
                float wx = origin.x + (x + 0.5f) / R * cell.x, wy = origin.y + (y + 0.5f) / R * cell.y;
                float noise = Fbm(wx / noiseScale + 311.7f, wy / noiseScale + 127.3f);
                float blot = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.7f, noise));
                float a = s.shadeMaxAlpha * t * Mathf.Lerp(1f, 0.35f + blot, s.shadeNoise);
                px[i] = new Color32(gray, gray, gray, (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
            }
        }

        // 저장 (씬 안 경로로 파일 이름을 정해서 다시 만들면 같은 파일을 덮어씀)
        EnsureFolder(ShadeFolder);
        string file = $"{ShadeFolder}/{SafeName(EditorSceneManager.GetActiveScene().name + "_" + HierarchyPath(tm.transform))}.png";
        WritePng(file, W, H, px);
        var importer = AssetImporter.GetAtPath(file) as TextureImporter;
        if (importer == null) return false;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = R / Mathf.Max(0.01f, cell.x);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 8192;
        SetMeshAndPivot(importer, SpriteMeshType.FullRect);
        importer.SaveAndReimport();
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(file);
        if (sprite == null) return false;

        var go = new GameObject(ShadeName);
        go.layer = tm.gameObject.layer;
        go.transform.SetParent(tm.transform, false);
        go.transform.localPosition = tm.CellToLocalInterpolated(new Vector3(b.xMin - pad + cw * 0.5f, b.yMin - pad + ch * 0.5f, b.zMin));
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = tr.sharedMaterial;
        sr.sortingLayerID = tr.sortingLayerID;
        sr.sortingOrder = tr.sortingOrder + 1;
        sr.maskInteraction = tr.maskInteraction;
        Undo.RegisterCreatedObjectUndo(go, "Stage02 지형 음영");
        return true;
    }

    static string HierarchyPath(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent)
            path = p.name + "_" + path;
        return path;
    }

    static string SafeName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name.Replace(' ', '_');
    }

    // ───────────────────────── 지우기 / 되돌리기 ─────────────────────────

    void RemoveExtras()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Stage02 장식·오버레이 지우기");
        DestroyInScene(DecorRootName);
        DestroyInScene(OverlayName);
        MarkActiveSceneDirty();
        Debug.Log("[배경 꾸미기] 장식·오버레이를 지웠습니다.");
    }

    void RevertToTilemap()
    {
        GameObject backup = FindInScene(BackupName);
        if (backup == null)
        {
            EditorUtility.DisplayDialog("배경 꾸미기",
                $"씬에서 '{BackupName}'를 찾지 못했습니다.\n백업 프리팹({BackupPrefabPath})을 씬에 직접 끌어다 놓아도 됩니다.", "확인");
            return;
        }
        if (!EditorUtility.DisplayDialog("배경 꾸미기", "배경 스프라이트·오버레이·장식을 지우고 기존 타일맵으로 되돌릴까요?\n(Ctrl+Z로 취소 가능)", "되돌리기", "취소"))
            return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Stage02 타일맵으로 되돌리기");
        DestroyInScene(DecorRootName);
        DestroyInScene(OverlayName);
        DestroyInScene(BgName);
        Undo.RecordObject(backup, "Stage02 타일맵으로 되돌리기");
        backup.name = TilemapName;
        backup.SetActive(true);
        MarkActiveSceneDirty();
        Debug.Log("[배경 꾸미기] 기존 BGTilemap으로 되돌렸습니다.");
    }

    // ───────────────────────── 공용 ─────────────────────────

    // 반복용 바탕 스프라이트 임포트 설정 (이미지 한 장 = repeatWorldSize 유닛)
    static Sprite PrepareTiledSprite(string path, float repeatWorldSize)
    {
        if (string.IsNullOrEmpty(path) || !(AssetImporter.GetAtPath(path) is TextureImporter importer)) return null;

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        importer.GetSourceTextureWidthAndHeight(out int width, out _);
        if (width <= 0 && tex != null) width = tex.width;
        float ppu = width / Mathf.Max(0.01f, repeatWorldSize);

        bool changed = importer.textureType != TextureImporterType.Sprite
                       || importer.spriteImportMode != SpriteImportMode.Single
                       || importer.wrapMode != TextureWrapMode.Repeat
                       || !Mathf.Approximately(importer.spritePixelsPerUnit, ppu);
        if (changed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Repeat;       // 반복 경계에서 반대쪽 픽셀과 섞이도록
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;   // 1254px은 4의 배수가 아니라 압축 시 품질 저하
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = ppu;
            SetMeshAndPivot(importer, SpriteMeshType.FullRect);   // Tiled 모드는 Full Rect 필요
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void SetMeshAndPivot(TextureImporter importer, SpriteMeshType meshType)
    {
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = meshType;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
    }

    static void CopySorting(SpriteRenderer from, SpriteRenderer to, int orderOffset)
    {
        to.sharedMaterial = from.sharedMaterial;
        to.sortingLayerID = from.sortingLayerID;
        to.sortingOrder = from.sortingOrder + orderOffset;
        to.maskInteraction = from.maskInteraction;
    }

    static void WritePng(string path, int width, int height, Color32[] pixels)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    static void DestroyInScene(string objectName)
    {
        GameObject go = FindInScene(objectName);
        if (go != null)
            Undo.DestroyObjectImmediate(go);
    }

    static void MarkActiveSceneDirty() => EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

    // 비활성 오브젝트까지 포함해서 열린 씬에서 이름으로 찾기
    static GameObject FindInScene(string objectName)
    {
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == objectName)
                    return t.gameObject;
        return null;
    }

    static float Range(Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

    // top을 bottom 위에 일반 알파 합성
    static Color AlphaOver(Color top, Color bottom)
    {
        float a = top.a + bottom.a * (1f - top.a);
        if (a <= 0f) return new Color(0f, 0f, 0f, 0f);
        Color c = (top * top.a + bottom * (bottom.a * (1f - top.a))) / a;
        c.a = a;
        return c;
    }

    // 여러 겹 Perlin 노이즈 (0~1)
    static float Fbm(float x, float y)
    {
        float sum = 0f, amp = 0.5f, norm = 0f;
        for (int i = 0; i < 4; i++)
        {
            sum += Mathf.PerlinNoise(x, y) * amp;
            norm += amp;
            x = x * 2.03f + 17.1f;
            y = y * 2.03f + 31.7f;
            amp *= 0.5f;
        }
        return sum / norm;
    }
}
