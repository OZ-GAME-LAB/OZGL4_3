using Cysharp.Threading.Tasks;
using UnityEngine;

[RequireComponent(typeof(Canvas))]
public class SceneUIRoot : MonoBehaviour
{
    private Canvas canvas;
    private Camera mainCamera;
    private UIManager uiManager;

    private void Start()
    {
        canvas = GetComponent<Canvas>();
        mainCamera = Camera.main;
        uiManager = UIManager.Instance;

        if (uiManager == null)
        {
            Debug.LogError(
                "UIManager가 배치되어 있지 않습니다.",
                this);

            return;
        }

        if (mainCamera == null)
        {
            Debug.LogError(
                "메인 카메라를 확인하세요.",
                this);

            return;
        }

        if (!uiManager.RegisterCanvas(canvas))
            return;

        FollowLoop().Forget();
    }

    private async UniTask FollowLoop()
    {
        while (true)
        {
            bool canceled = await UniTask.Yield(
                    PlayerLoopTiming.PostLateUpdate,
                    destroyCancellationToken)
                .SuppressCancellationThrow();

            if (canceled)
                return;

            if (!isActiveAndEnabled ||
                uiManager == null ||
                uiManager.CurrentCanvas != canvas ||
                mainCamera == null)
            {
                continue;
            }

            for (int i = 0; i < uiManager.EnemyPanelCount; i++)
            {
                EnemyIntentPanel panel =
                    uiManager.GetEnemyPanel(i);

                if (panel != null && panel.IsInUse)
                    panel.RefreshPosition(mainCamera);
            }
        }
    }

    private void OnDestroy()
    {
        if (uiManager != null)
            uiManager.UnregisterCanvas(canvas);
    }
}