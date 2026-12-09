using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Cainos.InteractivePixelWater;

// Stage02 2-2 재배치 (스케치 2-2 설계) — 메뉴: Tools > Stage02 > 2-2 재배치 적용 (Stage02-2_gb)
//
// 대상 씬: Assets/Scenes/Test/Temp/Stage02-2_gb.unity (Stage02 복사본). 2-1 · 2-3 지형과 체크포인트 위치는 건드리지 않음.
// 좌표: 1칸 = 1유닛, (x, y)는 칸의 왼쪽 아래 모서리. 플레이어 0.6×1칸, 점프 높이 약 1.27칸, 수평 점프 약 3칸 기준.
//
// [위쪽 방] x17~32, 바닥 윗면 y-15, 천장 y-6
//   - 위쪽 출구(오른쪽 y-9~-6 통로) → 벽으로 막음 (x32 칸)
//   - 왼쪽 위 레버(기존 2-2 Drain Lever) → 독 1차 배수 (구덩이에는 물이 남음)
//   - 회전 발판 2개: 사각 경로 x21.5~26.5, y-11.5~-8.5 반시계 방향 (예전 moving_boxes 재사용, 발판 2칸으로)
//   - 독 안쪽 버튼 → 최종 엘리베이터(영혼 상자가 올라간 Moving Block) — 기존 연결 그대로, 천장 바로 아래(윗면 y-8.2)까지 올라가게
//   - 천장 레버(새로 추가, 엘리베이터 위) → 독 2차 배수 (구덩이 물까지 전부)
//   - 구덩이 x22~26 (기존 x23~26에서 1칸 넓힘), 바닥 그림(FallingBoard)은 구덩이 부분만 비움
// [아래 구간 = 드롭퍼] x17~32, y-40~-20. 구덩이 아래로 떨어지면 카메라가 플레이어를 따라감 (2-2 뷰, y-15.6 아래)
//   변형 그리드 방식: 사용자가 깔아 둔 Under Platform(칸 0.5×0.95, Slippery)·UnderGround (1)(칸 1.15×0.78)에 이어 붙임
//   (자세한 칸 배치는 아래 "아래 구간(드롭퍼): 변형 그리드" 참고)
//   - 안전한 길: ㅅ자 오른쪽 사면 → 틈(x22.25~23.75) → 바닥 통로(y-40~-38.21) → 2-3 Under 리스폰(32.86, -39.4)
//   - 함정 칸(안쪽 x25.25~26.75): 발판을 밟으면 왼벽 위 뚜껑이 오른쪽으로 밀려와 입구를 덮음 → 안쪽 왼벽 가시로 죽고 다시 시도
// 메뉴 두 개:
//   "2-2 재배치 적용" — 새 복사본에 처음 한 번 (위쪽 방 + 드롭퍼)
//   "2-2 드롭퍼 다시 배치 (변형 그리드)" — 예전 방식(1×1 칸) 드롭퍼가 이미 들어간 씬에서 드롭퍼만 바꿈
public static class Stage02_22Redesign
{
    const string ScenePath = "Assets/Scenes/Test/Temp/Stage02-2_gb.unity";
    const string SpikePath = "Assets/Prefabs/Gimmicks/Test Spikes.prefab";
    const string SawPath = "Assets/Prefabs/Gimmicks/Saw_Stage01.prefab";
    const string LeverPath = "Assets/Prefabs/Gimmicks/Lever_Stage02.prefab";
    const string ButtonPath = "Assets/Prefabs/Gimmicks/Button_Stage01_CapOnly.prefab";
    const string PoisonPath = "Assets/Prefabs/Gimmicks/Poison.prefab";

    const string GroupName = "2-2 Redesign (gb)";

    // 구덩이
    const int PitMinX = 22, PitMaxX = 25;          // 칸 x22~25 → 월드 x22~26

    // 엘리베이터: 시작 윗면 -13.9 → 천장(-6) 2칸 아래 윗면 -8.0 (플레이어 머리 약 -7.0, 천장 레버 판정 약 -7.25~-6.4에 닿음)
    const float ElevatorRise = 5.9f;
    static readonly Vector2 CeilingLeverPos = new Vector2(31f, -6.5f);

    // 회전 발판 (발판 중심 기준, 2칸 폭)
    const float LoopLeft = 21.5f, LoopRight = 26.5f, LoopTop = -8.5f, LoopBottom = -11.5f;

    // 카메라: 이 높이 아래에서는 플레이어를 따라감
    const float FollowBelowY = -15.6f;

