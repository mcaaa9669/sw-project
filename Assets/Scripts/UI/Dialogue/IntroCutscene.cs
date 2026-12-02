using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 인트로 컷 이미지 레이어. MainIntro가 실행 중에 만들어 쓰므로 씬에 따로 배치할 필요가 없다.
//
// 배치 방식 (MainIntro Inspector의 Cutscene Settings > Layout)
//   Framed     → 검은 화면 + 대사창 위쪽 고정 칸 안에만 그림 (언더테일식, 기본)
//   FullScreen → 그림이 화면 전체를 덮음
//
// 이미지를 찾는 순서 (대본에서 '@cut 이름'으로 부른다. 이름은 대소문자 무시)
//   1) MainIntro Inspector의 Cut Images 목록 (Assets/Art/CutScene 등 아무 폴더의 그림을 끌어다 넣기)
//        war.png                    → 한 장짜리 컷
//        fire_01.png, fire_02.png   → '이름_숫자'로 여러 장 넣으면 숫자순 프레임 애니메이션
//   2) Assets/Resources/Intro/ 폴더
//        Intro/war.png, Intro/fire/01.png ... (폴더째 넣으면 프레임 애니메이션)
//
// '@cut' 옵션 (이름 뒤에 공백으로 구분, 순서 상관없음)
//   숫자       → 프레임 애니메이션 속도(초당 프레임). 예) @cut fire 8
//   still      → 줌/이동 없이 고정
//   zoom=1.08  → 천천히 확대 (Framed 기본은 확대 없음, FullScreen 기본은 1.08)
//   scroll     → 세로로 긴 그림을 칸 너비에 맞추고 위→아래로 천천히 내림 (기본 8초)
//   scroll=12  → 내리는 시간(초) 지정
//   pan        → 가로로 긴(파노라마) 그림을 칸 높이에 맞추고 왼쪽→오른쪽으로 카메라 이동 (기본 10초)
//   pan=14     → 이동 시간(초) 지정
//   reverse    → pan / scroll 방향을 반대로 (오른쪽→왼쪽, 아래→위)
//   fg=이름    → 카메라에 붙어 움직이지 않는 전경 그림을 위에 겹침 (투명 PNG, 칸과 같은 비율)
//                예) @cut peace_bg pan=12 fg=peace_nabi
//   fgscale=0.8 → 전경 크기 배율. 칸의 왼쪽 아래 모서리를 기준으로 줄어든다 (절벽은 구석에 붙은 채 작아짐)
//   cross      → 이 컷으로 넘어갈 때만 크로스페이드 (같은 배경에서 무언가 나타날 때)
//   fade       → 이 컷으로 넘어갈 때만 어두워졌다 밝아지기
//   none       → 이름 대신 쓰면 빈(검은) 칸. 예) @cut none
public sealed class IntroCutscene : MonoBehaviour
{
    public const string ResourceFolder = "Intro/";

    public enum CutLayout { Framed, FullScreen }
    public enum CutTransition { FadeThroughBlack, CrossFade }

    [Serializable]
    public sealed class Settings
    {
        [Tooltip("Framed: 대사창 위 칸에만 그림 / FullScreen: 화면 전체")]
        public CutLayout layout = CutLayout.Framed;
        [Tooltip("Framed 칸 크기 (1920x1080 기준). 그림을 이 비율로 만들면 꽉 찬다.\n" +
                 "1152x648 = 16:9, 픽셀아트 288x162(x4) / 384x216(x3) / 576x324(x2)")]
        public Vector2 frameSize = new Vector2(1152f, 648f);
        [Tooltip("Framed 칸의 화면 위쪽 여백(px)")]
        public float frameTopMargin = 24f;
        [Tooltip("FadeThroughBlack: 어두워졌다가 다음 그림이 떠오름 (언더테일식)\nCrossFade: 두 그림이 겹치며 바뀜")]
        public CutTransition transition = CutTransition.FadeThroughBlack;
        [Tooltip("컷 전환 시간(초)")]
        public float fadeDuration = 0.8f;
        [Tooltip("픽셀아트용: 작은 그림(칸의 절반 이하)을 크게 키울 때 흐려지지 않게 Point 필터로 표시.\n" +
                 "큰 원본 그림은 줄여서 보여주므로 원래 import 설정(Bilinear)을 그대로 쓴다.")]
        public bool pixelArt = true;
    }

