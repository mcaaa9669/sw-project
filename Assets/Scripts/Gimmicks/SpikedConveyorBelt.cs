using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[ExecuteAlways]
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public sealed class SpikedConveyorBelt : MonoBehaviour, IWorldPausable
{
    const float RollerRadius = 5f / 32f;
    const float ToothPitch = 9.5f / 32f;
    const int TreadOrder = 1;
    const int RetractedToothOrder = TreadOrder - 1;
    const float TreadContactTolerance = 0.02f;
    const float TreadReattachmentGap = 0.1f;

    [SerializeField, Tooltip("Distance between roller centers at Scale X = 1. Changing Scale X also adjusts only the length.")]
    [Range(0.75f, 24f)] float straightLength = 7.75f;
    [SerializeField] float speed = 1.2f;
    [SerializeField] bool solidBody;
    [SerializeField, Tooltip("Start with spikes retracted (OFF). Call SetSpikesRetracted(false) to extend them.")]
    [UnityEngine.Serialization.FormerlySerializedAs("startWithSpikesRetracted")]
    bool startSpikesRetracted;
    [SerializeField, Tooltip("While this belt's spikes are extended, shells released from this belt (e.g. a belt below whose spikes were turned off) attach to this belt's underside spikes.")]
    SpikedConveyorBelt catchShellsFrom;
    [SerializeField, Min(0f), Tooltip("How far below this belt a released shell can be caught.")]
    float catchShellsDistance = 3f;
    [SerializeField, Tooltip("붙은 Shell은 회차점에서도 잡힐 때의 자세를 유지합니다. 필요한 씬 인스턴스에서만 켜세요.")]
    bool preserveCaughtShellPose;
    internal bool PreserveCaughtShellPose => preserveCaughtShellPose;
    [SerializeField, Tooltip("Tilemap below the belt where released shells can reattach when spikes extend.")]
    TilemapCollider2D releasedShellFloor;
    [SerializeField, Range(1f, 1.5f), Tooltip("Local height of shells caught on this belt. On its side, this becomes extra width.")]
    float attachedShellHeightScale = 1f;
    [SerializeField, Tooltip("켜면 붙은 시체가 근처 바닥/벽에 겹쳐도 떨어지지 않고 롤러를 돌아 계속 따라감 (벨트 끝 바로 옆에 바닥이 있을 때)")]
    bool shellsIgnoreWalls;

    [Header("점프 관성")]
    [SerializeField, Tooltip("켜면 이 벨트의 시체에서 점프할 때 시체가 움직이는 속도를 이어받음. 롤러를 도는 시체도 밟고 뛸 수 있음")]
    bool inheritJumpMomentum;
    [SerializeField, Range(0f, 1f), Tooltip("롤러를 도는 시체의 실제 접선 속도에 곱하는 배율 (실제 값은 약 15로 너무 큼)")]
    float turnLaunchScale = 0.25f;
    [SerializeField, Min(0f), Tooltip("롤러에서 받는 속도의 최대 크기")]
    float maxTurnLaunchSpeed = 4f;

    internal bool InheritJumpMomentum => inheritJumpMomentum;
    internal float TurnLaunchScale => turnLaunchScale;
    internal float MaxTurnLaunchSpeed => maxTurnLaunchSpeed;

    public float AttachedShellHeightScale => attachedShellHeightScale;
    public bool AreSpikesRetracting => retractSpikes;
    public bool HasSolidBody => solidBody;
    internal bool ShellsIgnoreWalls => shellsIgnoreWalls;
    // Shells on this belt may overlap the belt they were caught from (the belts sit close together).
    internal bool IgnoresForShellPose(Transform other)
    {
        if (other.IsChildOf(transform))
            return true;

        SpikedConveyorBelt otherBelt = other.GetComponentInParent<SpikedConveyorBelt>();
        return otherBelt != null && (otherBelt == catchShellsFrom || otherBelt.catchShellsFrom == this);
    }
    [SerializeField] Sprite tread;
    [SerializeField] Sprite roller;
    [SerializeField] SpriteRenderer toothPrefab;

    SpriteRenderer movingTread;
    Transform leftRoller;
    Transform rightRoller;
    float rollerAngle;
    MaterialPropertyBlock treadMotionProperties;
    static readonly int BeltDistanceHash = Shader.PropertyToID("_BeltDistance");
    static readonly int BeltPitchHash = Shader.PropertyToID("_BeltPitch");
    static readonly int BeltHalfHeightHash = Shader.PropertyToID("_BeltHalfHeight");

    Transform generated;
    Transform[] links;
    SpriteRenderer[] teeth;
    Collider2D[] toothTriggers;
    BoxCollider2D treadCollider;
    SurfaceEffector2D treadEffector;
    readonly List<Collider2D> emergingSpikeContacts = new();
    bool retractSpikes;
    float retraction;
    float builtLength;
    float builtHorizontalScale;
    float distance;
    bool builtForPlay;
    bool paused;
    bool reactivatedWhilePaused;
    bool reversed;
    float TrackSpeed => reversed ? -speed : speed;
    bool IsTrackMoving => (!paused || reactivatedWhilePaused) && speed != 0f;
#if UNITY_EDITOR
    bool previewDirty = true;
#endif

    float HorizontalScale => Mathf.Max(0.001f, Mathf.Abs(transform.localScale.x));
    float Length => Mathf.Clamp(straightLength * HorizontalScale, 0.75f, 24f);
    float LoopLength => 2f * (builtLength + Mathf.PI * RollerRadius);

    void Awake()
    {
        if (!Application.IsPlaying(gameObject))
            return;
        retractSpikes = startSpikesRetracted;
        retraction = startSpikesRetracted ? 1f : 0f;
    }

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

        if (links == null)
            return;

        float previousRetraction = retraction;
        retraction = Mathf.MoveTowards(retraction, retractSpikes ? 1f : 0f, Time.fixedDeltaTime / 0.35f);
        bool moving = IsTrackMoving;
        if (moving)
            AdvanceTrack(Time.fixedDeltaTime);
        if (moving || retraction != previousRetraction)
            PositionLinks();
        if (retraction < previousRetraction)
            CheckEmergingSpikeContacts();
        if (catchShellsFrom != null && !retractSpikes && retraction == 0f)
            CatchShellsFromBelow();
    }

    // Shells released from catchShellsFrom (spikes turned off) jump onto this belt's underside spikes.
    void CatchShellsFromBelow()
    {
        foreach (Shell shell in FindObjectsByType<Shell>(FindObjectsSortMode.None))
        {
            if (!shell.WasReleasedFrom(catchShellsFrom) || !shell.TryGetComponent(out BoxCollider2D body) ||
                !body.enabled || !body.attachedRigidbody.simulated)
                continue;

            Vector2 center = body.bounds.center;
            Vector2 offset = center - (Vector2)transform.position;
            float along = Vector2.Dot(offset, transform.right);
            float above = Vector2.Dot(offset, transform.up);
            if (Mathf.Abs(along) > builtLength * 0.5f || above >= 0f || above < -catchShellsDistance)
                continue;

            TryAttachToNearestStraightTooth(shell, center, -transform.up, catchShellsFrom);
        }
    }

    internal Vector3 SignalOutlinePoint(int index, int steps)
    {
        bool left = index <= steps;
        int step = left ? index : index - steps - 1;
        float angle = ((left ? 90f : 270f) + 180f * step / steps) * Mathf.Deg2Rad;
        float radius = RollerRadius + 0.035f;
        float x = (left ? -1f : 1f) * builtLength * 0.5f + Mathf.Cos(angle) * radius;
        float y = Mathf.Sin(angle) * radius * Mathf.Abs(transform.lossyScale.y);
        return transform.position + transform.right * x + transform.up * y;
    }

    public void SetDirectionReversed(bool value)
    {
        reversed = value;
        if (treadEffector != null)
            treadEffector.speed = TrackSpeed;
    }

    public void SetWorldPaused(bool value)
    {
        paused = value;
        if (!value)
            reactivatedWhilePaused = false;
        if (treadEffector != null)
            treadEffector.enabled = !value && speed != 0f;
    }

    public void SetSpikesRetracted(bool value)
    {
        if (value == retractSpikes)
            return;

        // The 1-5 lever can restart the belt during the current spirit visit.
        reactivatedWhilePaused = !value && paused && releasedShellFloor != null;
        retractSpikes = value;
        SetSpikeTriggers(!value);
    }

    internal bool IsOnTread(BoxCollider2D shell) =>
        (retractSpikes || releasedShellFloor != null) && speed != 0f &&
        IsAboveTread(shell, TreadContactTolerance);

    bool IsAboveTread(BoxCollider2D shell, float allowedGap)
    {
        if (treadCollider == null || shell == null)
            return false;

        Vector2 offset = shell.bounds.center - treadCollider.bounds.center;
        if (Vector2.Dot(offset, transform.up) <= 0f ||
            Mathf.Abs(Vector2.Dot(offset, transform.right)) >= builtLength * 0.5f)
            return false;

        ColliderDistance2D contact = treadCollider.Distance(shell);
        return contact.isValid && contact.distance <= allowedGap;
    }

    internal void CarryReleasedShell(Shell shell, BoxCollider2D collider, Rigidbody2D body)
    {
        if (!IsOnTread(collider) || Vector2.Dot(body.linearVelocity, transform.up) > 0.1f)
            return;

        // A shell can land after the spikes finish emerging, or pass under a low ceiling.
        if (releasedShellFloor != null && !retractSpikes && retraction == 0f &&
            TryAttachToNearestStraightTooth(shell, collider.bounds.center, transform.up))
            return;

        // Keep using gravity and collisions while this shell has no available seat.
        Vector2 tangent = transform.right;
        Vector2 velocity = body.linearVelocity;
        body.linearVelocity = velocity + (TrackSpeed - Vector2.Dot(velocity, tangent)) * tangent;
    }

    void CheckEmergingSpikeContacts()
    {
        if (toothTriggers == null)
            return;

        // The teeth moved this step, so query their current shapes before physics callbacks.
        Physics2D.SyncTransforms();
        var filter = new ContactFilter2D { useTriggers = false };
        foreach (Collider2D trigger in toothTriggers)
        {
            if (trigger == null || !trigger.TryGetComponent(out Hazard hazard))
                continue;

            trigger.Overlap(filter, emergingSpikeContacts);
            foreach (Collider2D contact in emergingSpikeContacts)
            {
                // Released shells above this tread rejoin a straight-run tooth after extension.
                if (releasedShellFloor != null && contact is BoxCollider2D body &&
                    body.TryGetComponent(out Shell shell) && shell.CanReattachTo(this) &&
                    IsAboveTread(body, TreadReattachmentGap))
                    continue;

                hazard.ResolveEmergingSpikeContact(contact);
            }
        }

        if (retraction == 0f && releasedShellFloor != null)
            ReattachReleasedShells();
    }

    void ReattachReleasedShells()
    {
        Tilemap tilemap = releasedShellFloor.GetComponent<Tilemap>();
        foreach (Shell shell in FindObjectsByType<Shell>(FindObjectsSortMode.None))
        {
            if (!shell.CanReattachTo(this) || !shell.TryGetComponent(out BoxCollider2D body) ||
                !body.enabled || !body.attachedRigidbody.simulated)
                continue;

            Bounds bounds = body.bounds;
            if (IsAboveTread(body, TreadReattachmentGap))
                TryAttachToNearestStraightTooth(shell, bounds.center, transform.up);
            else if (shell.WasReleasedBySpikeRetraction && IsRestingOnPickupFloor(bounds, tilemap))
                TryAttachToNearestStraightTooth(shell, bounds.center, -transform.up);
        }
    }

    bool IsRestingOnPickupFloor(Bounds bounds, Tilemap tilemap)
    {
        // The named tilemap can share a composite collider with adjacent terrain.
        Vector2 bottom = new(bounds.center.x, bounds.min.y + 0.02f);
        RaycastHit2D hit = Physics2D.Raycast(bottom, Vector2.down, 0.12f, 1 << releasedShellFloor.gameObject.layer);
        return hit && hit.normal.y >= 0.5f &&
            (hit.collider == releasedShellFloor || hit.collider == releasedShellFloor.composite) &&
            tilemap.HasTile(tilemap.WorldToCell(hit.point - Vector2.up * 0.04f));
    }

    bool TryAttachToNearestStraightTooth(Shell shell, Vector2 center, Vector2 side, SpikedConveyorBelt releasedFrom = null)
    {
        Transform closestTooth = FindNearestStraightTooth(center, side);
        return closestTooth != null && shell.TryReattachToConveyor(this, closestTooth, releasedFrom);
    }

    // Spikes are fully out (not retracting and not still emerging).
    public bool AreSpikesFullyExtended => !retractSpikes && retraction == 0f;

    // The straight-run tooth facing `side` (transform.up = top run) closest to `center` along the belt.
    // Its first child is the seat where a carried object sits. Null before the belt is built for play.
    public Transform FindNearestStraightTooth(Vector2 center, Vector2 side)
    {
        if (links == null)
            return null;

        Transform closestTooth = null;
        float closestDistance = float.PositiveInfinity;
        foreach (Transform tooth in links)
        {
            if (Vector2.Dot(tooth.up, side) < 0.9999f)
                continue;

            float distanceToShell = Mathf.Abs(Vector2.Dot(tooth.position - (Vector3)center, transform.right));
            if (distanceToShell < closestDistance)
            {
                closestTooth = tooth;
                closestDistance = distanceToShell;
            }
        }

        return closestTooth;
    }

    void SetSpikeTriggers(bool enabled)
    {
        if (toothTriggers == null)
            return;

        foreach (Collider2D trigger in toothTriggers)
            if (trigger != null)
                trigger.enabled = enabled;
    }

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

        if (!forPlay || !builtForPlay)
        {
            retractSpikes = startSpikesRetracted;
            retraction = retractSpikes ? 1f : 0f;
        }

        builtLength = Length;
        builtHorizontalScale = HorizontalScale;
        builtForPlay = forPlay;
        distance = 0f;
        rollerAngle = 0f;
        var parts = new GameObject("Conveyor parts");
        if (!forPlay)
            parts.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
        generated = parts.transform;
        generated.SetParent(transform, false);
        // Convert local horizontal scale into track length before positioning teeth on the loop.
        generated.localScale = new Vector3(1f / builtHorizontalScale, 1f, 1f);

        SpriteRenderer middle = AddVisual("Repeating tread", tread, TreadOrder);
        middle.drawMode = SpriteDrawMode.Tiled;
        middle.size = new Vector2(builtLength, tread.bounds.size.y);

        movingTread = middle;
        Material motion = Resources.Load<Material>("SHELL_VFX/ConveyorTreadMotion");
        if (motion != null) middle.sharedMaterial = motion;
        treadMotionProperties ??= new MaterialPropertyBlock();

        leftRoller = AddVisual("Left roller", roller, 3).transform;
        rightRoller = AddVisual("Right roller", roller, 3).transform;
        leftRoller.localPosition = Vector3.left * (builtLength * 0.5f);
        rightRoller.localPosition = Vector3.right * (builtLength * 0.5f);

        if (solidBody)
            AddBodyColliders(middle.size);

        links = new Transform[Mathf.Max(4, Mathf.RoundToInt(LoopLength / ToothPitch))];
        teeth = new SpriteRenderer[links.Length];
        toothTriggers = forPlay ? new Collider2D[links.Length] : null;
        for (int i = 0; i < links.Length; i++)
        {
            SpriteRenderer tooth = forPlay
                ? Instantiate(toothPrefab, generated)
                : AddVisual("Spike preview", toothPrefab.sprite, toothPrefab.sortingOrder);
            tooth.gameObject.layer = gameObject.layer;
            links[i] = tooth.transform;
            teeth[i] = tooth;
            if (forPlay)
            {
                Collider2D trigger = tooth.GetComponent<Collider2D>();
                toothTriggers[i] = trigger;
                if (retractSpikes && trigger != null)
                    trigger.enabled = false;
            }
        }

        PositionLinks();
        UpdateTreadMotion();
    }

    void AddBodyColliders(Vector2 treadSize)
    {
        var body = new GameObject("Solid conveyor body");
        body.layer = LayerMask.NameToLayer("Ground");
        body.transform.SetParent(generated, false);
        if (!builtForPlay)
            body.hideFlags = HideFlags.DontSave;

        treadCollider = body.AddComponent<BoxCollider2D>();
        treadCollider.size = treadSize;
        treadCollider.usedByEffector = true;

        treadEffector = body.AddComponent<SurfaceEffector2D>();
        treadEffector.speed = TrackSpeed;
        treadEffector.forceScale = 0.8f;
        treadEffector.useContactForce = false;
        treadEffector.useFriction = true;
        treadEffector.useBounce = false;
        treadEffector.enabled = !paused && speed != 0f;

        // Match the roller ends without putting rectangular corners outside the sprite.
        for (int side = -1; side <= 1; side += 2)
        {
            var rollerCollider = body.AddComponent<CircleCollider2D>();
            rollerCollider.offset = Vector2.right * (side * builtLength * 0.5f);
            rollerCollider.radius = Mathf.Min(roller.bounds.extents.x, roller.bounds.extents.y);
            rollerCollider.usedByEffector = true;
        }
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

    void AdvanceTrack(float deltaTime)
    {
        if (!IsTrackMoving) return;
        float travel = TrackSpeed * deltaTime;
        distance = Mathf.Repeat(distance + travel, LoopLength);
        // Keep roller phase independent of track-distance wrapping to avoid jumps.
        rollerAngle = Mathf.Repeat(rollerAngle - travel / RollerRadius * Mathf.Rad2Deg, 360f);
        UpdateTreadMotion();
    }

    void UpdateTreadMotion()
    {
        if (movingTread != null && links != null && links.Length > 0)
        {
            movingTread.GetPropertyBlock(treadMotionProperties);
            treadMotionProperties.SetFloat(BeltDistanceHash, distance);
            // An integer number of ribs closes the same loop as the spikes.
            // This keeps the surface continuous when distance wraps at the join.
            treadMotionProperties.SetFloat(BeltPitchHash, LoopLength / links.Length);
            treadMotionProperties.SetFloat(BeltHalfHeightHash, tread.bounds.extents.y);
            movingTread.SetPropertyBlock(treadMotionProperties);
        }
        Quaternion spin = Quaternion.Euler(0f, 0f, rollerAngle);
        if (leftRoller != null) leftRoller.localRotation = spin;
        if (rightRoller != null) rightRoller.localRotation = spin;
    }

    void PositionLinks()
    {
        float spacing = LoopLength / links.Length;
        for (int i = 0; i < links.Length; i++)
        {
            float offset = Mathf.Repeat(distance + i * spacing, LoopLength);
            SamplePath(offset, out Vector2 position, out float angle);
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            if (retraction > 0f)
                position -= (Vector2)(rotation * Vector3.up) * (teeth[i].sprite.bounds.max.y * retraction);

            links[i].SetLocalPositionAndRotation(position, rotation);
            SpriteRenderer tooth = teeth[i];
            tooth.sortingOrder = retraction > 0f ? RetractedToothOrder : toothPrefab.sortingOrder;
            tooth.enabled = retraction < 1f;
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
