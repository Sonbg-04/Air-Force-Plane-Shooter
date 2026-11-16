using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    public class PlayerAttack : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private ProjectileData m_projectileData;
        [SerializeField] private ProjectileType m_projectileType;

        [Header("Spawn")]
        [SerializeField] private Transform m_firePoint;
        [SerializeField] private bool m_inheritPlayerSpeed = true;   // Bù vận tốc máy bay để đạn không bị dồn khi đi lên

        private PlayerData m_data;
        private PlayerMovement m_movement;
        private ProjectileDefinition m_definition;
        private float m_fireTimer;

        public bool CanAttack { get; set; } = true;

        public void Init(PlayerData playerData)
        {
            m_data = playerData;
            m_movement = GetComponent<PlayerMovement>();
            if (!m_projectileData.TryGetDefinition(m_projectileType, out m_definition))
            {
                Debug.LogError($"[PlayerAttack] Không tìm thấy definition '{m_projectileType}'.", this);
                return;
            }
            SpawnController.Instance.PrewarmProjectile(m_definition);
            m_fireTimer = 0f; // bắn lượt đầu ngay khi vào game
        }

        private void Update()
        {
            if (!CanAttack || m_definition == null)
            {
                return;
            }
            m_fireTimer -= Time.deltaTime;
            while (m_fireTimer <= 0f)
            {
                m_fireTimer += m_definition.fireInterval;
                Fire();
            }
        }

        // Bắn 1 lượt: bulletCount viên xòe đều trong góc spreadAngle quanh hướng mũi máy bay
        private void Fire()
        {
            int count = Mathf.Max(1, m_definition.bulletCount);
            float step = count > 1 ? m_definition.spreadAngle / (count - 1) : 0f;
            float startAngle = count > 1 ? -m_definition.spreadAngle * 0.5f : 0f;
            Vector3 playerVelocity = m_inheritPlayerSpeed && m_movement != null ? m_movement.CurrentVelocity : Vector3.zero;

            for (int i = 0; i < count; i++)
            {
                // Máy bay top-down: xoay quanh trục Y
                Quaternion rot = m_firePoint.rotation * Quaternion.Euler(0f, startAngle + step * i, 0f);

                // Chỉ bù phần vận tốc máy bay cùng chiều với hướng bắn của viên này
                float extraSpeed = Mathf.Max(0f, Vector3.Dot(playerVelocity, rot * Vector3.forward));

                SpawnController.Instance.SpawnProjectile(m_definition, m_firePoint.position, rot, gameObject, m_data.atk, extraSpeed);
            }
        }
    }
}