using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public abstract class BaseEnemy : MonoBehaviour, IDamageable, IPoolable
    {
        [Header("Visual")]
        [SerializeField] protected Transform visualRoot;

        protected EnemyDefinition enemyDefinition;

        private float m_currentHp;
        private bool m_isDead;
        private GameObject m_visualIns;

        public bool IsInvincible { get; set; }
        public bool IsInitialized { get; private set; }

        public EnemyDefinition Data => enemyDefinition;
        public EnemyType EnemyType => enemyDefinition.type;
        public float MaxHp => enemyDefinition.baseMaxHp;
        public float Atk => enemyDefinition.baseAtk;
        public bool IsShowUI => enemyDefinition.isShowUIStateBar;
        public float CurrentHp => m_currentHp;
        public bool IsDead => m_isDead;

        public virtual void Initialize(EnemyDefinition enemyDefinition)
        {
            if (enemyDefinition == null)
            {
                return;
            }
            this.enemyDefinition = enemyDefinition;
            m_currentHp = MaxHp;
            m_isDead = false;
            InitVisual();
            IsInitialized = true;
            OnInitialized();
        }

        protected virtual void InitVisual()
        {
            ReleaseVisual();
            m_visualIns = OBJ_Pool.Get(enemyDefinition.enemyVisualPrefab, visualRoot);
        }

        public virtual void Die()
        {
            if (m_isDead)
            {
                return;
            }
            m_isDead = true;
            OnDead();
            SpawnController.Instance.NotifyEnemyKilled(this);
            OBJ_Pool.Release(gameObject);
        }

        public virtual void TakeDamage(float amount)
        {
            if (!IsInitialized || IsDead || amount <= 0 || IsInvincible)
            {
                return;
            }
            m_currentHp = Mathf.Max(0, m_currentHp - amount);
            if (m_currentHp <= 0)
            {
                Die();
            }
        }

        public virtual void OnSpawn() { }

        public virtual void OnDespawn()
        {
            ReleaseVisual();
            enemyDefinition = null;
            m_currentHp = 0f;
            m_isDead = false;
            IsInitialized = false;
        }

        protected virtual void OnInitialized() { }

        protected virtual void OnDead() { }

        private void ReleaseVisual()
        {
            if (m_visualIns != null)
            {
                OBJ_Pool.Release(m_visualIns);
            }
            m_visualIns = null;
        }
    }
}