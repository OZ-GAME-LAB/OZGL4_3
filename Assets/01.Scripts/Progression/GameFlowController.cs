using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OZGL.Progression
{
    public sealed class GameFlowController : MonoBehaviour
    {
        private const string MainSceneName = "Main";
        private const string BattleSceneName = "Battle";

        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject partySetupPanel;
        [SerializeField] private Button startButton;
        [SerializeField] private Button departButton;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text partyMemberLabel;
        [SerializeField] private BattleSetup battleSetup;
        [SerializeField] private CharacterData[] availableCharacters = System.Array.Empty<CharacterData>();
        [SerializeField] private RectTransform characterList;
        [SerializeField] private PartyCharacterButton characterButtonPrefab;

        private static bool openPartySetupOnStart;
        private static CharacterData selectedCharacter;
        private readonly List<PartyCharacterButton> characterButtons = new();
        private bool isLoadingBattle;

        private bool CanDepart => selectedCharacter != null && battleSetup != null && battleSetup.HasEnemy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            openPartySetupOnStart = false;
            selectedCharacter = null;
        }

        internal static void ReturnToPartySetup()
        {
            openPartySetupOnStart = true;
            SceneManager.LoadSceneAsync(MainSceneName);
        }

        private void Start()
        {
            BuildCharacterButtons();

            if (openPartySetupOnStart)
            {
                openPartySetupOnStart = false;
                ShowPartySetup();
                return;
            }

            ShowTitle();
        }

        public void ShowTitle()
        {
            partySetupPanel.SetActive(false);
            titlePanel.SetActive(true);
            EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }

        public void ShowPartySetup()
        {
            titlePanel.SetActive(false);
            partySetupPanel.SetActive(true);
            RefreshPartySetup();

            var firstButton = characterButtons.Count > 0 ? characterButtons[0].Button : backButton;
            EventSystem.current.SetSelectedGameObject((CanDepart ? departButton : firstButton).gameObject);
        }

        public void StartBattle()
        {
            if (isLoadingBattle || !CanDepart)
                return;

            if (!Application.CanStreamedLevelBeLoaded(BattleSceneName))
            {
                Debug.LogError("Register the Battle scene before starting battle.", this);
                return;
            }

            isLoadingBattle = true;
            departButton.interactable = false;
            BattleEntryPoint.Prepare(battleSetup.WithPlayer(selectedCharacter));
            SceneManager.LoadSceneAsync(BattleSceneName);
        }

        private void BuildCharacterButtons()
        {
            var added = new HashSet<CharacterData>();
            foreach (var character in availableCharacters)
            {
                if (character == null || !added.Add(character))
                    continue;

                var button = Instantiate(characterButtonPrefab, characterList);
                button.Bind(character, TogglePartyMember);
                characterButtons.Add(button);
            }

            if (selectedCharacter != null && !added.Contains(selectedCharacter))
                selectedCharacter = null;
        }

        private void TogglePartyMember(CharacterData character)
        {
            if (isLoadingBattle)
                return;

            selectedCharacter = selectedCharacter == character ? null : character;
            RefreshPartySetup();
        }

        private void RefreshPartySetup()
        {
            partyMemberLabel.text = selectedCharacter != null
                ? $"편성된 파티원 · {selectedCharacter.characterName}"
                : "선택된 파티원이 없습니다";
            departButton.interactable = CanDepart;

            foreach (var button in characterButtons)
                button.ShowSelection(button.Character == selectedCharacter);
        }
    }
}
