using System.Collections.Generic;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    [CreateAssetMenu(menuName = "Sonn/Wave System/Data/Create New Level Wave Data")]
    public class LevelWaveData : ScriptableObject
    {
        [Header("General")]
        public string levelName = "Level 1";

        [Header("Thời gian chờ trước khi bắt đầu wave đầu tiên của màn (giây)")]
        public float delayBeforeFirstWave = 1f;

        [Header("Waves")]
        [Header("Danh sách các wave theo thứ tự trong màn chơi")]
        public List<WaveData> waves;

        public int WaveCount => waves != null ? waves.Count : 0;
    }
}
