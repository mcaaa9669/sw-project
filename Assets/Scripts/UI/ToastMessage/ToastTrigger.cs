using UnityEngine;
using UnityEngine.InputSystem;

[System.Flags]
public enum ToastDismiss
{
    None     = 0,       // 자동으로 안 사라짐 (Hide()를 직접 호출해야 함)
    Timer    = 1 << 0,  // 일정 시간 후
    ExitArea = 1 << 1,  // 플레이어가 영역을 벗어나면
    KeyPress = 1 << 2,  // 지정한 키를 누르면 (예: 이동 안내 → A/D)
}

public enum ToastAnchor
{
    Screen,     // 화면 고정 (ToastMessage 프리팹에 배치된 위치)
    World,      // 오브젝트 위를 따라다님
}

public class ToastTrigger : MonoBehaviour
{   // 토스트를 언제 띄우고 언제 지울지 인스펙터 설정대로 판단 (영역 판정은 Is Trigger인 Collider2D 필요)
    [Header("내용")]
    [SerializeField] ToastChannel channel = ToastChannel.Guide;
    [SerializeField, TextArea(1, 3)] string message;
    [SerializeField] ToastIcon[] icons;                         // 아이콘마다 Frames: 1장이면 정지, 여러 장이면 반복. 여러 개면 나란히 표시
    [SerializeField, Min(0)] float framesPerSecond = 3f;
    [SerializeField, Tooltip("끄면 반투명 배경 박스 없이 아이콘/글자만 표시 (벽 낙서 같은 그림 힌트용)")]
    bool showBackground = true;
    [SerializeField, Min(0), Tooltip("이 토스트만 아이콘 높이 변경 (UI 픽셀, 1920x1080 기준). 0이면 패널 기본값 (Guide 64, Hint/Talk 48). 너비는 그림 비율대로")]
    float iconHeight = 0f;

    [Header("위치")]
    [SerializeField] ToastAnchor anchor = ToastAnchor.Screen;
    [SerializeField] Transform followTarget;                    // World: 따라갈 대상 (비우면 이 오브젝트)
    [SerializeField] Vector3 worldOffset = new Vector3(0f, 1f, 0f);
    [SerializeField] Vector2 screenOffset;                      // Screen: 패널 기본 위치에서 이동 (UI 픽셀, 음수 y = 아래로)

    [Header("표시 조건")]
    [SerializeField] bool showOnEnter = true;                   // 끄면 Show()를 이벤트로만 호출
    [SerializeField] bool showOnce = true;
    [SerializeField, Min(0)] float showDelay = 0f;
    [SerializeField, Tooltip("켜면 플레이어가 영혼 상태로 영역 안에 있을 때만 뜸. 영역 안에서 영혼이 돼도 뜨고, 영혼 상태가 끝나면 사라짐")]
    bool soulOnly;

    [Header("사라지는 조건 (복수 선택)")]
    [SerializeField] ToastDismiss dismissWhen = ToastDismiss.ExitArea;
    [SerializeField, Min(0)] float duration = 3f;               // Timer
    [SerializeField] Key[] dismissKeys;                         // KeyPress
    [SerializeField, Min(0)] float minVisibleTime = 0.5f;       // 뜨자마자 꺼지는 것 방지
    [SerializeField, Tooltip("이 레버를 처음 켜면 Dismiss On Lever Delay 초 뒤 사라지고 다시 안 뜸 (레버 이벤트에 따로 연결할 필요 없음)")]
    Lever dismissOnLever;
    [SerializeField, Min(0)] float dismissOnLeverDelay = 3f;

