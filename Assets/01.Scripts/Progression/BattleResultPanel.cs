using TMPro;
using UnityEngine;

namespace OZGL.Progression
{
    public sealed class BattleResultPanel : MonoBehaviour
    {
        [SerializeField] private BattleEntryPoint entryPoint;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultTitle;

        private void OnEnable()
        {
            if (entryPoint == null)
                return;

            entryPoint.BattleEnded += ShowResult;
            if (entryPoint.Result is BattleResult result)
                ShowResult(result);
        }

        private void OnDisable()
        {
            if (entryPoint != null)
                entryPoint.BattleEnded -= ShowResult;
        }

        private void ShowResult(BattleResult result)
        {
            resultTitle.text = result == BattleResult.Victory ? "Stage Clear" : "Game Over";
            resultPanel.SetActive(true);
        }
    }
}
