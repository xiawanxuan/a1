using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MarsBase.Core;
using MarsBase.Survival;

namespace MarsBase.UI
{
    public class GameOverPanel : MonoBehaviour
    {
        [Header("UI引用")]
        public GameObject panelObject;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI reasonText;
        public TextMeshProUGUI statsText;
        public Button restartButton;
        public Button quitButton;

        private GameBootstrap gameBootstrap;

        private void Start()
        {
            if (SurvivalManager.Instance != null)
            {
                SurvivalManager.Instance.OnGameOver += HandleGameOver;
            }

            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestartClicked);

            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitClicked);

            Hide();
        }

        private void OnDestroy()
        {
            if (SurvivalManager.Instance != null)
            {
                SurvivalManager.Instance.OnGameOver -= HandleGameOver;
            }

            if (restartButton != null)
                restartButton.onClick.RemoveListener(OnRestartClicked);

            if (quitButton != null)
                quitButton.onClick.RemoveListener(OnQuitClicked);
        }

        private void HandleGameOver(GameOverReason reason)
        {
            Show();
            UpdateDisplay(reason);
        }

        public void Show()
        {
            if (panelObject != null)
                panelObject.SetActive(true);
        }

        public void Hide()
        {
            if (panelObject != null)
                panelObject.SetActive(false);
        }

        private void UpdateDisplay(GameOverReason reason)
        {
            if (titleText != null)
                titleText.text = "游戏结束";

            if (reasonText != null)
                reasonText.text = GetReasonText(reason);

            if (statsText != null && GameManager.Instance != null)
            {
                statsText.text = "生存火星日: " + GameManager.Instance.CurrentSol;
            }
        }

        private string GetReasonText(GameOverReason reason)
        {
            return reason switch
            {
                GameOverReason.OxygenDepleted => "氧气耗尽，所有殖民者都已死亡。",
                GameOverReason.WaterDepleted => "水源枯竭，没有水就无法生存。",
                GameOverReason.FoodDepleted => "食物供应中断，饥饿夺走了生命。",
                GameOverReason.NoPopulation => "殖民者全部死亡，基地已废弃。",
                GameOverReason.EnergyDepleted => "能源系统崩溃，基地陷入黑暗。",
                _ => "未知原因导致任务失败。"
            };
        }

        private void OnRestartClicked()
        {
            gameBootstrap = FindObjectOfType<GameBootstrap>();
            if (gameBootstrap != null)
            {
                gameBootstrap.RestartGame();
                Hide();
            }
        }

        private void OnQuitClicked()
        {
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
    }
}
