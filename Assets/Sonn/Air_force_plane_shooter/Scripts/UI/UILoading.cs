using DG.Tweening;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class UILoading : BaseView
    {
        [SerializeField] private Image m_iconRotateLoadingImg;
        [SerializeField] private TextMeshProUGUI m_percentLoadingTxt;

        private Tween m_rotateTween;
        private RectTransform m_iconRotateRect;
        private int m_lastPercentInt;

        public override void Initialize(CancellationToken propagateCancellationToken)
        {
            base.Initialize(propagateCancellationToken);
            m_iconRotateRect = m_iconRotateLoadingImg.GetComponent<RectTransform>();
            ResetLoading();
        }

        public override void Show()
        {
            base.Show();
            StartLoading();
        }

        public override void Hide()
        {
            StopLoading();
            base.Hide();
        }

        /// <summary>
        /// progress 0..1, do LoadingState điều khiển
        /// </summary>
        public void SetProgress(float progress01)
        {
            UpdatePercent(Mathf.Clamp01(progress01) * 100f);

            if (progress01 >= 1f)
            {
                KillRotate();
            }
        }

        private void StartLoading()
        {
            StopLoading();
            ResetLoading();

            m_rotateTween = m_iconRotateRect
                .DOLocalRotate(new Vector3(0f, 0f, -360f), Const.ROTATE_DURATION, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Incremental)
                .SetUpdate(true);
        }

        private void StopLoading()
        {
            KillRotate();
        }

        private void KillRotate()
        {
            m_rotateTween?.Kill();
            m_rotateTween = null;
        }

        private void ResetLoading()
        {
            m_lastPercentInt = -1;
            UpdatePercent(0f);
            m_iconRotateRect.localRotation = Quaternion.identity;
        }

        private void UpdatePercent(float value)
        {
            int percentInt = Mathf.FloorToInt(value);
            if (percentInt == m_lastPercentInt)
            {
                return;
            }
            m_lastPercentInt = percentInt;
            m_percentLoadingTxt.text = $"{percentInt}%";
        }
    }
}