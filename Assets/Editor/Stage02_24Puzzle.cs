using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// 2-4 방(Grid/2-4/Ground 지형, x33~60 / 아래 바닥 윗면 -17 / 천장 -4)에 스케치대로 기믹 배치
//  (1) 시작 리스폰        아래 바닥 왼쪽
//  (2) 레버(현실)         → (6) 가시 ON/OFF
//  (3) 가벽               (5) 버튼이 눌려 있는 동안 사라짐
//  (4) 클리어 리스폰      가벽 오른쪽 아래 통로
//  (5) 버튼(현실)         오른쪽 윗바닥
//  (6) 가시 컨베이어      시계방향, 기본 가시 ON
//  (7) 가시 컨베이어      시계방향, 기본 가시 OFF
//  (8) 불                 기본 OFF (천장)
//  (9) 레버               모드1(기본): (8) OFF, (12) ON / 모드2: (8) ON, (12) OFF
//  (10) 레버(영혼 전용)   → (7) 가시 ON/OFF
//  (12) 불                기본 ON (오른쪽 윗바닥 왼쪽 끝)
// 다시 실행하면 '2-4 Puzzle' 묶음을 지우고 새로 만듦 (지형은 건드리지 않음)
public static class Stage02_24Puzzle
{
    const string ScenePath = "Assets/Scenes/Stages/Stage02.unity";
    const string RootName = "2-4 Puzzle";

    const string RespawnPath = "Assets/Prefabs/Gimmicks/RespawnPoint_Stage02.prefab";
    const string LeverPath = "Assets/Prefabs/Gimmicks/Lever_Stage02.prefab";
    const string SpiritLeverPath = "Assets/Prefabs/Gimmicks/Lever_Stage02_Spirit.prefab";
    const string ConveyorPath = "Assets/Prefabs/Gimmicks/SpikedConveyor_Stage02.prefab";
    const string FirePath = "Assets/Prefabs/Gimmicks/fire/fire.prefab";
    const string WallPath = "Assets/Prefabs/Gimmicks/IronWall_Stage02.prefab";
    const string ButtonPath = "Assets/Prefabs/Gimmicks/Button.prefab";

    const float FireScale = 0.8612f;   // Stage01 불과 같은 크기

