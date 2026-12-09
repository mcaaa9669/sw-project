using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Cainos.InteractivePixelWater;

// Stage02 2-3 하부(UNDER) 재설계안 적용 — 메뉴: Tools > Stage02 > 2-3 Under 재설계 적용 (Stage02_YE)
//
// 설계안(Stage02 2-3 under 재설계안.pdf) 기준. 1칸 = 1유닛, 방 안쪽 x36~55, y -40~-20
//   지형: 왼쪽 아래 작은 지형(x38~41, y-37~-35) + 독 수조 벽(x50, x53 / y-40~-30)
//   입구 중력 포털 (37.1, -39.2) → 선반 밑 포털 (36.8, -32.7) 이동 + 중력 반전 (Flip, F)  ※ GravitySwitch 프리팹은 만들어 두기만 함
//   현실 포털  (44.7, 천장)  → (40.8, -24.4)  현실 전용, 중력 Normal (F)
//   영혼 포털  (50.3, 천장)  → (47.6, -39.2)  영혼 전용(영혼일 때만 보임), 중력 Normal (F)
//   레이저 1 (x52.8) · 레이저 2 (x40.35) 천장에 세로로, DeathType laser (시체가 물리로 떨어짐)
//   독 수조 x51~53, 수위 -31 → 배수 레버(영혼 전용, 48.9)로 -40까지 (현실 복귀 후 내려감)
//   수조 바닥 W(WeightButton) → P1(Moving Platform 1) 왕복 시작 (-20 ↔ -25.5, PingPong, speed 2, 대기 0.5초)
//   리스폰 (24.5, -39.19) — 2-2 독 밑 구멍(x23~26) 바로 아래
//   히든 출구: P1 맨 위(x37~39, y-22~-19.5)에 닿으면 2-3 Entry Checkpoint로 자동 순간이동 (AutoTeleportZone)
// 기존 퍼즐 오브젝트(이동 발판 0·2, 포털 2개, 레버, 오른쪽 벽 가시, 2-3 Soul Ground)는 지우지 않고 비활성화만 함.
// 다시 실행해도 됨: 새로 만든 오브젝트 묶음(2-3 Under Redesign)은 지우고 다시 만듦.
public static class Stage02_23UnderRedesign
{
    const string YeScenePath = "Assets/Scenes/Test/Stage02_YE.unity";
    const string StagesScenePath = "Assets/Scenes/Stages/Stage02.unity";
    // 각 메뉴가 작업할 씬 (기본 Stage02_YE, "Stages/Stage02로 옮기기" 메뉴 실행 중에만 Stages/Stage02)
    static string ScenePath = YeScenePath;
    const string GravitySwitchPath = "Assets/Prefabs/Objects/GravitySwitch.prefab";
    const string PortalPath = "Assets/Prefabs/Objects/Portal.prefab";
    const string PoisonPath = "Assets/Prefabs/Gimmicks/Poison.prefab";
    const string ButtonPath = "Assets/Prefabs/Gimmicks/Button.prefab";
    const string SpiritLeverPath = "Assets/Prefabs/Gimmicks/Lever_Stage02_Spirit.prefab";
    const string LaserPath = "Assets/Prefabs/Gimmicks/Laser_Resizable.prefab";
    const string RespawnPath = "Assets/Prefabs/Gimmicks/RespawnPoint_Stage02.prefab";

    const string UnderRootName = "2-3 Under";
    const string GroupName = "2-3 Under Redesign";

    // 방 범위 (기존 오브젝트를 이름으로 찾을 때 다른 구역 것을 건드리지 않게)
    static readonly Rect Room = new Rect(30f, -45f, 30f, 30f);

    // 천장(-20)에 거꾸로 선 플레이어 높이에 맞춘 천장 장치 y
    const float CeilingDeviceY = -20.7f;

