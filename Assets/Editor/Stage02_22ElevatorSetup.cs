using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Stage02 2-2 새 엘리베이터 발판 설정 — 메뉴: Tools > Stage02 > 2-2 엘리베이터 설정 (Stages/Stage02)
//
// 대상: Assets/Scenes/Stages/Stage02.unity 의 "2-2 (1)/Grid/2-2 grid/Moving" (새로 칠한 엘리베이터 타일맵)
// 예전 Stage02-2_gb의 "Moving Block"과 같게 맞춤:
//   - TilemapCollider2D 추가 (없으면) — 밟을 수 있게
//   - MovingPlatform: Start Point 비움(=보이는 중심 기준), stabilizeShellRiders 켬. 경로(Point)·속도는 그대로 둠
//   - RockPlatform 추가: Required Drain = 2-2 Poison의 PoisonLower, Blocking Spirit Box = 2-2 Spirit Crate 콜라이더
//     → 독이 덜 빠졌거나 영혼 상자가 발판 위 검사 영역에 있으면 버튼을 눌러도 제자리에서 덜컹거림
//   - 검사 영역 마커 "RockCheck": 발판 윗면 가운데에서 0.25칸 위, 크기 2×0.5 (예전과 같음)
//   - PlatformPathLine 추가 (경로 점선, 예전 색)
//   - 2-2 (1)/Button(WeightButton): 누를 때 BeginPressure, 뗄 때 EndPressure를 이 발판에 연결 (대상이 빠진 기존 연결은 지움)
// 모든 변경은 Undo 한 번(Ctrl+Z)으로 되돌릴 수 있음. 씬 저장은 직접 (Ctrl+S).
public static class Stage02_22ElevatorSetup
{
    const string ScenePath = "Assets/Scenes/Stages/Stage02.unity";
    const string RootName = "2-2 (1)";
    const string PlatformPath = "Grid/2-2 grid/Moving";