    const float DefaultFps = 6f;
    const float FullScreenZoom = 1.08f;
    const float ZoomSeconds = 14f;
    const float DefaultScrollSeconds = 8f;
    const float DefaultPanSeconds = 10f;
    const float ScrollHoldSeconds = 1f;

    // 컷 하나 = 루트(투명도) 아래에 배경 그림(움직임) + 전경 그림(고정)
    sealed class Layer
    {
        public RectTransform root;
        public CanvasGroup group;
        public RectTransform rect;   // 배경 그림
        public Image image;
        public RectTransform overlayRect;
        public Image overlay;        // 전경 그림 (fg=)
        public Coroutine motion;
    }

    struct CutOptions
    {
        public string key;
        public float fps;
        public float zoom;
        public float scrollSeconds; // 0이면 세로 스크롤 안 함
        public float panSeconds;    // 0이면 가로 이동 안 함
        public bool reverse;
        public string overlayKey;   // null이면 전경 없음
        public float overlayScale;  // 전경 크기 배율 (1 = 칸에 꽉 맞춤)
        public CutTransition transition;
    }

    Settings settings;
    Texture2D[] library = Array.Empty<Texture2D>();
    RectTransform viewport;
    Layer front;
    Layer back;
    string current;
    int cutIndex;
    Coroutine fade;

    public static IntroCutscene Create(Transform parent, int sortingOrder, Settings settings, Texture2D[] library = null)
    {
        settings ??= new Settings();

        var root = new GameObject("Intro Cutscene", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(parent, false);

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var black = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        black.transform.SetParent(root.transform, false);
        Stretch(black.rectTransform);
        black.color = Color.black;
        black.raycastTarget = false;

        // 그림이 들어가는 칸. 칸 밖으로 나간 부분(확대/스크롤)은 잘라낸다.
        var view = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        view.SetParent(root.transform, false);
        if (settings.layout == CutLayout.Framed)
        {
            view.anchorMin = view.anchorMax = new Vector2(0.5f, 1f);
            view.pivot = new Vector2(0.5f, 1f);
            view.sizeDelta = settings.frameSize;
            view.anchoredPosition = new Vector2(0f, -settings.frameTopMargin);
        }
        else
        {
            Stretch(view);
        }

        var cutscene = root.AddComponent<IntroCutscene>();
        cutscene.settings = settings;
        cutscene.library = library?.Where(t => t != null).ToArray() ?? Array.Empty<Texture2D>();
        cutscene.viewport = view;
        cutscene.back = cutscene.CreateLayer("Cut B");
        cutscene.front = cutscene.CreateLayer("Cut A");
        return cutscene;
    }

    // 컷을 바꾼다. 같은 컷이면 아무것도 하지 않고 null을 돌려준다.
    // 돌려받은 Coroutine을 yield return 하면 전환이 끝날 때까지 기다릴 수 있다.
    public Coroutine Show(string cut)
    {
        cut = string.IsNullOrWhiteSpace(cut) ? "none" : cut.Trim();
        if (cut == current) return null;
        current = cut;

        CutOptions options = ParseCut(cut);
        Sprite[] frames = options.key == "none" ? Array.Empty<Sprite>() : LoadFrames(options.key);
        if (options.key != "none" && frames.Length == 0)
            Debug.LogWarning($"[Intro] 컷 이미지 '{options.key}'를 찾을 수 없습니다. MainIntro의 Cut Images 목록에 넣었는지, 이름이 맞는지 확인하세요. (빈 칸으로 대체)", this);

        Sprite[] overlayFrames = options.overlayKey == null ? Array.Empty<Sprite>() : LoadFrames(options.overlayKey);
        if (options.overlayKey != null && overlayFrames.Length == 0)
            Debug.LogWarning($"[Intro] 전경 이미지 '{options.overlayKey}'를 찾을 수 없습니다. MainIntro의 Cut Images 목록을 확인하세요.", this);

        Layer next = back;
        Layer previous = front;
        front = next;
        back = previous;

        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Transition(next, previous, frames, overlayFrames, options));
        return fade;
    }

    public Coroutine FadeToBlack() => Show("none");

