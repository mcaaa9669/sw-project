using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 스토리 연결 도구 — 메뉴: Tools > Story
//
//   Stage02 대사·출구 연결: Stage02에 대화창과 대사(시작 / 2-2 진입 / 2-3 진입)를 넣고,
//                          끝에 출구 프리팹(StageExit Stage02 to Ending)을 놓는다. (닿으면 → Ending 컷씬 → Title)
//
// Stage01은 이 도구로 건드리지 않는다. Stage01 끝에는
//   Assets/Prefabs/Objects/StageExit Stage01 to Cutscene.prefab 을 끌어다 놓기만 하면 된다.
//
// 여러 번 눌러도 같은 오브젝트를 다시 쓰므로 중복으로 생기지 않는다. (손으로 옮긴 출구 위치도 그대로 둠)
// 출구는 마지막 구간 화면의 오른쪽 끝에 임시로 놓이니, 선택된 출구를 실제 끝 지점으로 옮기고 씬을 저장할 것.
public static class StoryWiring
{
    const string Stage02Path = "Assets/Scenes/Stages/Stage02.unity";
    const string DialogueFolder = "Assets/Data/Dialogue/";
    const string DialogueBoxPrefabPath = "Assets/Prefabs/UI/DialogueBoxCanvas.prefab";
    const string EndingExitPrefabPath = "Assets/Prefabs/Objects/StageExit Stage02 to Ending.prefab";
    const string StoryRootName = "Story";
    const float CameraAspect = 16f / 9f;

    [MenuItem("Tools/Story/Stage02 대사·출구 연결 (→ 엔딩)")]
    static void WireStage02()
    {
        if (!OpenScene(Stage02Path)) return;

        var view = Object.FindFirstObjectByType<StageViewController>(FindObjectsInactive.Include);
        if (view == null)
        {
            EditorUtility.DisplayDialog("스토리 연결", "Stage02에서 StageViewController를 찾을 수 없습니다.", "확인");
            return;
        }

        DialogueBox box = EnsureDialogueBox();
        if (box == null) return;

        DialoguePlayer opening = EnsureDialogue(box, "Stage02 Opening");
        DialoguePlayer enter22 = EnsureDialogue(box, "Stage02 Enter 2-2");
        DialoguePlayer enter23 = EnsureDialogue(box, "Stage02 Enter 2-3");

        var so = new SerializedObject(view);
        so.FindProperty("openingDialogue").objectReferenceValue = opening;
        string missing = "";
        if (!SetEntryDialogue(so, "2-2", enter22)) missing += " 2-2";
        if (!SetEntryDialogue(so, "2-3", enter23)) missing += " 2-3";
        so.ApplyModifiedProperties();

        GameObject exit = EnsureExit(EndingExitPrefabPath);
        if (exit == null) return;
        Finish(exit, "Stage02에 대사와 출구를 연결했습니다.\n\n" +
                     "· 시작 대사: StageViewController > Opening Dialogue\n" +
                     "· 2-2 / 2-3 진입 대사: Views > 해당 구간 > Entry Dialogue\n" +
                     (missing.Length > 0 ? $"  (구간을 못 찾음:{missing} — Views 이름을 확인하세요)\n" : "") +
                     "\n선택된 'Stage Exit' 오브젝트를 스테이지 실제 끝 지점으로 옮기고 씬을 저장하세요.");
    }

    static bool OpenScene(string path)
    {
        if (SceneManager.GetActiveScene().path == path)
            return true;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return false;
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        return true;
    }

