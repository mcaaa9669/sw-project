using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ToastChannel
{
    Guide,  // 조작키 안내
    Hint,   // 힌트
    Talk,   // NPC 한마디 (머리 위 말풍선)
}

public class ToastMessage : MonoBehaviour
{   // 토스트 UI 표시만 담당 (언제 띄우고 지울지는 ToastTrigger가 판단). 채널마다 하나씩 씬에 배치
    static readonly Dictionary<ToastChannel, ToastMessage> channels = new Dictionary<ToastChannel, ToastMessage>();

    // 해당 채널의 토스트를 찾음. 씬에 없으면 null (호출 쪽에서 무시하면 됨)
    public static ToastMessage Get(ToastChannel channel) =>
        channels.TryGetValue(channel, out ToastMessage toast) ? toast : null;

    [SerializeField] ToastChannel channel = ToastChannel.Guide;

    [Header("References")]
    [SerializeField] CanvasGroup canvasGroup;   // 페이드 대상
    [SerializeField] RectTransform panel;       // 오브젝트 위 모드에서 움직일 패널 (비우면 canvasGroup의 RectTransform)
    [SerializeField] Image iconImage;           // 아이콘 (없으면 글자만 표시)
    [SerializeField] TMP_Text messageText;

    [Header("Timing")]
    [SerializeField] float fadeDuration = 0.25f;

    [Header("World Follow")]
    [SerializeField] Camera worldCamera;        // 오브젝트 위치를 화면 좌표로 바꿀 카메라 (비우면 Camera.main)

    object owner;               // 지금 떠 있는 토스트를 띄운 주인
    Coroutine fading;
    Canvas canvas;
    Vector2 screenAnchoredPos;  // 화면 고정 모드일 때의 원래 위치
    Transform followTarget;     // 오브젝트 위 모드일 때 따라갈 대상 (null이면 화면 고정)
    Vector3 worldOffset;
    Sprite[] iconFrames;        // 아이콘 애니메이션 프레임 (1장이면 정지 이미지)
    float framesPerSecond;
    float frameTime;            // 프레임 애니메이션 경과 시간

    void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            Debug.LogError("[ToastMessage] CanvasGroup이 연결되지 않았습니다.", this);
            enabled = false;
            return;
        }
        if (panel == null) panel = canvasGroup.transform as RectTransform;

        canvas = GetComponentInParent<Canvas>();
        if (canvas != null) canvas = canvas.rootCanvas;
        screenAnchoredPos = panel.anchoredPosition;

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        if (Get(channel) != null && Get(channel) != this)
            Debug.LogWarning($"[ToastMessage] {channel} 채널 토스트가 씬에 두 개 이상 있습니다. 나중 것이 사용됩니다.", this);
        channels[channel] = this;
    }

    void OnDestroy()
    {
        if (Get(channel) == this) channels.Remove(channel);
    }

    // 화면 고정 위치에 정지 아이콘으로 표시
    public void Show(object requester, Sprite icon, string message)
    {
        Show(requester, icon != null ? new[] { icon } : null, 0f, message, null, Vector3.zero);
    }

    // frames를 fps 속도로 반복 재생. target이 있으면 그 오브젝트 위(target 위치 + offset)를 따라다니며 표시
    public void Show(object requester, Sprite[] frames, float fps, string message, Transform target, Vector3 offset)
    {
        if (!enabled) return;

        owner = requester;
        followTarget = target;
        worldOffset = offset;

        iconFrames = frames;
        framesPerSecond = fps;
        frameTime = 0f;
        if (iconImage != null)
        {
            bool hasIcon = frames != null && frames.Length > 0 && frames[0] != null;
            iconImage.gameObject.SetActive(hasIcon);
            if (hasIcon) iconImage.sprite = frames[0];
        }
        if (messageText != null) messageText.text = message;

        if (followTarget != null && !(panel.parent is RectTransform))
            Debug.LogWarning("[ToastMessage] 오브젝트 위 모드를 쓰려면 Panel이 Canvas의 자식이어야 합니다.", this);

        if (followTarget == null) panel.anchoredPosition = screenAnchoredPos;
        else FollowTarget();    // 첫 프레임부터 제자리에 나오도록 바로 위치 갱신

        FadeTo(1f);
    }

    public void Hide(object requester)
    {
        if (owner != requester) return;     // 다른 트리거가 덮어쓴 토스트는 건드리지 않음
        owner = null;
        FadeTo(0f);
    }

    // 이 요청자가 띄운 토스트가 지금 떠 있는지 (다른 트리거에 덮어써졌으면 false)
    public bool IsShowing(object requester) => requester != null && owner == requester;

    void LateUpdate()
    {
        // 카메라가 움직인 뒤 위치를 맞추기 위해 LateUpdate에서 갱신
        if (followTarget != null && canvasGroup.alpha > 0f) FollowTarget();
        AnimateIcon();
    }

    void AnimateIcon()
    {
        if (iconImage == null || iconFrames == null || iconFrames.Length < 2 || framesPerSecond <= 0f) return;
        if (canvasGroup.alpha <= 0f) return;

        // 페이드와 같이 unscaled 시간 사용 (일시정지 중에도 움직임)
        frameTime += Time.unscaledDeltaTime;
        int index = (int)(frameTime * framesPerSecond) % iconFrames.Length;
        if (iconFrames[index] != null) iconImage.sprite = iconFrames[index];
    }

    void FollowTarget()
    {
        Camera cam = worldCamera != null ? worldCamera : Camera.main;
        RectTransform parent = panel.parent as RectTransform;
        if (cam == null || parent == null || canvas == null) return;

        Vector3 screenPoint = cam.WorldToScreenPoint(followTarget.position + worldOffset);
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, uiCamera, out Vector2 local))
            panel.localPosition = local;
    }

    void FadeTo(float target)
    {
        if (fading != null) StopCoroutine(fading);
        fading = null;
        if (!isActiveAndEnabled)
        {   // 비활성 오브젝트에서는 코루틴을 못 돌리므로 바로 적용 (씬 종료 중 등)
            canvasGroup.alpha = target;
            return;
        }
        fading = StartCoroutine(UIFade.Fade(canvasGroup, canvasGroup.alpha, target, fadeDuration));
    }
}
