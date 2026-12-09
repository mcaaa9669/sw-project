
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SoulWorldController : MonoBehaviour
{
    [SerializeField] private GameHUD gameHUD;
    [SerializeField] private float maxSoulTime = 5f;
    [SerializeField, Min(1)]
    private int maxDeaths = 5;
    
    private void Start()
    {
        if (gameHUD == null)
        {
            foreach (var hud in FindObjectsByType<GameHUD>(FindObjectsSortMode.None))
            {
                if (hud.gameObject.scene != gameObject.scene)
                    continue;

                gameHUD = hud;
                break;
            }
        }

        UpdateDeathDisplay();
    }

    private void UpdateDeathDisplay()
    {
        if (gameHUD != null)
            gameHUD.SetDeathCount(HasSectionDeathLimit ? sectionDeaths : deathCount,
                HasSectionDeathLimit ? sectionDeathLimit : maxDeaths);
    }

    public event Action OnSoulWorldEntered;
    public event Action OnReturnRequested;

    private float stageTimeOverride;
    private float activeDuration;
    private float remainingTime;
    private bool isSoulWorld = false;
    private int deathCount = 0;

    public bool IsSoulWorld => isSoulWorld;
    public int DeathCount => deathCount;
    public bool HasSectionDeathLimit => sectionDeathLimit > 0;
    public bool NextDeathExceedsLimit => HasSectionDeathLimit && sectionDeaths >= sectionDeathLimit;
    public bool IsGameOverPending => gameOverPending;

    private int sectionDeathLimit;
    private int sectionDeaths;
    private string limitedSection;
    private bool gameOverPending;

    public void SetSectionDeathLimit(string section, int limit)
    {
        bool enteringNewSection = limitedSection != section;
        limitedSection = section;
        sectionDeathLimit = limit;
        if (enteringNewSection)
        {
            sectionDeaths = 0;
            deathCount = 0;
        }
        UpdateDeathDisplay();
    }

    private float StageDuration => stageTimeOverride > 0f ? stageTimeOverride : maxSoulTime;

    public void SetStageTimeOverride(float seconds)
    {
        stageTimeOverride = seconds;

        if (!isSoulWorld || activeDuration == StageDuration)
            return;

        float elapsed = activeDuration - remainingTime;
        activeDuration = StageDuration;
        remainingTime = Mathf.Max(0f, activeDuration - elapsed);
        if (gameHUD != null)
            gameHUD.SetSoulTime(remainingTime, activeDuration);
    }

    // 사망 신호 수신
    public void HandlePlayerDeath()
    {
        // 영혼세계에서 중복 신호 무시
        if (isSoulWorld)
            return;

        RegisterDeath();
        if (!gameOverPending)
            EnterSoulWorld();
    }

    public void RegisterDeath()
    {
        if (gameOverPending)
            return;

        deathCount++;
        if (HasSectionDeathLimit)
            sectionDeaths++;
        UpdateDeathDisplay();

        if (!HasSectionDeathLimit || sectionDeaths <= sectionDeathLimit)
            return;

        gameOverPending = true;
        GameOverScreen.SetRetryTarget(gameObject.scene.name, limitedSection);
        StartCoroutine(TransitionToGameOver());
    }

    private IEnumerator TransitionToGameOver()
    {
        CanvasGroup overlay = UIFade.CreateBlackOverlay(0f);
        yield return new WaitForSecondsRealtime(0.22f);
        yield return UIFade.Fade(overlay, 0f, 1f, 0.68f);
        Time.timeScale = 1f;
        yield return SceneManager.LoadSceneAsync("GameOver");
    }

    // 영혼세계 진입 및 타이머 시작
    public void EnterSoulWorld()
    {
        if (isSoulWorld)
            return;

        isSoulWorld = true;
        activeDuration = StageDuration;
        remainingTime = activeDuration;

        if (gameHUD != null)
        {
            gameHUD.SetSoulTime(remainingTime, activeDuration);
            gameHUD.ShowSoulTimer(true);
        }

        OnSoulWorldEntered?.Invoke();
    }

    private void Update()
    {
        // 일시정지 중이나 대사창이 열려 있는 동안에는 타이머와 E키 복귀를 멈춤
        // (대사창의 Pause Game을 꺼 둔 씬에서도 대사를 읽는 동안 영혼 시간이 줄지 않게)
        if (!isSoulWorld || Time.timeScale == 0f || IsDialogueOpen())
            return;

        // 남은 시간 감소
        remainingTime = Mathf.Max(
            0f,
            remainingTime - Time.deltaTime
        );

        // 게이지 갱신
        if (gameHUD != null)
            gameHUD.SetSoulTime(remainingTime, activeDuration);

        // E키로 조기 복귀
        bool pressedE =
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame;

        // 시간 종료 또는 E키 입력
        if (remainingTime <= 0f || pressedE)
        {
            RequestReturn();
        }
    }

    private DialogueBox dialogueBox;
    private bool dialogueBoxSearched;

    private bool IsDialogueOpen()
    {
        if (!dialogueBoxSearched)
        {
            dialogueBoxSearched = true;
            foreach (var box in FindObjectsByType<DialogueBox>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (box.gameObject.scene != gameObject.scene)
                    continue;

                dialogueBox = box;
                break;
            }
        }
        return dialogueBox != null && dialogueBox.IsOpen;
    }

    // 현실세계 복귀 요청
    public void RequestReturn()
    {
        if (!isSoulWorld)
            return;

        isSoulWorld = false;

        if (gameHUD != null)
            gameHUD.ShowSoulTimer(false);

        OnReturnRequested?.Invoke();
    }

    // 스테이지 재시작 시 초기화
    // 스테이지 재시작 시 초기화
    public void ResetDeathCount()
    {
        deathCount = 0;
        UpdateDeathDisplay();
    }

    
}
