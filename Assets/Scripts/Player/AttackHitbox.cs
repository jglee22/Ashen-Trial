using System.Collections.Generic;
using UnityEngine;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class AttackHitbox : MonoBehaviour
    {
        [SerializeField, Tooltip("선택적 대상 제한입니다. 비워 두면 소유자를 제외한 모든 Health를 대상으로 합니다.")]
        private Health targetHealth;
        private readonly HashSet<Health> hitTargets = new HashSet<Health>();
        private BoxCollider hitCollider;
        private Transform owner;
        private Transform presentationHand;
        private System.Predicate<Collider> damageFilter;
        private float damage;
        public bool IsActive { get; private set; }

        private void Awake()
        {
            hitCollider = GetComponent<BoxCollider>();
            SetActive(false);
        }

        public void BeginSwing(float amount, Transform attacker, Transform impactHand = null)
        {
            SetActive(false);
            damageFilter = null;
            hitTargets.Clear();
            damage = amount;
            owner = attacker;
            presentationHand = impactHand;
        }

        public void SetDamageFilter(System.Predicate<Collider> filter) => damageFilter = filter;

        public void SetActive(bool active)
        {
            if (hitCollider == null) hitCollider = GetComponent<BoxCollider>();
            IsActive = active;
            hitCollider.enabled = active;
            if (!active) return;

            // 매 프레임 탐색하지 않고 Collider 활성화 시점에 이미 겹친 대상도 판정한다.
            Physics.SyncTransforms();
            Vector3 scale = transform.lossyScale;
            Vector3 halfSize = Vector3.Scale(hitCollider.size * 0.5f,
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            foreach (Collider other in Physics.OverlapBox(transform.TransformPoint(hitCollider.center),
                halfSize, transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Collide))
                TryHit(other);
        }

        private void OnTriggerEnter(Collider other) => TryHit(other);

        public void SweepMovement(Vector3 displacement)
        {
            if (!IsActive || displacement.sqrMagnitude < 0.000001f) return;
            Vector3 scale = transform.lossyScale;
            Vector3 halfSize = Vector3.Scale(hitCollider.size * 0.5f,
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            Vector3 previousCenter = transform.TransformPoint(hitCollider.center) - displacement;
            foreach (RaycastHit hit in Physics.BoxCastAll(previousCenter, halfSize,
                displacement.normalized, transform.rotation, displacement.magnitude,
                Physics.AllLayers, QueryTriggerInteraction.Collide))
                TryHit(hit.collider);
        }

        private void TryHit(Collider other)
        {
            if (!IsActive || owner == null || other.transform.IsChildOf(owner)) return;
            Health health = other.GetComponentInParent<Health>();
            if (targetHealth != null && health != targetHealth) return;
            if (health == null || !health.isActiveAndEnabled || health.IsDead ||
                health.transform.IsChildOf(owner)) return;
            // 자식 공격 Trigger나 시각 마커가 캐릭터의 피격 범위를 넓히지 않도록 제외한다.
            if (health.TryGetComponent<CharacterController>(out var body) && other != body) return;
            if (damageFilter != null && !damageFilter(other)) return;
            if (!hitTargets.Add(health)) return;
            Vector3 hitPoint = presentationHand != null
                ? presentationHand.position
                : transform.TransformPoint(hitCollider.center);
            health.TakeDamage(damage, hitPoint, owner);
        }

        private void OnDisable() => SetActive(false);

        private void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null) return;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = IsActive ? Color.red : Color.yellow;
            Gizmos.DrawWireCube(box.center, box.size);
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}
