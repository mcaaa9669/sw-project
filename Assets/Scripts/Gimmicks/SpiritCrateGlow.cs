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
        halo.color = new Color(0.4f, 0.92f, 1f, 0.08f + 0.07f * (0.5f + 0.5f * Mathf.Sin(time * 2.8f)));
        Bounds bounds = body.bounds;
        for (int i = 0; i < glints.Length; i++)
        {
            float phase = Mathf.Repeat(time / 1.7f + i * 0.2f, 1f);
            float fade = Mathf.Pow(Mathf.Sin(phase * Mathf.PI), 3f);
            glints[i].enabled = spirit;
            float angle = i * Mathf.PI * 2f / glints.Length;
            Vector3 offset = new Vector3(Mathf.Cos(angle) * (bounds.extents.x + 0.06f),
                Mathf.Sin(angle) * (bounds.extents.y + 0.05f) + phase * 0.12f, 0f);
            glints[i].transform.position = bounds.center + offset;
            glints[i].transform.localScale = Vector3.one * (0.055f + fade * 0.075f);
            glints[i].color = new Color(0.7f, 0.98f, 1f, fade * 0.8f);
        }
    }
}
