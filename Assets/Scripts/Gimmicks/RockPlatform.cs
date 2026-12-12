using UnityEngine;
using UnityEngine.Tilemaps;

// 돌이 올려진 이동 발판 (MovingPlatform과 같은 오브젝트에 붙임)
// - 버튼(PressureButton.onPressed → Activate)으로 작동
// - 돌이 위에 있는 동안: 제자리에서 덜컥거림
// - 돌이 떨어지면: MovingPlatform 경로대로 이동 시작 (이후 계속)
// - 이동 경로·속도는 MovingPlatform에서 설정
[RequireComponent(typeof(MovingPlatform))]
public class RockPlatform : MonoBehaviour, IWorldPausable
{
    enum State { Off, Rattling, Moving }

    [Header("돌 감지")]
    [SerializeField] string rockTag = "Rock";
    [SerializeField] Transform checkPoint;                      // 돌이 놓이는 위치
    [SerializeField] Vector2 checkSize = new Vector2(2f, 0.5f);

    [Header("덜컥거림")]
    [SerializeField] float shakeAmount = 0.05f;     // 흔들림 세기
    [SerializeField] float rattleInterval = 1.2f;   // 몇 초마다 덜컥
    [SerializeField] float rattleDuration = 0.25f;  // 한 번 덜컥하는 시간
    [Tooltip("켜면 위아래로만 흔들림 (옆으로 흔들리면 위에 올린 상자가 미끄러져 떨어짐)")]
    [SerializeField] bool verticalShakeOnly;
    [SerializeField] bool rattleInSpiritWorld;

    [SerializeField] PoisonLower requiredDrain;
    [SerializeField] Collider2D blockingSpiritBox;

    [SerializeField] AudioClip blockedSound;
    [SerializeField, Range(0f, 1f)] float blockedSoundVolume = 0.8f;
    AudioSource blockedSoundSource;
    [SerializeField] AudioClip activationSound;
    [SerializeField, Range(0f, 1f)] float activationSoundVolume = 0.8f;
    AudioSource activationSoundSource;
    internal bool HasActivationSound => activationSound != null;

    void PlayActivationSound()
    {
        if (activationSound == null) return;
        if (blockedSoundSource != null) blockedSoundSource.Stop();
        SHELLSFX8.PlayAttached(this, activationSound, activationSoundVolume, ref activationSoundSource);
    }

    internal bool TryPlayBlockedSound()
    {
        if (blockedSound == null) return false;
        SHELLSFX8.PlayAttached(this, blockedSound, blockedSoundVolume, ref blockedSoundSource);
        return true;
    }

    MovingPlatform platform;
    bool pressureControlled;
    bool pressureHeld;
    internal bool FeedbackPressureHeld => pressureHeld;
    Vector2 pressureRattleCenter;
    Rigidbody2D rb;
    Vector2 checkOffset;

    State state = State.Off;
    float rattleTimer;
    bool rattleCuePlayed;
    bool paused;
    GameObject spiritRattleVisual;
    TilemapRenderer rattleSourceRenderer;
    bool spiritRattleVisible;
    bool sourceRendererWasEnabled;


    void Awake()
    {
        platform = GetComponent<MovingPlatform>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        checkOffset = checkPoint != null ? (Vector2)checkPoint.position - rb.position : Vector2.zero;
        platform.StopMoving();      // 버튼 누르기 전에는 가만히
    }

    // 버튼에서 호출
    public void Activate()
    {
        if (state != State.Off) return;
        state = State.Rattling;
        rattleTimer = 0f;
        rattleCuePlayed = false;
    }

    public void BeginPressure()
    {
        pressureControlled = true;
        pressureHeld = true;
        if (state == State.Off)
        {
            pressureRattleCenter = rb.position;
            Activate();
        }
    }

    public void EndPressure()
    {
        if (!pressureControlled) return;
        pressureHeld = false;
        platform.StopMoving();
        ClearSpiritRattleVisual();
        if (state == State.Rattling && !paused)
            rb.position = pressureRattleCenter;
        state = State.Off;
    }

    void UpdatePressure()
    {
        bool drainReady = requiredDrain == null || requiredDrain.IsDrained;
        bool boxBlocks = blockingSpiritBox != null && blockingSpiritBox.enabled &&
            blockingSpiritBox.gameObject.activeInHierarchy &&
            new Bounds((Vector3)(platform.StartPosition + checkOffset), new Vector3(checkSize.x, checkSize.y, 1f))
                .Intersects(blockingSpiritBox.bounds);

        if (drainReady && !boxBlocks)
        {
            // Spirit time remains stopped: only blocked feedback is allowed.
            if (paused)
            {
                ClearSpiritRattleVisual();
                rattleCuePlayed = false;
                return;
            }
            if (state != State.Moving)
            {
                if (state == State.Rattling)
                    rb.position = pressureRattleCenter;
                state = State.Moving;
                platform.StartMoving();
                PlayActivationSound();
            }
            return;
        }

        if (state == State.Moving)
        {
            platform.StopMoving();
            pressureRattleCenter = rb.position;
            state = State.Rattling;
            rattleTimer = 0f;
            rattleCuePlayed = false;
        }

        rattleTimer += Time.fixedDeltaTime;
        Vector2 offset = RattleOffset();
        if (paused && rattleInSpiritWorld)
            SetSpiritRattleVisual(offset);
        else
            platform.MoveWhileRattling(pressureRattleCenter + offset);
    }

