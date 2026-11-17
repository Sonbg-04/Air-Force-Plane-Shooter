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

        [Header("Lặp lại vòng lặp wave khi đã đi hết danh sách")]
        public bool loopWaves = false;

        [Header("Waves")]
        [Header("Danh sách các wave theo thứ tự trong màn chơi")]
        public List<WaveData> waves = new();

        public int WaveCount => waves != null ? waves.Count : 0;

        public int TotalEnemiesInLevel
        {
            get
            {
                if (waves == null) return 0;
                int sum = 0;
                for (int i = 0; i < waves.Count; i++)
                {
                    if (waves[i] != null) sum += waves[i].TotalEnemies;
                }
                return sum;
            }
        }
    }
}
