using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class Enemy : BaseEnemy
    {
        private EnemyAttack m_attack;
        private EnemyHealth m_health;
        private EnemyMovement m_movement;
        private UIGameplay m_uiGameplay;

        private void Awake()
        {
            GetComponentEnemy();
            m_uiGameplay = UIManager.Instance.GetView<UIGameplay>();
        }

        private void GetComponentEnemy()
        {
            m_attack = GetComponent<EnemyAttack>();
            m_health = GetComponent<EnemyHealth>();
            m_movement = GetComponent<EnemyMovement>();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            m_attack.Init(this, m_movement);
            m_health.Init(this);
            m_movement.Init(this);
        }

        public override void TakeDamage(float amount)
        {
            float prevHp = CurrentHp;
            if (IsInitialized && !IsDead && !IsInvincible && amount > 0f)
            {
                // Hiển thị trước base.TakeDamage vì enemy có thể bị release về pool ngay khi chết.
                m_uiGameplay.ShowDamageTxt(transform.position, Mathf.Min(amount, prevHp));
            }
            base.TakeDamage(amount);

            // Nếu đòn này giết enemy thì base.TakeDamage đã release về pool (OnDespawn reset dữ liệu),
            // lúc đó không được gọi NotifyDamaged nữa.
            if (IsInitialized && CurrentHp < prevHp)
            {
                m_health.NotifyDamaged(amount);
            }
        }

        protected override void OnDead()
        {
            base.OnDead();
            m_health.NotifyDied();
        }

        public override void OnDespawn()
        {
            m_attack.ResetAttack();
            m_health.ResetHealth();
            m_movement.ResetMovement();
            base.OnDespawn();
        }
    }
}