// SHELL SFX5 - runtime-only automatic event wiring (25 Nov 2026).
// Only this new file is required. No changes to scenes, prefabs or gameplay scripts.
// Uses the installed SHELLSFX8 audio helper.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(100)]
public sealed class SHELLSFX5AutoWiring : MonoBehaviour
{
    private static SHELLSFX5AutoWiring instance;
    private readonly List<Lever> levers = new List<Lever>();
    private readonly Dictionary<Lever, bool> leverStates = new Dictionary<Lever, bool>();
    private readonly List<MovingPlatform> platforms = new List<MovingPlatform>();
    private readonly Dictionary<MovingPlatform, AudioSource> platformSources = new Dictionary<MovingPlatform, AudioSource>();
    private float nextScanTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var host = new GameObject("SHELL SFX5 (runtime auto-wiring)");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<SHELLSFX5AutoWiring>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Scan();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        ClearTrackedObjects();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) ClearTrackedObjects();
        nextScanTime = 0f;
        Scan();
    }

    private void Update()
    {
        // Rescan for dynamically created UI buttons and objects, including during Pause.
        if (Time.unscaledTime >= nextScanTime)
        {
            nextScanTime = Time.unscaledTime + 0.75f;
            Scan();
        }

        // 11 ON / 12 OFF - play only on an actual Lever.IsPulled change.
        for (int i = levers.Count - 1; i >= 0; --i)
        {
            Lever lever = levers[i];
            if (lever == null) continue;
            if (!lever.isActiveAndEnabled) continue;
            bool pulled = lever.IsPulled;
            bool previous;
            if (!leverStates.TryGetValue(lever, out previous))
            {
                leverStates[lever] = pulled;
                continue;
            }
            if (pulled == previous) continue;
            leverStates[lever] = pulled;
            if (lever.UsesLocalInteractionSound) continue;
            if (SHELLStage02Feedback.AppliesTo(lever)) continue;
            if (SHELLSoundAuto.MuteTestStage01DeviceSounds(lever)) continue;
            if (pulled) SHELLSFX8.PlayLeverOn();
            else SHELLSFX8.PlayLeverOff();
        }

        // 16 Moving platform - continuous while truly moving; fade and stop when paused.
        for (int i = platforms.Count - 1; i >= 0; --i)
        {
            MovingPlatform platform = platforms[i];
            if (platform == null) continue;
            AudioSource source;
            if (!platformSources.TryGetValue(platform, out source) || source == null || source.clip == null)
                continue;

            bool moving = !platform.MuteMotionSound && platform.isActiveAndEnabled &&
                          platform.Velocity.sqrMagnitude > 0.0016f && Time.timeScale > 0f;
            float targetVolume = moving ? 0.27f : 0f;
            if (moving && SHELLStage02Feedback.AppliesTo(platform))
                targetVolume = (source.clip.name == SHELLStage02Feedback.RockDrive ? 0.22f : 0.27f) *
                    SHELLStage02Feedback.CameraGain(platform.FeedbackCenter);

            targetVolume *= ShellAudioSettings.Effects;
            if (targetVolume > 0f && !source.isPlaying) source.Play();
            source.volume = Mathf.MoveTowards(source.volume, targetVolume, Time.unscaledDeltaTime * 1.8f);
            if (targetVolume <= 0f && source.volume < 0.001f && source.isPlaying) source.Stop();
        }
    }

    internal static void SynchronizeLeverState(Lever lever)
    {
        // Silent initialization and neighboring puzzle updates are not player input.
        // Do not register unseen levers here: Scan must still add them to its list.
        if (instance != null && instance.leverStates.ContainsKey(lever))
            instance.leverStates[lever] = lever.IsPulled;
    }

    private void Scan()
    {
        foreach (Lever lever in FindObjectsByType<Lever>(FindObjectsSortMode.None))
        {
            if (leverStates.ContainsKey(lever)) continue;
            leverStates.Add(lever, lever.IsPulled);
            levers.Add(lever);
        }

        foreach (MovingPlatform platform in FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None))
        {
            if (platform.MuteMotionSound || platformSources.ContainsKey(platform)) continue;
            AudioSource source = platform.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            bool rockDrive = SHELLStage02Feedback.AppliesTo(platform) && (platform.UseRockDriveSound || platform.GetComponent<RockPlatform>() != null);
            source.clip = (rockDrive ? Resources.Load<AudioClip>("SHELL_SFX/" + SHELLStage02Feedback.RockDrive) : null)
                ?? SHELLSFX8.Clip(SHELLSFX8.PlatformMove);
            platformSources.Add(platform, source);
            platforms.Add(platform);
        }

        // Remove destroyed objects from the trackers when changing or editing scenes.
        levers.RemoveAll(item => item == null);
        platforms.RemoveAll(item => item == null);
        var deadLevers = new List<Lever>();
        foreach (Lever item in leverStates.Keys) if (item == null) deadLevers.Add(item);
        foreach (Lever item in deadLevers) leverStates.Remove(item);
        var deadPlatforms = new List<MovingPlatform>();
        foreach (MovingPlatform item in platformSources.Keys) if (item == null) deadPlatforms.Add(item);
        foreach (MovingPlatform item in deadPlatforms) platformSources.Remove(item);
    }

    private void ClearTrackedObjects()
    {
        levers.Clear();
        leverStates.Clear();
        platforms.Clear();
        platformSources.Clear();
    }
}
