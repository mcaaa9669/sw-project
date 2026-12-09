using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Stage02 2-2 지하를 백업(Stage02-2_gb)에서 옮긴 뒤 끊긴 연결 복구 — 메뉴: Tools > Stage02 > 2-2 지하 연결 복구 (Stages/Stage02)
//
// 대상: Assets/Scenes/Stages/Stage02.unity
// 1) 독 2차 배수(완전 배수): 2-2 (1)/Poison에 PoisonLower를 하나 더 붙이고, 목표 마커 "PoisonTarget Pit (Full Drain)"을 만듦
//    (백업과 같은 값: 마커 로컬 (-1.540391, -0.704534), lowerSpeed 2, hideWhenEmpty 켬)
// 2) 천장 레버(2-2 Pit Drain Lever (Ceiling)) onActivated → 2차 배수 Lower
// 3) 구덩이 투명 바닥(2-2 Pit Invisible Floor) DisableWhenDrained.drain → 2차 배수
//    → 천장 레버로 구덩이 물까지 다 빠지기 전에는 구덩이로 떨어지지 않음
// 4) 함정 발판(2-2 Trap Pad) WeightButton.onPressed → 2-2 Trap Lid MovingPlatform.StartMoving
// 5) 2-2 빨간 버튼(2-2 (1)/Button) PressureButton의 BeginHoldEmpty/EndHoldEmpty 연결 제거 (백업 방식으로: 완전 배수는 천장 레버만)
//    WeightButton의 엘리베이터 연결(BeginPressure/EndPressure)은 그대로 둠
// 6) Main Camera StageViewController "2-2" 뷰: 높이 -15.6 아래로 떨어지면 카메라가 따라감 (Follow Below Height)
// 모든 변경은 Undo 한 번(Ctrl+Z)으로 되돌릴 수 있음. 씬 저장은 직접 (Ctrl+S).
public static class Stage02_22UndergroundRelink
{
    const string ScenePath = "Assets/Scenes/Stages/Stage02.unity";
    const string RootName = "2-2 (1)";
    const string FullDrainTargetName = "PoisonTarget Pit (Full Drain)";
    static readonly Vector3 FullDrainTargetLocal = new Vector3(-1.540391f, -0.70453405f, 0f);

