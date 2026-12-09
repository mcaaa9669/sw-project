using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

// ���� ��ư (�з� ���� ���)
// - ���� PressureButton(��� ������������ ���� ���)�� ������ ���
// - ���� ���� �ö� �ִ� ���ȸ� ���� (shell�� ���� �ְų�, ��� �ִ� �÷��̾ ��� ����)
// - �з��� ������� �ٽ� �ö��
// - �� ���� �����Ӹ��� ��ư ���� ���� �˻��ϹǷ�, �÷��̾ �� �ڸ����� �װų�
//   ��ȥ�� �ǰų� shell�� ������� ���°� ��Ȯ�� �ٲ�
[RequireComponent(typeof(Collider2D))]
public class WeightButton : MonoBehaviour
{
    // ��ư �̹����� ǥ���ϴ� ������Ʈ
    [SerializeField] private SpriteRenderer targetRenderer;

    // ������ �� �̹���
    [SerializeField] private Sprite defaultSprite;

    // ������ �� �̹���
    [SerializeField] private Sprite pressedSprite;

    [Tooltip("�з��� ����� �� ��ư�� �ö������� ��ٸ��� �ð�. ������ ��� �� �� �������� �ʰ� ��")]
    [SerializeField] private float releaseDelay = 0.1f;
    [SerializeField] private AudioClip pressFollowupSound;
    [SerializeField] private AudioClip pressCueSound;

    [SerializeField] bool suppressVisualEffects;
    internal bool SuppressVisualEffects => suppressVisualEffects;

    internal bool OverridesPressureSound => pressFollowupSound != null || pressCueSound != null;
    [SerializeField] private bool holdShellOnPlate;
    [SerializeField] private bool soulOnly;
    [FormerlySerializedAs("effectsOnlyInSpiritWorld")]
    [SerializeField] private bool allowPlayerOnShellPlate;
    [SerializeField] private GameObject platformWhilePressed;
    [SerializeField] private Transform pressurePlayer;

    // �ٸ� ��ġ�� �۵���Ű�� �̺�Ʈ
    public UnityEvent onPressed;
    public UnityEvent onReleased;

    public bool IsPressed { get; private set; }

    private PlayerController assignedPlayer;
    private Collider2D assignedPlayerCollider;
    private Collider2D area;                                    // ��ư �� ���� ���� (Is Trigger)
    private readonly List<Collider2D> overlaps = new();
    private ContactFilter2D filter;
    private float lastPressureTime = float.NegativeInfinity;

    void Awake()
    {
        area = GetComponent<Collider2D>();
        if (pressFollowupSound == null && IsStage01SpikeSwitch())
            pressFollowupSound = Resources.Load<AudioClip>("SHELL_SFX/stage01_spike_switch");
        if (pressurePlayer != null)
            assignedPlayer = pressurePlayer.GetComponent<PlayerController>();
        else if (allowPlayerOnShellPlate && platformWhilePressed != null)
            assignedPlayer = FindFirstObjectByType<PlayerController>();

        if (assignedPlayer != null)
            assignedPlayerCollider = assignedPlayer.GetComponent<Collider2D>();

        if (targetRenderer == null)
            targetRenderer = GetComponentInParent<SpriteRenderer>();

        // Ʈ���Ŵ� �����ϰ�, ���� ��ü(�÷��̾shell) �ݶ��̴��� �˻�
        filter = new ContactFilter2D();
        filter.useTriggers = false;

        UpdateSprite();
    }

    bool IsStage01SpikeSwitch()
    {
        if (gameObject.scene.name is not ("Stage01" or "Stage01_tmp_sh") || onPressed == null)
            return false;

        for (int index = 0; index < onPressed.GetPersistentEventCount(); index++)
        {
            if (onPressed.GetPersistentMethodName(index) == nameof(RetractingCeilingSpikes.SetExtended) &&
                onPressed.GetPersistentTarget(index) is RetractingCeilingSpikes spikes &&
                spikes.gameObject.name == "1-5")
                return true;
        }

        return false;
    }

    void FixedUpdate()
    {
        bool hasPressure = HasPressure();
        if (assignedPlayer != null && assignedPlayerCollider != null && area.enabled &&
            assignedPlayerCollider.enabled && (!assignedPlayer.IsDead || assignedPlayer.IsSoul))
        {
            ColliderDistance2D contact = area.Distance(assignedPlayerCollider);
            bool playerOnPlate = contact.isValid && contact.distance <= 0.03f;
            hasPressure |= playerOnPlate;
        }
        if (hasPressure)
            lastPressureTime = Time.time;

        bool shouldBePressed = Time.time - lastPressureTime <= releaseDelay;

        if (shouldBePressed && !IsPressed)
        {
            IsPressed = true;
            UpdateSprite();
            Debug.Log("��ư ����!");
            SHELLGimmickVFX.PlayButtonPress(targetRenderer, transform);
            if (pressFollowupSound != null)
                SHELLSoundAuto.PlayEffect(pressFollowupSound);
            if (pressCueSound != null)
                SHELLSoundAuto.PlayEffect(pressCueSound);
            SHELLGimmickVFX.InvokeWithPlatformReveal(onPressed, this, targetRenderer);
        }
        else if (!shouldBePressed && IsPressed)
        {
            IsPressed = false;
            UpdateSprite();
            Debug.Log("��ư ����!");
            SHELLGimmickVFX.InvokeWithPlatformReveal(onReleased, this, targetRenderer);
        }

        if (platformWhilePressed != null && platformWhilePressed.activeSelf != shouldBePressed)
        {
            platformWhilePressed.SetActive(shouldBePressed);
            if (shouldBePressed)
                SHELLGimmickVFX.PlayPlatformReveal(platformWhilePressed);
        }
    }

    // ���� ��ư ���� �з��� �ִ� ���� �ִ���
    bool HasPressure()
    {
        if (!area.enabled) return false;

        int count = area.Overlap(filter, overlaps);

        for (int i = 0; i < count; i++)
        {
            Collider2D other = overlaps[i];
            if (other == null || !other.enabled) continue;

            // shell (��ü)
            if (!soulOnly && other.GetComponentInParent<Shell>() != null)
            {
                Rigidbody2D body = other.attachedRigidbody;
                if (holdShellOnPlate && body != null && body.bodyType == RigidbodyType2D.Dynamic)
                    body.linearVelocityX = 0f;

                return true;
            }

            if (holdShellOnPlate && !soulOnly && !allowPlayerOnShellPlate) continue;

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null && (player.IsSoul || (!soulOnly && !player.IsDead)))
                return true;
        }

        return false;
    }

    void UpdateSprite()
    {
        if (targetRenderer == null) return;

        Sprite sprite = IsPressed ? pressedSprite : defaultSprite;
        if (sprite != null)
            targetRenderer.sprite = sprite;
    }
}