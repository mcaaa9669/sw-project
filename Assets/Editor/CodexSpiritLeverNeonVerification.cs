using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
internal static class CodexSpiritLeverNeonVerification
{
    static readonly string Result = Path.GetFullPath("ArtPreviews/SpiritLeverNeon/UnityVerification.txt");
    static CodexSpiritLeverNeonVerification() { EditorApplication.delayCall += Verify; }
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
            const string path = "Assets/Art/Gimmicks/Stage01LeafLever/SpiritLeafLeverNeon.mat";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null || material.shader == null) throw new Exception("Poison material/shader missing");
            var compile = typeof(ShaderUtil).GetMethod("CompilePass", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                null, new[] { typeof(Material), typeof(int), typeof(bool) }, null);
            if (compile == null) throw new Exception("Shader compile API unavailable");
            compile.Invoke(null, new object[] { material, 0, true });
            if (ShaderUtil.ShaderHasError(material.shader)) throw new Exception("Poison shader has compilation errors");
            if (!material.HasProperty("_NeonStrength") || !material.HasProperty("_GlowStrength"))
                throw new Exception("Spirit lever neon controls missing");
            if (material.GetFloat("_NeonStrength") <= 0f || material.GetFloat("_GlowStrength") <= 0f)
                throw new Exception("Spirit neon effect disabled");
            File.WriteAllText(Result, "PASS: spirit-lever material imported and shader compiled synchronously; cyan surface and soft-halo controls are active. In-game appearance not play-tested.");
        }
        catch (Exception e) { File.WriteAllText(Result, "FAIL: " + e); }
    }
}