    [MenuItem("Tools/Stage02/2-2 엘리베이터 설정 (Stages/Stage02)")]
    static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) { Fail($"{ScenePath} 씬을 열고 실행하세요.\n지금 씬: {scene.path}"); return; }

        GameObject root = null;
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == RootName) { root = go; break; }
        if (root == null) { Fail($"루트에서 '{RootName}'을 찾지 못했습니다."); return; }

        Transform platformT = root.transform.Find(PlatformPath);
        if (platformT == null) { Fail($"'{RootName}/{PlatformPath}'을 찾지 못했습니다."); return; }
        GameObject platformGo = platformT.gameObject;

        Tilemap tilemap = platformGo.GetComponent<Tilemap>();
        MovingPlatform moving = platformGo.GetComponent<MovingPlatform>();
        if (tilemap == null || moving == null) { Fail("'Moving'에 Tilemap과 MovingPlatform이 있어야 합니다."); return; }
        if (!TryGetTileBounds(tilemap, out Bounds tiles)) { Fail("'Moving' 타일맵에 칠해진 타일이 없습니다."); return; }

        Transform poisonT = root.transform.Find("Poison");
        PoisonLower drain = poisonT != null ? poisonT.GetComponentInChildren<PoisonLower>(true) : null;
        if (drain == null) { Fail($"'{RootName}/Poison'에서 PoisonLower를 찾지 못했습니다."); return; }

        Transform crateT = root.transform.Find("2-2 Spirit Crate");
        Collider2D crateCol = crateT != null ? FindCrateCollider(crateT) : null;
        if (crateCol == null) { Fail($"'{RootName}/2-2 Spirit Crate'에서 콜라이더를 찾지 못했습니다."); return; }

        Transform buttonT = root.transform.Find("Button");
        WeightButton button = buttonT != null ? buttonT.GetComponentInChildren<WeightButton>(true) : null;
        if (button == null) { Fail($"'{RootName}/Button'에서 WeightButton을 찾지 못했습니다."); return; }

        Undo.SetCurrentGroupName("2-2 엘리베이터 설정");
        int group = Undo.GetCurrentGroup();

        // 1) 밟을 수 있게 콜라이더
        if (platformGo.GetComponent<TilemapCollider2D>() == null)
            Undo.AddComponent<TilemapCollider2D>(platformGo);

        // 2) MovingPlatform: 기준점 = 보이는 중심, 위에 올라간 시체/상자 안정화
        var mso = new SerializedObject(moving);
        Transform sp = (Transform)mso.FindProperty("startPoint").objectReferenceValue;
        if (sp == platformT) mso.FindProperty("startPoint").objectReferenceValue = null;
        mso.FindProperty("stabilizeShellRiders").boolValue = true;
        mso.FindProperty("moveOnStart").boolValue = false;
        mso.ApplyModifiedProperties();

        // 3) 검사 영역 마커 (발판 윗면 가운데 위)
        Transform check = platformT.Find("RockCheck");
        if (check == null)
        {
            var checkGo = new GameObject("RockCheck");
            Undo.RegisterCreatedObjectUndo(checkGo, "RockCheck");
            Undo.SetTransformParent(checkGo.transform, platformT, "RockCheck");
            check = checkGo.transform;
        }
        Undo.RecordObject(check, "RockCheck");
        check.position = new Vector3(tiles.center.x - 0.03f, tiles.max.y + 0.25f, platformT.position.z);

        // 4) RockPlatform
        RockPlatform rock = platformGo.GetComponent<RockPlatform>();
        if (rock == null) rock = Undo.AddComponent<RockPlatform>(platformGo);
        var rso = new SerializedObject(rock);
        rso.FindProperty("checkPoint").objectReferenceValue = check;
        rso.FindProperty("checkSize").vector2Value = new Vector2(2f, 0.5f);
        rso.FindProperty("requiredDrain").objectReferenceValue = drain;
        rso.FindProperty("blockingSpiritBox").objectReferenceValue = crateCol;
        rso.ApplyModifiedProperties();

        // 5) 경로 점선
        if (platformGo.GetComponent<PlatformPathLine>() == null)
        {
            var line = Undo.AddComponent<PlatformPathLine>(platformGo);
            var lso = new SerializedObject(line);
            lso.FindProperty("color").colorValue = new Color(0f, 0.0503f, 0.0391f, 0.6f);
            lso.FindProperty("overrideSorting").boolValue = true;
            lso.ApplyModifiedProperties();
        }

        // 6) 버튼 → BeginPressure / EndPressure
        Undo.RecordObject(button, "2-2 Button");
        Rewire(button.onPressed, rock, nameof(RockPlatform.BeginPressure));
        Rewire(button.onReleased, rock, nameof(RockPlatform.EndPressure));
        PrefabUtility.RecordPrefabInstancePropertyModifications(button);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = platformGo;
        EditorGUIUtility.PingObject(platformGo);
        Debug.Log($"[2-2 엘리베이터 설정] 완료: Drain={drain.name}, Spirit Box={crateCol.name} ({crateCol.GetType().Name}), " +
                  $"RockCheck={check.position}. 씬 뷰에서 노란 박스(검사 영역)를 확인하고 저장하세요.", platformGo);
    }

    // 대상이 빠졌거나 같은 메서드를 부르는 기존 연결은 지우고 새로 하나 연결
    static void Rewire(UnityEvent evt, RockPlatform target, string method)
    {
        for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            Object t = evt.GetPersistentTarget(i);
            string m = evt.GetPersistentMethodName(i);
            if (t == null || m == method)
                UnityEventTools.RemovePersistentListener(evt, i);
        }
        var action = (UnityAction)System.Delegate.CreateDelegate(typeof(UnityAction), target, method);
        UnityEventTools.AddPersistentListener(evt, action);
    }

    // 영혼 상자의 몸체 콜라이더 (SpiritOnlyRock이 붙은 쪽 우선, 트리거 제외)
    static Collider2D FindCrateCollider(Transform crate)
    {
        foreach (var rockMark in crate.GetComponentsInChildren<SpiritOnlyRock>(true))
            foreach (var c in rockMark.GetComponents<Collider2D>())
                if (!c.isTrigger) return c;
        foreach (var c in crate.GetComponentsInChildren<Collider2D>(true))
            if (!c.isTrigger) return c;
        return null;
    }

    static bool TryGetTileBounds(Tilemap tilemap, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (var cell in tilemap.cellBounds.allPositionsWithin)
        {
            if (!tilemap.HasTile(cell)) continue;
            Vector3 min = tilemap.CellToWorld(cell);
            Vector3 max = tilemap.CellToWorld(cell + new Vector3Int(1, 1, 0));
            if (!found) { bounds = new Bounds(min, Vector3.zero); found = true; }
            bounds.Encapsulate(min);
            bounds.Encapsulate(max);
        }
        return found;
    }

    static void Fail(string msg) => EditorUtility.DisplayDialog("2-2 엘리베이터 설정", msg, "확인");
}
