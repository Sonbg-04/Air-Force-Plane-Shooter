using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class UIShowDamageTxt : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI m_damageTxtPrefab;
        [SerializeField] private RectTransform m_parent;

        [Header("Animation")]
        [SerializeField] private float m_duration = 0.7f;
        [SerializeField] private float m_riseDistance = 80f;
        [SerializeField] private Vector2 m_randomOffset = new(20f, 20f);
        [SerializeField] private float m_popScale = 1.3f;

        private Camera m_worldCamera;

        /// <summary>Hiển thị text sát thương tại vị trí world (Canvas Screen Space - Overlay).</summary>
        public void Show(Vector3 worldPos, float damage)
        {
            if (m_damageTxtPrefab == null || m_parent == null)
            {
                return;
            }
            if (m_worldCamera == null)
            {
                m_worldCamera = Camera.main;
                if (m_worldCamera == null)
                {
                    return;
                }
            }
            Vector3 screen = m_worldCamera.WorldToScreenPoint(worldPos);
            if (screen.z < 0f)
            {
                return;
            }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(m_parent, screen, null, out Vector2 local))
            {
                return;
            }
            local += new Vector2(Random.Range(-m_randomOffset.x, m_randomOffset.x), Random.Range(0f, m_randomOffset.y));
            TextMeshProUGUI txt = OBJ_Pool.Get(m_damageTxtPrefab, m_parent);
            if (txt == null)
            {
                return;
            }
            txt.raycastTarget = false;
            int value = Mathf.CeilToInt(damage);
            txt.text = $"-{value}";
            txt.alpha = 1f;
            RectTransform rect = txt.rectTransform;
            rect.anchoredPosition = local;
            rect.localScale = Vector3.one * m_popScale;
            Sequence seq = DOTween.Sequence();
            seq.Append(rect.DOScale(1f, m_duration * 0.25f).SetEase(Ease.OutBack));
            seq.Join(rect.DOAnchorPosY(local.y + m_riseDistance, m_duration).SetEase(Ease.OutCubic));
            seq.Insert(m_duration * 0.4f, txt.DOFade(0f, m_duration * 0.6f));
            seq.OnComplete(() => OBJ_Pool.Release(txt.gameObject));
        }
    }
}
