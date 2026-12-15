using System;
using System.Collections;
using UnityEngine;

namespace OZGL.Progression
{
    public sealed class BattleEntryPoint : MonoBehaviour
    {
        private const float ResultDisplaySeconds = 2f;

        private static BattleSetup pendingSetup;

        public BattleSetup Setup { get; private set; }
        public BattleResult? Result { get; private set; }
        public event Action<BattleResult> BattleEnded;

        public void ReportResult(BattleResult result)
        {
            if (Result.HasValue)
                return;

            Result = result;
            StartCoroutine(ReturnToPartySetupAfterResult());
            BattleEnded?.Invoke(result);
        }

        private IEnumerator ReturnToPartySetupAfterResult()
        {
            yield return new WaitForSecondsRealtime(ResultDisplaySeconds);
            GameFlowController.ReturnToPartySetup();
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
        }

        private void OnDestroy()
        {
            if (Setup != null)
                Destroy(Setup);
        }
    }
}
