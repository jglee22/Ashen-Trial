using UnityEngine;
using UnityEngine.Pool;
using System.Collections.Generic;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    // 반복 생성되는 보스 투사체를 재사용해 Instantiate와 Destroy 호출을 줄인다.
    public sealed class BossProjectilePool : MonoBehaviour
    {
        [SerializeField] private BossProjectile projectilePrefab;
        [SerializeField, Min(1)] private int initialCapacity = 10;
        [SerializeField, Min(1)] private int maxSize = 20;
        private ObjectPool<BossProjectile> pool;
        private readonly List<BossProjectile> activeProjectiles = new List<BossProjectile>();

        public float ProjectileWidth
        {
            get
            {
                if (!TryGetProjectileWidth(out float width))
                    throw new System.InvalidOperationException("BossProjectilePool: 유효한 투사체 Prefab과 SphereCollider가 필요합니다.");
                return width;
            }
        }

        public bool TryGetProjectileWidth(out float width)
        {
            width = 0f;
            if (projectilePrefab == null || !projectilePrefab.TryGetComponent(out SphereCollider sphere))
            {
                Debug.LogError("BossProjectilePool: 투사체 Prefab과 SphereCollider가 필요합니다.", this);
                return false;
            }
            width = sphere.radius * projectilePrefab.transform.localScale.x * 2f;
            return true;
        }

        public BossProjectile Spawn(Vector3 position, Vector3 direction, float speed, float damage,
            float lifetime, Health target, CharacterController targetBody)
        {
            if (pool == null)
            {
                if (projectilePrefab == null)
                {
                    Debug.LogError("BossProjectilePool: 투사체 Prefab 참조가 필요합니다.", this);
                    return null;
                }
                pool = new ObjectPool<BossProjectile>(CreateProjectile, activeProjectiles.Add,
                    projectile => { activeProjectiles.Remove(projectile); }, DestroyProjectile,
                    true, Mathf.Max(1, initialCapacity), Mathf.Max(1, maxSize));
            }
            BossProjectile projectile = pool.Get();
            projectile.Launch(position, direction, speed, damage, lifetime, target, targetBody, pool);
            return projectile;
        }

        private BossProjectile CreateProjectile()
        {
            BossProjectile projectile = Instantiate(projectilePrefab, transform);
            projectile.gameObject.SetActive(false);
            return projectile;
        }

        public void ReleaseAllActive()
        {
            while (activeProjectiles.Count > 0)
                activeProjectiles[activeProjectiles.Count - 1].Release();
        }

        private void DestroyProjectile(BossProjectile projectile)
        {
            if (projectile != null) Destroy(projectile.gameObject);
        }

        private void OnDestroy()
        {
            activeProjectiles.Clear();
            pool?.Dispose();
        }
    }
}
