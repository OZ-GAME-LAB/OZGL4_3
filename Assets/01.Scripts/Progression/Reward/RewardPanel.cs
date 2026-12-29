using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class RewardPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform frame;
        [SerializeField] private TextMeshProUGUI stageName;
        [SerializeField] private TextMeshProUGUI gold;
        [SerializeField] private TextMeshProUGUI experience;
        [SerializeField] private RectTransform itemSection;
        [SerializeField] private RewardButton[] choices;
        [SerializeField] private Button previousPage;
        [SerializeField] private Button nextPage;
        [SerializeField] private TextMeshProUGUI pageNumber;
        [SerializeField] private Button continueButton;
        [SerializeField] private TextMeshProUGUI continueLabel;

        private IReadOnlyList<string> items;
        private Action<string> claim;
        private Action proceed;
        private int page;
        private float expandedHeight;
        private ColorBlock continueColors;
        private Color continueTextColor;

        private void Awake()
        {
            expandedHeight = frame.rect.height;
            continueColors = continueButton.colors;
            continueTextColor = continueLabel.color;
            previousPage.onClick.AddListener(() => ShowPage(page - 1));
            nextPage.onClick.AddListener(() => ShowPage(page + 1));
            continueButton.onClick.AddListener(() => proceed());
        }

        internal void Show(RunData run, Action<string> onClaim, Action onContinue)
        {
            claim = onClaim;
            proceed = onContinue;
            stageName.text = $"스테이지  {run.CurrentStage:00}    ·    {run.Stage.StageName}";
            var gains = run.LastBattleGains;
            gold.text = "+" + gains.Gold.ToString("N0", CultureInfo.InvariantCulture);
            experience.text = "+" + gains.Experience.ToString("N0", CultureInfo.InvariantCulture);

            items = run.PendingReward?.ItemIds;
            bool hasItems = items != null && items.Count > 0;
            itemSection.gameObject.SetActive(hasItems);
            // 아이템이 없으면 선택 영역만큼 패널 높이를 줄인다.
            float height = hasItems ? expandedHeight : expandedHeight - itemSection.rect.height;
            frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            continueButton.colors = hasItems ? previousPage.colors : continueColors;
            continueLabel.color = hasItems ? stageName.color : continueTextColor;
            if (hasItems)
            {
                continueLabel.text = "아이템 건너뛰기";
                ShowPage(0);
            }
            else
            {
                continueLabel.text = run.StageResult.HasValue ? "결과 보기" : "노드맵으로";
                continueButton.Select();
            }
        }

        private void ShowPage(int index)
        {
            int pageCount = (items.Count + choices.Length - 1) / choices.Length;
            page = Mathf.Clamp(index, 0, pageCount - 1);
            for (int i = 0; i < choices.Length; i++)
            {
                int itemIndex = page * choices.Length + i;
                choices[i].gameObject.SetActive(itemIndex < items.Count);
                if (itemIndex < items.Count)
                    choices[i].Bind(items[itemIndex], claim);
            }

            bool showPages = pageCount > 1;
            previousPage.gameObject.SetActive(showPages);
            nextPage.gameObject.SetActive(showPages);
            pageNumber.gameObject.SetActive(showPages);
            previousPage.interactable = page > 0;
            nextPage.interactable = page + 1 < pageCount;
            pageNumber.text = $"{page + 1} / {pageCount}";
            choices[0].GetComponent<Button>().Select();
        }
    }
}
