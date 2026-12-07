using System;
using System.Collections.Generic;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    // 중복 선택을 제외한 세 장의 업그레이드 선택지를 구성하고 적용한다.
    public sealed class UpgradeSelectionController : MonoBehaviour
    {
        private const int ChoiceCount = 3;
        [SerializeField] private PlayerUpgradeState playerUpgrades;
        [SerializeField] private GameObject selectionPanel;
        [SerializeField, FormerlySerializedAs("choices")] private UpgradeDefinition[] pool;
        [SerializeField] private Button[] buttons;
        [SerializeField] private TMP_Text[] names;
        [SerializeField] private TMP_Text[] descriptions;
        [SerializeField] private GameAudio gameAudio;
        [SerializeField] private TMP_Text[] previews;
        [SerializeField] private TMP_Text acquiredText;
        [SerializeField] private Image[] cardAccents;
        [SerializeField] private Image[] cardIcons;
        [SerializeField] private Color attackAccent = new Color(0.85f, 0.43f, 0.30f);
        [SerializeField] private Color healthAccent = new Color(0.46f, 0.75f, 0.52f);
        [SerializeField] private Color dodgeAccent = new Color(0.42f, 0.67f, 0.86f);
        [SerializeField] private Color defaultAccent = new Color(0.78f, 0.64f, 0.4f);
        [SerializeField, Min(0f)] private float cardEntranceDuration = 0.18f;
        [SerializeField, Min(0f)] private float cardEntranceInterval = 0.06f;
        [SerializeField, Min(0f)] private float selectionDuration = 0.2f;
        [SerializeField] private Vector2 entranceOffset = new Vector2(0f, -20f);
        private readonly HashSet<UpgradeDefinition> selectedUpgrades = new HashSet<UpgradeDefinition>();
        private readonly UpgradeDefinition[] choices = new UpgradeDefinition[ChoiceCount];
        private int[] rollIndices;
        private PlayerCombat combat;
        private PlayerMovement movement;
        private PlayerDodge dodge;
        private Health health;
        private CanvasGroup[] cardGroups;
        private RectTransform[] cardRects;
        private Vector2[] cardPositions;
        private Coroutine presentation;
        public bool IsOpen { get; private set; }
        public IReadOnlyCollection<UpgradeDefinition> SelectedUpgrades => selectedUpgrades;
        public event Action SelectionCompleted;

        private void Awake()
        {
            if (playerUpgrades == null || selectionPanel == null || pool == null || buttons == null ||
                names == null || descriptions == null || pool.Length < ChoiceCount || buttons.Length != ChoiceCount ||
                names.Length != ChoiceCount || descriptions.Length != ChoiceCount)
            {
                Debug.LogError("UpgradeSelectionController: 플레이어, 패널, 최소 세 개의 풀 항목과 완전한 카드 세 개가 필요합니다.", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < ChoiceCount; i++)
            {
                if (buttons[i] != null && names[i] != null && descriptions[i] != null) continue;
                Debug.LogError("UpgradeSelectionController: 선택지 참조가 누락되었습니다.", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i] == null)
                {
                    Debug.LogError("UpgradeSelectionController: 풀 항목이 누락되었습니다.", this);
                    enabled = false;
                    return;
                }
                for (int j = 0; j < i; j++)
                {
                    if (pool[i] != pool[j]) continue;
                    Debug.LogError("UpgradeSelectionController: 풀에는 서로 다른 정의만 포함되어야 합니다.", this);
                    enabled = false;
                    return;
                }
            }
            rollIndices = new int[pool.Length];
            combat = playerUpgrades.GetComponent<PlayerCombat>();
            movement = playerUpgrades.GetComponent<PlayerMovement>();
            dodge = playerUpgrades.GetComponent<PlayerDodge>();
            health = playerUpgrades.GetComponent<Health>();
            if (combat == null || movement == null || dodge == null || health == null || acquiredText == null ||
                previews == null || previews.Length != ChoiceCount || Array.Exists(previews, item => item == null) ||
                cardAccents == null || cardAccents.Length != ChoiceCount || Array.Exists(cardAccents, item => item == null) ||
                cardIcons == null || cardIcons.Length != ChoiceCount || Array.Exists(cardIcons, item => item == null))
            {
                Debug.LogError("UpgradeSelectionController: 능력치 컴포넌트, 미리보기 및 획득 목록 참조가 필요합니다.", this);
                enabled = false;
                return;
            }
            cardGroups = new CanvasGroup[ChoiceCount];
            cardRects = new RectTransform[ChoiceCount];
            cardPositions = new Vector2[ChoiceCount];
            for (int i = 0; i < ChoiceCount; i++)
            {
                cardRects[i] = buttons[i].transform.parent as RectTransform;
                cardGroups[i] = cardRects[i] != null ? cardRects[i].GetComponent<CanvasGroup>() : null;
                if (cardGroups[i] == null || cardRects[i] == null)
                {
                    Debug.LogError("UpgradeSelectionController: 카드에 CanvasGroup과 RectTransform이 필요합니다.", this);
                    enabled = false;
                    return;
                }
                cardPositions[i] = cardRects[i].anchoredPosition;
            }
            selectionPanel.SetActive(false);
        }

        public void Show()
        {
            if (!isActiveAndEnabled || IsOpen) return;
            int availableCount = 0;
            for (int i = 0; i < pool.Length; i++)
                if (!selectedUpgrades.Contains(pool[i])) rollIndices[availableCount++] = i;
            if (availableCount < ChoiceCount)
            {
                Debug.LogError("UpgradeSelectionController: 세 개의 선택지를 구성할 만큼 선택되지 않은 업그레이드가 없습니다.", this);
                return;
            }
            IsOpen = true;
            for (int i = 0; i < ChoiceCount; i++)
            {
                int selected = UnityEngine.Random.Range(i, availableCount);
                int swap = rollIndices[i];
                rollIndices[i] = rollIndices[selected];
                rollIndices[selected] = swap;
                choices[i] = pool[rollIndices[i]];
                buttons[i].interactable = false;
            }
            ApplyChoiceTexts();
            selectionPanel.SetActive(true);
            presentation = StartCoroutine(ShowCards());
        }

        public void Select(int index)
        {
            if (!isActiveAndEnabled || !IsOpen || !selectionPanel.activeInHierarchy || index < 0 || index >= ChoiceCount ||
                !buttons[index].interactable) return;
            IsOpen = false;
            if (!playerUpgrades.TryApply(choices[index]))
            {
                IsOpen = true;
                return;
            }
            selectedUpgrades.Add(choices[index]);
            gameAudio?.PlayUiConfirm();
            foreach (Button button in buttons) button.interactable = false;
            if (presentation != null) StopCoroutine(presentation);
            presentation = StartCoroutine(ConfirmSelection(index));
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
            if (presentation != null) StopCoroutine(presentation);
            presentation = null;
            RestoreCards();
            IsOpen = false;
            if (selectionPanel != null) selectionPanel.SetActive(false);
        }

        private void OnSelectedLocaleChanged(Locale _)
        {
            if (!IsOpen) return;
            ApplyChoiceTexts();
        }

        private void ApplyChoiceTexts()
        {
            for (int i = 0; i < ChoiceCount; i++)
            {
                if (choices[i] == null || names[i] == null || descriptions[i] == null) continue;
                names[i].text = choices[i].DisplayName;
                descriptions[i].text = choices[i].Description;
                previews[i].text = GetPreview(choices[i]);
                switch (choices[i].Type)
                {
                    case UpgradeDefinition.UpgradeType.AttackDamage: cardAccents[i].color = attackAccent; break;
                    case UpgradeDefinition.UpgradeType.MaxHealth: cardAccents[i].color = healthAccent; break;
                    case UpgradeDefinition.UpgradeType.DodgeCooldown: cardAccents[i].color = dodgeAccent; break;
                    default: cardAccents[i].color = defaultAccent; break;
                }
                cardIcons[i].sprite = choices[i].Icon;
                cardIcons[i].enabled = choices[i].Icon != null;
                cardIcons[i].color = cardAccents[i].color;
            }
            var namesList = new List<string>();
            foreach (var item in selectedUpgrades) namesList.Add(item.DisplayName);
            string title = Localize("ui.upgrade.acquired");
            acquiredText.text = title + ": " + (namesList.Count == 0 ? Localize("ui.upgrade.none") : string.Join(", ", namesList));
        }

        private static string Localize(string key) => LocalizationSettings.StringDatabase.GetLocalizedString("UI", key);

        private string GetPreview(UpgradeDefinition upgrade)
        {
            float factor;
            switch (upgrade.Type)
            {
                case UpgradeDefinition.UpgradeType.AttackDamage:
                    factor = PlayerUpgradeState.PreviewMultiplier(playerUpgrades.AttackDamageMultiplier, upgrade) / playerUpgrades.AttackDamageMultiplier;
                    return Compare("ui.stat.attack", combat.AttackDamage, combat.AttackDamage * factor) + "\n" +
                        Compare("ui.stat.heavy", combat.HeavyAttackDamage, combat.HeavyAttackDamage * factor) + "\n" +
                        Compare("ui.stat.finisher", combat.FinisherDamage, combat.FinisherDamage * factor);
                case UpgradeDefinition.UpgradeType.MoveSpeed:
                    factor = PlayerUpgradeState.PreviewMultiplier(playerUpgrades.MoveSpeedMultiplier, upgrade) / playerUpgrades.MoveSpeedMultiplier;
                    return Compare("ui.stat.move", movement.MoveSpeed, movement.MoveSpeed * factor);
                case UpgradeDefinition.UpgradeType.MaxHealth:
                    string healthPreview = Compare("ui.stat.health", health.MaxHp, health.PreviewIncreasedMaxHealth(upgrade.Value)) + "\n" +
                        Compare("ui.stat.current_health", health.CurrentHp, health.PreviewIncreasedCurrentHealth(upgrade.Value));
                    float currentDesperation = playerUpgrades.CurrentDesperationMultiplier;
                    float nextDesperation = playerUpgrades.GetDesperationMultiplier(health.PreviewIncreasedCurrentHealth(upgrade.Value),
                        health.PreviewIncreasedMaxHealth(upgrade.Value));
                    if (!Mathf.Approximately(currentDesperation, nextDesperation))
                    {
                        factor = nextDesperation / currentDesperation;
                        healthPreview += "\n" + Compare("ui.stat.attack", combat.AttackDamage, combat.AttackDamage * factor) +
                            "\n" + Compare("ui.stat.heavy", combat.HeavyAttackDamage, combat.HeavyAttackDamage * factor) +
                            "\n" + Compare("ui.stat.finisher", combat.FinisherDamage, combat.FinisherDamage * factor);
                    }
                    return healthPreview;
                case UpgradeDefinition.UpgradeType.AttackSpeed:
                    return Compare("ui.stat.attack_speed", playerUpgrades.AttackSpeedMultiplier * 100f,
                        PlayerUpgradeState.PreviewMultiplier(playerUpgrades.AttackSpeedMultiplier, upgrade) * 100f, "%");
                case UpgradeDefinition.UpgradeType.DodgeCooldown:
                    factor = PlayerUpgradeState.PreviewMultiplier(playerUpgrades.DodgeCooldownMultiplier, upgrade) / playerUpgrades.DodgeCooldownMultiplier;
                    return Compare("ui.stat.dodge", dodge.CooldownDuration, dodge.CooldownDuration * factor, Localize("ui.stat.seconds"), true);
                case UpgradeDefinition.UpgradeType.ComboFinisher:
                    factor = PlayerUpgradeState.PreviewMultiplier(playerUpgrades.FinisherDamageMultiplier, upgrade) / playerUpgrades.FinisherDamageMultiplier;
                    return Compare("ui.stat.finisher", combat.FinisherDamage, combat.FinisherDamage * factor);
                case UpgradeDefinition.UpgradeType.Desperation:
                    return upgrade.Description;
                default: return string.Empty;
            }
        }

        private static string Compare(string key, float current, float next, string unit = "", bool lowerIsBetter = false)
        {
            string color = Mathf.Approximately(current, next) ? "#E8DFCE" :
                (lowerIsBetter ? next < current : next > current) ? "#A9D9A0" : "#E8A99E";
            return $"{Localize(key)}: {current:0.##}{unit} → <color={color}>{next:0.##}{unit}</color>";
        }

        private IEnumerator ShowCards()
        {
            for (int i = 0; i < ChoiceCount; i++) { cardGroups[i].alpha = 0f; cardRects[i].anchoredPosition = cardPositions[i] + entranceOffset; }
            float elapsed = 0f;
            float total = cardEntranceDuration + cardEntranceInterval * (ChoiceCount - 1);
            while (elapsed < total)
            {
                elapsed += Time.unscaledDeltaTime;
                for (int i = 0; i < ChoiceCount; i++)
                {
                    float progress = cardEntranceDuration <= 0f ? (elapsed >= i * cardEntranceInterval ? 1f : 0f) :
                        Mathf.Clamp01((elapsed - i * cardEntranceInterval) / cardEntranceDuration);
                    cardGroups[i].alpha = progress;
                    cardRects[i].anchoredPosition = Vector2.Lerp(cardPositions[i] + entranceOffset, cardPositions[i], progress);
                }
                yield return null;
            }
            RestoreCards();
            foreach (Button button in buttons) button.interactable = true;
            presentation = null;
        }

        private IEnumerator ConfirmSelection(int index)
        {
            float elapsed = 0f;
            while (elapsed < selectionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = selectionDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / selectionDuration);
                for (int i = 0; i < ChoiceCount; i++) cardGroups[i].alpha = i == index ? 1f : 1f - progress * 0.7f;
                yield return null;
            }
            RestoreCards();
            presentation = null;
            selectionPanel.SetActive(false);
            SelectionCompleted?.Invoke();
        }

        private void RestoreCards()
        {
            if (cardGroups == null || cardRects == null || cardPositions == null) return;
            for (int i = 0; i < ChoiceCount; i++)
            {
                if (cardGroups[i] != null) cardGroups[i].alpha = 1f;
                if (cardRects[i] != null) cardRects[i].anchoredPosition = cardPositions[i];
            }
        }
    }
}
