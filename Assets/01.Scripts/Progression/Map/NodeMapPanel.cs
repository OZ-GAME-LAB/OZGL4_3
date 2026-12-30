using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace OZGL.Progression
{
    public sealed class NodeMapPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text stageNumber;
        [SerializeField] private TMP_Text stageName;
        [SerializeField] private RectTransform partyList;
        [SerializeField] private PartyStatusView memberPrefab;
        [SerializeField] private TextMeshProUGUI gold;
        [SerializeField] private RouteView route;
        [SerializeField] private CanvasGroup input;

        private readonly List<PartyStatusView> memberViews = new();

        internal void Show(RunData run, Action<int> enter)
        {
            input.interactable = true;
            stageNumber.text = $"스테이지  {run.CurrentStage:00}";
            stageName.text = run.Stage.StageName;
            gold.text = run.Gold.ToString("N0", CultureInfo.InvariantCulture);
            ShowParty(run.PartyMembers);
            route.DrawMap(run, enter);
        }

        private void ShowParty(IReadOnlyList<RunPartyMember> members)
        {
            while (memberViews.Count < members.Count)
                memberViews.Add(Instantiate(memberPrefab, partyList));

            for (int i = 0; i < memberViews.Count; i++)
            {
                var view = memberViews[i];
                view.gameObject.SetActive(i < members.Count);
                if (i < members.Count)
                    view.Show(members[i]);
            }
        }

        internal void LockInput()
        {
            input.interactable = false;
        }
    }
}
