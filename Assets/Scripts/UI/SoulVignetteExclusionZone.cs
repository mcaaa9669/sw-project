using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class SoulVignetteExclusionZone : MonoBehaviour
{
    [SerializeField] Vector2 size = new Vector2(26f, 15f);

    static readonly HashSet<SoulVignetteExclusionZone> activeZones = new();

    void OnEnable() => activeZones.Add(this);
    void OnDisable() => activeZones.Remove(this);

    public static bool Contains(Vector3 position, Scene scene)
    {
        foreach (SoulVignetteExclusionZone zone in activeZones)
        {
            if (zone.gameObject.scene != scene)
                continue;

            Vector3 local = zone.transform.InverseTransformPoint(position);
            if (Mathf.Abs(local.x) <= zone.size.x * 0.5f &&
                Mathf.Abs(local.y) <= zone.size.y * 0.5f)
                return true;
        }
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.45f, 0.78f, 1f, 0.8f);
        Matrix4x4 previous = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, size);
        Gizmos.matrix = previous;
    }
}
