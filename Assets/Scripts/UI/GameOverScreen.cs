using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameOverScreen : MonoBehaviour
{
    [SerializeField] private Button retryButton;
    [SerializeField] private Button titleButton;

    private static string retryScene;
    private static string retrySection;
    private static bool revealAfterTransition;
    private bool loading;

    public static void SetRetryTarget(string scene, string section)
    {
        retryScene = scene;
        retrySection = section;
        revealAfterTransition = true;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        SHELLSoundAuto.PlayFail();
        retryButton.onClick.AddListener(Retry);
        titleButton.onClick.AddListener(ReturnToTitle);

        if (revealAfterTransition)
        {
            revealAfterTransition = false;
            StartCoroutine(RevealScreen());
        }
    }

    private IEnumerator RevealScreen()
    {
        CanvasGroup overlay = UIFade.CreateBlackOverlay(1f);
        yield return UIFade.Fade(overlay, 1f, 0f, 0.32f);
        overlay.blocksRaycasts = false;
        Destroy(overlay.gameObject);
    }

    private void Retry()
    {
        if (loading)
            return;

        string scene = retryScene ?? SaveSession.FirstStage;
        SaveSession.PrepareStageEntry(scene, retrySection ?? "1-2");
        OpenScene(scene);
    }

    private void ReturnToTitle() => OpenScene("Title");

    private void OpenScene(string scene)
    {
        if (loading)
            return;

        loading = true;
        SHELLSoundAuto.PlayMenuClick();
        SceneManager.LoadScene(scene);
    }
}
