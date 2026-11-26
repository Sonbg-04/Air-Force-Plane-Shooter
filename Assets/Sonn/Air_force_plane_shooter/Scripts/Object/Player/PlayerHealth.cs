using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("UI Health Bar")]
        [SerializeField] private Image m_playerFill;
        [SerializeField] private TextMeshProUGUI m_hpTxt;

        private PlayerData m_data;
        private UIGameplay m_uiGameplay;
        private float m_currentHp;
        private bool m_isDead;

        public float MaxHp => m_data != null ? m_data.maxHp : 0f;
        public float CurrentHp => m_currentHp;
        public bool IsDead => m_isDead;
        public bool IsInvincible { get; set; }

        public event Action<float, float> OnHealthChanged;
        public event Action OnDied;

        public void Init(PlayerData playerData, UIGameplay uIGameplay)
        {
            m_data = playerData;
            m_uiGameplay = uIGameplay;
            m_currentHp = MaxHp;
            m_isDead = false;
            IsInvincible = false;
            Debug.Log($"[PlayerHealth] Khởi tạo máu Player: {m_currentHp}/{MaxHp}", this);
            UpdateUIHealthBar(m_currentHp, MaxHp);
            OnHealthChanged?.Invoke(m_currentHp, MaxHp);
        }

        public void TakeDamage(float amount)
        {
            if (m_isDead || IsInvincible || amount <= 0f)
            {
                return;
            }
            m_uiGameplay.ShowDamageTxt(transform.position, amount);
            m_currentHp = Mathf.Max(0f, m_currentHp - amount);
            Debug.Log($"[PlayerHealth] Player nhận {amount} sát thương | Máu còn lại: {m_currentHp}/{MaxHp}", this);
            UpdateUIHealthBar(m_currentHp, MaxHp);
            OnHealthChanged?.Invoke(m_currentHp, MaxHp);
            if (m_currentHp <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            if (m_isDead)
            {
                return;
            }
            m_isDead = true;
            Debug.Log("[PlayerHealth] Player đã hết máu (Die)!", this);
            OnDied?.Invoke();
        }

        private void UpdateUIHealthBar(float currentHp, float maxHp)
        {
            m_playerFill.fillAmount = maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
            m_hpTxt.text = $"{Mathf.CeilToInt(currentHp)}/{Mathf.CeilToInt(maxHp)}";
        }
    }
}