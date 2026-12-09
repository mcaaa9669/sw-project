using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum GameEventMoment
{
    PlayerDied,         // 죽는 순간 (영혼세계로 가든 바로 부활하든)
    SoulWorldEntered,   // 영혼세계 진입
    ReturnedToReality,  // 영혼세계 → 현실 복귀 (시간 종료, E키 모두)
    DeathLimitReached,  // 죽어서 구간 사망 제한에 딱 도달 (HUD "DEATHS : 3 / 3", 다음에 죽으면 게임오버)
}

// 게임 속 순간(사망 / 영혼세계 진입 / 현실 복귀)이 "처음" 왔을 때 연결한 동작을 한 번 실행
// 예) 1-3 영혼세계 첫 진입 → 대사 재생 (DialoguePlayer.Play)
//     1-4 첫 죽음 → 토스트 표시 (ToastTrigger.Show)
//
// 쓰는 법 (씬에 빈 오브젝트 하나)
//   1. 이 컴포넌트를 붙이고 Moment(언제)를 고른다.
//   2. 조건 (비우면 조건 없음). 조건에 안 맞으면 무시하고 다음 번을 기다린다.
//      - Required Respawn Point : 이 체크포인트 구간에 있을 때만 (예: 1-4 = Point 1-3)
//      - Death Types            : PlayerDied / DeathLimitReached일 때 이 원인으로 죽었을 때만
//   3. Delay : 그 순간부터 몇 초 뒤에 실행 (죽는 연출과 겹치지 않게)
//   4. On Triggered 에 실행할 것을 연결 (+ → 오브젝트 드래그 → 함수 선택)
//
// Once Per Session : 켜면 재시도로 씬을 다시 불러와도 다시 실행하지 않는다 (게임을 끄면 초기화)
// 사망 제한으로 게임오버가 되는 죽음에서는 실행하지 않는다.
public sealed class GameEventHook : MonoBehaviour
{
    [SerializeField] GameEventMoment moment = GameEventMoment.PlayerDied;

    [Header("조건 (비우면 조건 없음)")]
    [SerializeField, Tooltip("이 체크포인트가 현재 부활 지점일 때만 (= 그 구간에 있을 때만)")]
    RespawnPoint requiredRespawnPoint;
    [SerializeField, Tooltip("PlayerDied일 때만 사용. 비우면 어떤 원인이든")]
    DeathType[] deathTypes;

    [Header("실행")]
    [SerializeField, Min(0f)] float delay = 0.5f;
    [SerializeField] bool oncePerSession = true;
    [SerializeField] UnityEvent onTriggered;

    static readonly HashSet<string> fired = new();

    // 플레이 시작 때, 그리고 타이틀에서 새 게임/이어하기로 들어갈 때(TitleSaveMenu.EnterGame) 비운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetFired() => fired.Clear();

    string Key => gameObject.scene.name + "/" + name;

    PlayerController player;
    SoulWorldController soulWorld;
    bool subscribed;
    bool done;
    Coroutine pending;

    void Start()
    {
        if (oncePerSession && fired.Contains(Key))
        {
            done = true;
            return;
        }

        player = FindFirstObjectByType<PlayerController>();
        soulWorld = FindFirstObjectByType<SoulWorldController>();
        Subscribe();
    }

    void OnDestroy() => Unsubscribe();

    void Subscribe()
    {
        switch (moment)
        {
            case GameEventMoment.PlayerDied:
            case GameEventMoment.DeathLimitReached:
                if (player == null) { Warn("PlayerController"); return; }
                player.Died += OnDied;
                break;
            case GameEventMoment.SoulWorldEntered:
                if (soulWorld == null) { Warn("SoulWorldController"); return; }
                soulWorld.OnSoulWorldEntered += OnMoment;
                break;
            case GameEventMoment.ReturnedToReality:
                if (soulWorld == null) { Warn("SoulWorldController"); return; }
                soulWorld.OnReturnRequested += OnMoment;
                break;
        }
        subscribed = true;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        if (player != null) player.Died -= OnDied;
        if (soulWorld != null)
        {
            soulWorld.OnSoulWorldEntered -= OnMoment;
            soulWorld.OnReturnRequested -= OnMoment;
        }
    }

    void Warn(string what) =>
        Debug.LogWarning($"[GameEventHook] {name}: 씬에서 {what}를 찾지 못했습니다.", this);

    void OnDied(DeathType deathType)
    {
        if (deathTypes != null && deathTypes.Length > 0 && System.Array.IndexOf(deathTypes, deathType) < 0)
            return;
        OnMoment();
    }

    void OnMoment()
    {
        if (done || pending != null) return;
        if (requiredRespawnPoint != null && (player == null || !player.IsCurrentRespawnPoint(requiredRespawnPoint)))
            return;
        pending = StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return null;      // 사망/전환 처리가 끝난 다음 프레임에 실행
        if (delay > 0f) yield return new WaitForSeconds(delay);
        pending = null;

        if (soulWorld != null && soulWorld.IsGameOverPending) yield break;
        // 사망 횟수는 죽음 처리 안에서 올라가므로, 한 프레임 뒤인 여기서 확인 (아직 아니면 다음 죽음을 기다림)
        if (moment == GameEventMoment.DeathLimitReached &&
            (soulWorld == null || !soulWorld.HasSectionDeathLimit || !soulWorld.NextDeathExceedsLimit))
            yield break;

        done = true;
        if (oncePerSession) fired.Add(Key);
        Unsubscribe();
        onTriggered.Invoke();
    }
}
