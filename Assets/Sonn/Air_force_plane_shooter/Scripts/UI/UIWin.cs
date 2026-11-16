using Coffee.UIExtensions;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class UIWin : BaseView
    {
        [SerializeField] private Image m_panelBg;
        [SerializeField] private Button m_btnContinue;
        [SerializeField] private float m_showDelay;
        [SerializeField] private UIParticle[] m_uiConfettis;
        [SerializeField] private GameObject[] m_objs;

        private Action m_onContinueClicked;
        private CancellationTokenSource m_sequenceCts;

        public override void Initialize(CancellationToken propagateCancellationToken)
        {
            base.Initialize(propagateCancellationToken);
            SetActiveGameObjs(false);
            SetButtonClick(m_btnContinue, () => m_onContinueClicked?.Invoke());
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            CancelSequence();
        }

        private void SetButtonClick(Button button, UnityAction onClick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }

        private void SetActiveGameObjs(bool value)
        {
            m_panelBg.enabled = value;
            foreach (var item in m_objs)
            {
                item.SetActive(value);
            }
        }

        private void SetPlayConfettis(bool isPlay)
        {
            foreach (var item in m_uiConfettis)
            {
                if (isPlay)
                {
                    item.Play();
                }
                else
                {
                    item.Stop();
                }
            }
        }

        private void CancelSequence()
        {
            if (m_sequenceCts == null)
            {
                return;
            }
            m_sequenceCts.Cancel();
            m_sequenceCts.Dispose();
            m_sequenceCts = null;
        }

        public void SetAction(Action onContinueClicked = null)
        {
            m_onContinueClicked = onContinueClicked;
        }

        public void PlayWinSequence()
        {
            AudioManager.Instance.PlaySFX(SoundType.WIN_1, false);
            CancelSequence();
            m_sequenceCts = new CancellationTokenSource();
            PlayWinSequenceAsync(m_sequenceCts.Token).Forget();
        }

        private async UniTaskVoid PlayWinSequenceAsync(CancellationToken token)
        {
            SetActiveGameObjs(false);
            SetPlayConfettis(true);
            bool isCanceled = await UniTask.Delay(TimeSpan.FromSeconds(m_showDelay), cancellationToken: token).SuppressCancellationThrow();
            if (isCanceled)
            {
                return;
            }
            SetActiveGameObjs(true);
            AudioManager.Instance.PlaySFX(SoundType.WIN_2, false);
        }
    }
}