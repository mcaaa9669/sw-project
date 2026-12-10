using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;

public static class SHELLGimmickVFX
{
    private const string PlatformPath = "SHELL_JungyoonVFX/FX_PlatformReveal";
    private static GameObject platformPrefab;

    public static void PlayButtonPress(SpriteRenderer button, Transform fallback)
    {
        // Button press sprites and sounds remain; no extra press burst is generated.
    }

    public static void InvokeWithPlatformReveal(UnityEvent signal, Component source, SpriteRenderer plate)
    {
        if (signal == null)
            return;

        if (source is PressureButton or WeightButton ||
            (source != null && source.TryGetComponent(out WeightButton weight) && weight.SuppressVisualEffects))
        {
            signal.Invoke();
            return;
        }

        // Capture visibility before the original callbacks, then check their final result.
        List<GameObject> hiddenTargets = null;
        for (int i = 0; i < signal.GetPersistentEventCount(); i++)
        {
            if (signal.GetPersistentMethodName(i) != nameof(GameObject.SetActive) ||
                signal.GetPersistentTarget(i) is not GameObject target || target == null ||
                target.activeInHierarchy)
                continue;

            hiddenTargets ??= new List<GameObject>();
            if (!hiddenTargets.Contains(target))
                hiddenTargets.Add(target);
        }

        var connections = SHELLStage02Signals.Capture(source, signal);
        signal.Invoke();
        SHELLStage02Signals.PlayChanges(source, plate, connections);

        if (hiddenTargets == null)
            return;

        foreach (GameObject target in hiddenTargets)
            PlayPlatformReveal(target);
    }

    public static void PlayPlatformReveal(GameObject platform)
    {
        if (platform == null || !platform.activeInHierarchy ||
            platform.transform.Find("FX_PlatformReveal(Clone)") != null ||
            !TryGetPlatformBounds(platform, out Bounds bounds, out Renderer surface))
            return;

        SinkingWall wall = platform.GetComponentInParent<SinkingWall>()
            ?? platform.GetComponentInChildren<SinkingWall>();
        if (wall != null && wall.SuppressFeedback)
            return;

        if (platformPrefab == null)
            platformPrefab = Resources.Load<GameObject>(PlatformPath);
        if (platformPrefab == null || !platformPrefab.activeSelf ||
            !platformPrefab.TryGetComponent(out SHELLPlatformEdgeSparkle settings) || !settings.CanPlay)
            return;

        GameObject effect = Object.Instantiate(platformPrefab, bounds.center, Quaternion.identity);
        effect.transform.SetParent(platform.transform, true);
        effect.GetComponent<SHELLPlatformEdgeSparkle>().FitToSurface(bounds.extents, surface);
    }

    private static bool TryGetPlatformBounds(GameObject target, out Bounds bounds, out Renderer surface)
    {
        bounds = default;
        surface = null;
        int groundLayer = LayerMask.NameToLayer("Ground");
        int spiritLayer = LayerMask.NameToLayer("SpiritWorld");
        bool movingPlatform = target.GetComponentInChildren<MovingPlatform>() != null;
        foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>())
        {
            int layer = renderer.gameObject.layer;
            if (!renderer.enabled || renderer is not (SpriteRenderer or TilemapRenderer) ||
                (!movingPlatform && layer != groundLayer && layer != spiritLayer) ||
                renderer.bounds.size.x <= 0f || renderer.bounds.size.y <= 0f)
                continue;

            if (surface == null)
            {
                surface = renderer;
                bounds = renderer.bounds;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }
        return surface != null;
    }
}
