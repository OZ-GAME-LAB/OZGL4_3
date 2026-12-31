using System.Collections.Generic;
using System.Linq;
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
        [SerializeField, Min(1)] private int maxPartySize = 3;
        [SerializeField] private RectTransform formation;
        [SerializeField] private PartyFormationSlot formationSlotPrefab;
        [SerializeField] private CharacterData[] availableCharacters = System.Array.Empty<CharacterData>();
        [SerializeField] private RectTransform characterList;
        [SerializeField] private PartyCharacterButton characterButtonPrefab;
        [SerializeField] private StageSelectPanel stageSelectPanel;
        [SerializeField] private NodeMapPanel nodeMapPanel;
        [SerializeField] private RewardPanel rewardPanel;
        [SerializeField] private RunResultPanel runResultPanel;

        private static bool returningFromBattle;
        private readonly List<PartyCharacterButton> characterButtons = new();
        private readonly List<PartyCharacterButton> selectedParty = new();
        private readonly List<PartyFormationSlot> formationSlots = new();
        private bool isLoadingBattle;

        private string BattleConfigurationError => battleSetup == null
            ? "MainMenu에 BattleSetup 에셋을 연결하세요."
            : battleSetup.EnemyConfigurationError;

        private bool CanDepart => selectedParty.Count > 0 && selectedParty.Count <= maxPartySize
            && BattleConfigurationError == null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            returningFromBattle = false;
        }

        internal static void ReturnFromBattle()
        {
            returningFromBattle = true;
            SceneManager.LoadSceneAsync(MainSceneName);
        }

        private void Start()
        {
            if (BattleConfigurationError is string error)
                Debug.LogError(error, this);

            for (int i = 0; i < maxPartySize; i++)
            {
                var slot = Instantiate(formationSlotPrefab, formation);
                slot.Initialize(i + 1, TogglePartyMember);
                formationSlots.Add(slot);
            }

            BuildCharacterButtons();
            stageSelectPanel.Initialize(StartRun, ShowPartySetup);

            if (returningFromBattle)
            {
                returningFromBattle = false;
                var run = RunManager.Current;
                if (run != null)
                {
                    // Main 씬을 다시 로드하면 런에 저장된 출전 순서로 편성을 복원한다.
                    foreach (var member in run.PartyMembers)
                    {
                        var button = characterButtons.Find(b => b.Character == member.Data);
                        if (button != null)
                            selectedParty.Add(button);
                    }
                }

                if (run?.Stage == null)
                {
                    // 에디터에서 DevBattle을 직접 실행한 경우
                    ShowPartySetup();
                }
                else if (run.PendingReward != null || run.LastBattleGains != default)
                {
                    ShowPanel(rewardPanel.gameObject);
                    rewardPanel.Show(run, ClaimReward, SkipReward);
                }
                else
                {
                    ContinueAfterBattle(run);
                }
                return;
            }

            ShowTitle();
        }

        private void ShowPanel(GameObject panel)
        {
            titlePanel.SetActive(panel == titlePanel);
            partySetupPanel.SetActive(panel == partySetupPanel);
            stageSelectPanel.gameObject.SetActive(panel == stageSelectPanel.gameObject);
            nodeMapPanel.gameObject.SetActive(panel == nodeMapPanel.gameObject);
            rewardPanel.gameObject.SetActive(panel == rewardPanel.gameObject);
            runResultPanel.gameObject.SetActive(panel == runResultPanel.gameObject);
        }

        public void ShowTitle()
        {
            ShowPanel(titlePanel);
            EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }

        public void ShowPartySetup()
        {
            ShowPanel(partySetupPanel);
            RefreshPartySetup();

            var firstButton = characterButtons.Count > 0 ? characterButtons[0].Button : backButton;
            EventSystem.current.SetSelectedGameObject((CanDepart ? departButton : firstButton).gameObject);
        }

        public void ShowStageSelect()
        {
            if (!partySetupPanel.activeSelf || !CanDepart)
                return;

            ShowPanel(stageSelectPanel.gameObject);
            stageSelectPanel.Show();
        }

        private void StartRun(StageData stage)
        {
            if (!stageSelectPanel.gameObject.activeSelf || !CanDepart || RunManager.Current != null)
                return;

            var party = selectedParty.Select(button => button.Character).ToArray();
            if (party.Any(character => character == null || character.maxHp <= 0 || character.startingSkills == null))
            {
                Debug.LogError("선택한 캐릭터의 최대 HP와 시작 스킬 목록을 확인하세요.", this);
                return;
            }

            var run = RunManager.StartRun(party);
            for (int i = 0; i < selectedParty.Count; i++)
                run.PartyMembers[i].DisplayName = selectedParty[i].DisplayName;

            run.BeginStage(stage);
            ShowMap(run);
        }

        private void ShowMap(RunData run)
        {
            ShowPanel(nodeMapPanel.gameObject);
            nodeMapPanel.Show(run, StartBattle);
        }

        private void ContinueAfterBattle(RunData run)
        {
            if (!run.StageResult.HasValue)
            {
                ShowMap(run);
                return;
            }

            ShowPanel(runResultPanel.gameObject);
            runResultPanel.Show(run, ShowPartySetup);
            RunManager.EndRun();
        }

        public void ClaimReward(string itemId)
        {
            var run = RunManager.Current;
            if (rewardPanel.gameObject.activeSelf && run != null && run.TryClaimReward(itemId))
                ContinueAfterBattle(run);
        }

        public void SkipReward()
        {
            var run = RunManager.Current;
            if (rewardPanel.gameObject.activeSelf && run != null &&
                (run.PendingReward == null || run.TrySkipReward()))
                ContinueAfterBattle(run);
        }

        private void StartBattle(int nodeId)
        {
            var run = RunManager.Current;
            if (isLoadingBattle || run == null || !nodeMapPanel.gameObject.activeSelf)
                return;

            if (!Application.CanStreamedLevelBeLoaded(BattleSceneName))
            {
                Debug.LogError($"빌드 씬 목록에 {BattleSceneName} 씬을 등록하세요.", this);
                return;
            }

            if (!run.TryEnterBattle(nodeId))
                return;

            isLoadingBattle = true;
            nodeMapPanel.LockInput();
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
                departButton.interactable = false;
                return;
            }

            var roster = availableCharacters.Where(character => character != null).Distinct().ToArray();
            foreach (var character in roster)
            {
                // 같은 이름의 서로 다른 캐릭터는 목록 순서로 구분한다.
                string displayName = character.characterName;
                if (roster.Any(other => other != character && other.characterName == character.characterName))
                {
                    int number = characterButtons.Count(b => b.Character.characterName == character.characterName) + 1;
                    displayName += $" ({number})";
                }

                var button = Instantiate(characterButtonPrefab, characterList);
                button.Bind(character, displayName, TogglePartyMember);
                characterButtons.Add(button);
            }

            if (characterButtons.Count == 0)
                Debug.LogError("MainMenu의 Available Characters에 캐릭터를 하나 이상 등록하세요.", this);
        }

        private void TogglePartyMember(PartyCharacterButton button)
        {
            if (isLoadingBattle || !partySetupPanel.activeSelf)
                return;

            if (!selectedParty.Remove(button) && selectedParty.Count < maxPartySize)
                selectedParty.Add(button);

            RefreshPartySetup();
        }

        private void RefreshPartySetup()
        {
            partyMemberLabel.text = $"편성 인원   {selectedParty.Count} / {maxPartySize}명";
            departButton.interactable = CanDepart;

            for (int i = 0; i < formationSlots.Count; i++)
                formationSlots[i].Show(i < selectedParty.Count ? selectedParty[i] : null);

            foreach (var button in characterButtons)
                button.ShowSelection(selectedParty.IndexOf(button), selectedParty.Count < maxPartySize);
        }
    }
}
