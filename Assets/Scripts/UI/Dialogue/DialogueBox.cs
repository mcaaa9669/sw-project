using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class DialogueBox : MonoBehaviour
{
    [Header("References")]
    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] GameObject speakerFrame;
    [SerializeField] TMP_Text speakerText;
    [SerializeField] TMP_Text bodyText;
    [SerializeField] GameObject nextIndicator;
    [SerializeField] Button nextButton;

    [Header("Timing")]
    [SerializeField] float fadeDuration = 0.3f;
    [SerializeField] float charsPerSecond = 30f;

    [Header("Pause")]
    [SerializeField] bool pauseGame = true;
    [SerializeField] bool blockPlayerMovement;

    PlayerController blockedPlayer;
    float prevTimeScale = 1f;
    public bool IsOpen { get; private set; }

    bool nextClicked;

    void Awake()
    {
        canvasGroup.alpha = 0f;
        SetBlocking(false);
        nextIndicator.SetActive(false);

        if (nextButton != null)
            nextButton.onClick.AddListener(OnNextButton);
    }

    void OnNextButton()
    {
        nextClicked = true;
    }

    // onLineStart: 각 대사가 화면에 나오기 직전에 호출 (인트로 컷 전환 등에 사용)
    public IEnumerator Play(DialogueLine[] lines, float lastLineAutoAdvanceDelay = -1f,
                            System.Action<DialogueLine> onLineStart = null)
    {
        if (lines.Length == 0) yield break;

        SetSpeaker(lines[0].speaker);
        bodyText.maxVisibleCharacters = 0;
        yield return Open();
        for (int i = 0; i < lines.Length; i++)
        {
            float delay = i == lines.Length - 1 ? lastLineAutoAdvanceDelay : -1f;
            onLineStart?.Invoke(lines[i]);
            yield return ShowLine(lines[i], delay);
        }
        yield return Close();
    }

        void Pause(bool pause)
    {
        if (pause)
        {
            prevTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = prevTimeScale;
        }
    }

    IEnumerator Open()
    {
        IsOpen = true;
        SetBlocking(true);
        if (blockPlayerMovement)
        {
            foreach (var player in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (player.gameObject.scene != gameObject.scene)
                    continue;

                blockedPlayer = player;
                blockedPlayer.SetMovementInputBlocked(this, true);
                break;
            }
        }
        if (pauseGame) Pause(true);
        yield return UIFade.Fade(canvasGroup, 0f, 1f, fadeDuration);
    }

    IEnumerator Close()
    {
        SetBlocking(false);
        yield return UIFade.Fade(canvasGroup, 1f, 0f, fadeDuration);
        if (pauseGame) Pause(false);
        IsOpen = false;
        ReleasePlayerInput();
    }

    void ReleasePlayerInput()
    {
        if (blockedPlayer != null)
            blockedPlayer.SetMovementInputBlocked(this, false);
        blockedPlayer = null;
    }

    void SetSpeaker(string speaker)
    {
        speakerText.text = speaker;
        (speakerFrame != null ? speakerFrame : speakerText.gameObject).SetActive(!string.IsNullOrWhiteSpace(speaker));
    }

    IEnumerator ShowLine(DialogueLine line, float autoAdvanceDelay)
    {
        SetSpeaker(line.speaker);

        bodyText.text = line.body;
        bodyText.ForceMeshUpdate();
        int total = bodyText.textInfo.characterCount;
        bodyText.maxVisibleCharacters = 0;
        nextIndicator.SetActive(false);

        nextClicked = false;
        float shown = 0f;
        int revealed = 0;
        while (shown < total)
        {
            if (ConsumeNext(out _)) break;
            shown += charsPerSecond * Time.unscaledDeltaTime;
            int visible = Mathf.Min((int)shown, total);
            bodyText.maxVisibleCharacters = visible;
            while (revealed < visible)
            {
                char character = bodyText.textInfo.characterInfo[revealed++].character;
                if (char.IsLetterOrDigit(character))
                    SHELLSoundAuto.PlayDialogueCharacter();
            }
            yield return null;
        }
        bodyText.maxVisibleCharacters = total;
        yield return null;

        nextClicked = false;
        nextIndicator.SetActive(true);
        float autoAdvanceAt = autoAdvanceDelay >= 0f
            ? Time.unscaledTime + autoAdvanceDelay
            : float.PositiveInfinity;
        bool advanceRequested;
        bool advancedWithSpace;
        while (!(advanceRequested = ConsumeNext(out advancedWithSpace)) && Time.unscaledTime < autoAdvanceAt)
        {
            yield return null;
        }
        nextIndicator.SetActive(false);
        if (advanceRequested && !advancedWithSpace)
            SHELLSoundAuto.PlayDialogueAdvance();
        yield return null;
    }

    bool ConsumeNext(out bool pressedSpace)
    {
        var kb = Keyboard.current;
        pressedSpace = kb != null && kb.spaceKey.wasPressedThisFrame;
        bool pressed = pressedSpace || (kb != null && kb.enterKey.wasPressedThisFrame) || nextClicked;
        nextClicked = false;
        return pressed;
    }

    void SetBlocking(bool block)
    {
        canvasGroup.blocksRaycasts = block;
        canvasGroup.interactable = block;
    }
    void OnDisable()
    {
        if (IsOpen && pauseGame) Pause(false);
        ReleasePlayerInput();
    }
}
