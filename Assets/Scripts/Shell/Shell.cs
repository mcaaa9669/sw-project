using UnityEngine;
using System.Collections.Generic;

// �÷��̾ ���� �ڸ��� ���� shell
// ��� ������ ���� PlayerController�� �Ʒ� �Լ� �� �ϳ��� ȣ��
[RequireComponent(typeof(Rigidbody2D))]
[DefaultExecutionOrder(-90)]
public class Shell : MonoBehaviour
{
    bool burning;
    internal bool TryBeginBurning()
    {
        if (burning) return false;
        burning = true;
        return true;
    }

    Rigidbody2D rb;
    Transform conveyorSeat;
    SpikedConveyorBelt conveyor;
    SpikedConveyorBelt releasedFromConveyor;
    BoxCollider2D bodyCollider;
    internal bool WasReleasedBySpikeRetraction { get; private set; }
    bool attachedToSpikeSeat;
    Transform flippingSpikeAnchor;
    float gravityBeforeFlippingAttachment;
    bool rotationFrozenBeforeFlippingAttachment;
    Vector3 staticSpikeContactOffset;
    bool frozeRotationBeforeAttachment;
    Vector3 scaleBeforeConveyor;
    bool preserveTransferPose;
    Quaternion transferRotation;

    public bool IsAttachedToConveyor => conveyor != null && conveyorSeat != null;
    internal bool AllowsJumpDuringConveyorTurn => IsAttachedToConveyor && conveyor.HasSolidBody;
    internal bool InheritsJumpMomentum => IsAttachedToConveyor && conveyor.InheritJumpMomentum;

    // 직전 물리 프레임의 자세 (롤러를 도는 중에도 지점 속도를 구하기 위해)
    Vector3 conveyorPosePosition;
    Quaternion conveyorPoseRotation = Quaternion.identity;
    bool hasConveyorPose;
    public bool IsTurningOnConveyor { get; private set; }
    public Vector2 ConveyorVelocity { get; private set; }
    [SerializeField, Min(0f)] float poisonHorizontalDamping = 8f;

