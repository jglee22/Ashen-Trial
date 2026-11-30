using UnityEngine;
using UnityEngine.Pool;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public sealed class BossProjectile : MonoBehaviour
    {
        private SphereCollider hitCollider;
        private CharacterController targetBody;
        private Health targetHealth;
        private float damage;
        private float remainingLifetime;
        private bool launched;
        private bool spent;
        private IObjectPool<BossProjectile> pool;

        public Vector3 Direction { get; private set; }
        public float Speed { get; private set; }

        private void Awake() => hitCollider = GetComponent<SphereCollider>();

        public void Launch(Vector3 position, Vector3 direction, float speed, float amount, float lifetime,
            Health target, CharacterController body, IObjectPool<BossProjectile> ownerPool)
        {
            pool = ownerPool;
            launched = true;
            if (target == null || body == null || direction.sqrMagnitude < 0.000001f || speed <= 0f || lifetime <= 0f)
            {
                Debug.LogError("BossProjectile: 유효한 방향, 속도, 수명, 대상 참조가 필요합니다.", this);
                Release();
                return;
            }
            Direction = direction.normalized;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(Direction));
            Speed = speed;
            damage = amount;
            remainingLifetime = lifetime;
            targetHealth = target;
            targetBody = body;
            spent = false;
            hitCollider.enabled = true;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (!launched || spent) return;
            float step = Mathf.Min(Time.deltaTime, remainingLifetime);
            Vector3 displacement = Direction * (Speed * step);
            // 시각·공격 Collider는 무시하고 지정한 몸체만 Sweep한다.
            // 프레임 사이에 몸체를 완전히 통과하는 빠른 투사체도 판정할 수 있다.
            if (targetBody != null && targetBody.enabled && targetBody.gameObject.activeInHierarchy)
            {
                float radius = hitCollider.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x),
                    Mathf.Max(Mathf.Abs(transform.lossyScale.y), Mathf.Abs(transform.lossyScale.z)));
                Vector3 start = transform.TransformPoint(hitCollider.center);
                Vector3 scale = targetBody.transform.lossyScale;
                float bodyRadius = targetBody.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
                float halfSegment = Mathf.Max(0f, targetBody.height * Mathf.Abs(scale.y) * 0.5f - bodyRadius);
                Vector3 center = targetBody.transform.TransformPoint(targetBody.center);
                // 이 아레나의 전투자는 수직을 유지한다. 이동 구간의 가장 가까운 수평 지점으로
                // 투사체 높이에서 Capsule까지의 거리를 계산한다.
                float along = Mathf.Clamp(Vector3.Dot(center - start, Direction), 0f, displacement.magnitude);
                Vector3 closest = start + Direction * along;
                Vector3 onBody = new Vector3(center.x, Mathf.Clamp(closest.y,
                    center.y - halfSegment, center.y + halfSegment), center.z);
                if ((closest - onBody).sqrMagnitude <= (radius + bodyRadius) * (radius + bodyRadius))
                {
                    Hit();
                    return;
                }
            }
            transform.position += displacement;
            remainingLifetime -= step;
            if (remainingLifetime <= 0f) Release();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (launched && !spent && other == targetBody) Hit();
        }

        private void Hit()
        {
            spent = true;
            hitCollider.enabled = false;
            if (targetHealth != null && targetHealth.isActiveAndEnabled && !targetHealth.IsDead)
                targetHealth.TakeDamage(damage);
            Release();
        }

        internal void Release()
        {
            if (!launched) return;
            launched = false;
            spent = true;
            hitCollider.enabled = false;
            targetHealth = null;
            targetBody = null;
            Direction = Vector3.zero;
            Speed = 0f;
            damage = 0f;
            remainingLifetime = 0f;
            gameObject.SetActive(false);
            IObjectPool<BossProjectile> ownerPool = pool;
            pool = null;
            ownerPool.Release(this);
        }
    }
}
