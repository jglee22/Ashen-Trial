using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class SettingsPanel : MonoBehaviour
    {
        private const string MasterKey = "Settings.MasterVolume";
        private const string BgmKey = "Settings.BGMVolume";
        private const string SfxKey = "Settings.SFXVolume";
        private const string LanguageKey = "Settings.Language";
        private const float DefaultVolume = 1f;
        private const float MinimumDecibels = -80f;
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject menu;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Text masterValue;
        [SerializeField] private TMP_Text bgmValue;
        [SerializeField] private TMP_Text sfxValue;
        [SerializeField] private TMP_Dropdown languageDropdown;
        private bool initialized;
        private bool dirty;
        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            if (mixer == null || panel == null || menu == null || masterSlider == null || bgmSlider == null ||
                sfxSlider == null || masterValue == null || bgmValue == null || sfxValue == null || languageDropdown == null)
            {
                Debug.LogError("SettingsPanel: 믹서, 패널 및 UI 참조가 필요합니다.", this);
                enabled = false;
                return;
            }
            panel.SetActive(false);
        }

        private IEnumerator Start()
        {
            ApplyVolume(masterSlider, masterValue, MasterKey, "MasterVolume", ReadVolume(MasterKey));
            ApplyVolume(bgmSlider, bgmValue, BgmKey, "BGMVolume", ReadVolume(BgmKey));
            ApplyVolume(sfxSlider, sfxValue, SfxKey, "SFXVolume", ReadVolume(SfxKey));
            yield return LocalizationSettings.InitializationOperation;
            var locales = LocalizationSettings.AvailableLocales;
            var korean = locales.GetLocale("ko");
            var english = locales.GetLocale("en");
            if (korean == null || english == null)
            {
                Debug.LogError("SettingsPanel: 한국어와 영어 Locale이 필요합니다.", this);
                yield break;
            }
            string savedLanguage = PlayerPrefs.GetString(LanguageKey, "");
            if (savedLanguage == "ko") LocalizationSettings.SelectedLocale = korean;
            else if (savedLanguage == "en") LocalizationSettings.SelectedLocale = english;
            languageDropdown.ClearOptions();
            languageDropdown.AddOptions(new System.Collections.Generic.List<string> { "한국어", "English" });
            UpdateLanguage();
            initialized = true;
            masterSlider.onValueChanged.AddListener(OnMasterChanged);
            bgmSlider.onValueChanged.AddListener(OnBgmChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
            languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private static float ReadVolume(string key)
        {
            float value = PlayerPrefs.GetFloat(key, DefaultVolume);
            return float.IsNaN(value) || float.IsInfinity(value) || value < 0f || value > 1f ? DefaultVolume : value;
        }

        private void ApplyVolume(Slider slider, TMP_Text label, string key, string parameter, float value)
        {
            slider.SetValueWithoutNotify(value * 100f);
            label.SetText("{0:0}%", value * 100f);
            float db = value <= 0f ? MinimumDecibels : Mathf.Max(MinimumDecibels, 20f * Mathf.Log10(value));
            if (!mixer.SetFloat(parameter, db)) Debug.LogError("SettingsPanel: AudioMixer 파라미터를 찾을 수 없습니다: " + parameter, this);
        }

        private void SetVolume(Slider slider, TMP_Text label, string key, string parameter, float value)
        {
            float normalized = Mathf.Clamp01(value / 100f);
            ApplyVolume(slider, label, key, parameter, normalized);
            PlayerPrefs.SetFloat(key, normalized);
            dirty = true;
        }

        private void OnMasterChanged(float value) => SetVolume(masterSlider, masterValue, MasterKey, "MasterVolume", value);
        private void OnBgmChanged(float value) => SetVolume(bgmSlider, bgmValue, BgmKey, "BGMVolume", value);
        private void OnSfxChanged(float value) => SetVolume(sfxSlider, sfxValue, SfxKey, "SFXVolume", value);

        private void OnLanguageChanged(int index)
        {
            if (!initialized || index < 0 || index > 1) return;
            string code = index == 0 ? "ko" : "en";
            var locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            if (locale == null) { Debug.LogError("SettingsPanel: Locale을 찾을 수 없습니다: " + code, this); return; }
            LocalizationSettings.SelectedLocale = locale;
            PlayerPrefs.SetString(LanguageKey, code);
            dirty = true;
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale locale) => UpdateLanguage();
        private void UpdateLanguage()
        {
            var locale = LocalizationSettings.SelectedLocale;
            if (locale != null) languageDropdown.SetValueWithoutNotify(locale.Identifier.Code == "ko" ? 0 : 1);
        }

        public void Open()
        {
            if (!initialized || IsOpen) return;
            menu.SetActive(false);
            panel.SetActive(true);
            UpdateLanguage();
        }

        public void Close()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            menu.SetActive(true);
            Save();
        }

        private void Save()
        {
            if (!dirty) return;
            PlayerPrefs.Save();
            dirty = false;
        }

        private void OnApplicationQuit() => Save();
        private void OnDestroy()
        {
            Save();
            if (!initialized) return;
            masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
            bgmSlider.onValueChanged.RemoveListener(OnBgmChanged);
            sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
            languageDropdown.onValueChanged.RemoveListener(OnLanguageChanged);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }
    }
}