    static Transform StoryRoot()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject root = scene.GetRootGameObjects().FirstOrDefault(go => go.name == StoryRootName);
        if (root == null)
        {
            root = new GameObject(StoryRootName);
            Undo.RegisterCreatedObjectUndo(root, "Create Story Root");
        }
        return root.transform;
    }

    static GameObject EnsureChild(string name)
    {
        Transform root = StoryRoot();
        Transform child = root.Find(name);
        if (child != null) return child.gameObject;

        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(root, false);
        return go;
    }

    static DialogueBox EnsureDialogueBox()
    {
        var box = Object.FindFirstObjectByType<DialogueBox>(FindObjectsInactive.Include);
        if (box != null) return box;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DialogueBoxPrefabPath);
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("스토리 연결", $"대화창 프리팹을 찾을 수 없습니다.\n{DialogueBoxPrefabPath}", "확인");
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instance, "Add Dialogue Box");
        return instance.GetComponentInChildren<DialogueBox>(true);
    }

    static DialoguePlayer EnsureDialogue(DialogueBox box, string scriptName)
    {
        GameObject go = EnsureChild("Dialogue - " + scriptName);
        var player = go.GetComponent<DialoguePlayer>();
        if (player == null) player = Undo.AddComponent<DialoguePlayer>(go);

        var script = AssetDatabase.LoadAssetAtPath<TextAsset>(DialogueFolder + scriptName + ".txt");
        if (script == null)
            Debug.LogWarning($"[Story] 대본을 찾을 수 없습니다: {DialogueFolder}{scriptName}.txt");

        var so = new SerializedObject(player);
        so.FindProperty("dialogueBox").objectReferenceValue = box;
        so.FindProperty("script").objectReferenceValue = script;
        so.FindProperty("playOnStart").boolValue = false;
        so.FindProperty("playOnce").boolValue = true;
        so.ApplyModifiedProperties();
        return player;
    }

    static bool SetEntryDialogue(SerializedObject view, string section, DialoguePlayer dialogue)
    {
        SerializedProperty views = view.FindProperty("views");
        for (int i = 0; i < views.arraySize; i++)
        {
            SerializedProperty element = views.GetArrayElementAtIndex(i);
            if (element.FindPropertyRelative("name").stringValue != section) continue;
            element.FindPropertyRelative("entryDialogue").objectReferenceValue = dialogue;
            return true;
        }
        return false;
    }

    // 출구 프리팹을 Story 아래에 하나만 둔다. (이미 있으면 그대로 사용)
    static GameObject EnsureExit(string prefabPath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("스토리 연결", $"출구 프리팹을 찾을 수 없습니다.\n{prefabPath}", "확인");
            return null;
        }

        Transform root = StoryRoot();
        Transform existing = root.Find(prefab.name);
        if (existing != null) return existing.gameObject;

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
        Undo.RegisterCreatedObjectUndo(go, "Add " + prefab.name);
        go.transform.position = GuessExitPosition();
        return go;
    }

    // 마지막 구간 화면의 오른쪽 끝 (임시 위치)
    static Vector3 GuessExitPosition()
    {
        var view = Object.FindFirstObjectByType<StageViewController>(FindObjectsInactive.Include);
        if (view == null) return Vector3.zero;

        var views = new SerializedObject(view).FindProperty("views");
        if (views == null || views.arraySize == 0) return view.transform.position;

        SerializedProperty last = views.GetArrayElementAtIndex(views.arraySize - 1);
        string lastName = last.FindPropertyRelative("name").stringValue;
        Vector2 center = last.FindPropertyRelative("cameraCenter").vector2Value;
        foreach (var marker in Object.FindObjectsByType<StageViewCenter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (marker.StageName == lastName)
            {
                center = marker.transform.position;
                break;
            }
        }

        float size = last.FindPropertyRelative("orthographicSize").floatValue;
        if (size <= 0f && view.TryGetComponent(out Camera cam)) size = cam.orthographicSize;
        return new Vector3(center.x + size * CameraAspect - 1f, center.y, 0f);
    }

    static void Finish(GameObject exit, string message)
    {
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = exit;
        EditorGUIUtility.PingObject(exit);
        SceneView.lastActiveSceneView?.FrameSelected();
        EditorUtility.DisplayDialog("스토리 연결", message, "확인");
    }
}