    bool shown;             // 한 번이라도 띄웠는지 (showOnce용)
    bool visible;
    float elapsed;          // 표시된 뒤 흐른 시간 (일시정지/대사 중 timeScale 0이면 멈춤)
    float showTimer = -1f;  // 딜레이 카운트 (-1이면 대기 중 아님)
    float hideTimer = -1f;  // DismissAfter 카운트 (-1이면 대기 중 아님)
    bool retired;           // DismissAfter가 불린 뒤로는 다시 띄우지 않음
    int playerColliders;    // 영역 안에 들어와 있는 플레이어 콜라이더 수 (콜라이더가 여러 개여도 안전)
    bool hasArea;           // 영역 판정용 Collider2D가 있는지
    PlayerController player;    // 영역에 들어온 플레이어 (soulOnly 판정용)
    bool wasSoulInArea;         // 지난 프레임에 "영혼 상태로 영역 안"이었는지

    bool SoulOk => !soulOnly || (player != null && player.IsSoul);

    void Awake()
    {
        hasArea = TryGetComponent(out Collider2D _);
    }

    void OnEnable()
    {
        if (dismissOnLever != null) dismissOnLever.onActivated.AddListener(OnLeverActivated);
    }

    void OnLeverActivated() => DismissAfter(dismissOnLeverDelay);

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController p = other.GetComponentInParent<PlayerController>();
        if (p == null) return;
        player = p;
        if (playerColliders++ > 0) return;     // 이미 안에 있음

        if (!showOnEnter || visible || (showOnce && shown) || !SoulOk) return;
        showTimer = showDelay;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() == null) return;
        playerColliders = Mathf.Max(0, playerColliders - 1);
        if (playerColliders > 0) return;       // 아직 다른 콜라이더가 안에 있음

        showTimer = -1f;                       // 딜레이 중에 나가면 취소
        if (visible && Has(ToastDismiss.ExitArea)) Hide();
    }

    void Update()
    {
        if (soulOnly) UpdateSoulOnly();
        if (showTimer >= 0f)
        {
            showTimer -= Time.deltaTime;
            if (showTimer <= 0f)
            {
                showTimer = -1f;
                Show();
            }
        }
        if (hideTimer >= 0f)
        {
            hideTimer -= Time.deltaTime;
            if (hideTimer <= 0f)
            {
                hideTimer = -1f;
                if (visible) Hide();
            }
        }
        if (!visible) return;

        ToastMessage toast = ToastMessage.Get(channel);
        if (toast == null || !toast.IsShowing(this))
        {
            visible = false;                   // 다른 트리거가 같은 채널을 덮어씀
            return;
        }

        elapsed += Time.deltaTime;
        if (elapsed < minVisibleTime) return;

        if (Has(ToastDismiss.Timer) && elapsed >= duration) Hide();
        else if (Has(ToastDismiss.KeyPress) && AnyKeyHeld()) Hide();
        else if (Has(ToastDismiss.ExitArea) && hasArea && playerColliders == 0) Hide();   // 이벤트로 띄웠는데 플레이어가 이미 영역 밖인 경우
    }

    // 영역 안에서 영혼이 되면 띄우고, 영혼 상태가 끝나면(부활/재시작) 지움
    void UpdateSoulOnly()
    {
        bool soul = player != null && player.IsSoul;
        bool soulInArea = soul && playerColliders > 0;

        if (soulInArea && !wasSoulInArea && showOnEnter && !visible && !(showOnce && shown) && showTimer < 0f)
            showTimer = showDelay;
        if (!soul)
        {
            showTimer = -1f;
            if (visible) Hide();
        }
        wasSoulInArea = soulInArea;
    }

    void OnDisable()
    {
        if (dismissOnLever != null) dismissOnLever.onActivated.RemoveListener(OnLeverActivated);
        showTimer = -1f;
        playerColliders = 0;
        if (visible) Hide();
    }

    // public + 인자 없음 → UnityEvent(대사 onFinished, 레버 등)에서 바로 연결 가능
    public void Show()
    {
        if (retired) return;
        if (soulOnly && !(SoulOk && playerColliders > 0)) return;   // 영혼 상태로 영역 안에 있을 때만
        ToastMessage toast = ToastMessage.Get(channel);
        if (toast == null)
        {
            Debug.LogWarning($"[ToastTrigger] 씬에 {channel} 채널 ToastMessage가 없습니다.", this);
            return;
        }

        Transform target = anchor == ToastAnchor.World
            ? (followTarget != null ? followTarget : transform)
            : null;                            // null이면 화면 고정
        toast.Show(this, icons, framesPerSecond, message, target, worldOffset, screenOffset, showBackground, iconHeight);

        shown = true;
        visible = true;
        elapsed = 0f;
    }

    public void Hide()
    {
        ToastMessage toast = ToastMessage.Get(channel);
        if (toast != null) toast.Hide(this);
        visible = false;
    }

    // seconds초 뒤에 지우고, 그 뒤로는 다시 띄우지 않음. 처음 부른 것만 유효 (예: 레버 On Activated → DismissAfter(3))
    public void DismissAfter(float seconds)
    {
        if (retired) return;
        retired = true;
        showTimer = -1f;
        hideTimer = Mathf.Max(0f, seconds);
    }

    bool Has(ToastDismiss flag) => (dismissWhen & flag) != 0;

    bool AnyKeyHeld()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || dismissKeys == null) return false;
        foreach (Key key in dismissKeys)
        {
            if (key != Key.None && kb[key].isPressed) return true;
        }
        return false;
    }

