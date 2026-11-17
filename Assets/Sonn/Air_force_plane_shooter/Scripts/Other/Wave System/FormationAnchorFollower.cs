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
        private bool m_applyDirectionRotation;

        public event Action<FormationAnchorFollower> OnAnchorFinished;

        public IReadOnlyList<BaseEnemy> Members => m_members;
        public int AliveMemberCount => m_members.Count;
        public bool IsFinished => m_isFinished;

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
            if (m_follower == null)
            {
                m_follower = GetComponent<SplineFollower>();
            }

            m_endAction = endAction;
            m_isFinished = false;
            m_applyDirectionRotation = applyDirectionRotation;

            m_follower.spline = spline;
            m_follower.followSpeed = speed;
            m_follower.wrapMode = wrapMode;
            m_follower.followMode = SplineFollower.FollowMode.Uniform;
            m_follower.applyDirectionRotation = applyDirectionRotation;
            m_follower.autoStartPosition = false;

            // QUAN TRỌNG: Dreamteck Splines mặc định bật motion.applyRotation = true.
            // Nếu applyDirectionRotation = false, ta phải tắt motion.applyRotation
            // để Dreamteck không tự ý xoay transform theo tiếp tuyến LookRotation (gây ra xoay Y = 180).
            m_follower.motion.applyRotation = applyDirectionRotation;
            m_follower.motion.applyRotationX = applyDirectionRotation;
            m_follower.motion.applyRotationY = applyDirectionRotation;
            m_follower.motion.applyRotationZ = applyDirectionRotation;
            m_follower.motion.applyRotation2D = applyDirectionRotation;

            if (!applyDirectionRotation)
            {
                transform.rotation = Quaternion.identity;
            }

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

        private void LateUpdate()
        {
            // Đảm bảo không bị xoay ngoài ý muốn khi không bật applyDirectionRotation
            if (!m_applyDirectionRotation)
            {
                transform.rotation = Quaternion.identity;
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
            if (killedEnemy == null) return;

            if (m_members.Remove(killedEnemy))
            {
                Debug.Log($"[FormationAnchorFollower] Máy bay địch '{killedEnemy.name}' bị tiêu diệt tại vị trí {killedEnemy.transform.position}. Số máy bay còn lại trong đội hình: {m_members.Count}");
                CheckIfAllDead();
            }
        }

        private void Update()
        {
            if (m_isFinished) return;

            // Dọn dẹp các member có thể đã bị vô hiệu hóa hoặc release bất thường
            for (int i = m_members.Count - 1; i >= 0; i--)
            {
                if (m_members[i] == null || !m_members[i].gameObject.activeSelf || m_members[i].IsDead)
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
                double percent = m_follower != null ? m_follower.result.percent : 0.0;
                Debug.Log($"[FormationAnchorFollower] Toàn bộ máy bay trong đội hình đã bị tiêu diệt tại tiến trình Spline: {percent:P1}! Đang hoàn thành và giải phóng đội hình.");
                FinishAndCleanup();
            }
        }

        private void HandleEndReached(double percent)
        {
            Debug.Log($"[FormationAnchorFollower] Đội hình đã hoàn thành 100% đường bay Spline. Hành vi: {m_endAction}");
            switch (m_endAction)
            {
                case WaveEndAction.Despawn:
                    DespawnAllMembers();
                    FinishAndCleanup();
                    break;

                case WaveEndAction.StayAtEnd:
                    if (m_follower != null)
                    {
                        m_follower.follow = false;
                    }
                    break;

                case WaveEndAction.Loop:
                case WaveEndAction.PingPong:
                    break;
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

            if (m_follower != null)
            {
                m_follower.follow = false;
                m_follower.onEndReached -= HandleEndReached;
            }

            if (SpawnController.Instance != null)
            {
                SpawnController.Instance.EnemyKilled -= OnEnemyKilled;
            }

            OnAnchorFinished?.Invoke(this);
            Destroy(gameObject);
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
