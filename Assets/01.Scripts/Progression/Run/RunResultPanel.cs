using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class RunResultPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text stageName;
        [SerializeField] private TMP_Text result;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private Button returnButton;

        internal void Show(RunData run, Action returnToParty)
        {
            stageName.text = $"스테이지  {run.CurrentStage:00}    /    {run.Stage.StageName}";
            bool victory = run.StageResult == global::BattleResult.Victory;
            result.text = victory ? "스테이지 클리어" : "게임 오버";
            if (!victory)
                result.color = new Color32(251, 156, 133, 255);

            string party = string.Join("   ·   ", run.PartyMembers.Select(member => member.DisplayName));
            summary.text = $"{party}\n전투 승리  {run.ClearedNodeIds.Count - 1}회";
            returnButton.onClick.AddListener(() => returnToParty());
            returnButton.Select();
        }
    }
}