    [MenuItem("Tools/Stage02/2-3 Under 재설계 적용 (Stage02_YE)")]
    static void Apply()
    {
        if (!EditorUtility.DisplayDialog("2-3 Under 재설계 적용",
                "Stage02_YE 씬의 2-3 하부를 재설계안대로 바꾸고 씬을 저장합니다.\n" +
                "기존 퍼즐 오브젝트는 비활성화만 합니다. 계속할까요?", "적용", "취소"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        if (ApplyCore(scene) == null) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[2-3 Under] 재설계 적용 완료 (Stage02_YE 저장됨)");
    }

    // 재설계 본체: 만든 오브젝트 묶음(group)을 돌려줌. 실패하면 null
    static Transform ApplyCore(Scene scene)
    {
        Transform under = FindRoot(scene, UnderRootName);
        if (under == null)
        {
            Debug.LogError($"[2-3 Under] '{UnderRootName}' 오브젝트를 찾지 못했습니다.");
            return null;
        }

        CreateGravitySwitchPrefab();

        DisableOldPuzzle(scene, under);
        EditTerrain(under);

        // 새 오브젝트 묶음 (다시 실행하면 새로 만듦)
        Transform old = under.Find(GroupName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var group = new GameObject(GroupName).transform;
        group.SetParent(under, false);

        // 리스폰 · 중력 장치
        Spawn(RespawnPath, group, "2-3 Under Respawn", new Vector2(24.5f, -39.19f));
        SetupGravityPortals(group);

        // 포털
        Transform realArrival = Marker(group, "Real Portal Arrival", new Vector2(40.8f, -24.4f));
        Transform soulArrival = Marker(group, "Soul Portal Arrival", new Vector2(47.6f, -39.2f));
        SetupPortal(Spawn(PortalPath, group, "Real Portal", new Vector2(44.7f, CeilingDeviceY)),
            realArrival, allowAlive: true, allowSoul: false);
        GameObject soulPortal = Spawn(PortalPath, group, "Soul Portal", new Vector2(50.3f, CeilingDeviceY));
        SetupPortal(soulPortal, soulArrival, allowAlive: false, allowSoul: true);
        if (soulPortal.GetComponent<WorldObject>() == null)
            soulPortal.AddComponent<WorldObject>();      // 기본값 SpiritOnly: 영혼일 때만 보이고 작동

        // 천장 레이저 (오른쪽 가장자리 40.52 → 레이저 2에서 죽으면 시체가 x40.25~41.34에 떨어짐)
        SetupLaser(Spawn(LaserPath, group, "Laser 1", new Vector2(52.8f, CeilingDeviceY)));
        SetupLaser(Spawn(LaserPath, group, "Laser 2", new Vector2(40.35f, CeilingDeviceY)));

        // 독 수조 + 배수 레버 + W
        PoisonLower poison = SetupPoisonTank(group);
        GameObject lever = Spawn(SpiritLeverPath, group, "2-3 Drain Lever (Soul)", new Vector2(48.9f, -40f));
        Lever leverComp = lever.GetComponent<Lever>();
        ClearPersistent(leverComp.onActivated);
        UnityEventTools.AddPersistentListener(leverComp.onActivated, poison.Lower);
        SetBool(leverComp, "soulOnly", true);
        RecordAll(lever);

        MovingPlatform p1 = SetupP1(under);
        SetupWeightButton(group, p1);

        SetupHiddenExit(scene, group);
        FixUnderGroundCollision(under);
        SetupFollowCamera(scene, group);      // 묶음을 새로 만들면 카메라도 같이 사라지므로 다시 만듦
        return group;
    }

    // 2-3 UnderGround: 트리거면 바닥을 뚫고 떨어지므로 단단한 Ground 레이어로. P1도 Ground 레이어로
    static void FixUnderGroundCollision(Transform under)
    {
        int ground = LayerMask.NameToLayer("Ground");
        foreach (string path in new[] { "Grid/2-3 UnderGround", "Grid/Moving F/Moving Platform 1" })
        {
            Transform t = under.Find(path);
            if (t == null) continue;
            Undo.RecordObject(t.gameObject, "2-3 Under collision");
            if (ground >= 0) t.gameObject.layer = ground;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            if (t.TryGetComponent(out TilemapCollider2D col))
            {
                Undo.RecordObject(col, "2-3 Under collision");
                col.isTrigger = false;
            }
        }
    }

    // ===== Stages/Stage02로 옮기기 =====
    // Stage02_YE에서 한 2-3 하부 작업 전체를 Stages/Stage02 씬에 같은 방식으로 다시 만듦
    // (씬 사이 복사는 연결이 끊기므로, 대상 씬 안에서 오브젝트를 새로 만들고 이벤트·참조를 그 씬 것으로 연결)
    //   재설계(지형·포털·레이저·수조·레버·W·P1) + 입구 중력 포털 + 히든 출구 + 2-2 독 밑 통로 + 임시 카메라
    [MenuItem("Tools/Stage02/[Stages] 2-3 Under 전체를 Stages/Stage02로 옮기기", false, 0)]
    static void MoveToStagesStage02()
    {
        if (!EditorUtility.DisplayDialog("2-3 Under → Stages/Stage02",
                "Stage02_YE에서 한 2-3 하부 작업을 Assets/Scenes/Stages/Stage02.unity에 적용하고 저장합니다.\n" +
                "기존 2-3 하부 퍼즐 오브젝트는 비활성화만 합니다. 계속할까요?", "적용", "취소"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        ScenePath = StagesScenePath;
        try
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Transform group = ApplyCore(scene);
            if (group == null) return;
            bool passage = Open22HiddenPassageCore(scene);
            bool camera = group.Find(FollowCameraName) != null;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[2-3 Under] Stages/Stage02 적용 완료 (2-2 통로 {(passage ? "O" : "X")}, 임시 카메라 {(camera ? "O" : "X")})");
        }
        finally
        {
            ScenePath = YeScenePath;
        }
    }

    // ===== 중력 장치 프리팹 =====

    // Portal.prefab 복제 → Animator·TeleportPortal 제거, 스프라이트 비움, GravityFlipper Flip / F
    static GameObject CreateGravitySwitchPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(GravitySwitchPath);
        if (existing != null) return existing;

        var portal = AssetDatabase.LoadAssetAtPath<GameObject>(PortalPath);
        GameObject temp = Object.Instantiate(portal);
        temp.name = "GravitySwitch";
        temp.transform.position = Vector3.zero;

        Object.DestroyImmediate(temp.GetComponent<TeleportPortal>());
        Object.DestroyImmediate(temp.GetComponent<Animator>());
        // 이미지: 새 이미지가 오기 전까지 Portal 이미지를 임시로 그대로 씀 (정지 이미지, Animator는 뺌)

        var col = temp.GetComponent<CapsuleCollider2D>();
        col.isTrigger = true;

        var so = new SerializedObject(temp.GetComponent<GravityFlipper>());
        so.FindProperty("mode").intValue = 1;                  // Flip
        so.FindProperty("applyOnTrigger").boolValue = true;
        so.FindProperty("activationKey").intValue = (int)Key.F;
        so.FindProperty("cooldown").floatValue = 0.3f;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, GravitySwitchPath);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    // ===== 기존 퍼즐 정리 =====

    static void DisableOldPuzzle(Scene scene, Transform under)
    {
        Deactivate(under.Find("Grid/Moving T/Moving Platform 0"));   // 수조 자리에 있던 이동 발판
        Deactivate(under.Find("Grid/Moving T/Moving Platform 2"));
        Deactivate(under.Find("Grid/2-3 Soul Ground"));

        foreach (string rootName in new[] { "Portals", "Lever_Stage02", "Spilkes" })
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == rootName && Room.Contains((Vector2)root.transform.position))
                    Deactivate(root.transform);
            // Stages/Stage02에서는 2-3 Under 아래에 들어 있음
            foreach (Transform child in under)
                if (child.name == rootName && Room.Contains((Vector2)child.transform.position))
                    Deactivate(child);
        }

        // 2-3 Under 바로 아래의 예전 리스폰(새 리스폰은 묶음 안에 따로 만듦)
        foreach (Transform child in under)
            if (child.name != GroupName && child.GetComponent<RespawnPoint>() != null)
                Deactivate(child);
    }

    static void Deactivate(Transform t)
    {
        if (t == null || !t.gameObject.activeSelf) return;
        Undo.RecordObject(t.gameObject, "Disable old 2-3 puzzle");
        t.gameObject.SetActive(false);
        PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
    }

    // ===== 지형 =====

    static void EditTerrain(Transform under)
    {
        Transform groundT = under.Find("Grid/2-3 UnderGround");
        Tilemap tilemap = groundT != null ? groundT.GetComponent<Tilemap>() : null;
        if (tilemap == null)
        {
            Debug.LogError("[2-3 Under] 2-3 UnderGround 타일맵을 찾지 못했습니다.");
            return;
        }
        Undo.RecordObject(tilemap, "2-3 Under terrain");

        TileBase fallback = tilemap.GetTile(new Vector3Int(44, -30, 0));

        // 왼쪽 아래 작은 지형 (develop 브랜치 Stage02와 같은 타일)
        SetTile(tilemap, 38, -36, "914da9e53a95c454b87419cc58e9a933", fallback);
        SetTile(tilemap, 38, -37, "5ece606a70bd1364eb5bb538c7cf18d2", fallback);
        SetTile(tilemap, 39, -37, "239356b3d6175e94bb2d906d277ad349", fallback);
        SetTile(tilemap, 40, -37, "c4ea3b1a29631a442bd7e2a5fb172411", fallback);

        // 독 수조 벽: x50, x53 칸, 바닥(-40)부터 윗면 -30까지. 안쪽 폭 2칸(x51~53)
        TileBase wallTop = Or(tilemap.GetTile(new Vector3Int(44, -28, 0)), fallback);
        TileBase wallBody = fallback;
        foreach (int x in new[] { 50, 53 })
            for (int y = -40; y <= -31; y++)
                tilemap.SetTile(new Vector3Int(x, y, 0), y == -31 ? wallTop : wallBody);
    }

    static void SetTile(Tilemap tilemap, int x, int y, string tileGuid, TileBase fallback)
    {
        string path = AssetDatabase.GUIDToAssetPath(tileGuid);
        TileBase tile = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<TileBase>(path);
        tilemap.SetTile(new Vector3Int(x, y, 0), tile != null ? tile : fallback);
    }

    // ===== 장치 =====

    static void SetupPortal(GameObject portal, Transform destination, bool allowAlive, bool allowSoul, int gravityMode = 2)
    {
        var tp = new SerializedObject(portal.GetComponent<TeleportPortal>());
        tp.FindProperty("destination").objectReferenceValue = destination;
        tp.FindProperty("arriveOffset").vector2Value = Vector2.zero;
        tp.FindProperty("velocityMode").intValue = 1;         // Zero
        tp.FindProperty("allowAlive").boolValue = allowAlive;
        tp.FindProperty("allowSoul").boolValue = allowSoul;
        tp.ApplyModifiedPropertiesWithoutUndo();

        var gf = new SerializedObject(portal.GetComponent<GravityFlipper>());
        gf.FindProperty("mode").intValue = gravityMode;       // 2 Normal: 이동하면서 중력 원래대로 / 1 Flip: 반전
        gf.FindProperty("applyOnTrigger").boolValue = true;
        gf.FindProperty("activationKey").intValue = (int)Key.F;
        gf.FindProperty("cooldown").floatValue = 0.3f;
        gf.ApplyModifiedPropertiesWithoutUndo();
        RecordAll(portal);
    }

    // 천장에서 아래로 1.4칸 늘어진 세로 레이저 (-20 ~ -21.4)
    static void SetupLaser(GameObject laser)
    {
        laser.transform.rotation = Quaternion.Euler(0f, 0f, 90f);

        var beam = laser.GetComponent<ResizablePurpleLaser>();
        beam.beamLength = 1.4f;
        typeof(ResizablePurpleLaser).GetMethod("Refresh", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.Invoke(beam, null);

        Hazard hazard = laser.GetComponent<Hazard>();
        if (hazard == null) hazard = laser.AddComponent<Hazard>();
        var so = new SerializedObject(hazard);
        so.FindProperty("isActive").boolValue = true;
        so.FindProperty("deathType").intValue = (int)DeathType.laser;
        so.ApplyModifiedPropertiesWithoutUndo();
        RecordAll(laser);
    }

    // 수조 안쪽 x51~53, 바닥 -40, 수위 -31 (크기 2 × 9). 배수 목표 -40
    static PoisonLower SetupPoisonTank(Transform group)
    {
        GameObject poison = Spawn(PoisonPath, group, "2-3 Poison Tank", new Vector2(52f, -40f));
        var water = poison.GetComponentInChildren<PixelWater>();
        water.fill = 1f;
        water.Size = new Vector2(2f, 9f);
        water.Refresh();

        var target = new GameObject("PoisonTarget").transform;
        target.SetParent(poison.transform, false);
        target.position = new Vector3(52f, -40f, 0f);

        PoisonLower lower = poison.GetComponent<PoisonLower>();
        if (lower == null) lower = poison.AddComponent<PoisonLower>();
        var so = new SerializedObject(lower);
        so.FindProperty("targetLevel").objectReferenceValue = target;
        so.FindProperty("lowerSpeed").floatValue = 2f;
        so.FindProperty("hideWhenEmpty").boolValue = true;
        so.FindProperty("lowerInSpiritWorld").boolValue = false;   // 영혼세계에선 멈춰 있다가 복귀하면 빠짐
        so.ApplyModifiedPropertiesWithoutUndo();
        RecordAll(poison);
        return lower;
    }

    // 수조 바닥 W: 시체가 올라가면 P1 왕복 시작
    static void SetupWeightButton(Transform group, MovingPlatform p1)
    {
        GameObject button = Spawn(ButtonPath, group, "2-3 Tank W", new Vector2(52f, -40f));
        button.transform.localScale = new Vector3(0.38f, 0.2525f, 0.4657f);   // 판 폭 약 1.75칸 (수조 안쪽 2칸)

        var rootCollider = button.GetComponent<Collider2D>();
        if (rootCollider != null) rootCollider.isTrigger = true;           // 2-2 수조 W와 같은 설정

        var pressure = button.GetComponentInChildren<PressureButton>();
        if (pressure != null)
        {
            ClearPersistent(pressure.onPressed);
            ClearPersistent(pressure.onReleased);
        }

        var weight = button.GetComponentInChildren<WeightButton>();
        ClearPersistent(weight.onPressed);
        ClearPersistent(weight.onReleased);
        if (p1 != null)
            UnityEventTools.AddPersistentListener(weight.onPressed, p1.StartMoving);
        RecordAll(button);
    }

    // P1 = 기존 Moving Platform 1: x37~39, 윗면 -20 (정지) ↔ -25.5
    static MovingPlatform SetupP1(Transform under)
    {
        Transform t = under.Find("Grid/Moving F/Moving Platform 1");
        if (t == null)
        {
            Debug.LogError("[2-3 Under] Moving Platform 1(P1)을 찾지 못했습니다.");
            return null;
        }

        var tilemap = t.GetComponent<Tilemap>();
        Undo.RecordObject(tilemap, "P1");
        TileBase left = Or(tilemap.GetTile(new Vector3Int(-2, 0, 0)), tilemap.GetTile(new Vector3Int(-1, 0, 0)));
        TileBase right = Or(tilemap.GetTile(new Vector3Int(1, 0, 0)), tilemap.GetTile(new Vector3Int(0, 0, 0)));
        tilemap.ClearAllTiles();
        tilemap.SetTile(new Vector3Int(-1, 0, 0), left);
        tilemap.SetTile(new Vector3Int(0, 0, 0), right);
        tilemap.CompressBounds();

        Undo.RecordObject(t, "P1");
        t.position = new Vector3(38f, -21f, 0f);                  // 칸 x37~39, y-21~-20

        if (t.GetComponent<TilemapCollider2D>() == null)
            t.gameObject.AddComponent<TilemapCollider2D>();

        var platform = t.GetComponent<MovingPlatform>();
        var so = new SerializedObject(platform);
        so.FindProperty("mode").intValue = 0;                      // PingPong
        so.FindProperty("startPoint").objectReferenceValue = null; // 보이는 중심 (38, -20.5) 기준
        so.FindProperty("speed").floatValue = 2f;
        so.FindProperty("waitTime").floatValue = 0.5f;
        so.FindProperty("waitAtEveryPoint").boolValue = false;
        so.FindProperty("moveOnStart").boolValue = false;           // W가 눌려야 출발

        SerializedProperty points = so.FindProperty("points");
        Transform point = points.arraySize > 0
            ? points.GetArrayElementAtIndex(0).objectReferenceValue as Transform : null;
        if (point == null)
        {
            point = new GameObject("Moving Point 1").transform;
            point.SetParent(under, false);
        }
        points.arraySize = 1;
        points.GetArrayElementAtIndex(0).objectReferenceValue = point;
        so.ApplyModifiedPropertiesWithoutUndo();

        Undo.RecordObject(point, "P1");
        point.position = new Vector3(38f, -26f, 0f);              // 중심 -20.5 → -26 : 윗면 -20 → -25.5
        return platform;
    }

    // ===== 현실 포털 → 제자리 중력 반전 =====
    // Real Portal, Real Portal (1): 이동 없이 현실에서 F를 누르면 그 자리에서 중력만 반전 (Toggle, 영혼은 작동 안 함)
    // 지금 열려 있는 Stages/Stage02 씬에서 바로 고치고 저장 (씬 파일을 밖에서 고치지 않으므로 덮어쓰기 문제 없음)
    [MenuItem("Tools/Stage02/[Stages] Real Portal 2개를 제자리 중력 반전으로", false, 1)]
    static void RealPortalsToGravityFlipOnly()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != StagesScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(StagesScenePath, OpenSceneMode.Single);
        }

        Transform under = FindRoot(scene, UnderRootName);
        Transform group = under != null ? under.Find(GroupName) : null;
        if (group == null)
        {
            Debug.LogError($"[Real Portal] '{UnderRootName}/{GroupName}'이 없습니다.");
            return;
        }

        int done = 0;
        foreach (string n in new[] { "Real Portal", "Real Portal (1)" })
        {
            Transform t = group.Find(n);
            if (t == null) { Debug.LogWarning($"[Real Portal] '{n}'을 찾지 못했습니다."); continue; }

            if (t.TryGetComponent(out TeleportPortal tp))
            {
                Undo.RecordObject(tp, "Real portal flip only");
                tp.enabled = false;                                   // 이동 끔
                PrefabUtility.RecordPrefabInstancePropertyModifications(tp);
            }
            var gf = t.GetComponent<GravityFlipper>();
            if (gf == null) gf = Undo.AddComponent<GravityFlipper>(t.gameObject);
            var so = new SerializedObject(gf);
            so.FindProperty("mode").intValue = 0;                     // Toggle: 누를 때마다 반대로
            so.FindProperty("applyOnTrigger").boolValue = true;
            so.FindProperty("activationKey").intValue = (int)Key.F;
            so.FindProperty("cooldown").floatValue = 0.3f;
            so.FindProperty("allowSoul").boolValue = false;           // 현실에서만
            so.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(gf);
            done++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Real Portal] {done}개를 제자리 중력 반전으로 바꿈 (Stages/Stage02 저장됨)");
    }

