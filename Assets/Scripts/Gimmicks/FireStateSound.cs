using UnityEngine;

// Clips belong to each flame; the watcher can still play its OFF cue after deactivation.
public sealed class FireStateSound : MonoBehaviour
{
    [SerializeField] AudioClip onSound;
    [SerializeField] AudioClip offSound;
    [SerializeField, Range(0f, 1f)] float volume = 0.8f;
    internal AudioClip ClipFor(bool active) => active ? onSound : offSound;
    internal float Volume => volume;
}
