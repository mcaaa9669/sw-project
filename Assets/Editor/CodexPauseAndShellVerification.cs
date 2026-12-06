using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CodexPauseAndShellVerification
{
    static readonly string Result = Path.GetFullPath("ArtPreviews/Stage01Fixes/UnityVerification_Final.txt");
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static CodexPauseAndShellVerification() { EditorApplication.delayCall += Verify; }
    static void Verify()
    {
        if (File.Exists(Result)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorApplication.delayCall += Verify; return; }
        Scene preview = default;
        try
        {
            preview = EditorSceneManager.NewPreviewScene();
            var platform = new GameObject("Flipping test platform", typeof(Rigidbody2D));
            SceneManager.MoveGameObjectToScene(platform, preview);
            platform.AddComponent<FlippingSpikePlatform>();
            var spike = new GameObject("Spike"); spike.transform.SetParent(platform.transform);
            var shellObject = new GameObject("Test shell", typeof(Rigidbody2D), typeof(BoxCollider2D));
            SceneManager.MoveGameObjectToScene(shellObject, preview);
            var body = shellObject.GetComponent<Rigidbody2D>(); body.gravityScale = 2.4f; body.freezeRotation = true;
            var shell = shellObject.AddComponent<Shell>();
            typeof(Shell).GetMethod("Awake", Private).Invoke(shell, null);
            shell.OnSpikeDeath(spike.transform);
            Check(body.bodyType == RigidbodyType2D.Kinematic && shell.transform.parent == spike.transform, "Shell not attached initially");
            var tick = typeof(Shell).GetMethod("FixedUpdate", Private);
            tick.Invoke(shell, null);
            Check(body.bodyType == RigidbodyType2D.Kinematic, "Up-facing spikes released early");
            platform.transform.rotation = Quaternion.Euler(0, 0, 180);
            var position = shell.transform.position;
            tick.Invoke(shell, null);
            Check(body.bodyType == RigidbodyType2D.Dynamic && shell.transform.parent == null, "Inverted spikes did not release shell");
            Check(Mathf.Abs(body.gravityScale - 2.4f) < .001f && body.freezeRotation, "Gravity/rotation constraints not restored");
            Check(Vector3.Distance(shell.transform.position, position) < .001f, "Detach teleported shell");
            shell.OnSpikeDeath(); tick.Invoke(shell, null);
            Check(body.bodyType == RigidbodyType2D.Static, "Ordinary fixed spike behavior changed");
            var torchAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gimmicks/lamps.prefab");
            var torch = (GameObject)PrefabUtility.InstantiatePrefab(torchAsset, preview);
            var tile = torch.GetComponent<LightsOutTile>();
            typeof(LightsOutTile).GetMethod("Awake", Private).Invoke(tile, null);
            tile.SetOn(true);
            Check(torch.GetComponent<Animator>().enabled && tile.IsOn, "Lit torch animation not enabled");
            Check(torch.GetComponent<SpriteRenderer>().sprite.name == "on_0", "Wrong original lit torch sprite");
            tile.SetOn(false);
            Check(!torch.GetComponent<Animator>().enabled && !tile.IsOn, "Unlit torch animation not stopped");
            Check(torch.GetComponent<SpriteRenderer>().sprite.name == "off_0", "Wrong original unlit torch sprite");
            var flame = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Prefabs/Gimmicks/lamps/New Animation.anim");
            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(flame);
            Check(bindings.Length == 1 && AnimationUtility.GetObjectReferenceCurve(flame, bindings[0]).Length == 6,
                "Existing six-frame flame animation missing");
            EditorSceneManager.ClosePreviewScene(preview);
            preview = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Stages/Stage01.unity");
            int pauseMenus = 0;
            foreach (var root in preview.GetRootGameObjects())
            foreach (var pause in root.GetComponentsInChildren<PauseMenuController>(true))
            {
                pauseMenus++;
                int resumeCount = 0;
                foreach (var t in pause.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("ResumeButton")) resumeCount++;
                    Check(t.name != "Text (TMP) (1)", "Duplicate pause label remains");
                }
                Check(resumeCount == 1, "Pause has " + resumeCount + " resume buttons");
                Check(pause.GetComponentsInChildren<Animator>(true).Length == 0, "Unexpected flame animator on pause UI");
            }
            Check(pauseMenus == 1, "Missing pause menu");
            File.WriteAllText(Result, "PASS: shell stays attached to up-facing platform; inverted platform detaches shell without teleport, restores dynamic gravity and original rotation lock; ordinary static spike behavior retained. Stage01 pause UI has exactly one resume button, no duplicate labels or flame animators. Original torch on/off sprites and six-frame flame animation verified. Live screenshot reproduction not play-tested.");
        }
        catch (Exception e) { File.WriteAllText(Result, "FAIL: " + e); }
        finally { if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview); }
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
}