    IEnumerator Transition(Layer incoming, Layer outgoing, Sprite[] frames, Sprite[] overlayFrames, CutOptions options)
    {
        float duration = Mathf.Max(0.01f, settings.fadeDuration);

        if (options.transition == CutTransition.FadeThroughBlack)
        {
            // 1) 지금 그림을 어둡게 → 2) 새 그림을 밝게
            // (전환 도중 또 바뀐 경우를 위해 두 레이어 모두 어둡게)
            float half = duration * 0.5f;
            float outFrom = outgoing.group.alpha;
            float inFrom = incoming.group.alpha;
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / half);
                outgoing.group.alpha = Mathf.Lerp(outFrom, 0f, k);
                incoming.group.alpha = Mathf.Lerp(inFrom, 0f, k);
                yield return null;
            }
            outgoing.group.alpha = 0f;
            StopMotion(outgoing);
            Prepare(incoming, frames, overlayFrames, options);
            yield return FadeAlpha(incoming.group, 0f, 1f, half);
        }
        else
        {
            Prepare(incoming, frames, overlayFrames, options);
            float outFrom = outgoing.group.alpha;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                incoming.group.alpha = k;
                outgoing.group.alpha = Mathf.Lerp(outFrom, 0f, k);
                yield return null;
            }
            incoming.group.alpha = 1f;
            outgoing.group.alpha = 0f;
            StopMotion(outgoing);
        }

        fade = null;
    }

    static IEnumerator FadeAlpha(CanvasGroup group, float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }
        group.alpha = to;
    }

    // 새 컷을 뒤쪽 레이어에 올려두고 맨 앞으로 가져온다. (아직 투명한 상태)
    void Prepare(Layer layer, Sprite[] frames, Sprite[] overlayFrames, CutOptions options)
    {
        StopMotion(layer);
        layer.group.alpha = 0f;
        layer.root.SetAsLastSibling();

        layer.overlay.enabled = overlayFrames.Length > 0;
        if (overlayFrames.Length > 0)
        {
            layer.overlay.sprite = overlayFrames[0];
            FitOverlay(layer, overlayFrames[0], options.overlayScale);
        }

        layer.image.enabled = frames.Length > 0;
        if (frames.Length > 0)
        {
            layer.image.sprite = frames[0];
            ApplyLayout(layer, frames[0], options, 1f, 0f, Progress(0f, options.scrollSeconds), Progress(0f, options.panSeconds));
        }

        if (frames.Length > 0 || overlayFrames.Length > 0)
            layer.motion = StartCoroutine(Animate(layer, frames, overlayFrames, options, cutIndex++));
    }

    // 프레임 넘기기 + (옵션) 천천히 확대하며 좌우로 흐름 + (옵션) 세로 스크롤 / 가로 이동
    // 전경(fg)은 같은 속도로 프레임만 넘기고 위치는 고정
    IEnumerator Animate(Layer layer, Sprite[] frames, Sprite[] overlayFrames, CutOptions options, int index)
    {
        float direction = index % 2 == 0 ? 1f : -1f;
        float startedAt = Time.unscaledTime;
        while (true)
        {
            float t = Time.unscaledTime - startedAt;
            int tick = options.fps > 0f ? (int)(t * options.fps) : 0;

            if (frames.Length > 1)
                layer.image.sprite = frames[tick % frames.Length];
            if (overlayFrames.Length > 1)
                layer.overlay.sprite = overlayFrames[tick % overlayFrames.Length];

            if (frames.Length > 0)
            {
                float scale = Mathf.Lerp(1f, options.zoom, Mathf.SmoothStep(0f, 1f, t / ZoomSeconds));
                ApplyLayout(layer, layer.image.sprite, options, scale, direction,
                            Progress(t, options.scrollSeconds), Progress(t, options.panSeconds));
            }
            if (overlayFrames.Length > 0)
                FitOverlay(layer, layer.overlay.sprite, options.overlayScale);

            yield return null;
        }
    }

    // 잠깐 멈춘 뒤 0→1로 부드럽게 진행. seconds가 0이면 -1 (사용 안 함)
    static float Progress(float t, float seconds) =>
        seconds > 0f ? Mathf.SmoothStep(0f, 1f, (t - ScrollHoldSeconds) / seconds) : -1f;

    // 기본      : Framed는 칸 안에 맞춤, FullScreen은 화면을 덮음
    // scroll 0~1 : 칸 너비에 맞추고 위(0)→아래(1)로 이동
    // pan 0~1    : 칸 높이에 맞추고 왼쪽 끝(0)→오른쪽 끝(1)을 보여줌 (그림은 왼쪽으로 흘러감)
    void ApplyLayout(Layer layer, Sprite sprite, CutOptions options, float scale, float direction, float scroll, float pan)
    {
        Vector2 area = viewport.rect.size;
        Vector2 pixels = sprite.rect.size;
        if (area.x <= 0f || area.y <= 0f || pixels.x <= 0f || pixels.y <= 0f) return;

        float fitX = area.x / pixels.x;
        float fitY = area.y / pixels.y;
        float fit;
        if (pan >= 0f) fit = fitY;
        else if (scroll >= 0f) fit = fitX;
        else if (settings.layout == CutLayout.FullScreen) fit = Mathf.Max(fitX, fitY);
        else fit = Mathf.Min(fitX, fitY);

        Vector2 size = pixels * fit;
        layer.rect.sizeDelta = size;
        layer.rect.localScale = new Vector3(scale, scale, 1f);

        // 확대로 생긴 여백 안에서만 좌우로 흐른다.
        float x = direction * (scale - 1f) * size.x * 0.25f;
        float y = 0f;
        // 픽셀아트는 원본 1픽셀 단위로만 움직여야 픽셀이 일그러지지 않는다.
        float unit = settings.pixelArt ? fit * scale : 0f;
        if (scroll >= 0f)
        {
            float overflow = Mathf.Max(0f, size.y * scale - area.y);
            float k = options.reverse ? 1f - scroll : scroll;
            y = Snap(Mathf.Lerp(-overflow * 0.5f, overflow * 0.5f, k), unit, overflow * 0.5f);
        }
        if (pan >= 0f)
        {
            float overflow = Mathf.Max(0f, size.x * scale - area.x);
            float k = options.reverse ? 1f - pan : pan;
            x = Snap(Mathf.Lerp(overflow * 0.5f, -overflow * 0.5f, k), unit, overflow * 0.5f);
        }
        layer.rect.anchoredPosition = new Vector2(x, y);
    }

    static float Snap(float value, float unit, float limit)
    {
        if (unit > 0f) value = Mathf.Round(value / unit) * unit;
        return Mathf.Clamp(value, -limit, limit);
    }

    // 전경은 칸 안에 맞춘 뒤 배율만큼 줄이고, 칸의 왼쪽 아래 모서리에 붙여 고정한다.
    // (칸과 같은 비율로 만들고 배율 1이면 칸에 꽉 맞음)
    void FitOverlay(Layer layer, Sprite sprite, float scale)
    {
        Vector2 area = viewport.rect.size;
        Vector2 pixels = sprite.rect.size;
        if (area.x <= 0f || area.y <= 0f || pixels.x <= 0f || pixels.y <= 0f) return;

        Vector2 size = pixels * Mathf.Min(area.x / pixels.x, area.y / pixels.y);
        var rect = layer.overlayRect;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size * scale;
        // 배율 1일 때의 왼쪽 아래 모서리 위치를 유지
        rect.anchoredPosition = -size * 0.5f + size * scale * 0.5f;
    }

    Layer CreateLayer(string name)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        root.SetParent(viewport, false);
        Stretch(root);

        var layer = new Layer
        {
            root = root,
            group = root.GetComponent<CanvasGroup>(),
            image = CreateImage("Background", root),
            overlay = CreateImage("Foreground", root),
        };
        layer.rect = layer.image.rectTransform;
        layer.overlayRect = layer.overlay.rectTransform;
        layer.group.alpha = 0f;
        layer.group.blocksRaycasts = false;
        layer.group.interactable = false;
        return layer;
    }

    static Image CreateImage(string name, Transform parent)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    void StopMotion(Layer layer)
    {
        if (layer.motion != null) StopCoroutine(layer.motion);
        layer.motion = null;
    }

    CutOptions ParseCut(string cut)
    {
        string[] tokens = cut.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        var options = new CutOptions
        {
            key = tokens[0],
            fps = DefaultFps,
            zoom = settings.layout == CutLayout.FullScreen ? FullScreenZoom : 1f,
            scrollSeconds = 0f,
            transition = settings.transition,
            overlayScale = 1f,
        };

        for (int i = 1; i < tokens.Length; i++)
        {
            string token = tokens[i];
            if (token.Equals("still", StringComparison.OrdinalIgnoreCase))
                options.zoom = 1f;
            else if (token.Equals("cross", StringComparison.OrdinalIgnoreCase))
                options.transition = CutTransition.CrossFade;
            else if (token.Equals("fade", StringComparison.OrdinalIgnoreCase))
                options.transition = CutTransition.FadeThroughBlack;
            else if (token.Equals("scroll", StringComparison.OrdinalIgnoreCase))
                options.scrollSeconds = DefaultScrollSeconds;
            else if (token.Equals("pan", StringComparison.OrdinalIgnoreCase))
                options.panSeconds = DefaultPanSeconds;
            else if (token.Equals("reverse", StringComparison.OrdinalIgnoreCase))
                options.reverse = true;
            else if (token.StartsWith("fg=", StringComparison.OrdinalIgnoreCase) && token.Length > 3)
                options.overlayKey = token.Substring(3);
            else if (TryOption(token, "fgscale=", out float overlayScale))
                options.overlayScale = Mathf.Clamp(overlayScale, 0.1f, 3f);
            else if (TryOption(token, "pan=", out float panSeconds))
                options.panSeconds = Mathf.Max(0.1f, panSeconds);
            else if (TryOption(token, "zoom=", out float zoom))
                options.zoom = Mathf.Max(1f, zoom);
            else if (TryOption(token, "scroll=", out float seconds))
                options.scrollSeconds = Mathf.Max(0.1f, seconds);
            else if (float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out float fps))
                options.fps = Mathf.Max(0f, fps);
            else
                Debug.LogWarning($"[Intro] 알 수 없는 @cut 옵션: '{token}' ({cut})");
        }
        return options;
    }

    static bool TryOption(string token, string prefix, out float value)
    {
        value = 0f;
        return token.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
               float.TryParse(token.Substring(prefix.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    Sprite[] LoadFrames(string key)
    {
        Sprite[] sprites = FromLibrary(key);
        if (sprites.Length == 0) sprites = FromResources(key);

        // 칸 크기의 절반 이하인 작은 그림(진짜 픽셀아트)만 Point 필터로 키운다.
        // 큰 원본을 Point로 줄이면 픽셀을 건너뛰어 지글지글해지므로 원래 설정을 둔다.
        if (settings.pixelArt)
        {
            float frameHeight = settings.layout == CutLayout.Framed ? settings.frameSize.y : 1080f;
            foreach (var sprite in sprites)
                if (sprite.rect.height * 2f <= frameHeight)
                    sprite.texture.filterMode = FilterMode.Point;
        }

        // 01, 02, ..., 10 이 자연스러운 순서가 되도록 (길이 → 이름) 순으로 정렬
        return sprites
            .OrderBy(s => s.name.Length)
            .ThenBy(s => s.name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    // Inspector 목록에서 '이름' 또는 '이름_숫자' / '이름숫자' 인 그림을 찾는다.
    Sprite[] FromLibrary(string key)
    {
        var exact = library.Where(t => t.name.Equals(key, StringComparison.OrdinalIgnoreCase)).ToArray();
        var matches = exact.Length > 0 ? exact : library.Where(t => IsFrameOf(t.name, key)).ToArray();
        return matches.Select(ToSprite).ToArray();
    }

    static bool IsFrameOf(string name, string key)
    {
        if (!name.StartsWith(key, StringComparison.OrdinalIgnoreCase) || name.Length == key.Length) return false;
        string rest = name.Substring(key.Length).TrimStart('_', '-', ' ');
        return rest.Length > 0 && rest.All(char.IsDigit);
    }

    static Sprite ToSprite(Texture2D tex)
    {
        var sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        sprite.name = tex.name;
        return sprite;
    }

    static Sprite[] FromResources(string key)
    {
        string path = ResourceFolder + key;
        Sprite[] sprites = Resources.LoadAll<Sprite>(path);

        // 텍스처 타입을 Sprite로 바꾸지 않은 이미지도 그대로 쓸 수 있게 한다.
        if (sprites.Length == 0)
            sprites = Resources.LoadAll<Texture2D>(path).Select(ToSprite).ToArray();
        return sprites;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