    [MenuItem("Tools/Stage02/2-2 지하 연결 복구 (Stages/Stage02)")]
    static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) { Fail($"{ScenePath} 씬을 열고 실행하세요.\n지금 씬: {scene.path}"); return; }

        Transform root = FindRoot(scene, RootName);
        Transform poisonT = Find(root, "Poison");
        Transform ceilingT = Find(root, "2-2 Redesign (gb)/2-2 Pit Drain Lever (Ceiling)");
        Transform floorT = Find(root, "2-2 Redesign (gb)/2-2 Pit Invisible Floor");
        Transform padT = Find(root, "2-2 Redesign (gb)/2-2 Dropper (Deformed Grid)/2-2 Trap Pad");
        Transform lidT = Find(root, "Grid/2-2 grid Under/2-2 Trap Lid");
        Transform buttonT = Find(root, "Button");
        Transform camT = FindRoot(scene, "Main Camera");

        Lever ceiling = ceilingT != null ? ceilingT.GetComponentInChildren<Lever>(true) : null;
        DisableWhenDrained floor = floorT != null ? floorT.GetComponent<DisableWhenDrained>() : null;
        WeightButton pad = padT != null ? padT.GetComponentInChildren<WeightButton>(true) : null;
        MovingPlatform lid = lidT != null ? lidT.GetComponent<MovingPlatform>() : null;
        PressureButton redButton = buttonT != null ? buttonT.GetComponentInChildren<PressureButton>(true) : null;
        StageViewController view = camT != null ? camT.GetComponent<StageViewController>() : null;

        string missing = "";
        if (poisonT == null) missing += "\n- Poison";
        if (ceiling == null) missing += "\n- 2-2 Pit Drain Lever (Ceiling) (Lever)";
        if (floor == null) missing += "\n- 2-2 Pit Invisible Floor (DisableWhenDrained)";
        if (pad == null) missing += "\n- 2-2 Trap Pad (WeightButton)";
        if (lid == null) missing += "\n- 2-2 Trap Lid (MovingPlatform)";
        if (redButton == null) missing += "\n- Button (PressureButton)";
        if (view == null) missing += "\n- Main Camera (StageViewController)";
        if (missing.Length > 0) { Fail("다음을 찾지 못했습니다:" + missing); return; }

        Undo.SetCurrentGroupName("2-2 지하 연결 복구");
        int group = Undo.GetCurrentGroup();

        // 1) 2차 배수 마커 + PoisonLower
        Transform fullTarget = poisonT.Find(FullDrainTargetName);
        if (fullTarget == null)
        {
            var go = new GameObject(FullDrainTargetName);
            Undo.RegisterCreatedObjectUndo(go, FullDrainTargetName);
            Undo.SetTransformParent(go.transform, poisonT, FullDrainTargetName);
            fullTarget = go.transform;
        }
        Undo.RecordObject(fullTarget, FullDrainTargetName);
        fullTarget.localPosition = FullDrainTargetLocal;
        fullTarget.localRotation = Quaternion.identity;
        fullTarget.localScale = Vector3.one;

        PoisonLower fullDrain = null;
        foreach (var pl in poisonT.GetComponents<PoisonLower>())
            if (new SerializedObject(pl).FindProperty("targetLevel").objectReferenceValue == fullTarget) { fullDrain = pl; break; }
        if (fullDrain == null) fullDrain = Undo.AddComponent<PoisonLower>(poisonT.gameObject);
        var dso = new SerializedObject(fullDrain);
        dso.FindProperty("targetLevel").objectReferenceValue = fullTarget;
        dso.FindProperty("lowerSpeed").floatValue = 2f;
        dso.FindProperty("hideWhenEmpty").boolValue = true;
        dso.FindProperty("lowerInSpiritWorld").boolValue = false;
        dso.FindProperty("holdEmptyOnlyAfterDrain").boolValue = true;
        dso.ApplyModifiedProperties();

        // 2) 천장 레버 → 2차 배수
        Undo.RecordObject(ceiling, "Ceiling lever");
        Rewire(ceiling.onActivated, fullDrain, nameof(PoisonLower.Lower), fullDrain.Lower);
        PrefabUtility.RecordPrefabInstancePropertyModifications(ceiling);

        // 3) 투명 바닥 → 2차 배수가 끝나면 꺼짐
        var fso = new SerializedObject(floor);
        fso.FindProperty("drain").objectReferenceValue = fullDrain;
        fso.ApplyModifiedProperties();
        if (!floorT.gameObject.activeSelf)
        {
            Undo.RecordObject(floorT.gameObject, "Pit floor");
            floorT.gameObject.SetActive(true);
        }

        // 4) 함정 발판 → 뚜껑 출발
        Undo.RecordObject(pad, "Trap pad");
        Rewire(pad.onPressed, lid, nameof(MovingPlatform.StartMoving), lid.StartMoving);
        PrefabUtility.RecordPrefabInstancePropertyModifications(pad);

        // 5) 빨간 버튼 누르는 동안 비우기 연결 제거
        Undo.RecordObject(redButton, "Red button");
        int removed = RemoveCalls(redButton.onPressed, nameof(PoisonLower.BeginHoldEmpty))
                    + RemoveCalls(redButton.onReleased, nameof(PoisonLower.EndHoldEmpty));
        PrefabUtility.RecordPrefabInstancePropertyModifications(redButton);

        // 6) 카메라: 2-2 뷰에서 -15.6 아래로 내려가면 따라감
        var vso = new SerializedObject(view);
        var views = vso.FindProperty("views");
        bool viewSet = false;
        for (int i = 0; i < views.arraySize; i++)
        {
            var v = views.GetArrayElementAtIndex(i);
            if (v.FindPropertyRelative("name").stringValue != "2-2") continue;
            v.FindPropertyRelative("followBelowHeight").boolValue = true;
            v.FindPropertyRelative("followHeight").floatValue = -15.6f;
            viewSet = true;
        }
        vso.ApplyModifiedProperties();

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = poisonT.gameObject;
        Debug.Log($"[2-2 지하 연결 복구] 완료. 2차 배수 마커 y={fullTarget.position.y:0.00}, " +
                  $"빨간 버튼 비우기 연결 {removed}개 제거, 카메라 2-2 뷰 {(viewSet ? "설정" : "못 찾음")}. 확인 후 저장하세요.", poisonT);
        if (!viewSet) Fail("Main Camera의 StageViewController에서 이름이 \"2-2\"인 뷰를 찾지 못했습니다. 나머지는 적용됐습니다.");
    }

    // 대상이 빠졌거나 같은 메서드를 부르는 기존 연결은 지우고 새로 하나 연결
    static void Rewire(UnityEvent evt, Object target, string method, UnityAction call)
    {
        for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
            if (evt.GetPersistentTarget(i) == null || evt.GetPersistentMethodName(i) == method)
                UnityEventTools.RemovePersistentListener(evt, i);
        UnityEventTools.AddPersistentListener(evt, call);
    }

    static int RemoveCalls(UnityEvent evt, string method)
    {
        int n = 0;
        for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
            if (evt.GetPersistentMethodName(i) == method) { UnityEventTools.RemovePersistentListener(evt, i); n++; }
        return n;
    }

    static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == name) return go.transform;
        return null;
    }

    static Transform Find(Transform root, string path) => root != null ? root.Find(path) : null;

    static void Fail(string msg) => EditorUtility.DisplayDialog("2-2 지하 연결 복구", msg, "확인");
}
