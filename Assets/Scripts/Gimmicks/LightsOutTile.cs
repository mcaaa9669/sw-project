using System.Collections.Generic;
using UnityEngine;

// 라이츠 아웃 칸(램프) 하나. 불을 켜고 끄는 건 LightsOutBoard가 함 (자기 + 양옆/상하)
// - Press By Stepping 켬: 이 칸을 밟으면 눌림 (트리거 콜라이더 필요)
// - Press By Stepping 끔: 램프 표시만. 따로 둔 버튼(PressureButton)이 LightsOutBoard.Press(번호)를 호출
public class LightsOutTile : MonoBehaviour
{
    [SerializeField] bool pressByStepping = true;
    [SerializeField] SpriteRenderer lamp;     // 불 표시용 (비우면 자기 SpriteRenderer)
    [SerializeField] Sprite onSprite;
    [SerializeField] Sprite offSprite;
    [SerializeField] Animator onAnimation;    // 켜졌을 때 재생할 애니메이션 (비우면 자기 Animator 자동 사용, 없으면 onSprite)
    [SerializeField] Color onColor = Color.yellow;   // 스프라이트가 없을 때 색으로 표시
    [SerializeField] Color offColor = Color.gray;
    [SerializeField] bool shellCanPress = true;      // shell이 떨어져도 눌리게 할지

    public LightsOutBoard Board { get; set; }
    public int Index { get; set; }
    public bool IsOn { get; private set; }
    AudioClip torchOnSound;
    AudioClip torchOffSound;
    AudioSource flameSource;
    bool hasReceivedState;

    internal void ConfigureTransitionSounds(AudioClip on, AudioClip off)
    {
        torchOnSound = on;
        torchOffSound = off;
    }


    readonly HashSet<Collider2D> pressing = new();

    void Reset()
    {
        if (TryGetComponent(out Collider2D c)) c.isTrigger = true;
    }

    void Awake()
    {
        if (lamp == null) lamp = GetComponent<SpriteRenderer>();
        if (onAnimation == null) onAnimation = GetComponent<Animator>();
    }

    public void SetOn(bool on) => SetOn(on, true);

    internal void SetOn(bool on, bool playSound)
    {
        bool changed = hasReceivedState && IsOn != on;
        hasReceivedState = true;
        IsOn = on;
        if (changed && playSound)
            SHELLSFX8.PlayAttached(this, on ? torchOnSound : torchOffSound, 0.25f, ref flameSource);

        // 켜짐 = 애니메이션 재생, 꺼짐 = 애니메이션 멈추고 offSprite 표시
        if (onAnimation != null)
        {
            onAnimation.enabled = on;
            if (on && lamp != null)
            {
                lamp.color = Color.white;
                if (onSprite != null) lamp.sprite = onSprite;
                return;
            }   // 켜진 모습은 애니메이션이 그림
        }

        if (lamp == null) return;

        Sprite s = on ? onSprite : offSprite;
        if (s != null)
        {
            lamp.sprite = s;
            lamp.color = Color.white;   // 이미지를 쓸 때는 원래 색 그대로
        }
        else if (onAnimation != null)
        {
            // 애니메이션은 있는데 꺼진 이미지가 없으면 마지막 불꽃 프레임이 그대로 남음
            Debug.LogWarning($"[LightsOutTile] {name}: Off Sprite가 비어 있어서 꺼진 이미지로 바꿀 수 없음", this);
        }
        else
        {
            lamp.color = on ? onColor : offColor;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!pressByStepping || !CanPress(other) || !pressing.Add(other)) return;

        // 처음 올라선 순간에만 1번 누름 (계속 서 있어도 다시 안 눌림)
        if (pressing.Count == 1)
            Board?.Press(Index);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        pressing.Remove(other);
    }

    bool CanPress(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null) return !player.IsSoul;   // 영혼은 현실 칸을 못 누름 (원하면 지우기)
        return shellCanPress && other.GetComponentInParent<Shell>() != null;
    }
}