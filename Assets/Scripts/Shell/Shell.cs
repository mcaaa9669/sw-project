using UnityEngine;
using System.Collections.Generic;

// �÷��̾ ���� �ڸ��� ���� shell
// ��� ������ ���� PlayerController�� �Ʒ� �Լ� �� �ϳ��� ȣ��
[RequireComponent(typeof(Rigidbody2D))]
[DefaultExecutionOrder(-90)]
public class Shell : MonoBehaviour
{
    Rigidbody2D rb;
    Transform conveyorSeat;
    SpikedConveyorBelt conveyor;
    BoxCollider2D conveyorBody;
    bool attachedToConveyor;

    public bool IsAttachedToConveyor => conveyorSeat != null;
    public bool IsTurningOnConveyor { get; private set; }
    public Vector2 ConveyorVelocity { get; private set; }
    [SerializeField, Min(0f)] float poisonHorizontalDamping = 8f;

    readonly HashSet<Collider2D> poisonContacts = new();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PoisonTrigger>() != null)
            poisonContacts.Add(other);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        poisonContacts.Remove(other);
    }

    void FixedUpdate()
    {
        if (attachedToConveyor)
        {
            if (conveyorSeat != null)
            {
                Vector2 previousPosition = transform.position;
                UpdateConveyorSupport();
                FollowConveyorSeat();
                ConveyorVelocity = IsTurningOnConveyor ? Vector2.zero
                    : ((Vector2)transform.position - previousPosition) / Time.fixedDeltaTime;
            }
            else
                Destroy(gameObject);
            return;
        }
        // 비활성화되거나 삭제된 독 영역은 제외
        poisonContacts.RemoveWhere(c =>
            c == null || !c.enabled || !c.gameObject.activeInHierarchy);

        if (poisonContacts.Count == 0) return;
        if (rb.bodyType != RigidbodyType2D.Dynamic) return;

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

    void Awake() => rb = GetComponent<Rigidbody2D>();

    // ����: ���� ��ġ�� ����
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
        rb.freezeRotation = false;

        if (shellSeat == null)
        {
            transform.SetParent(spikeAnchor, true);
            return;
        }

        conveyor = spikeAnchor.GetComponentInParent<SpikedConveyorBelt>();
        if (conveyor != null)
        {
            Vector3 scale = transform.localScale;
            scale.y *= conveyor.AttachedShellHeightScale;
            transform.localScale = scale;
        }

        conveyorSeat = shellSeat;
        attachedToConveyor = true;
        TryGetComponent(out conveyorBody);
        UpdateConveyorSupport();
        FollowConveyorSeat();
    }

    void UpdateConveyorSupport()
    {
        if (conveyor == null) return;

        // Keep sensor overlap active through the turn, but remove the rotating contact surface.
        bool turning = Mathf.Abs(Vector3.Dot(conveyorSeat.up, conveyor.transform.up)) < 0.9999f;
        if (turning == IsTurningOnConveyor) return;

        IsTurningOnConveyor = turning;
        if (conveyorBody != null)
            conveyorBody.isTrigger = turning;
    }

    void FollowConveyorSeat()
    {
        Quaternion rotation = conveyorSeat.rotation;
        Vector3 offset = Vector3.zero;
        if (conveyorBody != null)
        {
            Vector2 underside = conveyorBody.offset - Vector2.up * (conveyorBody.size.y * 0.5f);
            offset = rotation * Vector3.Scale(underside, transform.lossyScale);
        }

        transform.SetPositionAndRotation(conveyorSeat.position - offset, rotation);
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