using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public interface IDamageable
    {
        bool IsDead { get; }
        void TakeDamage(float amount);
    }

    public abstract class BaseProjectile : MonoBehaviour, IPoolable
    {
        protected GameObject owner;
        protected float damage;
        protected float attackPower;
        protected float speed;
        protected float lifeTime;
        protected bool isDespawned;

        private float m_aliveTime;

        public virtual void Initialize(ProjectileDefinition definition, GameObject owner, float attackPower)
        {
            damage = definition.damage;
            speed = definition.speed;
            lifeTime = definition.lifeTime;
            this.attackPower = attackPower;
            this.owner = owner;
            m_aliveTime = 0f;
            isDespawned = false;
        }

        public virtual void OnSpawn()
        {
            isDespawned = false;
            m_aliveTime = 0f;
        }

        public virtual void OnDespawn()
        {
            isDespawned = true;
            owner = null;
        }

        protected virtual void Update()
        {
            if (isDespawned)
            {
                return;
            }
            Move();
            m_aliveTime += Time.deltaTime;
            if (m_aliveTime >= lifeTime)
            {
                Despawn();
            }    
        }    

        protected virtual void ApplyDamage(GameObject target) { }   // Xử lý tính toán sát thương projectile gây ra
        
        protected virtual void Despawn()
        {
            if (isDespawned)
            {
                return;
            }
            isDespawned = true;
            OBJ_Pool.Release(gameObject);
        }    

        protected abstract void Move();     // Xử lý tốc độ di chuyển của projectile

        // Cộng thêm tốc độ sau Initialize (ví dụ bù vận tốc của người bắn)
        public void AddSpeed(float extra)
        {
            speed += extra;
        }
    } 
}