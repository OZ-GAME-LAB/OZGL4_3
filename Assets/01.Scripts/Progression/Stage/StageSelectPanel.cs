using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class StageSelectPanel : MonoBehaviour
    {
        [SerializeField] private StageData[] availableStages;
        [SerializeField] private StageButton buttonPrefab;
        [SerializeField] private RectTransform content;
        [SerializeField] private TMP_Text stageName;
        [SerializeField] private TMP_Text description;
        [SerializeField] private Image stageImage;
        [SerializeField] private RouteView preview;
        [SerializeField] private Button departButton;
        [SerializeField] private Button backButton;

        private readonly List<StageButton> buttons = new();
        public StageData SelectedStage { get; private set; }

        internal void Initialize(Action<StageData> startRun, Action back)
        {
            backButton.onClick.AddListener(() => back());
            departButton.onClick.AddListener(() =>
            {
                if (SelectedStage != null && departButton.interactable && SelectedStage.GetLaunchError() == null)
                    startRun(SelectedStage);
            });
        }

        internal void Show()
        {
            if (buttons.Count == 0)
            {
                var ids = new HashSet<int>();
                foreach (var stage in availableStages)
                {
                    if (stage == null || !ids.Add(stage.StageId))
                        continue;

                    var button = Instantiate(buttonPrefab, content);
                    button.Bind(stage, Select);
                    buttons.Add(button);
                    if (SelectedStage == null && stage.GetLaunchError() == null)
                        SelectedStage = stage;
                }
            }

            if (SelectedStage == null && buttons.Count > 0)
                SelectedStage = buttons[0].Stage;
            Select(SelectedStage);
            (departButton.interactable ? departButton : backButton).Select();
        }

        private void Select(StageData stage)
        {
            SelectedStage = stage;
            foreach (var button in buttons)
                button.Highlight(stage);

            var error = stage != null ? stage.GetLaunchError() : "출전 가능한 스테이지가 없습니다.";
            departButton.interactable = error == null;
            stageName.text = stage != null ? stage.StageName : "스테이지 없음";
            description.text = error ?? stage.Description;
            stageImage.sprite = stage != null ? stage.StageImage : null;
            stageImage.gameObject.SetActive(stageImage.sprite != null);
            preview.gameObject.SetActive(error == null && stageImage.sprite == null);
            if (preview.gameObject.activeSelf)
                preview.DrawPreview(stage);
        }
    }
}
