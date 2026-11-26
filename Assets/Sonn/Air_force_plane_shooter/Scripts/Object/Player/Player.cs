using System;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class Player : MonoBehaviour
    {
        /// <summary>Bắn sau khi player hết máu và đã tắt điều khiển.</summary>
        public event Action OnDied;

        [SerializeField] private PlayerData m_data;

        private PlayerMovement m_movement;
        private PlayerAttack m_attack;
        private PlayerHealth m_health;
        private UIGameplay m_uiGameplay;

        private void Awake()
        {
            TryGetComponent();
            m_uiGameplay = UIManager.Instance.GetView<UIGameplay>();
        }

        private void OnEnable()
        {
            Init();
        }

        private void OnDisable()
        {
            m_health.OnDied -= HandlePlayerDied;
        }

        private void TryGetComponent()
        {
            m_movement = GetComponent<PlayerMovement>();
            m_attack = GetComponent<PlayerAttack>();
            m_health = GetComponent<PlayerHealth>();
        }    

        private void Init()
        {
            m_movement.Init();
            m_attack.Init(m_data);
            m_health.Init(m_data, m_uiGameplay);
            m_health.OnDied -= HandlePlayerDied;
            m_health.OnDied += HandlePlayerDied;
        }    

        private void HandlePlayerDied()
        {
            SetControlEnabled(false);
            OnDied?.Invoke();
        }

        public void SetControlEnabled(bool value)
        {
            m_movement.CanMove = value;
            m_attack.CanAttack = value;
        }    
    }
}