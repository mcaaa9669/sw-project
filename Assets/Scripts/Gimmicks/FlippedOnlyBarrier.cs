using UnityEngine;

// 플레이어가 거꾸로(중력 반전) 상태일 때만 막히는 벽 / 천장
// 예) Stage02 2-3: 거꾸로 상태로 위쪽 2-4로 떨어져 올라가지 못하게 막기
//
// 쓰는 법
//   1. 막을 자리에 투명 오브젝트를 만들고 콜라이더(Box, Polygon, Tilemap 등 아무거나)를 붙인다.
//      Is Trigger는 꺼도 되고 켜 둬도 된다 (시작할 때 자동으로 끈다).
//   2. 이 컴포넌트를 붙인다. Player는 비워 두면 씬에서 자동으로 찾는다.
//   3. (선택) 막혔다는 걸 보여 줄 그림이 있으면 Visual에 넣는다. 거꾸로일 때만 보인다.
//
// 동작
//   - 플레이어만 막는다. 시체(Shell)나 다른 물체는 언제나 그냥 통과한다.
//   - 바로 선 상태에서는 플레이어도 그냥 통과한다.
//   - 벽 자리에 겹쳐 있는 채로 거꾸로가 되면, 끼지 않도록 그 자리를 벗어난 뒤부터 막는다.
public sealed class FlippedOnlyBarrier : MonoBehaviour
{
    [SerializeField, Tooltip("비워 두면 씬에서 자동으로 찾는다")]
    PlayerController player;
    [SerializeField, Tooltip("거꾸로일 때만 보일 그림 (선택)")]
    Renderer visual;

    Collider2D[] barriers;
    Collider2D[] playerColliders;
    bool blocking;

    void Awake()
    {
        barriers = GetComponentsInChildren<Collider2D>();
        foreach (var c in barriers)
            c.isTrigger = false;

        if (player == null)
            player = FindFirstObjectByType<PlayerController>();
        if (player != null)
            playerColliders = player.GetComponentsInChildren<Collider2D>(true);

        if (barriers.Length == 0)
            Debug.LogWarning("[FlippedOnlyBarrier] 막을 콜라이더가 없습니다. 이 오브젝트에 콜라이더를 붙여 주세요.", this);
    }

    void Start()
    {
        IgnoreOthers();
        Apply(false);
    }

    void FixedUpdate()
    {
        bool want = player != null && player.IsGravityFlipped;
        if (want && !blocking && OverlapsPlayer())
            want = false;   // 벽 자리에 서 있으면 비킬 때까지 기다림
        Apply(want);
    }

    // 플레이어가 아닌 물체(Shell 등)는 이 벽과 부딪히지 않게 한다
    void IgnoreOthers()
    {
        var filter = new ContactFilter2D { useTriggers = false };
        var hits = new System.Collections.Generic.List<Collider2D>();
        foreach (var barrier in barriers)
        {
            hits.Clear();
            barrier.Overlap(filter, hits);
            foreach (var other in hits)
                if (other.GetComponentInParent<PlayerController>() == null)
                    Physics2D.IgnoreCollision(barrier, other, true);
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        // 거꾸로일 때 켜진 벽에 플레이어가 아닌 것이 닿으면 앞으로는 통과시킨다
        if (collision.collider.GetComponentInParent<PlayerController>() != null)
            return;
        foreach (var barrier in barriers)
            Physics2D.IgnoreCollision(barrier, collision.collider, true);
    }

    bool OverlapsPlayer()
    {
        if (playerColliders == null)
            return false;
        foreach (var barrier in barriers)
            foreach (var pc in playerColliders)
                if (pc != null && pc.enabled && pc.gameObject.activeInHierarchy && barrier.Distance(pc).isOverlapped)
                    return true;
        return false;
    }

    void Apply(bool block)
    {
        blocking = block;
        if (playerColliders != null)
            foreach (var barrier in barriers)
                foreach (var pc in playerColliders)
                    if (pc != null)
                        Physics2D.IgnoreCollision(barrier, pc, !block);   // 매번 다시 걸어 둔다 (콜라이더가 꺼졌다 켜지면 풀리므로)

        if (visual != null && visual.enabled != block)
            visual.enabled = block;
    }
}
