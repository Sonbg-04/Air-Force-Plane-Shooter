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
        [Header("Data Configuration")]
        [SerializeField] private LevelWaveData m_levelWaveData;
        [SerializeField] private bool m_autoStartOnStart = true;

        [Header("Debug & Status")]
        [SerializeField] private bool m_debugLogs = true;
        [Tooltip("Bật tùy chọn này để kẻ địch bất tử khi test đường bay wave, tránh bị Player hoặc đạn bắn nổ giữa đường")]
        [SerializeField] private bool m_invincibleEnemiesForTest = false;

        private int m_currentWaveIndex = -1;
        private bool m_isRunning;
        private CancellationTokenSource m_levelCts;

        private Transform m_splinesRoot;
        private readonly Dictionary<SplineComputer, SplineComputer> m_splineInstances = new();
        private readonly List<BaseEnemy> m_currentWaveEnemies = new();
        private readonly List<FormationAnchorFollower> m_activeAnchors = new();
        private UniTask[] m_spawnTasks = new UniTask[4]; // cache để tránh cấp phát mỗi wave

        public LevelWaveData LevelWaveData
        {
            get => m_levelWaveData;
            set => m_levelWaveData = value;
        }

        public int CurrentWaveIndex => m_currentWaveIndex;
        public int TotalWaves => m_levelWaveData != null ? m_levelWaveData.WaveCount : 0;
        public bool IsRunning => m_isRunning;
        public IReadOnlyList<BaseEnemy> CurrentWaveEnemies => m_currentWaveEnemies;

        private void Start()
        {
            if (m_autoStartOnStart && m_levelWaveData != null)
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
        /// Bắt đầu chạy level (danh sách waves).
        /// </summary>
        public void StartLevel(LevelWaveData levelData = null)
        {
            if (levelData != null)
            {
                m_levelWaveData = levelData;
            }

            if (m_levelWaveData == null || m_levelWaveData.waves.Count == 0)
            {
                Debug.LogWarning("[WaveController] LevelWaveData chưa được gán hoặc không có wave nào!", this);
                return;
            }

            StopLevel();

            m_isRunning = true;
            m_currentWaveIndex = -1;
            m_levelCts = new CancellationTokenSource();

            // Tạo sẵn các Spline Track cần dùng (mỗi prefab chỉ spawn đúng 1 lần)
            PrewarmLevelSplines();

            ExecuteLevelAsync(m_levelCts.Token).Forget();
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
            if (m_levelWaveData == null || m_levelWaveData.waves == null) return;

            foreach (var wave in m_levelWaveData.waves)
            {
                if (wave == null || wave.squads == null) continue;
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
        /// Lấy hoặc tạo đường Spline từ Prefab. Mỗi Spline Prefab chỉ được instantiate đúng 1 lần.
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

            if (m_splinesRoot == null)
            {
                var containerGo = new GameObject("[Wave_Splines]");
                containerGo.transform.SetParent(transform, false);
                m_splinesRoot = containerGo.transform;
            }

            SplineComputer instance = Instantiate(splinePrefab, m_splinesRoot);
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

                do
                {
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

                        Log($"--- Bắt đầu Wave {i + 1}/{TotalWaves} ---");

                        await ExecuteWaveAsync(waveData, ct);

                        Log($"--- Hoàn thành Wave {i + 1}/{TotalWaves} ---");

                        // Chờ delayAfterWave giữa các wave, hoặc trước khi lặp lại level (khi loopWaves = true)
                        if (waveData.delayAfterWave > 0f && (i < m_levelWaveData.waves.Count - 1 || m_levelWaveData.loopWaves))
                        {
                            await UniTask.Delay(TimeSpan.FromSeconds(waveData.delayAfterWave), cancellationToken: ct);
                        }
                    }

                    // Tránh vòng lặp vô hạn trong 1 frame khi toàn bộ wave hoàn thành ngay lập tức
                    if (m_levelWaveData.loopWaves)
                    {
                        await UniTask.Yield(PlayerLoopTiming.Update, ct);
                    }
                } while (m_levelWaveData.loopWaves);

                m_isRunning = false;
                Log("Chúc mừng! Đã hoàn thành toàn bộ level!");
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

            spawnController.EnemyKilled -= HandleEnemyKilled;
            spawnController.EnemyKilled += HandleEnemyKilled;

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

                switch (waveData.completionCondition)
                {
                    case WaveCompletionCondition.Immediate:
                        break;

                    case WaveCompletionCondition.TimeElapsed:
                        if (waveData.waveDuration > 0f)
                        {
                            await UniTask.Delay(TimeSpan.FromSeconds(waveData.waveDuration), cancellationToken: ct);
                        }
                        break;

                    default: // AllEnemiesCleared / AllEnemiesKilled
                        float timer = 0f;
                        while (GetActiveWaveEnemyCount() > 0)
                        {
                            if (waveData.waveDuration > 0f)
                            {
                                timer += Time.deltaTime;
                                if (timer >= waveData.waveDuration)
                                {
                                    Log($"Wave {m_currentWaveIndex + 1} đạt timeout ({waveData.waveDuration}s), tự động kết thúc.");
                                    break;
                                }
                            }

                            await UniTask.Yield(PlayerLoopTiming.Update, ct);
                        }
                        break;
                }
            }
            finally
            {
                if (SpawnController.Instance != null)
                {
                    SpawnController.Instance.EnemyKilled -= HandleEnemyKilled;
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
            else
            {
                await SpawnSequentialTrailSquadAsync(squad, spline, ct);
            }
        }

        private void SpawnRigidClusterSquad(WaveSquadConfig squad, SplineComputer spline)
        {
            var anchorGo = new GameObject($"FormationAnchor_{squad.squadName}");
            anchorGo.transform.SetParent(transform, false);

            anchorGo.AddComponent<SplineFollower>();
            var anchorFollower = anchorGo.AddComponent<FormationAnchorFollower>();

            anchorFollower.Initialize(spline, squad.speed, squad.startPercent, squad.wrapMode, squad.endAction, squad.applyDirectionRotation);
            anchorFollower.OnAnchorFinished += HandleAnchorFinished;
            m_activeAnchors.Add(anchorFollower);

            var slots = squad.formationData.GetOccupiedSlots();
            Vector3 splineOrigin = spline.EvaluatePosition(squad.startPercent);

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

        private async UniTask SpawnSequentialTrailSquadAsync(WaveSquadConfig squad, SplineComputer spline, CancellationToken ct)
        {
            var slots = squad.formationData.GetOccupiedSlots(); // đã sắp xếp theo hàng
            int rowCount = squad.formationData.row;
            Vector3 splineStartPos = spline.EvaluatePosition(squad.startPercent);

            int index = 0;
            for (int r = 0; r < rowCount; r++)
            {
                ct.ThrowIfCancellationRequested();

                bool spawnedInRow = false;
                for (; index < slots.Count && slots[index].row == r; index++)
                {
                    float lateral = slots[index].offset.x;

                    BaseEnemy enemy = SpawnEnemyInternal(squad.enemyType, splineStartPos + new Vector3(lateral, 0f, 0f));
                    if (enemy == null) continue;

                    if (!enemy.TryGetComponent<EnemySplineFollower>(out var splineFollower))
                    {
                        splineFollower = enemy.gameObject.AddComponent<EnemySplineFollower>();
                    }

                    splineFollower.ConfigureAndStart(
                        spline,
                        squad.speed,
                        lateral,
                        squad.startPercent,
                        squad.wrapMode,
                        squad.endAction,
                        squad.applyDirectionRotation);

                    m_currentWaveEnemies.Add(enemy);
                    spawnedInRow = true;
                }

                // Chỉ chờ rowDelay khi hàng này thực sự có quái
                if (spawnedInRow && r < rowCount - 1 && squad.rowDelay > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(squad.rowDelay), cancellationToken: ct);
                }
            }

            Log($"Spawned SequentialTrail squad '{squad.squadName}' ({slots.Count} enemies)");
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
