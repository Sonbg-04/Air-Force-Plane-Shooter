using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    /// <summary>
    /// Bay thẳng 1 Enemy từ vị trí hiện tại tới điểm đích rồi đứng yên (chế độ EntryAndHold).
    /// </summary>
    public class EnemyEntryMover : MonoBehaviour, IPoolable
    {
        private Vector3 m_target;
        private float m_speed;
        private bool m_isMoving;

        public bool HasArrived { get; private set; }

        public void MoveTo(Vector3 target, float speed)
        {
            m_target = target;
            m_speed = Mathf.Max(0.1f, speed);
            HasArrived = false;
            m_isMoving = true;
        }

        private void Update()
        {
            if (!m_isMoving)
            {
                return;
            }
            transform.position = Vector3.MoveTowards(transform.position, m_target, m_speed * Time.deltaTime);
            if ((transform.position - m_target).sqrMagnitude <= 0.0001f)
            {
                transform.position = m_target;
                m_isMoving = false;
                HasArrived = true;
                if (TryGetComponent<EnemyMovement>(out var movement))
                {
                    movement.StartHoldDodge(m_target);
                }
            }
        }

        public void OnSpawn() { }

        public void OnDespawn()
        {
            m_isMoving = false;
            HasArrived = false;
        }
    }
}
