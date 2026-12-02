using UnityEngine;

internal static class ShellAudioSettings
{
    const string MusicKey = "Shell.MusicVolume";
    const string EffectsKey = "Shell.EffectsVolume";

    public static float Music { get; private set; }
    public static float Effects { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Load()
    {
        Music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
        Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1f));
    }

    public static void SetMusic(float volume)
    {
        Music = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MusicKey, Music);
    }

    public static void SetEffects(float volume)
    {
        Effects = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(EffectsKey, Effects);
    }
}
