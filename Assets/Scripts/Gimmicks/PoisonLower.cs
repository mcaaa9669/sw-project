using UnityEngine;
using Cainos.InteractivePixelWater;

// 버튼을 누르면 독 수위를 지정한 높이까지 천천히 내림
// - 독(Poison) 오브젝트에 붙임 (자식의 PF Pixel Water를 자동으로 찾음)
// - 버튼의 ButtonTrigger → PressureButton.onPressed → Lower() 연결
// - Target Level 오브젝트의 높이(y)까지 수면이 내려감 (한 번 내려가면 그대로 유지)
// - 영혼세계에서는 현실세계와 함께 멈춤
public class PoisonLower : MonoBehaviour, IWorldPausable
{
    [Header("수위")]
    [SerializeField] Transform targetLevel;                 // 수면이 내려갈 위치 (빈 오브젝트)
    [SerializeField, Min(0.01f)] float lowerSpeed = 1f;     // 초당 내려가는 높이
    [SerializeField] bool hideWhenEmpty = true;             // 바닥까지 다 빠지면 독 오브젝트 끄기

    [SerializeField] bool lowerInSpiritWorld;
    [SerializeField] AudioClip drainStartSound;

    [Header("버튼을 누르고 있는 동안 독 비우기 (BeginHoldEmpty / EndHoldEmpty)")]
    [Tooltip("켜면 레버 배수(Lower)가 끝난 뒤에만 버튼이 작동")]
    [SerializeField] bool holdEmptyOnlyAfterDrain = true;

    [SerializeField] bool drainCompletely;
    [SerializeField] bool replaceOtherDrainStages;
    [SerializeField] bool suppressVisualEffects;
    internal bool SuppressVisualEffects => suppressVisualEffects;

    public bool IsDrained => done;

    PixelWater water;
    float targetFill;
    bool lowering;
    internal bool FeedbackLowering => lowering;
    internal Vector3 SurfaceCenter => water != null
        ? water.transform.TransformPoint(0f, water.TopPosLocal, 0f) : transform.position;
    bool stage02Feedback;
    float bubbleDelay;
    int bubbleSide = 1;
    AudioSource drainAudio;
    bool done;
    bool paused;
    bool holdUsed;          // 버튼 기능을 한 번이라도 쓰면 켜짐 (안 쓰는 독은 기존 동작 그대로)
    bool holdRequested;     // 버튼이 눌려 있음
    float restFill = 1f;    // 버튼을 떼면 돌아갈 수위 (처음 수위 → 레버 배수 후엔 배수 목표)

    void Awake()
    {
        water = GetComponentInChildren<PixelWater>();
        stage02Feedback = SHELLStage02Feedback.AppliesTo(this);
        if (water == null)
        {
            Debug.LogWarning($"[PoisonLower] {name}: 자식에서 PixelWater를 찾지 못했습니다.");
            enabled = false;
            return;
        }
        restFill = water.fill;
    }

    // 버튼 onPressed에 연결: 누르고 있는 동안 독을 완전히 비움
    public void BeginHoldEmpty()
    {
        holdUsed = true;
        holdRequested = true;
    }

    // 버튼 onReleased에 연결: 떼면 원래 수위(레버 배수 후라면 배수 목표)로 다시 참
    public void EndHoldEmpty()
    {
        holdUsed = true;
        holdRequested = false;
    }

    // 버튼 비우기: 레버 배수 중이 아닐 때 목표 수위로 천천히 맞춤
    void UpdateHoldEmpty()
    {
        if (!holdUsed || water == null || (paused && !lowerInSpiritWorld)) return;

        bool empty = holdRequested && (done || !holdEmptyOnlyAfterDrain);
        float goal = empty ? 0f : restFill;
        if (Mathf.Approximately(water.fill, goal)) return;

        float height = water.size.y * water.transform.lossyScale.y;
        water.fill = Mathf.MoveTowards(water.fill, goal, lowerSpeed / height * Time.deltaTime);
        water.Refresh();
    }

