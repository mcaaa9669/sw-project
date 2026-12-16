using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 전환·엔딩 직전 암전 화면 가운데에 코인 그림과 "3 / 10"을 크게 띄운다.
// StageExit 흐름: 화면 암전 → 코인 수가 커지며 페이드 인 → 잠시 유지 → 다음 씬 로드
//                → 검은 화면과 함께 페이드 아웃되며 컷씬(스토리)이 시작된다.
public static class CoinSummary
{
    // The current map has 7 Stage01 coins and 4 Stage02 coins.
    // The new 1-7 keeps its historical coin ID 1-8 for save compatibility.
    // Old 1-7 belonged to the deleted section and is no longer counted.
    public const int Stage01Coins = 7;
    public const int Stage02Coins = 4;
    public const int TotalCoins = Stage01Coins + Stage02Coins;
    static readonly HashSet<string> availableCoins = new()
    {
        "1-1", "1-2", "1-3", "1-4", "1-5", "1-6", "1-8",
        "2-1", "2-2", "2-3", "2-4"
    };
    public static bool IsCountedCoin(string id) => id != null && availableCoins.Contains(id);

    const float IconSize = 180f;
    const float FontSize = 120f;
    const float StartScale = 0.6f;

    // overlay(검은 화면)의 자식으로 만든다. 사라질 때는 overlay와 함께 페이드 아웃된다.
    public static IEnumerator Appear(CanvasGroup overlay, Sprite icon, TMP_FontAsset font,
        float fadeDuration, float holdDuration, int total = TotalCoins)
    {
        CanvasGroup group = Create(overlay.transform, icon, font, total > 0 ? total : TotalCoins);
        Transform target = group.transform;

        for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            float k = t / fadeDuration;
            float ease = 1f - Mathf.Pow(1f - k, 3f);    // 빠르게 커졌다가 부드럽게 멈춤
            group.alpha = k;
            target.localScale = Vector3.one * Mathf.LerpUnclamped(StartScale, 1f, ease);
            yield return null;
        }
        group.alpha = 1f;
        target.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(holdDuration);
    }

    static CanvasGroup Create(Transform parent, Sprite icon, TMP_FontAsset font, int total)
    {
        var root = new GameObject("Coin Summary", typeof(RectTransform), typeof(CanvasGroup),
            typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var rect = root.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;

        var layout = root.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 40f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        var fitter = root.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (icon != null)
        {
            var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconObject.transform.SetParent(rect, false);
            var image = iconObject.GetComponent<Image>();
            image.sprite = icon;
            image.preserveAspect = true;
            var element = iconObject.GetComponent<LayoutElement>();
            element.preferredWidth = element.preferredHeight = IconSize;
        }

        var textObject = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(rect, false);
        var text = textObject.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = FontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        int collected = total == Stage01Coins
            ? SaveSession.StageCoinCount("Stage01") : SaveSession.CoinCount;
        text.text = (icon != null ? "" : "COIN  ") + $"{collected} / {total}";

        var group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        rect.localScale = Vector3.one * StartScale;
        return group;
    }
}
