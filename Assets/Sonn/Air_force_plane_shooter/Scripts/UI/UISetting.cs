using DG.Tweening;
using System;
using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Sonn.Air_Force_Plane_Shooter
{
    public enum SettingType
    {
        Music = 0,
        Sound = 1,
        Haptics = 2
    }

    [Serializable]
    public class SettingState
    {
        public Button btnState; // Nút bấm để control di chuyển và bật text on/off
        public RectTransform control; // Control di chuyển qua lại 2 bên khi bật/tắt
        public GameObject[] stateTxts; // 0: On, 1: Off
    }

    public class UISetting : BaseView
    {
        [SerializeField] private Button m_btnClose;
        [SerializeField] private TextMeshProUGUI m_versionTxt;
        [SerializeField] private float[] m_statePos; // 0: On, 1: Off
        [SerializeField] private List<SettingState> m_btnStates; // 0: Music, 1: Sound, 2: Haptics

        public override void Initialize(CancellationToken propagateCancellationToken)
        {
            base.Initialize(propagateCancellationToken);
            SetButtonClick(m_btnClose, OnClickClose);
            SetButtonClick(m_btnStates[(int)SettingType.Music].btnState, OnClickMusic);
            SetButtonClick(m_btnStates[(int)SettingType.Sound].btnState, OnClickSound);
            SetButtonClick(m_btnStates[(int)SettingType.Haptics].btnState, OnClickHaptics);
            SetVersion();
            RefreshAll();
        }

        public override void Show()
        {
            base.Show();
            RefreshAll();
            AudioManager.Instance.PlaySFX(SoundType.SHOW_POPUP, false);
        }

        private void SetButtonClick(Button button, UnityAction onClick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }

        private void OnClickClose()
        {
            Hide();
            AudioManager.Instance.PlaySFX(SoundType.BUTTON_CLICK);
        }

        private void OnClickMusic()
        {
            Toggle(SettingType.Music);
            AudioManager.Instance.PlaySFX(SoundType.BUTTON_CLICK);
        }

        private void OnClickSound()
        {
            Toggle(SettingType.Sound);
            AudioManager.Instance.PlaySFX(SoundType.BUTTON_CLICK);
        }

        private void OnClickHaptics()
        {
            Toggle(SettingType.Haptics);
            HapticController.Play(HapticType.Heavy);
            AudioManager.Instance.PlaySFX(SoundType.BUTTON_CLICK);
        }

        private void Toggle(SettingType type)
        {
            bool newValue = !Pref.Get(type);
            Pref.Set(type, newValue);
            ApplyVisual(type, newValue, true);
        }

        private void RefreshAll()
        {
            foreach (SettingType type in Enum.GetValues(typeof(SettingType)))
            {
                ApplyVisual(type, Pref.Get(type), false);
            }
        }

        private void SetVersion()
        {
            m_versionTxt.text = $"Version: {Application.version}";
        }    

        private void ApplyVisual(SettingType type, bool isOn, bool animate)
        {
            var state = m_btnStates[(int)type];
            if (state.stateTxts != null && state.stateTxts.Length >= 2)
            {
                state.stateTxts[0].SetActive(isOn);
                state.stateTxts[1].SetActive(!isOn);
            }
            if (state.control == null)
            {
                return;
            }
            float targetX = isOn ? m_statePos[1] : m_statePos[0];
            state.control.DOKill();
            if (animate)
            {
                state.control.DOAnchorPosX(targetX, Const.MOVE_DURATION).SetEase(Ease.OutQuad);
            }
            else
            {
                Vector2 pos = state.control.anchoredPosition;
                pos.x = targetX;
                state.control.anchoredPosition = pos;
            }
        }
    }
}