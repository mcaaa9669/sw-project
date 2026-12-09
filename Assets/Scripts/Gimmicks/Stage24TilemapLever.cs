using UnityEngine;

// Scene-local ground visibility only. The spirit lever now controls belt direction.
[DefaultExecutionOrder(10000)]
public sealed class Stage24TilemapLever : MonoBehaviour
{
    [SerializeField] GameObject initialGround;
    [SerializeField] GameObject alternateGround;
    [SerializeField] GameObject additionalGround;

    void OnEnable() => ShowGrounds();
    void LateUpdate() => ShowGrounds();

    // Retained for compatibility with old serialized events; neither hides ground.
    public void Activate() => ShowGrounds();
    public void Deactivate() => ShowGrounds();

    void ShowGrounds()
    {
        Show(initialGround);
        Show(alternateGround);
        Show(additionalGround);
    }

    static void Show(GameObject ground)
    {
        if (ground == null) return;
        if (!ground.activeSelf) ground.SetActive(true);
        foreach (var renderer in ground.GetComponents<Renderer>())
            if (!renderer.enabled) renderer.enabled = true;
    }
}
