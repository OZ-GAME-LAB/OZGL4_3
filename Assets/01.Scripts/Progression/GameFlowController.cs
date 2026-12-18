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
        private const string BattleSceneName = "DevBattle";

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

        private string BattleConfigurationError => battleSetup == null
            ? "MainMenu에 BattleSetup 에셋을 연결하세요."
            : battleSetup.EnemyConfigurationError;

        private bool CanDepart => selectedCharacter != null && BattleConfigurationError == null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            openPartySetupOnStart = false;
            selectedCharacter = null;
        }

        internal static void ReturnToPartySetup()
        {
            RunManager.EndRun();
            openPartySetupOnStart = true;
            SceneManager.LoadSceneAsync(MainSceneName);
        }

        private void Start()
        {
            if (BattleConfigurationError is string error)
                Debug.LogError(error, this);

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

            if (selectedCharacter.maxHp <= 0 || selectedCharacter.startingSkills == null)
            {
                Debug.LogError("선택한 캐릭터의 최대 HP와 시작 스킬 목록을 확인하세요.", this);
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(BattleSceneName))
            {
                Debug.LogError($"빌드 씬 목록에 {BattleSceneName} 씬을 등록하세요.", this);
                return;
            }

            isLoadingBattle = true;
            departButton.interactable = false;
            var run = RunManager.StartRun(selectedCharacter);
            BattleEntryPoint.Prepare(battleSetup.ForRun(run));
            SceneManager.LoadSceneAsync(BattleSceneName);
        }

        private void BuildCharacterButtons()
        {
            if (characterButtonPrefab == null || characterList == null)
            {
                Debug.LogError(characterButtonPrefab == null
                    ? "MainMenu에 캐릭터 버튼 프리팹을 연결하세요."
                    : "MainMenu에 캐릭터 목록을 표시할 영역을 연결하세요.", this);
                selectedCharacter = null;
                departButton.interactable = false;
                return;
            }

            var added = new HashSet<CharacterData>();
            foreach (var character in availableCharacters)
            {
                if (character == null || !added.Add(character))
                    continue;

                var button = Instantiate(characterButtonPrefab, characterList);
                button.Bind(character, TogglePartyMember);
                characterButtons.Add(button);
            }

            if (added.Count == 0)
                Debug.LogError("MainMenu의 Available Characters에 캐릭터를 하나 이상 등록하세요.", this);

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
