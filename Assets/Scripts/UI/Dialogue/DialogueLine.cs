using UnityEngine;

[System.Serializable]
public struct DialogueLine
{
    public string speaker;
    [TextArea(2, 4)] public string body;
    [Tooltip("대본의 '@cut' 지시문으로 정해지는 컷 이미지 (인트로 컷신에서만 사용)")]
    public string cut;
}
