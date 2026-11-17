using Dreamteck.Splines;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    /// <summary>
    /// Điều khiển 1 Enemy bay dọc theo Spline với độ lệch ngang (motion.offset) và các quy tắc khi đi hết spline.
    /// Dùng cho chế độ SequentialTrail hoặc bay độc lập.
    /// </summary>
    [RequireComponent(typeof(SplineFollower))]
    public class EnemySplineFollower : MonoBehaviour, IPoolable
    {
        private SplineFollower m_follower;
        private BaseEnemy m_enemy;
        private WaveEndAction m_endAction = WaveEndAction.Despawn;

        private void Awake()
        {
            m_follower = GetComponent<SplineFollower>();
            m_enemy = GetComponent<BaseEnemy>();
        }

        /// <summary>
        /// Cấu hình và kích hoạt chuyển động dọc theo Spline.
        /// </summary>
        public void ConfigureAndStart(
            SplineComputer spline,
            float speed,
            float lateralOffset,
            double startPercent,
            SplineFollower.Wrap wrapMode,
            WaveEndAction endAction,
            bool applyDirectionRotation = false)
        {
            if (spline == null)
            {
                Debug.LogWarning("[EnemySplineFollower] SplineComputer bị null!", this);
                return;
            }

            if (m_follower == null) m_follower = GetComponent<SplineFollower>();
            if (m_enemy == null) m_enemy = GetComponent<BaseEnemy>();

            m_endAction = endAction;

            // Kinematic để di chuyển theo spline mượt, không bị vật lý xô lệch
            if (TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
            }

            SplineFollowerUtil.Configure(m_follower, spline, speed, wrapMode, applyDirectionRotation);

            // Dreamteck motion offset: X là lệch ngang vuông góc với tiếp tuyến spline
            m_follower.motion.offset = new Vector2(lateralOffset, 0f);

            m_follower.onEndReached -= HandleEndReached;
            m_follower.onEndReached += HandleEndReached;

            m_follower.SetPercent(Mathf.Clamp01((float)startPercent));
            m_follower.follow = true;
        }

        private void HandleEndReached(double percent)
        {
            switch (m_endAction)
            {
                case WaveEndAction.Despawn:
                    StopFollowing();
                    if (m_enemy != null && SpawnController.Instance != null)
                    {
                        SpawnController.Instance.ReleaseEnemy(m_enemy);
                    }
                    else
                    {
                        OBJ_Pool.Release(gameObject);
                    }
                    break;

                case WaveEndAction.StayAtEnd:
                    m_follower.follow = false;
                    break;

                // Loop / PingPong được xử lý tự động bởi wrapMode của SplineFollower
            }
        }

        private void StopFollowing()
        {
            if (m_follower != null)
            {
                m_follower.follow = false;
                m_follower.onEndReached -= HandleEndReached;
            }
        }

        public void OnSpawn() { }

        public void OnDespawn()
        {
            StopFollowing();
            if (m_follower != null)
            {
                m_follower.motion.offset = Vector2.zero;
                m_follower.spline = null;
            }
        }
    }
}
