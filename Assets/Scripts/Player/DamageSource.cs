using UnityEngine;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    public sealed class DamageSource : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float damageAmount = 25f;

        private void OnTriggerEnter(Collider other)
        {
            // 플레이어 공격 Trigger가 아닌 루트 CharacterController만 피해 대상으로 인정한다.
            if (!(other is CharacterController)) return;
            PlayerVitals player = other.GetComponent<PlayerVitals>();
            if (player != null) other.GetComponent<Health>().TakeDamage(damageAmount);
        }
    }
}
