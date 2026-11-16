using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class Bullet : BaseProjectile
    {
        [SerializeField] private string targetTag;

        private float m_finalDamage;

        public override void Initialize(ProjectileDefinition definition, GameObject owner, float attackPower)
        {
            base.Initialize(definition, owner, attackPower);
            m_finalDamage = CalculateFinalDamage();
        }

        // Sát thương cuối tạm thời tính bằng chỉ số attack của Player + chỉ số damage của Projectile
        private float CalculateFinalDamage()
        {
            return Mathf.Max(0f, attackPower + damage);
        }    

        protected override void ApplyDamage(GameObject target)
        {
            var damageable = target.GetComponent<IDamageable>();
            if (damageable == null || damageable.IsDead)
            {
                return;
            }
            damageable.TakeDamage(m_finalDamage);
        }

        protected override void Move()
        {
            transform.position += transform.forward * (speed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isDespawned)
            {
                return;
            }    
            if (!other.CompareTag(targetTag))
            {
                return;
            }
            ApplyDamage(other.gameObject);
            Despawn();
        }
    }
}