    readonly HashSet<Collider2D> poisonContacts = new();
    readonly List<RaycastHit2D> conveyorMoveHits = new();
    readonly List<Collider2D> conveyorPoseHits = new();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PoisonTrigger>() == null)
            return;

        poisonContacts.RemoveWhere(c =>
            c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        if (poisonContacts.Add(other) && poisonContacts.Count == 1 &&
            SHELLSoundAuto.UsesPoisonAndRespawnSounds(gameObject.scene))
            SHELLSoundAuto.PlayPoisonEnter();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        poisonContacts.Remove(other);
    }

    void FixedUpdate()
    {
        if (flippingSpikeAnchor != null &&
            Vector2.Dot(flippingSpikeAnchor.up, Vector2.up) <= 0f)
            ReleaseFromFlippingPlatform();
        if (attachedToSpikeSeat)
        {
            if (conveyor != null && conveyor.AreSpikesRetracting)
            {
                ReleaseFromConveyor();
                return;
            }

            if (conveyorSeat != null)
            {
                Vector2 previousPosition = transform.position;
                Vector3 previousPose = transform.position;
                Quaternion previousRotation = transform.rotation;
                UpdateConveyorSupport();
                if (!TryFollowConveyorSeat())
                {
                    ReleaseFromConveyor();
                    return;
                }

                ConveyorVelocity = IsTurningOnConveyor ? Vector2.zero
                    : ((Vector2)transform.position - previousPosition) / Time.fixedDeltaTime;

                conveyorPosePosition = previousPose;
                conveyorPoseRotation = previousRotation;
                hasConveyorPose = true;
            }
            else
                Destroy(gameObject);
            return;
        }
        if (rb.bodyType != RigidbodyType2D.Dynamic)
            return;

        if (releasedFromConveyor != null)
        {
            releasedFromConveyor.CarryReleasedShell(this, bodyCollider, rb);
            if (attachedToSpikeSeat)
                return;
        }

        // 비활성화되거나 삭제된 독 영역은 제외
        poisonContacts.RemoveWhere(c =>
            c == null || !c.enabled || !c.gameObject.activeInHierarchy);

        if (poisonContacts.Count == 0) return;

        Vector2 velocity = rb.linearVelocity;

        // 가로 속도만 감쇠. 세로 속도는 유지.
        velocity.x *= Mathf.Exp(
            -poisonHorizontalDamping * Time.fixedDeltaTime);

        rb.linearVelocity = velocity;
    }

    void OnDisable()
    {
        poisonContacts.Clear();
        ConveyorVelocity = Vector2.zero;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<BoxCollider2D>();
    }

    internal bool CanReattachTo(SpikedConveyorBelt belt) =>
        !attachedToSpikeSeat && releasedFromConveyor == belt;

    internal bool IsOnConveyorTread =>
        releasedFromConveyor != null && releasedFromConveyor.IsOnTread(bodyCollider);

    internal bool WasReleasedFrom(SpikedConveyorBelt belt) =>
        belt != null && !attachedToSpikeSeat && releasedFromConveyor == belt;

    // releasedFrom: 다른 벨트에서 풀려난 shell을 이 벨트로 옮길 때 그 벨트 (null이면 같은 벨트에 다시 붙음)
    internal bool TryReattachToConveyor(SpikedConveyorBelt belt, Transform tooth, SpikedConveyorBelt releasedFrom = null)
    {
        if (!(releasedFrom != null ? WasReleasedFrom(releasedFrom) : CanReattachTo(belt)))
            return false;

        Transform seat = tooth.GetChild(0);
        Vector3 attachedScale = transform.lossyScale;
        attachedScale.y *= belt.AttachedShellHeightScale;
        Quaternion rotation = belt.PreserveCaughtShellPose ? transform.rotation : seat.rotation;
        Vector3 position = GetConveyorSeatPosition(seat, attachedScale, rotation);
        if (bodyCollider != null && IsConveyorPoseBlocked(belt, position, rotation, attachedScale))
            return false;

        OnSpikeDeath(tooth, seat);
        return IsAttachedToConveyor;
    }

    void Start()
    {
        if (!SHELLSoundAuto.UsesPoisonAndRespawnSounds(gameObject.scene)) return;

        // Spawn setup has now assigned the final position and scale. Seed existing
        // poison overlaps silently so only a later outside-to-inside entry plays.
        Physics2D.SyncTransforms();
        var filter = new ContactFilter2D { useTriggers = true };
        var overlaps = new List<Collider2D>();
        foreach (Collider2D body in GetComponentsInChildren<Collider2D>())
        {
            if (!body.enabled || body.attachedRigidbody != rb) continue;
            body.Overlap(filter, overlaps);
            foreach (Collider2D other in overlaps)
                if (other.GetComponent<PoisonTrigger>() != null)
                    poisonContacts.Add(other);
        }
    }

    // ����: ���� ��ġ�� ����
    internal void AlignToSpikeSurface(Collider2D surface)
    {
        if (surface == null || bodyCollider == null) return;

        // Use the final scaled shell collider, not the player's differently shaped body.
        Physics2D.SyncTransforms();
        Vector2 outward = surface.transform.up;
        Vector2 surfacePoint;
        if (surface is BoxCollider2D box)
            surfacePoint = box.transform.TransformPoint(box.offset + Vector2.up * (box.size.y * 0.5f));
        else
        {
            Bounds bounds = surface.bounds;
            surfacePoint = (Vector2)bounds.center + outward *
                (Mathf.Abs(outward.x) * bounds.extents.x + Mathf.Abs(outward.y) * bounds.extents.y);
        }

        Bounds shellBounds = bodyCollider.bounds;
        float underside = Vector2.Dot(shellBounds.center, outward) -
            (Mathf.Abs(outward.x) * shellBounds.extents.x + Mathf.Abs(outward.y) * shellBounds.extents.y);
        float penetration = Vector2.Dot(surfacePoint, outward) - underside;
        if (penetration <= 0f) return;

        transform.position += (Vector3)(outward * (penetration + 0.005f));
        rb.position = transform.position;
    }

    public void OnSpikeDeath(Transform spikeAnchor = null, Transform shellSeat = null)
    {
        if (spikeAnchor == null)
        {
            Freeze();
            return;
        }

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        frozeRotationBeforeAttachment = rb.freezeRotation;
        rb.freezeRotation = false;

        if (shellSeat == null)
        {
            if (spikeAnchor.GetComponentInParent<FlippingSpikePlatform>() != null)
            {
                flippingSpikeAnchor = spikeAnchor;
                gravityBeforeFlippingAttachment = rb.gravityScale;
                rotationFrozenBeforeFlippingAttachment = frozeRotationBeforeAttachment;
            }
            transform.SetParent(spikeAnchor, true);
            return;
        }

        conveyor = spikeAnchor.GetComponentInParent<SpikedConveyorBelt>();
        preserveTransferPose = conveyor != null && conveyor.PreserveCaughtShellPose;
        transferRotation = transform.rotation;
        if (preserveTransferPose)
        {
            transform.SetParent(null, true);
            rb.freezeRotation = true;
        }
        if (conveyor == null)
        {
            // Retracting spikes share a height seat, not a single horizontal death spot.
            // Keep this shell's contact X/Z independently of other shells on that spike.
            staticSpikeContactOffset = transform.position - shellSeat.position;
        }
        if (conveyor != null)
        {
            scaleBeforeConveyor = transform.localScale;
            Vector3 scale = scaleBeforeConveyor;
            scale.y *= conveyor.AttachedShellHeightScale;
            transform.localScale = scale;
        }

        conveyorSeat = shellSeat;
        attachedToSpikeSeat = true;
        UpdateConveyorSupport();
        if (!TryFollowConveyorSeat())
        {
            ReleaseFromConveyor();
            return;
        }

        if (releasedFromConveyor != null)
        {
            releasedFromConveyor = null;
            WasReleasedBySpikeRetraction = false;
            if (WorldStateManager.Instance != null)
                WorldStateManager.Instance.ForgetReleasedShellSnapshot(rb);
        }
    }

    internal void ReleaseFromRetractingSpike(Transform seat)
    {
        if (!attachedToSpikeSeat || conveyor != null || conveyorSeat != seat)
            return;
        attachedToSpikeSeat = false;
        conveyorSeat = null;
        preserveTransferPose = false;
        IsTurningOnConveyor = false;
        ConveyorVelocity = Vector2.zero;
        transform.SetParent(null, true);
        if (bodyCollider != null) bodyCollider.isTrigger = false;
        rb.freezeRotation = frozeRotationBeforeAttachment;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        if (WorldStateManager.Instance != null)
            WorldStateManager.Instance.ResumeReleasedShell(rb);
        else
            rb.bodyType = RigidbodyType2D.Dynamic;
        rb.WakeUp();
    }

    void ReleaseFromFlippingPlatform()
    {
        // Once the spike face turns sideways/downward it can no longer hold a shell.
        // Detach in world space, and discard any spirit-world freeze snapshot.
        flippingSpikeAnchor = null;
        transform.SetParent(null, true);
        rb.freezeRotation = rotationFrozenBeforeFlippingAttachment;
        rb.gravityScale = gravityBeforeFlippingAttachment;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        if (WorldStateManager.Instance != null)
            WorldStateManager.Instance.ResumeReleasedShell(rb);
        else
            rb.bodyType = RigidbodyType2D.Dynamic;
        rb.WakeUp();
    }

    void ReleaseFromConveyor()
    {
        if (conveyor != null && conveyor.HasSolidBody)
        {
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (releasedFromConveyor != conveyor)
                WasReleasedBySpikeRetraction = false;
            releasedFromConveyor = conveyor;
            WasReleasedBySpikeRetraction |= conveyor.AreSpikesRetracting;
        }

        attachedToSpikeSeat = false;
        preserveTransferPose = false;
        conveyor = null;
        conveyorSeat = null;
        IsTurningOnConveyor = false;
        ConveyorVelocity = Vector2.zero;
        hasConveyorPose = false;

        transform.localScale = scaleBeforeConveyor;

        if (bodyCollider != null)
            bodyCollider.isTrigger = false;

        rb.freezeRotation = frozeRotationBeforeAttachment;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        if (WorldStateManager.Instance != null)
            WorldStateManager.Instance.ResumeReleasedShell(rb);
        else
            rb.bodyType = RigidbodyType2D.Dynamic;
    }

    // 한 점의 실제 속도: 직전 프레임 자세와 지금 자세를 비교 (롤러를 도는 중이면 접선 속도)
    internal Vector2 GetConveyorPointVelocity(Vector2 worldPoint)
    {
        if (!IsAttachedToConveyor || !hasConveyorPose)
            return ConveyorVelocity;

        Vector3 local = Quaternion.Inverse(transform.rotation) * ((Vector3)worldPoint - transform.position);
        Vector3 previous = conveyorPosePosition + conveyorPoseRotation * local;
        return ((Vector2)worldPoint - (Vector2)previous) / Time.fixedDeltaTime;
    }

    // 롤러를 도는 시체를 밟고 뛸 때 받는 속도: 방향은 실제대로, 크기는 벨트 설정으로 줄임
    internal Vector2 GetTurnLaunchVelocity(Vector2 worldPoint)
    {
        if (!InheritsJumpMomentum)
            return Vector2.zero;

        Vector2 velocity = GetConveyorPointVelocity(worldPoint) * conveyor.TurnLaunchScale;
        return Vector2.ClampMagnitude(velocity, conveyor.MaxTurnLaunchSpeed);
    }

    void UpdateConveyorSupport()
    {
        if (conveyor == null) return;

        // Keep sensor overlap active through the turn, but remove the rotating contact surface.
        bool turning = Mathf.Abs(Vector3.Dot(conveyorSeat.up, conveyor.transform.up)) < 0.9999f;
        IsTurningOnConveyor = turning;
        if (bodyCollider != null && bodyCollider.isTrigger != turning)
            bodyCollider.isTrigger = turning;
    }

    bool TryFollowConveyorSeat()
    {
        Quaternion rotation = preserveTransferPose ? transferRotation : conveyorSeat.rotation;
        Vector3 scale = transform.lossyScale;
        Vector3 position = GetConveyorSeatPosition(conveyorSeat, scale, rotation);
        if (conveyor == null)
        {
            // Correct only height; follow spike movement without centering every shell.
            position.x = conveyorSeat.position.x + staticSpikeContactOffset.x;
            position.z = conveyorSeat.position.z + staticSpikeContactOffset.z;
        }
        if (conveyor != null && conveyor.HasSolidBody && !conveyor.ShellsIgnoreWalls && bodyCollider != null &&
            IsConveyorPoseBlocked(conveyor, position, rotation, scale))
            return false;

        transform.SetPositionAndRotation(position, rotation);
        if (preserveTransferPose)
        {
            rb.rotation = transferRotation.eulerAngles.z;
            rb.angularVelocity = 0f;
        }
        return true;
    }

    Vector3 GetConveyorSeatPosition(Transform seat, Vector3 scale, Quaternion rotation)
    {
        if (bodyCollider == null)
            return seat.position;

        if (!preserveTransferPose && rotation == seat.rotation)
        {
            Vector2 underside = bodyCollider.offset - Vector2.up * (bodyCollider.size.y * 0.5f);
            return seat.position - rotation * Vector3.Scale(underside, scale);
        }

        Vector3 center = Vector3.Scale(bodyCollider.offset, scale);
        Vector3 halfSize = Vector3.Scale(bodyCollider.size, scale) * 0.5f;
        Vector3 normal = Quaternion.Inverse(rotation) * seat.up;
        float radius = Mathf.Abs(normal.x * halfSize.x) + Mathf.Abs(normal.y * halfSize.y);
        return seat.position + seat.up * radius - rotation * center;
    }

    bool IsConveyorPoseBlocked(SpikedConveyorBelt belt, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        // The attached shell is kinematic. Test its route before moving it into a wall.
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(LayerMask.GetMask("Ground", "Wall"));
        Vector2 size = Vector2.Scale(bodyCollider.size, scale);
        size = Vector2.Max(size - Vector2.one * 0.02f, Vector2.one * 0.01f);
        Vector3 localCenter = Vector3.Scale(bodyCollider.offset, scale);
        Vector2 from = transform.position + transform.rotation * localCenter;
        Vector2 to = position + rotation * localCenter;
        Vector2 travel = to - from;
        if (travel.sqrMagnitude > 0.000001f)
        {
            Vector2 direction = travel.normalized;
            Physics2D.BoxCast(from, size, transform.eulerAngles.z, direction, filter,
                conveyorMoveHits, travel.magnitude);
            foreach (RaycastHit2D hit in conveyorMoveHits)
                if (!belt.IgnoresForShellPose(hit.collider.transform) &&
                    Vector2.Dot(hit.normal, direction) < -0.01f)
                    return true;
        }

        // Check the destination too because the shell can rotate around the rollers.
        Physics2D.OverlapBox(to, size, rotation.eulerAngles.z, filter, conveyorPoseHits);
        foreach (Collider2D hit in conveyorPoseHits)
            if (!belt.IgnoresForShellPose(hit.transform))
                return true;
        return false;
    }


    // ������: ���� ��Ģ�� ���� �������ų� ���ο��� �̲�����
    public void OnLaserDeath()
    {
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.freezeRotation = true;                 // �������� �ʰ� �̲�������
    }

    // ��: 3�� �� �׶��� ��ġ�� ����
    public void OnPoisonDeath()
    {
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.freezeRotation = true;
    }

    void Freeze()
    {
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;
    }
}
