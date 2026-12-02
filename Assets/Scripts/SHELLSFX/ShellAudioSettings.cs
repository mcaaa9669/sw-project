using UnityEngine;

internal static class ShellAudioSettings
{
    const string MusicKey = "Shell.MusicVolume";
    const string EffectsKey = "Shell.EffectsVolume";

    public static float Music { get; private set; }
    // Baseline mix gain applies to every effect, including saved 100% settings.
    const float EffectsBaseGain = 0.65f;
    public static float EffectsVolume { get; private set; }
    public static float Effects => EffectsVolume * EffectsBaseGain;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Load()
    {
        Music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
        EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1f));
    }

    public static void SetMusic(float volume)
    {
        Music = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MusicKey, Music);
    }

    public static void SetEffects(float volume)
    {
        EffectsVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(EffectsKey, EffectsVolume);
    }
}
