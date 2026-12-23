using System;
using System.Linq;
using TMPro;
using UnityEngine;

namespace OZGL.Progression
{
    public sealed class NodeMapPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text stageNumber;
        [SerializeField] private TMP_Text stageName;
        [SerializeField] private TMP_Text partyMember;
        [SerializeField] private RouteView route;
        [SerializeField] private CanvasGroup input;

        internal void Show(RunData run, Action<int> enter)
        {
            stageNumber.text = $"스테이지  {run.CurrentStage:00}";
            stageName.text = run.Stage.StageName;
            partyMember.text = string.Join("\n", run.PartyMembers.Select(member => member.DisplayName));
            route.DrawMap(run, enter);
        }

        internal void LockInput()
        {
            input.interactable = false;
        }
    }
}
