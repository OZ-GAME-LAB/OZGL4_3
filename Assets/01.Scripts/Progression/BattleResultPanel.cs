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
            if (entryPoint.Result is global::BattleResult result)
                ShowResult(result);
        }

        private void OnDisable()
        {
            if (entryPoint != null)
                entryPoint.BattleEnded -= ShowResult;
        }

        private void ShowResult(global::BattleResult result)
        {
            resultTitle.text = result == global::BattleResult.Victory ? "스테이지 클리어" : "패배";
            resultPanel.SetActive(true);
        }
    }
}
