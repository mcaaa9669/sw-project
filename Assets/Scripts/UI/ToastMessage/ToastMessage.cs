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

[System.Serializable]
public class ToastIcon
{   // 아이콘 하나. 여러 개면 패널 안에 왼쪽부터 나란히 표시 (예: A키, D키)
    public Sprite[] frames;     // 1장이면 정지 이미지, 여러 장이면 순서대로 반복
    [Tooltip("아이콘 회전 (도, 반시계 방향). 예: 위를 가리키는 화살표를 -90으로 두면 오른쪽")]
    public float rotation;
    [Tooltip("켜면 1-8 화살표(ArrowGlowPulse)처럼 서서히 깜빡이고 뒤에서 빛이 번짐")]
    public bool glowPulse;
    [Tooltip("Glow Pulse 빛 그림. 비우면 아이콘 그림을 그대로 사용")]
    public Sprite glowSprite;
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
    [SerializeField] Image iconImage;           // 아이콘 (없으면 글자만 표시). 아이콘이 여러 개면 이걸 복제해서 옆에 붙임
    [SerializeField] TMP_Text messageText;

    [Header("Timing")]
    [SerializeField] float fadeDuration = 0.25f;

    [Header("World Follow")]
    [SerializeField] Camera worldCamera;        // 오브젝트 위치를 화면 좌표로 바꿀 카메라 (비우면 Camera.main)

    object owner;               // 지금 떠 있는 토스트를 띄운 주인
    Image background;           // 패널의 배경 박스 (Panel 오브젝트의 Image). 토스트마다 끌 수 있음
    Coroutine fading;
    Canvas canvas;
    Vector2 screenAnchoredPos;  // 화면 고정 모드일 때의 원래 위치
    Transform followTarget;     // 오브젝트 위 모드일 때 따라갈 대상 (null이면 화면 고정)
    Vector3 worldOffset;
    ToastIcon[] icons;          // 지금 표시 중인 아이콘들
    readonly List<Image> iconImages = new List<Image>();   // [0]은 iconImage, 나머지는 필요할 때 복제
    float framesPerSecond;
    float frameTime;            // 프레임 애니메이션 경과 시간
    float defaultIconHeight;    // 프리팹에 설정된 아이콘 높이 (Icon의 Layout Element Preferred Height)
    float iconHeight;           // 이번 토스트의 아이콘 높이 (0이면 기본값)

