using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public static class MovementCameraBounds
    {
        // 4 góc của khung nhìn camera (viewport)
        private static readonly Vector2[] m_viewportCorners =
        {
            new(0f, 0f),
            new(1f, 0f),
            new(0f, 1f),
            new(1f, 1f),
        };

        /// <summary>
        /// Chiếu 4 góc khung camera xuống mặt phẳng ngang tại độ cao planeY
        /// để ra biên X/Z trong world space. Dùng được cho cả camera Orthographic lẫn Perspective.
        /// min = (minX, minZ), max = (maxX, maxZ). Có áp dụng padding.
        /// Là static và nhận tham số để Gizmo dùng chung được trong Edit mode.
        /// </summary>
        public static bool TryGetCameraBounds(Camera cam, float planeY, Vector2 padding, out Vector2 min, out Vector2 max)
        {
            min = default;
            max = default;
            if (cam == null)
            {
                return false;
            }
            Plane plane = new(Vector3.up, new Vector3(0f, planeY, 0f));
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < m_viewportCorners.Length; i++)
            {
                Ray ray = cam.ViewportPointToRay(m_viewportCorners[i]);
                if (!plane.Raycast(ray, out float distance))
                {
                    return false; // tia không chạm mặt phẳng (camera không nhìn xuống)
                }
                Vector3 p = ray.GetPoint(distance);
                min = Vector2.Min(min, new Vector2(p.x, p.z));
                max = Vector2.Max(max, new Vector2(p.x, p.z));
            }

            // Thu hẹp vào trong để cả thân máy bay nằm trọn trong màn hình
            min += padding;
            max -= padding;

            // Padding quá lớn làm biên đảo ngược -> thu về điểm giữa để máy bay không bị rung
            if (min.x > max.x)
            {
                min.x = max.x = (min.x + max.x) * 0.5f;
            }
            if (min.y > max.y)
            {
                min.y = max.y = (min.y + max.y) * 0.5f;
            }
            return true;
        }
    }

    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private float m_moveSpeed;
        [SerializeField] private Vector2 m_boundsPadding;

        [Header("Tilt")]
        [SerializeField] private float m_tiltAngle;
        [SerializeField] private float m_tiltSmooth;

        [Header("Gizmo")]
        [SerializeField] private bool m_showBoundsGizmo = true;

        private Rigidbody m_rb;
        private Camera m_cam;
        private Quaternion m_baseRotation;

        /// <summary>Tắt để khóa điều khiển (chết, cutscene...). Máy bay sẽ đứng yên.</summary>
        public bool CanMove { get; set; } = true;

        /// <summary>Vận tốc hiện tại của máy bay (world space), để các script khác đọc.</summary>
        public Vector3 CurrentVelocity => Velocity;

        private Vector3 Velocity
        {
            get
            {
#if UNITY_6000_0_OR_NEWER
                return m_rb.linearVelocity;
#else
                return m_rb.velocity;
#endif
            }
            set
            {
#if UNITY_6000_0_OR_NEWER
                m_rb.linearVelocity = value;
#else
                m_rb.velocity = value;
#endif
            }
        }

        public void Init()
        {
            m_rb = GetComponent<Rigidbody>();
            m_cam = Camera.main;
            m_baseRotation = transform.rotation;
        }

        /// <summary>Player gọi khi được spawn từ pool (sau khi đã đặt vị trí/rotation).</summary>
        public void ResetMovement()
        {
            m_baseRotation = transform.rotation;
            Velocity = Vector3.zero;
            m_rb.angularVelocity = Vector3.zero;
            CanMove = true;
        }

        /// <summary>Player gọi khi bị trả về pool.</summary>
        public void StopMovement()
        {
            if (m_rb == null)
            {
                return;
            }

            Velocity = Vector3.zero;
            m_rb.angularVelocity = Vector3.zero;
        }

        private void FixedUpdate()
        {
            Vector2 move = CanMove ? InputManager.Instance.Move : Vector2.zero;

            // input.x -> trục X, input.y -> trục Z
            Vector3 dir = new(move.x, 0f, move.y);

            Velocity = dir * m_moveSpeed;
            ClampToBounds();
            UpdateTilt();
        }

        /// <summary>Giữ máy bay trong khung camera main (trừ padding).</summary>
        private void ClampToBounds()
        {
            if (!MovementCameraBounds.TryGetCameraBounds(m_cam, m_rb.position.y, m_boundsPadding, out Vector2 min, out Vector2 max))
            {
                return;
            }
            Vector3 pos = m_rb.position;
            Vector3 vel = Velocity;
            bool changed = false;
            changed |= ClampAxis(ref pos, ref vel, 0, min.x, max.x); // X
            changed |= ClampAxis(ref pos, ref vel, 2, min.y, max.y); // Z

            // Chỉ ghi lại khi thật sự chạm biên, để không phá nội suy (interpolation) của Rigidbody
            if (changed)
            {
                m_rb.position = pos;
                Velocity = vel;
            }
        }

        private static bool ClampAxis(ref Vector3 pos, ref Vector3 vel, int axis, float min, float max)
        {
            if (pos[axis] < min)
            {
                pos[axis] = min;
                if (vel[axis] < 0f) vel[axis] = 0f;
                return true;
            }
            if (pos[axis] > max)
            {
                pos[axis] = max;
                if (vel[axis] > 0f) vel[axis] = 0f;
                return true;
            }
            return false;
        }

        /// <summary>Nghiêng cánh theo hướng lướt ngang. Đặt tiltAngle = 0 để tắt.</summary>
        private void UpdateTilt()
        {
            if (m_tiltAngle <= 0f)
            {
                return;
            }

            float normalizedX = m_moveSpeed > 0f ? Mathf.Clamp(Velocity.x / m_moveSpeed, -1f, 1f) : 0f;
            Quaternion target = m_baseRotation * Quaternion.Euler(0f, 0f, -normalizedX * m_tiltAngle);
            m_rb.MoveRotation(Quaternion.Slerp(m_rb.rotation, target, m_tiltSmooth * Time.fixedDeltaTime));
        }

        // ---------------- Gizmo ----------------
        // Chạy cả trong Edit mode: sửa m_boundsPadding trong Inspector là thấy biên đổi ngay.
        private void OnDrawGizmos()
        {
            if (!m_showBoundsGizmo)
            {
                return;
            }
            Camera cam = m_cam != null ? m_cam : Camera.main;
            float y = transform.position.y;

            // Khung nhìn đầy đủ của camera (trắng, không padding)
            if (MovementCameraBounds.TryGetCameraBounds(cam, y, Vector2.zero, out Vector2 frameMin, out Vector2 frameMax))
            {
                Gizmos.color = new Color(1f, 1f, 1f, 0.6f);
                DrawRect(frameMin, frameMax, y);
            }

            // Vùng máy bay thật sự di chuyển được (xanh lá, đã trừ padding)
            if (MovementCameraBounds.TryGetCameraBounds(cam, y, m_boundsPadding, out Vector2 min, out Vector2 max))
            {
                Gizmos.color = Color.green;
                DrawRect(min, max, y);
                Gizmos.color = new Color(0f, 1f, 0f, 0.12f);
                Vector3 center = new((min.x + max.x) * 0.5f, y, (min.y + max.y) * 0.5f);
                Vector3 size = new(max.x - min.x, 0.01f, max.y - min.y);
                Gizmos.DrawCube(center, size);
            }
        }

        private static void DrawRect(Vector2 min, Vector2 max, float y)
        {
            Vector3 a = new(min.x, y, min.y);
            Vector3 b = new(max.x, y, min.y);
            Vector3 c = new(max.x, y, max.y);
            Vector3 d = new(min.x, y, max.y);
            Gizmos.DrawLine(a, b);
            Gizmos.DrawLine(b, c);
            Gizmos.DrawLine(c, d);
            Gizmos.DrawLine(d, a);
        }
    }
}