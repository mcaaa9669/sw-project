using System;
using UnityEngine;

[DefaultExecutionOrder(110)]
[RequireComponent(typeof(Camera))]
public sealed class StageViewController : MonoBehaviour
{
    public enum ViewMode { Fixed, FollowPlayer, FollowCamera }

    [Serializable]
    public class View
    {
        public string name;
        public string hudLabel;
        public bool hideStageBadge;
        public bool hideDeathCount;
        [Min(0)] public int deathLimit;
        public ViewMode cameraMode;
        public Vector2 cameraCenter;
        public bool useVerticalCameraBands;
        [Min(0.1f)] public float verticalBandStep = 8f;
        [Min(0.1f)] public float verticalBandThreshold = 4.5f;
        public float verticalBandMinY;
        public float verticalBandMaxY;
        [Min(0f)] public float verticalBandTransitionDuration = 0.55f;
        public bool shiftCameraAtPlayerX;
        public float cameraShiftThresholdX;
        public float cameraShiftOffsetX;
        public bool followBelowHeight;
        public bool followAtOrAboveHeight;
        public float followHeight;
        [Tooltip("Optional scene marker defining the follow threshold in world space.")]
        public Transform followHeightMarker;
        [Min(0.01f)] public float followOrthographicSize = 5f;
        [Tooltip("Move to Height Camera Center instead of following the player when the height condition is met.")]
        public bool useHeightCameraCenter;
        public Vector2 heightCameraCenter;
        public bool enableSoulVignette;
        public GameObject spiritBackground;
        public bool maximizeSoulVignette;
        public bool useCustomSoulVignette;
        [Range(0f, 1f)] public float soulVignetteIntensity = 0.874f;
        [Range(0.01f, 1f)] public float soulVignetteSmoothness = 0.86f;
        public bool enableSoulWorld;
        [Min(0f)] public float soulWorldTimeOverride;
        public RespawnPoint startWhenPastCheckpoint;
        [Tooltip("Fixed entry point used when continuing this section from a save.")]
        public RespawnPoint saveEntry;
        [Tooltip("Drains to restore silently before respawning into a saved section.")]
        public PoisonLower[] drainedOnResume = Array.Empty<PoisonLower>();
        public BoxCollider2D leftExitBarrier;
        public bool keepLeftExitBarrierPosition;
        public bool tightenLeftExitBarrierAfterEntry;
        public GameObject disableOnEntry;
        public GameObject[] disableAdditionalOnEntry;
        [Min(0.01f)] public float orthographicSize;
        public ViewMode backgroundMode;
        public Vector2 backgroundCenter;
        [Min(0f)] public float transitionDuration;
        [Tooltip("플레이 중 이 구간에 들어올 때 한 번 재생할 대사. 재시도·이어하기로 이 구간에서 시작할 때는 재생하지 않는다.")]
        public DialoguePlayer entryDialogue;
    }

    // 재시도로 씬을 다시 불러와도 같은 구간 대사가 또 나오지 않도록, 게임을 켜 둔 동안 본 대사를 기억한다.
    private static readonly System.Collections.Generic.HashSet<string> playedEntryDialogues = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPlayedDialogues() => playedEntryDialogues.Clear();

    [SerializeField] private Transform player;
    [SerializeField] private Transform background;
    [SerializeField] private GameObject soulVignette;
    [SerializeField] private RespawnPoint suppressVignetteAfterCheckpoint;
    [SerializeField] private SoulWorldController soulWorldController;
    [SerializeField] private GameHUD gameHUD;
    [SerializeField] private Transform[] zoomScaledLayers = Array.Empty<Transform>();
    [SerializeField] private View[] views;

    private int currentView = -1;
    private StageViewCenter stageCenter;
    private Camera viewCamera;
    private float startingSize;
    private float startingFrameSize;
    private float frameSize;
    private float sceneSize;
    private float referenceZoom;
    private Vector3[] originalLayerScales;
    private Vector2 cameraStart;
    private Vector2 backgroundStart;
    private float elapsed;
    private bool followingHeightOverride;
    private bool cameraShifted;
    private float verticalBandY;
    private bool verticalBandTransition;