    [MenuItem("Tools/Stage02/2-2 재배치 적용 (Stage02-2_gb)")]
    static void Apply()
    {
        if (!EditorUtility.DisplayDialog("2-2 재배치 적용",
                "Stage02-2_gb 씬의 2-2 구간(2-2 포인트 ~ 2-3 포인트)을 스케치 설계대로 바꾸고 씬을 저장합니다.\n계속할까요?",
                "적용", "취소"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Transform room = FindRoot(scene, "2-2 (1)");
        if (room == null) { Fail("'2-2 (1)' 루트를 찾지 못했습니다."); return; }
        if (room.Find(GroupName) != null)
        {
            Fail("이미 적용된 씬입니다. 다시 하려면 Stage02.unity를 다시 복사한 뒤 실행하세요.");
            return;
        }

        Tilemap ground = Get<Tilemap>(room, "Grid/2-2 grid/Ground");
        Tilemap under = Get<Tilemap>(room, "Grid/2-2 grid Under/UnderGround");
        if (ground == null || under == null) return;

        TileBase top = ground.GetTile(Cell(ground, 19, -16));      // 웅덩이 바닥 윗줄
        TileBase body = ground.GetTile(Cell(ground, 19, -18));     // 웅덩이 바닥 속
        if (top == null || body == null) { Fail("기준 타일(19,-16 / 19,-18)을 읽지 못했습니다."); return; }

        var group = new GameObject(GroupName).transform;
        group.SetParent(room, false);
        Undo.RegisterCreatedObjectUndo(group.gameObject, "2-2 redesign");

        EditUpperTerrain(ground, under, body);
        SplitFallingBoard(room);
        PoisonLower pitDrain = SetupSecondDrain(room);
        if (pitDrain == null) return;
        SetupCeilingLever(room, group, pitDrain);
        SetupPitFloor(room, group, pitDrain);
        RaiseElevator(room);
        SetupLoopPlatforms(room, group);

        if (!BuildDropper(room, group)) return;
        SetupCamera(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[2-2 재배치] 적용 완료 (Stage02-2_gb 저장됨)");
    }

    // ===== 위쪽 방 지형 =====

    static void EditUpperTerrain(Tilemap ground, Tilemap under, TileBase body)
    {
        Undo.RecordObject(ground, "2-2 upper terrain");
        Undo.RecordObject(under, "2-2 upper terrain");

        // 위쪽 출구 막기: 엘리베이터 옆 x32 칸, y-9 ~ -6
        for (int y = -9; y <= -7; y++)
            ground.SetTile(Cell(ground, 32, y), body);

        // 왼쪽 위 레버 선반 끝 1칸 줄임 (x20 칸) → 회전 발판 왼쪽 끝(x20.5)과 0.5칸 간격
        ground.SetTile(Cell(ground, 20, -9), null);

        // 구덩이 1칸 넓힘 (x22 칸, 바닥 -16 ~ 아래 구간 천장 -20)
        for (int y = -21; y <= -16; y++)
        {
            for (int x = PitMinX; x <= PitMaxX; x++)
            {
                ground.SetTile(Cell(ground, x, y), null);
                under.SetTile(Cell(under, x, y), null);
            }
        }

        // 아래 구간 천장 밑에 매달린 턱(-21 줄) 제거 → 천장 -20으로 깔끔하게
        for (int x = 17; x <= 31; x++)
            ground.SetTile(Cell(ground, x, -21), null);
    }

    // 웅덩이 바닥 그림+충돌(FallingBoard)을 구덩이 양옆 두 장으로 나눔
    static void SplitFallingBoard(Transform room)
    {
        Transform board = room.Find("FallingBoard");
        if (board == null) { Debug.LogWarning("[2-2 재배치] FallingBoard가 없어 건너뜀"); return; }

        float width = board.lossyScale.x;
        float left = board.position.x - width * 0.5f;
        float right = board.position.x + width * 0.5f;

        GameObject rightPart = Object.Instantiate(board.gameObject, board.parent);
        rightPart.name = "FallingBoard (Right)";
        Undo.RegisterCreatedObjectUndo(rightPart, "2-2 board");
        PlaceBoard(rightPart.transform, PitMaxX + 1f, right);

        Undo.RecordObject(board, "2-2 board");
        board.name = "FallingBoard (Left)";
        PlaceBoard(board, left, PitMinX);
    }

    static void PlaceBoard(Transform t, float minX, float maxX)
    {
        Vector3 s = t.localScale;
        float parentX = t.parent != null ? t.parent.lossyScale.x : 1f;
        t.localScale = new Vector3((maxX - minX) / parentX, s.y, s.z);
        t.position = new Vector3((minX + maxX) * 0.5f, t.position.y, t.position.z);
    }

    // 2-2 독에 두 번째 배수(PoisonLower)를 붙임: 1차(기존 레버) -15.15까지 → 2차(천장 레버) 끝까지
    static PoisonLower SetupSecondDrain(Transform room)
    {
        Transform poisonT = room.Find("Poison");
        PoisonLower first = poisonT != null ? poisonT.GetComponent<PoisonLower>() : null;
        if (first == null) { Fail("'2-2 (1)/Poison'의 PoisonLower를 찾지 못했습니다."); return null; }

        var target = new GameObject("PoisonTarget Pit (Full Drain)").transform;
        target.SetParent(poisonT, false);
        target.position = new Vector3(24f, -16.5f, 0f);          // 독 바닥(-15.96)보다 아래 → 전부 빠지고 숨김
        Undo.RegisterCreatedObjectUndo(target.gameObject, "2-2 pit drain");

        PoisonLower second = Undo.AddComponent<PoisonLower>(poisonT.gameObject);
        EditorUtility.CopySerialized(first, second);
        var so = new SerializedObject(second);
        so.FindProperty("targetLevel").objectReferenceValue = target;
        so.FindProperty("hideWhenEmpty").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        RecordAll(poisonT.gameObject);
        return second;
    }

    // 천장 레버: 엘리베이터가 끝까지 올라가면 플레이어 머리 위에 닿음 (거꾸로 매달림)
    static void SetupCeilingLever(Transform room, Transform group, PoisonLower pitDrain)
    {
        GameObject lever = Spawn(LeverPath, group, "2-2 Pit Drain Lever (Ceiling)", CeilingLeverPos);
        lever.transform.rotation = Quaternion.Euler(0f, 0f, 180f);

        Lever comp = lever.GetComponentInChildren<Lever>();
        Transform firstLever = room.Find("2-2 Drain Lever");
        Lever firstComp = firstLever != null ? firstLever.GetComponentInChildren<Lever>() : null;
        if (firstComp != null)
        {
            lever.transform.localScale = firstLever.localScale;
            var src = new SerializedObject(firstComp);
            var dst = new SerializedObject(comp);
            foreach (string f in new[] { "soulOnly", "toggleWithT", "activateOnlyOnce" })
                dst.FindProperty(f).boolValue = src.FindProperty(f).boolValue;
            dst.ApplyModifiedPropertiesWithoutUndo();
        }

        ClearPersistent(comp.onActivated);
        UnityEventTools.AddVoidPersistentListener(comp.onActivated, new UnityAction(pitDrain.Lower));
        RecordAll(lever);
    }

    // ===== 구덩이 투명 바닥 =====
    // 구덩이 입구(바닥 윗면 -15)를 막는 보이지 않는 충돌 판. 천장 레버의 2차 배수가 끝나면 꺼짐(DisableWhenDrained)
    // → 물이 다 빠지기 전에는 구덩이로 떨어질 수 없음
    const string PitFloorName = "2-2 Pit Invisible Floor";
    const float PitFloorTop = -15f, PitFloorThickness = 0.5f;

    [MenuItem("Tools/Stage02/2-2 구덩이 투명 바닥 추가 (Stage02-2_gb)")]
    static void AddPitFloorMenu()
    {
        if (!EditorUtility.DisplayDialog("2-2 구덩이 투명 바닥 추가",
                "Stage02-2_gb의 구덩이 입구에 투명 바닥을 놓고, 천장 레버 배수가 끝나면 사라지게 연결한 뒤 씬을 저장합니다.\n계속할까요?",
                "적용", "취소"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Transform room = FindRoot(scene, "2-2 (1)");
        Transform group = room != null ? room.Find(GroupName) : null;
        if (group == null) { Fail("'2-2 (1)/2-2 Redesign (gb)'가 없습니다. 먼저 '2-2 재배치 적용'을 실행하세요."); return; }
        if (group.Find(PitFloorName) != null) { Fail("투명 바닥이 이미 있습니다."); return; }

        PoisonLower pitDrain = null;
        Transform poisonT = room.Find("Poison");
        if (poisonT != null)
        {
            foreach (PoisonLower pl in poisonT.GetComponents<PoisonLower>())
            {
                var t = new SerializedObject(pl).FindProperty("targetLevel").objectReferenceValue as Transform;
                if (t != null && t.name == "PoisonTarget Pit (Full Drain)") pitDrain = pl;
            }
        }
        if (pitDrain == null) { Fail("구덩이 2차 배수(PoisonTarget Pit (Full Drain)을 쓰는 PoisonLower)를 찾지 못했습니다."); return; }

        if (!SetupPitFloor(room, group, pitDrain)) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[2-2 재배치] 구덩이 투명 바닥 추가 완료 (Stage02-2_gb 저장됨)");
    }

    static bool SetupPitFloor(Transform room, Transform group, PoisonLower pitDrain)
    {
        // 구덩이 가로 범위: 바닥 그림 두 장(FallingBoard Left/Right) 사이. 없으면 칸 기준 x22~26
        float minX = PitMinX, maxX = PitMaxX + 1f;
        Transform left = room.Find("FallingBoard (Left)");
        Transform right = room.Find("FallingBoard (Right)");
        if (left != null && right != null)
        {
            minX = left.position.x + left.lossyScale.x * 0.5f;
            maxX = right.position.x - right.lossyScale.x * 0.5f;
        }
        if (maxX - minX < 0.5f) { Fail($"구덩이 범위가 이상합니다 (x {minX:0.##} ~ {maxX:0.##})."); return false; }

        // 양옆 바닥에 0.05씩 걸쳐서 틈 없이 막음
        minX -= 0.05f; maxX += 0.05f;

        Tilemap ground = Get<Tilemap>(room, "Grid/2-2 grid/Ground");
        var floor = new GameObject(PitFloorName);
        floor.transform.SetParent(group, false);
        floor.transform.position = new Vector3((minX + maxX) * 0.5f, PitFloorTop - PitFloorThickness * 0.5f, 0f);
        if (ground != null)
        {
            floor.layer = ground.gameObject.layer;
            floor.tag = ground.gameObject.tag;
        }
        Undo.RegisterCreatedObjectUndo(floor, "2-2 pit floor");

        var box = floor.AddComponent<BoxCollider2D>();
        box.size = new Vector2(maxX - minX, PitFloorThickness);

        var watcher = floor.AddComponent<DisableWhenDrained>();
        var so = new SerializedObject(watcher);
        so.FindProperty("drain").objectReferenceValue = pitDrain;
        so.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log($"[2-2 재배치] 투명 바닥: x {minX:0.##} ~ {maxX:0.##}, y {PitFloorTop - PitFloorThickness:0.##} ~ {PitFloorTop:0.##}, 레이어 {LayerMask.LayerToName(floor.layer)}");
        return true;
    }

    static void RaiseElevator(Transform room)
    {
        Transform path = room.Find("Grid/2-2 grid/Moving Block/Elevator Path");
        Transform start = path != null ? path.Find("Elevator Start Point") : null;
        Transform end = path != null ? path.Find("Elevator End Point") : null;
        if (start == null || end == null) { Debug.LogWarning("[2-2 재배치] 엘리베이터 경로 점을 찾지 못함"); return; }

        Undo.RecordObject(end, "2-2 elevator");
        end.position = new Vector3(start.position.x, start.position.y + ElevatorRise, end.position.z);
    }

    // 예전 회전 발판(moving_boxes) 재사용: 2칸 폭, 사각 경로 반시계 방향
    static void SetupLoopPlatforms(Transform room, Transform group)
    {
        Transform boxes = room.Find("Grid/2-2 grid/moving_boxes");
        if (boxes == null) { Debug.LogWarning("[2-2 재배치] moving_boxes를 찾지 못함"); return; }
        Undo.RecordObject(boxes.gameObject, "2-2 loop");
        boxes.gameObject.SetActive(true);

        var points = new GameObject("2-2 Loop Points").transform;
        points.SetParent(group, false);
        Transform tl = Marker(points, "TL", new Vector2(LoopLeft, LoopTop));
        Transform bl = Marker(points, "BL", new Vector2(LoopLeft, LoopBottom));
        Transform br = Marker(points, "BR", new Vector2(LoopRight, LoopBottom));
        Transform tr = Marker(points, "TR", new Vector2(LoopRight, LoopTop));
        float midX = (LoopLeft + LoopRight) * 0.5f;

        // 위 발판: 위쪽 가운데에서 왼쪽으로 출발 / 아래 발판: 아래쪽 가운데에서 오른쪽으로 출발
        SetupLoopPlatform(boxes.Find("moving"), new Vector2(midX, LoopTop), new[] { tl, bl, br, tr });
        SetupLoopPlatform(boxes.Find("moving (1)"), new Vector2(midX, LoopBottom), new[] { br, tr, tl, bl });
    }

    static void SetupLoopPlatform(Transform platform, Vector2 visualCenter, Transform[] route)
    {
        if (platform == null) { Debug.LogWarning("[2-2 재배치] 회전 발판을 찾지 못함"); return; }
        Tilemap tm = platform.GetComponent<Tilemap>();
        Undo.RecordObject(tm, "2-2 loop");
        Undo.RecordObject(platform, "2-2 loop");

        // 2칸으로 넓힘 (기존 1칸 오른쪽에 같은 타일)
        Vector3Int cell = FirstTile(tm);
        tm.SetTile(cell + Vector3Int.right, tm.GetTile(cell));
        tm.CompressBounds();

        Vector2 center = TileCenter(tm);
        platform.position += (Vector3)(visualCenter - center);

        var mp = platform.GetComponent<MovingPlatform>();
        var so = new SerializedObject(mp);
        so.FindProperty("mode").intValue = (int)MovingPlatform.PathMode.Loop;
        so.FindProperty("startPoint").objectReferenceValue = null;
        SetPoints(so, route);
        so.FindProperty("speed").floatValue = 2.5f;
        so.FindProperty("waitTime").floatValue = 0f;
        so.FindProperty("moveOnStart").boolValue = true;
        so.ApplyModifiedProperties();
    }

    // ===== 아래 구간(드롭퍼): 변형 그리드 =====
    // 사용자가 깔아 둔 두 타일맵의 칸 크기를 그대로 이어 씀
    //   Under Platform  : 칸 0.5 × 0.95, 원점 (28.25, -17.31), Slippery(마찰 0) — 사선(좁은 계단)·벽·바닥
    //                     칸 (c, r) → x 28.25 + 0.5c ~ +0.5,  y -17.31 + 0.95r ~ +0.95
    //   UnderGround (1) : 칸 1.15 × 0.78 — 가시 발판 A·B·C (기존 그대로)
    //   2-2 Dropper Wedge (새로) : 칸 0.5 × 0.2, Slippery — 함정 칸 오른쪽 완만한 경사 (낮은 쪽이 함정 칸 입구)
    // 사선은 칸 폭 0.5(플레이어 0.59보다 좁음) + 마찰 0이라 서서 구경할 수 없고 미끄러짐
    //
    // 기존(사용자) 조각: A(x19.94~23.39 윗면 -23.22) · B(x26.84~31.44 윗면 -24.78) · C(왼쪽 벽~18.79 윗면 -25.56)
    //   Λ(꼭대기 x23.75~25.25 윗면 -24.91, 왼다리 바닥 -30.61) · 오른쪽 벽(x28.75~29.25, -26.81~-33.46) · 독 주머니 바닥(~32.25, 윗면 -32.51)
    //   ㅅ자 기둥(x19.75~20.25, 윗면 -31.56)
    // 추가: Λ 오른다리 연장 + 가시 선반 · ㅅ자 나머지 · 안전한 틈 · 함정 칸 · 경사 · 양쪽 바닥 가시 · 가시/톱날/독
    // 바닥 구조물 아래쪽 면은 -38.21 → 바닥 통로 높이 1.79 (플레이어 0.98)
    const float UpOriginX = 28.25f, UpOriginY = -17.31f, UpW = 0.5f, UpH = 0.95f;

    static float UX(int c) => UpOriginX + UpW * c;      // 칸 왼쪽 x
    static float UY(int r) => UpOriginY + UpH * r;      // 칸 아래쪽 y

    [MenuItem("Tools/Stage02/2-2 드롭퍼 다시 배치 (변형 그리드, Stage02-2_gb)")]
    static void RebuildDropperMenu()
    {
        if (!EditorUtility.DisplayDialog("2-2 드롭퍼 다시 배치",
                "Stage02-2_gb의 아래 구간(드롭퍼)을 변형 그리드 방식으로 다시 배치하고 씬을 저장합니다.\n" +
                "이전 스크립트가 만든 '2-2 Dropper' 타일맵·가시·톱날·독 주머니·함정 발판은 지우고 새로 만들며,\n" +
                "꺼져 있던 Under Platform · UnderGround (1)은 다시 켭니다. 계속할까요?", "적용", "취소"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Transform room = FindRoot(scene, "2-2 (1)");
        Transform group = room != null ? room.Find(GroupName) : null;
        if (group == null) { Fail("'2-2 (1)/2-2 Redesign (gb)'가 없습니다. 먼저 '2-2 재배치 적용'을 실행하세요."); return; }

        if (room.Find(DropperDoneMarker) != null || group.Find(DropperDoneMarker) != null)
        {
            Fail("드롭퍼가 이미 변형 그리드 방식으로 배치돼 있습니다. 다시 하려면 Stage02.unity를 다시 복사해 처음부터 실행하세요.");
            return;
        }

        // 이전 방식 결과물 정리
        foreach (string n in new[] { "2-2 Dropper Hazards", "2-2 Trap Pad", "2-2 Trap Wall Spike", "2-2 Trap Lid End" })
            DestroyChild(group, n);
        DestroyChild(room, "Grid/2-2 grid Under/2-2 Dropper");

        if (!BuildDropper(room, group)) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[2-2 재배치] 드롭퍼 다시 배치 완료 (Stage02-2_gb 저장됨)");
    }

    const string DropperDoneMarker = "2-2 Dropper (Deformed Grid)";

    static void DestroyChild(Transform parent, string path)
    {
        Transform t = parent.Find(path);
        if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
    }

    static bool BuildDropper(Transform room, Transform group)
    {
        Tilemap up = Get<Tilemap>(room, "Grid/2-2 grid Under/Under Platform");
        Tilemap ug1 = Get<Tilemap>(room, "Grid/2-2 grid Under/UnderGround (1)");
        if (up == null || ug1 == null) return false;

        // 사용자 조각 켜기 (예전 스크립트가 꺼 둔 경우)
        foreach (Tilemap tm in new[] { up, ug1 })
        {
            Undo.RecordObject(tm.gameObject, "2-2 dropper");
            tm.gameObject.SetActive(true);
        }

        TileBase top = up.GetTile(new Vector3Int(1, -11, 0));      // 오른쪽 벽 윗칸
        TileBase body = up.GetTile(new Vector3Int(1, -14, 0));     // 오른쪽 벽 가운데
        if (top == null || body == null) { Fail("Under Platform 기준 타일(칸 1,-11 / 1,-14)을 읽지 못했습니다."); return false; }

        var marker = new GameObject(DropperDoneMarker).transform;
        marker.SetParent(group, false);
        Undo.RegisterCreatedObjectUndo(marker.gameObject, "2-2 dropper");

        BuildDropperTerrain(up, top, body);
        Tilemap wedge = BuildWedge(up, top, body);
        SpawnDropperHazards(marker);
        SetupTrapCell(room, marker, top);
        return true;
    }

    static readonly List<Vector2Int> UpCells = new List<Vector2Int>();
    static void Add(int c, int r) => UpCells.Add(new Vector2Int(c, r));
    static void Row(int c0, int c1, int r) { for (int c = c0; c <= c1; c++) Add(c, r); }
    static void Col(int c, int r0, int r1) { for (int r = r0; r <= r1; r++) Add(c, r); }

    static void BuildDropperTerrain(Tilemap up, TileBase top, TileBase body)
    {
        UpCells.Clear();

        // Λ 오른다리 연장 (x25.75~26.75, -30.61 → -33.46) + 가시 선반 (x26.75~28.75, 윗면 -32.51)
        //   → Λ 오른쪽 사면으로 미끄러진 플레이어는 오른다리와 오른쪽 벽 사이로 떨어져 선반 가시에 죽음
        Col(-5, -17, -15); Col(-4, -17, -15);
        Row(-3, 0, -17);

        // ㅅ자 (기둥 x19.75~20.25 윗면 -31.56은 기존)
        //   왼쪽 짧은 사면(아래로 갈수록 왼쪽) → 왼쪽 바닥 가시로 미끄러짐
        //   오른쪽 사면(아래로 갈수록 오른쪽, x22.25까지) → 안전한 틈으로 미끄러짐
        Add(-18, -17);
        Row(-19, -16, -18);
        Row(-17, -15, -19);
        Row(-16, -14, -20);
        Row(-15, -13, -21);

        // 맨 아래 줄 (y -38.21 ~ -37.26): 왼쪽 바닥 가시 x16.75~22.25 (ㅅ자 밑동 포함)
        Row(-23, -13, -22);
        // 안전한 틈: x22.25 ~ 23.75 (폭 1.5) → 바닥 통로(y -40 ~ -38.21)로 떨어짐

        // 함정 칸: 왼벽 x23.75~25.25(위에 뚜껑이 놓임) · 안쪽 x25.25~26.75 · 오른벽 x26.75~27.25 · 윗면 -35.36
        Col(-9, -22, -20); Col(-8, -22, -20); Col(-7, -22, -20);
        Row(-6, -4, -22);
        Col(-3, -22, -20);

        // 오른쪽 바닥 가시 x27.25~32.25 (윗면 -37.26)
        Row(-2, 7, -22);

        Undo.RecordObject(up, "2-2 dropper");
        var set = new HashSet<Vector2Int>(UpCells);
        foreach (Vector3Int c in up.cellBounds.allPositionsWithin)
            if (up.HasTile(c)) set.Add(new Vector2Int(c.x, c.y));
        foreach (Vector2Int c in UpCells)
            up.SetTile(new Vector3Int(c.x, c.y, 0), set.Contains(c + Vector2Int.up) ? body : top);
        // 새 칸 위에 기존 칸이 놓인 경우를 위해 바로 아래 칸들의 윗면/속 타일도 맞춤
        foreach (Vector2Int c in UpCells)
        {
            Vector2Int below = c + Vector2Int.down;
            if (up.HasTile(new Vector3Int(below.x, below.y, 0)) && UpCells.Contains(below))
                up.SetTile(new Vector3Int(below.x, below.y, 0), body);
        }
    }

    // 함정 칸 오른벽 위(x27.25, -35.36)에서 오른쪽 위로 완만하게 올라가는 쐐기 (x27.25~28.75, 높이 0.6)
    // 위에 떨어지면 왼쪽(함정 칸 입구)으로 미끄러짐. 끝 위 여유 1.3 → 오른쪽으로 넘어가면 오른쪽 바닥 가시
    static Tilemap BuildWedge(Tilemap up, TileBase top, TileBase body)
    {
        GameObject go = Object.Instantiate(up.gameObject, up.transform.parent);
        go.name = "2-2 Dropper Wedge";
        Undo.RegisterCreatedObjectUndo(go, "2-2 dropper");
        Tilemap tm = go.GetComponent<Tilemap>();
        tm.ClearAllTiles();
        go.transform.localScale = new Vector3(0.5f, 0.2f, 1f);
        go.transform.position = new Vector3(UX(-2), UY(-19), 0f);   // (27.25, -35.36)

        for (int c = 0; c <= 2; c++)
            for (int r = 0; r <= c; r++)
                tm.SetTile(new Vector3Int(c, r, 0), r == c ? top : body);
        tm.CompressBounds();
        return tm;
    }

    static void SpawnDropperHazards(Transform parent)
    {
        var hz = new GameObject("2-2 Dropper Hazards").transform;
        hz.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(hz.gameObject, "2-2 dropper");

        // 가시 (피벗이 아래쪽 → 윗면 y에 놓음). 폭에 맞춰 개수·가로 크기 조정
        SpikeRow(hz, "A", 19.94f, 23.39f, -23.22f);
        SpikeRow(hz, "B", 26.84f, 31.44f, -24.78f);
        SpikeRow(hz, "C", 17f, 18.79f, -25.56f);
        SpikeRow(hz, "Peak", 23.75f, 25.25f, UY(-8));                 // Λ 꼭대기 -24.91
        SpikeRow(hz, "LeftFace1", 23.25f, 23.75f, UY(-9));            // Λ 왼쪽 사면 계단 -25.86
        SpikeRow(hz, "LeftFace2", 22.75f, 23.25f, UY(-10));           // -26.81
        SpikeRow(hz, "LeftFace3", 22.25f, 22.75f, UY(-11));           // -27.76
        SpikeRow(hz, "Shelf", UX(-3), UX(1), UY(-16));                // 가시 선반 x26.75~28.75, -32.51
        SpikeRow(hz, "FloorL", 17f, UX(-15), UY(-21));                // 왼쪽 바닥 x17~20.75, -37.26
        SpikeRow(hz, "FloorR", UX(-2), 32f, UY(-21));                 // 오른쪽 바닥 x27.25~32 (쐐기 아래 포함)

        // 톱날: 오른쪽 벽 꼭대기(29, -26.81)에 박힌 지름 1.4 (B 아래 0.44 여유)
        GameObject saw = Spawn(SawPath, hz, "2-2 Dropper Saw", new Vector2(29f, -26.7f));
        saw.transform.localScale = new Vector3(0.1225f, 0.1225f, 1f);
        RecordAll(saw);

        // 독 주머니: 오른쪽 벽 ~ 바깥벽 (x29.25~32), 바닥 -32.51, 수면 -31.01
        GameObject pocket = Spawn(PoisonPath, hz, "2-2 Dropper Poison Pocket", new Vector2(30.625f, UY(-16)));
        var water = pocket.GetComponentInChildren<PixelWater>();
        if (water != null)
        {
            Undo.RecordObject(water, "2-2 pocket");
            water.fill = 1f;
            water.Size = new Vector2(2.75f, 1.5f);
            water.Refresh();
        }
        RecordAll(pocket);
    }

    static void SpikeRow(Transform parent, string label, float x0, float x1, float topY)
    {
        float width = x1 - x0;
        int n = Mathf.Max(1, Mathf.RoundToInt(width));
        float w = width / n;
        for (int i = 0; i < n; i++)
        {
            GameObject s = Spawn(SpikePath, parent, $"Spike {label} {i}", new Vector2(x0 + w * (i + 0.5f), topY));
            s.transform.localScale = new Vector3(w, 1f, 1f);
        }
    }

    // ===== 함정 칸 =====
    // 칸 안쪽 x25.25~26.75, 바닥 -37.26, 입구 윗면 -35.36. 발판을 밟으면 왼벽 위 뚜껑(1.5칸)이 오른쪽으로 1.5 밀려와 입구를 덮음
    static void SetupTrapCell(Transform room, Transform parent, TileBase tile)
    {
        Transform underRoot = room.Find("Grid/2-2 grid Under");
        Transform lidT = underRoot.Find("2-2 Trap Lid");
        GameObject lidGo;
        if (lidT != null) lidGo = lidT.gameObject;
        else
        {
            Transform source = room.Find("Grid/2-2 grid/moving_boxes/moving");
            if (source == null) { Debug.LogWarning("[2-2 재배치] 뚜껑 원본(moving)을 찾지 못함"); return; }
            lidGo = Object.Instantiate(source.gameObject, underRoot);
            lidGo.name = "2-2 Trap Lid";
            Undo.RegisterCreatedObjectUndo(lidGo, "2-2 trap");
            foreach (Transform child in lidGo.transform)
                child.gameObject.SetActive(false);
        }
        foreach (var line in lidGo.GetComponents<PlatformPathLine>())
            Undo.DestroyObjectImmediate(line);

        // Under Platform과 같은 칸 크기·원점
        Undo.RecordObject(lidGo.transform, "2-2 trap");
        lidGo.transform.localScale = new Vector3(UpW, UpH, 1f);
        lidGo.transform.position = new Vector3(UpOriginX, UpOriginY, 0f);
        Tilemap tm = lidGo.GetComponent<Tilemap>();
        Undo.RecordObject(tm, "2-2 trap");
        tm.ClearAllTiles();
        for (int c = -9; c <= -7; c++)
            tm.SetTile(new Vector3Int(c, -19, 0), tile);              // x23.75~25.25, y -35.36~-34.41
        tm.CompressBounds();

        float lidCenterY = UY(-19) + UpH * 0.5f;
        Transform lidEnd = Marker(parent, "2-2 Trap Lid End", new Vector2(UX(-6) + 0.75f, lidCenterY));   // 오른쪽 1.5
        var mp = lidGo.GetComponent<MovingPlatform>();
        var so = new SerializedObject(mp);
        so.FindProperty("mode").intValue = (int)MovingPlatform.PathMode.Once;
        so.FindProperty("startPoint").objectReferenceValue = null;
        SetPoints(so, new[] { lidEnd });
        so.FindProperty("speed").floatValue = 8f;
        so.FindProperty("waitTime").floatValue = 0f;
        so.FindProperty("moveOnStart").boolValue = false;
        so.ApplyModifiedProperties();

        // 빨간 발판: 칸 바닥(-37.26) 가운데, 2-2 버튼과 같은 크기
        GameObject pad = Spawn(ButtonPath, parent, "2-2 Trap Pad", new Vector2(26f, UY(-21) - 0.07f));
        Transform refButton = room.Find("Button");
        if (refButton != null) pad.transform.localScale = refButton.localScale;
        WeightButton wb = pad.GetComponentInChildren<WeightButton>();
        ClearPersistent(wb.onPressed);
        ClearPersistent(wb.onReleased);
        UnityEventTools.AddVoidPersistentListener(wb.onPressed, new UnityAction(mp.StartMoving));
        RecordAll(pad);

        // 안쪽 왼벽 가시 (오른쪽을 향함, 바닥 높이). 걸어서 닿으면 죽음
        GameObject spike = Spawn(SpikePath, parent, "2-2 Trap Wall Spike", new Vector2(UX(-6), UY(-21) + 0.5f));
        spike.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
    }

    // ===== 카메라 =====

    static void SetupCamera(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (StageViewController view in root.GetComponentsInChildren<StageViewController>(true))
            {
                var so = new SerializedObject(view);
                SerializedProperty views = so.FindProperty("views");
                for (int i = 0; i < views.arraySize; i++)
                {
                    SerializedProperty v = views.GetArrayElementAtIndex(i);
                    if (v.FindPropertyRelative("name").stringValue != "2-2") continue;
                    v.FindPropertyRelative("followBelowHeight").boolValue = true;
                    v.FindPropertyRelative("followAtOrAboveHeight").boolValue = false;
                    v.FindPropertyRelative("followHeight").floatValue = FollowBelowY;
                    v.FindPropertyRelative("followHeightMarker").objectReferenceValue = null;
                    v.FindPropertyRelative("followOrthographicSize").floatValue = 6f;
                    v.FindPropertyRelative("useHeightCameraCenter").boolValue = false;
                    so.ApplyModifiedProperties();
                    return;
                }
            }
        }
        Debug.LogWarning("[2-2 재배치] StageViewController의 '2-2' 뷰를 찾지 못함 (카메라 따라가기 미적용)");
    }

    // ===== 공용 =====

    static Vector3Int Cell(Tilemap tm, int x, int y) => tm.WorldToCell(new Vector3(x + 0.5f, y + 0.5f, 0f));

    static Vector3Int FirstTile(Tilemap tm)
    {
        foreach (Vector3Int c in tm.cellBounds.allPositionsWithin)
            if (tm.HasTile(c)) return c;
        return Vector3Int.zero;
    }

    static Vector2 TileCenter(Tilemap tm)
    {
        bool found = false;
        var b = new Bounds();
        foreach (Vector3Int c in tm.cellBounds.allPositionsWithin)
        {
            if (!tm.HasTile(c)) continue;
            Vector3 min = tm.CellToWorld(c);
            Vector3 max = tm.CellToWorld(c + new Vector3Int(1, 1, 0));
            if (!found) { b = new Bounds(min, Vector3.zero); found = true; }
            b.Encapsulate(min);
            b.Encapsulate(max);
        }
        return b.center;
    }

    static void SetPoints(SerializedObject so, Transform[] route)
    {
        SerializedProperty p = so.FindProperty("points");
        p.arraySize = route.Length;
        for (int i = 0; i < route.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = route[i];
    }

    static T Get<T>(Transform root, string path) where T : Component
    {
        Transform t = root.Find(path);
        T c = t != null ? t.GetComponent<T>() : null;
        if (c == null) Fail($"'{root.name}/{path}'에서 {typeof(T).Name}을 찾지 못했습니다.");
        return c;
    }

    static void Fail(string message)
    {
        Debug.LogError("[2-2 재배치] " + message);
        EditorUtility.DisplayDialog("2-2 재배치", message, "확인");
    }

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
            throw new System.IO.FileNotFoundException($"[2-2 재배치] 프리팹이 없습니다: {prefabPath}");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = new Vector3(position.x, position.y, 0f);
        Undo.RegisterCreatedObjectUndo(go, "2-2 redesign");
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
