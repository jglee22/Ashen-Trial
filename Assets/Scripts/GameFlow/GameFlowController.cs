using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class GameFlowController : MonoBehaviour
    {
        public enum GameFlowState { Combat, BossDefeated, GameOver, RunComplete }

        [System.Serializable]
        private sealed class BossEncounter
        {
            public GameObject root;
            public Health health;
        }

        [SerializeField] private Health playerHealth;
        [SerializeField] private BossEncounter[] bosses;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private PlayerDodge playerDodge;
        [SerializeField] private GameObject bossDefeatedPanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject runCompletePanel;
        [SerializeField] private UpgradeSelectionController upgradeSelection;
        [SerializeField] private DestructiblePillar[] destructiblePillars;
        [SerializeField] private GameAudio gameAudio;
        [SerializeField] private RunCombatStats runStats;
        [SerializeField] private RunRecordTracker records;
        [Header("일시정지")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private InputActionReference pauseActionReference;
        [SerializeField] private CombatFeedbackController combatFeedback;
        [SerializeField] private string titleSceneName;
        [SerializeField] private SettingsPanel settings;
        private InputAction pauseAction;
        private bool isPaused;
        private float pausePreviousTimeScale;
        [SerializeField] private GameFlowState state;
        [SerializeField] private int currentBossIndex;
        [SerializeField, Min(0f)] private float bossDeathResultDelay = 0.7f;
        [SerializeField, Min(0f)] private float playerDeathResultDelay = 0.5f;
        private bool retryRequested;
        private Health observedBoss;
        private System.Action bossDied;
        private PendingReveal pendingReveal;
        private float revealAt;
        public event System.Action StateChanged;

        private enum PendingReveal { None, Upgrade, RunComplete, GameOver }

        public GameFlowState State => state;
        public int CurrentBossIndex => currentBossIndex;
        public RunCombatStats RunStats => runStats;
        public RunRecordTracker Records => records;
        public UpgradeSelectionController UpgradeSelection => upgradeSelection;
        public Health CurrentBossHealth => bosses != null && currentBossIndex < bosses.Length ? bosses[currentBossIndex].health : null;

        private void Awake()
        {
            if (playerHealth == null || bosses == null || bosses.Length != 3 || playerMovement == null ||
                playerCombat == null || playerDodge == null || bossDefeatedPanel == null || gameOverPanel == null ||
                runCompletePanel == null || upgradeSelection == null ||
                destructiblePillars == null || destructiblePillars.Length != 3 || runStats == null || records == null)
            {
                Debug.LogError("GameFlowController: 보스 세 개, 파괴 가능한 기둥 세 개, 플레이어 참조, 결과 패널, Upgrade Selection이 필요합니다.", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < bosses.Length; i++)
            {
                if (bosses[i] == null || bosses[i].root == null || bosses[i].health == null ||
                    bosses[i].health.gameObject != bosses[i].root)
                {
                    Debug.LogError("GameFlowController: 각 전투에는 루트 오브젝트와 루트 Health가 필요합니다.", this);
                    enabled = false;
                    return;
                }
                for (int j = 0; j < i; j++)
                {
                    if (bosses[i].root != bosses[j].root) continue;
                    Debug.LogError("GameFlowController: 보스 전투는 서로 달라야 합니다.", this);
                    enabled = false;
                    return;
                }
            }
            for (int i = 0; i < destructiblePillars.Length; i++)
            {
                if (destructiblePillars[i] == null)
                {
                    Debug.LogError("GameFlowController: 파괴 가능한 각 기둥의 참조가 필요합니다.", this);
                    enabled = false;
                    return;
                }
                for (int j = 0; j < i; j++)
                {
                    if (destructiblePillars[i] != destructiblePillars[j]) continue;
                    Debug.LogError("GameFlowController: 파괴 가능한 기둥은 서로 달라야 합니다.", this);
                    enabled = false;
                    return;
                }
            }
            currentBossIndex = 0;
            state = GameFlowState.Combat;
            bossDefeatedPanel.SetActive(false);
            gameOverPanel.SetActive(false);
            runCompletePanel.SetActive(false);
            for (int i = 0; i < bosses.Length; i++) bosses[i].root.SetActive(i == currentBossIndex);
            var bossHealth = new Health[bosses.Length];
            for (int i = 0; i < bosses.Length; i++) bossHealth[i] = bosses[i].health;
            runStats.Initialize(playerHealth, bossHealth);
            runStats.BeginEncounter(currentBossIndex);
            if (pausePanel == null || pauseActionReference == null || pauseActionReference.action == null ||
                pauseActionReference.action.type != InputActionType.Button || combatFeedback == null)
            {
                Debug.LogError("GameFlowController: 일시정지 패널, Button 액션, Combat Feedback 참조가 필요합니다.", this);
                return;
            }
            pausePanel.SetActive(false);
            pauseAction = pauseActionReference.action.Clone();
        }

        private void OnEnable()
        {
            if (pauseAction != null)
            {
                pauseAction.performed += OnPausePerformed;
                pauseAction.Enable();
            }
            if (playerHealth != null) playerHealth.Died += OnPlayerDied;
            if (upgradeSelection != null) upgradeSelection.SelectionCompleted += OnSelectionCompleted;
            SubscribeCurrentBoss();
        }

        private void OnDisable()
        {
            Resume();
            if (pauseAction != null)
            {
                pauseAction.performed -= OnPausePerformed;
                pauseAction.Disable();
            }
            if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
            if (upgradeSelection != null) upgradeSelection.SelectionCompleted -= OnSelectionCompleted;
            UnsubscribeBoss();
            pendingReveal = PendingReveal.None;
        }

        private void Update()
        {
            if (pendingReveal == PendingReveal.None || Time.unscaledTime < revealAt) return;
            RevealPending();
        }

        private void OnPausePerformed(InputAction.CallbackContext context)
        {
            if (settings != null && settings.IsOpen) { settings.Close(); return; }
            if (isPaused) Resume();
            else Pause();
        }

        private void SubscribeCurrentBoss()
        {
            observedBoss = CurrentBossHealth;
            if (observedBoss == null) return;
            Health source = observedBoss;
            bossDied = () => OnBossDied(source);
            observedBoss.Died += bossDied;
        }

        private void UnsubscribeBoss()
        {
            if (observedBoss != null) observedBoss.Died -= bossDied;
            observedBoss = null;
            bossDied = null;
        }

        private void OnBossDied(Health source)
        {
            if (state != GameFlowState.Combat || pendingReveal != PendingReveal.None || source != CurrentBossHealth) return;
            runStats.EndEncounter(true, currentBossIndex == bosses.Length - 1);
            records.RecordDefeat(runStats, currentBossIndex);
            gameAudio?.PlayBossDeath();
            SetPlayerControls(false);
            pendingReveal = currentBossIndex == bosses.Length - 1 ? PendingReveal.RunComplete : PendingReveal.Upgrade;
            revealAt = Time.unscaledTime + Mathf.Max(0f, bossDeathResultDelay);
        }

        private void OnSelectionCompleted()
        {
            if (state != GameFlowState.BossDefeated || currentBossIndex >= bosses.Length - 1) return;
            UnsubscribeBoss();
            bosses[currentBossIndex].root.SetActive(false);
            ResetDestructiblePillars();
            currentBossIndex++;
            bosses[currentBossIndex].root.SetActive(true);
            // 보스 자체의 사망 정리가 먼저 수행되도록 활성화 이후에 이벤트를 구독한다.
            SubscribeCurrentBoss();
            bossDefeatedPanel.SetActive(false);
            SetPlayerControls(true);
            runStats.BeginEncounter(currentBossIndex);
            state = GameFlowState.Combat;
            StateChanged?.Invoke();
        }

        private void ResetDestructiblePillars()
        {
            for (int i = 0; i < destructiblePillars.Length; i++)
                destructiblePillars[i].ResetPillar();
        }

        private void SetPlayerControls(bool active)
        {
            playerCombat.enabled = active;
            playerDodge.enabled = active;
            playerMovement.enabled = active;
        }

        private void OnPlayerDied()
        {
            if (state != GameFlowState.Combat || pendingReveal != PendingReveal.None) return;
            runStats.EndEncounter(false, true);
            SetPlayerControls(false);
            pendingReveal = PendingReveal.GameOver;
            revealAt = Time.unscaledTime + Mathf.Max(0f, playerDeathResultDelay);
        }

        private void RevealPending()
        {
            PendingReveal reveal = pendingReveal;
            pendingReveal = PendingReveal.None;
            if (reveal == PendingReveal.RunComplete)
            {
                state = GameFlowState.RunComplete;
                bossDefeatedPanel.SetActive(false);
                gameOverPanel.SetActive(false);
                runCompletePanel.SetActive(true);
                gameAudio?.PlayRunComplete();
            }
            else if (reveal == PendingReveal.Upgrade)
            {
                state = GameFlowState.BossDefeated;
                bossDefeatedPanel.SetActive(true);
                upgradeSelection.Show();
            }
            else if (reveal == PendingReveal.GameOver)
            {
                state = GameFlowState.GameOver;
                bosses[currentBossIndex].root.SetActive(false);
                gameOverPanel.SetActive(true);
                gameAudio?.PlayGameOver();
            }
            StateChanged?.Invoke();
        }

        public void Retry()
        {
            if (!isActiveAndEnabled || (state != GameFlowState.GameOver && state != GameFlowState.RunComplete) || retryRequested) return;
            ReloadCurrentScene();
        }

        private void ReloadCurrentScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex < 0)
            {
                Debug.LogError("GameFlowController: Retry를 사용하려면 활성 Scene을 Build Settings에 추가해야 합니다.", this);
                return;
            }
            retryRequested = true;
            gameAudio?.PlayUiClick();
            if (combatFeedback != null) combatFeedback.RestoreTimeScale();
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene.buildIndex);
        }

        private void Pause()
        {
            if (!isActiveAndEnabled || state != GameFlowState.Combat || pendingReveal != PendingReveal.None ||
                playerHealth.IsDead || CurrentBossHealth == null || CurrentBossHealth.IsDead) return;
            combatFeedback.RestoreTimeScale();
            runStats.SetPaused(true);
            pausePreviousTimeScale = Time.timeScale;
            isPaused = true;
            playerMovement.SetPaused(true);
            playerCombat.SetPaused(true);
            playerDodge.SetPaused(true);
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
        }

        public void Resume()
        {
            if (!isPaused) return;
            isPaused = false;
            Time.timeScale = pausePreviousTimeScale;
            runStats.SetPaused(false);
            playerMovement.SetPaused(false);
            playerCombat.SetPaused(false);
            playerDodge.SetPaused(false);
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        public void RestartFromPause()
        {
            if (!isPaused || retryRequested) return;
            Resume();
            ReloadCurrentScene();
        }

        public void ReturnToTitle()
        {
            if ((!isPaused && state != GameFlowState.GameOver && state != GameFlowState.RunComplete) || retryRequested) return;
            if (string.IsNullOrWhiteSpace(titleSceneName) || !Application.CanStreamedLevelBeLoaded(titleSceneName))
            {
                Debug.LogError("GameFlowController: Build Settings에 등록된 타이틀 씬 이름을 설정하세요.", this);
                return;
            }
            Resume();
            retryRequested = true;
            if (combatFeedback != null) combatFeedback.RestoreTimeScale();
            Time.timeScale = 1f;
            SceneManager.LoadScene(titleSceneName);
        }

        private void OnDestroy() => pauseAction?.Dispose();
    }
}
