using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
internal static class CodexPoisonVisualVerification
{
    static readonly string Result = Path.GetFullPath("ArtPreviews/PoisonVisual/UnityVerification_ColorOnly.txt");
    static CodexPoisonVisualVerification() { EditorApplication.delayCall += Verify; }
    static void Verify()
    {
        if (File.Exists(Result)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Verify;
            return;
        }
        try
        {
            const string path = "Assets/Resources/SHELL_VFX/PlayerPoisonContrast.mat";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null || material.shader == null) throw new Exception("Poison material/shader missing");
            var compile = typeof(ShaderUtil).GetMethod("CompilePass", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                null, new[] { typeof(Material), typeof(int), typeof(bool) }, null);
            if (compile == null) throw new Exception("Shader compile API unavailable");
            compile.Invoke(null, new object[] { material, 0, true });
            if (ShaderUtil.ShaderHasError(material.shader)) throw new Exception("Poison shader has compilation errors");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/Character/PlayerAnimator.controller");
            int checkedStates = 0;
            foreach (var state in controller.layers[0].stateMachine.states)
            {
                if (!state.state.name.EndsWith("_Poison", StringComparison.Ordinal)) continue;
                string original = state.state.name.Substring(0, state.state.name.Length - "_Poison".Length);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Character/" + original + ".anim");
                if (clip == null || state.state.motion != clip) throw new Exception("Wrong poison motion: " + original);
                checkedStates++;
            }
            if (checkedStates != 6) throw new Exception("Expected six poisoned motion states");
            File.WriteAllText(Result, "PASS: poison material imported; shader compiled synchronously without errors; six poisoned states use original locomotion and swim clips. Runtime swimming visibility not play-tested.");
        }
        catch (Exception e) { File.WriteAllText(Result, "FAIL: " + e); }
    }
}
