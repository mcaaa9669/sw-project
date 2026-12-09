using System.Collections.Generic;
using UnityEngine;

// 자식 화살표들이 서서히 깜빡이고, 뒤에서 빛이 번지는 연출
// 부모(예: 1-8_HiddenWallArrows)에 붙이면 자식 SpriteRenderer 전부에 적용
//   - 켜질 때(SetActive true) fadeInTime 동안 서서히 나타남
//   - minAlpha ~ maxAlpha 사이를 period 주기로 반복
//   - 각 화살표 뒤에 Glow 복사본을 만들어 밝을 때 같이 커지고 진해짐
public class ArrowGlowPulse : MonoBehaviour
{
    [Header("깜빡임")]
    [SerializeField, Tooltip("흐려졌다 돌아오는 한 주기(초)")] float period = 1.6f;
    [SerializeField, Range(0f, 1f)] float minAlpha = 0.25f;
    [SerializeField, Range(0f, 1f)] float maxAlpha = 1f;
    [SerializeField, Tooltip("켜질 때 서서히 나타나는 시간(초)")] float fadeInTime = 0.6f;

    [Header("글로우")]
    [SerializeField, Tooltip("비우면 화살표 그림을 그대로 사용. 흐릿한 빛 그림이 있으면 넣기")] Sprite glowSprite;
    [SerializeField] Color glowColor = new Color(1f, 0.95f, 0.6f, 1f);
    [SerializeField, Tooltip("화살표보다 얼마나 크게")] float glowScale = 1.35f;
    [SerializeField, Range(0f, 1f)] float glowMaxAlpha = 0.6f;
    [SerializeField, Tooltip("밝을 때 글로우가 추가로 커지는 정도")] float glowPulseScale = 0.1f;

    readonly List<SpriteRenderer> arrows = new();
    readonly List<SpriteRenderer> glows = new();
    readonly List<Color> baseColors = new();
    float enabledAt;

    void Awake()
    {
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            arrows.Add(sr);
            baseColors.Add(sr.color);

            var go = new GameObject("Glow");
            go.transform.SetParent(sr.transform, false);
            var g = go.AddComponent<SpriteRenderer>();
            g.sprite = glowSprite != null ? glowSprite : sr.sprite;
            g.flipX = sr.flipX;
            g.flipY = sr.flipY;
            g.sharedMaterial = sr.sharedMaterial;
            g.sortingLayerID = sr.sortingLayerID;
            g.sortingOrder = sr.sortingOrder - 1;   // 화살표 바로 뒤
            glows.Add(g);
        }
    }

    void OnEnable()
    {
        enabledAt = Time.time;
        Update();   // 켜진 첫 프레임에 원래 색으로 번쩍 보이지 않게 바로 적용
    }

    void Update()
    {
        float elapsed = Time.time - enabledAt;
        float fade = fadeInTime > 0f ? Mathf.Clamp01(elapsed / fadeInTime) : 1f;
        float wave = period > 0f ? 0.5f + 0.5f * Mathf.Cos(elapsed * Mathf.PI * 2f / period) : 1f;   // 1 → 0 → 1 반복

        for (int i = 0; i < arrows.Count; i++)
        {
            var c = baseColors[i];
            c.a *= Mathf.Lerp(minAlpha, maxAlpha, wave) * fade;
            arrows[i].color = c;

            var gc = glowColor;
            gc.a = glowMaxAlpha * wave * fade;
            glows[i].color = gc;
            glows[i].transform.localScale = Vector3.one * (glowScale + glowPulseScale * wave);
        }
    }
}
