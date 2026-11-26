using System;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class UIGameplay : BaseView
    {
        [SerializeField] private Button m_btnSetting;
        [SerializeField] private TextMeshProUGUI m_levelTxt;
        [SerializeField] private UIShowDamageTxt m_showDamageTxt;

        [Header("Test UI")]
        [SerializeField] private Button m_btnShowWin;
        [SerializeField] private Button m_btnShowLose;

        private Action m_onSettingClicked;
        private Action m_onShowWinClicked;
        private Action m_onShowLoseClicked;

        public override void Initialize(CancellationToken propagateCancellationToken)
        {
            base.Initialize(propagateCancellationToken);
            UpdateLevelTxt(Pref.Level);
            SetButtonClick(m_btnSetting, () => m_onSettingClicked?.Invoke());
            SetButtonClick(m_btnShowWin, () => m_onShowWinClicked?.Invoke());
            SetButtonClick(m_btnShowLose, () => m_onShowLoseClicked?.Invoke());
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Pref.OnLevelChanged += UpdateLevelTxt;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Pref.OnLevelChanged -= UpdateLevelTxt;
        }

        private void SetButtonClick(Button button, UnityAction onClick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }

        public void SetAction(Action onSettingClicked = null, Action onShowWinClicked = null, Action onShowLoseClicked = null)
        {
            m_onSettingClicked = onSettingClicked;
            m_onShowWinClicked = onShowWinClicked;
            m_onShowLoseClicked = onShowLoseClicked;
        }

        public void ShowDamageTxt(Vector3 worldPos, float damage)
        {
            m_showDamageTxt.Show(worldPos, damage);
        }

        private void UpdateLevelTxt(int levelIndex)
        {
            m_levelTxt.text = $"Level {levelIndex}";
        }
    }
}
