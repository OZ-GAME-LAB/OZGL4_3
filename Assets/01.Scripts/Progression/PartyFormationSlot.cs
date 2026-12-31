using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class PartyFormationSlot : MonoBehaviour
    {
        [SerializeField] private Button removeButton;
        [SerializeField] private GameObject illustration;
        [SerializeField] private GameObject vacancy;
        [SerializeField] private TMP_Text position;
        [SerializeField] private TMP_Text memberName;
        [SerializeField] private TMP_Text health;

        private PartyCharacterButton member;

        internal void Initialize(int order, Action<PartyCharacterButton> remove)
        {
            position.text = order.ToString("00");
            removeButton.onClick.AddListener(() =>
            {
                if (member != null)
                    remove(member);
            });
        }

        internal void Show(PartyCharacterButton character)
        {
            member = character;
            bool occupied = member != null;
            removeButton.interactable = occupied;
            vacancy.SetActive(!occupied);
            illustration.SetActive(occupied);
            if (!occupied)
                return;

            memberName.text = member.DisplayName;
            health.text = member.Character.maxHp.ToString();
        }
    }
}
