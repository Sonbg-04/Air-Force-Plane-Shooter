using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Dreamteck.Splines;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class WaveController : SingletonMonoBehaviour<WaveController>
    {
        /// <summary>(waveHiệnTại 1-based, tổngWave). Wave hiện tại = 0 khi level chưa vào wave đầu.</summary>
        public static event Action<int, int> OnWaveChanged;

        /// <summary>Bắn khi hoàn thành toàn bộ wave của level (không bắn khi StopLevel).</summary>
        public static event Action OnLevelCompleted;

        [Header("Data Configuration")]
        [SerializeField] private LevelWaveData[] m_levelWaveDatas;
        [SerializeField] private FormationAnchorFollower m_anchorPrefab;
        [SerializeField] private bool m_autoStartOnStart = true;

        [Header("Debug & Status")]
        [SerializeField] private bool m_debugLogs = true;
        
        [Tooltip("Bật tùy chọn này để kẻ địch bất tử khi test đường bay wave, tránh bị Player hoặc đạn bắn nổ giữa đường")]
        [SerializeField] private bool m_invincibleEnemiesForTest = false;

        private LevelWaveData m_levelWaveData;                                  // level đang chạy
        private CancellationTokenSource m_levelCts;
        private int m_currentWaveIndex = -1;
        private bool m_isRunning;
        private UniTask[] m_spawnTasks = new UniTask[4];                        // cache để tránh cấp phát mỗi wave
        private readonly Dictionary<SplineComputer, SplineComputer> m_splineInstances = new();
        private readonly List<BaseEnemy> m_currentWaveEnemies = new();
        private readonly List<FormationAnchorFollower> m_activeAnchors = new();

        public LevelWaveData[] LevelWaveDatas
        {
            get => m_levelWaveDatas;
            set => m_levelWaveDatas = value;
        }

        /// <summary>Level đang chạy.</summary>
        public LevelWaveData LevelWaveData => m_levelWaveData;
        public int LevelCount => m_levelWaveDatas != null ? m_levelWaveDatas.Length : 0;
        public int CurrentWaveIndex => m_currentWaveIndex;
        public int TotalWaves => m_levelWaveData != null ? m_levelWaveData.WaveCount : 0;
        public bool IsRunning => m_isRunning;
        public IReadOnlyList<BaseEnemy> CurrentWaveEnemies => m_currentWaveEnemies;

        /// <summary>Lấy LevelWaveData theo level (1-based, như Pref.Level). Vượt quá số level thì loop lại từ level 1.</summary>
        public LevelWaveData GetLevelData(int level)
        {
            if (LevelCount == 0)
            {
                return null;
            }
            int index = ((level - 1) % LevelCount + LevelCount) % LevelCount;
            return m_levelWaveDatas[index];
        }

        private void Start()
        {
            if (m_autoStartOnStart)
            {
                StartLevel();
            }
        }

        protected override void OnDestroy()
        {
            CancelLevelToken();
            base.OnDestroy();
        }

        /// <summary>
        /// Bắt đầu chạy level (danh sách waves). Không truyền levelData thì lấy theo Pref.Level trong mảng m_levelWaveDatas.
        /// </summary>
        public void StartLevel(LevelWaveData levelData = null)
        {
            m_levelWaveData = levelData != null ? levelData : GetLevelData(Pref.Level);
            if (m_levelWaveData == null || m_levelWaveData.waves.Count == 0)
            {
                Debug.LogWarning("[WaveController] LevelWaveData chưa được gán hoặc không có wave nào!", this);
                return;
            }
            StopLevel();
            m_isRunning = true;
            m_currentWaveIndex = -1;
            OnWaveChanged?.Invoke(0, TotalWaves);
            m_levelCts = new CancellationTokenSource();

            // Tạo sẵn các Spline Track cần dùng (mỗi prefab chỉ spawn đúng 1 lần)
            PrewarmLevelSplines();

            ExecuteLevelAsync(m_levelCts.Token).Forget();
        }

        /// <summary>
        /// Dừng chạy wave (không spawn thêm) nhưng KHÔNG dọn quái/anchor. Dùng khi thắng/thua; dọn bằng StopLevel() sau.
        /// </summary>
        public void PauseLevel()
        {
            m_isRunning = false;
            CancelLevelToken();
        }

        /// <summary>
        /// Dừng level và dọn dẹp toàn bộ quái/anchor của wave hiện tại.
        /// </summary>
        public void StopLevel()
        {
            m_isRunning = false;
            CancelLevelToken();
            CleanupCurrentWave();
        }

        private void CancelLevelToken()
        {
            if (m_levelCts != null)
            {
                m_levelCts.Cancel();
                m_levelCts.Dispose();
                m_levelCts = null;
            }
        }

        /// <summary>
        /// Tạo trước đúng 1 instance cho mỗi Spline Prefab có trong toàn bộ Level.
        /// </summary>
        private void PrewarmLevelSplines()
        {
            if (m_levelWaveData == null || m_levelWaveData.waves == null)
            {
                return;
            }
            foreach (var wave in m_levelWaveData.waves)
            {
                if (wave == null || wave.squads == null)
                {
                    continue;
                }
                foreach (var squad in wave.squads)
                {
                    if (squad != null && squad.splinePrefab != null)
                    {
                        GetOrCreateSpline(squad.splinePrefab);
                    }
                }
            }
        }

        /// <summary>
        /// Lấy hoặc tạo đường Spline từ Prefab thông qua OBJ_Pool. Mỗi Spline Prefab chỉ được spawn đúng 1 lần.
        /// </summary>
        public SplineComputer GetOrCreateSpline(SplineComputer splinePrefab)
        {
            if (splinePrefab == null)
            {
                Debug.LogError("[WaveController] Spline Prefab bị null! Vui lòng kéo Spline Prefab vào WaveSquadConfig.", this);
                return null;
            }
            if (m_splineInstances.TryGetValue(splinePrefab, out SplineComputer existingInstance) && existingInstance != null)
            {
                return existingInstance;
            }
            SplineComputer instance = OBJ_Pool.Get(splinePrefab, transform);
            if (instance == null)
            {
                return null;
            }
            instance.name = $"Track_{splinePrefab.name}";
            m_splineInstances[splinePrefab] = instance;
            if (instance.isClosed)
            {
                Debug.LogWarning($"[WaveController] CẢNH BÁO: Spline Prefab '{splinePrefab.name}' đang BẬT 'Closed' (vòng lặp kín)! Máy bay sẽ quay đầu về Point 1 trước khi đi hết Point cuối. Nếu muốn đi 1 chiều, hãy BỎ TÍCH 'Closed' trên SplineComputer của prefab này.", this);
            }
            Log($"Tạo Spline Track duy nhất cho prefab '{splinePrefab.name}'");
            return instance;
        }

        private async UniTaskVoid ExecuteLevelAsync(CancellationToken ct)
        {
            try
            {
                Log($"Bắt đầu Level: {m_levelWaveData.levelName} ({m_levelWaveData.WaveCount} waves)");
                if (m_levelWaveData.delayBeforeFirstWave > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(m_levelWaveData.delayBeforeFirstWave), cancellationToken: ct);
                }
                for (int i = 0; i < m_levelWaveData.waves.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    m_currentWaveIndex = i;
                    WaveData waveData = m_levelWaveData.waves[i];
                    if (waveData == null)
                    {
                        Debug.LogWarning($"[WaveController] Wave thứ {i + 1} bị null, bỏ qua.", this);
                        continue;
                    }
                    OnWaveChanged?.Invoke(i + 1, TotalWaves);
                    Log($"--- Bắt đầu Wave {i + 1}/{TotalWaves} ---");
                    await ExecuteWaveAsync(waveData, ct);
                    Log($"--- Hoàn thành Wave {i + 1}/{TotalWaves} ---");

                    // Chờ delayAfterWave giữa các wave
                    if (waveData.delayAfterWave > 0f && i < m_levelWaveData.waves.Count - 1)
                    {
                        await UniTask.Delay(TimeSpan.FromSeconds(waveData.delayAfterWave), cancellationToken: ct);
                    }
                }
                m_isRunning = false;
                Log("Chúc mừng! Đã hoàn thành toàn bộ level!");
                OnLevelCompleted?.Invoke();
            }
            catch (OperationCanceledException)
            {
                // Level bị dừng/restart - bỏ qua
            }
        }

        private async UniTask ExecuteWaveAsync(WaveData waveData, CancellationToken ct)
        {
            CleanupCurrentWave();
            var spawnController = SpawnController.Instance;
            if (spawnController == null)
            {
                Debug.LogError("[WaveController] SpawnController.Instance null!", this);
                return;
            }
            spawnController.OnEnemyKilled -= HandleEnemyKilled;
            spawnController.OnEnemyKilled += HandleEnemyKilled;
            try
            {
                // Spawn song song các Squad trong wave theo delay cấu hình của từng squad
                int squadCount = waveData.squads.Count;
                if (m_spawnTasks.Length < squadCount)
                {
                    m_spawnTasks = new UniTask[squadCount];
                }

                for (int s = 0; s < m_spawnTasks.Length; s++)
                {
                    var squad = s < squadCount ? waveData.squads[s] : null;
                    m_spawnTasks[s] = squad != null ? SpawnSquadAsync(squad, ct) : UniTask.CompletedTask;
                }
                await UniTask.WhenAll(m_spawnTasks);

                // Wave hoàn thành khi toàn bộ enemy (kể cả boss) của wave đã bị loại bỏ
                while (GetActiveWaveEnemyCount() > 0)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
            }
            finally
            {
                if (SpawnController.Instance != null)
                {
                    SpawnController.Instance.OnEnemyKilled -= HandleEnemyKilled;
                }
            }
        }

        private async UniTask SpawnSquadAsync(WaveSquadConfig squad, CancellationToken ct)
        {
            if (squad.formationData == null)
            {
                Debug.LogWarning($"[WaveController] Squad '{squad.squadName}' thiếu FormationData!", this);
                return;
            }
            if (squad.delayBeforeSpawn > 0f)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(squad.delayBeforeSpawn), cancellationToken: ct);
            }
            ct.ThrowIfCancellationRequested();
            SplineComputer spline = GetOrCreateSpline(squad.splinePrefab);
            if (spline == null)
            {
                Debug.LogError($"[WaveController] Không tìm thấy Spline Prefab cho squad '{squad.squadName}'!", this);
                return;
            }
            if (squad.movementMode == FormationMovementMode.RigidCluster)
            {
                SpawnRigidClusterSquad(squad, spline);
            }
            else if (squad.movementMode == FormationMovementMode.EntryAndHold)
            {
                await SpawnEntryAndHoldSquadAsync(squad, spline, ct);
            }
        }

        private void SpawnRigidClusterSquad(WaveSquadConfig squad, SplineComputer spline)
        {
            if (m_anchorPrefab == null)
            {
                Debug.LogError("[WaveController] Anchor Prefab chưa được gán! Vui lòng kéo prefab FormationAnchorFollower vào WaveController.", this);
                return;
            }
            FormationAnchorFollower anchorFollower = OBJ_Pool.Get(m_anchorPrefab, transform);
            if (anchorFollower == null)
            {
                return;
            }
            anchorFollower.name = $"FormationAnchor_{squad.squadName}";
            anchorFollower.Initialize(spline, squad.speed, squad.startPercent, squad.wrapMode, squad.endAction, squad.yOffset);
            anchorFollower.OnAnchorFinished += HandleAnchorFinished;
            m_activeAnchors.Add(anchorFollower);
            var slots = squad.formationData.GetOccupiedSlots();
            Vector3 splineOrigin = spline.EvaluatePosition(squad.startPercent) + Vector3.up * squad.yOffset;
            for (int i = 0; i < slots.Count; i++)
            {
                Vector3 offset3D = slots[i].Offset3D;
                BaseEnemy enemy = SpawnEnemyInternal(squad.enemyType, splineOrigin + offset3D);
                if (enemy != null)
                {
                    anchorFollower.AttachEnemy(enemy, offset3D);
                    m_currentWaveEnemies.Add(enemy);
                }
            }
            Log($"Spawned RigidCluster squad '{squad.squadName}' ({slots.Count} enemies)");
        }

        /// <summary>
        /// Mỗi ô của formation là 1 enemy: chờ spawnDelay, xuất hiện ngoài màn hình theo hướng (side),
        /// bay tới point (splinePointIndex) của spline mẫu rồi đứng yên.
        /// </summary>
        private async UniTask SpawnEntryAndHoldSquadAsync(WaveSquadConfig squad, SplineComputer spline, CancellationToken ct)
        {
            var slots = squad.formationData.GetOccupiedSlots();
            var tasks = new List<UniTask>(slots.Count);
            for (int i = 0; i < slots.Count; i++)
            {
                tasks.Add(SpawnEntrySlotAsync(squad, spline, slots[i], ct));
            }
            await UniTask.WhenAll(tasks);
            Log($"Spawned EntryAndHold squad '{squad.squadName}' ({slots.Count} enemies)");
        }

        private async UniTask SpawnEntrySlotAsync(WaveSquadConfig squad, SplineComputer spline, FormationSlot slot, CancellationToken ct)
        {
            FormationData formation = squad.formationData;
            SlotEntry entry = formation.GetEntry(slot.row, slot.col);
            if (entry.spawnDelay > 0f)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(entry.spawnDelay), cancellationToken: ct);
            }
            ct.ThrowIfCancellationRequested();
            int pointCount = spline.pointCount;
            if (pointCount == 0)
            {
                Debug.LogWarning($"[WaveController] Spline '{spline.name}' không có point nào (squad '{squad.squadName}').", this);
                return;
            }
            if (entry.splinePointIndex >= pointCount)
            {
                Debug.LogWarning($"[WaveController] Squad '{squad.squadName}' ô [{slot.row},{slot.col}] chọn point {entry.splinePointIndex} nhưng spline chỉ có {pointCount} point. Dùng point cuối.", this);
            }
            int pointIndex = Mathf.Clamp(entry.splinePointIndex, 0, pointCount - 1);
            Vector3 target = spline.GetPoint(pointIndex).position + Vector3.up * squad.yOffset;
            Vector3 startPos = target + entry.SideDirection * formation.entryDistance;
            BaseEnemy enemy = SpawnEnemyInternal(squad.enemyType, startPos);
            if (enemy == null)
            {
                return;
            }
            if (!enemy.TryGetComponent<EnemyEntryMover>(out var mover))
            {
                mover = enemy.gameObject.AddComponent<EnemyEntryMover>();
            }
            mover.MoveTo(target, squad.speed);
            m_currentWaveEnemies.Add(enemy);
        }

        private BaseEnemy SpawnEnemyInternal(EnemyType type, Vector3 position)
        {
            BaseEnemy enemy = SpawnController.Instance.SpawnEnemy(type, position);
            if (enemy != null && m_invincibleEnemiesForTest)
            {
                enemy.IsInvincible = true;
            }
            return enemy;
        }

        private void HandleAnchorFinished(FormationAnchorFollower anchor)
        {
            anchor.OnAnchorFinished -= HandleAnchorFinished;
            m_activeAnchors.Remove(anchor);
        }

        private void HandleEnemyKilled(BaseEnemy enemy)
        {
            m_currentWaveEnemies.Remove(enemy);
        }

        private int GetActiveWaveEnemyCount()
        {
            for (int i = m_currentWaveEnemies.Count - 1; i >= 0; i--)
            {
                var e = m_currentWaveEnemies[i];
                if (e == null || !e.gameObject.activeSelf || e.IsDead)
                {
                    m_currentWaveEnemies.RemoveAt(i);
                }
            }
            return m_currentWaveEnemies.Count;
        }

        /// <summary>
        /// Dọn dẹp quái và anchors của wave hiện tại. KHÔNG hủy Spline (đường ray cố định dùng xuyên suốt).
        /// </summary>
        private void CleanupCurrentWave()
        {
            for (int i = m_activeAnchors.Count - 1; i >= 0; i--)
            {
                var anchor = m_activeAnchors[i];
                if (anchor != null)
                {
                    anchor.OnAnchorFinished -= HandleAnchorFinished;
                    anchor.DespawnAllMembers();
                    anchor.FinishAndCleanup();
                }
            }
            m_activeAnchors.Clear();

            // Enemy không thuộc anchor (EntryAndHold) cũng phải được trả về pool
            for (int i = m_currentWaveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = m_currentWaveEnemies[i];
                if (enemy != null && enemy.gameObject.activeSelf)
                {
                    if (SpawnController.Instance != null)
                    {
                        SpawnController.Instance.ReleaseEnemy(enemy);
                    }
                    else
                    {
                        OBJ_Pool.Release(enemy);
                    }
                }
            }
            m_currentWaveEnemies.Clear();
        }

        private void Log(string message)
        {
            if (m_debugLogs)
            {
                Debug.Log($"<color=#38BDF8>[WaveSystem]</color> {message}", this);
            }
        }
    }
}
