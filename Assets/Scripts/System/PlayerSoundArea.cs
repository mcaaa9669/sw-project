using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PlayerSoundArea : MonoBehaviour
{
    [SerializeField] AudioClip sound;
    [SerializeField, Range(0f, 1f)] float volume = 0.65f;
    readonly Dictionary<PlayerController, HashSet<Collider2D>> visitors = new();
    AudioSource source;

    void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || (player.IsDead && !player.IsSoul)) return;
        if (!visitors.TryGetValue(player, out var contacts))
        {
            contacts = new HashSet<Collider2D>();
            visitors.Add(player, contacts);
        }
        contacts.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        if (contacts.Add(other) && contacts.Count == 1)
            SHELLSFX8.PlayAttached(this, sound, volume, ref source);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || !visitors.TryGetValue(player, out var contacts)) return;
        contacts.Remove(other);
        if (contacts.Count == 0) visitors.Remove(player);
    }

    void OnDisable() => visitors.Clear();
}
