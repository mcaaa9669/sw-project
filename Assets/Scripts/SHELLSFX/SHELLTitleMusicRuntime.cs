// SHELL title-screen music (additive; no changes to existing stage music/SFX).
// Track: SHELL — Between Worlds (original theme, 2026).
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(9500)]
public sealed class SHELLTitleMusicRuntime : MonoBehaviour
{
    const string ClipPath = "SHELL_TitleMusic/MagicPuzzle_InGame1";
    const string MusicPrefKey = "Shell.MusicVolume";
    // Intentionally below the Stage01/02 BGM gains: leave room for UI clicks.
    const float MenuMusicGain = 0.26f;
    const float FadeInSeconds = 0.80f;
    const float FadeOutSeconds = 0.45f;

    static SHELLTitleMusicRuntime instance;
    AudioSource music;
    bool missingLogged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearStaticState() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InstallAtRuntime()
    {
        if (instance != null) return;
        var host = new GameObject("SHELL Title Music (runtime)");
        DontDestroyOnLoad(host);
        host.AddComponent<SHELLTitleMusicRuntime>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.spatialBlend = 0f;
        music.dopplerLevel = 0f;
        music.priority = 75;
        music.volume = 0f;
    }

    void Update()
    {
        if (music == null) return;
        bool onTitle = SceneManager.GetActiveScene().name == "Title";
        if (onTitle && music.clip == null && !missingLogged)
        {
            var clip = Resources.Load<AudioClip>(ClipPath);
            if (clip == null)
            {
                missingLogged = true;
                Debug.LogWarning("[SHELL Title Music] Music missing: Resources/" + ClipPath);
            }
            else
            {
                music.clip = clip;
                music.Play();
            }
        }
        else if (onTitle && music.clip != null && !music.isPlaying)
        {
            music.Play();
        }

        // The game's existing settings menu stores this same key.
        float target = onTitle ? MenuMusicGain * Mathf.Clamp01(PlayerPrefs.GetFloat(MusicPrefKey, 1f)) : 0f;
        float seconds = onTitle ? FadeInSeconds : FadeOutSeconds;
        float step = MenuMusicGain * Time.unscaledDeltaTime / seconds;
        music.volume = Mathf.MoveTowards(music.volume, target, step);

        if (!onTitle && music.clip != null && music.volume <= 0.0001f)
        {
            music.Stop();
            var oldClip = music.clip;
            music.clip = null; // Free the title-only stream after menu exit.
            Resources.UnloadAsset(oldClip);
        }
    }
}
