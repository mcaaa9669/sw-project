using UnityEngine;

public class Hazard : MonoBehaviour
{
    [SerializeField] private bool isActive = true;
    [SerializeField] private DeathType deathType = DeathType.None;
    [SerializeField] private bool stickShellToSaw;
    [SerializeField] private bool stickShellToSpike;
    [SerializeField] private Transform shellSeat;

    public void SetLethal(bool active)
    {
        isActive = active;
    }

    internal void SetSpikeShellSeat(Transform seat)
    {
        stickShellToSpike = true;
        shellSeat = seat;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryKill(other);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryKill(collision.collider, collision.contactCount > 0 ? collision.GetContact(0).point : null);
    }

    internal void ResolveEmergingSpikeContact(Collider2D other)
    {
        if (!isActive || other == null)
            return;

        if (stickShellToSpike && shellSeat != null &&
            other.attachedRigidbody != null && other.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic &&
            other.attachedRigidbody.TryGetComponent(out Shell shell) && !shell.IsAttachedToConveyor &&
            Vector2.Dot(other.bounds.center - transform.position, transform.up) >= 0f)
        {
            shell.OnSpikeDeath(transform, shellSeat);
            return;
        }

        TryKill(other);
    }

    void TryKill(Collider2D other, Vector2? contact = null)
    {
        if (!isActive || !other.TryGetComponent(out IKillable target))
            return;

        if (target is not PlayerController player)
        {
            target.Kill(deathType);
            return;
        }

        Transform anchor = deathType switch
        {
            DeathType.saw when stickShellToSaw => transform,
            DeathType.Spike when stickShellToSpike => transform,
            DeathType.Spike when GetComponentInParent<FlippingSpikePlatform>() != null => transform,
            DeathType.Spike => GetComponentInParent<RotatingSpikeBlock>()?.transform,
            _ => null
        };
        Collider2D spikeSurface = null;
        if (deathType == DeathType.Spike && player.NeedsIntroSpikePlacement &&
            anchor == null && TryGetComponent(out Collider2D surface))
        {
            // Correct only the first 1-1 intro fall; all ordinary spike deaths retain
            // their original shell placement.
            Vector2 outward = surface.transform.up;
            Rigidbody2D body = other.attachedRigidbody;
            bool approaching = body != null && Vector2.Dot(body.linearVelocity, outward) < -0.01f;
            if (approaching || Vector2.Dot(other.bounds.center - surface.bounds.center, outward) >= 0f)
                spikeSurface = surface;
        }
        player.Kill(deathType, anchor, stickShellToSpike ? shellSeat : null, spikeSurface);
    }
}
