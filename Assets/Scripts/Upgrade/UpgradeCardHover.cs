using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class UpgradeCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField, Min(1f)] private float hoverScale = 1.04f;
        [SerializeField] private Button button;
        private Vector3 originalScale;

        private void Awake()
        {
            originalScale = transform.localScale;
            if (button == null)
            {
                Debug.LogError("UpgradeCardHover: 선택 버튼 참조가 필요합니다.", this);
                enabled = false;
                return;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button.interactable) transform.localScale = originalScale * hoverScale;
        }

        public void OnPointerExit(PointerEventData eventData) => transform.localScale = originalScale;
        private void OnDisable() => transform.localScale = originalScale;
    }
}
