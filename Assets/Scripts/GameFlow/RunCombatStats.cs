using System;
using UnityEngine;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class RunCombatStats : MonoBehaviour
    {
        public enum EncounterResult { NotReached, Defeated, Failed }
        private Health player;
        private Health[] bosses;
        private Action<float, Transform>[] bossDamageHandlers;
        private readonly double[] seconds = new double[3];
        private readonly EncounterResult[] results = new EncounterResult[3];
        private int currentIndex = -1;
        private double startedAt;
        private bool running;
        private bool paused;
        private bool finalized;
        private bool subscribed;
        public float DamageDealt { get; private set; }
        public float DamageReceived { get; private set; }
        public float ResultHp { get; private set; }
        public float ResultMaxHp { get; private set; }
        public int DefeatedCount { get; private set; }
        public bool Finalized => finalized;

        public void Initialize(Health playerHealth, Health[] bossHealth)
        {
            if (player != null || playerHealth == null || bossHealth == null || bossHealth.Length != seconds.Length)
            {
                Debug.LogError("RunCombatStats: 플레이어와 세 보스 참조가 필요하며 중복 초기화할 수 없습니다.", this);
                return;
            }
            player = playerHealth;
            bosses = bossHealth;
            bossDamageHandlers = new Action<float, Transform>[bosses.Length];
            for (int i = 0; i < bosses.Length; i++)
            {
                int index = i;
                bossDamageHandlers[i] = (amount, attacker) => OnBossDamage(index, amount, attacker);
            }
            Subscribe();
        }

        public void BeginEncounter(int index)
        {
            if (finalized || player == null || running || index < 0 || index >= seconds.Length) return;
            currentIndex = index;
            running = true;
            paused = false;
            startedAt = Time.realtimeSinceStartupAsDouble;
        }

        public void SetPaused(bool value)
        {
            if (!running || paused == value) return;
            if (value) AccumulateTime();
            else startedAt = Time.realtimeSinceStartupAsDouble;
            paused = value;
        }

        public void EndEncounter(bool defeated, bool finalResult)
        {
            if (!running || finalized) return;
            if (!paused) AccumulateTime();
            running = false;
            paused = false;
            results[currentIndex] = defeated ? EncounterResult.Defeated : EncounterResult.Failed;
            if (defeated) DefeatedCount++;
            if (!finalResult) return;
            ResultHp = player.CurrentHp;
            ResultMaxHp = player.MaxHp;
            finalized = true;
        }

        private void AccumulateTime() => seconds[currentIndex] += Math.Max(0d, Time.realtimeSinceStartupAsDouble - startedAt);
        public double EncounterSeconds(int index) => seconds[index] + (running && !paused && currentIndex == index ? Math.Max(0d, Time.realtimeSinceStartupAsDouble - startedAt) : 0d);
        public double TotalSeconds => EncounterSeconds(0) + EncounterSeconds(1) + EncounterSeconds(2);
        public EncounterResult Result(int index) => results[index];
        private void OnPlayerDamage(float amount) { if (running && !paused && !finalized) DamageReceived += amount; }
        private void OnBossDamage(int index, float amount, Transform attacker)
        {
            if (running && !paused && !finalized && index == currentIndex && attacker != null &&
                (attacker == player.transform || attacker.IsChildOf(player.transform))) DamageDealt += amount;
        }

        private void OnEnable() => Subscribe();

        private void Subscribe()
        {
            if (subscribed || player == null || bosses == null || bossDamageHandlers == null) return;
            player.DamageApplied += OnPlayerDamage;
            for (int i = 0; i < bosses.Length; i++) bosses[i].DamageAppliedBy += bossDamageHandlers[i];
            subscribed = true;
        }

        private void OnDisable()
        {
            if (!subscribed) return;
            if (player != null) player.DamageApplied -= OnPlayerDamage;
            if (bosses != null && bossDamageHandlers != null)
                for (int i = 0; i < bosses.Length; i++)
                    if (bosses[i] != null) bosses[i].DamageAppliedBy -= bossDamageHandlers[i];
            subscribed = false;
        }
    }
}
