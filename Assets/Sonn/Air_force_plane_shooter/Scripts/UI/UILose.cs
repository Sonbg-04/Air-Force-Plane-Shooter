using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Sonn.Air_force_plane_shooter
{
    public class UILose : BaseView
    {
        [SerializeField] private Button m_btnTryAgain;

        private Action m_onTryAgainClicked;

        public override void Initialize(CancellationToken propagateCancellationToken)
        {
            base.Initialize(propagateCancellationToken);
            SetButtonClick(m_btnTryAgain, () => m_onTryAgainClicked?.Invoke());
        }

        public override void ShowByAlpha(float duration = 0.5F)
        {
            base.ShowByAlpha(duration);
            AudioManager.Instance.PlaySFX(SoundType.LOSE, false);
        }

        private void SetButtonClick(Button button, UnityAction onClick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }

        public void SetAction(Action onTryAgainClicked = null)
        {
            m_onTryAgainClicked = onTryAgainClicked;
        }
    }
}