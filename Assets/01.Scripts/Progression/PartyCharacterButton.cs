using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    [RequireComponent(typeof(Button))]
    public sealed class PartyCharacterButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text selectionLabel;
        [SerializeField] private Image frame;
        [SerializeField] private Sprite selectedFrame;
        [SerializeField] private GameObject checkMark;

        public Button Button { get; private set; }
        public CharacterData Character { get; private set; }
        internal string DisplayName { get; private set; }

        internal void Bind(CharacterData character, string displayName, Action<PartyCharacterButton> onClicked)
        {
            Character = character;
            DisplayName = displayName;
            label.text = displayName;
            portrait.overrideSprite = character.portrait;
            Button = GetComponent<Button>();
            Button.onClick.AddListener(() => onClicked(this));
        }

        internal void ShowSelection(int partyIndex, bool hasRoom)
        {
            bool selected = partyIndex >= 0;
            Button.interactable = selected || hasRoom;
            frame.overrideSprite = selected ? selectedFrame : null;
            checkMark.SetActive(selected);
            selectionLabel.text = selected ? (partyIndex + 1).ToString() : string.Empty;
            label.color = selected ? RouteView.Gold : Button.interactable ? new Color32(255, 239, 217, 255) : RouteView.Muted;
        }
    }
}
