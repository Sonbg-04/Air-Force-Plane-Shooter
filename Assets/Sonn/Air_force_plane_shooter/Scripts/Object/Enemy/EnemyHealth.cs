using System;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        private BaseEnemy m_enemy;

        public float MaxHp => m_enemy.MaxHp;
        public float CurrentHp => m_enemy.CurrentHp;
        public bool IsDead => m_enemy.IsDead;

        public event Action<float, float> OnHealthChanged;
        public event Action OnDied;

        public void Init(BaseEnemy enemy)
        {
            if (enemy == null)
            {
                return;
            }
            m_enemy = enemy;
            Debug.Log($"[EnemyHealth] Khởi tạo máu Enemy '{m_enemy.EnemyType}': {CurrentHp}/{MaxHp}", this);
            OnHealthChanged?.Invoke(CurrentHp, MaxHp);
        }

        public void ResetHealth()
        {
            m_enemy = null;
        }

        public void TakeDamage(float amount)
        {
            m_enemy.TakeDamage(amount);
        }

        public void NotifyDamaged(float amount)
        {
            Debug.Log($"[EnemyHealth] Enemy '{m_enemy.EnemyType}' nhận {amount} sát thương | Máu còn lại: {CurrentHp}/{MaxHp}", this);
            OnHealthChanged?.Invoke(CurrentHp, MaxHp);
        }

        public void NotifyDied()
        {
            Debug.Log($"[EnemyHealth] Enemy '{m_enemy.EnemyType}' đã bị tiêu diệt!", this);
            OnDied?.Invoke();
        }
    }
}
