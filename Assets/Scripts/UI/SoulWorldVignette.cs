using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Volume))]
public class SoulWorldVignette : MonoBehaviour
{
    [SerializeField] SoulWorldController soulWorldController;

    Volume volume;
    PlayerController player;

    void Awake()
    {
        volume = GetComponent<Volume>();
    }

    void OnEnable()
    {
        if (soulWorldController == null)
            soulWorldController =
                FindFirstObjectByType<SoulWorldController>();

        if (soulWorldController == null)
        {
            volume.weight = 0f;
            Debug.LogWarning(
                "[영혼 비네팅] SoulWorldController 연결 필요",
                this
            );
            return;
        }

        soulWorldController.OnSoulWorldEntered += Show;
        soulWorldController.OnReturnRequested += Hide;

        RefreshVisibility();
    }

    void OnDisable()
    {
        if (soulWorldController != null)
        {
            soulWorldController.OnSoulWorldEntered -= Show;
            soulWorldController.OnReturnRequested -= Hide;
        }

        if (volume != null)
            volume.weight = 0f;
    }

    public void SetStrength(bool maximum, bool useCustomSettings, float intensity, float smoothness)
    {
        if (volume.sharedProfile == null || !volume.sharedProfile.TryGet(out Vignette defaults) ||
            !volume.profile.TryGet(out Vignette vignette))
            return;

        vignette.intensity.value = useCustomSettings ? intensity : maximum ? 1f : defaults.intensity.value;
        vignette.smoothness.value = useCustomSettings ? smoothness : maximum ? 1f : defaults.smoothness.value;
    }

    void LateUpdate()
    {
        if (soulWorldController != null && soulWorldController.IsSoulWorld)
            RefreshVisibility();
    }

    void Show() => RefreshVisibility();

    void RefreshVisibility()
    {
        if (!soulWorldController.IsSoulWorld)
        {
            volume.weight = 0f;
            return;
        }

        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        bool excluded = player != null &&
            SoulVignetteExclusionZone.Contains(player.transform.position, gameObject.scene);
        volume.weight = excluded ? 0f : 1f;
    }

    void Hide()
    {
        volume.weight = 0f;
    }
}
