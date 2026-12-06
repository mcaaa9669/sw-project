using UnityEngine;

[DisallowMultipleComponent]
public sealed class SHELLStage02EnergyTrace : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] sparks;

    private Vector3 origin;
    private Vector3 destination;
    private Component anchor;
    private Color primary;
    private Color secondary;
    private bool beam;
    private float elapsed;
    private float travelTime;
    private bool arrived;

    internal void Begin(Vector3 source, Vector3 end, Component target, Color color, Color accent, bool followsBeam)
    {
        origin = source;
        destination = end;
        anchor = target;
        primary = color;
        secondary = accent;
        beam = followsBeam;
        travelTime = beam ? 0.24f : Mathf.Clamp(Vector3.Distance(source, end) / 23f, 0.21f, 0.46f);
        Draw(0f);
    }

    private void LateUpdate()
    {
        elapsed += Time.deltaTime;
        if (anchor != null)
            destination = SHELLStage02Signals.Socket(anchor);

        float phase = (elapsed - (beam ? 0.07f : 0.045f)) / travelTime;
        if (phase >= 1f && !arrived)
        {
            arrived = true;
            SHELLStage02Feedback.Burst(this, "SignalArrival", destination, beam ? 0.44f : 0.52f, primary);
        }

        if (phase > 1.24f)
        {
            Destroy(gameObject);
            return;
        }
        Draw(phase);
    }

    private void Draw(float phase)
    {
        Vector2 axis = ((Vector2)(destination - origin)).normalized;
        Vector3 across = new(-axis.y, axis.x);
        for (int i = 0; i < sparks.Length; i++)
        {
            SpriteRenderer spark = sparks[i];
            int strand = i % 2;
            int link = i / 2;
            float progress = phase - link * (beam ? 0.055f : 0.039f) - strand * 0.085f;
            bool charging = phase < 0f && link <= 1;
            spark.enabled = charging || (progress >= 0f && progress <= 1f);
            if (!spark.enabled)
                continue;

            float size = (link == 0 ? 1.08f : 0.48f) - link * 0.019f;
            Color color = link % 3 == 0 ? secondary : primary;
            color.a = Mathf.Clamp01(1f - link * 0.09f - strand * 0.17f);
            float wave = Mathf.Sin(progress * 31f + link * 0.65f) *
                (strand == 0 ? 0.08f : -0.14f) * (beam ? 0.75f : 1f);

            if (charging)
            {
                wave = (strand == 0 ? -1f : 1f) * (0.07f + elapsed * 0.85f);
                size *= 0.68f;
                color.a *= 0.72f;
            }
            else
            {
                // Gentle entry/exit for Stage02 signal sparks: no extra objects or draw calls.
                float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / 0.15f));
                float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - progress) / 0.22f));
                color.a *= fadeIn * fadeOut;
                // A small size envelope keeps the signal readable without a harsh pop.
                size *= 0.78f + 0.22f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress));
            }

            spark.color = color;
            spark.transform.position = Vector3.Lerp(origin, destination, progress) + across * wave;
            spark.transform.localScale = Vector3.one * size;
        }
    }
}