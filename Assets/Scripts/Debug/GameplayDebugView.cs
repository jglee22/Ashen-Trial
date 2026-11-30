using TMPro;
using UnityEngine;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    // 플레이 중 핵심 전투 상태를 TMP 텍스트로 표시하는 디버그 뷰다.
    public sealed class GameplayDebugView : MonoBehaviour
    {
        [SerializeField] private PlayerMovement player;
        [SerializeField] private TMP_Text debugText;
        [SerializeField] private Health health;
        [SerializeField] private PlayerDodge dodge;
        [SerializeField] private BossController boss;
        [SerializeField] private Boss02Controller boss02;
        [SerializeField] private Boss03Controller boss03;
        [SerializeField] private GameFlowController gameFlow;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private PlayerUpgradeState upgrades;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.2f;

        private float elapsedTime;
        private int frameCount;

        private void OnEnable()
        {
            if (player == null || debugText == null)
            {
                Debug.LogError("GameplayDebugView: Player와 TMP 디버그 텍스트를 연결하세요.", this);
                enabled = false;
                return;
            }

            elapsedTime = 0f;
            frameCount = 0;
            RefreshText(0f);
        }

        private void Update()
        {
            if (player == null || debugText == null)
            {
                Debug.LogError("GameplayDebugView: 참조가 없어 표시 갱신을 중단합니다.", this);
                enabled = false;
                return;
            }

            elapsedTime += Time.unscaledDeltaTime;
            frameCount++;
            if (elapsedTime < Mathf.Max(0.05f, refreshInterval))
                return;

            RefreshText(frameCount / elapsedTime);
            elapsedTime = 0f;
            frameCount = 0;
        }

        private void RefreshText(float fps)
        {
            Vector3 position = player.transform.position;
            debugText.SetText(
                "FPS: {0:0}\n플레이어 위치: ({1:2}, {2:2}, {3:2})\n이동 속도: {4:2}",
                fps, position.x, position.y, position.z, player.MoveSpeed);
            if (health != null && dodge != null)
                debugText.text += $"\nHP: {health.CurrentHp:0} / {health.MaxHp:0}" +
                    $"\n회피: {(dodge.IsDodging ? "회피 중" : dodge.CooldownRemaining > 0f ? $"쿨다운 {dodge.CooldownRemaining:0.0}" : "준비 완료")}" +
                    $"\n사망: {health.IsDead}";
            if (gameFlow != null)
            {
                Health currentBoss = gameFlow.CurrentBossHealth;
                int index = gameFlow.CurrentBossIndex;
                debugText.text += $"\n진행 보스: {index + 1} / 3";
                if (currentBoss != null)
                    debugText.text += $"\n보스 체력: {currentBoss.CurrentHp:0} / {currentBoss.MaxHp:0}";
                int phase = index == 0 && boss != null ? (int)boss.CurrentFightPhase :
                    index == 1 && boss02 != null ? (boss02.PhaseTwo ? 2 : 1) :
                    index == 2 && boss03 != null ? (boss03.PhaseTwo ? 2 : 1) : 1;
                debugText.text += $"\n보스 페이즈: {phase}";
                debugText.text += $"\n진행 상태: {gameFlow.State}";
            }
            if (playerCombat != null)
                debugText.text += $"\n피해량: {playerCombat.AttackDamage:0.##} / 마무리 피해량: {playerCombat.FinisherDamage:0.##}" +
                    $"\n공격 속도: {playerCombat.AttackSpeedMultiplier:0.##}x";
            if (dodge != null)
                debugText.text += $"\n회피 쿨다운: {dodge.CooldownDuration:0.##}초";
            if (upgrades != null && upgrades.SelectedUpgrade != null)
                debugText.text += $"\n마지막 업그레이드: {upgrades.SelectedUpgrade.DisplayName}";
        }
    }
}
