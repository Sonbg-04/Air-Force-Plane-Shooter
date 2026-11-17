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
        private bool m_isConfigured;
        private bool m_applyDirectionRotation;

        public bool IsConfigured => m_isConfigured;

        public SplineFollower Follower
        {
            get
            {
                if (m_follower == null)
                {
                    m_follower = GetComponent<SplineFollower>();
                }
                return m_follower;
            }
        }

        private void Awake()
        {
            m_follower = GetComponent<SplineFollower>();
            m_enemy = GetComponent<BaseEnemy>();
        }

        /// <summary>
        /// Cấu hình và kích hoạt chuyển động dọc theo Spline.
        /// </summary>
        /// <param name="spline">SplineComputer đường bay</param>
        /// <param name="speed">Tốc độ bay</param>
        /// <param name="lateralOffset">Độ lệch ngang theo trục X của formation</param>
        /// <param name="startPercent">Vị trí bắt đầu trên spline (0 - 1)</param>
        /// <param name="wrapMode">Chế độ cuộn của Dreamteck</param>
        /// <param name="endAction">Hành vi khi chạm điểm cuối spline</param>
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

            if (m_follower == null)
            {
                m_follower = GetComponent<SplineFollower>();
            }

            if (m_enemy == null)
            {
                m_enemy = GetComponent<BaseEnemy>();
            }

            m_endAction = endAction;
            m_applyDirectionRotation = applyDirectionRotation;

            // Đảm bảo kinematic để di chuyển theo spline mượt mà không bị vật lý xô lệch
            if (TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
            }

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

            // Dreamteck motion offset: X là lệch ngang vuông góc với tiếp tuyến spline
            m_follower.motion.offset = new Vector2(lateralOffset, 0f);

            // Đăng ký sự kiện chạm điểm cuối
            m_follower.onEndReached -= HandleEndReached;
            m_follower.onEndReached += HandleEndReached;

            m_follower.SetPercent(Mathf.Clamp01((float)startPercent));
            m_follower.follow = true;
            m_isConfigured = true;
        }

        private void LateUpdate()
        {
            if (!m_applyDirectionRotation)
            {
                transform.rotation = Quaternion.identity;
            }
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
                    if (m_follower != null)
                    {
                        m_follower.follow = false;
                    }
                    break;

                case WaveEndAction.Loop:
                case WaveEndAction.PingPong:
                    // Được xử lý tự động bởi wrapMode của SplineFollower
                    break;
            }
        }

        public void StopFollowing()
        {
            if (m_follower != null)
            {
                m_follower.follow = false;
                m_follower.onEndReached -= HandleEndReached;
            }
            m_isConfigured = false;
        }

        public void OnSpawn()
        {
            // Reset khi lấy từ pool ra
        }

        public void OnDespawn()
        {
            StopFollowing();
            if (m_follower != null)
            {
                m_follower.motion.offset = Vector2.zero;
                m_follower.spline = null;
            }
        }

        private void OnDestroy()
        {
            if (m_follower != null)
            {
                m_follower.onEndReached -= HandleEndReached;
            }
        }
    }
}
