using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 컷씬 씬(Main 인트로, 스테이지 사이 컷씬): 대본(story)을 읽어 컷 이미지 위에 대사를 띄우고, 끝나면 Next Scene으로 넘어간다.
// 컷 이미지는 Cut Images 목록이나 Assets/Resources/Intro/ 에 넣고 대본의 '@cut 이름'으로 지정한다. (IntroCutscene.cs 참고)
// 스테이지 끝에서 컷씬 씬으로 오는 방법은 StageExit.cs 참고.
//
// 분기: 대본에 '@if allcoins' ~ '@else' ~ '@end'를 쓰면 코인을 전부 모았을 때만 @if 쪽, 아니면 @else 쪽이 나온다.
//   예) 엔딩 E03까지 공통 → @if allcoins (진엔딩 컷·대사) @else (기본 엔딩 E04, E05) @end
//   allcoins : 모은 코인 수 >= CoinSummary.TotalCoins
public sealed class MainIntro : MonoBehaviour
{
    const float SceneFadeDuration = 0.55f;
    const float MusicFadeInDuration = 1.5f;

    [SerializeField] DialogueBox dialogueBox;
    [SerializeField] TextAsset story;
    [SerializeField, Tooltip("컷씬이 끝나면 불러올 씬 이름 (Build Profiles 씬 목록에 있어야 한다)")]
    string nextScene = SaveSession.FirstStage;

    [Header("Cutscene")]
    [SerializeField, Tooltip("컷 이미지 목록. Assets/Art/CutScene 의 그림을 여러 개 선택해서 이 목록 이름 위로 끌어다 놓으면 한 번에 추가된다.\n" +
                             "대본의 '@cut 파일이름'으로 부른다. (파일이름_01, _02 … 은 프레임 애니메이션)")]
    Texture2D[] cutImages;
    [SerializeField, Tooltip("인트로 배경음 목록. 대본의 '@music 파일이름'으로 부른다.")]
    AudioClip[] musicClips;
    [SerializeField, Tooltip("그림 배치(Framed/FullScreen), 칸 크기, 전환 방식")]
    IntroCutscene.Settings cutSettings = new IntroCutscene.Settings();
    [SerializeField, Tooltip("첫 컷이 검은 화면에서 떠오른 뒤 대사창이 열리기까지 대기(초)")]
    float firstCutHold = 0.6f;
    [SerializeField, Tooltip("마지막 대사가 다 나온 뒤 자동으로 넘어가기까지 대기(초)")]
    float lastLineAutoAdvanceDelay = 1f;
    [SerializeField, Tooltip("ESC로 인트로 건너뛰기 허용")]
    bool allowSkip = true;
    [SerializeField, Tooltip("테스트용: 에디터에서 실행할 때 코인을 다 모은 것으로 치고 '@if allcoins' 쪽을 보여 준다. (빌드에서는 무시)")]
    bool testAllCoins = false;

    [Header("Music ('@music 이름' 으로 지정)")]
    [SerializeField, Range(0f, 1f)] float musicVolume = 0.35f;

    IntroCutscene cutscene;
    AudioSource music;
    bool storyFinished;
    bool leaving;

    IEnumerator Start()
    {
        if (story == null || dialogueBox == null)
        {
            Debug.LogError("MainIntro에 대본(story) 또는 DialogueBox가 연결되지 않았습니다.", this);
            yield break;
        }

        // 대사창(정렬 순서 0)보다 뒤에 그려지도록 음수 정렬 순서로 컷 레이어를 만든다.
        cutscene = IntroCutscene.Create(transform, -10, cutSettings, cutImages);
        if (allowSkip) CreateSkipHint();
        StartMusic(DialogueParser.FindDirective(story.text, "music", Condition));

        Coroutine storyRoutine = StartCoroutine(PlayStory(DialogueParser.Parse(story.text, Condition)));
        while (!storyFinished)
        {
            if (allowSkip && SkipPressed())
            {
                StopCoroutine(storyRoutine);
                break;
            }
            yield return null;
        }

        yield return LoadNextScene();
    }

    // 대본의 '@if 이름' 조건. 모르는 이름은 거짓.
    bool Condition(string name)
    {
        if (name.Equals("allcoins", System.StringComparison.OrdinalIgnoreCase))
            return (testAllCoins && Application.isEditor) || SaveSession.CoinCount >= CoinSummary.TotalCoins;

        Debug.LogWarning($"[Intro] 대본의 '@if {name}' 조건을 모릅니다. 거짓으로 처리합니다.", this);
        return false;
    }