    public string CurrentSaveSection =>
        currentView >= 0 && views[currentView].saveEntry != null ? views[currentView].name : null;

    public int CurrentViewIndex => currentView;

    public string CurrentSection => currentView >= 0 ? views[currentView].name : null;

    public bool ControlsPlayer(PlayerController candidate) => candidate.transform == player;

    private void Awake()
    {
        viewCamera = GetComponent<Camera>();
        sceneSize = viewCamera.orthographicSize;
        referenceZoom = views != null && views.Length > 0 && views[0].orthographicSize > 0f
            ? views[0].orthographicSize : sceneSize;
        frameSize = referenceZoom;
        originalLayerScales = new Vector3[zoomScaledLayers.Length];
        for (int i = 0; i < zoomScaledLayers.Length; i++)
        {
            if (zoomScaledLayers[i] != null)
                originalLayerScales[i] = zoomScaledLayers[i].localScale;
        }
    }

    [SerializeField] private DialoguePlayer openingDialogue;

    private void Start()
    {
        string section = SaveSession.ConsumeResumeSection(gameObject.scene.name);
        if (!string.IsNullOrEmpty(section) && TryStartSavedSection(section))
            return;

        if (player != null && views != null)
        {
            for (int index = views.Length - 1; index > 0; index--)
            {
                RespawnPoint checkpoint = views[index].startWhenPastCheckpoint;
                if (checkpoint == null || player.position.x < checkpoint.transform.position.x)
                    continue;

                if (player.TryGetComponent(out PlayerController controller))
                    controller.SetRespawnPoint(checkpoint);
                SetView(index);
                return;
            }
        }

        SetView(0);
        openingDialogue?.Play();
    }

    private bool TryStartSavedSection(string section)
    {
        if (player == null || views == null || !player.TryGetComponent(out PlayerController controller))
            return false;

        for (int index = 0; index < views.Length; index++)
        {
            View view = views[index];
            if (view.name != section || view.saveEntry == null)
                continue;

            RestoreSavedSectionState(view);
            Vector3 entry = view.saveEntry.RespawnPosition;
            entry.z = player.position.z;
            controller.Revive(entry);
            controller.SetRespawnPoint(view.saveEntry);
            Physics2D.SyncTransforms();
            SetView(index);
            return true;
        }

        Debug.LogWarning($"저장된 구간을 찾을 수 없어 기본 위치에서 시작합니다: {section}", this);
        return false;
    }

    private static void RestoreSavedSectionState(View view)
    {
        if (view.drainedOnResume == null) return;
        foreach (PoisonLower drain in view.drainedOnResume)
            if (drain != null) drain.RestoreDrainedState();
    }

    public void SetView(int index)
    {
        SetView(index, false);
    }

    public void SetView(int index, bool deferStageBadge)
    {
        if (views == null || index < 0 || index >= views.Length || index <= currentView)
            return;

        bool firstView = currentView < 0;
        if (!firstView && views[currentView].spiritBackground != null)
            views[currentView].spiritBackground.SetActive(false);

        currentView = index;
        View view = views[index];
        stageCenter = FindStageCenter(view.name);
        verticalBandY = GetStageCenter(view).y;
        verticalBandTransition = false;
        if (view.spiritBackground != null)
            view.spiritBackground.SetActive(true);
        UpdateHud(view, deferStageBadge);
        if (!firstView && !deferStageBadge)
            SHELLSFX8.PlayCheckpoint();
        followingHeightOverride = ShouldFollowAtHeight(view);
        cameraShifted = ShouldShiftCamera(view);
        BeginTransition();
        ActivateLeftExitBarrier(view);
        if (view.disableOnEntry != null)
            view.disableOnEntry.SetActive(false);
        KeepEntryTargetsDisabled(view);
        if (soulWorldController != null)
        {
            soulWorldController.SetStageTimeOverride(view.soulWorldTimeOverride);
            soulWorldController.SetSectionDeathLimit(view.name, view.deathLimit);
        }
        if (view.enableSoulWorld && player != null && player.TryGetComponent(out PlayerController controller))
            controller.SetSoulWorldEnabled(true);
        if (soulVignette != null)
            soulVignette.SetActive(view.enableSoulVignette);
        if (soulVignette != null && soulVignette.activeInHierarchy &&
            soulVignette.TryGetComponent(out SoulWorldVignette vignette))
            vignette.SetStrength(view.maximizeSoulVignette, view.useCustomSoulVignette,
                view.soulVignetteIntensity, view.soulVignetteSmoothness);

        if (firstView || view.transitionDuration <= 0f)
        {
            elapsed = view.transitionDuration;
            UpdateView(1f);
        }

        if (!firstView && view.entryDialogue != null &&
            playedEntryDialogues.Add(gameObject.scene.name + "/" + view.name))
            view.entryDialogue.Play();
    }

