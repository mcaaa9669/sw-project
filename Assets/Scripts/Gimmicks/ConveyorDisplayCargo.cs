using UnityEngine;

// 전시용: 물건(상자 등)이 진짜 Shell처럼 가시 컨베이어에 박혀 움직이게 한다.
//   가시가 나와 있고 물건이 가시에 닿는 거리에 있음 → 가장 가까운 가시에 박혀 벨트를 따라 돈다
//     (윗면 가시: 벨트 위에 올라간 물건 / 아랫면 가시: 벨트 아래 받침에 놓인 물건)
//   가시가 들어감 → 물건이 풀려서 떨어진다 (윗면이면 벨트 위를 미끄러지다 끝에서, 아랫면이면 바로 아래로)
//   닿는 거리 밖으로 떨어진 물건은 그대로 놓여 있다 (순간이동해서 돌아오지 않음)
// 레버의 On Activated / On Deactivated 에 이 벨트의 SetSpikesRetracted(true/false)를 연결하면 진짜 벨트와 같이 움직인다.
public sealed class ConveyorDisplayCargo : MonoBehaviour
{
    [SerializeField] SpikedConveyorBelt belt;
    [SerializeField, Tooltip("가시에 박을 물건. Rigidbody2D와 Collider2D가 있어야 함")]
    Rigidbody2D cargo;
    [SerializeField, Min(0f), Tooltip("가시 끝과 물건 면 사이가 이 거리 이하면 붙는다 (월드 단위)")]
    float reach = 0.35f;

    Transform originalParent;
    Collider2D cargoCollider;
    bool attached;

    void Start()
    {
        if (belt == null || cargo == null)
        {
            Debug.LogWarning($"[ConveyorDisplayCargo] {name}: Belt와 Cargo를 연결하세요.", this);
            enabled = false;
            return;
        }
        originalParent = cargo.transform.parent;
        cargoCollider = cargo.GetComponent<Collider2D>();
    }

    void FixedUpdate()
    {
        if (attached)
        {
            if (belt.AreSpikesRetracting) Release();
            return;
        }

        if (belt.AreSpikesFullyExtended && cargoCollider != null)
            TryAttach();
    }

    void TryAttach()
    {
        Vector2 up = belt.transform.up;
        Bounds bounds = cargoCollider.bounds;
        // 벨트보다 위에 있으면 윗면 가시, 아래에 있으면 아랫면 가시
        Vector2 side = Vector2.Dot((Vector2)bounds.center - (Vector2)belt.transform.position, up) >= 0f ? up : -up;

        Transform tooth = belt.FindNearestStraightTooth(bounds.center, side);
        if (tooth == null || tooth.childCount == 0) return;
        Transform seat = tooth.GetChild(0);

        // 가로: 물건이 그 가시 위(아래)에 걸쳐 있어야 함 (벨트 끝 바깥으로 떨어진 물건은 제외)
        Vector2 right = belt.transform.right;
        float halfWidth = Mathf.Abs(right.x) * bounds.extents.x + Mathf.Abs(right.y) * bounds.extents.y;
        if (Mathf.Abs(Vector2.Dot((Vector2)bounds.center - (Vector2)seat.position, right)) > halfWidth)
            return;

        // 세로: 가시 끝(seat)과 물건의 벨트 쪽 면 사이 거리. 음수면 가시가 이미 물건에 박혀 있는 상태
        float halfHeight = Mathf.Abs(side.x) * bounds.extents.x + Mathf.Abs(side.y) * bounds.extents.y;
        Vector2 facing = (Vector2)bounds.center - side * halfHeight;
        float gap = Vector2.Dot(facing - (Vector2)seat.position, side);
        if (gap > reach || gap < -(halfHeight * 2f)) return;

        Attach(seat);
    }

    void Attach(Transform seat)
    {
        cargo.bodyType = RigidbodyType2D.Kinematic;
        cargo.linearVelocity = Vector2.zero;
        cargo.angularVelocity = 0f;

        Transform t = cargo.transform;
        t.SetParent(seat, true);
        t.rotation = seat.rotation;
        t.position = seat.position + seat.up * UndersideDistance(t);
        attached = true;
    }

    void Release()
    {
        Transform t = cargo.transform;
        t.SetParent(originalParent, true);
        t.rotation = Quaternion.identity;
        cargo.bodyType = RigidbodyType2D.Dynamic;
        cargo.linearVelocity = Vector2.zero;
        cargo.angularVelocity = 0f;
        attached = false;
    }

    // 물건 중심에서 바닥면까지의 거리 (가시 끝에 바닥면이 닿게)
    float UndersideDistance(Transform t)
    {
        if (cargoCollider is BoxCollider2D box)
            return (box.size.y * 0.5f - box.offset.y) * Mathf.Abs(t.lossyScale.y);
        return cargoCollider != null ? cargoCollider.bounds.extents.y : 0f;
    }
}
