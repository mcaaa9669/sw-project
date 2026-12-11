using UnityEngine;

// Opt-in on the elevator-blocking crate in Stage02 only.
public sealed class SpiritCrateGlow : MonoBehaviour
{
    SpriteRenderer body;
    SpriteRenderer halo;
    readonly SpriteRenderer[] glints = new SpriteRenderer[5];
    static Sprite sparkle;
    static Material unlit;

    void Start()
    {
        body = GetComponentInChildren<SpriteRenderer>();
        if (body == null) { enabled = false; return; }
        if (unlit == null)
            unlit = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default"));
        if (sparkle == null)
        {
            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float ax = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    float ay = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f,
                        Mathf.Clamp01((1.02f - Mathf.Pow(ax, 0.6f) - Mathf.Pow(ay, 0.6f)) * 8f));
                }
            texture.SetPixels(pixels);
            texture.Apply();
            sparkle = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        }
        halo = Make("Spirit Crate Soft Glow", body.sprite, -1);
        halo.transform.SetParent(body.transform, false);
        halo.transform.localScale = Vector3.one * 1.07f;
        halo.flipX = body.flipX;
        halo.flipY = body.flipY;
        for (int i = 0; i < glints.Length; i++) glints[i] = Make("Spirit Crate Twinkle", sparkle, 1);
    }

    SpriteRenderer Make(string label, Sprite sprite, int order)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = unlit;
        renderer.sortingLayerID = body.sortingLayerID;
        renderer.sortingOrder = body.sortingOrder + order;
        renderer.enabled = false;
        return renderer;
    }

    void LateUpdate()
    {
        if (body == null || halo == null) return;
        bool spirit = WorldStateManager.Instance != null &&
            WorldStateManager.Instance.CurrentWorld == WorldType.Spirit;
        halo.enabled = spirit;
        float time = Time.time;
        halo.color = new Color(0.4f, 0.92f, 1f, 0.12f + 0.12f * (0.5f + 0.5f * Mathf.Sin(time * 2.8f)));
        Bounds bounds = body.bounds;
        for (int i = 0; i < glints.Length; i++)
        {
            // Different lifetimes and fresh surface positions prevent a rigid ring.
            // Positions change only at zero brightness, so nothing visibly jumps.
            float clock = time / (1.35f + i * 0.19f) + i * 0.231f;
            float cycle = Mathf.Floor(clock);
            float phase = Mathf.Repeat(clock, 1f);
            float fade = Mathf.Pow(Mathf.Sin(phase * Mathf.PI), 2f);
            glints[i].enabled = spirit;
            float seed = i * 17.17f + cycle * 31.73f;
            float x = Mathf.Repeat(Mathf.Sin(seed + 1.3f) * 437.13f, 1f) * 1.6f - 0.8f;
            float y = Mathf.Repeat(Mathf.Sin(seed + 7.9f) * 291.71f, 1f) * 1.55f - 0.72f;
            Vector3 offset = new Vector3(x * bounds.extents.x,
                y * bounds.extents.y + Mathf.SmoothStep(0f, 0.08f, phase), 0f);
            glints[i].transform.position = bounds.center + offset;
            glints[i].transform.localScale = Vector3.one * (0.075f + fade * (0.12f + i * 0.012f));
            glints[i].color = new Color(0.86f, 1f, 1f, fade);
        }
    }
}
