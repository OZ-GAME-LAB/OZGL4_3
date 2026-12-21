using System;
using System.Collections;
using UnityEngine;

namespace OZGL.Progression
{
    public sealed class BattleEntryPoint : MonoBehaviour
    {
        private const float ResultDisplaySeconds = 2f;

        private static BattleSetup pendingSetup;

#if UNITY_EDITOR
        [SerializeField, Tooltip("에디터에서 전투 씬을 직접 실행할 때만 사용하는 설정입니다.")]
        private BattleSetup editorTestSetup;
#endif

        public BattleSetup Setup { get; private set; }
        public global::BattleResult? Result { get; private set; }
        public event Action<global::BattleResult> BattleEnded;

        public void ReportResult(global::BattleResult result)
        {
            ReportResult(result, Setup != null ? Setup.PlayerCurrentHp : 0);
        }

        public void ReportResult(global::BattleResult result, int remainingPlayerHp)
        {
            if (Result.HasValue)
                return;

            if (Setup != null && Setup.RunPlayer != null)
            {
                Setup.RunPlayer.SetCurrentHp(result == global::BattleResult.Defeat ? 0 : remainingPlayerHp);
                Setup.Run.FinishBattle(result);
            }

            Result = result;
            StartCoroutine(ReturnAfterResult());
            BattleEnded?.Invoke(result);
        }

        private IEnumerator ReturnAfterResult()
        {
            yield return new WaitForSecondsRealtime(ResultDisplaySeconds);
            GameFlowController.ReturnFromBattle();
        }

        internal static void Prepare(BattleSetup setup)
        {
            pendingSetup = setup;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearPendingSetup()
        {
            pendingSetup = null;
        }

        private void Awake()
        {
            Setup = pendingSetup;
            ClearPendingSetup();

#if UNITY_EDITOR
            if (Setup == null && editorTestSetup != null && editorTestSetup.IsConfigured)
                Setup = Instantiate(editorTestSetup);
#endif

            if (Setup == null)
                Debug.LogWarning("BattleSetup이 전달되지 않았습니다. 전투를 시작하려면 Main 씬에서 출전하세요.", this);
        }

        private void OnDestroy()
        {
            if (Setup != null)
                Destroy(Setup);
        }
    }
}
