using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class AnimButtonClick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Button m_button;
        private Tween m_clickTween;
        private Vector3 m_originalScale;
        private bool m_isPressed;

        private void Awake()
        {
            m_button = GetComponent<Button>();
            m_originalScale = transform.localScale;
        }

        private void OnEnable()
        {
            m_isPressed = false;
            transform.localScale = m_originalScale;
        }

        private void OnDisable()
        {
            m_clickTween?.Kill();
            transform.localScale = m_originalScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (m_button != null && !m_button.IsInteractable())
            {
                return;
            }
            m_isPressed = true;
            PlayScale(m_originalScale * Const.PRESSED_SCALE, Const.PRESS_DURATION, Ease.OutQuad);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!m_isPressed)
            {
                return;
            }
            m_isPressed = false;
            PlayScale(m_originalScale, Const.RELEASE_DURATION, Ease.OutBack);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!m_isPressed)
            {
                return;
            }
            m_isPressed = false;
            PlayScale(m_originalScale, Const.RELEASE_DURATION, Ease.OutQuad);
        }

        private void PlayScale(Vector3 to, float duration, Ease ease)
        {
            m_clickTween?.Kill();
            m_clickTween = transform.DOScale(to, duration).SetEase(ease).SetUpdate(true);
        }
    }
}
