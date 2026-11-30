using UnityEngine;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class RunRecordTracker : MonoBehaviour
    {
        private readonly PersonalRecords.Comparison[] bosses = new PersonalRecords.Comparison[3];
        public PersonalRecords.Comparison Clear { get; private set; }
        public PersonalRecords.Comparison Boss(int index) => bosses[index];

        public void RecordDefeat(RunCombatStats stats, int index)
        {
            if (stats == null || index < 0 || index >= bosses.Length || bosses[index].HasCurrent ||
                stats.Result(index) != RunCombatStats.EncounterResult.Defeated) return;
            bosses[index] = PersonalRecords.RecordBoss(index, stats.EncounterSeconds(index));
            if (index == bosses.Length - 1 && stats.Finalized && stats.DefeatedCount == bosses.Length && !Clear.HasCurrent)
                Clear = PersonalRecords.RecordClear(stats.TotalSeconds);
        }
    }
}
