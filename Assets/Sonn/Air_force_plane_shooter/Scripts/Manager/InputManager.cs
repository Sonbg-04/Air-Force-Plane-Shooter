using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class InputManager : SingletonMonoBehaviour<InputManager>
    {
        [SerializeField] private DynamicJoystick m_dynamicJoystickPrefab;
        [SerializeField] private RectTransform m_joystickParent;
        [SerializeField] private bool m_autoShowOnStart = true;
        [SerializeField] private bool m_useKeyboardInEditor = true;

        private DynamicJoystick m_dynamic;

        public Vector2 Move { get; private set; }

        public bool IsHolding => Move.sqrMagnitude > 0.0001f;
        public bool IsJoystickVisible => m_dynamic != null && m_dynamic.gameObject.activeSelf;

        private void Start()
        {
            if (m_autoShowOnStart)
            {
                ShowJoystick();
            }    
        }

        private void Update()
        {
            if (!IsJoystickVisible)
            {
                Move = Vector2.zero;
                return;
            }
            Vector2 value = m_dynamic.Direction;
#if UNITY_EDITOR
            if (m_useKeyboardInEditor && value == Vector2.zero)
            {
                value = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            }
#endif
            Move = Vector2.ClampMagnitude(value, 1f);
        }

        public void ShowJoystick()
        {
            if (IsJoystickVisible)
            {
                return;
            }
            m_dynamic = OBJ_Pool.Get(m_dynamicJoystickPrefab, m_joystickParent);
        }    

        public void HideJoystick()
        {
            if (m_dynamic != null)
            {
                m_dynamic.OnPointerUp(null);
                OBJ_Pool.Release(m_dynamic);
            }
            m_dynamic = null;
            Move = Vector2.zero;
        }    
    }
}