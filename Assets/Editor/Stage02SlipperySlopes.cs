using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Slippery 레이어 계단 → 투명 경사 콜라이더 — 메뉴: Tools > Stage02 > Slippery 계단에 미끄럼 경사 깔기
//
// 왜: 맵의 "사선"은 실제로는 작은 칸을 쌓은 계단이라 칸 윗면(평평)에 플레이어가 멈춰 설 수 있음.
//     PlayerController는 법선 y < 0.9(약 25.8°보다 가파름)인 면을 바닥으로 치지 않으므로,
//     계단 바깥 모서리를 잇는 경사 선(EdgeCollider2D)을 덮으면 멈출 곳 없이 끝까지 미끄러짐.
// 대상: 열린 씬에서 레이어가 "Slippery"이고 TilemapCollider2D가 켜진 타일맵 전부
//       (Stage02 기준: 2-2 (1)/Grid/2-2 grid Under의 Under Platform, Under Platform (1), 2-2 Dropper Wedge)
// 동작:
//   - 각 줄의 "윗면 칸"(바로 위 칸이 비어 있는 칸)을 가로로 이어진 덩어리로 묶음
//   - 한 줄 아래, 바로 옆에 붙은 덩어리로 이어지면 계단으로 보고 바깥 모서리끼리 선으로 이음 (오른쪽 아래 / 왼쪽 아래 둘 다)
//   - 계단 맨 위 덩어리(Λ·ㅅ 꼭대기 등)는 평평하게 남음 (Slippery라 점프는 안 됨)
//   - 다음 덩어리가 길어서 이으면 15°보다 완만해지면 그 덩어리는 "평평한 착지 구간"으로 남기고 첫 칸만 경사로 덮음
//   - 선은 타일맵 옆에 "<타일맵 이름> Slide Slope" 오브젝트로 만듦 (레이어 Slippery, 재질 Slippery, 두께 0.02)
//   - 다시 실행하면 예전 Slide Slope를 지우고 새로 만듦 → 타일을 고친 뒤 다시 누르면 됨
// Undo 한 번(Ctrl+Z)으로 되돌릴 수 있음. 씬 저장은 직접 (Ctrl+S).
public static class Stage02SlipperySlopes
{
    const string Suffix = " Slide Slope";
    const string MaterialPath = "Assets/Prefabs/Slippery.physicsMaterial2D";
    // Slippery 레이어는 각도와 상관없이 바닥으로 치지 않음(점프 불가, 마찰 0) → 완만해도 미끄러짐.
    // 다만 계단 아래 긴 바닥까지 경사로 덮지 않도록, 이보다 완만해지는 긴 덩어리는 평평한 착지 구간으로 남김
    const float MinSlideAngle = 15f;
    const float EdgeRadius = 0.02f;

    struct Run { public int row, first, last; public int Len => last - first + 1; }

    [MenuItem("Tools/Stage02/Slippery 계단에 미끄럼 경사 깔기")]
    static void Run_()
    {
        Scene scene = SceneManager.GetActiveScene();
        int slipLayer = LayerMask.NameToLayer("Slippery");
        if (slipLayer < 0) { Fail("\"Slippery\" 레이어가 없습니다."); return; }
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(MaterialPath);

        var targets = new List<Tilemap>();
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Tilemap tm in root.GetComponentsInChildren<Tilemap>(true))
                if (tm.gameObject.layer == slipLayer && tm.gameObject.activeInHierarchy &&
                    tm.TryGetComponent(out TilemapCollider2D tc) && tc.enabled)
                    targets.Add(tm);
        if (targets.Count == 0) { Fail("레이어가 Slippery인 타일맵(콜라이더 켜짐)이 없습니다."); return; }

        Undo.SetCurrentGroupName("Slippery 경사 깔기");
        int group = Undo.GetCurrentGroup();
        var log = new System.Text.StringBuilder("[Slippery 경사]\n");

