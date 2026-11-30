using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    // 플레이어와 현재 보스의 체력·진행 상태를 HUD에 반영한다.
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private Health playerHealth;
        [SerializeField] private GameFlowController gameFlow;
        [SerializeField] private GameObject playerPanel;
        [SerializeField] private GameObject bossPanel;
        [SerializeField] private Image playerFill;
        [SerializeField] private Image bossFill;
        [SerializeField] private TMP_Text playerHpText;
        [SerializeField] private TMP_Text bossNameText;
        [SerializeField] private TMP_Text bossHpText;
        private Health observedBoss;

        private void Awake()
        {
            if (playerHealth != null && gameFlow != null && playerPanel != null && bossPanel != null &&
                playerFill != null && bossFill != null && playerHpText != null && bossNameText != null && bossHpText != null) return;
            Debug.LogError("CombatHud: Health, GameFlow, 패널, 바, TMP 참조가 필요합니다.", this);
            enabled = false;
        }

        private void OnEnable()
        {
            if (playerHealth == null || gameFlow == null) return;
            playerHealth.Changed += RefreshPlayer;
            gameFlow.StateChanged += RefreshFlow;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            RefreshFlow();
        }

        private void RefreshFlow()
        {
            if (observedBoss != null) observedBoss.Changed -= RefreshBoss;
            observedBoss = gameFlow.CurrentBossHealth;
            if (observedBoss != null) observedBoss.Changed += RefreshBoss;
            bool combat = gameFlow.State == GameFlowController.GameFlowState.Combat;
            playerPanel.SetActive(combat || gameFlow.State == GameFlowController.GameFlowState.BossDefeated);
            bossPanel.SetActive(combat);
            RefreshBossName();
            RefreshPlayer();
            RefreshBoss();
        }

        private void OnLocaleChanged(Locale locale) => RefreshBossName();

        private void RefreshBossName()
        {
            bossNameText.text = GetBossName(gameFlow.CurrentBossIndex);
        }

        public static string GetBossName(int index)
        {
            string key = index == 0 ? "ui.boss.name.1" : index == 1 ? "ui.boss.name.2" : "ui.boss.name.3";
            return LocalizationSettings.StringDatabase.GetLocalizedString("UI", key);
        }

        private void RefreshPlayer()
        {
            playerFill.fillAmount = playerHealth.CurrentHp / playerHealth.MaxHp;
            playerHpText.SetText("{0:0} / {1:0}", playerHealth.CurrentHp, playerHealth.MaxHp);
        }

        private void RefreshBoss()
        {
            bossFill.fillAmount = observedBoss != null ? observedBoss.CurrentHp / observedBoss.MaxHp : 0f;
            bossHpText.SetText("{0:0} / {1:0}", observedBoss != null ? observedBoss.CurrentHp : 0f,
                observedBoss != null ? observedBoss.MaxHp : 0f);
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.Changed -= RefreshPlayer;
            if (gameFlow != null) gameFlow.StateChanged -= RefreshFlow;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            if (observedBoss != null) observedBoss.Changed -= RefreshBoss;
            observedBoss = null;
        }
    }
}
