using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// 라이츠 아웃 퍼즐 보드
// - 칸을 누르면 자기 + 상하좌우 칸의 불이 반전
// - 모든 불을 끄면(또는 켜면) onSolved 실행 → 발판 SetActive(true) 연결
public class LightsOutBoard : MonoBehaviour
{
    [Header("보드")]
    [SerializeField] int columns = 8;
    [SerializeField] int rows = 1;
    [Tooltip("왼쪽 위부터 오른쪽으로, 줄 단위 순서 (rows x columns 개)")]
    [SerializeField] List<LightsOutTile> tiles = new();
    [SerializeField] List<Lever> stateLevers = new();
    [SerializeField] AudioClip torchOnSound;
    [SerializeField] AudioClip torchOffSound;
    [SerializeField] AudioClip solvedSound;
    [SerializeField] AudioClip progressDoSound;
    [SerializeField] AudioClip progressReSound;
    [SerializeField] AudioClip progressMiSound;
    [SerializeField] AudioClip progressFaSound;

    [Header("시작 상태")]
    [Tooltip("1 = 켜짐, 0 = 꺼짐. 줄은 / 로 구분. 예) 3x3: 010/111/010")]
    [SerializeField] string startPattern = "10011001";
    [Tooltip("0보다 크면 startPattern 대신, 다 꺼진 상태에서 무작위로 이만큼 눌러 섞음 (항상 풀 수 있음)")]
    [SerializeField] int scrambleMoves = 0;

    [Header("목표")]
    [SerializeField] bool goalAllOn = false;   // false: 전부 끄기, true: 전부 켜기
    [SerializeField] bool lockWhenSolved = true;

    [Header("풀었을 때")]
    public UnityEvent onSolved;   // 여기에 발판 GameObject.SetActive(true) 연결

    bool[] lights;
    bool[] leverPositions;
    bool solved;
    AudioSource progressAudioSource;

    public bool IsSolved => solved;

    void Awake()
    {
        if (solvedSound == null && gameObject.scene.name == "Stage01")
            solvedSound = Resources.Load<AudioClip>("SHELL_SFX/stage01_torch_puzzle_complete");

        for (int i = 0; i < tiles.Count; i++)
        {
            if (tiles[i] == null) continue;
            tiles[i].Board = this;
            tiles[i].Index = i;
            tiles[i].ConfigureTransitionSounds(torchOnSound, torchOffSound);
        }
        foreach (Lever lever in stateLevers)
            if (lever != null) lever.EnableLocalInteractionSound();
    }

    void Start()
    {
        ResetBoard();
    }

    // 다시 시작 버튼 등에 연결 가능
    public void ResetBoard()
    {
        StopAllCoroutines();
        solved = false;
        lights = new bool[columns * rows];

        if (scrambleMoves > 0)
        {
            for (int i = 0; i < lights.Length; i++) lights[i] = goalAllOn;
            for (int m = 0; m < scrambleMoves; m++) Toggle(Random.Range(0, lights.Length));
            if (IsGoal()) Toggle(Random.Range(0, lights.Length));   // 섞었는데 이미 정답이면 한 번 더
        }
        else
        {
            string flat = startPattern.Replace("/", "").Replace(" ", "");
            for (int i = 0; i < lights.Length; i++)
                lights[i] = i < flat.Length && flat[i] == '1';
        }

        Refresh(false);
        InitializeLeverPositions();
    }

    // 칸 번호는 0부터 (왼쪽 첫 칸 = 0). PressureButton의 onPressed에서 바로 호출 가능
    public void Press(int index)
    {
        if (solved && lockWhenSolved)
        {
            if (leverPositions != null && index >= 0 && index < leverPositions.Length &&
                index < stateLevers.Count && stateLevers[index] != null)
                stateLevers[index].SetPulledWithoutEvents(leverPositions[index]);
            return;
        }
        if (index < 0 || index >= lights.Length) return;

        if (leverPositions != null && index < leverPositions.Length &&
            index < stateLevers.Count && stateLevers[index] != null)
        {
            Lever lever = stateLevers[index];
            bool pulled = lever.IsPulled;
            leverPositions[index] = pulled;
        }
        Toggle(index);
        Refresh();



        if (!solved && IsGoal())
        {
            solved = true;
            SHELLGimmickVFX.InvokeWithPlatformReveal(onSolved, this, null);
            SHELLSoundAuto.PlayEffect(solvedSound);   // 숨겨진 발판이 켜지면 등장 이펙트 자동 재생
        }
        else if (!solved)
        {
            PlayProgressSound(CountLitTorches());
        }
    }

