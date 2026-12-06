using UnityEngine;

[DisallowMultipleComponent]
public sealed class StageViewCenter : MonoBehaviour
{
    [SerializeField] string stageName;

    [SerializeField, Tooltip("Local X and Y multipliers for shells spawned in this section.")]
    Vector2 shellScale = Vector2.one;
    [SerializeField, Tooltip("Apply Shell Scale throughout this section, independently of camera framing.")]
    string shellScaleSection;
    [SerializeField, Tooltip("Area around this marker where newly spawned shells use Shell Scale.")]
    Vector2 shellScaleArea;

    public bool ContainsShellSpawn(Vector2 position)
    {
        Vector2 offset = transform.InverseTransformPoint(position);
        return shellScaleArea.x > 0f && shellScaleArea.y > 0f &&
            Mathf.Abs(offset.x) <= shellScaleArea.x * 0.5f &&
            Mathf.Abs(offset.y) <= shellScaleArea.y * 0.5f;
    }

    public string StageName => stageName;
    public string ShellScaleSection => shellScaleSection;
    public Vector2 ShellScale => new Vector2(
        Mathf.Max(0.01f, shellScale.x), Mathf.Max(0.01f, shellScale.y));
}
