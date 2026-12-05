using UnityEngine;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class BossTelegraph : MonoBehaviour
    {
        [SerializeField] private BoxCollider attackBounds;
        [SerializeField] private Transform meleeArea;
        [SerializeField] private Transform chargeLine;
        [SerializeField] private Transform circleArea;
        [SerializeField, Min(0.001f)] private float surfaceHeight = 0.03f;

        public bool IsVisible => meleeArea.gameObject.activeSelf ||
            chargeLine.gameObject.activeSelf || circleArea.gameObject.activeSelf;
        public Vector3 ChargeStart { get; private set; }
        public Vector3 ChargeDirection { get; private set; }
        public float ChargeWidth { get; private set; }
        public float ChargeLength { get; private set; }

        private void Awake()
        {
            if (attackBounds == null || meleeArea == null || chargeLine == null || circleArea == null)
            {
                Debug.LogError("BossTelegraph: 공격 경계와 세 개의 시각 참조가 필요합니다.", this);
                enabled = false;
                return;
            }
            Hide();
        }

        public void Show(BossController.Pattern pattern, float chargeDistance, float aoeRadius)
        {
            if (!isActiveAndEnabled) return;
            Vector3 center = attackBounds.transform.TransformPoint(attackBounds.center);
            center.y = transform.position.y + surfaceHeight;
            Vector3 scale = attackBounds.transform.lossyScale;
            Vector3 size = Vector3.Scale(attackBounds.size,
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            meleeArea.SetPositionAndRotation(center, attackBounds.transform.rotation);
            meleeArea.localScale = new Vector3(size.x, surfaceHeight, size.z);
            ChargeStart = new Vector3(transform.position.x, center.y, transform.position.z);
            ChargeDirection = transform.forward;
            ChargeWidth = size.x;
            ChargeLength = chargeDistance;
            chargeLine.SetPositionAndRotation(ChargeStart + ChargeDirection * (ChargeLength * 0.5f),
                transform.rotation);
            chargeLine.localScale = new Vector3(ChargeWidth, surfaceHeight, ChargeLength);
            circleArea.position = new Vector3(transform.position.x, center.y, transform.position.z);
            circleArea.localScale = new Vector3(aoeRadius * 2f, surfaceHeight * 0.5f, aoeRadius * 2f);
            meleeArea.gameObject.SetActive(pattern == BossController.Pattern.MeleeCombo);
            chargeLine.gameObject.SetActive(pattern == BossController.Pattern.Charge);
            circleArea.gameObject.SetActive(pattern == BossController.Pattern.CircleAoE);
        }

        public void Hide()
        {
            if (meleeArea != null) meleeArea.gameObject.SetActive(false);
            if (chargeLine != null) chargeLine.gameObject.SetActive(false);
            if (circleArea != null) circleArea.gameObject.SetActive(false);
        }

        private void OnDisable() => Hide();
    }
}
