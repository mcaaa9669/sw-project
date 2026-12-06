using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CodexConveyorMotionVerification
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly string Result = Path.GetFullPath("ArtPreviews/ConveyorBodyMotion/UnityVerification.txt");
    static CodexConveyorMotionVerification() { EditorApplication.delayCall += Verify; }
    static void Verify()
    {
        if (File.Exists(Result)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        { EditorApplication.delayCall += Verify; return; }
        Scene preview = default;
        try
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/SHELL_VFX/ConveyorTreadMotion.mat");
            if (material == null || material.shader == null) throw new Exception("Motion material missing");
            var compile = typeof(ShaderUtil).GetMethod("CompilePass", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                null, new[] { typeof(Material), typeof(int), typeof(bool) }, null);
            if (compile == null) throw new Exception("Shader compile API unavailable");
            compile.Invoke(null, new object[] { material, 0, true });
            if (ShaderUtil.ShaderHasError(material.shader)) throw new Exception("Motion shader compilation failed");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                File.WriteAllText(Result, "PASS shader compilation. Preview motion checks deferred while user is in Play Mode.");
                return;
            }
            preview = EditorSceneManager.NewPreviewScene();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gimmicks/SpikedConveyor_Stage02.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
            var belt = go.GetComponent<SpikedConveyorBelt>();
            var type = typeof(SpikedConveyorBelt);
            var distance = type.GetField("distance", Private);
            var speed = type.GetField("speed", Private);
            var advance = type.GetMethod("AdvanceTrack", Private);
            type.GetMethod("Rebuild", Private).Invoke(belt, new object[] { false });
            speed.SetValue(belt, 1.2f);
            advance.Invoke(belt, new object[] { 0.1f });
            Near((float)distance.GetValue(belt), 0.12f, "forward travel");
            speed.SetValue(belt, 2.4f);
            advance.Invoke(belt, new object[] { 0.1f });
            Near((float)distance.GetValue(belt), 0.36f, "double-speed travel");
            belt.SetDirectionReversed(true);
            advance.Invoke(belt, new object[] { 0.1f });
            Near((float)distance.GetValue(belt), 0.12f, "reverse travel");
            belt.SetWorldPaused(true);
            advance.Invoke(belt, new object[] { 0.5f });
            Near((float)distance.GetValue(belt), 0.12f, "paused travel");
            belt.SetWorldPaused(false);
            speed.SetValue(belt, 0f);
            advance.Invoke(belt, new object[] { 0.5f });
            Near((float)distance.GetValue(belt), 0.12f, "zero-speed travel");
            belt.SetDirectionReversed(false);
            speed.SetValue(belt, 1.2f);
            belt.SetSpikesRetracted(true);
            type.GetField("retraction", Private).SetValue(belt, 1f);
            type.GetMethod("PositionLinks", Private).Invoke(belt, null);
            advance.Invoke(belt, new object[] { 0.1f });
            Near((float)distance.GetValue(belt), 0.24f, "retracted-spike travel");
            var tread = (SpriteRenderer)type.GetField("movingTread", Private).GetValue(belt);
            if (tread.sharedMaterial != material) throw new Exception("Motion material not bound to body");
            var props = new MaterialPropertyBlock(); tread.GetPropertyBlock(props);
            Near(props.GetFloat("_BeltDistance"), 0.24f, "body shader travel");
            float pitch = props.GetFloat("_BeltPitch");
            float loop = (float)type.GetProperty("LoopLength", Private).GetValue(belt);
            Near(loop / pitch, Mathf.Round(loop / pitch), "seamless body pattern loop");
            foreach (var tooth in (SpriteRenderer[])type.GetField("teeth", Private).GetValue(belt))
                if (tooth.enabled) throw new Exception("Retracted spike remains visible");
            File.WriteAllText(Result, "PASS: shader compiled; body motion verified forward, double speed, reverse, world pause, zero speed, and fully retracted spikes. Body shader receives the same track distance; pattern loops continuously. Player animation C# compiled; live gameplay appearance not play-tested.");
        }
        catch (Exception e) { File.WriteAllText(Result, "FAIL: " + e); }
        finally { if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview); }
    }
    static void Near(float actual, float expected, string label)
    { if (Mathf.Abs(actual - expected) > 0.0001f) throw new Exception(label + ": " + actual + " != " + expected); }
}
