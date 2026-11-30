using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class RunStatsDisplay : MonoBehaviour
    {
        [SerializeField] private GameFlowController gameFlow;
        [SerializeField] private TMP_Text bossSummary;
        [SerializeField] private TMP_Text gameOverSummary;
        [SerializeField] private TMP_Text completeSummary;
        [SerializeField] private CanvasGroup bossGroup;
        [SerializeField] private CanvasGroup gameOverGroup;
        [SerializeField] private CanvasGroup completeGroup;
        [SerializeField, Min(0f)] private float fadeDuration = 0.2f;
        private Coroutine fade;

        private void Awake()
        {
            if (gameFlow != null && bossSummary != null && gameOverSummary != null && completeSummary != null &&
                bossGroup != null && gameOverGroup != null && completeGroup != null) return;
            Debug.LogError("RunStatsDisplay: 게임 흐름, 통계 텍스트 및 연출 참조가 필요합니다.", this);
            enabled = false;
        }

        private void OnEnable()
        {
            if (gameFlow == null) return;
            gameFlow.StateChanged += OnStateChanged;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            if (gameFlow != null) gameFlow.StateChanged -= OnStateChanged;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            if (fade != null) StopCoroutine(fade);
            fade = null;
        }

        private void OnStateChanged()
        {
            Refresh();
            CanvasGroup group = gameFlow.State == GameFlowController.GameFlowState.BossDefeated ? bossGroup :
                gameFlow.State == GameFlowController.GameFlowState.GameOver ? gameOverGroup :
                gameFlow.State == GameFlowController.GameFlowState.RunComplete ? completeGroup : null;
            if (fade != null) StopCoroutine(fade);
            if (group != null) fade = StartCoroutine(FadeIn(group));
        }

        private void OnLocaleChanged(Locale locale) => Refresh();
        private static string L(string key) => LocalizationSettings.StringDatabase.GetLocalizedString("UI", key);

        private void Refresh()
        {
            var stats = gameFlow.RunStats;
            if (stats == null) return;
            if (gameFlow.State == GameFlowController.GameFlowState.BossDefeated)
            {
                int index = gameFlow.CurrentBossIndex;
                bossSummary.text = $"<b><color=#EAC77E>{CombatHud.GetBossName(index)}</color></b>  ·  {L("ui.stats.defeated_count")}: {stats.DefeatedCount}/3\n" +
                    FormatComparison(gameFlow.Records.Boss(index), false);
                return;
            }
            if (!stats.Finalized || (gameFlow.State != GameFlowController.GameFlowState.GameOver &&
                gameFlow.State != GameFlowController.GameFlowState.RunComplete)) return;
            var text = new StringBuilder();
            text.Append(L("ui.stats.defeated_count")).Append(": ").Append(stats.DefeatedCount).Append("/3\n");
            for (int i = 0; i < 3; i++)
            {
                var result = stats.Result(i);
                string key = result == RunCombatStats.EncounterResult.Defeated ? "ui.stats.defeated" :
                    result == RunCombatStats.EncounterResult.Failed ? "ui.stats.failed" : "ui.stats.not_reached";
                text.Append("<b>").Append(CombatHud.GetBossName(i)).Append("</b>  ·  ").Append(L(key)).Append("  ·  ")
                    .Append(result == RunCombatStats.EncounterResult.NotReached ? "—" : FormatTime(stats.EncounterSeconds(i))).Append('\n');
                if (result == RunCombatStats.EncounterResult.Defeated)
                    text.Append("<size=85%>").Append(FormatComparison(gameFlow.Records.Boss(i), false)).Append("</size>\n");
            }
            text.Append("<b><color=#EAC77E>").Append(L("ui.stats.total_time")).Append(": ")
                .Append(FormatTime(stats.TotalSeconds)).Append("</color></b>\n");
            if (gameFlow.State == GameFlowController.GameFlowState.RunComplete)
                text.Append(FormatComparison(gameFlow.Records.Clear, true)).Append('\n');
            text.Append(L("ui.stats.damage_dealt")).Append(": ").Append(stats.DamageDealt.ToString("0.##"))
                .Append("    ").Append(L("ui.stats.damage_received")).Append(": ").Append(stats.DamageReceived.ToString("0.##")).Append('\n');
            text.Append(L("ui.stats.remaining_hp")).Append(": ").Append(stats.ResultHp.ToString("0.##"))
                .Append(" / ").Append(stats.ResultMaxHp.ToString("0.##")).Append('\n');
            text.Append(L("ui.upgrade.acquired")).Append(": ");
            bool any = false;
            foreach (var upgrade in gameFlow.UpgradeSelection.SelectedUpgrades)
            {
                if (any) text.Append(", ");
                text.Append(upgrade.DisplayName);
                any = true;
            }
            if (!any) text.Append(L("ui.upgrade.none"));
            var target = gameFlow.State == GameFlowController.GameFlowState.GameOver ? gameOverSummary : completeSummary;
            target.text = text.ToString();
        }

        private static string FormatComparison(PersonalRecords.Comparison comparison, bool clear)
        {
            if (!comparison.HasCurrent) return L("ui.records.none");
            string statusKey = comparison.Status == PersonalRecords.ComparisonStatus.First ?
                (clear ? "ui.records.first_clear" : "ui.records.first") :
                comparison.Status == PersonalRecords.ComparisonStatus.NewRecord ? "ui.records.new" :
                comparison.Status == PersonalRecords.ComparisonStatus.Equal ? "ui.records.equal" : "ui.records.slower";
            string status = L(statusKey);
            if (comparison.Status == PersonalRecords.ComparisonStatus.First || comparison.Status == PersonalRecords.ComparisonStatus.NewRecord)
                status = "<color=#EAC77E>" + status + "</color>";
            string previous = comparison.HasPrevious ? PersonalRecords.FormatTime(comparison.Previous) : L("ui.records.none");
            string difference = comparison.HasPrevious ? PersonalRecords.FormatDifference(comparison.Current - comparison.Previous) : "—";
            return $"{L("ui.records.current")}: {PersonalRecords.FormatTime(comparison.Current)}  ·  {L("ui.records.previous")}: {previous}  ·  {L("ui.records.difference")}: {difference}  ·  {status}";
        }

        private static string FormatTime(double seconds)
        {
            long whole = (long)System.Math.Max(0d, seconds);
            return $"{whole / 60:00}:{whole % 60:00}";
        }

        private IEnumerator FadeIn(CanvasGroup group)
        {
            float elapsed = 0f;
            group.alpha = fadeDuration <= 0f ? 1f : 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }
            group.alpha = 1f;
            fade = null;
        }
    }
}
