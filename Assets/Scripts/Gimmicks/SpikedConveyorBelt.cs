using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public sealed class SpikedConveyorBelt : MonoBehaviour, IWorldPausable
{
    const float RollerRadius = 5f / 32f;
    const float ToothPitch = 9.5f / 32f;

    [SerializeField, Tooltip("Distance between roller centers at Scale X = 1. Changing Scale X also adjusts only the length.")]
    [Range(0.75f, 24f)] float straightLength = 7.75f;
    [SerializeField] float speed = 1.2f;
    [SerializeField, Range(1f, 1.5f), Tooltip("Local height of shells caught on this belt. On its side, this becomes extra width.")]
    float attachedShellHeightScale = 1f;

    public float AttachedShellHeightScale => attachedShellHeightScale;
    [SerializeField] Sprite tread;
    [SerializeField] Sprite roller;
    [SerializeField] SpriteRenderer toothPrefab;

    Transform generated;
    Transform[] links;
    float builtLength;
    float builtHorizontalScale;
    float distance;
    bool builtForPlay;
    bool paused;
#if UNITY_EDITOR
    bool previewDirty = true;
#endif

    float HorizontalScale => Mathf.Max(0.001f, Mathf.Abs(transform.localScale.x));
    float Length => Mathf.Clamp(straightLength * HorizontalScale, 0.75f, 24f);
    float LoopLength => 2f * (builtLength + Mathf.PI * RollerRadius);

    void OnEnable()
    {
        if (Application.IsPlaying(gameObject))
            Rebuild(true);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        previewDirty = true;
    }

    void Update()
    {
        if (Application.IsPlaying(gameObject) || !gameObject.scene.IsValid())
            return;

        if (previewDirty || !generated || !Mathf.Approximately(builtHorizontalScale, HorizontalScale))
            Rebuild(false);
    }

    void OnDisable()
    {
        if (!Application.IsPlaying(gameObject) && generated)
            DestroyImmediate(generated.gameObject);
    }
#endif

    void FixedUpdate()
    {
        if (!Application.IsPlaying(gameObject))
            return;

        // Also handles entering Play Mode with scene reload disabled.
        if (!generated || !builtForPlay)
            Rebuild(true);

        if (links == null || paused || speed == 0f)
            return;

        distance = Mathf.Repeat(distance + speed * Time.fixedDeltaTime, LoopLength);
        PositionLinks();
    }

    public void SetWorldPaused(bool value) => paused = value;

    void Rebuild(bool forPlay)
    {
#if UNITY_EDITOR
        previewDirty = false;
#endif
        if (generated)
        {
            if (forPlay && builtForPlay)
                return;

            if (Application.IsPlaying(gameObject))
            {
                generated.gameObject.SetActive(false);
                Destroy(generated.gameObject);
            }
            else
            {
                DestroyImmediate(generated.gameObject);
            }
        }

        if (!tread || !roller || !toothPrefab)
            return;

        builtLength = Length;
        builtHorizontalScale = HorizontalScale;
        builtForPlay = forPlay;
        distance = 0f;
        var parts = new GameObject("Conveyor parts");
        if (!forPlay)
            parts.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
        generated = parts.transform;
        generated.SetParent(transform, false);
        // Convert local horizontal scale into track length before positioning teeth on the loop.
        generated.localScale = new Vector3(1f / builtHorizontalScale, 1f, 1f);

        SpriteRenderer middle = AddVisual("Repeating tread", tread, 1);
        middle.drawMode = SpriteDrawMode.Tiled;
        middle.size = new Vector2(builtLength, tread.bounds.size.y);

        AddVisual("Left roller", roller, 3).transform.localPosition = Vector3.left * (builtLength * 0.5f);
        AddVisual("Right roller", roller, 3).transform.localPosition = Vector3.right * (builtLength * 0.5f);

        links = new Transform[Mathf.Max(4, Mathf.RoundToInt(LoopLength / ToothPitch))];
        for (int i = 0; i < links.Length; i++)
        {
            SpriteRenderer tooth = forPlay
                ? Instantiate(toothPrefab, generated)
                : AddVisual("Spike preview", toothPrefab.sprite, toothPrefab.sortingOrder);
            tooth.gameObject.layer = gameObject.layer;
            links[i] = tooth.transform;
        }

        PositionLinks();
    }

    SpriteRenderer AddVisual(string objectName, Sprite sprite, int order)
    {
        var part = new GameObject(objectName);
        part.layer = gameObject.layer;
        part.transform.SetParent(generated, false);
        var renderer = part.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = toothPrefab.sharedMaterial;
        renderer.sortingLayerID = toothPrefab.sortingLayerID;
        renderer.sortingOrder = order;
        return renderer;
    }

    void PositionLinks()
    {
        float spacing = LoopLength / links.Length;
        for (int i = 0; i < links.Length; i++)
        {
            float offset = Mathf.Repeat(distance + i * spacing, LoopLength);
            SamplePath(offset, out Vector2 position, out float angle);
            links[i].SetLocalPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        }
    }

    void SamplePath(float along, out Vector2 position, out float angle)
    {
        float half = builtLength * 0.5f;
        float arcLength = Mathf.PI * RollerRadius;
        if (along < builtLength)
        {
            position = new Vector2(along - half, RollerRadius);
            angle = 0f;
            return;
        }

        along -= builtLength;
        if (along < arcLength)
        {
            angle = -along / RollerRadius * Mathf.Rad2Deg;
            position = ArcPosition(half, angle);
            return;
        }

        along -= arcLength;
        if (along < builtLength)
        {
            position = new Vector2(half - along, -RollerRadius);
            angle = -180f;
            return;
        }

        angle = -180f - (along - builtLength) / RollerRadius * Mathf.Rad2Deg;
        position = ArcPosition(-half, angle);
    }

    static Vector2 ArcPosition(float centerX, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(centerX - Mathf.Sin(radians) * RollerRadius, Mathf.Cos(radians) * RollerRadius);
    }
}
