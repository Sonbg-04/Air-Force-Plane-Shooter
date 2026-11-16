using Solo.MOST_IN_ONE;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public enum HapticType // (Tạm thời là thử các kiểu rung dưới đây trước!)
    {
        Selection = 0, // Chạm nhẹ: bấm nút, chọn
        Light = 1,     // Đặt block, nhặt item
        Medium = 2,    // Combo, match
        Heavy = 3,     // Nổ, va chạm mạnh
        Success = 4,   // Thắng level
        Warning = 5,   // Sắp thua, hết lượt
        Failure = 6    // Thua
    }

    public static class HapticController
    {
        private const float MIN_INTERVAL = 0.05f;
        private static float m_lastTime = -1f;

        public static void Play(HapticType type)
        {
            if (!Pref.IsHapticsOn)
            {
                return;
            }

            // Chống gọi quá dày trong cùng 1 khoảng thời gian ngắn
            float now = Time.unscaledTime;
            if (now - m_lastTime < MIN_INTERVAL)
            {
                return;
            }
            m_lastTime = now;

#if UNITY_ANDROID || UNITY_IOS
            if (!Application.isEditor)
            {
                MOST_HapticFeedback.Generate(Convert(type));
            }
#endif
        }

        private static MOST_HapticFeedback.HapticTypes Convert(HapticType type)
        {
            return type switch
            {
                HapticType.Selection => MOST_HapticFeedback.HapticTypes.Selection,
                HapticType.Light => MOST_HapticFeedback.HapticTypes.LightImpact,
                HapticType.Medium => MOST_HapticFeedback.HapticTypes.MediumImpact,
                HapticType.Heavy => MOST_HapticFeedback.HapticTypes.HeavyImpact,
                HapticType.Success => MOST_HapticFeedback.HapticTypes.Success,
                HapticType.Warning => MOST_HapticFeedback.HapticTypes.Warning,
                HapticType.Failure => MOST_HapticFeedback.HapticTypes.Failure,
                _ => MOST_HapticFeedback.HapticTypes.Selection,
            };
        }
    }
}