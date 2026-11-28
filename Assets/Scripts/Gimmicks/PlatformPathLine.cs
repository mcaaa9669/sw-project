using UnityEngine;

// 이동 발판의 경로를 게임 화면에 점선으로 표시
// - MovingPlatform과 같은 오브젝트에 붙임
// - 선은 MovingPlatform의 마커(Start Point → Points) 위치에 그대로 그려짐 (Loop면 닫힌 선)
// - 마커는 플레이 시작 순간 위치로 고정되므로, 발판이 움직여도 선은 제자리에 남음
[RequireComponent(typeof(MovingPlatform))]
public class PlatformPathLine : MonoBehaviour
{
    [Header("선")]
    [SerializeField] Color color = new Color(0.55f, 0.9f, 1f, 0.6f);
    [SerializeField, Min(0.01f)] float width = 0.06f;
    [SerializeField] bool dashed = true;
    [SerializeField, Min(0.05f)] float dashLength = 0.2f;   // 점선 한 칸 길이

    [Header("지점 표시")]
    [SerializeField] bool showPoints = true;
    [SerializeField, Min(0.01f)] float pointSize = 0.18f;

    [Header("그리기 순서 (해제하면 발판 바로 뒤에 그림)")]
    [SerializeField] bool overrideSorting = false;
    [SerializeField] string sortingLayerName = "Default";
    [SerializeField] int sortingOrder = 0;

    [Header("머티리얼 (비우면 자동 생성. 빌드에서 선이 안 보이면 Sprite-Unlit-Default 넣기)")]
    [SerializeField] Material material;

    GameObject pathRoot;

    void Start()
    {
        var platform = GetComponent<MovingPlatform>();
        Vector2[] path = platform.GetPathPoints();
        if (path.Length < 2) return;

        // 그리기 순서: 발판 렌더러 바로 뒤
        int layerId = SortingLayer.NameToID(sortingLayerName);
        int order = sortingOrder;
        if (!overrideSorting)
        {
            var r = GetComponentInChildren<Renderer>();
            if (r != null)
            {
                layerId = r.sortingLayerID;
                order = r.sortingOrder - 1;
            }
        }

        pathRoot = new GameObject($"{name}_Path");

        // 선
        var lr = pathRoot.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = platform.IsLoop;
        lr.positionCount = path.Length;
        for (int i = 0; i < path.Length; i++)
            lr.SetPosition(i, new Vector3(path[i].x, path[i].y, 0f));

        lr.startWidth = lr.endWidth = width;
        lr.startColor = lr.endColor = color;
        lr.numCapVertices = 0;
        lr.numCornerVertices = 0;
        lr.sortingLayerID = layerId;
        lr.sortingOrder = order;

        Material mat = CreateMaterial();
        if (dashed)
        {
            mat.mainTexture = MakeTexture(new[] { (Color32)Color.white, new Color32(255, 255, 255, 0) });
            lr.textureMode = LineTextureMode.Tile;
            lr.textureScale = new Vector2(1f / (dashLength * 2f), 1f);
        }
        lr.material = mat;

        // 지점 표시 (작은 네모)
        if (showPoints)
        {
            var dotTex = MakeTexture(new[] { (Color32)Color.white });
            var dotSprite = Sprite.Create(dotTex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

            foreach (var p in path)
            {
                var dot = new GameObject("Point");
                dot.transform.SetParent(pathRoot.transform, false);
                dot.transform.position = new Vector3(p.x, p.y, 0f);
                dot.transform.localScale = Vector3.one * pointSize;

                var sr = dot.AddComponent<SpriteRenderer>();
                sr.sprite = dotSprite;
                sr.color = color;
                sr.sortingLayerID = layerId;
                sr.sortingOrder = order;
            }
        }
    }

    Material CreateMaterial()
    {
        if (material != null) return new Material(material);

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        return new Material(shader);
    }

    static Texture2D MakeTexture(Color32[] pixels)
    {
        var tex = new Texture2D(pixels.Length, 1, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    void OnEnable()
    {
        if (pathRoot != null) pathRoot.SetActive(true);
    }

    void OnDisable()
    {
        if (pathRoot != null) pathRoot.SetActive(false);
    }

    void OnDestroy()
    {
        if (pathRoot != null) Destroy(pathRoot);
    }
}
