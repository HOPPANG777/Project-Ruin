//=============================================================================
// File:        PuzzleClearFadeTeleport.cs
//
// Description: 퍼즐을 처음 풀면 화면을 암전한 동안 플레이어를 지정 위치로 이동시킨다.
//
// History:     12/02/2026 + Created
//
//=============================================================================
using Cysharp.Threading.Tasks;
using UnityEngine;

//=============================================================================
// Synopsis:   PuzzleClearFadeTeleport;
//                - 퍼즐 최초 클리어 이벤트 구독 (저장 복원 시에는 발생하지 않음)
//                - 암전(FadeIn) → 위치 이동 → 복귀(FadeOut)
//                - 컷신이 생기면 암전 중 동작(coveredAction)에 이어 붙인다
//=============================================================================
[DisallowMultipleComponent]
public sealed class PuzzleClearFadeTeleport : MonoBehaviour
{
    [Tooltip("최초 클리어를 감시할 퍼즐 관리자입니다.")]
    [SerializeField] private BasePuzzleManager _puzzle;
    [Tooltip("화면이 암전된 동안 플레이어를 이동시킬 위치입니다.")]
    [SerializeField] private Transform _destination;

    private void OnEnable()
    {
        if (_puzzle != null) _puzzle.OnPuzzleClearedEvent += HandleCleared;
    }

    private void OnDisable()
    {
        if (_puzzle != null) _puzzle.OnPuzzleClearedEvent -= HandleCleared;
    }

    private void HandleCleared() => TeleportAsync().Forget();

    private async UniTaskVoid TeleportAsync()
    {
        UnitPlayer player = FindFirstObjectByType<UnitPlayer>();
        if (_destination == null || player == null)
        {
            Debug.LogWarning("[PuzzleClearFadeTeleport] 도착 위치 또는 플레이어가 없습니다.", this);
            return;
        }

        IStageFlowService stageFlow = GameRoot.TryGetInstance(out GameRoot root) ? root.StageFlow : null;
        if (stageFlow == null)
        {
            MovePlayer(player);
            return;
        }

        player.TryGetComponent(out PlayerMoveController move);
        player.TryGetComponent(out PlayerInteractionController interaction);
        move?.SetCanMove(false);
        interaction?.SetCanInteract(false);
        try
        {
            // 다른 전환(씬 이동 등)이 끝날 때까지 기다렸다가 시작합니다.
            await UniTask.WaitUntil(() => !stageFlow.IsTransitioning,
                cancellationToken: this.GetCancellationTokenOnDestroy());
            await stageFlow.FadeThroughAsync(() => MovePlayer(player));
        }
        finally
        {
            move?.SetCanMove(true);
            interaction?.SetCanInteract(true);
        }
    }

    private void MovePlayer(UnitPlayer player)
    {
        if (player == null || _destination == null) return;
        player.transform.position = _destination.position;
        if (player.TryGetComponent(out Rigidbody2D body))
        {
            body.position = _destination.position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }
}
