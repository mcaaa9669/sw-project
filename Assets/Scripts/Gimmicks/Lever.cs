using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class Lever : MonoBehaviour
{
    static readonly HashSet<Lever> toggleLevers = new HashSet<Lever>();
    static int lastToggleFrame = -1;

    // Reload Domain이 꺼져 있어도 플레이 시작마다 static 값 초기화
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        toggleLevers.Clear();
        lastToggleFrame = -1;
    }

    [SerializeField] SpriteRenderer targetRenderer;
    [SerializeField] Sprite offSprite;
    [SerializeField] Sprite onSprite;
    [SerializeField] bool soulOnly;
    // 이름은 예전 T키 시절 그대로 둔다 (바꾸면 씬에 저장된 값이 풀림). 실제 키는 InteractKey(F)
    [SerializeField, Tooltip("켜면 닿기만 해서는 안 움직이고, 근처에서 상호작용 키(F)를 눌러 켜고 끈다")]
    bool toggleWithT;

    // 상호작용 키: 포탈과 같은 F로 통일
    public const Key InteractKey = TeleportPortal.InteractKey;
    [SerializeField] bool activateOnlyOnce;

    public UnityEvent onActivated;
    public UnityEvent onDeactivated;

    readonly List<Collider2D> nearbyColliders = new List<Collider2D>();
    Collider2D interactionArea;

    public bool IsPulled { get; private set; }
    AudioSource interactionSource;
    internal bool UsesLocalInteractionSound { get; private set; }

    internal void EnableLocalInteractionSound()
    {
        UsesLocalInteractionSound = true;
        SHELLSFX5AutoWiring.SynchronizeLeverState(this);
    }


    void Awake()
    {
        interactionArea = GetComponent<Collider2D>();
        interactionArea.isTrigger = true;

        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<SpriteRenderer>();

        UpdateSprite();
    }

    void OnEnable()
    {
        if (toggleWithT)
            toggleLevers.Add(this);
    }

    void OnDisable()
    {
        toggleLevers.Remove(this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (toggleWithT || IsPulled)
            return;

        if (CanInteract(other.GetComponentInParent<PlayerController>()))
            SetPulled(true);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (toggleWithT && kb != null && kb[InteractKey].wasPressedThisFrame)
            TryToggleNearby();
    }

    static bool TryToggleNearby()
    {
        if (Time.timeScale <= 0f)
            return false;
        if (lastToggleFrame == Time.frameCount)
            return true;

        Lever nearest = null;
        PlayerController nearestPlayer = null;
        float nearestDistance = float.PositiveInfinity;
        var filter = new ContactFilter2D { useTriggers = true };

        foreach (Lever lever in toggleLevers)
        {
            if (!lever.interactionArea.enabled || (lever.activateOnlyOnce && lever.IsPulled))
                continue;

            lever.interactionArea.Overlap(filter, lever.nearbyColliders);
            foreach (Collider2D other in lever.nearbyColliders)
            {
                var player = other.GetComponentInParent<PlayerController>();
                if (!lever.CanInteract(player))
                    continue;

                float distance = (player.transform.position - lever.transform.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearest = lever;
                    nearestPlayer = player;
                    nearestDistance = distance;
                }
            }
        }

        if (nearest == null)
            return false;

        lastToggleFrame = Time.frameCount;
        nearestPlayer.PlayInteraction(nearest.transform.position);
        nearest.SetPulled(!nearest.IsPulled);
        return true;
    }

    bool CanInteract(PlayerController player)
    {
        return player != null &&
            (soulOnly ? player.IsSoul : (!player.IsDead || player.IsSoul));
    }

    void SetPulled(bool pulled)
    {
        bool changed = IsPulled != pulled;
        IsPulled = pulled;
        UpdateSprite();
        SHELLGimmickVFX.InvokeWithPlatformReveal(pulled ? onActivated : onDeactivated, this, targetRenderer);
        if (changed && UsesLocalInteractionSound && IsPulled == pulled)
        {
            SHELLSFX8.PlayAttached(this, SHELLSFX8.Clip(pulled ? SHELLSFX8.LeverOn : SHELLSFX8.LeverOff),
                0.85f, ref interactionSource);
            SHELLSFX5AutoWiring.SynchronizeLeverState(this);
        }
        if (changed && !UsesLocalInteractionSound)
            SHELLStage02Feedback.PlayLeverSound(this, pulled);
    }

    internal void SetPulledWithoutEvents(bool pulled)
    {
        bool changed = IsPulled != pulled;
        IsPulled = pulled;
        UpdateSprite();
        if (changed) SHELLSFX5AutoWiring.SynchronizeLeverState(this);
    }

    void UpdateSprite()
    {
        if (targetRenderer == null)
            return;

        Sprite sprite = IsPulled ? onSprite : offSprite;
        if (sprite != null)
            targetRenderer.sprite = sprite;
    }
}
