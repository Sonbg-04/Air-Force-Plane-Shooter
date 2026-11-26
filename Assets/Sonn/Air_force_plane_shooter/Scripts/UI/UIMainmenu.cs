using System;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class UIMainmenu : BaseView
    {
        [SerializeField] private Button m_btnSetting;
        [SerializeField] private Button m_btnPlayGame;
        [SerializeField] private TextMeshProUGUI m_levelTxt;

        private Action m_onSettingClicked;
        private Action m_onPlayGameClicked;

        public override void Initialize(CancellationToken propagateCancellationToken)
        {
            base.Initialize(propagateCancellationToken);
            UpdateLevelTxt(Pref.Level);
            SetButtonClick(m_btnSetting, () => m_onSettingClicked?.Invoke());
            SetButtonClick(m_btnPlayGame, () => m_onPlayGameClicked?.Invoke());
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Pref.OnLevelChanged += UpdateLevelTxt;
            UpdateLevelTxt(Pref.Level);   // level có thể đã đổi lúc view đang ẩn (chưa đăng ký event)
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

        public void SetAction(Action onSettingClicked = null, Action onPlayGameClicked = null)
        {
            m_onSettingClicked = onSettingClicked;
            m_onPlayGameClicked = onPlayGameClicked;
        }    

        private void UpdateLevelTxt(int levelIndex)
        {
            m_levelTxt.text = $"Level {levelIndex}";
        }    
    }
}