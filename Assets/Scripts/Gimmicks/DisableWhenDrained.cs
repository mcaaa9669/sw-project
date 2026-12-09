using UnityEngine;

// 지정한 PoisonLower의 배수가 끝나면 이 오브젝트를 끔
// - 예: 2-2 구덩이 위 투명 바닥 — 천장 레버로 구덩이 물까지 다 빠지면 사라져서 구덩이로 내려갈 수 있게 됨
public class DisableWhenDrained : MonoBehaviour
{
    [SerializeField] PoisonLower drain;     // 끝나기를 기다릴 배수 (같은 오브젝트에 여러 개면 그중 하나를 지정)

    void Update()
    {
        if (drain != null && drain.IsDrained)
            gameObject.SetActive(false);
    }
}
