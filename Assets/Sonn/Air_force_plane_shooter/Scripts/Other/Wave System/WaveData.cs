using System;
using System.Collections.Generic;
using Dreamteck.Splines;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public enum FormationMovementMode
    {
        [Tooltip("Cả đội hình di chuyển cùng nhau như 1 khối thống nhất, giữ nguyên cự ly và hình dạng ma trận")]
        RigidCluster,

        [Tooltip("Từng hàng / máy bay xuất phát nối đuôi nhau uốn lượn dọc theo đường cong của Spline")]
        SequentialTrail
    }

    public enum WaveEndAction
    {
        [Tooltip("Kẻ địch tự despawn về pool khi đi hết đường spline")]
        Despawn,

        [Tooltip("Lặp lại đường spline từ đầu")]
        Loop,

        [Tooltip("Bay ngược lại trên spline")]
        PingPong,

        [Tooltip("Dừng lại ở điểm cuối của spline")]
        StayAtEnd
    }

    public enum WaveCompletionCondition
    {
        [Tooltip("Hoàn thành khi toàn bộ kẻ địch trong wave rời trận địa (bị tiêu diệt hoặc despawn)")]
        AllEnemiesCleared,

        [Tooltip("(Hiện xử lý giống AllEnemiesCleared) Chờ hết quái trong wave")]
        AllEnemiesKilled,

        [Tooltip("Tự động chuyển wave sau khi hết thời gian waveDuration")]
        TimeElapsed,

        [Tooltip("Chuyển wave ngay sau khi vừa spawn xong wave này")]
        Immediate
    }

    [Serializable]
    public class WaveSquadConfig
    {
        [Tooltip("Tên gợi nhớ của nhóm phi đội (vd: V-Squad Left, Line Center)")]
        public string squadName = "Squad";

        [Header("Formation & Enemy")]
        [Tooltip("Ma trận đội hình từ ScriptableObject FormationData")]
        public FormationData formationData;

        [Tooltip("Loại quái xuất hiện trong đội hình")]
        public EnemyType enemyType = EnemyType.Normal;

        [Header("Spline Path")]
        [Tooltip("Prefab SplineComputer chứa quỹ đạo bay của phi đội")]
        public SplineComputer splinePrefab;

        [Header("Movement Settings")]
        [Tooltip("Chế độ di chuyển: Bay nguyên khối hay Bay nối đuôi uốn lượn theo spline")]
        public FormationMovementMode movementMode = FormationMovementMode.RigidCluster;

        [Tooltip("Tốc độ bay theo spline (m/s)")]
        [Min(0.1f)] public float speed = 8f;

        [Range(0f, 1f)]
        [Tooltip("Điểm xuất phát trên đường spline (0 = đầu, 1 = cuối)")]
        public double startPercent = 0.0;

        [Tooltip("Có xoay máy bay theo hướng tiếp tuyến của Spline không (mặc định = false để không bị đổi góc Y = 180)")]
        public bool applyDirectionRotation = false;

        [Tooltip("Chế độ cuộn khi chạy theo spline (Default, Loop, PingPong)")]
        public SplineFollower.Wrap wrapMode = SplineFollower.Wrap.Default;

        [Tooltip("Hành động khi quái đi đến điểm cuối của spline")]
        public WaveEndAction endAction = WaveEndAction.Despawn;

        [Header("Timing")]
        [Tooltip("Thời gian chờ trước khi squad này xuất hiện trong wave (giây)")]
        public float delayBeforeSpawn = 0f;

        [Tooltip("Độ trễ thời gian giữa các hàng quái (khi dùng chế độ SequentialTrail)")]
        public float rowDelay = 0.35f;

        public int EstimatedEnemyCount => formationData != null ? formationData.OccupiedCount : 0;
    }

    [CreateAssetMenu(menuName = "Sonn/Wave System/Data/Create New Wave Data")]
    public class WaveData : ScriptableObject
    {
        [Header("Squads")]
        [Tooltip("Danh sách các nhóm phi đội sẽ xuất hiện trong wave này")]
        public List<WaveSquadConfig> squads = new();

        [Header("Wave Rules")]
        [Tooltip("Điều kiện hoàn thành wave này để chuyển sang wave tiếp theo")]
        public WaveCompletionCondition completionCondition = WaveCompletionCondition.AllEnemiesCleared;

        [Tooltip("Thời lượng tối đa của wave (dùng cho TimeElapsed hoặc timeout bảo vệ). 0 = không timeout")]
        public float waveDuration = 15f;

        [Tooltip("Thời gian nghỉ sau khi wave hoàn thành trước khi bắt đầu wave tiếp theo (giây)")]
        public float delayAfterWave = 2f;

        public int TotalEnemies
        {
            get
            {
                if (squads == null) return 0;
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
