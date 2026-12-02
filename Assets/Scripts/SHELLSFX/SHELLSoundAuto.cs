// SHELL sound effects: additive runtime integration.
// Does not modify shared scenes, prefabs, or existing gameplay scripts.
// Unity 6.3 LTS (6000.3). Wires device events and plays gameplay cues.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(9000)]
public sealed class SHELLSoundAuto : MonoBehaviour
{
    private static SHELLSoundAuto instance;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private AudioSource audioSource;
    private AudioSource stageMusic;
    private float stageMusicGain;

    private readonly HashSet<int> boundWeightButtons = new HashSet<int>();
    private readonly HashSet<int> boundPressureButtons = new HashSet<int>();

    private int lastWallSoundFrame = -1;
    private float nextScanAt;

    // Read from the HUD/SoulWorldController of the supplied project (Deaths: 0 / 5).
    // This is a temporary threshold cue; it is not an authoritative game-over event.
    private const string MenuConfirmClip = "SHELL_Menu_Confirm";
    private const string IcicleHitClip = "stage02_icicle_hit";
    private const string LaserSelectClip = "stage02_laser_select";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateRuntimeAudio()
    {
        if (instance != null) return;
        GameObject host = new GameObject("SHELL SFX (runtime only)");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<SHELLSoundAuto>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.dopplerLevel = 0f;
        audioSource.volume = 0.65f;

        string[] clipNames = {
            "02_jump", "03_death", "stage02_poison_enter", "respawn_jump_soft", "stage02_respawn_restore",
            "04_soul_transition", "06_stage_fail",
            "07_button_toggle", "08_button_pressure", "09_wall_vanish",
            MenuConfirmClip, "dialogue_pop_round",
            "corpse_spawn",
            // Stage02 cues used by SHELLStage02Feedback and SHELLJungyoonVFXRuntime.
            "stage02_icicle_hit", "stage02_laser_select",
            "stage02_platform_start", "stage02_platform_stop",
            "stage02_rock_start", "stage02_rock_drive", "stage02_rock_rattle",
            "stage02_drain_loop", "stage02_drain_finish",
            "stage02_wall_open", "stage02_wall_close"
        };
        foreach (string name in clipNames)
        {
            string resourcePath = name == "corpse_spawn"
                ? "SHELL_JungyoonVFX/" + name
                : "SHELL_SFX/" + name;
            AudioClip clip = Resources.Load<AudioClip>(resourcePath);
            if (clip == null)
                Debug.LogWarning("[SHELL SFX] Missing audio resource: " + resourcePath);
            else
                clips[name] = clip;
        }
    }

    private void OnEnable() { SceneManager.sceneLoaded += SceneLoaded; }
    private void OnDisable() { SceneManager.sceneLoaded -= SceneLoaded; }
    private void Start()
    {
        UpdateStageMusic(SceneManager.GetActiveScene());
        ScanScene(true);
    }

    internal static bool UsesStage01Audio(Scene scene) =>
        scene.name is "Stage01" or "Stage01_tmp_sh";

    internal static bool UsesPoisonAndRespawnSounds(Scene scene) =>
        scene.name == "Stage02" || UsesStage01Audio(scene);

    private void UpdateStageMusic(Scene scene)
    {
        var (clipName, gain) = scene.name switch
        {
            "Stage02" => ("stage02_bright_cavern", 0.52f),
            _ when UsesStage01Audio(scene) => ("stage01_forest_light_step", 0.80f),
            _ => (null, 0f)
        };

        if (clipName == null)
        {
            if (stageMusic != null)
                stageMusic.Stop();
            return;
        }

        if (stageMusic == null || stageMusic.clip == null || stageMusic.clip.name != clipName)
        {
            AudioClip clip = Resources.Load<AudioClip>("SHELL_SFX/" + clipName);
            if (clip == null)
            {
                if (stageMusic != null)
                    stageMusic.Stop();
                Debug.LogWarning("[SHELL Music] Missing audio resource: " + clipName);
                return;
            }

            if (stageMusic == null)
            {
                stageMusic = gameObject.AddComponent<AudioSource>();
                stageMusic.playOnAwake = false;
                stageMusic.spatialBlend = 0f;
                stageMusic.loop = true;
            }
            else
            {
                stageMusic.Stop();
            }

            stageMusic.clip = clip;
        }

        stageMusicGain = gain;
        stageMusic.volume = stageMusicGain * ShellAudioSettings.Music;
        if (!stageMusic.isPlaying)
            stageMusic.Play();
    }

