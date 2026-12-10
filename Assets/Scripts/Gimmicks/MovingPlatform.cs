using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// 정해진 지점들을 따라 움직이는 이동 발판 (일반 오브젝트·타일맵 모두 사용 가능)
//
// [설정 방법] 점은 "위치"가 아니라 "이동량"으로 해석됨
// - Start Point: 발판 위 아무 지점에 둔 기준 마커 (예: 발판 가운데)
// - Points: 그 기준 지점이 도착할 곳에 둔 마커들
// - 발판은 (각 Point - Start Point) 만큼 움직임. 플레이 시작 시 순간이동하지 않음
// - Start Point를 비우면 발판의 "보이는 중심"(실제로 칠해진 타일 범위)이 기준점
// - 마커는 플레이 시작 순간의 위치로 고정됨 → 발판의 자식으로 둬도 같이 끌려가지 않음
//
// - PingPong: 출발점 → A → B → A → 출발점 → ... (왕복)
// - Loop:     출발점 → A → B → C → 출발점 → ... (순환, 사각형 궤도 등)
// - Once:     출발점 → A → B 에서 멈춤
// - 플레이어는 PlayerController가 Velocity를 읽어서 같이 움직임
// - 떨어진 시체(Shell)는 이 스크립트가 같이 옮김
// - 영혼세계에서는 현실세계와 함께 멈춤
[DefaultExecutionOrder(-10)]    // 플레이어보다 먼저 움직여서 이번 프레임 속도를 넘겨줌
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour, IWorldPausable
{
    public enum PathMode { PingPong, Loop, Once }

    [Header("경로 (발판은 Start Point → 각 Point 만큼 이동)")]
    [SerializeField] PathMode mode = PathMode.PingPong;
    [Tooltip("발판 위의 기준 마커. 비우면 발판의 보이는 중심이 기준점")]
    [SerializeField] Transform startPoint;
    [Tooltip("기준 지점이 도착할 위치들 (1개 이상)")]
    [SerializeField] Transform[] points;

    [Header("이동")]
    [SerializeField, Min(0.01f)] float speed = 2f;          // 초당 이동 거리
    [SerializeField, Min(0f)] float waitTime = 0.5f;        // 지점에서 멈추는 시간
    [Tooltip("해제: 왕복은 양 끝, 순환은 출발점에서만 멈춤 / 체크: 모든 지점에서 멈춤")]
    [SerializeField] bool waitAtEveryPoint = false;
    [SerializeField] bool moveOnStart = true;               // 해제하면 레버 등으로 StartMoving() 호출 시 출발
    [SerializeField] bool stabilizeShellRiders;
    [Tooltip("켜면 내려가는 길 바로 아래에 산 플레이어가 있을 때 멈춰서 기다림 (플레이어가 발판과 바닥 사이에 끼어 박히는 것 방지)")]
    [SerializeField] bool waitForPlayerBelow;

    const float PlayerBelowSkin = 0.05f;
    static readonly RaycastHit2D[] belowHits = new RaycastHit2D[8];

    // 이번 물리 프레임의 이동 속도 (멈춰 있으면 0). PlayerController가 읽음
    public Vector2 Velocity { get; private set; }
    // Rigidbody가 출발하는 위치 (= 플레이 시작 시 발판 위치)
    public Vector2 StartPosition => route != null ? route[0] : (Vector2)transform.position;
    public event System.Action PathChanged;
    internal Vector3 FeedbackCenter => feedbackRenderer != null ? feedbackRenderer.bounds.center : transform.position;
    public bool IsLoop => mode == PathMode.Loop;

    Rigidbody2D rb;
    Vector2[] route;            // Rigidbody가 갈 위치. [0] = 출발점
    Vector2[] markers;          // 마커 위치 (경로 표시용). [0] = 기준점
    int targetIndex;
    int direction = 1;          // PingPong 전용. 1: 정방향, -1: 역방향
    float waitTimer;
    bool moving;
    bool stage02Feedback;
    bool rockDrive;
    bool chargePrimed;
    Vector2 feedbackDirection;
    [SerializeField, Tooltip("이 발판의 이동 효과음만 끕니다. 이동과 시각 효과는 유지됩니다.")]
    bool muteMotionSound;
    internal bool MuteMotionSound => muteMotionSound;
    [SerializeField] bool useRockDriveSound;
    internal bool UseRockDriveSound => useRockDriveSound;
    [SerializeField] AudioClip activationSound;
    [SerializeField, Range(0f, 1f)] float activationSoundVolume = 0.8f;
    AudioSource activationSoundSource;
    [SerializeField] bool suppressMotionVisualEffects;
    internal bool SuppressMotionVisualEffects => suppressMotionVisualEffects;
    internal bool FeedbackMoving => moving;
    internal Vector2 FeedbackDirection => feedbackDirection;
    Renderer feedbackRenderer;
    bool wasInMotion;
    bool paused;

    // 발판 위에 올라탄 시체
    readonly HashSet<Rigidbody2D> riders = new();
    readonly Dictionary<Rigidbody2D, float> shellCarrierSpeeds = new();

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        stage02Feedback = SHELLStage02Feedback.AppliesTo(this);
        rockDrive = stage02Feedback && TryGetComponent<RockPlatform>(out _);
        if (stage02Feedback)
            feedbackRenderer = GetComponentInChildren<Renderer>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        markers = CollectMarkers().ToArray();
        if (markers.Length < 2)
        {
            Debug.LogWarning($"[MovingPlatform] {name}: Points가 1개 이상 필요합니다.", this);
            enabled = false;
            return;
        }

        Vector2 origin = transform.position;
        route = new Vector2[markers.Length];
        for (int i = 0; i < markers.Length; i++)
            route[i] = origin + (markers[i] - markers[0]);

        targetIndex = 1;
        moving = moveOnStart;
    }

    // [0] = 기준점, 이후 = Points (월드 좌표)
    List<Vector2> CollectMarkers()
    {
        var list = new List<Vector2> { GetAnchor() };
        if (points != null)
            foreach (var p in points)
                if (p != null) list.Add(p.position);
        return list;
    }

    Vector2 GetAnchor()
    {
        // 발판 자신의 transform은 타일맵 피벗이라 보이는 위치와 다르므로 기준점으로 쓰지 않음
        if (startPoint != null && startPoint != transform)
            return startPoint.position;
        return GetVisualCenter();
    }

    // 보이는 범위의 중심 (실제 타일 → 렌더러 → 콜라이더 → transform 순)
    Vector2 GetVisualCenter()
    {
        if (TryGetComponent(out Tilemap tilemap) && TryGetTileBounds(tilemap, out Bounds tileBounds))
            return tileBounds.center;

        var r = GetComponentInChildren<Renderer>();
        if (r != null) return r.bounds.center;

        var c = GetComponentInChildren<Collider2D>();
        if (c != null) return c.bounds.center;

        return transform.position;
    }

    // 타일맵의 bounds는 타일을 지워도 줄어들지 않으므로, 실제로 칠해진 칸만으로 범위를 계산
    static bool TryGetTileBounds(Tilemap tilemap, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (var cell in tilemap.cellBounds.allPositionsWithin)
        {
            if (!tilemap.HasTile(cell)) continue;

            Vector3 min = tilemap.CellToWorld(cell);
            Vector3 max = tilemap.CellToWorld(cell + new Vector3Int(1, 1, 0));
            if (!found)
            {
                bounds = new Bounds(min, Vector3.zero);
                found = true;
            }
            bounds.Encapsulate(min);
            bounds.Encapsulate(max);
        }
        return found;
    }

    // 레버 등에서 연결
    public void StartMoving()
    {
        bool starting = !moving;
        moving = true;
        if (starting && activationSound != null)
            SHELLSFX8.PlayAttached(this, activationSound, activationSoundVolume, ref activationSoundSource);
    }
    public void StopMoving() => moving = false;

    // 경로를 화면에 그릴 때 사용 (마커 위치, 월드 좌표)
    public Vector2[] GetPathPoints()
    {
        if (markers != null) return (Vector2[])markers.Clone();
        return CollectMarkers().ToArray();
    }

    void FixedUpdate()
    {
        Velocity = Vector2.zero;

        if (paused) return;
        if (!moving || waitTimer > 0f)
        {
            UpdateMotionFeedback(false);
            if (moving)
            {
                waitTimer -= Time.fixedDeltaTime;
                if (stage02Feedback && waitTimer > 0f && waitTimer <= 0.13f)
                    PrimeMotionFeedback();
            }
            if (stabilizeShellRiders)
                SyncShellRiders(Vector2.zero);
            return;
        }

        Vector2 current = rb.position;
        Vector2 next = Vector2.MoveTowards(current, route[targetIndex], speed * Time.fixedDeltaTime);
        Vector2 delta = next - current;

        if (waitForPlayerBelow && delta.y < 0f && LivingPlayerBelow(delta))
        {
            UpdateMotionFeedback(false);
            if (stabilizeShellRiders)
                SyncShellRiders(Vector2.zero);
            return;
        }

        Velocity = delta / Time.fixedDeltaTime;
        UpdateMotionFeedback(delta.sqrMagnitude > 0.00000001f);
        rb.MovePosition(next);
        if (stabilizeShellRiders)
            SyncShellRiders(Velocity);
        else
            CarryRiders(delta);

        if (next == route[targetIndex])
            ArriveAtTarget();
    }

    // 이번에 움직일 만큼 발판 콜라이더를 미리 쓸어 보고, 그 길에 산 플레이어가 있으면 true
    bool LivingPlayerBelow(Vector2 delta)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        int count = rb.Cast(delta.normalized, filter, belowHits, delta.magnitude + PlayerBelowSkin);
        for (int i = 0; i < count; i++)
        {
            var player = belowHits[i].collider.GetComponentInParent<PlayerController>();
            if (player != null && !player.IsDead && !player.IsSoul)
                return true;
        }
        return false;
    }

    // 지점 도착: 다음 목표를 정하고, 필요하면 잠시 대기
    void ArriveAtTarget()
    {
        int arrived = targetIndex;
        bool isEnd;

        if (mode == PathMode.Once)
        {
            // 마지막 지점에 도착하면 그 자리에 멈춤 (다시 안 돌아감)
            if (arrived == route.Length - 1)
            {
                moving = false;
                return;
            }
            targetIndex = arrived + 1;
            isEnd = false;
        }
        else if (mode == PathMode.Loop)
        {
            targetIndex = (arrived + 1) % route.Length;
            isEnd = arrived == 0;                                   // 한 바퀴 돌아 출발점
        }
        else
        {
            int next = arrived + direction;
            if (next < 0 || next >= route.Length)
            {
                direction = -direction;
                next = arrived + direction;
            }
            targetIndex = next;
            isEnd = arrived == 0 || arrived == route.Length - 1;    // 양 끝
        }

        if (waitAtEveryPoint || isEnd)
            waitTimer = waitTime;
    }

    void UpdateMotionFeedback(bool inMotion)
    {
        if (!stage02Feedback || inMotion == wasInMotion) return;
        wasInMotion = inMotion;
        if (inMotion)
        {
            feedbackDirection = Velocity.normalized;
            PrimeMotionFeedback();
            chargePrimed = false;
        }
        SHELLStage02Feedback.PlatformMotion(this, inMotion, rockDrive);
    }

    void PrimeMotionFeedback()
    {
        if (chargePrimed) return;
        chargePrimed = true;
        SHELLStage02Feedback.PlatformCharge(this, rockDrive);
    }

    // 올라탄 시체를 발판이 움직인 만큼 같이 옮김 (플레이어는 PlayerController가 처리)
    void CarryRiders(Vector2 delta)
    {
        if (delta == Vector2.zero) return;

        riders.RemoveWhere(r => r == null || !r.simulated);

        foreach (var rider in riders)
        {
            if (rider.bodyType != RigidbodyType2D.Dynamic) continue;
            rider.position += delta;
        }
    }

    // 위에서 밟고 있는 시체만 탑승으로 인정
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (stabilizeShellRiders)
            OnCollisionStay2D(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        Rigidbody2D other = collision.rigidbody;
        if (other == null || other.GetComponent<Shell>() == null) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
                riders.Add(other);
                return;
            }
        }

        RemoveRider(other);
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.rigidbody != null)
            RemoveRider(collision.rigidbody);
    }

    void RemoveRider(Rigidbody2D rider)
    {
        riders.Remove(rider);
        shellCarrierSpeeds.Remove(rider);
    }

    void SyncShellRiders(Vector2 carrierVelocity)
    {
        riders.RemoveWhere(rider =>
        {
            if (rider != null && rider.simulated) return false;

            shellCarrierSpeeds.Remove(rider);
            return true;
        });

        foreach (var rider in riders)
        {
            if (rider.bodyType != RigidbodyType2D.Dynamic)
            {
                shellCarrierSpeeds.Remove(rider);
                continue;
            }

            Vector2 velocity = rider.linearVelocity;
            shellCarrierSpeeds.TryGetValue(rider, out float previousCarrierSpeed);
            float relativeSpeed = velocity.x - previousCarrierSpeed;

            // Keep deliberate pushes and remove small slip relative to the platform.
            if (Mathf.Abs(relativeSpeed) < 0.25f)
                relativeSpeed = 0f;

            // The contact solver sees the same motion on both bodies, even at a stop.
            rider.linearVelocity = new Vector2(carrierVelocity.x + relativeSpeed, carrierVelocity.y);
            shellCarrierSpeeds[rider] = carrierVelocity.x;
        }
    }

    public void MoveWhileRattling(Vector2 position)
    {
        if (stabilizeShellRiders)
            SyncShellRiders((position - rb.position) / Time.fixedDeltaTime);
        rb.MovePosition(position);
    }

    public void SetWorldPaused(bool value)
    {
        paused = value;
    }

    // 씬 뷰에서 경로 표시: 기준점(노란 십자)이 각 마커(하늘색 원)로 이동
    void OnDrawGizmos()
    {
        if (Application.isPlaying && !enabled) return;

        Vector2[] path = GetPathPoints();
        if (path.Length < 1) return;

        Gizmos.color = Color.yellow;
        const float cross = 0.3f;
        Gizmos.DrawLine(path[0] + Vector2.left * cross, path[0] + Vector2.right * cross);
        Gizmos.DrawLine(path[0] + Vector2.down * cross, path[0] + Vector2.up * cross);

        if (path.Length < 2) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < path.Length - 1; i++)
            Gizmos.DrawLine(path[i], path[i + 1]);
        if (mode == PathMode.Loop)
            Gizmos.DrawLine(path[^1], path[0]);

        for (int i = 1; i < path.Length; i++)
            Gizmos.DrawWireSphere(path[i], 0.15f);
    }

    void OnValidate()
    {
        if (startPoint != null && startPoint == transform)
            Debug.LogWarning($"[MovingPlatform] {name}: Start Point에 발판 자신을 넣으면 무시되고 보이는 중심이 기준점이 됩니다.", this);
    }
}
