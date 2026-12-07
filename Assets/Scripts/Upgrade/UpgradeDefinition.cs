using UnityEngine;
using UnityEngine.Localization.Settings;

namespace AshenTrial
{
    [CreateAssetMenu(fileName = "Upgrade", menuName = "Ashen Trial/업그레이드")]
    // 업그레이드 종류, 수치, 로컬라이즈된 표시 문구를 정의한다.
    public sealed class UpgradeDefinition : ScriptableObject
    {
        public enum UpgradeType { AttackDamage, MoveSpeed, MaxHealth, AttackSpeed, DodgeCooldown, ComboFinisher, Desperation }
        private const string UpgradeTable = "Upgrade";
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private UpgradeType type;
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0f), Tooltip("공격력과 속도는 비율 증가, 회피 쿨다운은 비율 감소, 최대 체력은 고정 수치 증가입니다.")]
        private float value;

        public string Id => id;
        public string DisplayName => GetLocalized($"upgrade.{id}.name", displayName);
        public string Description => GetLocalized($"upgrade.{id}.description", description);
        public UpgradeType Type => type;
        public Sprite Icon => icon;
        public float Value => value;

        private static string GetLocalized(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key) || LocalizationSettings.AvailableLocales == null ||
                LocalizationSettings.SelectedLocale == null)
                return fallback;
            string value = LocalizationSettings.StringDatabase.GetLocalizedString(UpgradeTable, key);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