    IEnumerator PlayStory(DialogueLine[] lines)
    {
        if (lines.Length > 0)
        {
            yield return cutscene.Show(lines[0].cut);
            if (!string.IsNullOrWhiteSpace(lines[0].cut))
                yield return new WaitForSecondsRealtime(firstCutHold);
        }

        yield return dialogueBox.Play(lines, lastLineAutoAdvanceDelay, line => cutscene.Show(line.cut));
        storyFinished = true;
    }

    // 검은 화면 오른쪽 아래에 'ESC: 스킵' 안내를 띄운다. 컷 레이어에 붙여서 씬을 넘어갈 때 함께 사라진다.
    void CreateSkipHint()
    {
        var hint = new GameObject("Skip Hint", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        hint.transform.SetParent(cutscene.transform, false);

        var sample = dialogueBox.GetComponentInChildren<TMP_Text>(true);
        if (sample != null) hint.font = sample.font;   // 한글이 들어 있는 대사창 글꼴을 그대로 쓴다

        hint.text = "ESC: 스킵";
        hint.fontSize = 26f;
        hint.color = new Color(1f, 1f, 1f, 0.45f);
        hint.alignment = TextAlignmentOptions.BottomRight;
        hint.raycastTarget = false;

        var rect = hint.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-36f, 24f);
        rect.sizeDelta = new Vector2(300f, 40f);
    }

    static bool SkipPressed()
    {
        var kb = Keyboard.current;
        return kb != null && kb.escapeKey.wasPressedThisFrame;
    }

    IEnumerator LoadNextScene()
    {
        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            Debug.LogError($"'{nextScene}' 씬을 불러올 수 없습니다. Build Profiles 씬 목록을 확인하세요.", this);
            yield break;
        }

        leaving = true;
        var overlay = new GameObject("Scene Fade", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        overlay.transform.SetParent(transform, false);

        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        var black = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        black.transform.SetParent(overlay.transform, false);
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
        black.rectTransform.offsetMin = black.rectTransform.offsetMax = Vector2.zero;
        black.color = Color.black;
        black.raycastTarget = false;

        // 컷 화면과 음악을 함께 어둡게/작게 하면서 암전
        var fade = overlay.GetComponent<CanvasGroup>();
        fade.blocksRaycasts = false;
        float startVolume = music != null ? music.volume : 0f;
        for (float t = 0f; t < SceneFadeDuration; t += Time.unscaledDeltaTime)
        {
            float k = t / SceneFadeDuration;
            fade.alpha = k;
            if (music != null) music.volume = Mathf.Lerp(startVolume, 0f, k);
            yield return null;
        }
        fade.alpha = 1f;

        // 다음 씬으로 들고 가지 않도록 컷 레이어와 음악은 여기서 정리한다.
        if (music != null) music.Stop();
        if (cutscene != null) Destroy(cutscene.gameObject);

        DontDestroyOnLoad(gameObject);
        yield return SceneManager.LoadSceneAsync(nextScene);
        yield return UIFade.Fade(fade, 1f, 0f, SceneFadeDuration);
        Destroy(gameObject);
    }

    void StartMusic(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;

        AudioClip clip = null;
        if (musicClips != null)
            foreach (var candidate in musicClips)
                if (candidate != null && candidate.name.Equals(name, System.StringComparison.OrdinalIgnoreCase))
                    clip = candidate;
        if (clip == null) clip = Resources.Load<AudioClip>(IntroCutscene.ResourceFolder + name);
        if (clip == null)
        {
            Debug.LogWarning($"[Intro] 배경음 '{name}'을 찾을 수 없습니다. MainIntro의 Music Clips 목록을 확인하세요.", this);
            return;
        }

        music = gameObject.AddComponent<AudioSource>();
        music.clip = clip;
        music.loop = true;
        music.playOnAwake = false;
        music.spatialBlend = 0f;
        music.volume = 0f;
        music.Play();
        StartCoroutine(FadeInMusic());
    }

    IEnumerator FadeInMusic()
    {
        for (float t = 0f; t < MusicFadeInDuration && music != null && !leaving; t += Time.unscaledDeltaTime)
        {
            music.volume = Mathf.Lerp(0f, musicVolume * ShellAudioSettings.Music, t / MusicFadeInDuration);
            yield return null;
        }
        if (music != null && !leaving) music.volume = musicVolume * ShellAudioSettings.Music;
    }
}
