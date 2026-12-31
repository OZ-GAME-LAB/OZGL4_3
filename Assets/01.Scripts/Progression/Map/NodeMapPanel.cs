using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class NodeMapPanel : MonoBehaviour
    {
        [Serializable]
        private class InventorySlot
        {
            public ItemData item;
            public Image icon;
            public TMP_Text count;

            public void Show(IReadOnlyDictionary<string, int> items)
            {
                items.TryGetValue(item.GetItemId(), out int amount);
                icon.enabled = amount > 0;
                count.text = amount > 0 ? amount.ToString() : string.Empty;
            }
        }

        [SerializeField] private TMP_Text stageNumber;
        [SerializeField] private TMP_Text stageName;
        [SerializeField] private InventorySlot[] inventory;
        [SerializeField] private TMP_Text gold;
        [SerializeField] private Button partyToggle;
        [SerializeField] private TMP_Text toggleLabel;
        [SerializeField] private GameObject partyPanel;
        [SerializeField] private RectTransform partyList;
        [SerializeField] private PartyStatusView memberPrefab;
        [SerializeField] private TMP_Text experience;
        [SerializeField] private ScrollRect mapScroll;
        [SerializeField] private RouteView route;
        [SerializeField] private CanvasGroup input;

        private readonly List<PartyStatusView> memberViews = new();

        private void OnEnable() => partyToggle.onClick.AddListener(ToggleParty);
        private void OnDisable() => partyToggle.onClick.RemoveListener(ToggleParty);

        private void ToggleParty()
        {
            bool open = !partyPanel.activeSelf;
            partyPanel.SetActive(open);
            toggleLabel.text = open ? "파티 접기" : "파티 열기";
        }

        internal void Show(RunData run, Action<int> enter)
        {
            input.interactable = true;
            stageNumber.text = $"스테이지  {run.CurrentStage:00}";
            stageName.text = run.Stage.StageName;
            gold.text = run.Gold.ToString("N0", CultureInfo.InvariantCulture);
            experience.text = run.Experience.ToString("N0", CultureInfo.InvariantCulture);
            foreach (var slot in inventory)
                slot.Show(run.Items);
            ShowParty(run.PartyMembers);

            // 화면 폭에 따라 달라지는 양피지 높이를 확정한 뒤, 진입 시에만 경로에 초점을 맞춘다.
            Canvas.ForceUpdateCanvases();
            mapScroll.StopMovement();
            float focus = route.DrawMap(run, enter);
            float height = mapScroll.content.rect.height;
            float visible = mapScroll.viewport.rect.height;
            mapScroll.verticalNormalizedPosition = height > visible
                ? Mathf.Clamp01((focus * height - visible * 0.5f) / (height - visible))
                : 0f;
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
