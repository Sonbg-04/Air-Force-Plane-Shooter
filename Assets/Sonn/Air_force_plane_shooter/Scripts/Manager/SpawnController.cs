using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    public class SpawnController : SingletonMonoBehaviour<SpawnController>
    {
        [Header("General")]
        [SerializeField] private bool m_autoSpawnOnStart = true;

        [Header("Spawn Player")]
        [SerializeField] private Player m_playerPrefab;

        [Header("Spawn Enemy")]
        [SerializeField] private Enemy m_enemyPrefab;
        [SerializeField] private EnemyData m_enemyData;

        private readonly List<BaseEnemy> m_aliveEnemies = new();

        public Player CurrentPlayer { get; private set; }

        public IReadOnlyList<BaseEnemy> AliveEnemies => m_aliveEnemies;
        public EnemyData EnemyData => m_enemyData;

        /// <summary>Enemy vừa được spawn và khởi tạo xong.</summary>
        public event Action<BaseEnemy> EnemySpawned;

        /// <summary>Enemy chết do hết máu (không bắn khi bị DespawnAllEnemies/ReleaseEnemy).</summary>
        public event Action<BaseEnemy> EnemyKilled;

        private void Start()
        {
            if (m_autoSpawnOnStart)
            {
                SpawnPlayer();
            }    
        }

        /// <summary>Spawn player từ pool. Nếu player đang sống thì trả về luôn player đó.</summary>
        public Player SpawnPlayer()
        {
            if (CurrentPlayer != null && CurrentPlayer.gameObject.activeSelf)
            {
                return CurrentPlayer;
            }
            var gameObj = OBJ_Pool.Get(m_playerPrefab.gameObject, Vector3.zero, Quaternion.identity);
            CurrentPlayer = gameObj != null ? gameObj.GetComponent<Player>() : null;
            return CurrentPlayer;
        }

        /// <summary>Trả player về pool (khi thua, về menu, ...).</summary>
        public void DespawnPlayer()
        {
            if (CurrentPlayer != null)
            {
                OBJ_Pool.Release(CurrentPlayer);
            }
            CurrentPlayer = null;
        }

        /// <summary>Tạo sẵn projectile trong pool để lần bắn đầu không bị giật.</summary>
        public void PrewarmProjectile(ProjectileDefinition definition, int count = 20)
        {
            if (definition == null || definition.projectilePrefab == null)
            {
                Debug.LogError("[SpawnController] Definition hoặc prefab projectile bị null.", this);
                return;
            }
            OBJ_Pool.Prewarm(definition.projectilePrefab, count);
        }

        /// <summary>Spawn 1 projectile từ pool và khởi tạo. Trả về null nếu thất bại.</summary>
        public BaseProjectile SpawnProjectile(ProjectileDefinition definition, Vector3 position, Quaternion rotation, GameObject owner, float attackPower, float extraSpeed = 0f)
        {
            if (definition == null || definition.projectilePrefab == null)
            {
                Debug.LogError("[SpawnController] Definition hoặc prefab projectile bị null.", this);
                return null;
            }
            GameObject go = OBJ_Pool.Get(definition.projectilePrefab, position, rotation, transform);
            if (go == null)
            {
                return null;
            }
            if (!go.TryGetComponent(out BaseProjectile projectile))
            {
                Debug.LogError($"[SpawnController] Prefab '{go.name}' thiếu BaseProjectile.", go);
                OBJ_Pool.Release(go);
                return null;
            }
            projectile.Initialize(definition, owner, attackPower);
            if (extraSpeed > 0f)
            {
                projectile.AddSpeed(extraSpeed);
            }
            return projectile;
        }

        /// <summary>Tạo sẵn vỏ enemy + visual của loại này trong pool để lần spawn đầu không bị giật.</summary>
        public void PrewarmEnemy(EnemyDefinition definition, int count = 10)
        {
            if (definition == null || definition.enemyVisualPrefab == null)
            {
                Debug.LogError("[SpawnController] Thiếu enemy prefab, definition hoặc enemyVisualPrefab.", this);
                return;
            }
            OBJ_Pool.Prewarm(m_enemyPrefab.gameObject, count);
            OBJ_Pool.Prewarm(definition.enemyVisualPrefab, count);
        }

        /// <summary>
        /// Spawn 1 enemy từ pool theo EnemyType, dùng EnemyData được gán trong SpawnController.
        /// </summary>
        public BaseEnemy SpawnEnemy(EnemyType type, Vector3 position, Quaternion rotation = default)
        {
            if (m_enemyData == null)
            {
                Debug.LogError("[SpawnController] EnemyData chưa được gán trên SpawnController.", this);
                return null;
            }
            if (!m_enemyData.TryGetEnemy(type, out EnemyDefinition definition))
            {
                Debug.LogError($"[SpawnController] Không tìm thấy EnemyDefinition cho loại {type}.", this);
                return null;
            }
            return SpawnEnemy(definition, position, rotation);
        }

        /// <summary>
        /// Spawn 1 enemy từ pool, gán definition (kéo theo visual). Trả về null nếu thất bại.
        /// </summary>
        public BaseEnemy SpawnEnemy(EnemyDefinition definition, Vector3 position, Quaternion rotation = default)
        {
            if (definition == null)
            {
                Debug.LogError("[SpawnController] EnemyDefinition null.", this);
                return null;
            }
            if (rotation == default)
            {
                rotation = Quaternion.identity;
            }
            GameObject go = OBJ_Pool.Get(m_enemyPrefab.gameObject, position, rotation, transform);
            if (go == null)
            {
                return null;
            }
            if (!go.TryGetComponent(out BaseEnemy enemy))
            {
                Debug.LogError($"[SpawnController] Prefab '{go.name}' thiếu BaseEnemy.", go);
                OBJ_Pool.Release(go);
                return null;
            }
            enemy.Initialize(definition); // tạo visual ở đây
            if (!enemy.IsInitialized)
            {
                OBJ_Pool.Release(go);
                return null;
            }
            m_aliveEnemies.Add(enemy);
            EnemySpawned?.Invoke(enemy);
            return enemy;
        }

        /// <summary>
        /// Gọi khi enemy bị tiêu diệt do hết máu để cập nhật danh sách và bắn event.
        /// </summary>
        public void NotifyEnemyKilled(BaseEnemy enemy)
        {
            if (enemy == null)
            {
                return;
            }
            m_aliveEnemies.Remove(enemy);
            EnemyKilled?.Invoke(enemy);
        }

        /// <summary>Trả 1 enemy về pool chủ động (ra khỏi màn hình, hết wave, ...).</summary>
        public void ReleaseEnemy(BaseEnemy enemy)
        {
            if (enemy == null)
            {
                return;
            }
            m_aliveEnemies.Remove(enemy);
            OBJ_Pool.Release(enemy);
        }

        /// <summary>Trả toàn bộ enemy đang sống về pool (thua, qua màn, về menu).</summary>
        public void DespawnAllEnemies()
        {
            for (int i = m_aliveEnemies.Count - 1; i >= 0; i--)
            {
                if (m_aliveEnemies[i] != null)
                {
                    OBJ_Pool.Release(m_aliveEnemies[i]);
                }
            }
            m_aliveEnemies.Clear();
        }

    }
}