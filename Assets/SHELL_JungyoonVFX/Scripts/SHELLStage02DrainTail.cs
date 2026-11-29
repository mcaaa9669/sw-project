using UnityEngine;

internal sealed class SHELLStage02DrainTail : MonoBehaviour
{
    private const float Duration = 0.19f;
    private AudioSource tail;
    private float startVolume;
    private float age;

    internal void FadeFrom(AudioSource loop)
    {
        tail = gameObject.AddComponent<AudioSource>();
        tail.playOnAwake = false;
        tail.loop = true;
        tail.clip = loop.clip;
        startVolume = loop.volume;
        tail.volume = startVolume;
        tail.Play();
        tail.timeSamples = loop.timeSamples;
    }

    private void Update()
    {
        age += Time.unscaledDeltaTime;
        tail.volume = startVolume * (1f - Mathf.Clamp01(age / Duration));
        if (age >= Duration)
        {
            tail.Stop();
            Destroy(this);
        }
    }
}
