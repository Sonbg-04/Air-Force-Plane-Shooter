using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class EnemyMovement : MonoBehaviour
    {
        [Header("Entry & Hold Dodge")]
        [SerializeField] private bool m_enableHoldDodge = true;
        [SerializeField] private bool m_dodgeAfterAttack = true;
        [SerializeField, Min(0f)] private float m_dodgeRangeX = 3f;
        [SerializeField, Min(0f)] private float m_dodgeRangeZ = 1.2f;
        [SerializeField, Min(0.1f)] private float m_dodgeSpeed = 4.5f;
        [SerializeField, Min(0.05f)] private float m_smoothTime = 0.25f;
        [SerializeField, Min(0f)] private float m_startDelay = 0.5f;
        [SerializeField] private Vector2 m_pauseDurationRange = new(0.2f, 0.6f);

        [Header("Bounds")]
        [SerializeField] private bool m_clampToCameraBounds = true;
        [SerializeField] private Vector2 m_boundsPadding = new(1f, 1f);

        private BaseEnemy m_enemy;
        private Camera m_cam;
        private Vector3 m_anchorPosition;
        private Vector3 m_targetPosition;
        private Vector3 m_velocity;
        private float m_pauseTimer;
        private float m_currentSide = 1f;
        private bool m_isDodging;
        private bool m_isPaused;

        public bool IsMoving => m_isDodging && !m_isPaused;

        public void Init(BaseEnemy enemy)
        {
            m_enemy = enemy;
            m_cam = Camera.main;
            m_isDodging = false;
            m_isPaused = false;
            m_velocity = Vector3.zero;
            m_pauseTimer = 0f;
        }

        public void ResetMovement()
        {
            m_enemy = null;
            m_isDodging = false;
            m_isPaused = false;
            m_velocity = Vector3.zero;
            m_pauseTimer = 0f;
        }

        /// <summary>
        /// Bắt đầu di chuyển né đạn quanh điểm neo sau khi enemy đã bay vào vị trí (EntryAndHold).
        /// </summary>
        public void StartHoldDodge(Vector3 anchorPosition)
        {
            if (!m_enableHoldDodge)
            {
                return;
            }
            m_anchorPosition = anchorPosition;
            m_velocity = Vector3.zero;
            m_currentSide = Random.value < 0.5f ? -1f : 1f;
            m_isDodging = true;
            if (ShouldWaitForAttack())
            {
                // Đứng yên chờ bắn xong viên đầu tiên rồi mới di chuyển né đạn
                m_isPaused = true;
                m_pauseTimer = 0f;
            }
            else if (m_startDelay > 0f)
            {
                m_isPaused = true;
                m_pauseTimer = m_startDelay;
            }
            else
            {
                PickNextDodgeTarget();
            }
        }

        /// <summary>
        /// Được gọi ngay sau khi enemy vừa bắn xong để bắt đầu di chuyển sang vị trí mới trong lúc chờ bắn viên tiếp theo.
        /// </summary>
        public void NotifyAttackFired()
        {
            if (!m_enableHoldDodge || !m_dodgeAfterAttack || !m_isDodging)
            {
                return;
            }
            if (m_enemy != null && (!m_enemy.IsInitialized || m_enemy.IsDead))
            {
                return;
            }
            PickNextDodgeTarget();
        }

        private bool ShouldWaitForAttack()
        {
            return m_dodgeAfterAttack && m_enemy != null && m_enemy.Data != null && m_enemy.Data.isEnemyPlane;
        }

        private void PickNextDodgeTarget()
        {
            m_isPaused = false;

            // Đảo bên trái/phải mỗi lần di chuyển để quãng đường rõ ràng, tránh nhích tại chỗ
            m_currentSide = -m_currentSide;
            m_targetPosition = ComputeTargetForSide(m_currentSide);

            if (m_clampToCameraBounds && MovementCameraBounds.TryGetCameraBounds(m_cam, m_anchorPosition.y, m_boundsPadding, out Vector2 min, out Vector2 max))
            {
                m_targetPosition = ClampPosition(m_targetPosition, min, max);

                // Nếu điểm neo sát mép màn hình làm mục tiêu bị kẹp gần vị trí hiện tại, đảo sang phía còn lại
                if ((m_targetPosition - transform.position).sqrMagnitude < 0.04f)
                {
                    m_currentSide = -m_currentSide;
                    m_targetPosition = ClampPosition(ComputeTargetForSide(m_currentSide), min, max);
                }
            }
        }

        private Vector3 ComputeTargetForSide(float side)
        {
            float minX = m_dodgeRangeX * 0.45f;
            float offsetX = Random.Range(minX, m_dodgeRangeX) * side;

            // Chỉ lùi về phía sau (+Z, xa player), không tiến xuống gần player (-Z)
            float offsetZ = m_dodgeRangeZ > 0f ? Random.Range(0f, m_dodgeRangeZ) : 0f;
            return m_anchorPosition + new Vector3(offsetX, 0f, offsetZ);
        }

        private static Vector3 ClampPosition(Vector3 pos, Vector2 min, Vector2 max)
        {
            pos.x = Mathf.Clamp(pos.x, min.x, max.x);
            pos.z = Mathf.Clamp(pos.z, min.y, max.y);
            return pos;
        }

        private void Update()
        {
            if (!m_isDodging)
            {
                return;
            }
            if (m_enemy != null && (!m_enemy.IsInitialized || m_enemy.IsDead))
            {
                return;
            }
            if (m_isPaused)
            {
                if (ShouldWaitForAttack())
                {
                    return;
                }
                m_pauseTimer -= Time.deltaTime;
                if (m_pauseTimer <= 0f)
                {
                    PickNextDodgeTarget();
                }
                return;
            }
            Vector3 nextPos = Vector3.SmoothDamp(
                transform.position,
                m_targetPosition,
                ref m_velocity,
                m_smoothTime,
                m_dodgeSpeed,
                Time.deltaTime);
            if (m_clampToCameraBounds && MovementCameraBounds.TryGetCameraBounds(m_cam, m_anchorPosition.y, m_boundsPadding, out Vector2 min, out Vector2 max))
            {
                nextPos = ClampPosition(nextPos, min, max);
            }
            transform.position = nextPos;
            if ((transform.position - m_targetPosition).sqrMagnitude <= 0.02f)
            {
                m_velocity = Vector3.zero;
                m_isPaused = true;
                m_pauseTimer = ShouldWaitForAttack() ? 0f : Random.Range(m_pauseDurationRange.x, m_pauseDurationRange.y);
            }
        }
    }
}
