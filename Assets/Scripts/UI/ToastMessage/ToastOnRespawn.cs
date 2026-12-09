using UnityEngine;

// 플레이어가 죽었다가 체크포인트에서 부활하면 토스트를 띄움 (한 번만)
// 예) 1-1에서 처음 죽은 뒤 "가시에 닿으면 shell이 고정된다" 힌트
//     1-2에서 톱니에 죽은 뒤 "톱니바퀴에 닿으면 shell이 떨어진다" 힌트
//
// 쓰는 법
//   1. 빈 GameObject에 이 컴포넌트를 붙이고 Toast에 띄울 ToastObject를 넣는다.
//      (ToastObject는 Show On Enter를 꺼 둔다)
//   2. 언제부터 죽음을 셀지 정한다.
//      - Arm On Start 켬 : 씬 시작부터 센다
//      - Arm On Start 끔 : Arm()이 호출된 뒤부터 센다 (예: First Fall 대사의 On Finished → Arm)
//        → 인트로 낙하처럼 연출로 정해진 죽음을 빼고 싶을 때
//   3. 조건 (둘 다 비우면 아무 죽음에나 반응). 조건에 안 맞는 죽음은 무시하고 다음 죽음을 기다린다.
//      - Required Respawn Point : 이 지점에서 부활했을 때만 (= 그 구간에서 죽었을 때만)
//      - Death Types            : 이 원인으로 죽었을 때만 (예: saw)
//
// ※ 영혼세계로 들어가는 죽음(1-3부터)은 체크포인트 부활이 아니라서 여기서 잡히지 않는다.
public sealed class ToastOnRespawn : MonoBehaviour
{
    [SerializeField] ToastTrigger toast;
    [SerializeField] bool armOnStart = false;
    [SerializeField, Tooltip("비워 두면 어디서 부활해도 띄움")]
    RespawnPoint requiredRespawnPoint;
    [SerializeField, Tooltip("비워 두면 어떤 원인으로 죽어도 띄움")]
    DeathType[] deathTypes;

    PlayerController player;
    bool armed;
    bool done;

    void Start()
    {
        if (armOnStart) Arm();
    }

    // UnityEvent(대사 On Finished 등)에서 호출 가능
    public void Arm()
    {
        if (armed || done) return;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogWarning("[ToastOnRespawn] 씬에서 PlayerController를 찾지 못했습니다.", this);
            return;
        }
        armed = true;
        player.DeathRespawned += OnRespawned;
    }

    void OnRespawned()
    {
        if (!Matches()) return;     // 다른 구간 / 다른 원인으로 죽음 → 이번 건 무시하고 계속 기다림

        Disarm();
        done = true;
        if (toast != null) toast.Show();
    }

    bool Matches()
    {
        if (requiredRespawnPoint != null && !player.IsCurrentRespawnPoint(requiredRespawnPoint))
            return false;
        if (deathTypes == null || deathTypes.Length == 0)
            return true;
        foreach (DeathType type in deathTypes)
        {
            if (type == player.LastDeathType) return true;
        }
        return false;
    }

    void Disarm()
    {
        if (armed && player != null) player.DeathRespawned -= OnRespawned;
        armed = false;
    }

    void OnDestroy() => Disarm();
}