    [MenuItem("Tools/Stage02/[Stages] 2-4 기믹 배치 (스케치대로)", false, 4)]
    static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        foreach (GameObject r in scene.GetRootGameObjects())
            if (r.name == RootName) Undo.DestroyObjectImmediate(r);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "2-4 Puzzle");
        SceneManager.MoveGameObjectToScene(root, scene);
        Transform g = root.transform;

        // (1) 시작 리스폰, (4) 클리어 리스폰
        PlaceOnFloor(Spawn(RespawnPath, g, "(1) 2-4 Start Respawn"), 41f, -17f);
        PlaceOnFloor(Spawn(RespawnPath, g, "(4) 2-4 Clear Respawn"), 55.5f, -17f);

        // (6), (7) 가시 컨베이어 (시계방향 = 속도 +, 밟고 설 수 있게 solidBody)
        var belt6 = MakeConveyor(g, "(6) Spiked Conveyor (기본 가시 ON)", new Vector2(46.6f, -9.6f), 10.5f, false);
        var belt7 = MakeConveyor(g, "(7) Spiked Conveyor (기본 가시 OFF)", new Vector2(50.5f, -7.4f), 10.5f, true);
        LinkShellCatch(belt7, belt6);

        // (8) 천장 불(기본 OFF), (12) 오른쪽 윗바닥 왼쪽 끝 불(기본 ON)
        GameObject fire8 = MakeFire(g, "(8) Fire (기본 OFF)", 52.6f, -5.2f, false);
        GameObject fire12 = MakeFire(g, "(12) Fire (기본 ON)", 52.0f, -13f, true);
        fire8.SetActive(false);

        // (3) 가벽: x51~52, y -17~-14 (오른쪽 윗바닥 아래 통로를 막음)
        GameObject wall = Spawn(WallPath, g, "(3) Fake Wall");
        wall.transform.position = new Vector3(51.5f, -15.5f, 0f);
        var wallRenderer = wall.GetComponentInChildren<SpriteRenderer>();
        if (wallRenderer != null)
        {
            Vector2 size = wallRenderer.sprite != null ? (Vector2)wallRenderer.sprite.bounds.size : Vector2.one;
            wall.transform.localScale = new Vector3(1f / size.x, 3f / size.y, 1f);
        }
        var sinking = wall.GetComponent<SinkingWall>();
        if (sinking != null) sinking.enabled = false;   // 가라앉지 않고 버튼으로 켜고 끔

        // (5) 버튼: 오른쪽 윗바닥(윗면 -12), 눌려 있는 동안 가벽 사라짐
        GameObject button = Spawn(ButtonPath, g, "(5) Button (가벽)");
        button.transform.localScale = new Vector3(0.38f, 0.2525f, 0.4657f);
        PlaceOnFloor(button, 56.5f, -12f);
        var weight = button.GetComponentInChildren<WeightButton>();
        var pressure = button.GetComponentInChildren<PressureButton>();
        if (pressure != null) { Clear(pressure.onPressed); Clear(pressure.onReleased); }
        Clear(weight.onPressed);
        Clear(weight.onReleased);
        UnityEventTools.AddBoolPersistentListener(weight.onPressed, wall.SetActive, false);
        UnityEventTools.AddBoolPersistentListener(weight.onReleased, wall.SetActive, true);

        // (2) 레버(현실): 아래 바닥 → (6) 가시 ON/OFF (당기면 OFF)
        Lever lever2 = SpawnLever(LeverPath, g, "(2) Lever → (6) 가시", 44.2f, -17f);
        UnityEventTools.AddBoolPersistentListener(lever2.onActivated, belt6.SetSpikesRetracted, true);
        UnityEventTools.AddBoolPersistentListener(lever2.onDeactivated, belt6.SetSpikesRetracted, false);

        // (9) 레버: 왼쪽 단(윗면 -12) → 모드2(당김): (8) ON, (12) OFF / 모드1(기본): (8) OFF, (12) ON
        Lever lever9 = SpawnLever(LeverPath, g, "(9) Lever → (8)/(12) 불", 37f, -12f);
        UnityEventTools.AddBoolPersistentListener(lever9.onActivated, fire8.SetActive, true);
        UnityEventTools.AddBoolPersistentListener(lever9.onActivated, fire12.SetActive, false);
        UnityEventTools.AddBoolPersistentListener(lever9.onDeactivated, fire8.SetActive, false);
        UnityEventTools.AddBoolPersistentListener(lever9.onDeactivated, fire12.SetActive, true);

        // (10) 레버(영혼 전용): 왼쪽 벽 홈(바닥 -11) → (7) 가시 ON/OFF (당기면 ON)
        Lever lever10 = SpawnLever(SpiritLeverPath, g, "(10) Spirit Lever → (7) 가시", 34.9f, -11f);
        UnityEventTools.AddBoolPersistentListener(lever10.onActivated, belt7.SetSpikesRetracted, false);
        UnityEventTools.AddBoolPersistentListener(lever10.onDeactivated, belt7.SetSpikesRetracted, true);

        foreach (Transform child in g)
            foreach (Component c in child.GetComponentsInChildren<Component>(true))
                if (c != null && PrefabUtility.IsPartOfPrefabInstance(c))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(c);

        SetupFollowCamera(scene, g);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
        Debug.Log("[2-4] 기믹 배치 완료 (Stages/Stage02 저장됨). 위치는 '2-4 Puzzle' 아래 오브젝트를 옮겨 조정하세요.", root);
    }

    // ===== (6) → (7) 시체 옮겨 붙기 =====
    // (6) 가시를 꺼서 풀려난 시체가 (7) 아래에 있을 때 (7) 가시가 켜져 있으면 (7) 아래쪽 가시에 붙음
    static void LinkShellCatch(SpikedConveyorBelt upper, SpikedConveyorBelt lower)
    {
        var so = new SerializedObject(upper);
        so.FindProperty("catchShellsFrom").objectReferenceValue = lower;
        so.FindProperty("catchShellsDistance").floatValue = 3f;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(upper);
    }

    [MenuItem("Tools/Stage02/[Stages] 2-4 시체 (6)→(7) 컨베이어 옮겨 붙기 연결", false, 6)]
    static void LinkShellCatchMenu()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Transform group = null;
        foreach (GameObject r in scene.GetRootGameObjects())
            if (r.name == RootName) group = r.transform;
        SpikedConveyorBelt lower = null, upper = null;
        if (group != null)
            foreach (var belt in group.GetComponentsInChildren<SpikedConveyorBelt>(true))
            {
                if (belt.name.StartsWith("(6)")) lower = belt;
                if (belt.name.StartsWith("(7)")) upper = belt;
            }
        if (lower == null || upper == null)
        {
            Debug.LogError($"[2-4] 컨베이어를 찾지 못했습니다: (6)={lower != null}, (7)={upper != null}");
            return;
        }
        Undo.RecordObject(upper, "2-4 shell catch");
        LinkShellCatch(upper, lower);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[2-4] (6)→(7) 시체 옮겨 붙기 연결 완료 (Stages/Stage02 저장됨)");
    }

    // ===== 불에 시체가 닿으면 시체 사라짐 + 플레이어 영혼세계 =====
    static void SetBurnShells(GameObject fire)
    {
        var hazard = fire.GetComponent<Hazard>();
        if (hazard == null) return;
        var so = new SerializedObject(hazard);
        so.FindProperty("burnShells").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(hazard);
    }

    [MenuItem("Tools/Stage02/[Stages] 2-4 불이 시체 태우기 켜기", false, 7)]
    static void BurnShellsMenu()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Transform group = null;
        foreach (GameObject r in scene.GetRootGameObjects())
            if (r.name == RootName) group = r.transform;
        int n = 0;
        if (group != null)
            foreach (Transform t in group)
                if (t.name.StartsWith("(8)") || t.name.StartsWith("(12)"))
                {
                    Undo.RecordObject(t.GetComponent<Hazard>(), "2-4 burn shells");
                    SetBurnShells(t.gameObject);
                    n++;
                }
        if (n == 0) { Debug.LogError("[2-4] (8)/(12) 불을 찾지 못했습니다."); return; }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[2-4] 불 {n}개에 시체 태우기 켬 (Stages/Stage02 저장됨)");
    }

    // ===== 2-3: lever_this로 fire (1) 켜고 끄기 =====
    // 지금 열려 있는 씬에서 이름으로 찾음 (저장 안 한 오브젝트도 됨). 레버를 당기면 불의 지금 상태가 반대로, 되돌리면 원래대로
    [MenuItem("Tools/Stage02/[Stages] 2-3 lever_this → fire (1) 켜고 끄기", false, 8)]
    static void LinkLeverThisToFire1()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject leverGo = FindByName(scene, "lever_this");
        GameObject fire = FindByName(scene, "fire (1)") ?? FindByName(scene, "fire(1)");
        Lever lever = leverGo != null ? leverGo.GetComponentInChildren<Lever>(true) : null;
        if (lever == null || fire == null)
        {
            Debug.LogError($"[2-3] 찾기 실패: lever_this(Lever)={lever != null}, fire (1)={fire != null} (씬: {scene.name})");
            return;
        }

        bool startsOn = fire.activeSelf;
        Undo.RecordObject(lever, "lever_this → fire (1)");
        RemoveListeners(lever.onActivated, fire);
        RemoveListeners(lever.onDeactivated, fire);
        UnityEventTools.AddBoolPersistentListener(lever.onActivated, fire.SetActive, !startsOn);
        UnityEventTools.AddBoolPersistentListener(lever.onDeactivated, fire.SetActive, startsOn);
        if (PrefabUtility.IsPartOfPrefabInstance(lever))
            PrefabUtility.RecordPrefabInstancePropertyModifications(lever);

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = leverGo;
        Debug.Log($"[2-3] lever_this → fire (1) 연결: 처음 불 {(startsOn ? "ON" : "OFF")}, 당기면 {(startsOn ? "OFF" : "ON")}. Ctrl+S로 저장하세요.", leverGo);
    }

    static GameObject FindByName(Scene scene, string name)
    {
        foreach (GameObject r in scene.GetRootGameObjects())
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                if (string.Equals(t.name, name, System.StringComparison.OrdinalIgnoreCase))
                    return t.gameObject;
        return null;
    }

    // 같은 대상에 걸린 기존 연결은 지우고 다시 넣음 (메뉴를 여러 번 실행해도 중복 안 됨)
    static void RemoveListeners(UnityEventBase evt, Object target)
    {
        for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
            if (evt.GetPersistentTarget(i) == target)
                UnityEventTools.RemovePersistentListener(evt, i);
    }

    // ===== 임시 따라가기 카메라 =====
    // (1) 시작 리스폰 또는 (4) 클리어 리스폰이 현재 리스폰 포인트인 동안 카메라가 플레이어를 화면 중앙에 둠
    const string FollowCameraName = "2-4 Follow Camera (임시)";
    static readonly Vector2 FixedCameraCenter = new Vector2(45.67f, -10.59f);
    const float FixedCameraSize = 7.2f;

    [MenuItem("Tools/Stage02/[Stages] 2-4 카메라 (고정 45.67, -10.59)", false, 5)]
    static void AddFollowCameraMenu()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Transform group = null;
        foreach (GameObject r in scene.GetRootGameObjects())
            if (r.name == RootName) group = r.transform;
        if (group == null)
        {
            Debug.LogError("[2-4] '2-4 Puzzle'이 없습니다. 먼저 '2-4 기믹 배치'를 실행하세요.");
            return;
        }
        if (!SetupFollowCamera(scene, group)) return;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[2-4] 카메라 고정 (45.67, -10.59), 크기 7.2 (Stages/Stage02 저장됨)");
    }

    static bool SetupFollowCamera(Scene scene, Transform group)
    {
        Camera cam = null;
        PlayerController player = null;
        foreach (GameObject r in scene.GetRootGameObjects())
        {
            if (cam == null) cam = r.GetComponentInChildren<StageViewController>(true)?.GetComponent<Camera>();
            if (player == null) player = r.GetComponentInChildren<PlayerController>(true);
        }
        var points = new System.Collections.Generic.List<RespawnPoint>();
        foreach (string n in new[] { "(1) 2-4 Start Respawn", "(4) 2-4 Clear Respawn" })
        {
            Transform t = group.Find(n);
            RespawnPoint p = t != null ? t.GetComponentInChildren<RespawnPoint>() : null;
            if (p != null) points.Add(p);
        }
        if (cam == null || player == null || points.Count == 0)
        {
            Debug.LogError($"[2-4] 카메라 설정 실패: 카메라={cam != null}, 플레이어={player != null}, 리스폰={points.Count}");
            return false;
        }

        Transform old = group.Find(FollowCameraName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var go = new GameObject(FollowCameraName);
        Undo.RegisterCreatedObjectUndo(go, "2-4 follow camera");
        go.transform.SetParent(group, false);
        foreach (RespawnPoint p in points)
        {
            var follow = go.AddComponent<CheckpointFollowCamera>();
            var so = new SerializedObject(follow);
            so.FindProperty("targetCamera").objectReferenceValue = cam;
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("checkpoint").objectReferenceValue = p;
            so.FindProperty("fixedPosition").boolValue = true;                  // 2-4: 방 전체가 보이는 위치에 고정
            so.FindProperty("fixedCenter").vector2Value = FixedCameraCenter;
            so.FindProperty("orthographicSize").floatValue = FixedCameraSize;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return true;
    }

    static GameObject Spawn(string path, Transform parent, string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new System.Exception("프리팹 없음: " + path);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, name);
        return go;
    }

    // 스프라이트 아래쪽을 floorY에, 가운데를 x에 맞춤
    static void PlaceOnFloor(GameObject go, float x, float floorY)
    {
        go.transform.position = new Vector3(x, floorY, 0f);
        bool any = false;
        Bounds b = default;
        foreach (var r in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r.sprite == null) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return;
        go.transform.position += new Vector3(x - b.center.x, floorY - b.min.y, 0f);
    }

    static Lever SpawnLever(string path, Transform parent, string name, float x, float floorY)
    {
        GameObject go = Spawn(path, parent, name);
        PlaceOnFloor(go, x, floorY);
        Lever lever = go.GetComponentInChildren<Lever>();
        Clear(lever.onActivated);
        Clear(lever.onDeactivated);
        return lever;
    }

    static SpikedConveyorBelt MakeConveyor(Transform parent, string name, Vector2 pos, float length, bool startRetracted)
    {
        GameObject go = Spawn(ConveyorPath, parent, name);
        go.transform.position = pos;
        var belt = go.GetComponent<SpikedConveyorBelt>();
        var so = new SerializedObject(belt);
        so.FindProperty("straightLength").floatValue = length;
        so.FindProperty("speed").floatValue = Mathf.Abs(so.FindProperty("speed").floatValue);  // + = 윗면이 오른쪽 = 시계방향
        so.FindProperty("solidBody").boolValue = true;
        so.FindProperty("startSpikesRetracted").boolValue = startRetracted;
        so.ApplyModifiedPropertiesWithoutUndo();
        return belt;
    }

    // 불: 판정(캡슐) 기준으로 배치. onFloor면 판정 아래쪽을 y에, 아니면 판정 가운데를 y에
    static GameObject MakeFire(Transform parent, string name, float x, float y, bool onFloor)
    {
        GameObject go = Spawn(FirePath, parent, name);
        go.transform.localScale = Vector3.one * FireScale;
        var cap = go.GetComponent<CapsuleCollider2D>();
        Vector2 off = cap != null ? cap.offset * FireScale : Vector2.zero;
        float half = cap != null ? cap.size.y * FireScale * 0.5f : 0f;
        float py = onFloor ? y - (off.y - half) : y - off.y;
        go.transform.position = new Vector3(x - off.x, py, 0f);
        SetBurnShells(go);
        return go;
    }

    static void Clear(UnityEventBase evt)
    {
        for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(evt, i);
    }
}
