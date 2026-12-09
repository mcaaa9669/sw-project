using UnityEngine;

public sealed class Stage24TilemapLever : MonoBehaviour
{
    [SerializeField] Lever lever;
    [SerializeField] GameObject initialGround;
    [SerializeField] GameObject alternateGround;
    PlayerController player;
    bool wasDead;
    bool wasSoul;
    void Start()
    {
        player = FindFirstObjectByType<PlayerController>();
        ResetState();
        wasDead = player != null && player.IsDead;
        wasSoul = player != null && player.IsSoul;
    }
    void LateUpdate()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null) return;
        bool dead = player.IsDead;
        // Returning from the spirit world also calls Revive. Keep the puzzle result
        // across that return; only a direct death respawn resets this controller.
        if (wasDead && !dead && !wasSoul) ResetState();
        wasDead = dead;
        wasSoul = player.IsSoul;
    }
    public void Activate() => SetGround(true);
    public void Deactivate() => SetGround(false);
    void ResetState()
    {
        if (lever != null) lever.SetPulledWithoutEvents(false);
        SetGround(false);
    }
    void SetGround(bool activated)
    {
        if (initialGround != null) initialGround.SetActive(!activated);
        if (alternateGround != null) alternateGround.SetActive(activated);
    }
}
