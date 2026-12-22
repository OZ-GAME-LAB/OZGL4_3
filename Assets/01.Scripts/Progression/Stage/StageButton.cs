using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class StageButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject selection;

        public StageData Stage { get; private set; }

        internal void Bind(StageData stage, Action<StageData> select)
        {
            Stage = stage;
            label.text = $"{stage.StageId:00}    {stage.StageName}";
            button.onClick.AddListener(() => select(stage));
        }

        internal void Highlight(StageData selected)
        {
            selection.SetActive(Stage == selected);
        }
    }
}
