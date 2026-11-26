using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [Header("Health Bar")]
        [SerializeField] private GameObject m_healthBarRoot;
        [SerializeField] private Image m_enemyFill;
        [SerializeField] private TextMeshProUGUI m_hpTxt;

        private BaseEnemy m_enemy;

        public float MaxHp => m_enemy.MaxHp;
        public float CurrentHp => m_enemy.CurrentHp;
        public bool IsDead => m_enemy.IsDead;
        public bool IsShowUI => m_enemy.IsShowUI;

        public event Action<float, float> OnHealthChanged;
        public event Action OnDied;

        public void Init(BaseEnemy enemy)
        {
            if (enemy == null)
            {
                return;
            }
            m_enemy = enemy;
            SetHealthBarActive(IsShowUI);
            UpdateUIHealthBar(CurrentHp, MaxHp);
            Debug.Log($"[EnemyHealth] Khởi tạo máu Enemy '{m_enemy.EnemyType}': {CurrentHp}/{MaxHp}", this);
            OnHealthChanged?.Invoke(CurrentHp, MaxHp);
        }

        public void ResetHealth()
        {
            m_enemy = null;
            OnHealthChanged = null;
            OnDied = null;
            SetHealthBarActive(false);
        }

        private void SetHealthBarActive(bool isActive)
        {
            m_healthBarRoot.SetActive(isActive);
        }

        public void TakeDamage(float amount)
        {
            if (m_enemy == null)
            {
                return;
            }
            m_enemy.TakeDamage(amount);
        }

        public void NotifyDamaged(float amount)
        {
            UpdateUIHealthBar(CurrentHp, MaxHp);
            Debug.Log($"[EnemyHealth] Enemy '{m_enemy.EnemyType}' nhận {amount} sát thương | Máu còn lại: {CurrentHp}/{MaxHp}", this);
            OnHealthChanged?.Invoke(CurrentHp, MaxHp);
        }

        public void NotifyDied()
        {
            Debug.Log($"[EnemyHealth] Enemy '{m_enemy.EnemyType}' đã bị tiêu diệt!", this);
            OnDied?.Invoke();
        }

        private void UpdateUIHealthBar(float currentHp, float maxHp)
        {
            if (!IsShowUI)
            {
                return;
            }
            m_enemyFill.fillAmount = maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
            m_hpTxt.text = $"{Mathf.CeilToInt(currentHp)}/{Mathf.CeilToInt(maxHp)}";
        }
    }
}
