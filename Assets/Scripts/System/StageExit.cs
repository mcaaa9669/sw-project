using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// 스테이지 출구. 플레이어가 이 트리거에 닿으면
//   조작 잠금 → 진행 저장(다음 스테이지) → 암전 → 컷씬 씬(비우면 바로 다음 스테이지)으로 이동.
// 스테이지 끝에 빈 오브젝트를 두고 이 컴포넌트 + Is Trigger인 Collider2D(BoxCollider2D 등)를 붙인다.
// 컷씬 씬은 Main 씬처럼 MainIntro가 대본을 재생하고, MainIntro의 Next Scene으로 다음 스테이지를 연다.
// 진행은 미리 다음 스테이지로 저장하므로, 컷씬 도중 게임을 꺼도 이어하기는 다음 스테이지부터 시작한다.
[RequireComponent(typeof(Collider2D))]
public sealed class StageExit : MonoBehaviour
{
    [SerializeField, Tooltip("다음 스테이지 씬 이름. 저장·이어하기 기준이며, 컷씬이 없으면 바로 이 씬을 연다.")]
    string nextStage = "Stage02";
    [SerializeField, Tooltip("사이에 재생할 컷씬 씬 이름. 비우면 컷씬 없이 바로 다음 스테이지로 간다.")]
    string cutsceneScene = "Cutscene Stage01-02";
    [SerializeField, Min(0f), Tooltip("암전 시간(초)")]
    float fadeDuration = 0.8f;

    [Header("코인 수집 현황")]
    // 암전 → 코인 수가 크게 페이드 인 → 유지 → 다음 씬 로드 → 검은 화면과 함께 페이드 아웃되며 스토리 시작
    [SerializeField, Tooltip("암전된 화면에 지금까지 모은 코인 수를 크게 보여 준다.")]
    bool showCoinSummary = true;
    [SerializeField, Tooltip("개수 옆에 띄울 코인 그림. 비우면 'COIN 3 / 10'처럼 글자로만 표시한다.")]
    Sprite coinIcon;
    [SerializeField] TMP_FontAsset coinFont;
    [SerializeField, Min(0), Tooltip("'3 / N'의 N. 이 출구까지 나온 코인 수 (예: Stage01 출구 7). 0이면 게임 전체 수(CoinSummary.TotalCoins)")]
    int coinTotal = 0;
    [SerializeField, Min(0f), Tooltip("코인 수가 커지며 나타나는 시간(초)")]
    float coinSummaryFade = 0.5f;
    [SerializeField, Min(0f), Tooltip("코인 수를 멈춰서 보여 주는 시간(초)")]
    float coinSummaryDuration = 1.2f;
    [SerializeField, Min(0f), Tooltip("다음 씬이 열린 뒤 코인 수와 검은 화면이 함께 사라지는 시간(초)")]
    float coinSummaryFadeOut = 1.0f;

    bool used;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead) return;

        used = true;
        StartCoroutine(Leave(player));
    }

    IEnumerator Leave(PlayerController player)
    {
        string target = string.IsNullOrWhiteSpace(cutsceneScene) ? nextStage : cutsceneScene;
        if (!Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogError($"'{target}' 씬을 불러올 수 없습니다. Build Profiles 씬 목록을 확인하세요.", this);
            used = false;
            yield break;
        }

        player.SetMovementInputBlocked(this, true);

        try
        {
            SaveSession.SaveProgress(nextStage);
        }
        catch (Exception error) when (SaveSession.IsFileError(error))
        {
            Debug.LogError($"스테이지 진행을 저장할 수 없습니다. {error.Message}", this);
        }

        // 이 오브젝트는 씬과 함께 사라지므로, 암전 화면이 다음 씬까지 살아남아 로드와 페이드를 맡는다.
        CanvasGroup fade = UIFade.CreateBlackOverlay(0f);
        fade.blocksRaycasts = false;
        DontDestroyOnLoad(fade.gameObject);
        var sceneFade = fade.gameObject.AddComponent<SceneFade>();
        if (showCoinSummary)
            sceneFade.SetCoinSummary(coinIcon, coinFont, coinTotal, coinSummaryFade, coinSummaryDuration, coinSummaryFadeOut);
        sceneFade.Begin(fade, target, fadeDuration);
    }

    sealed class SceneFade : MonoBehaviour
    {
        bool showCoins;
        Sprite coinIcon;
        TMP_FontAsset coinFont;
        int coinTotal;
        float coinFade;
        float coinHold;
        float coinFadeOut;

        public void SetCoinSummary(Sprite icon, TMP_FontAsset font, int total, float fade, float hold, float fadeOut)
        {
            showCoins = true;
            coinIcon = icon;
            coinFont = font;
            coinTotal = total;
            coinFade = fade;
            coinHold = hold;
            coinFadeOut = fadeOut;
        }

        public void Begin(CanvasGroup group, string scene, float duration) =>
            StartCoroutine(Run(group, scene, duration));

        IEnumerator Run(CanvasGroup group, string scene, float duration)
        {
            yield return UIFade.Fade(group, 0f, 1f, duration);
            if (showCoins)
                yield return CoinSummary.Appear(group, coinIcon, coinFont, coinFade, coinHold, coinTotal);
            yield return SceneManager.LoadSceneAsync(scene);
            // 코인 수는 검은 화면의 자식이라 함께 사라지며, 그 사이 다음 씬의 컷씬이 시작된다.
            yield return UIFade.Fade(group, 1f, 0f, showCoins ? coinFadeOut : duration);
            Destroy(gameObject);
        }
    }
}
