using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CodexSpikedPlatformVerification
{
    static readonly string Result = Path.GetFullPath("ArtPreviews/Stage01SpikePlatform_A/PrefabCollisionVerification.txt");
    static CodexSpikedPlatformVerification() { EditorApplication.delayCall += Verify; }
    static void Verify()
    {
        if (File.Exists(Result)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorApplication.delayCall += Verify; return; }
        Scene preview = default;
        try
        {
            preview = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Stages/Stage01.unity");
            int count = 0;
            foreach (var root in preview.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.gameObject.name != "Stage01 Spiked Stone Platform") continue;
                count++;
                var box = renderer.GetComponent<BoxCollider2D>();
                Check(box != null && box.enabled && !box.isTrigger, "Missing solid body");
                Check(box.attachedRigidbody != null && box.attachedRigidbody.GetComponent<FlippingSpikePlatform>() != null,
                    "Body is not attached to its rotation group");
                Check(renderer.GetComponentsInChildren<Collider2D>(true).Length == 2, "Unexpected extra collision");
                var hazard = renderer.GetComponentInChildren<Hazard>();
                Check(hazard != null && hazard.GetComponent<BoxCollider2D>().isTrigger, "Spikes must not form a solid invisible wall");
                Check(Mathf.Abs(box.offset.y + box.size.y * .5f - .141f) < .0001f, "Stone top mismatch");
                Check(Mathf.Abs(box.offset.y - box.size.y * .5f + .359f) < .0001f, "Stone bottom mismatch");
            }
            Check(count == 16, "Expected 16 prefab slabs, found " + count);
            foreach (var root in preview.GetRootGameObjects())
            foreach (var group in root.GetComponentsInChildren<FlippingSpikePlatform>(true))
            {
                Check(group.GetComponentsInChildren<UnityEngine.Tilemaps.TilemapCollider2D>(true).Length == 0,
                    "Legacy tile collision remains");
            }
            File.WriteAllText(Result, "PASS: Unity imported all 16 prefab instances. Exactly one solid stone body and one spike trigger per slab; each body attached to its original rotating Rigidbody. Stone faces align at local y=-0.359 and +0.141 and rotate with the visual. No legacy tilemap colliders in rotation groups. Live player traversal not play-tested.");
        }
        catch (Exception e) { File.WriteAllText(Result, "FAIL: " + e); }
        finally { if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview); }
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
}
