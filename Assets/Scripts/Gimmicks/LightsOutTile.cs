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
    [SerializeField] Color onColor = Color.yellow;   // 스프라이트가 없을 때 색으로 표시
    [SerializeField] Color offColor = Color.gray;
    [SerializeField] bool shellCanPress = true;      // shell이 떨어져도 눌리게 할지

    public LightsOutBoard Board { get; set; }
    public int Index { get; set; }
    public bool IsOn { get; private set; }

    readonly HashSet<Collider2D> pressing = new();

    void Reset()
    {
        if (TryGetComponent(out Collider2D c)) c.isTrigger = true;
    }

    void Awake()
    {
        if (lamp == null) lamp = GetComponent<SpriteRenderer>();
    }

    public void SetOn(bool on)
    {
        IsOn = on;
        if (lamp == null) return;

        Sprite s = on ? onSprite : offSprite;
        if (s != null) lamp.sprite = s;
        else lamp.color = on ? onColor : offColor;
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