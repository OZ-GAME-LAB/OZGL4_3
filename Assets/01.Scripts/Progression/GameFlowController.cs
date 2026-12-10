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

        private static bool openPartySetupOnStart;
        private bool isLoadingBattle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStartPanel()
        {
            openPartySetupOnStart = false;
        }

        internal static void ReturnToPartySetup()
        {
            openPartySetupOnStart = true;
            SceneManager.LoadSceneAsync(MainSceneName);
        }

        private void Start()
        {
            if (openPartySetupOnStart)
            {
                ResetStartPanel();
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
            var hasParty = battleSetup != null;
            partyMemberLabel.text = hasParty ? battleSetup.Player.DisplayName : "No party selected";
            departButton.interactable = hasParty;
            partySetupPanel.SetActive(true);
            EventSystem.current.SetSelectedGameObject((hasParty ? departButton : backButton).gameObject);
        }

        public void StartBattle()
        {
            if (isLoadingBattle || battleSetup == null)
                return;

            if (!Application.CanStreamedLevelBeLoaded(BattleSceneName))
            {
                Debug.LogError("Register the Battle scene before starting battle.", this);
                return;
            }

            isLoadingBattle = true;
            departButton.interactable = false;
            BattleEntryPoint.Prepare(battleSetup);
            SceneManager.LoadSceneAsync(BattleSceneName);
        }
    }
}
