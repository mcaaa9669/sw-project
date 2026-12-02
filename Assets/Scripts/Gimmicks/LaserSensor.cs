using UnityEngine;

// 레이저에 붙이는 센서: 시체(Shell)가 레이저를 통과하면 LaserSignal을 뒤집음
// - 레이저 루트의 트리거 콜라이더(BoxCollider2D)로 감지
// - 레이저가 꺼져 있으면(SignalToggle이 콜라이더를 끔) 감지하지 않음
// - 톱니와 함께 도는 시체는 Kinematic이라 정적 트리거와도 OnTriggerEnter2D가 호출됨
[RequireComponent(typeof(Collider2D))]
public class LaserSensor : MonoBehaviour
{
    [SerializeField] LaserSignal signal;
    [SerializeField] LaserSignal.State laserId = LaserSignal.State.Laser0;   // 1번 레이저는 Laser1로

    float lastToggleTime = float.NegativeInfinity;
    Collider2D beam;
    internal LaserSignal FeedbackSignal => signal;
    internal Vector3 LensPosition => TryGetComponent(out SignalToggle toggle) && toggle.Indicator != null
        ? toggle.Indicator.bounds.center : transform.position;

    internal bool TryGetBeamEnds(out Vector3 first, out Vector3 last)
    {
        first = last = transform.position;
        if (beam is not BoxCollider2D box)
            return false;

        Vector3 halfWidth = transform.TransformVector(Vector3.right * (box.size.x * 0.5f));
        Vector3 halfHeight = transform.TransformVector(Vector3.up * (box.size.y * 0.5f));
        Vector3 extent = halfWidth.sqrMagnitude >= halfHeight.sqrMagnitude ? halfWidth : halfHeight;
        Vector3 center = transform.TransformPoint(box.offset);
        first = center - extent;
        last = center + extent;
        return true;
    }

    void Awake()
    {
        beam = GetComponent<Collider2D>();
        if (signal == null)
            signal = FindFirstObjectByType<LaserSignal>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (signal == null || !signal.IsRunning) return;
        if (other.GetComponentInParent<Shell>() == null) return;

        lastToggleTime = Time.time;
        LaserSignal.State previous = signal.CurrentState;
        signal.Select(laserId);
        if (signal.CurrentState == previous || signal.CurrentState != laserId)
            return;

        Vector2 contact = beam.ClosestPoint(other.bounds.center);
        SHELLJungyoonVFXRuntime.PlayLaserSelection(gameObject.scene,
            new Vector3(contact.x, contact.y, transform.position.z), laserId);
        SHELLStage02Signals.PlayBeam(this, contact, laserId);
    }
}