    // Glow Pulse (ArrowGlowPulse와 같은 값: 1-8 화살표)
    const float PulsePeriod = 1.6f, PulseMinAlpha = 0.25f, PulseMaxAlpha = 1f;
    const float GlowScale = 1.35f, GlowMaxAlpha = 0.332f, GlowPulseScale = 0.1f;
    static readonly Color GlowColor = new Color(0.5882353f, 0.94117653f, 0.9450981f, 1f);
    readonly List<Image> glowImages = new List<Image>();   // iconImages[i] 뒤에 깔리는 빛 (필요할 때 생성)
    Color iconBaseColor = Color.white;
    float pulseTime;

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
        panel.TryGetComponent(out background);
        if (iconImage != null)
        {
            iconImages.Add(iconImage);
            iconBaseColor = iconImage.color;
            if (iconImage.TryGetComponent(out LayoutElement layout)) defaultIconHeight = layout.preferredHeight;
        }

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
        ToastIcon[] single = icon != null ? new[] { new ToastIcon { frames = new[] { icon } } } : null;
        Show(requester, single, 0f, message, null, Vector3.zero);
    }

    // 각 아이콘의 frames를 fps 속도로 반복 재생. target이 있으면 그 오브젝트 위(target 위치 + offset)를 따라다니며 표시
    // screenOffset: 화면 고정일 때 패널 기본 위치에서 얼마나 옮길지 (UI 픽셀, 1920x1080 기준)
    // showBackground: false면 배경 박스 없이 아이콘/글자만 (벽 낙서 같은 그림 힌트용)
    // customIconHeight: 이 토스트만 아이콘 높이를 바꿀 때 (UI 픽셀). 0이면 프리팹 기본값
    public void Show(object requester, ToastIcon[] newIcons, float fps, string message, Transform target, Vector3 offset,
                     Vector2 screenOffset = default, bool showBackground = true, float customIconHeight = 0f)
    {
        if (!enabled) return;

        owner = requester;
        if (background != null) background.enabled = showBackground;
        iconHeight = customIconHeight > 0f ? customIconHeight : defaultIconHeight;
        followTarget = target;
        worldOffset = offset;

        icons = newIcons;
        framesPerSecond = fps;
        frameTime = 0f;
        pulseTime = 0f;
        SetupIcons();
        if (messageText != null) messageText.text = message;

        if (followTarget != null && !(panel.parent is RectTransform))
            Debug.LogWarning("[ToastMessage] 오브젝트 위 모드를 쓰려면 Panel이 Canvas의 자식이어야 합니다.", this);

        if (followTarget == null) panel.anchoredPosition = screenAnchoredPos + screenOffset;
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
        PulseIcons();
    }

    // 아이콘 개수만큼 Image를 준비 (모자라면 iconImage를 복제해서 바로 옆에 붙임), 남는 건 숨김
    void SetupIcons()
    {
        if (iconImage == null) return;
        int count = icons != null ? icons.Length : 0;

        while (iconImages.Count < count)
        {
            Image last = iconImages[iconImages.Count - 1];
            Image clone = Instantiate(iconImage, iconImage.transform.parent);
            clone.name = $"{iconImage.name} ({iconImages.Count})";
            clone.transform.SetSiblingIndex(last.transform.GetSiblingIndex() + 1);  // 메시지보다 앞에 오도록
            iconImages.Add(clone);
        }

        bool anyIcon = false;
        for (int i = 0; i < iconImages.Count; i++)
        {
            Sprite first = i < count ? FirstFrame(icons[i]) : null;
            iconImages[i].gameObject.SetActive(first != null);
            if (iconHeight > 0f && iconImages[i].TryGetComponent(out LayoutElement layout)) layout.preferredHeight = iconHeight;
            if (first != null) SetIconSprite(iconImages[i], first);
            iconImages[i].color = iconBaseColor;     // Glow Pulse로 바뀐 투명도 되돌림
            SetupGlow(i, first != null && icons[i].glowPulse ? icons[i] : null);
            iconImages[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, i < count && icons[i] != null ? icons[i].rotation : 0f);   // 회전은 보이는 모양만 (레이아웃 크기는 그대로)
            anyIcon |= first != null;
        }

        // 아이콘을 별도 줄(예: IconRow)에 묶어 둔 레이아웃이면, 아이콘이 없을 때 그 줄째로 숨겨 빈 간격이 안 생기게 함
        Transform row = iconImage.transform.parent;
        if (row != panel && row != canvasGroup.transform) row.gameObject.SetActive(anyIcon);
    }

    // 아이콘 높이(Layout Element의 Preferred Height)는 고정, 너비는 스프라이트 비율대로 (예: Space 192x64 → 높이 64면 너비 192)
    static void SetIconSprite(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        if (!image.TryGetComponent(out LayoutElement layout) || layout.preferredHeight <= 0f) return;
        Rect rect = sprite.rect;
        layout.preferredWidth = rect.height > 0f ? layout.preferredHeight * rect.width / rect.height : layout.preferredHeight;
    }

    // i번째 아이콘 뒤의 빛. pulseIcon이 null이면 숨김
    void SetupGlow(int i, ToastIcon pulseIcon)
    {
        while (glowImages.Count <= i) glowImages.Add(null);
        Image glow = glowImages[i];
        if (pulseIcon == null)
        {
            if (glow != null) glow.gameObject.SetActive(false);
            return;
        }
        if (glow == null)
        {   // 아이콘과 같은 부모에 두되 레이아웃에서는 빼고, 아이콘 바로 앞 형제로 → 아이콘 뒤에 그려짐
            var go = new GameObject($"{iconImages[i].name} Glow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(iconImages[i].transform.parent, false);
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            glow = go.GetComponent<Image>();
            glow.raycastTarget = false;
            glow.preserveAspect = true;
            glowImages[i] = glow;
        }
        glow.transform.SetSiblingIndex(iconImages[i].transform.GetSiblingIndex());
        glow.sprite = pulseIcon.glowSprite != null ? pulseIcon.glowSprite : FirstFrame(pulseIcon);
        glow.gameObject.SetActive(true);
    }

    // ArrowGlowPulse와 같은 깜빡임: 아이콘 투명도 minAlpha~maxAlpha, 빛은 밝을 때 커지고 진해짐
    void PulseIcons()
    {
        if (icons == null || canvasGroup.alpha <= 0f) return;
        pulseTime += Time.unscaledDeltaTime;
        float wave = 0.5f + 0.5f * Mathf.Cos(pulseTime * Mathf.PI * 2f / PulsePeriod);   // 1 → 0 → 1 반복

        for (int i = 0; i < icons.Length && i < iconImages.Count && i < glowImages.Count; i++)
        {
            Image glow = glowImages[i];
            if (glow == null || !glow.gameObject.activeSelf) continue;
            Image icon = iconImages[i];

            Color c = iconBaseColor;
            c.a *= Mathf.Lerp(PulseMinAlpha, PulseMaxAlpha, wave);
            icon.color = c;

            RectTransform from = icon.rectTransform, to = glow.rectTransform;
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.sizeDelta = from.rect.size;
            to.anchoredPosition = from.anchoredPosition;
            to.localRotation = from.localRotation;
            to.localScale = Vector3.one * (GlowScale + GlowPulseScale * wave);

            Color g = GlowColor;
            g.a = GlowMaxAlpha * wave;
            glow.color = g;
        }
    }

    static Sprite FirstFrame(ToastIcon icon) =>
        icon != null && icon.frames != null && icon.frames.Length > 0 ? icon.frames[0] : null;

    void AnimateIcon()
    {
        if (icons == null || framesPerSecond <= 0f || canvasGroup.alpha <= 0f) return;

        // 페이드와 같이 unscaled 시간 사용 (일시정지 중에도 움직임). 모든 아이콘이 같은 박자로 넘어감
        frameTime += Time.unscaledDeltaTime;
        int step = (int)(frameTime * framesPerSecond);
        for (int i = 0; i < icons.Length && i < iconImages.Count; i++)
        {
            Sprite[] frames = icons[i]?.frames;
            if (frames == null || frames.Length < 2) continue;
            Sprite sprite = frames[step % frames.Length];
            if (sprite != null && iconImages[i].sprite != sprite) SetIconSprite(iconImages[i], sprite);
        }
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
