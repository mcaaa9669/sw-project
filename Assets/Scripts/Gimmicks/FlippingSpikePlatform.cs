using UnityEngine;

// 레버 신호를 받으면 180도 뒤집히는 가시 발판 (현실세계 오브젝트)
// - 영혼세계의 Lever(soulOnly) → onActivated / onDeactivated 에 이 스크립트의 함수를 연결
// - 기본: 영혼세계에서는 현실세계가 멈춰 있으므로, 레버를 당겨도 "예약"만 되고
//         현실세계로 돌아오는 순간 회전 시작 (RotatingSpikeBlock과 같은 방식)
// - rotateInSpiritWorld를 켜면 영혼세계에 있는 동안에도 바로 돌아감
// 주의: 회전 중심 = 이 오브젝트의 pivot. 스프라이트 pivot이 중앙이 아니면
//       빈 부모 오브젝트를 발판 중앙에 두고 거기에 이 스크립트를 붙일 것
[RequireComponent(typeof(Rigidbody2D))]
public class FlippingSpikePlatform : MonoBehaviour, IWorldPausable
{
    [SerializeField, Min(1f)] float degreesPerSecond = 360f;
    [SerializeField] bool clockwise = true;
    [SerializeField, Tooltip("켜면 영혼세계에 있는 동안에도 바로 회전")]
    bool rotateInSpiritWorld = false;

    Rigidbody2D body;
    float originalAngle;
    float currentAngle;
    float targetAngle;
    bool paused;

    public bool IsFlipped { get; private set; }
    public bool IsRotating => !Mathf.Approximately(currentAngle, targetAngle);

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;   // 플레이어가 올라서도 밀리지 않게
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        originalAngle = body.rotation;
        currentAngle = originalAngle;
        targetAngle = originalAngle;
    }

    // 레버 onActivated / onDeactivated 둘 다에 연결하면 당길 때마다 뒤집힘
    public void Flip()
    {
        SetFlipped(!IsFlipped);
    }

    // onActivated 에 연결
    public void FlipOver() => SetFlipped(true);

    // onDeactivated 에 연결 (레버를 다시 내리면 원래대로)
    public void FlipBack() => SetFlipped(false);

    public void SetFlipped(bool flipped)
    {
        if (IsFlipped == flipped) return;
        IsFlipped = flipped;

        // 항상 같은 방향으로 반 바퀴씩 돌도록 누적
        targetAngle += clockwise ? -180f : 180f;
    }

    void FixedUpdate()
    {
        if (paused || !IsRotating) return;

        currentAngle = Mathf.MoveTowards(
            currentAngle, targetAngle, degreesPerSecond * Time.fixedDeltaTime);
        body.MoveRotation(currentAngle);
    }

    public void SetWorldPaused(bool value)
    {
        paused = value && !rotateInSpiritWorld;
    }
}