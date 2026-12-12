using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Opt in on selected scene instances; existing device callbacks are unchanged.
[DisallowMultipleComponent]
public sealed class DeviceWhiteStarSignal : MonoBehaviour
{
    [SerializeField] Object[] destinationOverrides;
    [SerializeField] bool activationOnly;
    [SerializeField] bool highlightTargetEdges;
    readonly Dictionary<Object, int> lastFrames = new();
    readonly List<(UnityEvent signal, UnityAction action)> listeners = new();

    void Start()
    {
        foreach (var button in GetComponentsInChildren<WeightButton>(true)) Bind(button.onPressed);
        foreach (var button in GetComponentsInChildren<PressureButton>(true)) Bind(button.onPressed);
        foreach (var lever in GetComponentsInChildren<Lever>(true))
        {
            Bind(lever.onActivated);
            if (!activationOnly) Bind(lever.onDeactivated);
        }
    }

    void Bind(UnityEvent signal)
    {
        if (signal == null) return;
        UnityAction action = () => Launch(signal);
        signal.AddListener(action);
        listeners.Add((signal, action));
    }

    void OnDestroy()
    {
        foreach (var listener in listeners) listener.signal.RemoveListener(listener.action);
    }

    void Launch(UnityEvent signal)
    {
        Vector3 origin = transform.position;
        var source = GetComponentInChildren<SpriteRenderer>();
        if (source != null) origin = source.bounds.center;
        origin += Vector3.up * 0.16f;
        int count = destinationOverrides != null && destinationOverrides.Length > 0
            ? destinationOverrides.Length : signal.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            bool explicitTarget = destinationOverrides != null && destinationOverrides.Length > 0;
            if (!explicitTarget && signal.GetPersistentListenerState(i) == UnityEventCallState.Off) continue;
            Object target = explicitTarget ? destinationOverrides[i] : signal.GetPersistentTarget(i);
            GameObject device = target is GameObject go ? go : (target as Component)?.gameObject;
            if (device == null || device.scene != gameObject.scene || device == gameObject) continue;
            // Legacy and weight sensors on one cap can fire in the same physics step.
            if (lastFrames.TryGetValue(device, out int frame) && frame == Time.frameCount) continue;
            lastFrames[device] = Time.frameCount;
            var effect = new GameObject("White Light Device Connection");
            SceneManager.MoveGameObjectToScene(effect, gameObject.scene);
            effect.AddComponent<DeviceWhiteStarFlight>().Begin(origin, target, device);
            if (highlightTargetEdges && target is SpikedConveyorBelt belt)
            {
                var accent = new GameObject("Temporary White Belt Highlight");
                SceneManager.MoveGameObjectToScene(accent, gameObject.scene);
                accent.AddComponent<DeviceBeltEdgeHighlight>().Begin(belt);
            }
        }
    }
}

internal sealed class DeviceWhiteStarFlight : MonoBehaviour
{
    static Sprite star;
    static Material trailMaterial;
    Vector3 origin, destination;
    Object target;
    GameObject device;
    SpriteRenderer head;
    readonly SpriteRenderer[] ghosts = new SpriteRenderer[7];
    TrailRenderer trail;
    float elapsed, duration;
    bool arrived;
    Transform tileAnchor;
    Vector3 tileLocalCenter;

    internal void Begin(Vector3 start, Object end, GameObject owner)
    {
        origin = start;
        target = end;
        device = owner;
        CacheTileDestination();
        destination = TargetPosition();
        duration = Mathf.Clamp(Vector3.Distance(origin, destination) / 9.2f, 0.72f, 1.5f);
        head = MakeStar("Soft White Light");
        head.transform.position = origin;
        head.transform.localScale = Vector3.one * 0.16f;
        for (int i = 0; i < ghosts.Length; i++) ghosts[i] = MakeStar("Twinkling Light Dust");
        var tail = new GameObject("Tapered White Tail");
        tail.transform.SetParent(transform, false);
        tail.transform.position = origin;
        trail = tail.AddComponent<TrailRenderer>();
        if (trailMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            trailMaterial = new Material(shader);
        }
        trail.sharedMaterial = trailMaterial;
        head.sharedMaterial = trailMaterial;
        foreach (var ghost in ghosts) ghost.sharedMaterial = trailMaterial;
        trail.time = 0.20f;
        trail.startWidth = 0.032f;
        trail.endWidth = 0f;
        trail.startColor = new Color(1f, 0.99f, 0.96f, 0.22f);
        trail.endColor = new Color(1f, 1f, 1f, 0f);
        trail.minVertexDistance = 0.035f;
        trail.sortingOrder = 1200;
        trail.numCapVertices = 2;
        trail.Clear();
    }

