using UnityEngine;

public sealed class RetractingCeilingSpikes : MonoBehaviour
{
    [SerializeField] Transform[] spikes;
    [SerializeField, Min(0f)] float retractDistance = 0.35f;
    [SerializeField, Min(0.01f)] float travelTime = 0.22f;
    [SerializeField] bool startsExtended;
    [SerializeField] bool attachShells = true;
    [SerializeField] bool hangShellsUpsideDown;
    [SerializeField] bool releaseShellsOnRetraction;
    Transform[] shellSeats;
    [SerializeField] RetractingCeilingSpikes oppositeSpikes;

    Vector3[] exposedPositions;
    SpriteRenderer[] renderers;
    int[] exposedSortingOrders;
    Collider2D[] colliders;
    bool extended;
    float extension;

    void Awake()
    {
        extended = startsExtended;
        extension = startsExtended ? 1f : 0f;
        shellSeats = new Transform[spikes.Length];
        exposedPositions = new Vector3[spikes.Length];
        renderers = new SpriteRenderer[spikes.Length];
        exposedSortingOrders = new int[spikes.Length];
        colliders = new Collider2D[spikes.Length];
        for (int i = 0; i < spikes.Length; i++)
        {
            exposedPositions[i] = spikes[i].localPosition;
            renderers[i] = spikes[i].GetComponent<SpriteRenderer>();
            exposedSortingOrders[i] = renderers[i].sortingOrder;
            colliders[i] = spikes[i].GetComponent<Collider2D>();
            if (attachShells)
            {
                var seat = new GameObject("Shell Seat").transform;
                seat.SetParent(spikes[i], false);
                seat.localPosition = Vector3.up * 0.15f;
                if (hangShellsUpsideDown)
                    seat.rotation = Quaternion.Euler(0f, 0f, 180f);
                shellSeats[i] = seat;
                spikes[i].GetComponent<Hazard>().SetSpikeShellSeat(seat);
            }
        }

        ApplyPose();
    }

    public void SetExtended(bool value)
    {
        SetTarget(value);
        if (oppositeSpikes != null)
            oppositeSpikes.SetTarget(!value);
    }

    void SetTarget(bool value)
    {
        // The hazard collider becomes inactive as soon as retraction starts.
        // Release only shells held by this bank, before moving its attachment seats.
        if (!value && extended && releaseShellsOnRetraction)
        {
            foreach (Shell shell in FindObjectsByType<Shell>(FindObjectsSortMode.None))
                foreach (Transform seat in shellSeats)
                    if (seat != null) shell.ReleaseFromRetractingSpike(seat);
        }
        extended = value;
        ApplyPose();
    }

    void FixedUpdate()
    {
        float target = extended ? 1f : 0f;
        if (extension == target)
            return;

        extension = Mathf.MoveTowards(extension, target, Time.fixedDeltaTime / travelTime);
        ApplyPose();
    }

    void ApplyPose()
    {
        float inward = retractDistance * (1f - Mathf.SmoothStep(0f, 1f, extension));
        for (int i = 0; i < spikes.Length; i++)
        {
            spikes[i].localPosition = exposedPositions[i] + Vector3.up * inward;
            // Let the ceiling cover the spike while it slides through the surface.
            renderers[i].sortingOrder = startsExtended && extension == 1f
                ? exposedSortingOrders[i]
                : Mathf.Min(exposedSortingOrders[i], -1);
            renderers[i].enabled = extension > 0f;
            colliders[i].enabled = extended && extension == 1f;
        }
    }
}