    // 버튼에서 호출
    // Restore completed drainage before a saved-section respawn, without transition sounds.
    public void RestoreDrainedState()
    {
        if (water == null) water = GetComponentInChildren<PixelWater>(true);
        if (water == null || (targetLevel == null && !drainCompletely)) return;
        float height = water.size.y * water.transform.lossyScale.y;
        if (height <= 0f) return;

        targetFill = drainCompletely ? 0f : Mathf.Clamp01((targetLevel.position.y - water.BottomPos) / height);
        water.fill = targetFill;
        water.Refresh();
        lowering = false;
        done = true;
        restFill = targetFill;
        holdUsed = false;
        holdRequested = false;
        if (drainAudio != null) drainAudio.Stop();
        if (hideWhenEmpty && targetFill <= 0f) gameObject.SetActive(false);
    }

    public void Lower()
    {
        if (done || lowering || water == null) return;

        if (targetLevel == null && !drainCompletely)
        {
            Debug.LogWarning($"[PoisonLower] {name}: Target Level이 비어 있습니다.");
            return;
        }

        // 독 바닥 ~ 목표 높이를 0~1 비율(fill)로 변환
        float height = water.size.y * water.transform.lossyScale.y;
        targetFill = drainCompletely ? 0f : Mathf.Clamp01((targetLevel.position.y - water.BottomPos) / height);
        if (replaceOtherDrainStages) SuspendOtherDrainStages();
        if (drainStartSound != null && targetFill < water.fill)
            SHELLSoundAuto.PlayEffect(drainStartSound);
        lowering = true;
        bubbleDelay = 0f;
    }

    // Final drainage takes ownership of the shared pool, including any held refill.
    void SuspendOtherDrainStages()
    {
        foreach (PoisonLower other in GetComponents<PoisonLower>())
        {
            if (other == this || other.water != water) continue;
            other.lowering = false;
            other.holdUsed = false;
            other.holdRequested = false;
            other.targetFill = targetFill;
            other.restFill = targetFill;
            other.done = true;
            if (other.drainAudio != null) other.drainAudio.Stop();
        }
    }

    void Update()
    {
        if (!lowering || (paused && !lowerInSpiritWorld))
        {
            if (drainAudio != null && drainAudio.isPlaying) drainAudio.Stop();
            if (!lowering) UpdateHoldEmpty();
            return;
        }

        float height = water.size.y * water.transform.lossyScale.y;
        float previousFill = water.fill;
        water.fill = Mathf.MoveTowards(water.fill, targetFill, lowerSpeed / height * Time.deltaTime);
        water.Refresh();    // 메시·콜라이더·부력을 새 수위에 맞춤

        bool finished = Mathf.Approximately(water.fill, targetFill);
        if (stage02Feedback && !finished)
            UpdateDrainFeedback(water.fill < previousFill);

        if (finished)
        {
            lowering = false;
            done = true;
            restFill = targetFill;
            if (stage02Feedback && water.fill < previousFill)
                SHELLStage02Feedback.DrainFinished(this, SurfaceCenter, drainAudio, drainStartSound == null);
            if (drainAudio != null) drainAudio.Stop();

            if (hideWhenEmpty && targetFill <= 0f && !holdUsed)
                gameObject.SetActive(false);
        }
    }

    void UpdateDrainFeedback(bool flowing)
    {
        Transform surface = water.transform;
        Vector3 center = SurfaceCenter;
        if (drainStartSound == null)
            SHELLStage02Feedback.UpdateDrainLoop(this, ref drainAudio, center, flowing);
        if (!flowing || suppressVisualEffects) return;

        bubbleDelay -= Time.deltaTime;
        if (bubbleDelay > 0f) return;

        float offset = Mathf.Min(water.size.x * Mathf.Abs(surface.lossyScale.x) * 0.22f, 0.9f);
        SHELLStage02Feedback.DrainBubbles(this, center + Vector3.right * (bubbleSide * offset));
        bubbleSide = -bubbleSide;
        bubbleDelay = 0.36f;
    }

    void OnDisable()
    {
        if (drainAudio != null) drainAudio.Stop();
    }

    public void SetWorldPaused(bool value)
    {
        paused = value;
    }

    // 씬 뷰에서 목표 수위 표시
    void OnDrawGizmosSelected()
    {
        if (targetLevel == null) return;

        var w = water != null ? water : GetComponentInChildren<PixelWater>();
        float halfWidth = w != null ? w.size.x * w.transform.lossyScale.x * 0.5f : 3f;
        float centerX = w != null ? w.transform.position.x : transform.position.x;
        float y = targetLevel.position.y;

        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(new Vector3(centerX - halfWidth, y), new Vector3(centerX + halfWidth, y));
    }
}