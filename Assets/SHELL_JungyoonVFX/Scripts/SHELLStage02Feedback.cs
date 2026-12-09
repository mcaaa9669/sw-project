using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SHELLStage02Feedback
{
    public const string RockDrive = "stage02_rock_drive";
    private const string DrainLoop = "stage02_drain_loop";

    private static readonly Dictionary<string, GameObject> prefabs = new();

    public static bool AppliesTo(Component source) => source.gameObject.scene.name == "Stage02";

    public static void PlatformCharge(MovingPlatform platform, bool rock)
    {
        if (platform.SuppressMotionVisualEffects) return;
        Color tint = rock ? new Color(1f, 0.64f, 0.34f) : new Color(0.51f, 0.91f, 1f);
        GameObject glow = Burst(platform, "MotionCharge", Edge(platform, false), rock ? 0.9f : 0.74f, tint);
        if (glow != null)
            glow.transform.SetParent(platform.transform, true);
    }

    public static void PlatformMotion(MovingPlatform platform, bool starting, bool rock)
    {
        if (!AppliesTo(platform)) return;
        Vector3 edge = Edge(platform, false);
        string effect = rock && starting ? "RockPulse" : starting ? "MotionStart" : "MotionStop";
        string sound = rock && starting ? "stage02_rock_start" : starting ? "stage02_platform_start" : "stage02_platform_stop";
        Vector2 direction = platform.FeedbackDirection;
        float tilt = Mathf.Clamp(direction.x * (starting ? -16f : 16f), -16f, 16f);
        Color? tint = rock && !starting ? new Color(1f, 0.66f, 0.38f) : null;
        bool flip = starting ? direction.y < -0.4f : direction.y > 0.4f;
        if (!platform.SuppressMotionVisualEffects)
            Burst(platform, effect, edge, rock ? 0.9f : 0.74f, tint, flip, tilt);
        bool customStartSound = starting && rock &&
            platform.TryGetComponent(out RockPlatform lift) && lift.HasActivationSound;
        if (!platform.MuteMotionSound && !customStartSound)
            Cue(sound, edge, rock ? 0.42f : 0.38f);
    }

    public static void RockRattle(RockPlatform rock)
    {
        if (!AppliesTo(rock)) return;
        Vector3 edge = Edge(rock, false);
        if (!rock.TryGetComponent(out MovingPlatform platform) || !platform.SuppressMotionVisualEffects)
            Burst(rock, "RockPulse", edge, 0.50f);
        if (!rock.TryPlayBlockedSound())
            Cue("stage02_rock_rattle", edge, 0.34f);
    }

    public static void PlayLeverSound(Lever lever, bool on)
    {
        if (!AppliesTo(lever)) return;
        if (on) SHELLSFX8.PlayLeverOn();
        else SHELLSFX8.PlayLeverOff();
    }

    public static void WallMotion(SinkingWall wall, bool closing, bool movingUp)
    {
        // Both directions produce debris at the slot, even while the wall is hidden.
        bool top = movingUp != closing;
        Vector3 edge = Edge(wall, top);
        edge.y += wall.ClosedPosition.y - wall.transform.position.y + (top ? -0.11f : 0.11f);
        Color tint = closing ? new Color(0.76f, 0.86f, 1f) : new Color(1f, 0.84f, 0.63f);
        Burst(wall, "WallScrape", edge, 0.84f, tint, movingUp);
        Cue(closing ? "stage02_wall_close" : "stage02_wall_open", edge, 0.42f);
    }

    public static void DrainBubbles(PoisonLower drain, Vector3 position)
    {
        Burst(drain, "DrainBubbles", position, 0.58f);
    }

    public static void SpiritReveal(SpiritOnlyRock rock)
    {
        if (!AppliesTo(rock)) return;
        Vector3 center = rock.transform.position;
        if (rock.GetComponentInChildren<Renderer>() is Renderer visual)
            center = visual.bounds.center;
        Burst(rock, "SpiritReveal", center, 0.76f);
    }

    public static bool SoulShift(PlayerController player, bool entering)
    {
        if (!AppliesTo(player)) return false;
        Color tint = entering ? new Color(0.87f, 0.68f, 1f) : new Color(0.62f, 0.98f, 1f);
        GameObject wave = Burst(player, "SoulWave", player.transform.position, 1.06f, tint, !entering);
        if (entering)
        {
            foreach (Lever lever in Object.FindObjectsByType<Lever>(FindObjectsSortMode.None))
            {
                if (lever.gameObject.scene != player.gameObject.scene ||
                    !lever.TryGetComponent(out WorldObject visibility) ||
                    visibility.Visible != WorldObject.VisibleIn.SpiritOnly)
                    continue;

                Renderer plate = lever.GetComponentInChildren<Renderer>();
                Burst(lever, "SpiritReveal", plate != null ? plate.bounds.center : lever.transform.position, 0.60f);
            }
        }
        return wave != null;
    }

    public static void DrainFinished(PoisonLower drain, Vector3 position, AudioSource loop, bool playSound = true)
    {
        GameObject finish = drain.SuppressVisualEffects ? null : Burst(drain, "DrainFinish", position, 0.79f);
        if (finish != null && loop != null && loop.isPlaying && loop.clip != null)
            finish.AddComponent<SHELLStage02DrainTail>().FadeFrom(loop);
        if (playSound) Cue("stage02_drain_finish", position, 0.29f);
    }

    public static void UpdateDrainLoop(PoisonLower drain, ref AudioSource source, Vector3 position, bool running)
    {
        float volume = running ? CameraGain(position) * 0.19f * ShellAudioSettings.Effects : 0f;
        if (volume <= 0f)
        {
            if (source != null && source.isPlaying)
                source.Stop();
            return;
        }

        if (source == null)
        {
            AudioClip clip = SHELLSoundAuto.GetStage02Clip(DrainLoop);
            if (clip == null) return;
            source = drain.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.clip = clip;
        }

        source.volume = volume;
        if (!source.isPlaying)
            source.Play();
    }

    public static float CameraGain(Vector3 position)
    {
        Camera camera = Camera.main;
        if (camera == null) return 1f;
        Vector3 view = camera.WorldToViewportPoint(position);
        if (view.z < 0f) return 0f;
        float outside = Mathf.Max(0f, Mathf.Max(Mathf.Max(-view.x, view.x - 1f), Mathf.Max(-view.y, view.y - 1f)));
        return 1f - Mathf.Clamp01(outside / 0.18f);
    }

    private static Vector3 Edge(Component owner, bool top)
    {
        Renderer visual = owner.GetComponentInChildren<Renderer>();
        if (visual == null)
            return owner.transform.position;
        Bounds bounds = visual.bounds;
        Vector3 center = bounds.center;
        center.y = top ? bounds.max.y : bounds.min.y;
        return center;
    }

    private static void Cue(string key, Vector3 position, float volume)
    {
        float gain = CameraGain(position);
        if (gain > 0f)
            SHELLSoundAuto.PlayStage02Cue(key, volume * gain);
    }

    internal static GameObject Burst(Component owner, string name, Vector3 position, float scale,
        Color? tint = null, bool flip = false, float angle = 0f)
    {
        if (!prefabs.TryGetValue(name, out GameObject prefab) || prefab == null)
        {
            prefab = Resources.Load<GameObject>("SHELL_JungyoonVFX/FX_Stage02" + name);
            prefabs[name] = prefab;
        }

        if (prefab == null || !prefab.activeSelf ||
            !prefab.TryGetComponent(out SHELLVFXFramePlayer player) || !player.CanPlay)
            return null;

        GameObject effect = Object.Instantiate(prefab, position, Quaternion.Euler(0f, 0f, angle));
        if (effect.scene != owner.gameObject.scene)
            SceneManager.MoveGameObjectToScene(effect, owner.gameObject.scene);
        effect.transform.localScale = new Vector3(scale, scale, 1f);
        if (effect.TryGetComponent(out SpriteRenderer visual))
        {
            if (tint.HasValue) visual.color *= tint.Value;
            visual.flipY = flip;
        }
        return effect;
    }
}
