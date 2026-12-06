using UnityEngine;
using UnityEngine.Events;

// 플레이어가 범위에 들어오면 키 입력 없이 바로 지정 위치로 순간이동 (히든 스테이지 출구 등)
// - F키로 쓰는 포털은 TeleportPortal, 닿기만 하면 이동하는 출구는 이 컴포넌트
[RequireComponent(typeof(Collider2D))]
public class AutoTeleportZone : MonoBehaviour
{
    [Tooltip("순간이동할 위치 (체크포인트를 넣으면 그 체크포인트 위치로)")]
    [SerializeField] Transform destination;
    [SerializeField] Vector2 arriveOffset = Vector2.zero;

    [Tooltip("살아 있는(현실) 상태에서 작동")]
    [SerializeField] bool allowAlive = true;
    [Tooltip("영혼 상태에서 작동")]
    [SerializeField] bool allowSoul = false;
    [Tooltip("이동하면서 중력을 정상으로 되돌림")]
    [SerializeField] bool resetGravity = true;

    [Tooltip("순간이동한 직후 호출 (효과음, VFX 등)")]
    public UnityEvent<PlayerController> onPlayerTeleported;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other) => TryTeleport(other);
    void OnTriggerStay2D(Collider2D other) => TryTeleport(other);

    void TryTeleport(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;
        if (player.IsSoul ? !allowSoul : (!allowAlive || player.IsDead)) return;

        if (destination == null)
        {
            Debug.LogWarning($"[출구] {name}: Destination이 비어 있어서 이동할 수 없음", this);
            return;
        }

        Vector2 target = (Vector2)destination.position + arriveOffset;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = target;
            body.linearVelocity = Vector2.zero;
        }
        player.transform.position = new Vector3(target.x, target.y, player.transform.position.z);

        if (resetGravity && player.IsGravityFlipped)
            player.SetGravityFlipped(false);

        Debug.Log($"[출구] {player.name} → {destination.name} ({target})", this);
        onPlayerTeleported?.Invoke(player);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.8f);
        if (TryGetComponent(out BoxCollider2D box))
            Gizmos.DrawWireCube(transform.TransformPoint(box.offset), Vector3.Scale(box.size, transform.lossyScale));
        if (destination == null) return;
        Gizmos.DrawLine(transform.position, destination.position + (Vector3)arriveOffset);
    }
}
