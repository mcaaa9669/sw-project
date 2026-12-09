using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Stage02-2_gb 씬에서 2-2 지하 세트만 남기고 나머지를 지움 (메인 스테이지로 복사·붙여넣기용)
// 메뉴: Tools > Stage02 > 2-2 지하만 남기기 (복사용, Stage02-2_gb)
//
// 남기는 것 (계층 구조 그대로, 타일맵은 Grid 부모가 있어야 해서 2-2 (1) > Grid 구조 유지):
//   2-2 (1)
//     2-2 Redesign (gb)   — Dropper, Trap Lid End, Pit Invisible Floor, Pit Drain Lever (Loop Points는 위층 발판용이라 지움)
//     Grid / 2-2 grid Under — UnderGround 타일맵, 2-2 Trap Lid, Under Platform, Dropper Wedge
//     Poison, 2-2 Drain Lever, 2-2 Spirit Crate
// 나머지 루트 오브젝트(2-1, 2-3 Under, 카메라, 플레이어, HUD 등)와 2-2 위층(2-2 grid, FallingBoard, Button, 2-3 Entry Checkpoint)은 지움.
//
// 지우기는 Undo로 묶여 있어 Ctrl+Z 한 번으로 되돌릴 수 있음. 씬은 저장하지 않음 —
// 복사해서 메인 씬에 붙여넣은 뒤, 이 씬을 닫을 때 "Don't Save"를 누르면 원본이 그대로 남음.
public static class Stage02_22UndergroundCopyPrep
{
    const string ScenePath = "Assets/Scenes/Test/Temp/Stage02-2_gb.unity";
    const string RootName = "2-2 (1)";

    static readonly HashSet<string> KeepUnderRoot = new HashSet<string>
    {
        "2-2 Redesign (gb)", "Grid", "Poison", "2-2 Drain Lever", "2-2 Spirit Crate",
    };

    [MenuItem("Tools/Stage02/2-2 지하만 남기기 (복사용, Stage02-2_gb)")]
    static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("2-2 지하만 남기기", $"{ScenePath} 씬을 열고 실행하세요.\n지금 씬: {scene.path}", "확인");
            return;
        }

        GameObject root = null;
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == RootName) { root = go; break; }
        if (root == null)
        {
            EditorUtility.DisplayDialog("2-2 지하만 남기기", $"루트에서 '{RootName}'을 찾지 못했습니다.", "확인");
            return;
        }

        Transform grid = root.transform.Find("Grid");
        if (grid == null || grid.Find("2-2 grid Under") == null)
        {
            EditorUtility.DisplayDialog("2-2 지하만 남기기", $"'{RootName}/Grid/2-2 grid Under'를 찾지 못했습니다.", "확인");
            return;
        }

        if (!EditorUtility.DisplayDialog("2-2 지하만 남기기",
                "2-2 지하 세트만 남기고 나머지를 지웁니다.\nCtrl+Z로 되돌릴 수 있고, 씬은 저장하지 않습니다.",
                "지우기", "취소"))
            return;

        var toDelete = new List<GameObject>();

        foreach (GameObject go in scene.GetRootGameObjects())
            if (go != root) toDelete.Add(go);

        foreach (Transform child in root.transform)
            if (!KeepUnderRoot.Contains(child.name)) toDelete.Add(child.gameObject);

        foreach (Transform child in grid)
            if (child.name != "2-2 grid Under") toDelete.Add(child.gameObject);

        Transform redesign = root.transform.Find("2-2 Redesign (gb)");
        Transform loopPoints = redesign != null ? redesign.Find("2-2 Loop Points") : null;
        if (loopPoints != null) toDelete.Add(loopPoints.gameObject);

        Undo.SetCurrentGroupName("2-2 지하만 남기기");
        int group = Undo.GetCurrentGroup();
        foreach (GameObject go in toDelete)
            if (go != null) Undo.DestroyObjectImmediate(go);
        Undo.CollapseUndoOperations(group);

        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);
        Debug.Log($"[2-2 지하만 남기기] {toDelete.Count}개 지움. '{RootName}'을 복사해서 메인 씬에 붙여넣으세요. 이 씬은 저장하지 마세요.");
    }
}