    void FixedUpdate()
    {
        if (!paused) ClearSpiritRattleVisual();
        if (paused && !rattleInSpiritWorld) return;
        if (pressureControlled)
        {
            if (pressureHeld) UpdatePressure();
            return;
        }
        if (paused) return;
        if (state != State.Rattling) return;

        // 돌이 떨어졌으면 원위치로 맞춘 뒤 이동 시작
        if (!RockOnTop())
        {
            state = State.Moving;
            rb.position = platform.StartPosition;
            platform.StartMoving();
            PlayActivationSound();
            return;
        }

        rattleTimer += Time.fixedDeltaTime;
        Vector2 offset = RattleOffset();
        rb.MovePosition(platform.StartPosition + offset);
    }

    Vector2 RattleOffset()
    {
        bool shaking = rattleTimer % rattleInterval < rattleDuration;
        if (shaking && !rattleCuePlayed && shakeAmount > 0f)
            SHELLStage02Feedback.RockRattle(this);
        rattleCuePlayed = shaking;
        if (!shaking) return Vector2.zero;
        return verticalShakeOnly
            ? new Vector2(0f, Random.Range(-1f, 1f) * shakeAmount)
            : Random.insideUnitCircle * shakeAmount;
    }

    bool RockOnTop()
    {
        foreach (var h in Physics2D.OverlapBoxAll(platform.StartPosition + checkOffset, checkSize, 0f))
            if (h.CompareTag(rockTag)) return true;
        return false;
    }

    public void SetWorldPaused(bool value)
    {
        paused = value;
        if (value && rattleInSpiritWorld && state == State.Rattling)
            pressureRattleCenter = rb.position;
        if (!value) ClearSpiritRattleVisual();
    }

    void SetSpiritRattleVisual(Vector2 offset)
    {
        if (spiritRattleVisual == null)
        {
            if (!TryGetComponent(out Tilemap source) ||
                !TryGetComponent(out rattleSourceRenderer)) return;
            spiritRattleVisual = new GameObject("Spirit Lift Visual Rattle");
            spiritRattleVisual.transform.SetParent(transform, false);
            var visualTiles = spiritRattleVisual.AddComponent<Tilemap>();
            visualTiles.tileAnchor = source.tileAnchor;
            visualTiles.orientation = source.orientation;
            visualTiles.orientationMatrix = source.orientationMatrix;
            visualTiles.color = source.color;
            foreach (Vector3Int cell in source.cellBounds.allPositionsWithin)
            {
                if (!source.HasTile(cell)) continue;
                visualTiles.SetTile(cell, source.GetTile(cell));
                visualTiles.SetTileFlags(cell, TileFlags.None);
                visualTiles.SetColor(cell, source.GetColor(cell));
                visualTiles.SetTransformMatrix(cell, source.GetTransformMatrix(cell));
            }
            var visualRenderer = spiritRattleVisual.AddComponent<TilemapRenderer>();
            visualRenderer.sharedMaterials = rattleSourceRenderer.sharedMaterials;
            visualRenderer.sortingLayerID = rattleSourceRenderer.sortingLayerID;
            visualRenderer.sortingOrder = rattleSourceRenderer.sortingOrder;
            visualRenderer.mode = rattleSourceRenderer.mode;
            visualRenderer.sortOrder = rattleSourceRenderer.sortOrder;
            // Deliberately no Rigidbody2D/Collider2D: this is feedback only.
        }
        if (!spiritRattleVisible)
        {
            sourceRendererWasEnabled = rattleSourceRenderer.enabled;
            spiritRattleVisual.SetActive(sourceRendererWasEnabled);
            rattleSourceRenderer.enabled = false;
            spiritRattleVisible = true;
        }
        spiritRattleVisual.transform.position = transform.position + (Vector3)offset;
    }

    void ClearSpiritRattleVisual()
    {
        if (!spiritRattleVisible) return;
        if (spiritRattleVisual != null) spiritRattleVisual.SetActive(false);
        if (rattleSourceRenderer != null) rattleSourceRenderer.enabled = sourceRendererWasEnabled;
        spiritRattleVisible = false;
    }

    void OnDisable() => ClearSpiritRattleVisual();

    void OnDrawGizmosSelected()
    {
        Vector2 center = Application.isPlaying && platform != null ? platform.StartPosition + checkOffset
                       : (checkPoint != null ? (Vector2)checkPoint.position : (Vector2)transform.position);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, checkSize);
    }
}