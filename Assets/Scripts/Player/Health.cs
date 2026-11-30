using UnityEngine;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    // 피해, 무적 판정, 사망 이벤트를 제공하는 공통 체력 컴포넌트다.
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHp = 100f;
        [SerializeField, Tooltip("런타임 체력입니다. Awake에서 최대 체력으로 초기화됩니다.")]
        private float currentHp;
        [SerializeField] private bool deactivateOnDeath = true;

        public System.Func<bool> DamageBlocked { private get; set; }
        public event System.Action Damaged;
        public event System.Action<float> DamageApplied;
        public event System.Action<float, Transform> DamageAppliedBy;
        public event System.Action Died;
        public event System.Action Changed;

        public float MaxHp => Mathf.Max(1f, maxHp);
        public float CurrentHp => currentHp;
        public bool IsDead => currentHp <= 0f;

        public bool TryGetLastHitPoint(out Vector3 hitPoint)
        {
            hitPoint = lastHitPoint;
            return hasLastHitPoint;
        }

        private void Awake()
        {
            if (!initialized) Initialize(MaxHp);
        }

        private bool initialized;
        private Vector3 lastHitPoint;
        private bool hasLastHitPoint;

        public void Initialize(float maximum)
        {
            maxHp = Mathf.Max(1f, maximum);
            currentHp = MaxHp;
            initialized = true;
            Changed?.Invoke();
        }

        public void IncreaseMaxHealth(float amount)
        {
            if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            bool wasDead = IsDead;
            float nextCurrentHp = PreviewIncreasedCurrentHealth(amount);
            maxHp = PreviewIncreasedMaxHealth(amount);
            if (!wasDead) currentHp = nextCurrentHp;
            Changed?.Invoke();
        }

        public float PreviewIncreasedMaxHealth(float amount) => MaxHp + amount;
        public float PreviewIncreasedCurrentHealth(float amount) => IsDead ? currentHp : Mathf.Min(PreviewIncreasedMaxHealth(amount), currentHp + amount);

        public void TakeDamage(float amount) => TakeDamage(amount, false, default, null);

        public void TakeDamage(float amount, Vector3 hitPoint) => TakeDamage(amount, true, hitPoint, null);

        public void TakeDamage(float amount, Vector3 hitPoint, Transform attacker) => TakeDamage(amount, true, hitPoint, attacker);

        private void TakeDamage(float amount, bool hasHitPoint, Vector3 hitPoint, Transform attacker)
        {
            if (!isActiveAndEnabled || IsDead || amount <= 0f || float.IsNaN(amount)) return;
            if (DamageBlocked != null && DamageBlocked()) return;
            float previousHp = currentHp;
            currentHp = Mathf.Max(0f, currentHp - amount);
            float appliedDamage = previousHp - currentHp;
            if (appliedDamage > 0f) Changed?.Invoke();
            Damaged?.Invoke();
            if (appliedDamage > 0f)
            {
                hasLastHitPoint = hasHitPoint;
                lastHitPoint = hitPoint;
                DamageApplied?.Invoke(appliedDamage);
                DamageAppliedBy?.Invoke(appliedDamage, attacker);
                hasLastHitPoint = false;
            }
            if (IsDead)
            {
                Died?.Invoke();
                if (deactivateOnDeath) gameObject.SetActive(false);
            }
        }
    }
}
