using DG.Tweening;
using System.Threading;
using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    public abstract class BaseView : MonoBehaviour, IView
    {
        [Header("View Settings")]
        [SerializeField] private bool isHideAfterInit = true;

        protected CancellationTokenSource ViewCancellationTokenSource;
        protected CancellationToken ViewCancellationToken;
        protected CancellationToken ViewManagerCancellationToken;

        private CanvasGroup m_canvasGroup;
        private Tween m_currentTween;

        public bool IsVisible => gameObject.activeSelf;

        public bool IsInitialized { get; private set; }

        public virtual void Initialize(CancellationToken propagateCancellationToken)
        {
            PropagateCancellationToken(propagateCancellationToken);
            m_canvasGroup = GetComponent<CanvasGroup>();
            IsInitialized = true;
            if (isHideAfterInit)
            {
                gameObject.SetActive(false);
            }
        }

        public void PropagateCancellationToken(CancellationToken cancellationToken)
        {
            ViewManagerCancellationToken = cancellationToken;
        }

        public CancellationTokenSource CreateLinkedTokenSource()
        {
            return CancellationTokenSource.CreateLinkedTokenSource(ViewCancellationToken, ViewManagerCancellationToken);
        }

        public virtual void Show()
        {
            if (IsVisible)
            {
                return;
            }
            gameObject.SetActive(true);
        }

        public virtual void Hide()
        {
            if (!IsVisible)
            {
                return;
            }
            KillCurrentTween();
            gameObject.SetActive(false);
        }

        #region ANIMATION
        public virtual void ShowByAlpha(float duration = 0.5f)
        {
            KillCurrentTween();
            m_canvasGroup.alpha = 0f;
            Show();
            m_canvasGroup.blocksRaycasts = true;
            m_canvasGroup.interactable = true;
            m_currentTween = m_canvasGroup.DOFade(1f, duration).SetEase(Ease.Linear).SetUpdate(true);
        }    

        public virtual void HideByAlpha(float duration = 0.5f)
        {
            if (!IsVisible)
            {
                return;
            }
            KillCurrentTween();
            m_canvasGroup.blocksRaycasts = false;
            m_canvasGroup.interactable = false;
            m_currentTween = m_canvasGroup.DOFade(0f, duration).SetEase(Ease.Linear).SetUpdate(true).OnComplete(() =>
            {
                Hide();
                m_canvasGroup.alpha = 1f;
            });

        }
        #endregion

        protected virtual void OnEnable()
        {
            ViewCancellationTokenSource?.Dispose();
            ViewCancellationTokenSource = new CancellationTokenSource();
            ViewCancellationToken = ViewCancellationTokenSource.Token;
        }

        protected virtual void OnDisable()
        {
            KillCurrentTween();
            if (ViewCancellationTokenSource != null)
            {
                if (!ViewCancellationTokenSource.IsCancellationRequested)
                {
                    ViewCancellationTokenSource.Cancel();
                }
                ViewCancellationTokenSource.Dispose();
                ViewCancellationTokenSource = null;
            }
        }

        private void KillCurrentTween()
        {
            if (m_currentTween != null && m_currentTween.IsActive())
            {
                m_currentTween.Kill();
            }
            m_currentTween = null;
        }    
    }
}