    public void RevealStageBadge(int index)
    {
        if (currentView == index)
        {
            UpdateHud(views[index], false);
            SHELLSFX8.PlayCheckpoint();
        }
    }

    private void UpdateHud(View view, bool deferStageBadge)
    {
        if (gameHUD == null)
            return;

        string section = string.IsNullOrEmpty(view.hudLabel) ? view.name : view.hudLabel;
        gameHUD.SetStage(view.hideStageBadge || deferStageBadge ? null : section, !view.hideDeathCount);
    }

    private bool ShouldFollowAtHeight(View view)
    {
        if (player == null)
            return false;

        Transform marker = view.followHeightMarker;
        float height = marker != null ? player.position.y : player.localPosition.y;
        float threshold = marker != null ? marker.position.y : view.followHeight;
        return (view.followBelowHeight && height < threshold) ||
            (view.followAtOrAboveHeight && height >= threshold);
    }

    private void BeginTransition()
    {
        cameraStart = transform.position;
        startingSize = viewCamera.orthographicSize;
        startingFrameSize = frameSize;
        if (background != null)
            backgroundStart = background.position;
        elapsed = 0f;
    }

    private bool ShouldShiftCamera(View view) =>
        view.shiftCameraAtPlayerX && player != null && player.position.x >= view.cameraShiftThresholdX;

    private StageViewCenter FindStageCenter(string viewName)
    {
        foreach (var marker in FindObjectsByType<StageViewCenter>(FindObjectsSortMode.None))
        {
            if (marker.isActiveAndEnabled && marker.gameObject.scene == gameObject.scene &&
                marker.StageName == viewName)
                return marker;
        }
        return null;
    }

    private Vector2 GetStageCenter(View view)
    {
        return stageCenter != null && stageCenter.isActiveAndEnabled
            ? (Vector2)stageCenter.transform.position
            : view.cameraCenter;
    }

    private void ActivateLeftExitBarrier(View view, bool tightenOnly = false)
    {
        BoxCollider2D barrier = view.leftExitBarrier;
        if (barrier == null)
            return;
        if (view.keepLeftExitBarrierPosition)
        {
            barrier.enabled = true;
            return;
        }

        float size = view.orthographicSize > 0f ? view.orthographicSize : sceneSize;
        Vector2 center = GetStageCenter(view);
        float leftEdge = center.x - size * viewCamera.aspect;
        if (player != null && player.TryGetComponent(out Collider2D playerCollider))
            leftEdge = Mathf.Min(leftEdge, playerCollider.bounds.min.x - 0.01f);

        float barrierX = leftEdge - barrier.size.x * 0.5f;
        if (tightenOnly && barrierX <= barrier.transform.position.x)
            return;

        SetCenter(barrier.transform, new Vector2(barrierX, center.y));
        barrier.enabled = true;
    }

    internal static float GetVerticalBandCenter(float centerY, float playerY,
        float step, float threshold, float minimum, float maximum)
    {
        step = Mathf.Max(0.1f, step);
        // The gap between upward/downward thresholds prevents boundary flicker.
        threshold = Mathf.Max(step * 0.5f + 0.05f, threshold);
        float low = Mathf.Min(minimum, maximum);
        float high = Mathf.Max(minimum, maximum);
        centerY = Mathf.Clamp(centerY, low, high);
        while (playerY > centerY + threshold && centerY < high)
            centerY = Mathf.Min(centerY + step, high);
        while (playerY < centerY - threshold && centerY > low)
            centerY = Mathf.Max(centerY - step, low);
        return centerY;
    }