    SpriteRenderer MakeStar(string label)
    {
        if (star == null)
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float ax = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    float ay = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    // A tiny soft four-point glint, rather than a solid thrown star.
                    float radius = Mathf.Sqrt(ax * ax + ay * ay);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - radius * 2.5f), 1.5f);
                    float diamond = Mathf.Pow(ax, 0.6f) + Mathf.Pow(ay, 0.6f);
                    float rays = Mathf.Clamp01((1.02f - diamond) * 5f) * 0.7f;
                    float alpha = Mathf.Max(core, rays);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            texture.SetPixels(pixels);
            texture.Apply();
            star = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        }
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var sprite = child.AddComponent<SpriteRenderer>();
        sprite.sprite = star;
        sprite.sortingOrder = 1201;
        sprite.color = new Color(1f, 0.98f, 0.93f, 1f);
        // Unlit material keeps the white signal readable in the spirit world.
        if (trailMaterial != null) sprite.sharedMaterial = trailMaterial;
        return sprite;
    }

    void CacheTileDestination()
    {
        // TilemapRenderer.bounds can include long-erased cells. Use occupied tiles,
        // then follow that local point while the elevator moves.
        var tilemap = device.GetComponentInChildren<UnityEngine.Tilemaps.Tilemap>(true);
        if (tilemap == null) return;
        Bounds bounds = default;
        bool found = false;
        foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
        {
            if (!tilemap.HasTile(cell)) continue;
            Vector3 point = tilemap.GetCellCenterWorld(cell);
            if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
            else bounds.Encapsulate(point);
        }
        if (!found) return;
        tileAnchor = tilemap.transform;
        tileLocalCenter = tileAnchor.InverseTransformPoint(bounds.center);
    }

    Vector3 TargetPosition()
    {
        if (device == null) return destination;
        if (target is SpikedConveyorBelt belt) return belt.transform.position;
        if (tileAnchor != null) return tileAnchor.TransformPoint(tileLocalCenter);
        if (target is PoisonLower poison) return poison.SurfaceCenter;
        if (target is MovingPlatform platform) return platform.FeedbackCenter;
        if (target is RockPlatform && device.TryGetComponent(out MovingPlatform lift)) return lift.FeedbackCenter;
        foreach (var renderer in device.GetComponentsInChildren<Renderer>(true))
            if (renderer is SpriteRenderer or UnityEngine.Tilemaps.TilemapRenderer)
                if (renderer.bounds.size.sqrMagnitude > 0.001f) return renderer.bounds.center;
        return device.transform.position;
    }

    Vector3 Position(float t)
    {
        t = Mathf.Clamp01(t);
        float arc = 0.28f;
        return Vector3.Lerp(origin, destination, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arc);
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        if (device != null && device.activeInHierarchy) destination = TargetPosition();
        float progress = elapsed / duration;
        if (progress < 1f)
        {
            head.transform.position = Position(progress);
            head.transform.localScale = Vector3.one * (0.15f + 0.018f * Mathf.Sin(elapsed * 10f));
            trail.transform.position = head.transform.position;
            for (int i = 0; i < ghosts.Length; i++)
            {
                float lag = (i + 1) * 0.045f / duration;
                ghosts[i].enabled = progress > lag;
                Vector3 tangent = (destination - origin).normalized;
                Vector3 across = new Vector3(-tangent.y, tangent.x, 0f);
                ghosts[i].transform.position = Position(progress - lag) +
                    across * (Mathf.Sin(elapsed * 9f + i * 2.4f) * 0.045f);
                ghosts[i].transform.localScale = Vector3.one * (0.065f + 0.025f * Mathf.Sin(elapsed * 12f + i * 1.7f));
                ghosts[i].color = new Color(1f, 0.98f, 0.93f, (0.48f - i * 0.05f) * (0.5f + 0.5f * Mathf.Sin(elapsed * 12f + i * 1.7f)));
            }
            return;
        }
        if (!arrived) { arrived = true; trail.emitting = false; }
        float fade = Mathf.Clamp01((elapsed - duration) / 0.3f);
        head.transform.position = destination;
        head.transform.localScale = Vector3.one * Mathf.Lerp(0.24f, 0.06f, fade);
        head.color = new Color(1f, 0.98f, 0.93f, 1f - fade);
        for (int i = 0; i < ghosts.Length; i++)
        {
            ghosts[i].enabled = true;
            Vector3 offset = Quaternion.Euler(0f, 0f, i * 36f + 30f) * Vector3.up;
            ghosts[i].transform.position = destination + offset * Mathf.Lerp(0.1f, 0.4f, fade);
            ghosts[i].transform.localScale = Vector3.one * (0.085f * (1f - fade));
            ghosts[i].color = new Color(1f, 1f, 1f, 0.55f * (1f - fade));
        }
        if (fade >= 1f) Destroy(gameObject);
    }
}

// Temporary opt-in edge accent; does not alter the target's materials or collisions.
internal sealed class DeviceBeltEdgeHighlight : MonoBehaviour
{
    SpikedConveyorBelt belt;
    LineRenderer glow, edge;
    Material material;
    float elapsed;
    const int Steps = 12;
    const int Count = (Steps + 1) * 2;

    internal void Begin(SpikedConveyorBelt target)
    {
        belt = target;
        material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default"));
        glow = Make("Soft Edge Glow", 0.12f, 1199);
        edge = Make("White Edge Accent", 0.035f, 1200);
        Draw(0f);
    }

    LineRenderer Make(string label, float width, int order)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var line = child.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = Count;
        line.startWidth = line.endWidth = width;
        line.numCornerVertices = 2;
        line.sortingOrder = order;
        return line;
    }

    void Update()
    {
        if (belt == null || !belt.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
        elapsed += Time.deltaTime;
        if (elapsed >= 1.8f) { Destroy(gameObject); return; }
        float fade = Mathf.Clamp01(elapsed / 0.12f) * Mathf.Clamp01((1.8f - elapsed) / 0.45f);
        Draw(fade * (0.72f + 0.28f * Mathf.Cos(elapsed * Mathf.PI * 4f)));
    }

    void Draw(float alpha)
    {
        for (int i = 0; i < Count; i++)
        {
            Vector3 point = belt.SignalOutlinePoint(i, Steps);
            glow.SetPosition(i, point);
            edge.SetPosition(i, point);
        }
        glow.startColor = glow.endColor = new Color(1f, 0.99f, 0.95f, alpha * 0.18f);
        edge.startColor = edge.endColor = new Color(1f, 0.99f, 0.95f, alpha * 0.85f);
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}
