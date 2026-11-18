using System;
using System.Collections.Generic;
using Dreamteck.Splines;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public enum FormationMovementMode
    {
        RigidCluster,
        EntryAndHold,
    }

    public enum WaveEndAction
    {
        Despawn,
        Loop,
        PingPong,
        StayAtEnd,
    }

    [Serializable]
    public class WaveSquadConfig
    {
        [Header("Tên gợi nhớ của nhóm phi đội (vd: V-Squad Left, Line Center)")]
        public string squadName = "Squad";

        [Header("Ma trận đội hình từ ScriptableObject FormationData")]
        public FormationData formationData;

        [Header("Loại quái xuất hiện trong đội hình")]
        public EnemyType enemyType = EnemyType.Normal;

        [Header("Prefab SplineComputer chứa quỹ đạo bay của phi đội")]
        public SplineComputer splinePrefab;

        [Header("Chế độ di chuyển")]
        public FormationMovementMode movementMode = FormationMovementMode.RigidCluster;

        [Header("Tốc độ bay theo spline (m/s)")]
        public float speed = 8f;

        [Header("Độ cao lệch theo trục Y để tránh đè đội hình (m)")]
        public float yOffset = 0f;

        [ShowIf(nameof(movementMode), FormationMovementMode.RigidCluster)]
        [Range(0f, 1f)]
        [Header("Điểm xuất phát trên đường spline (0 = đầu, 1 = cuối)")]
        public double startPercent = 0.0;

        [ShowIf(nameof(movementMode), FormationMovementMode.RigidCluster)]
        [Header("Chế độ cuộn khi chạy theo spline (Default, Loop, PingPong)")]
        public SplineFollower.Wrap wrapMode = SplineFollower.Wrap.Default;

        [ShowIf(nameof(movementMode), FormationMovementMode.RigidCluster)]
        [Header("Hành động khi quái đi đến điểm cuối của spline")]
        public WaveEndAction endAction = WaveEndAction.Despawn;

        [Header("Thời gian chờ trước khi squad này xuất hiện trong wave (giây)")]
        public float delayBeforeSpawn = 0f;

        public int EstimatedEnemyCount => formationData != null ? formationData.OccupiedCount : 0;
    }

    [CreateAssetMenu(menuName = "Sonn/Wave System/Data/Create New Wave Data")]
    public class WaveData : ScriptableObject
    {
        [Header("Danh sách các nhóm phi đội sẽ xuất hiện trong wave này")]
        [ListDrawerSettings(ShowFoldout = true, ListElementLabelName = nameof(WaveSquadConfig.squadName))]
        public List<WaveSquadConfig> squads;

        [Header("Thời gian nghỉ sau khi wave hoàn thành trước khi bắt đầu wave tiếp theo (giây)")]
        public float delayAfterWave = 2f;

        public int TotalEnemies
        {
            get
            {
                if (squads == null)
                {
                    return 0;
                }
                int total = 0;
                for (int i = 0; i < squads.Count; i++)
                {
                    if (squads[i] != null) total += squads[i].EstimatedEnemyCount;
                }
                return total;
            }
        }
    }
}