    private static void KeepEntryTargetsDisabled(View view)
    {
        if (view.disableAdditionalOnEntry == null) return;
        foreach (GameObject target in view.disableAdditionalOnEntry)
            if (target != null && target.activeSelf) target.SetActive(false);
    }

    private void LateUpdate()
    {
        if (suppressVignetteAfterCheckpoint != null && suppressVignetteAfterCheckpoint.IsActivated &&
            soulVignette != null && soulVignette.activeSelf)
            soulVignette.SetActive(false);

        if (currentView < 0)
            return;

        View view = views[currentView];
        KeepEntryTargetsDisabled(view);
        if (view.tightenLeftExitBarrierAfterEntry)
            ActivateLeftExitBarrier(view, tightenOnly: true);

        bool bandChanged = false;
        if (view.useVerticalCameraBands && player != null)
        {
            float nextBandY = GetVerticalBandCenter(verticalBandY, player.position.y,
                view.verticalBandStep, view.verticalBandThreshold, view.verticalBandMinY, view.verticalBandMaxY);
            bandChanged = !Mathf.Approximately(nextBandY, verticalBandY);
            verticalBandY = nextBandY;
        }
        bool follow = !view.useVerticalCameraBands && ShouldFollowAtHeight(view);
        bool shift = !view.useVerticalCameraBands && ShouldShiftCamera(view);
        if (followingHeightOverride != follow || cameraShifted != shift || bandChanged)
        {
            followingHeightOverride = follow;
            cameraShifted = shift;
            verticalBandTransition = bandChanged;
            BeginTransition();
        }

        elapsed += Time.deltaTime;
        float duration = verticalBandTransition ? view.verticalBandTransitionDuration : view.transitionDuration;
        float t = duration > 0f ? Mathf.SmoothStep(0f, 1f, elapsed / duration) : 1f;
        UpdateView(t);
    }

    private void UpdateView(float t)
    {
        View view = views[currentView];
        Vector2 cameraGoal = GetStageCenter(view);
        if (view.useVerticalCameraBands)
            cameraGoal.y = verticalBandY;
        else if (followingHeightOverride)
            cameraGoal = view.useHeightCameraCenter ? view.heightCameraCenter : (Vector2)player.position;
        else if (view.cameraMode == ViewMode.FollowPlayer && player != null)
            cameraGoal += (Vector2)player.position;
        if (cameraShifted)
            cameraGoal.x += view.cameraShiftOffsetX;
        SetCenter(transform, Vector2.Lerp(cameraStart, cameraGoal, t));
        float size = view.orthographicSize > 0f ? view.orthographicSize : sceneSize;
        float cameraSize = followingHeightOverride ? view.followOrthographicSize : size;
        viewCamera.orthographicSize = Mathf.Lerp(startingSize, cameraSize, t);
        frameSize = Mathf.Lerp(startingFrameSize, size, t);
        float zoomRatio = frameSize / referenceZoom;
        for (int i = 0; i < zoomScaledLayers.Length; i++)
        {
            if (zoomScaledLayers[i] == null)
                continue;

            Vector3 original = originalLayerScales[i];
            zoomScaledLayers[i].localScale = new Vector3(original.x * zoomRatio, original.y * zoomRatio, original.z);
        }

        if (background == null)
            return;

        Vector2 backgroundGoal = view.backgroundCenter;
        if (view.backgroundMode == ViewMode.FollowCamera)
            backgroundGoal += cameraGoal;
        else if (view.backgroundMode == ViewMode.FollowPlayer && player != null)
            backgroundGoal += (Vector2)player.position;

        SetCenter(background, Vector2.Lerp(backgroundStart, backgroundGoal, t));
    }

    private static void SetCenter(Transform target, Vector2 center)
    {
        target.position = new Vector3(center.x, center.y, target.position.z);
    }
}
