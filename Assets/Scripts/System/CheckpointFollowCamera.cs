using UnityEngine;

// 임시 카메라: 플레이어의 현재 부활 지점이 지정한 체크포인트일 때만 카메라를 플레이어 중심으로 따라가게 함
// - StageViewController(실행 순서 110)가 카메라를 놓은 뒤에 덮어씀
// - 다른 체크포인트에 닿으면(예: 히든 스테이지 출구로 2-3 시작에 도착) 자동으로 원래 카메라로 돌아감
[DefaultExecutionOrder(120)]
public class CheckpointFollowCamera : MonoBehaviour
{
    [SerializeField] Camera targetCamera;
    [SerializeField] PlayerController player;
    [Tooltip("이 체크포인트가 현재 부활 지점일 때 따라감")]
    [SerializeField] RespawnPoint checkpoint;
    [Tooltip("따라갈 때 카메라 크기 (0이면 기존 크기 유지)")]
    [SerializeField, Min(0f)] float orthographicSize = 0f;
    [Tooltip("따라가는 부드러움 (클수록 빨리 붙음, 0이면 즉시)")]
    [SerializeField, Min(0f)] float followSharpness = 12f;
    [Tooltip("켜면 플레이어를 따라가지 않고 Fixed Center 위치에 카메라를 고정")]
    [SerializeField] bool fixedPosition;
    [SerializeField] Vector2 fixedCenter;

    bool following;
    Vector2 current;

    void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
    }

    void LateUpdate()
    {
        if (targetCamera == null || player == null || checkpoint == null) return;

        bool active = player.IsCurrentRespawnPoint(checkpoint);
        if (!active)
        {
            following = false;
            return;
        }

        // StageViewController가 매 프레임 카메라를 제자리로 돌려놓으므로, 보간 기준은 직접 기억한 위치를 씀
        Transform cam = targetCamera.transform;
        Vector2 goal = fixedPosition ? fixedCenter : (Vector2)player.transform.position;
        if (!following || followSharpness <= 0f)
            current = goal;
        else
            current = Vector2.Lerp(current, goal, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
        cam.position = new Vector3(current.x, current.y, cam.position.z);
        following = true;

        if (orthographicSize > 0f)
            targetCamera.orthographicSize = orthographicSize;
    }
}
