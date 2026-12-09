using System.Collections;
using UnityEngine;

// 추가 수집 요소인 코인. 구간(소스테이지)마다 하나씩 둔다.
// 플레이어가 닿으면 바로 모은 것으로 저장되며, 죽거나 재시도해도 다시 사라지지 않는다.
// 이미 모은 코인은 스테이지를 다시 할 때 반투명하게 보여 준다. (옵션으로 숨길 수도 있다)
// 모은 개수는 스테이지 출구(StageExit)의 암전 화면에서 보여 준다.
[RequireComponent(typeof(Collider2D))]
public sealed class Coin : MonoBehaviour
{
    [SerializeField, Tooltip("코인 고유 이름. 구간 이름을 그대로 쓴다. (예: 1-3, 2-1) 게임 전체에서 겹치면 안 된다.")]
    string coinId = "";

    [Header("표시")]
    [SerializeField, Tooltip("코인 그림. 비우면 이 오브젝트나 자식의 SpriteRenderer를 쓴다.")]
    SpriteRenderer spriteRenderer;
    [SerializeField, Tooltip("이미 모은 코인을 다시 만났을 때: 켜면 숨김, 끄면 반투명하게 보여 주고 지나가도 아무 일 없음")]
    bool hideIfCollected = false;
    [SerializeField, Range(0f, 1f), Tooltip("이미 모은 코인의 불투명도")] float collectedAlpha = 0.35f;

    [Header("떠 있는 움직임")]
    [SerializeField, Min(0f)] float bobHeight = 0.12f;
    [SerializeField, Min(0f)] float bobSpeed = 2.2f;

    [Header("먹을 때")]
    [SerializeField, Min(0f)] float collectDuration = 0.35f;
    [SerializeField, Min(0f)] float collectRise = 0.6f;
    [SerializeField] AudioClip collectSound;
    [SerializeField, Range(0f, 1f)] float collectVolume = 0.36f;

    public string Id => string.IsNullOrWhiteSpace(coinId) ? $"{gameObject.scene.name}/{name}" : coinId.Trim();

    Vector3 basePosition;
    float bobOffset;
    bool collected;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        basePosition = transform.localPosition;
        bobOffset = transform.position.x * 0.7f;   // 코인끼리 같은 박자로 움직이지 않게
    }

    void Start()
    {
        if (string.IsNullOrWhiteSpace(coinId))
            Debug.LogWarning($"[Coin] Coin Id가 비어 있어 '{Id}'로 저장합니다. 구간 이름(예: 1-3)을 넣어 주세요.", this);

        if (!SaveSession.HasCoin(Id)) return;

        collected = true;
        if (hideIfCollected)
        {
            gameObject.SetActive(false);
            return;
        }
        SetAlpha(collectedAlpha);
    }

    void Update()
    {
        if (bobHeight <= 0f || bobSpeed <= 0f) return;
        float y = Mathf.Sin(Time.time * bobSpeed + bobOffset) * bobHeight;
        transform.localPosition = basePosition + new Vector3(0f, y, 0f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead) return;

        collected = true;
        SaveSession.CollectCoin(Id);
        if (collectSound != null)
        {
            // Collection feedback stays audible regardless of camera/listener distance.
            // A separate source survives the coin disappearing after its animation.
            var soundObject = new GameObject("Coin Collect Sound");
            var source = soundObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = collectVolume * ShellAudioSettings.Effects;
            source.clip = collectSound;
            source.Play();
            Destroy(soundObject, collectSound.length + 0.1f);
        }
        StartCoroutine(CollectEffect());
    }

    IEnumerator CollectEffect()
    {
        foreach (var col in GetComponents<Collider2D>()) col.enabled = false;
        enabled = false;   // 위아래 움직임 멈춤

        Vector3 from = transform.localPosition;
        Vector3 startScale = transform.localScale;
        for (float t = 0f; t < collectDuration; t += Time.deltaTime)
        {
            float k = t / collectDuration;
            float ease = 1f - (1f - k) * (1f - k);
            transform.localPosition = from + new Vector3(0f, collectRise * ease, 0f);
            transform.localScale = startScale * (1f + 0.4f * ease);
            SetAlpha(1f - k);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    void SetAlpha(float alpha)
    {
        if (spriteRenderer == null) return;
        Color c = spriteRenderer.color;
        c.a = alpha;
        spriteRenderer.color = c;
    }
}
