using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    public abstract class SingletonMonoBehaviour<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T m_ins;
        private static bool m_isQuitting;

        public static T Instance
        {
            get
            {
                // Tránh tìm/tạo lại object khi game đang thoát (gây lỗi "object leak")
                if (m_isQuitting)
                {
                    return null;
                }
                if (m_ins == null)
                {
                    m_ins = FindObjectOfType<T>();
                    if (m_ins == null)
                    {
                        Debug.LogWarning($"[Singleton] Không tìm thấy instance của {typeof(T).Name} trong scene.");
                    }
                }
                return m_ins;
            }
        }

        protected virtual void Awake()
        {
            m_isQuitting = false;
            if (m_ins == null)
            {
                m_ins = this as T;
            }
            else if (m_ins != this)
            {
                Destroy(gameObject);
            }
        }

        protected virtual void OnDestroy()
        {
            if (m_ins == this)
            {
                m_ins = null;
            }
        }

        protected virtual void OnApplicationQuit()
        {
            m_isQuitting = true;
        }
    }
}