using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class EnemyAttack : MonoBehaviour
    {
        [Header("Plane Attack")]
        [SerializeField] private Transform m_firePoint;     // Đối với quái plane thì cần cái này

        private BaseEnemy m_enemy;
        private EnemyDefinition m_data;
        private EnemyMovement m_movement;
        private ProjectileDefinition m_bulletDefinition;
        private float m_fireTimer;

        public bool CanAttack { get; set; } = true;

        public void Init(BaseEnemy enemy, EnemyMovement movement)
        {
            m_enemy = enemy;
            m_data = enemy != null ? enemy.Data : null;
            m_movement = movement;
            m_bulletDefinition = null;
            CanAttack = true;
            if (m_data == null || !m_data.isEnemyPlane)
            {
                return;
            }
            if (m_data.enemyBullet == null)
            {
                Debug.LogError($"[EnemyAttack] Enemy '{m_data.type}' có isEnemyPlane = true nhưng chưa gán enemyBullet.", this);
                return;
            }
            m_bulletDefinition = new ProjectileDefinition
            {
                projectilePrefab = m_data.enemyBullet,
                damage = m_data.damage,
                speed = m_data.speed,
                lifeTime = m_data.lifeTime,
                fireInterval = m_data.timeInterval,
                bulletCount = 1,
                spreadAngle = 0f
            };
            m_fireTimer = Mathf.Max(0f, m_data.timeInterval);
        }

        public void ResetAttack()
        {
            m_enemy = null;
            m_data = null;
            m_movement = null;
            m_bulletDefinition = null;
            m_fireTimer = 0f;
            CanAttack = true;
        }

        private void Update()
        {
            if (!CanAttack || m_enemy == null || !m_enemy.IsInitialized || m_enemy.IsDead)
            {
                return;
            }
            if (m_data == null || !m_data.isEnemyPlane || m_bulletDefinition == null)
            {
                return;
            }
            m_fireTimer -= Time.deltaTime;
            if (m_fireTimer <= 0f && (m_movement == null || !m_movement.IsMoving))
            {
                m_fireTimer = Mathf.Max(0.01f, m_data.timeInterval);
                Fire();
            }
        }

        private void Fire()
        {
            SpawnController.Instance.SpawnProjectile(m_bulletDefinition, m_firePoint.position, m_firePoint.rotation, gameObject, m_enemy.Atk);
            m_movement.NotifyAttackFired();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!CanAttack || m_enemy == null || !m_enemy.IsInitialized || m_enemy.IsDead)
            {
                return;
            }
            if (m_data == null)
            {
                return;
            }
            if (!other.CompareTag(Const.PLAYER_TAG))
            {
                return;
            }
            var damageable = other.GetComponentInParent<IDamageable>();
            if (damageable == null || damageable.IsDead)
            {
                return;
            }
            damageable.TakeDamage(m_enemy.Atk);
            if (IsNormalEnemy())
            {
                m_enemy.Die();
            }
        }

        private bool IsNormalEnemy()
        {
            return m_enemy.EnemyType == EnemyType.Normal;
        }
    }
}