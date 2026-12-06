using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
internal static class CodexSpiritButtonVerification
{
    static CodexSpiritButtonVerification() { EditorApplication.delayCall += Verify; }
    static void Verify()
    {
        const string resultPath = @"C:\Users\rimio\AppData\Local\Temp\shell-spirit-button-20261203\unity_verification.txt";
        if (File.Exists(resultPath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene scene = default;
        try
        {
            const string root = "Assets/Art/Gimmicks/Stage01SpiritButton/";
            AssetDatabase.ImportAsset(root + "SpiritButtonCyan.shader", ImportAssetOptions.ForceSynchronousImport);
            var material = AssetDatabase.LoadAssetAtPath<Material>(root + "SpiritButtonCyan.mat");
            if (material == null || material.shader == null) throw new Exception("Material/shader missing");
            var compile = typeof(ShaderUtil).GetMethod("CompilePass", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
                null, new[] { typeof(Material), typeof(int), typeof(bool) }, null);
            if (compile == null) throw new Exception("Shader compile verification API not available");
            compile.Invoke(null, new object[] { material, 0, true });
            if (ShaderUtil.ShaderHasError(material.shader)) throw new Exception("Shader compilation error");
            foreach (string state in new[] { "Up", "Down" })
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(root + "Button_Spirit_" + state + ".png");
                var original = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Gimmicks/Button_Side_" + state + ".png");
                if (sprite == null || original == null || sprite.rect != original.rect || sprite.pivot != original.pivot || sprite.pixelsPerUnit != original.pixelsPerUnit)
                    throw new Exception("Sprite size/pivot mismatch: " + state);
            }
            scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Stages/Stage01.unity");
            int count = 0;
            foreach (var rootObject in scene.GetRootGameObjects())
            foreach (var world in rootObject.GetComponentsInChildren<WorldObject>(true))
            {
                if (world.Visible != WorldObject.VisibleIn.SpiritOnly) continue;
                if (world.name != "Button 1-3" && world.name != "button 1-7") continue;
                var renderer = world.GetComponent<SpriteRenderer>();
                if (renderer == null || renderer.sharedMaterial != material) throw new Exception("Wrong spirit button material: " + world.name);
                foreach (var component in world.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!(component is PressureButton) && !(component is WeightButton)) continue;
                    var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    var up = component.GetType().GetField("defaultSprite", flags).GetValue(component) as Sprite;
                    var down = component.GetType().GetField("pressedSprite", flags).GetValue(component) as Sprite;
                    if (up == null || down == null || !AssetDatabase.GetAssetPath(up).StartsWith(root) || !AssetDatabase.GetAssetPath(down).StartsWith(root))
                        throw new Exception("Wrong button state sprites: " + world.name);
                }
                count++;
            }
            if (count != 2) throw new Exception("Expected 2 spirit buttons, got " + count);
            File.WriteAllText(resultPath, "PASS: shader compiled synchronously; Up/Down sprite rect/pivot/PPU preserved; both Stage01 SpiritOnly buttons use cyan material and matching state sprites.");
        }
        catch (Exception e) { File.WriteAllText(resultPath, "FAIL " + e); }
        finally { if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene); }
    }
}
