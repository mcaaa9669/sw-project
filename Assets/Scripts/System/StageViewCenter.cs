using UnityEngine;

[DisallowMultipleComponent]
public sealed class StageViewCenter : MonoBehaviour
{
    [SerializeField] string stageName;

    public string StageName => stageName;
}
