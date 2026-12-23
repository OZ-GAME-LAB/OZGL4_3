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

        public Button Button { get; private set; }
        public CharacterData Character { get; private set; }
        internal string DisplayName { get; private set; }

        internal void Bind(CharacterData character, string displayName, Action<PartyCharacterButton> onClicked)
        {
            Character = character;
            DisplayName = displayName;
            Button = GetComponent<Button>();
            Button.onClick.AddListener(() => onClicked(this));
        }

        internal void ShowSelection(int partyIndex, bool hasRoom)
        {
            bool selected = partyIndex >= 0;
            Button.interactable = selected || hasRoom;
            label.text = selected ? $"{partyIndex + 1}번   ·   {DisplayName}   ·   편성됨" : DisplayName;
            label.color = selected ? RouteView.Gold : hasRoom ? new Color32(255, 239, 217, 255) : RouteView.Muted;
        }
    }
}
