using UnityEngine;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    // 선택된 업그레이드의 런타임 배율만 관리하며 원본 Config 에셋은 변경하지 않는다.
    public sealed class PlayerUpgradeState : MonoBehaviour
    {
        [SerializeField] private Health health;
        public float AttackDamageMultiplier { get; private set; } = 1f;
        public float MoveSpeedMultiplier { get; private set; } = 1f;
        public float AttackSpeedMultiplier { get; private set; } = 1f;
        public float DodgeCooldownMultiplier { get; private set; } = 1f;
        public float FinisherDamageMultiplier { get; private set; } = 1f;
        public float DesperationDamageMultiplier { get; private set; } = 1f;
        public float MaxHealthBonus { get; private set; }
        public bool HasDesperation { get; private set; }
        public UpgradeDefinition SelectedUpgrade { get; private set; }
        private const float DesperationHealthThreshold = 0.5f;

        public static float PreviewMultiplier(float current, UpgradeDefinition upgrade)
        {
            return upgrade.Type == UpgradeDefinition.UpgradeType.DodgeCooldown
                ? current * (1f - upgrade.Value) : current * (1f + upgrade.Value);
        }

        private void Awake()
        {
            if (health != null) return;
            Debug.LogError("PlayerUpgradeState: Health 참조가 필요합니다.", this);
            enabled = false;
        }

        public bool TryApply(UpgradeDefinition upgrade)
        {
            if (!isActiveAndEnabled) return false;
            if (upgrade == null || upgrade.Value <= 0f || float.IsNaN(upgrade.Value) || float.IsInfinity(upgrade.Value))
            {
                Debug.LogError("PlayerUpgradeState: 유한한 양수 값을 가진 유효한 업그레이드가 필요합니다.", this);
                return false;
            }
            switch (upgrade.Type)
            {
                case UpgradeDefinition.UpgradeType.AttackDamage:
                    AttackDamageMultiplier = PreviewMultiplier(AttackDamageMultiplier, upgrade);
                    break;
                case UpgradeDefinition.UpgradeType.MoveSpeed:
                    MoveSpeedMultiplier = PreviewMultiplier(MoveSpeedMultiplier, upgrade);
                    break;
                case UpgradeDefinition.UpgradeType.MaxHealth:
                    health.IncreaseMaxHealth(upgrade.Value);
                    MaxHealthBonus += upgrade.Value;
                    break;
                case UpgradeDefinition.UpgradeType.AttackSpeed:
                    AttackSpeedMultiplier = PreviewMultiplier(AttackSpeedMultiplier, upgrade);
                    break;
                case UpgradeDefinition.UpgradeType.DodgeCooldown:
                    if (upgrade.Value >= 1f)
                    {
                        Debug.LogError("PlayerUpgradeState: 회피 쿨다운 감소율은 100%보다 작아야 합니다.", this);
                        return false;
                    }
                    DodgeCooldownMultiplier = PreviewMultiplier(DodgeCooldownMultiplier, upgrade);
                    break;
                case UpgradeDefinition.UpgradeType.ComboFinisher:
                    FinisherDamageMultiplier = PreviewMultiplier(FinisherDamageMultiplier, upgrade);
                    break;
                case UpgradeDefinition.UpgradeType.Desperation:
                    HasDesperation = true;
                    DesperationDamageMultiplier = 1f + upgrade.Value;
                    break;
                default:
                    Debug.LogError("PlayerUpgradeState: 지원하지 않는 업그레이드 유형입니다.", this);
                    return false;
            }
            SelectedUpgrade = upgrade;
            return true;
        }

        public float CurrentDesperationMultiplier => GetDesperationMultiplier(health);

        public float GetDesperationMultiplier(Health targetHealth)
        {
            if (!HasDesperation || targetHealth == null) return 1f;
            return GetDesperationMultiplier(targetHealth.CurrentHp, targetHealth.MaxHp);
        }

        public float GetDesperationMultiplier(float currentHealth, float maxHealth)
        {
            if (!HasDesperation || currentHealth > maxHealth * DesperationHealthThreshold) return 1f;
            return DesperationDamageMultiplier;
        }
    }
}
