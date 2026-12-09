using UnityEngine;

public class Hazard : MonoBehaviour
{
    [SerializeField] private bool isActive = true;
    [SerializeField] private DeathType deathType = DeathType.None;
    [SerializeField] private bool stickShellToSaw;
    [SerializeField] private bool stickShellToSpike;
    [SerializeField] private Transform shellSeat;
    [Tooltip("켜면 시체(shell)가 닿았을 때 시체가 사라짐 (불 등)")]
    [SerializeField] private bool burnShells;
    [Tooltip("켜면 시체가 탈 때 살아 있는 플레이어도 이 사망 종류로 죽음. 끄면 시체만 사라짐 (fire 프리팹은 꺼져 있음)")]
    [SerializeField] private bool killPlayerWhenBurningShell = true;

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
        if (TryBurnShell(other)) return;
        TryKill(other);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (TryBurnShell(collision.collider)) return;
        TryKill(collision.collider, collision.contactCount > 0 ? collision.GetContact(0).point : null);
    }

    // 시체가 닿으면 시체를 없애고, 살아 있는 플레이어를 같은 사망 종류로 죽임 (불 → 시체 없이 바로 영혼세계)
    bool TryBurnShell(Collider2D other)
    {
        if (!burnShells || !isActive || other == null)
            return false;

        Shell shell = other.attachedRigidbody != null
            ? other.attachedRigidbody.GetComponent<Shell>()
            : other.GetComponentInParent<Shell>();
        if (shell == null)
            return false;

        // Destroy is deferred until end of frame: one shell may hit several fire colliders.
        if (!shell.TryBeginBurning()) return true;

        PlayerController player = killPlayerWhenBurningShell
            ? FindFirstObjectByType<PlayerController>() : null;
        bool killsPlayer = player != null && !player.IsDead && !player.IsSoul;
        if (shell.gameObject.scene.name == "Stage02")
        {
            SHELLJungyoonVFXRuntime.PlayShellBurn(shell);
            if (!killsPlayer) SHELLSoundAuto.PlayDeath();
        }

        Destroy(shell.gameObject);
        // Player.Kill already supplies the same death cue when both die together.
        if (killsPlayer)
            player.Kill(deathType);
        return true;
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
