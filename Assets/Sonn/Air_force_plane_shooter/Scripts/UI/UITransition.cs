using System;
using System.Collections;
using PixeLadder.EasyTransition;
using UnityEngine;
using UnityEngine.UI;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class UITransition : BaseView
    {
        [SerializeField] private Image m_transitionImg;

        [Header("Effect Data")]
        [SerializeField] private TransitionEffect m_effect;
        [SerializeField] private Shader m_overrideShader;
        [SerializeField] private bool m_keepAspect = true;
        [SerializeField] private float m_maxWaitReadySeconds = 10f;

        private static readonly int m_rectSizeProperty = Shader.PropertyToID("_RectSize");

        private Material m_materialInstance;
        private Coroutine m_routine;

        public bool IsPlaying => m_routine != null;

        public override void Initialize(System.Threading.CancellationToken propagateCancellationToken)
        {
            base.Initialize(propagateCancellationToken);
            SetImageVisible(false);
            PrepareMaterial();
        }

        private void SetImageVisible(bool isVisible)
        {
            m_transitionImg.gameObject.SetActive(isVisible);
        }

        /// <summary>
        /// Cover the screen (effect AnimateOut).
        /// </summary>
        public void PlayIn(Action onComplete = null)
        {
            StartRoutine(CoverRoutine(onComplete));
        }

        /// <summary>
        /// Reveal the screen (effect AnimateIn), then hide the view.
        /// </summary>
        public void PlayOut(Action onComplete = null)
        {
            StartRoutine(RevealRoutine(onComplete));
        }

        /// <summary>
        /// Cover -> onCovered (switch panel / load scene) -> middle delay -> reveal.
        /// </summary>
        public void PlayInOut(Action onCovered, Action onComplete = null, Func<bool> waitUntilReady = null)
        {
            StartRoutine(InOutRoutine(onCovered, onComplete, waitUntilReady));
        }

        /// <summary>
        /// Convenience for MainMenu -> GamePlay.
        /// </summary>
        public void TransitionToGamePlay(Action onSwitchToGamePlay, Action onComplete = null, Func<bool> waitUntilReady = null)
        {
            PlayInOut(onSwitchToGamePlay, onComplete, waitUntilReady);
        }

        private IEnumerator InOutRoutine(Action onCovered, Action onComplete, Func<bool> waitUntilReady)
        {
            yield return CoverRoutine(null);
            onCovered?.Invoke();

            // Màn hình đang bị che: chờ phần việc thật (đổi state, load UI/tài nguyên...) xong rồi mới lộ ra.
            if (waitUntilReady != null)
            {
                yield return null; // cho GameManager.Update kịp xử lý yêu cầu đổi state
                float timeout = Time.unscaledTime + m_maxWaitReadySeconds;
                while (!waitUntilReady())
                {
                    if (Time.unscaledTime > timeout)
                    {
                        Debug.LogWarning($"[{nameof(UITransition)}] Chờ ready quá {m_maxWaitReadySeconds}s, tiếp tục reveal.", this);
                        break;
                    }
                    yield return null;
                }
            }

            if (m_effect != null && m_effect.MiddleDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(m_effect.MiddleDelay);
            }
            yield return RevealRoutine(onComplete);
        }

        private IEnumerator CoverRoutine(Action onComplete)
        {
            if (!PrepareMaterial())
            {
                onComplete?.Invoke();
                yield break;
            }
            Show();
            SetImageVisible(true);
            yield return m_effect.AnimateOut(m_transitionImg);
            onComplete?.Invoke();
        }

        private IEnumerator RevealRoutine(Action onComplete)
        {
            if (!PrepareMaterial())
            {
                onComplete?.Invoke();
                yield break;
            }
            Show();
            SetImageVisible(true);
            yield return m_effect.AnimateIn(m_transitionImg);
            SetImageVisible(false);
            m_routine = null;
            onComplete?.Invoke();
            Hide(); // last: deactivating the object stops this coroutine
        }

        private bool PrepareMaterial()
        {
            bool useCustomShader = m_overrideShader != null;
            if (m_transitionImg == null || m_effect == null || (!useCustomShader && m_effect.transitionMaterial == null))
            {
                Debug.LogError($"[{nameof(UITransition)}] Missing transition image, effect or effect material.", this);
                return false;
            }

            if (m_materialInstance == null)
            {
                // Dùng shader UGUI riêng nếu có (chạy đúng ở Overlay), nếu không dùng material của effect (Shader Graph).
                m_materialInstance = useCustomShader
                    ? new Material(m_overrideShader)
                    : new Material(m_effect.transitionMaterial);
                m_effect.SetEffectProperties(m_materialInstance);
            }
            m_transitionImg.material = m_materialInstance;
            UpdateRectSize();
            return true;
        }

        /// <summary>
        /// Truyền kích thước thật của image vào shader (_RectSize) để circle không bị méo
        /// khi màn hình không vuông (game dọc).
        /// </summary>
        private void UpdateRectSize()
        {
            if (!m_keepAspect || m_materialInstance == null || !m_materialInstance.HasProperty(m_rectSizeProperty))
            {
                return;
            }
            Rect rect = m_transitionImg.rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            // _RectSize là TỈ LỆ (mặc định 5,1) chứ không phải pixel -> chuẩn hoá theo cạnh ngắn.
            // Truyền pixel (1080,1920) làm circle to gấp ~1000 lần => cả màn hình chỉ còn 1 màu.
            float aspect = rect.width / rect.height;
            Vector4 size = aspect >= 1f ? new Vector4(aspect, 1f, 0f, 0f) : new Vector4(1f, 1f / aspect, 0f, 0f);
            m_materialInstance.SetVector(m_rectSizeProperty, size);
        }

        private void StartRoutine(IEnumerator routine)
        {
            StopRoutine();
            Show();
            m_routine = StartCoroutine(Wrap(routine));
        }

        private IEnumerator Wrap(IEnumerator routine)
        {
            yield return routine;
            m_routine = null;
        }

        private void StopRoutine()
        {
            if (m_routine != null)
            {
                StopCoroutine(m_routine);
                m_routine = null;
            }
        }

        protected override void OnDisable()
        {
            m_routine = null; // coroutines stop automatically when the object is deactivated
            base.OnDisable();
        }

        private void OnDestroy()
        {
            if (m_materialInstance != null)
            {
                Destroy(m_materialInstance);
            }
        }
    }
}