    // ===== 히든 출구 끄기 =====
    // 지금 열려 있는 Stages/Stage02에서 '2-3 Hidden Exit (→ 2-3 Start)' 오브젝트를 비활성화 (삭제 안 함, 다시 켜면 복구)
    [MenuItem("Tools/Stage02/[Stages] 히든 출구 순간이동 끄기", false, 2)]
    static void DisableHiddenExitInStages()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != StagesScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(StagesScenePath, OpenSceneMode.Single);
        }

        Transform under = FindRoot(scene, UnderRootName);
        Transform exit = under != null ? under.Find(GroupName + "/" + HiddenExitName) : null;
        if (exit == null)
        {
            Debug.LogError($"[출구] '{HiddenExitName}'을 찾지 못했습니다.");
            return;
        }

        Undo.RecordObject(exit.gameObject, "Disable hidden exit");
        exit.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[출구] 히든 출구 순간이동을 껐습니다 (Stages/Stage02 저장됨)");
    }

    // ===== 2-2 독: 레버 → 바닥 높이까지, 빨간 버튼 누르는 동안 → 완전히 비움 =====
    // 레버 배수 목표를 원래 값(웅덩이 바닥 바로 아래, 구멍 속에만 독이 남음)으로 되돌리고
    // 2-2 빨간 버튼(2-2 (1)/Button) onPressed/onReleased에 PoisonLower.BeginHoldEmpty/EndHoldEmpty 연결
    // (버튼의 기존 연결 RockPlatform.BeginPressure/EndPressure는 그대로 둠)
    [MenuItem("Tools/Stage02/[Stages] 2-2 독: 레버는 바닥까지, 빨간 버튼 누르는 동안 비우기", false, 3)]
    static void Setup22PoisonButtonHold()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != StagesScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(StagesScenePath, OpenSceneMode.Single);
        }

        Transform room22 = FindRoot(scene, "2-2 (1)");
        Transform poisonT = room22 != null ? room22.Find("Poison") : null;
        Transform buttonT = room22 != null ? room22.Find("Button") : null;
        PoisonLower drain = poisonT != null ? poisonT.GetComponent<PoisonLower>() : null;
        PressureButton button = buttonT != null ? buttonT.GetComponentInChildren<PressureButton>(true) : null;
        if (drain == null || button == null)
        {
            Debug.LogError($"[2-2 독] 찾기 실패: Poison(PoisonLower)={drain != null}, Button(PressureButton)={button != null}");
            return;
        }

        // 1) 레버 배수 목표: 원래 값(독 오브젝트 기준 로컬 y 1.05 ≈ 월드 -15.15, 바닥 -15 바로 아래)
        var so = new SerializedObject(drain);
        var target = so.FindProperty("targetLevel").objectReferenceValue as Transform;
        if (target != null)
        {
            Undo.RecordObject(target, "2-2 poison level");
            Vector3 lp = target.localPosition;
            target.localPosition = new Vector3(lp.x, 1.05f, lp.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
        so.FindProperty("holdEmptyOnlyAfterDrain").boolValue = true;
        so.ApplyModifiedProperties();
        PrefabUtility.RecordPrefabInstancePropertyModifications(drain);

        // 2) 빨간 버튼 연결 (이미 있으면 다시 넣지 않음)
        Undo.RecordObject(button, "2-2 poison button");
        AddListenerOnce(button.onPressed, drain, nameof(PoisonLower.BeginHoldEmpty), drain.BeginHoldEmpty);
        AddListenerOnce(button.onReleased, drain, nameof(PoisonLower.EndHoldEmpty), drain.EndHoldEmpty);
        PrefabUtility.RecordPrefabInstancePropertyModifications(button);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[2-2 독] 레버 목표 y={(target != null ? target.position.y : float.NaN):0.00}, 빨간 버튼 비우기 연결 완료 (Stages/Stage02 저장됨)");
    }

    static void AddListenerOnce(UnityEvent evt, Object target, string method, UnityAction call)
    {
        for (int i = 0; i < evt.GetPersistentEventCount(); i++)
            if (evt.GetPersistentTarget(i) == target && evt.GetPersistentMethodName(i) == method)
                return;
        UnityEventTools.AddPersistentListener(evt, call);
    }

    // ===== 입구 중력 포털 =====
    // 입구 앞 포털(37.1, -39.2)에서 F → 선반 밑면 바로 아래 포털(36.8, -32.7)로 이동하며 중력 반전
    // 도착하자마자 위로 떨어져 선반 밑면(-32)에 거꾸로 섬. 도착 포털은 보이기만 하는 장식(이동·반전 꺼둠)
    const string GravityPortalInName = "Gravity Portal (In)";
    const string GravityPortalOutName = "Gravity Portal (Out)";

    [MenuItem("Tools/Stage02/2-3 Under 입구 중력 포털 설정 (Stage02_YE)")]
    static void ApplyGravityPortalsOnly()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Transform under = FindRoot(scene, UnderRootName);
        Transform group = under != null ? under.Find(GroupName) : null;
        if (group == null)
        {
            Debug.LogError($"[2-3 Under] '{UnderRootName}/{GroupName}'이 없습니다.");
            return;
        }

        SetupGravityPortals(group);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[2-3 Under] 입구 중력 포털 설정 완료 (Stage02_YE 저장됨)");
    }

    static void SetupGravityPortals(Transform group)
    {
        foreach (string n in new[] { "Gravity Switch", GravityPortalInName, GravityPortalOutName })
        {
            Transform old = group.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        // 도착 포털: 거꾸로 선 모습으로 보이게 뒤집고, 이동·중력 기능은 끔
        GameObject exit = Spawn(PortalPath, group, GravityPortalOutName, new Vector2(36.8f, -32.7f));
        foreach (SpriteRenderer sr in exit.GetComponentsInChildren<SpriteRenderer>(true))
            sr.flipY = true;
        if (exit.TryGetComponent(out TeleportPortal exitTp)) exitTp.enabled = false;
        if (exit.TryGetComponent(out GravityFlipper exitGf)) exitGf.enabled = false;
        RecordAll(exit);

        // 입구 포털: 현실 전용, 이동 후 중력 반전(Flip)
        GameObject entry = Spawn(PortalPath, group, GravityPortalInName, new Vector2(37.1f, -39.2f));
        SetupPortal(entry, exit.transform, allowAlive: true, allowSoul: false, gravityMode: 1);
    }

    // ===== 임시 카메라 =====
    // 2-3 하부 리스폰에 닿아 그게 현재 부활 지점이면 카메라가 플레이어를 화면 중앙에 두고 따라감
    const string FollowCameraName = "2-3 Under Follow Camera (임시)";

    [MenuItem("Tools/Stage02/2-3 Under 임시 따라가기 카메라 (Stage02_YE)")]
    static void ApplyFollowCameraOnly()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Transform under = FindRoot(scene, UnderRootName);
        Transform group = under != null ? under.Find(GroupName) : null;
        if (group == null || !SetupFollowCamera(scene, group)) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[2-3 Under] 임시 카메라 추가 완료");
    }

    static bool SetupFollowCamera(Scene scene, Transform group)
    {
        Transform respawn = group.Find("2-3 Under Respawn");
        RespawnPoint point = respawn != null ? respawn.GetComponent<RespawnPoint>() : null;
        Camera cam = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (cam == null) cam = root.GetComponentInChildren<StageViewController>(true)?.GetComponent<Camera>();
        PlayerController player = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (player == null) player = root.GetComponentInChildren<PlayerController>(true);
        if (point == null || cam == null || player == null)
        {
            Debug.LogError($"[2-3 Under] 카메라 설정 실패: 리스폰={point != null}, 카메라={cam != null}, 플레이어={player != null}");
            return false;
        }

        Transform old = group.Find(FollowCameraName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject(FollowCameraName);
        go.transform.SetParent(group, false);
        var follow = go.AddComponent<CheckpointFollowCamera>();
        var so = new SerializedObject(follow);
        so.FindProperty("targetCamera").objectReferenceValue = cam;
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("checkpoint").objectReferenceValue = point;
        so.ApplyModifiedPropertiesWithoutUndo();
        Undo.RegisterCreatedObjectUndo(go, "2-3 Under follow camera");
        Debug.Log($"[2-3 Under] 임시 카메라: {cam.name} / {player.name} / {point.name}");
        return true;
    }

    // ===== 히든 스테이지 출구 =====

    const string EntryCheckpointName = "2-3 Entry Checkpoint";
    const string HiddenExitName = "2-3 Hidden Exit (→ 2-3 Start)";

    // 출구만 추가/갱신 (재설계 전체를 다시 적용하지 않음)
    [MenuItem("Tools/Stage02/2-3 Under 히든 출구만 추가 (Stage02_YE)")]
    static void ApplyHiddenExitOnly()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Transform under = FindRoot(scene, UnderRootName);
        Transform group = under != null ? under.Find(GroupName) : null;
        if (group == null)
        {
            Debug.LogError($"[2-3 Under] '{UnderRootName}/{GroupName}'이 없습니다. 재설계 적용 메뉴를 먼저 실행하세요.");
            return;
        }

        if (!SetupHiddenExit(scene, group)) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[2-3 Under] 히든 출구 추가 완료 (Stage02_YE 저장됨)");
    }

    // P1(x37~39)이 맨 위(-20) 가까이 올라가면 플레이어 몸이 닿는 구역 → 2-3 시작 체크포인트로 순간이동
    // 구역 y -22 ~ -19.5: P1 윗면이 약 -23.2 위로 올라가면 닿음. 시체(-26.43) 위에서 점프해도 닿지 않음
    static bool SetupHiddenExit(Scene scene, Transform group)
    {
        Transform entry = FindInScene(scene, EntryCheckpointName);
        if (entry == null)
        {
            Debug.LogError($"[2-3 Under] '{EntryCheckpointName}'을 찾지 못해 출구를 만들지 않았습니다.");
            return false;
        }

        Transform old = group.Find(HiddenExitName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var exit = new GameObject(HiddenExitName);
        exit.transform.SetParent(group, false);
        exit.transform.position = new Vector3(38f, -20.75f, 0f);
        var box = exit.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(2f, 2.5f);
        var zone = exit.AddComponent<AutoTeleportZone>();
        var so = new SerializedObject(zone);
        so.FindProperty("destination").objectReferenceValue = entry;
        so.FindProperty("allowAlive").boolValue = true;
        so.FindProperty("allowSoul").boolValue = false;
        so.FindProperty("resetGravity").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        Undo.RegisterCreatedObjectUndo(exit, "2-3 Under hidden exit");
        return true;
    }

    // ===== 2-2 독 밑 → 히든 스테이지 입구 =====
    // 2-2 독 웅덩이 바닥(FallingBoard) 밑 타일에는 x23~26 구멍(세로 통로)이 이미 있고, 그 아래가 2-3 하부 왼쪽 방(리스폰 25.5, -39.19).
    //   1) FallingBoard: 그림은 그대로 두고 충돌만 구멍 부분을 비움 (겉보기엔 막힌 바닥 → 숨은 통로)
    //   2) 2-2 독 배수 목표를 독 바닥(-15.96)보다 아래로 → 레버로 독을 빼면 구멍 속 독까지 다 빠짐 (빈 독은 숨김)
    //   독이 차 있을 때 구멍에 들어가면 독에 닿아 죽으므로, 배수 후에만 떨어질 수 있음
    const float HoleMinX = 23f, HoleMaxX = 26f;
    const float FullDrainY = -16.3f;

    [MenuItem("Tools/Stage02/2-2 독 밑 히든 통로 열기 (Stage02_YE)")]
    static void Open22HiddenPassage()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        if (!Open22HiddenPassageCore(scene)) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[2-2 히든] 독 밑 통로 열기 완료");
    }

    static bool Open22HiddenPassageCore(Scene scene)
    {
        Transform room22 = FindRoot(scene, "2-2 (1)");
        Transform board = room22 != null ? room22.Find("FallingBoard") : null;
        Transform poisonT = room22 != null ? room22.Find("Poison") : null;
        PoisonLower drain = poisonT != null ? poisonT.GetComponent<PoisonLower>() : null;
        if (board == null || drain == null)
        {
            Debug.LogError("[2-2 히든] '2-2 (1)/FallingBoard' 또는 '2-2 (1)/Poison'(PoisonLower)을 찾지 못했습니다.");
            return false;
        }

        // 1) 바닥 충돌을 구멍 양옆 두 개로 나눔
        foreach (BoxCollider2D c in board.GetComponents<BoxCollider2D>())
            Undo.DestroyObjectImmediate(c);
        float width = board.lossyScale.x;                       // 스프라이트 1유닛 × scale
        float left = board.position.x - width * 0.5f;
        float right = board.position.x + width * 0.5f;
        AddBoardPart(board, left, HoleMinX);
        AddBoardPart(board, HoleMaxX, right);

        // 2) 독을 끝까지 빼도록 배수 목표를 독 바닥 아래로
        var so = new SerializedObject(drain);
        var target = so.FindProperty("targetLevel").objectReferenceValue as Transform;
        if (target == null)
        {
            Debug.LogError("[2-2 히든] 2-2 독의 PoisonLower Target Level이 비어 있습니다.");
            return false;
        }
        Undo.RecordObject(target, "2-2 hidden passage");
        target.position = new Vector3(target.position.x, FullDrainY, target.position.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        return true;
    }

    static void AddBoardPart(Transform board, float minX, float maxX)
    {
        if (maxX - minX < 0.01f) return;
        var box = Undo.AddComponent<BoxCollider2D>(board.gameObject);
        float sx = board.lossyScale.x;
        box.size = new Vector2((maxX - minX) / sx, 1f);
        box.offset = new Vector2(((minX + maxX) * 0.5f - board.position.x) / sx, 0f);
    }

    static Transform FindInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        return null;
    }

    // ===== 공용 =====

    static T Or<T>(T a, T b) where T : Object => a != null ? a : b;

    static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name) return root.transform;
        return null;
    }

    static GameObject Spawn(string prefabPath, Transform parent, string name, Vector2 position)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
            throw new System.IO.FileNotFoundException($"[2-3 Under] 프리팹이 없습니다: {prefabPath}");
        return Spawn(prefab, parent, name, position);
    }

    static GameObject Spawn(GameObject prefab, Transform parent, string name, Vector2 position)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = new Vector3(position.x, position.y, 0f);
        Undo.RegisterCreatedObjectUndo(go, "2-3 Under redesign");
        return go;
    }

    static Transform Marker(Transform parent, string name, Vector2 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = new Vector3(position.x, position.y, 0f);
        return t;
    }

    static void ClearPersistent(UnityEventBase evt)
    {
        for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(evt, i);
    }

    static void SetBool(Object target, string field, bool value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // 프리팹 인스턴스에서 스크립트로 바꾼 값이 씬에 오버라이드로 저장되게 기록
    static void RecordAll(GameObject go)
    {
        if (!PrefabUtility.IsPartOfPrefabInstance(go)) return;
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            foreach (Component c in t.GetComponents<Component>())
                if (c != null) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }
    }
}
