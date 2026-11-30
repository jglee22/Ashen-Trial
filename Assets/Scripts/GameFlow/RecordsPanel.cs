using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class RecordsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject menu;
        [SerializeField] private TMP_Text recordsText;
        private bool initialized;
        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            if (panel == null || menu == null || recordsText == null)
            {
                Debug.LogError("RecordsPanel: 패널, 메뉴, 기록 텍스트 참조가 필요합니다.", this);
                enabled = false;
                return;
            }
            panel.SetActive(false);
        }

        private IEnumerator Start()
        {
            yield return LocalizationSettings.InitializationOperation;
            initialized = true;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        public void Open()
        {
            if (!isActiveAndEnabled || !initialized || IsOpen) return;
            menu.SetActive(false);
            panel.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            menu.SetActive(true);
        }

        private void OnLocaleChanged(Locale locale) { if (IsOpen) Refresh(); }
        private void Refresh()
        {
            var text = new StringBuilder();
            string none = LocalizationSettings.StringDatabase.GetLocalizedString("UI", "ui.records.none");
            text.Append(LocalizationSettings.StringDatabase.GetLocalizedString("UI", "ui.records.best_clear"))
                .Append(": ").Append(PersonalRecords.TryGetClear(out double clear) ? PersonalRecords.FormatTime(clear) : none);
            for (int i = 0; i < 3; i++)
                text.Append("\n\n").Append(CombatHud.GetBossName(i)).Append(" · ")
                    .Append(LocalizationSettings.StringDatabase.GetLocalizedString("UI", "ui.records.best_boss")).Append(": ")
                    .Append(PersonalRecords.TryGetBoss(i, out double value) ? PersonalRecords.FormatTime(value) : none);
            recordsText.text = text.ToString();
        }

        private void OnDestroy()
        {
            if (initialized) LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }
    }
}
