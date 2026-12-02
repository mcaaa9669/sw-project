using UnityEngine;

// 버튼이 눌려 있는 동안 땅 아래로 내려가는 벽 (1-2 풀숲)
// PressureButton의 On Pressed → Sink(), On Released → Rise() 연결
public class SinkingWall : MonoBehaviour, IWorldPausable
{
    [SerializeField] float sinkDepth = 4f;   // 내려가는 거리 (벽 높이보다 조금 크게)
    [SerializeField] float speed = 6f;       // 초당 이동 거리

    [SerializeField] bool moveInSpiritWorld;

    Vector3 upPosition;
    internal Vector3 ClosedPosition => upPosition;     // 원래 위치
    Vector3 target;
    internal Vector3 FeedbackTarget => target;
    internal bool SuppressFeedback => gameObject.scene.name is "Stage01" or "Stage02";
    bool paused;
    bool openingSoundPending;
    bool activationVfxPlayed;
    bool stage02Feedback;
    bool wasMoving;
    Vector3 lastMotionTarget;

    void Awake()
    {
        upPosition = transform.position;
        stage02Feedback = SHELLStage02Feedback.AppliesTo(this);
        target = upPosition;
    }

    // 버튼 눌림 → 땅 아래로
    public void Sink()
    {
        SetOpeningTarget(upPosition + Vector3.down * sinkDepth);
    }

    public void RetractUp()
    {
        SetOpeningTarget(upPosition + Vector3.up * sinkDepth);
    }

    // 버튼 떼짐 → 원래 위치로
    public void Rise()
    {
        target = upPosition;
        openingSoundPending = false;
        activationVfxPlayed = false;
    }

    void SetOpeningTarget(Vector3 position)
    {
        if (target == position) return;
        target = position;
        openingSoundPending = true;
    }

    // 영혼세계 동안 멈춤 (WorldStateManager가 자동 호출)
    public void SetWorldPaused(bool p) => paused = p && !moveInSpiritWorld;

    void Update()
    {
        if (paused) return;
        Vector3 current = transform.position;
        Vector3 next = Vector3.MoveTowards(current, target, speed * Time.deltaTime);
        transform.position = next;
        // Keep wall motion and collision behavior; omit cosmetic feedback in the two stages.
        if (SuppressFeedback) return;
        if (stage02Feedback)
        {
            bool moving = !next.Equals(current);
            if (moving && (!wasMoving || lastMotionTarget != target))
                SHELLStage02Feedback.WallMotion(this, target == upPosition, next.y > current.y);
            wasMoving = moving;
            lastMotionTarget = target;
            return;
        }
        if (openingSoundPending && !next.Equals(current))
        {
            openingSoundPending = false;
            if (!SHELLSoundAuto.MuteTestStage01DeviceSounds(this))
                SHELLSoundAuto.PlayWallVanish();
            if (!activationVfxPlayed)
            {
                activationVfxPlayed = true;
                SHELLJungyoonVFXRuntime.PlayDeviceActivation(this);
            }
        }
    }
}