        foreach (Tilemap tm in targets)
        {
            Transform parent = tm.transform.parent;
            Transform old = parent != null ? parent.Find(tm.name + Suffix) : null;
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            var chains = BuildChains(tm, out int flats);
            if (chains.Count == 0) { log.AppendLine($"- {tm.name}: 계단 없음"); continue; }

            var go = new GameObject(tm.name + Suffix) { layer = slipLayer };
            Undo.RegisterCreatedObjectUndo(go, "Slippery slope");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            foreach (List<Vector2> chain in chains)
            {
                var edge = go.AddComponent<EdgeCollider2D>();
                var local = new Vector2[chain.Count];
                for (int i = 0; i < chain.Count; i++)
                    local[i] = go.transform.InverseTransformPoint(chain[i]);
                edge.points = local;
                edge.edgeRadius = EdgeRadius;
                if (material != null) edge.sharedMaterial = material;

                var angles = new List<string>();
                for (int i = 0; i + 1 < chain.Count; i++)
                {
                    Vector2 d = chain[i + 1] - chain[i];
                    angles.Add($"{Mathf.Atan2(Mathf.Abs(d.y), Mathf.Abs(d.x)) * Mathf.Rad2Deg:0}°");
                }
                log.AppendLine($"- {tm.name}: ({chain[0].x:0.00}, {chain[0].y:0.00}) → ({chain[^1].x:0.00}, {chain[^1].y:0.00})  경사 {string.Join(", ", angles)}");
            }
            if (flats > 0) log.AppendLine($"  ({tm.name}: 길어서 평평하게 남긴 착지 구간 {flats}곳)");
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log(log.ToString());
    }

    static List<List<Vector2>> BuildChains(Tilemap tm, out int flats)
    {
        flats = 0;
        var cells = new HashSet<Vector2Int>();
        foreach (Vector3Int c in tm.cellBounds.allPositionsWithin)
            if (tm.HasTile(c)) cells.Add(new Vector2Int(c.x, c.y));

        // 윗면 칸 덩어리
        var runs = new List<Run>();
        var tops = new SortedSet<(int row, int col)>();
        foreach (var c in cells)
            if (!cells.Contains(c + Vector2Int.up)) tops.Add((c.y, c.x));
        Run cur = default; bool open = false;
        foreach (var (row, col) in tops)
        {
            if (open && row == cur.row && col == cur.last + 1) { cur.last = col; continue; }
            if (open) runs.Add(cur);
            cur = new Run { row = row, first = col, last = col }; open = true;
        }
        if (open) runs.Add(cur);

        Vector2 W(int cx, int cy) => tm.CellToWorld(new Vector3Int(cx, cy, 0));
        float cellW = Mathf.Abs(W(1, 0).x - W(0, 0).x);
        float cellH = Mathf.Abs(W(0, 1).y - W(0, 0).y);

        // 한 줄 아래, 바로 옆에 붙은 덩어리 (dir 1: 오른쪽 아래, -1: 왼쪽 아래)
        Run? Next(Run r, int dir)
        {
            foreach (Run n in runs)
                if (n.row == r.row - 1 && (dir > 0 ? n.first == r.last + 1 : n.last == r.first - 1))
                    return n;
            return null;
        }
        bool IsNextOfAny(Run r, int dir)
        {
            foreach (Run p in runs)
            {
                Run? n = Next(p, dir);
                if (n.HasValue && n.Value.row == r.row && n.Value.first == r.first) return true;
            }
            return false;
        }
        bool IsStart(Run r, int dir) => Next(r, dir).HasValue && !IsNextOfAny(r, dir);

        var chains = new List<List<Vector2>>();
        foreach (int dir in new[] { 1, -1 })
        {
            Vector2 Outer(Run r) => dir > 0 ? W(r.last + 1, r.row + 1) : W(r.first, r.row + 1);

            var starts = new Queue<Run>();
            foreach (Run r in runs)
                if (IsStart(r, dir)) starts.Enqueue(r);

            while (starts.Count > 0)
            {
                Run r = starts.Dequeue();
                // 맨 위 덩어리(꼭대기)는 평평하게 남음: 경사를 더 올리면 보이는 타일보다 높이 떠 버림
                var pts = new List<Vector2> { Outer(r) };
                while (true)
                {
                    Run? nn = Next(r, dir);
                    if (!nn.HasValue) break;
                    Run n = nn.Value;
                    float wholeAngle = Mathf.Atan2(cellH, n.Len * cellW) * Mathf.Rad2Deg;
                    if (wholeAngle >= MinSlideAngle)
                    {
                        pts.Add(Outer(n));      // 다음 덩어리 전체를 경사로
                        r = n;
                        continue;
                    }
                    // 긴 덩어리: 첫 칸만 경사로 덮고 나머지는 평평한 착지 구간
                    pts.Add(dir > 0 ? W(n.first + 1, n.row + 1) : W(n.last, n.row + 1));
                    flats++;
                    if (Next(n, dir).HasValue) starts.Enqueue(n);
                    break;
                }
                if (pts.Count >= 2) chains.Add(pts);
            }
        }
        return chains;
    }

    static void Fail(string msg) => EditorUtility.DisplayDialog("Slippery 경사 깔기", msg, "확인");
}
