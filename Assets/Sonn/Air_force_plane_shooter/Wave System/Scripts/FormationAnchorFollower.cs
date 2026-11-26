using System;
using System.Collections.Generic;
using Dreamteck.Splines;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    /// <summary>
    /// Cấu hình SplineFollower dùng cho FormationAnchorFollower.
    /// </summary>
    public static class SplineFollowerUtil
    {
        public static void Configure(SplineFollower follower, SplineComputer spline, float speed, SplineFollower.Wrap wrapMode)
        {
            follower.spline = spline;
            follower.followSpeed = speed;
            follower.wrapMode = wrapMode;
            follower.followMode = SplineFollower.FollowMode.Uniform;
            follower.applyDirectionRotation = false;
            follower.autoStartPosition = false;

            // Dreamteck mặc định bật motion.applyRotation = true; phải tắt để không tự xoay theo tiếp tuyến (gây xoay Y = 180).
            var motion = follower.motion;
            motion.applyRotation = false;
            motion.applyRotationX = false;
            motion.applyRotationY = false;
            motion.applyRotationZ = false;
            motion.applyRotation2D = false;
        }
    }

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
        private double m_startPercent;
        private float m_yOffset;
        private bool m_isFinished;

        public event Action<FormationAnchorFollower> OnAnchorFinished;

        private void Awake()
        {
            m_follower = GetComponent<SplineFollower>();
        }

        public void Initialize(SplineComputer spline, float speed, double startPercent, SplineFollower.Wrap wrapMode, WaveEndAction endAction, float yOffset = 0f)
        {
            m_endAction = endAction;
            m_startPercent = Mathf.Clamp01((float)startPercent);
            m_yOffset = yOffset;
            m_isFinished = false;
            SplineFollowerUtil.Configure(m_follower, spline, speed, wrapMode);
            m_follower.onEndReached -= HandleEndReached;
            m_follower.onEndReached += HandleEndReached;
            m_follower.onMotionApplied -= HandleMotionApplied;
            m_follower.onMotionApplied += HandleMotionApplied;
            m_follower.SetPercent(m_startPercent);
            m_follower.follow = true;
            SpawnController.Instance.OnEnemyKilled -= OnEnemyKilled;
            SpawnController.Instance.OnEnemyKilled += OnEnemyKilled;
        }

        private void HandleMotionApplied()
        {
            if (!Mathf.Approximately(m_yOffset, 0f))
            {
                transform.position += Vector3.up * m_yOffset;
            }
        }

        /// <summary>
        /// Gắn một enemy vào đội hình anchor tại vị trí offset ma trận.
        /// </summary>
        public void AttachEnemy(BaseEnemy enemy, Vector3 localOffset)
        {
            if (enemy == null)
            {
                return;
            }
            m_members.Add(enemy);
            Quaternion spawnRotation = Quaternion.Euler(0f, 180f, 0f);
            enemy.transform.SetParent(transform, false);
            enemy.transform.SetLocalPositionAndRotation(localOffset, spawnRotation);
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
            if (m_isFinished)
            {
                return;
            }
            PruneDeadMembers();
            CheckIfAllDead();
        }

        private void PruneDeadMembers()
        {
            // Dọn các member bị vô hiệu hóa / release bất thường (không qua EnemyKilled)
            for (int i = m_members.Count - 1; i >= 0; i--)
            {
                var m = m_members[i];
                if (m == null || !m.gameObject.activeSelf || m.IsDead)
                {
                    m_members.RemoveAt(i);
                }
            }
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
                    PruneDeadMembers();
                    if (m_members.Count > 0)
                    {
                        // Đội hình vẫn còn quái sống: đưa các con còn lại về điểm đầu bay tiếp đến khi chết hết
                        m_follower.SetPercent(m_startPercent);
                        m_follower.follow = true;
                    }
                    else
                    {
                        FinishAndCleanup();
                    }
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
            if (m_isFinished)
            {
                return;
            }
            m_isFinished = true;
            m_yOffset = 0f;
            m_follower.follow = false;
            m_follower.onEndReached -= HandleEndReached;
            m_follower.onMotionApplied -= HandleMotionApplied;
            if (SpawnController.Instance != null)
            {
                SpawnController.Instance.OnEnemyKilled -= OnEnemyKilled;
            }
            m_members.Clear();

            // Tránh trả anchor về pool làm ẩn luôn các enemy còn là con của anchor
            DetachChildren();

            OnAnchorFinished?.Invoke(this);
            OBJ_Pool.Release(gameObject);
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
                m_follower.onMotionApplied -= HandleMotionApplied;
            }
            if (SpawnController.Instance != null)
            {
                SpawnController.Instance.OnEnemyKilled -= OnEnemyKilled;
            }
        }
    }
}
