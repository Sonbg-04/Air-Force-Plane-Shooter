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
        [SerializeField] private EnemyData m_defaultEnemyData;
        [SerializeField] private bool m_autoStartOnStart = true;

        [Header("Debug & Status")]
        [SerializeField] private bool m_debugLogs = true;
        [Tooltip("Bật tùy chọn này để kẻ địch bất tử khi test đường bay wave, tránh bị Player hoặc đạn bắn nổ giữa đường")]
        [SerializeField] private bool m_invincibleEnemiesForTest = false;

        private int m_currentWaveIndex = -1;
        private bool m_isRunning;
        private bool m_isPaused;
        private CancellationTokenSource m_levelCts;

        private Transform m_splinesRoot;
        private readonly Dictionary<SplineComputer, SplineComputer> m_splineInstances = new();
        private readonly List<BaseEnemy> m_currentWaveEnemies = new();
        private readonly List<FormationAnchorFollower> m_activeAnchors = new();

        public LevelWaveData LevelWaveData
        {
            get => m_levelWaveData;
            set => m_levelWaveData = value;
        }

        public int CurrentWaveIndex => m_currentWaveIndex;
        public int TotalWaves => m_levelWaveData != null ? m_levelWaveData.WaveCount : 0;
        public bool IsRunning => m_isRunning;
        public bool IsPaused => m_isPaused;
        public IReadOnlyList<BaseEnemy> CurrentWaveEnemies => m_currentWaveEnemies;

        public event Action<int, int> OnWaveStarted;          // (currentWave1Based, totalWaves)
        public event Action<int> OnWaveCompleted;            // (currentWave1Based)
        public event Action OnLevelCompleted;                // Hoàn thành toàn bộ level
        public event Action<int> OnWaveEnemyCountChanged;     // Số quái còn lại trong wave

        private void Start()
        {
            if (m_autoStartOnStart && m_levelWaveData != null)
            {
                StartLevel();
            }
        }

        protected override void OnDestroy()
        {
            if (m_levelCts != null)
            {
                m_levelCts.Cancel();
                m_levelCts.Dispose();
                m_levelCts = null;
            }
            m_isRunning = false;
            m_splineInstances.Clear();
            m_activeAnchors.Clear();
            m_currentWaveEnemies.Clear();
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
            m_isPaused = false;
            m_currentWaveIndex = -1;
            m_levelCts = new CancellationTokenSource();

            // Khởi tạo sẵn toàn bộ các Spline Tracks cần dùng trong Level (mỗi prefab chỉ spawn đúng 1 lần)
            PrewarmLevelSplines();

            ExecuteLevelAsync(m_levelCts.Token).Forget();
        }

        /// <summary>
        /// Dừng level và dọn dẹp toàn bộ quái/anchor của wave hiện tại.
        /// </summary>
        public void StopLevel()
        {
            m_isRunning = false;
            m_isPaused = false;

            if (m_levelCts != null)
            {
                m_levelCts.Cancel();
                m_levelCts.Dispose();
                m_levelCts = null;
            }

            CleanupCurrentWave();
        }

        public void PauseWaves() => m_isPaused = true;
        public void ResumeWaves() => m_isPaused = false;

        /// <summary>
        /// Tạo trước đúng 1 instance cho mỗi Spline Prefab có trong toàn bộ Level.
        /// Giúp lúc chơi game không bị giật khung hình và đảm bảo mỗi spline chỉ tồn tại duy nhất 1 bản trong Scene.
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
        /// Lấy hoặc tạo đường Spline từ Prefab.
        /// Đảm bảo mỗi Spline Prefab CHỈ ĐƯỢC INSTANTIATE ĐÚNG 1 LẦN DUY NHẤT.
        /// Mọi wave hay vòng lặp (loop) đều dùng chung đường spline này.
        /// </summary>
        public SplineComputer GetOrCreateSpline(SplineComputer splinePrefab)
        {
            if (splinePrefab == null)
            {
                Debug.LogError("[WaveController] Spline Prefab bị null! Vui lòng kéo Spline Prefab vào WaveSquadConfig.", this);
                return null;
            }

            // Nếu đã có instance trong Scene rồi thì trả về ngay lập tức, không spawn lại!
            if (m_splineInstances.TryGetValue(splinePrefab, out SplineComputer existingInstance) && existingInstance != null)
            {
                return existingInstance;
            }

            // Tạo GameObject container để gom các đường spline cho gọn Hierarchy
            if (m_splinesRoot == null)
            {
                var containerGo = new GameObject("[Wave_Splines]");
                containerGo.transform.SetParent(transform, false);
                m_splinesRoot = containerGo.transform;
            }

            // Instantiate đúng 1 lần
            SplineComputer instance = Instantiate(splinePrefab, m_splinesRoot);
            instance.name = $"Track_{splinePrefab.name}";
            m_splineInstances[splinePrefab] = instance;

            if (instance.isClosed)
            {
                Debug.LogWarning($"[WaveController] CẢNH BÁO: Spline Prefab '{splinePrefab.name}' đang BẬT 'Closed' (vòng lặp kín)! Khiến máy bay chưa đi hết Point cuối thì đã quay đầu vòng lại Point 1. Nếu muốn đi 1 chiều thẳng ra khỏi màn hình, hãy mở Prefab '{splinePrefab.name}' và BỎ TÍCH 'Closed' trên SplineComputer!", this);
            }

            Log($"Tạo Spline Track duy nhất cho prefab '{splinePrefab.name}'");
            return instance;
        }

        private async UniTaskVoid ExecuteLevelAsync(CancellationToken ct)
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
                    if (ct.IsCancellationRequested) return;

                    m_currentWaveIndex = i;
                    WaveData waveData = m_levelWaveData.waves[i];

                    if (waveData == null)
                    {
                        Debug.LogWarning($"[WaveController] Wave thứ {i + 1} bị null, bỏ qua.");
                        continue;
                    }

                    Log($"--- Bắt đầu Wave {i + 1}/{TotalWaves} ---");
                    OnWaveStarted?.Invoke(i + 1, TotalWaves);

                    await ExecuteWaveAsync(waveData, ct);

                    if (ct.IsCancellationRequested) return;

                    Log($"--- Hoàn thành Wave {i + 1}/{TotalWaves} ---");
                    OnWaveCompleted?.Invoke(i + 1);

                    // Chờ delayAfterWave giữa các wave, hoặc trước khi lặp lại level (khi loopWaves = true)
                    if (waveData.delayAfterWave > 0f && (i < m_levelWaveData.waves.Count - 1 || m_levelWaveData.loopWaves))
                    {
                        Log($"[WaveController] Chờ {waveData.delayAfterWave}s trước khi bắt đầu wave tiếp theo / lặp lại...");
                        await UniTask.Delay(TimeSpan.FromSeconds(waveData.delayAfterWave), cancellationToken: ct);
                    }
                }

            } while (m_levelWaveData.loopWaves && !ct.IsCancellationRequested);

            m_isRunning = false;
            Log("Chúc mừng! Đã hoàn thành toàn bộ level!");
            OnLevelCompleted?.Invoke();
        }

        private async UniTask ExecuteWaveAsync(WaveData waveData, CancellationToken ct)
        {
            CleanupCurrentWave();

            // Đăng ký lắng nghe enemy chết để cập nhật số lượng
            if (SpawnController.Instance != null)
            {
                SpawnController.Instance.EnemyKilled -= HandleEnemyKilled;
                SpawnController.Instance.EnemyKilled += HandleEnemyKilled;
            }

            // Spawn song song các Squad trong wave theo delay cấu hình của từng squad
            var spawnTasks = new List<UniTask>();
            for (int s = 0; s < waveData.squads.Count; s++)
            {
                var squad = waveData.squads[s];
                if (squad != null)
                {
                    spawnTasks.Add(SpawnSquadAsync(squad, ct));
                }
            }

            // Đợi tất cả squads spawn xong
            await UniTask.WhenAll(spawnTasks);

            // Xử lý điều kiện hoàn thành wave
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

                case WaveCompletionCondition.AllEnemiesKilled:
                case WaveCompletionCondition.AllEnemiesCleared:
                default:
                    float timer = 0f;
                    while (!ct.IsCancellationRequested)
                    {
                        while (m_isPaused)
                        {
                            await UniTask.Yield(PlayerLoopTiming.Update, ct);
                        }

                        int activeCount = GetActiveWaveEnemyCount();
                        OnWaveEnemyCountChanged?.Invoke(activeCount);

                        // Nếu không còn quái nào hoạt động trong wave -> hoàn thành wave
                        if (activeCount == 0)
                        {
                            break;
                        }

                        // Timeout bảo vệ (nếu có cấu hình)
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

            if (SpawnController.Instance != null)
            {
                SpawnController.Instance.EnemyKilled -= HandleEnemyKilled;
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

            if (ct.IsCancellationRequested) return;

            // Lấy đường spline duy nhất từ prefab (tái sử dụng nếu đã tạo)
            SplineComputer spline = GetOrCreateSpline(squad.splinePrefab);
            if (spline == null)
            {
                Debug.LogError($"[WaveController] Không tìm thấy Spline Prefab cho squad '{squad.squadName}'!", this);
                return;
            }

            EnemyData enemyData = SpawnController.Instance.EnemyData;
            EnemyDefinition enemyDef = null;
            if (enemyData != null)
            {
                enemyData.TryGetEnemy(squad.enemyType, out enemyDef);
            }

            if (squad.movementMode == FormationMovementMode.RigidCluster)
            {
                SpawnRigidClusterSquad(squad, spline, enemyDef);
            }
            else
            {
                await SpawnSequentialTrailSquadAsync(squad, spline, enemyDef, ct);
            }
        }

        private void SpawnRigidClusterSquad(WaveSquadConfig squad, SplineComputer spline, EnemyDefinition enemyDef)
        {
            // Tạo Anchor Follower di chuyển dọc theo spline
            var anchorGo = new GameObject($"FormationAnchor_{squad.squadName}");
            anchorGo.transform.SetParent(transform, false);

            var follower = anchorGo.AddComponent<SplineFollower>();
            var anchorFollower = anchorGo.AddComponent<FormationAnchorFollower>();

            anchorFollower.Initialize(spline, squad.speed, squad.startPercent, squad.wrapMode, squad.endAction, squad.applyDirectionRotation);
            m_activeAnchors.Add(anchorFollower);

            var slots = squad.formationData.GetOccupiedSlots();
            Vector3 splineOrigin = spline.EvaluatePosition(squad.startPercent);

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                Vector3 spawnPos = splineOrigin + slot.Offset3D;

                BaseEnemy enemy = SpawnEnemyInternal(enemyDef, squad.enemyType, spawnPos);
                if (enemy != null)
                {
                    if (m_invincibleEnemiesForTest)
                    {
                        enemy.IsInvincible = true;
                    }

                    anchorFollower.AttachEnemy(enemy, slot.Offset3D);
                    m_currentWaveEnemies.Add(enemy);
                }
            }

            anchorFollower.OnAnchorFinished += anchor =>
            {
                m_activeAnchors.Remove(anchor);
            };

            OnWaveEnemyCountChanged?.Invoke(GetActiveWaveEnemyCount());
            Log($"Spawned RigidCluster squad '{squad.squadName}' ({slots.Count} enemies)");
        }

        private async UniTask SpawnSequentialTrailSquadAsync(WaveSquadConfig squad, SplineComputer spline, EnemyDefinition enemyDef, CancellationToken ct)
        {
            int rowCount = squad.formationData.row;
            Vector3 splineStartPos = spline.EvaluatePosition(squad.startPercent);

            for (int r = 0; r < rowCount; r++)
            {
                if (ct.IsCancellationRequested) return;

                var rowSlots = squad.formationData.GetOccupiedSlotsInRow(r);
                for (int i = 0; i < rowSlots.Count; i++)
                {
                    var slot = rowSlots[i];
                    Vector3 spawnPos = splineStartPos + new Vector3(slot.offset.x, 0f, 0f);

                    BaseEnemy enemy = SpawnEnemyInternal(enemyDef, squad.enemyType, spawnPos);
                    if (enemy != null)
                    {
                        if (m_invincibleEnemiesForTest)
                        {
                            enemy.IsInvincible = true;
                        }

                        if (!enemy.TryGetComponent<EnemySplineFollower>(out var splineFollower))
                        {
                            splineFollower = enemy.gameObject.AddComponent<EnemySplineFollower>();
                        }

                        splineFollower.ConfigureAndStart(
                            spline,
                            squad.speed,
                            slot.offset.x,
                            squad.startPercent,
                            squad.wrapMode,
                            squad.endAction,
                            squad.applyDirectionRotation
                        );

                        m_currentWaveEnemies.Add(enemy);
                    }
                }

                OnWaveEnemyCountChanged?.Invoke(GetActiveWaveEnemyCount());

                if (r < rowCount - 1 && squad.rowDelay > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(squad.rowDelay), cancellationToken: ct);
                }
            }

            Log($"Spawned SequentialTrail squad '{squad.squadName}' ({squad.formationData.OccupiedCount} enemies)");
        }

        private BaseEnemy SpawnEnemyInternal(EnemyDefinition enemyDef, EnemyType fallbackType, Vector3 position)
        {
            if (SpawnController.Instance == null)
            {
                Debug.LogError("[WaveController] SpawnController.Instance null!", this);
                return null;
            }

            if (enemyDef != null)
            {
                return SpawnController.Instance.SpawnEnemy(enemyDef, position);
            }
            return SpawnController.Instance.SpawnEnemy(fallbackType, position);
        }

        private void HandleEnemyKilled(BaseEnemy enemy)
        {
            if (m_currentWaveEnemies.Remove(enemy))
            {
                OnWaveEnemyCountChanged?.Invoke(GetActiveWaveEnemyCount());
            }
        }

        private int GetActiveWaveEnemyCount()
        {
            for (int i = m_currentWaveEnemies.Count - 1; i >= 0; i--)
            {
                if (m_currentWaveEnemies[i] == null || !m_currentWaveEnemies[i].gameObject.activeSelf || m_currentWaveEnemies[i].IsDead)
                {
                    m_currentWaveEnemies.RemoveAt(i);
                }
            }
            return m_currentWaveEnemies.Count;
        }

        /// <summary>
        /// Dọn dẹp quái và anchors của wave hiện tại.
        /// TUYỆT ĐỐI KHÔNG HỦY SPLINE - Spline là đường ray cố định dùng xuyên suốt.
        /// </summary>
        private void CleanupCurrentWave()
        {
            for (int i = m_activeAnchors.Count - 1; i >= 0; i--)
            {
                if (m_activeAnchors[i] != null)
                {
                    m_activeAnchors[i].DespawnAllMembers();
                    Destroy(m_activeAnchors[i].gameObject);
                }
            }
            m_activeAnchors.Clear();
            m_currentWaveEnemies.Clear();
        }

        /// <summary>
        /// Xóa sạch các Spline instance khi kết thúc game hoặc chuyển scene.
        /// </summary>
        public void ClearSplineInstances()
        {
            if (m_splinesRoot != null)
            {
                Destroy(m_splinesRoot.gameObject);
                m_splinesRoot = null;
            }
            m_splineInstances.Clear();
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
