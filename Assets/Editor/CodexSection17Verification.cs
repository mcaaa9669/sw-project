using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CodexSection17Verification
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly string Result = Path.GetFullPath("ArtPreviews/Stage01Fixes/Section17DeathPositionVerification.txt");
    static CodexSection17Verification() { EditorApplication.delayCall += Verify; }
    static void Verify()
    {
        if (File.Exists(Result)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorApplication.delayCall += Verify; return; }
        Scene preview = default;
        try
        {
            ApplyToOpenScene();
            preview = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Stages/Stage01.unity");
            StageViewController controller = null;
            foreach (var root in preview.GetRootGameObjects())
                if (root.GetComponentInChildren<StageViewController>(true) is StageViewController found) controller = found;
            Check(controller != null, "Stage camera missing");
            var views = (StageViewController.View[])typeof(StageViewController).GetField("views", Private).GetValue(controller);
            var view = Array.Find(views, v => v.name == "1-7");
            Check(view != null && view.cameraMode == StageViewController.ViewMode.Fixed, "1-7 is not fixed");
            Check(Vector2.Distance(view.cameraCenter, new Vector2(116.04f, 7.94f)) < .001f && view.orthographicSize == 6f, "Camera framing mismatch");
            Check(!view.followBelowHeight && view.followAtOrAboveHeight && !view.shiftCameraAtPlayerX &&
                view.followHeight == 6.5f && view.followOrthographicSize == 5f && !view.useHeightCameraCenter,
                "Height follow settings mismatch");
            var tracked = (Transform)typeof(StageViewController).GetField("player", Private).GetValue(controller);
            var before = tracked.localPosition;
            var shouldFollow = typeof(StageViewController).GetMethod("ShouldFollowAtHeight", Private);
            tracked.localPosition = new Vector3(before.x,6.49f,before.z);
            Check(!(bool)shouldFollow.Invoke(controller,new object[]{view}),"Camera followed below threshold");
            tracked.localPosition = new Vector3(before.x,6.5f,before.z);
            Check((bool)shouldFollow.Invoke(controller,new object[]{view}),"Camera did not follow at threshold");
            tracked.localPosition = new Vector3(before.x,6.74f,before.z);
            Check((bool)shouldFollow.Invoke(controller,new object[]{view}),"Camera did not follow above threshold");
            tracked.localPosition = before;
            Check(view.leftExitBarrier != null && !view.leftExitBarrier.isTrigger && !view.leftExitBarrier.enabled &&
                view.leftExitBarrier.size.y >= 200f && view.tightenLeftExitBarrierAfterEntry, "Left boundary invalid");
            Check(view.leftExitBarrier.GetComponent<RespawnPoint>() == null, "Boundary uses checkpoint trigger");
            var cameraParent = controller.transform.parent;
            Check(Vector2.Distance((Vector2)cameraParent.TransformPoint(new Vector3(68.34f,5.84f,0)),view.cameraCenter)<.001f,
                "Screenshot local-to-world conversion mismatch");
            var scenePlayer = tracked.GetComponent<PlayerController>();
            var viewIndex = typeof(StageViewController).GetField("currentView", Private);
            var originalIndex = viewIndex.GetValue(controller);
            var deathPoint = new Vector3(117.3f,9.2f,tracked.position.z);
            var originalPosition = tracked.position;
            tracked.position = deathPoint;
            viewIndex.SetValue(controller,Array.IndexOf(views,view));
            var soulPosition = typeof(PlayerController).GetMethod("GetShelllessSoulStartPosition",Private);
            Check(Vector3.Distance((Vector3)soulPosition.Invoke(scenePlayer,new object[]{DeathType.Fire}),deathPoint)<.001f,
                "1-7 shell-free spirit entry moved away from death position");
            viewIndex.SetValue(controller,0);
            var respawnPosition = typeof(PlayerController).GetMethod("GetRespawnPosition",Private);
            Check(Vector3.Distance((Vector3)soulPosition.Invoke(scenePlayer,new object[]{DeathType.Fire}),
                (Vector3)respawnPosition.Invoke(scenePlayer,null))<.001f,"Other sections' shell-free entry changed");
            tracked.position = originalPosition;
            viewIndex.SetValue(controller,originalIndex);
            var playerAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            var playerObject = (GameObject)PrefabUtility.InstantiatePrefab(playerAsset, preview);
            var player = playerObject.GetComponent<PlayerController>();
            typeof(PlayerController).GetField("soulWorldOnFall", Private).SetValue(player, false);
            var eligible = typeof(PlayerController).GetMethod("ShouldEnterSoulWorldWithoutShell", Private);
            Check((bool)eligible.Invoke(player,new object[]{DeathType.Fire}), "Fire incorrectly depends on fall option");
            Check(!(bool)eligible.Invoke(player,new object[]{DeathType.Fall}), "Fall option no longer respected");
            var shell = typeof(PlayerController).GetMethod("SpawnShellFor", Private).Invoke(player,new object[]{DeathType.Fire,null,null,null});
            Check(shell == null, "Fire spawned a shell");
            File.WriteAllText(Result,"PASS: 1-7 imported camera matches screenshot local (68.34,5.84) -> world (116.04,7.94), fixed size6 below local Y6.5; player-centered size5 at/above local Y6.5. Boundary threshold checked at 6.49,6.5,6.74. Dedicated 200-unit solid left boundary initially disabled and enabled by section entry, separate from checkpoint. Fire produces no shell and remains eligible for spirit entry even with fall-spirit option disabled; fall option remains respected. Section1-7 shell-free spirit entry preserves exact death position; other sections retain checkpoint entry. Live transition not play-tested.");
        }
        catch(Exception e){File.WriteAllText(Result,"FAIL: "+e);}
        finally{if(preview.IsValid())EditorSceneManager.ClosePreviewScene(preview);}
    }
    static void ApplyToOpenScene()
    {
        const string path = "Assets/Scenes/Stages/Stage01.unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            StageViewController camera = null;
            GameObject boundary = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<StageViewController>(true) is StageViewController c) camera = c;
                if (root.name == "Left Exit Barrier - 1-7") boundary = root;
            }
            Check(camera != null, "Cannot find Stage01 camera");
            var views = (StageViewController.View[])typeof(StageViewController).GetField("views", Private).GetValue(camera);
            var view = Array.Find(views, v => v.name == "1-7");
            Check(view != null, "Cannot find 1-7 view");
            Undo.RecordObject(camera, "Fix 1-7 camera framing");
            if (boundary == null)
            {
                boundary = new GameObject("Left Exit Barrier - 1-7");
                SceneManager.MoveGameObjectToScene(boundary, scene);
                Undo.RegisterCreatedObjectUndo(boundary, "Create 1-7 left boundary");
            }
            int layer = LayerMask.NameToLayer("Ground");
            boundary.layer = layer >= 0 ? layer : 3;
            boundary.transform.SetPositionAndRotation(new Vector3(104.87333f,7.94f,0),Quaternion.identity);
            boundary.transform.localScale = Vector3.one;
            var box = boundary.GetComponent<BoxCollider2D>();
            if (box == null) box = Undo.AddComponent<BoxCollider2D>(boundary);
            box.size = new Vector2(1,200); box.offset = Vector2.zero; box.isTrigger = false; box.enabled = false;
            view.cameraCenter = new Vector2(116.04f,7.94f);
            view.cameraMode = StageViewController.ViewMode.Fixed;
            view.orthographicSize = 6;
            view.shiftCameraAtPlayerX = false;
            view.followBelowHeight = false; view.followAtOrAboveHeight = true;
            view.followHeight = 6.5f; view.followOrthographicSize = 5f;
            view.useHeightCameraCenter = false;
            view.leftExitBarrier = box; view.tightenLeftExitBarrierAfterEntry = true;
            EditorUtility.SetDirty(camera);
            EditorSceneManager.MarkSceneDirty(scene);
            Check(EditorSceneManager.SaveScene(scene), "Failed to save camera setup");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
}