    int CountLitTorches()
    {
        int count = 0;
        foreach (bool lit in lights)
            if (lit) count++;
        return count;
    }

    void PlayProgressSound(int litCount)
    {
        AudioClip cue = litCount switch
        {
            >= 6 => progressFaSound,
            5 => progressMiSound,
            4 => progressReSound,
            >= 2 => progressDoSound,
            _ => null
        };

        if (cue != null)
            StartCoroutine(PlayProgressCue(cue));
    }

    IEnumerator PlayProgressCue(AudioClip cue)
    {
        yield return new WaitForSeconds(0.16f);
        if (!solved)
            SHELLSFX8.PlayAttached(this, cue, 1f, ref progressAudioSource);
    }

    void Toggle(int index)
    {
        int x = index % columns;
        int y = index / columns;

        Flip(x, y);
        Flip(x - 1, y);
        Flip(x + 1, y);
        Flip(x, y - 1);
        Flip(x, y + 1);
    }

    void Flip(int x, int y)
    {
        if (x < 0 || x >= columns || y < 0 || y >= rows) return;
        int i = y * columns + x;
        lights[i] = !lights[i];
    }

    bool IsGoal()
    {
        foreach (bool on in lights)
            if (on != goalAllOn) return false;
        return true;
    }

    void InitializeLeverPositions()
    {
        leverPositions = (bool[])lights.Clone();
        for (int i = 0; i < stateLevers.Count && i < leverPositions.Length; i++)
            if (stateLevers[i] != null)
                stateLevers[i].SetPulledWithoutEvents(leverPositions[i]);
    }

    void Refresh(bool playSounds = true)
    {
        for (int i = 0; i < tiles.Count && i < lights.Length; i++)
            if (tiles[i] != null) tiles[i].SetOn(lights[i], playSounds);

    }

#if UNITY_EDITOR
    // 인스펙터 값이 바뀔 때 칸 개수·풀 수 있는지 검사
    void OnValidate()
    {
        columns = Mathf.Max(1, columns);
        rows = Mathf.Max(1, rows);

        if (tiles.Count != columns * rows)
            Debug.LogWarning($"[LightsOutBoard] 칸 수가 {columns * rows}개여야 하는데 {tiles.Count}개 연결됨", this);

        if (scrambleMoves <= 0 && !IsSolvable())
            Debug.LogWarning($"[LightsOutBoard] 시작 패턴 '{startPattern}'은 풀 수 없는 배치예요. 패턴을 바꿔 주세요.", this);
    }

    // GF(2) 가우스 소거: 누를 칸 조합으로 목표 상태에 도달할 수 있는지
    bool IsSolvable()
    {
        int n = columns * rows;
        string flat = startPattern.Replace("/", "").Replace(" ", "");
        var m = new bool[n, n + 1];

        for (int i = 0; i < n; i++)
        {
            int x = i % columns, y = i / columns;
            m[i, i] = true;
            if (x > 0) m[i - 1, i] = true;
            if (x < columns - 1) m[i + 1, i] = true;
            if (y > 0) m[i - columns, i] = true;
            if (y < rows - 1) m[i + columns, i] = true;

            bool start = i < flat.Length && flat[i] == '1';
            m[i, n] = start != goalAllOn;   // 바꿔야 하는 칸
        }

        int row = 0;
        for (int col = 0; col < n && row < n; col++)
        {
            int pivot = -1;
            for (int r = row; r < n; r++) if (m[r, col]) { pivot = r; break; }
            if (pivot < 0) continue;

            for (int c = 0; c <= n; c++) (m[row, c], m[pivot, c]) = (m[pivot, c], m[row, c]);
            for (int r = 0; r < n; r++)
                if (r != row && m[r, col])
                    for (int c = 0; c <= n; c++) m[r, c] ^= m[row, c];
            row++;
        }

        // 0 = 1 같은 모순된 줄이 있으면 풀 수 없음
        for (int r = row; r < n; r++) if (m[r, n]) return false;
        return true;
    }
#endif
}