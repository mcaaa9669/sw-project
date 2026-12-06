using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class StageViewTrigger : MonoBehaviour
{
    [SerializeField] private StageViewController stageView;
    [SerializeField, Min(0)] private int viewIndex;
    [SerializeField] private bool oneShot;
    [SerializeField] private RespawnPoint introFallCheckpoint;

    [SerializeField] private DialoguePlayer introFallDialogue;

    private PlayerController introPlayer;
    private bool used;
    private RespawnPoint checkpoint;

    private void OnEnable()
    {
        checkpoint = GetComponent<RespawnPoint>();
        if (checkpoint != null)
            checkpoint.Reached += ActivateView;
    }

    private void OnDisable()
    {
        if (checkpoint != null)
            checkpoint.Reached -= ActivateView;
        StopListeningForIntroRespawn();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (checkpoint == null)
            ActivateView(other.GetComponentInParent<PlayerController>());
    }

    private void ActivateView(PlayerController player)
    {
        if (used || stageView == null || player == null || !stageView.ControlsPlayer(player))
            return;

        // 이미 이 구간 이후에서 시작했으면(재시도·이어하기로 1-2 이상에 들어온 경우) 아무것도 하지 않는다.
        // 그냥 두면 지나가다 닿았을 때 리스폰 지점이 1-1로 되돌아가고 첫 낙하 대사가 다시 예약된다.
        if (stageView.CurrentViewIndex >= viewIndex)
        {
            used = true;
            return;
        }

        if (introFallCheckpoint != null && !player.SetRespawnPoint(introFallCheckpoint))
            return;

        used = oneShot || introFallCheckpoint != null;
        stageView.SetView(viewIndex, introFallCheckpoint != null);

        if (introFallCheckpoint != null)
        {
            if (viewIndex == 1 && gameObject.scene.name == "Stage01")
                player.ArmIntroSpikePlacement();
            introPlayer = player;
            introPlayer.DeathRespawned += PlayIntroDialogue;
        }
    }

    private void PlayIntroDialogue()
    {
        if (!introPlayer.IsCurrentRespawnPoint(introFallCheckpoint))
        {
            StopListeningForIntroRespawn();
            return;
        }

        StopListeningForIntroRespawn();
        stageView.RevealStageBadge(viewIndex);
        introFallDialogue?.Play();
    }

    private void StopListeningForIntroRespawn()
    {
        if (introPlayer != null)
            introPlayer.DeathRespawned -= PlayIntroDialogue;
        introPlayer = null;
    }
}
