// SHELL sound effects: additive runtime integration.
// Does not modify shared scenes, prefabs, or existing gameplay scripts.
// Unity 6.3 LTS (6000.3). Reads existing buttons, player and wall state.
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

    private PlayerController player;
    private Rigidbody2D playerBody;
    private Animator playerAnimator;
    private PoisonSwim playerPoison;
    private SoulWorldController soulController;

    private readonly HashSet<int> boundWeightButtons = new HashSet<int>();
    private readonly HashSet<int> boundPressureButtons = new HashSet<int>();

    private bool playerInitialized;
    private bool previousGrounded;
    private int previousDeaths;
    private bool failPlayed;
    private int lastWallSoundFrame = -1;
    private float nextScanAt;

    // Read from the HUD/SoulWorldController of the supplied project (Deaths: 0 / 5).
    // This is a temporary threshold cue; it is not an authoritative game-over event.
    private const int DeathLimitCue = 5;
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
            "02_jump", "03_death",
            "04_soul_transition", "06_stage_fail",
            "07_button_toggle", "08_button_pressure", "09_wall_vanish",
            MenuConfirmClip, "dialogue_pop_round",
            "corpse_spawn"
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

    private void UpdateStageMusic(Scene scene)
    {
        if (scene.name != "Stage01")
        {
            if (stageMusic != null)
                stageMusic.Stop();
            return;
        }

        if (stageMusic == null)
        {
            AudioClip clip = Resources.Load<AudioClip>("SHELL_SFX/stage01_forest_light_step");
            if (clip == null)
                return;

            stageMusic = gameObject.AddComponent<AudioSource>();
            stageMusic.clip = clip;
            stageMusic.playOnAwake = false;
            stageMusic.spatialBlend = 0f;
            stageMusic.loop = true;
            stageMusic.volume = 0.29f;
        }

        if (!stageMusic.isPlaying)
            stageMusic.Play();
    }

    private void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            UpdateStageMusic(scene);
        boundWeightButtons.Clear();
        boundPressureButtons.Clear();
        player = null;
        soulController = null;
        playerInitialized = false;
        failPlayed = false;
        previousDeaths = 0;
        nextScanAt = 0f;
        ScanScene(true);
    }

    private void ScanScene(bool force)
    {
        if (!force && Time.unscaledTime < nextScanAt) return;
        nextScanAt = Time.unscaledTime + 0.80f;

        if (player == null)
        {
            PlayerController found = FindFirstObjectByType<PlayerController>();
            if (found != null)
            {
                player = found;
                playerBody = player.GetComponent<Rigidbody2D>();
                playerAnimator = player.GetComponentInChildren<Animator>();
                playerPoison = player.GetComponent<PoisonSwim>();
                playerInitialized = false;
            }
        }

        if (soulController == null)
        {
            soulController = FindFirstObjectByType<SoulWorldController>();
            if (soulController != null)
            {
                previousDeaths = soulController.DeathCount;
                failPlayed = previousDeaths >= DeathLimitCue;
            }
        }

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
        ScanScene(false);
        if (Time.timeScale <= 0f) return;
        UpdatePlayerSounds();
        UpdateFailureCue();
    }

    private void UpdatePlayerSounds()
    {
        if (player == null || playerBody == null) return;
        bool inPoison = playerPoison != null && playerPoison.IsSwimming;
        bool grounded = false;
        if (playerAnimator != null)
            grounded = playerAnimator.GetBool("IsGrounded");
        else
            grounded = Mathf.Abs(playerBody.linearVelocity.y) < 0.08f;

        if (!playerInitialized)
        {
            previousGrounded = grounded;
            playerInitialized = true;
            return;
        }

        if (previousGrounded && !grounded && playerBody.linearVelocity.y > 0.65f && !player.IsDead && !inPoison)
            Play("02_jump", 0.38f);

        previousGrounded = grounded;
    }

    private void UpdateFailureCue()
    {
        if (soulController == null) return;
        int deaths = soulController.DeathCount;
        if (deaths >= DeathLimitCue && previousDeaths < DeathLimitCue && !failPlayed)
        {
            // The supplied project has a counter but no definitive game-over event.
            // Cue at 5 deaths as a preview, not a guaranteed "failed stage" rule.
            Play("06_stage_fail", 0.88f);
            failPlayed = true;
        }
        if (deaths == 0 && previousDeaths != 0)
            failPlayed = false;
        previousDeaths = deaths;
    }

    private void Play(string key, float strength)
    {
        if (audioSource != null && clips.TryGetValue(key, out AudioClip clip) && clip != null)
            audioSource.PlayOneShot(clip, strength);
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
    public static void PlayDeath() { if (instance != null) instance.Play("03_death", 0.80f); }
    public static void PlaySoulTransition() { if (instance != null) instance.Play("04_soul_transition", 0.65f); }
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
