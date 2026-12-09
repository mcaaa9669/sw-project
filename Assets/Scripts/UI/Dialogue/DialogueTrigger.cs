using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 영역 대사: 플레이어가 이 영역에 처음 닿으면 대사를 한 번만 재생한다.
// 예) Stage01 1-2에서 독이 처음 나오는 곳 앞에 두고 독 설명하기
//
// 쓰는 법 (씬에 빈 오브젝트 하나만 추가)
//   1. 빈 GameObject를 만들어 대사가 나올 위치에 놓는다.
//   2. BoxCollider2D를 붙이고 Is Trigger를 켠 뒤, 상자 크기를 맞춘다.
//   3. 이 컴포넌트(DialogueTrigger)를 붙이고 아래 둘 중 하나를 넣는다.
//        Script          : 대본 파일(Assets/Data/Dialogue/*.txt)을 바로 넣기 — 대화창은 씬에서 자동으로 찾음
//        Dialogue Player : 씬에 이미 있는 DialoguePlayer를 재사용 (FakePlatform처럼). 넣으면 이쪽이 우선
//
// 재시도로 씬을 다시 불러와도, 게임을 켜 둔 동안 이미 본 대사는 다시 나오지 않는다. (Once Per Session)
// 영혼 상태로 닿으면 재생하지 않고, 몸으로 다시 닿을 때 재생한다.
[RequireComponent(typeof(Collider2D))]
public sealed class DialogueTrigger : MonoBehaviour
{
    [SerializeField, Tooltip("재생할 대본 (Assets/Data/Dialogue/*.txt)")]
    TextAsset script;
    [SerializeField, Tooltip("씬에 있는 DialoguePlayer를 재사용할 때만 넣는다. 넣으면 Script보다 우선")]
    DialoguePlayer dialoguePlayer;
    [SerializeField, Tooltip("비워 두면 씬에서 자동으로 찾는다 (Script를 쓸 때만 필요)")]
    DialogueBox dialogueBox;
    [SerializeField, Min(0f), Tooltip("영역에 닿은 뒤 대사가 뜨기까지 대기(초)")]
    float delay = 0f;
    [SerializeField, Tooltip("켜면 재시도·씬 재시작 뒤에도 다시 나오지 않는다 (게임을 끄면 초기화)")]
    bool oncePerSession = true;

    static readonly HashSet<string> played = new();

    // 플레이 시작 때, 그리고 타이틀에서 새 게임/이어하기로 들어갈 때(TitleSaveMenu.EnterGame) 비운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetPlayed() => played.Clear();

    bool used;

    string Key => gameObject.scene.name + "/" + name;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead || player.IsSoul) return;
        if (oncePerSession && played.Contains(Key)) { used = true; return; }

        if (dialoguePlayer == null && !FindDialogueBox()) return;

        used = true;
        if (oncePerSession) played.Add(Key);
        StartCoroutine(Play());
    }

    bool FindDialogueBox()
    {
        if (script == null)
        {
            Debug.LogWarning("[DialogueTrigger] Script 또는 Dialogue Player를 넣어 주세요.", this);
            return false;
        }
        if (dialogueBox == null)
            dialogueBox = FindFirstObjectByType<DialogueBox>(FindObjectsInactive.Include);
        if (dialogueBox == null)
            Debug.LogWarning("[DialogueTrigger] 씬에 대화창(DialogueBoxCanvas)이 없어 대사를 재생할 수 없습니다.", this);
        return dialogueBox != null;
    }

    IEnumerator Play()
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        if (dialoguePlayer != null)
        {
            // DialoguePlayer는 대화창이 열려 있으면 재생을 건너뛰므로, 닫힐 때까지 기다린다.
            while (DialogueBusy()) yield return null;
            dialoguePlayer.Play();
            yield break;
        }

        while (dialogueBox.IsOpen) yield return null;   // 다른 대사가 떠 있으면 끝난 뒤에
        yield return dialogueBox.Play(DialogueParser.Parse(script.text));
    }

    bool DialogueBusy()
    {
        if (dialogueBox == null)
            dialogueBox = FindFirstObjectByType<DialogueBox>(FindObjectsInactive.Include);
        return dialogueBox != null && dialogueBox.IsOpen;
    }
}
