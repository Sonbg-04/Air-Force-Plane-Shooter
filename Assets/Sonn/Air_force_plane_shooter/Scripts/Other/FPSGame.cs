using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    public class FPSGame : MonoBehaviour
    {
        [SerializeField] private float m_updateInterval = 0.5f;
        [SerializeField] private int m_fontSize = 36;
        [SerializeField] private Vector2 m_padding = new(10f, 10f);   // padding thêm, tính từ mép safe area

        private float m_accumTime;
        private float m_fps;
        private int m_frameCount;
        private string m_fpsText = "FPS: --";

        private GUIStyle m_style;
        private Rect m_rect;

        private Vector2Int m_lastScreenSize;
        private Rect m_lastSafeArea;

        private void Update()
        {
            m_accumTime += Time.unscaledDeltaTime;
            m_frameCount++;

            if (m_accumTime < m_updateInterval)
            {
                return;
            }

            m_fps = m_frameCount / m_accumTime;
            m_fpsText = $"FPS: {Mathf.RoundToInt(m_fps)}";

            m_accumTime = 0f;
            m_frameCount = 0;
        }

        private void OnGUI()
        {
            if (m_style == null)
            {
                m_style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = m_fontSize,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperLeft
                };
                m_lastScreenSize = Vector2Int.zero; // ép tính lại rect lần đầu
            }

            // chỉ tính lại vị trí khi đổi độ phân giải hoặc safe area (xoay, gập máy, Device Simulator...)
            if (m_lastScreenSize.x != Screen.width ||
                m_lastScreenSize.y != Screen.height ||
                m_lastSafeArea != Screen.safeArea)
            {
                RefreshRect();
            }

            m_style.normal.textColor = m_fps >= 50f ? Color.green
                                     : m_fps >= 30f ? Color.yellow
                                     : Color.red;

            GUI.Label(m_rect, m_fpsText, m_style);
        }

        private void RefreshRect()
        {
            m_lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            m_lastSafeArea = Screen.safeArea;

            Rect safe = Screen.safeArea;

            // safeArea có gốc ở góc dưới trái, còn OnGUI có gốc ở góc trên trái -> đổi trục Y
            float x = safe.xMin + m_padding.x;
            float y = (Screen.height - safe.yMax) + m_padding.y;

            m_rect = new Rect(x, y, 300f, m_fontSize + 10f);
        }
    }
}