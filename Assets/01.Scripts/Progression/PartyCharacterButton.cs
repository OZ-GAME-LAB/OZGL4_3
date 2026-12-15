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

        internal void Bind(CharacterData character, Action<CharacterData> onClicked)
        {
            Character = character;
            Button = GetComponent<Button>();
            Button.onClick.AddListener(() => onClicked(Character));
        }

        internal void ShowSelection(bool selected)
        {
            label.text = selected ? $"{Character.characterName} · 편성됨" : Character.characterName;
        }
    }
}
