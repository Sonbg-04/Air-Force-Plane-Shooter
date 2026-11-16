using System;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public static class Pref
    {
        #region SETTINGS DATA
        public static Action<SettingType, bool> OnSettingChanged;

        public static bool IsMusicOn
        {
            get => PlayerPrefs.GetInt(Const.SETTING_MUSIC_KEY, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(Const.SETTING_MUSIC_KEY, value ? 1 : 0);
                OnSettingChanged?.Invoke(SettingType.Music, value);
            }
        }

        public static bool IsSoundOn
        {
            get => PlayerPrefs.GetInt(Const.SETTING_SOUND_KEY, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(Const.SETTING_SOUND_KEY, value ? 1 : 0);
                OnSettingChanged?.Invoke(SettingType.Sound, value);
            }
        }

        public static bool IsHapticsOn
        {
            get => PlayerPrefs.GetInt(Const.SETTING_HAPTICS_KEY, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(Const.SETTING_HAPTICS_KEY, value ? 1 : 0);
                OnSettingChanged?.Invoke(SettingType.Haptics, value);
            }
        }

        public static bool Get(SettingType type)
        {
            return type switch
            {
                SettingType.Music => IsMusicOn,
                SettingType.Sound => IsSoundOn,
                SettingType.Haptics => IsHapticsOn,
                _ => true,
            };
        }

        public static void Set(SettingType type, bool value)
        {
            switch (type)
            {
                case SettingType.Music:
                    IsMusicOn = value; 
                    break;
                case SettingType.Sound: 
                    IsSoundOn = value; 
                    break;
                case SettingType.Haptics: 
                    IsHapticsOn = value; 
                    break;
            }
        }
        #endregion

        #region LEVEL DATA
        public static Action<int> OnLevelChanged;

        public static int Level
        {
            get => PlayerPrefs.GetInt(Const.LEVEL_INDEX_KEY, 1);
            set
            {
                PlayerPrefs.SetInt(Const.LEVEL_INDEX_KEY, value);
                OnLevelChanged?.Invoke(value);
            }
        }
        #endregion
    }
}