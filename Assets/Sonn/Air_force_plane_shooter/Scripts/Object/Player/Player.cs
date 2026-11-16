using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class Player : MonoBehaviour
    {
        [SerializeField] private PlayerData m_data;

        private PlayerMovement m_movement;
        private PlayerAttack m_attack;

        private void Awake()
        {
            TryGetComponent();
            Init();
        }

        private void TryGetComponent()
        {
            m_movement = GetComponent<PlayerMovement>();
            m_attack = GetComponent<PlayerAttack>();
        }    

        private void Init()
        {
            m_movement.Init();
            m_attack.Init(m_data);
        }    

        public void SetControlEnabled(bool value)
        {
            m_movement.CanMove = value;
            m_attack.CanAttack = value;
        }    
    }
}