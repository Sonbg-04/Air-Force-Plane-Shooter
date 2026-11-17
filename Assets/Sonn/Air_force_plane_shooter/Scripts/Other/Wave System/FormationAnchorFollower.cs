using System;
using System.Collections.Generic;
using Dreamteck.Splines;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    /// <summary>
    /// Anchor bay theo Spline điều khiển toàn bộ phi đội giữ nguyên cấu trúc ma trận (RigidCluster).
    /// Các enemy trong phi đội được neo vào Anchor theo tọa độ offset cục bộ (X, Z).
    /// </summary>
    [RequireComponent(typeof(SplineFollower))]
    public class FormationAnchorFollower : MonoBehaviour
    {
        private SplineFollower m_follower;
        private readonly List<BaseEnemy> m_members = new();
        private WaveEndAction m_endAction = WaveEndAction.Despawn;
        private bool m_isFinished;

        public event Action<FormationAnchorFollower> OnAnchorFinished;

        private void Awake()
        {
            m_follower = GetComponent<SplineFollower>();
        }

        public void Initialize(
            SplineComputer spline,
            float speed,
            double startPercent,
            SplineFollower.Wrap wrapMode,
            WaveEndAction endAction,
            bool applyDirectionRotation = false)
        {
            if (m_follower == null) m_follower = GetComponent<SplineFollower>();

            m_endAction = endAction;
            m_isFinished = false;

            SplineFollowerUtil.Configure(m_follower, spline, speed, wrapMode, applyDirectionRotation);

            m_follower.onEndReached -= HandleEndReached;
            m_follower.onEndReached += HandleEndReached;

            m_follower.SetPercent(Mathf.Clamp01((float)startPercent));
            m_follower.follow = true;

            if (SpawnController.Instance != null)
            {
                SpawnController.Instance.EnemyKilled -= OnEnemyKilled;
                SpawnController.Instance.EnemyKilled += OnEnemyKilled;
            }
        }

        /// <summary>
        /// Gắn một enemy vào đội hình anchor tại vị trí offset ma trận.
        /// </summary>
        public void AttachEnemy(BaseEnemy enemy, Vector3 localOffset)
        {
            if (enemy == null) return;

            m_members.Add(enemy);
            enemy.transform.SetParent(transform, false);
            enemy.transform.SetLocalPositionAndRotation(localOffset, Quaternion.identity);
            if (enemy.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
            }
        }

        private void OnEnemyKilled(BaseEnemy killedEnemy)
        {
            if (killedEnemy != null && m_members.Remove(killedEnemy))
            {
                CheckIfAllDead();
            }
        }

        private void Update()
        {
            if (m_isFinished) return;

            // Dọn các member bị vô hiệu hóa / release bất thường (không qua EnemyKilled)
            for (int i = m_members.Count - 1; i >= 0; i--)
            {
                var m = m_members[i];
                if (m == null || !m.gameObject.activeSelf || m.IsDead)
                {
                    m_members.RemoveAt(i);
                }
            }

            CheckIfAllDead();
        }

        private void CheckIfAllDead()
        {
            if (m_members.Count == 0 && !m_isFinished)
            {
                FinishAndCleanup();
            }
        }

        private void HandleEndReached(double percent)
        {
            switch (m_endAction)
            {
                case WaveEndAction.Despawn:
                    DespawnAllMembers();
                    FinishAndCleanup();
                    break;

                case WaveEndAction.StayAtEnd:
                    m_follower.follow = false;
                    break;

                // Loop / PingPong được xử lý bởi wrapMode
            }
        }

        public void DespawnAllMembers()
        {
            for (int i = m_members.Count - 1; i >= 0; i--)
            {
                var enemy = m_members[i];
                if (enemy != null && enemy.gameObject.activeSelf)
                {
                    if (SpawnController.Instance != null)
                    {
                        SpawnController.Instance.ReleaseEnemy(enemy);
                    }
                    else
                    {
                        OBJ_Pool.Release(enemy);
                    }
                }
            }
            m_members.Clear();
        }

        public void FinishAndCleanup()
        {
            if (m_isFinished) return;
            m_isFinished = true;

            m_follower.follow = false;

            // Tránh Destroy(anchor) hủy luôn các enemy đã trả về pool nhưng vẫn là con của anchor
            DetachChildren();

            OnAnchorFinished?.Invoke(this);
            Destroy(gameObject);
        }

        private void DetachChildren()
        {
            Transform newParent = SpawnController.Instance != null ? SpawnController.Instance.transform : null;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                transform.GetChild(i).SetParent(newParent, false);
            }
        }

        private void OnDestroy()
        {
            if (m_follower != null)
            {
                m_follower.onEndReached -= HandleEndReached;
            }

            if (SpawnController.Instance != null)
            {
                SpawnController.Instance.EnemyKilled -= OnEnemyKilled;
            }
        }
    }
}