    private void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            UpdateStageMusic(scene);
        boundWeightButtons.Clear();
        boundPressureButtons.Clear();
        nextScanAt = 0f;
        ScanScene(true);
    }

    private void ScanScene(bool force)
    {
        if (!force && Time.unscaledTime < nextScanAt) return;
        nextScanAt = Time.unscaledTime + 0.80f;

        foreach (WeightButton button in FindObjectsByType<WeightButton>(FindObjectsSortMode.None))
        {
            int id = button.GetInstanceID();
            if (!boundWeightButtons.Contains(id) && button.onPressed != null)
            {
                button.onPressed.AddListener(() => Play("08_button_pressure", 0.68f));
                boundWeightButtons.Add(id);
            }
        }
        foreach (PressureButton button in FindObjectsByType<PressureButton>(FindObjectsSortMode.None))
        {
            int id = button.GetInstanceID();
            if (!boundPressureButtons.Contains(id) && button.onPressed != null)
            {
                button.onPressed.AddListener(() => Play("07_button_toggle", 0.72f));
                boundPressureButtons.Add(id);
            }
        }
    }

    private void Update()
    {
        if (stageMusic != null)
            stageMusic.volume = stageMusicGain * ShellAudioSettings.Music;
        ScanScene(false);
    }

    public static void PlayJump(bool spiritJump = false)
    {
        if (instance != null)
            instance.Play("02_jump", spiritJump ? 0.55f : 0.38f);
    }

    private void Play(string key, float strength)
    {
        if (audioSource != null && clips.TryGetValue(key, out AudioClip clip) && clip != null)
            audioSource.PlayOneShot(clip, strength * ShellAudioSettings.Effects);
    }

    public static void PlayMenuClick()
    {
        if (instance != null)
            instance.Play(MenuConfirmClip, 0.9f);
    }

    public static void PlayDialogueCharacter()
    {
        if (instance != null)
            instance.Play("dialogue_pop_round", 0.65f);
    }

    public static void PlayDialogueAdvance()
    {
        if (instance != null)
            instance.Play(MenuConfirmClip, 0.45f);
    }

    public static void PlayCorpseSpawn()
    {
        if (instance != null)
            instance.Play("corpse_spawn", 0.68f);
    }

    internal static AudioClip GetStage02Clip(string key) =>
        instance != null && instance.clips.TryGetValue(key, out AudioClip clip) ? clip : null;

    internal static void PlayStage02Cue(string key, float volume)
    {
        if (instance != null) instance.Play(key, volume);
    }

    public static void PlayIcicleHit() { if (instance != null) instance.Play(IcicleHitClip, 0.5f); }
    public static void PlayLaserSelection() { if (instance != null) instance.Play(LaserSelectClip, 0.48f); }
    public static void PlayRespawn(Scene scene = default)
    {
        if (instance != null)
            instance.Play(UsesPoisonAndRespawnSounds(scene) ? "stage02_respawn_restore" : "respawn_jump_soft", 0.65f);
    }
    public static void PlayPoisonEnter() { if (instance != null) instance.Play("stage02_poison_enter", 0.65f); }
    public static void PlayDeath() { if (instance != null) instance.Play("03_death", 0.80f); }
    public static void PlaySoulTransition() { if (instance != null) instance.Play("04_soul_transition", 0.65f); }
    internal static bool MuteTestStage01DeviceSounds(Component device) =>
        device.gameObject.scene.name is "Stage01_tmp_sh" or "Stage01_test_sh";

    public static void PlayWallVanish()
    {
        if (instance == null || instance.lastWallSoundFrame == Time.frameCount)
            return;

        instance.lastWallSoundFrame = Time.frameCount;
        instance.Play("09_wall_vanish", 0.70f);
    }

    public static float MenuClickDuration =>
        instance != null && instance.clips.TryGetValue(MenuConfirmClip, out AudioClip clip)
            ? clip.length
            : 0f;

    // Explicit cues for later, if the team implements dedicated win/lose events.
    public static void PlayFail() { if (instance != null) instance.Play("06_stage_fail", 0.88f); }
}