#if UNITY_EDITOR
    // 컴포넌트 ⋮ 메뉴 → 프리셋: 상황별 추천 설정을 한 번에 적용 (문구/아이콘/키는 그대로, 적용 후 자유롭게 수정 가능)
    [ContextMenu("프리셋/조작 가이드 (화면 하단, 키를 누르면 사라짐)")]
    void PresetGuide() => ApplyPreset("조작 가이드", () =>
    {
        channel = ToastChannel.Guide;
        anchor = ToastAnchor.Screen;
        showOnEnter = true;
        showOnce = true;
        showDelay = 0f;
        dismissWhen = ToastDismiss.KeyPress | ToastDismiss.Timer;
        duration = 6f;
    });

    [ContextMenu("프리셋/힌트 (오브젝트 위, 영역을 벗어나면 사라짐)")]
    void PresetHint() => ApplyPreset("힌트", () =>
    {
        channel = ToastChannel.Hint;
        anchor = ToastAnchor.World;
        worldOffset = new Vector3(0f, 1f, 0f);
        showOnEnter = true;
        showOnce = false;
        showDelay = 1.5f;
        dismissWhen = ToastDismiss.ExitArea;
    });

    [ContextMenu("프리셋/NPC 한마디 (머리 위 말풍선, 잠시 후 사라짐)")]
    void PresetTalk() => ApplyPreset("NPC 한마디", () =>
    {
        channel = ToastChannel.Talk;
        anchor = ToastAnchor.World;
        worldOffset = new Vector3(0f, 1.5f, 0f);
        showOnEnter = true;
        showOnce = true;
        showDelay = 0f;
        dismissWhen = ToastDismiss.Timer | ToastDismiss.ExitArea;
        duration = 3f;
    });

    void ApplyPreset(string presetName, System.Action apply)
    {
        UnityEditor.Undo.RecordObject(this, $"Toast 프리셋: {presetName}");   // Ctrl+Z로 되돌리기 가능
        apply();
        UnityEditor.EditorUtility.SetDirty(this);
        OnValidate();
    }
#endif

    void OnValidate()
    {
        if (dismissWhen == ToastDismiss.None && dismissOnLever == null)
            Debug.LogWarning($"[ToastTrigger] {name}: 사라지는 조건이 없습니다. Hide()를 직접 호출하지 않으면 계속 떠 있습니다.", this);
        if (Has(ToastDismiss.KeyPress) && (dismissKeys == null || dismissKeys.Length == 0))
            Debug.LogWarning($"[ToastTrigger] {name}: KeyPress 조건에 키가 지정되지 않았습니다.", this);
        if ((showOnEnter || Has(ToastDismiss.ExitArea)) && !TryGetComponent(out Collider2D _))
            Debug.LogWarning($"[ToastTrigger] {name}: 영역 판정을 쓰려면 Collider2D(Is Trigger)가 필요합니다.", this);
    }
}
