using System;
using System.Collections.Generic;
using Dreamteck.Splines;
using UnityEditor;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    /// <summary>
    /// Công cụ test nhanh đội hình chạy trong Edit Mode (không cần Play, không cần SpawnController / pool).
    /// Đầu vào: Camera, FormationData, prefab Spline, chế độ movement (RigidCluster / EntryAndHold) hoặc cả WaveData.
    /// Đầu ra: nút "Test" -> đội hình chạy trên Scene View / Game View, vẽ khung camera + quỹ đạo spline.
    /// </summary>
    public class WaveFormationTestWindow : EditorWindow
    {
        private enum InputSource
        {
            SingleSquad,
            WaveData,
        }

        private enum ModeOverride
        {
            UseConfig,
            RigidCluster,
            EntryAndHold,
        }

        // ---------- Input ----------
        [SerializeField] private Camera m_camera;
        [SerializeField] private float m_planeY = 0f;
        [SerializeField] private InputSource m_source = InputSource.SingleSquad;
        [SerializeField] private WaveSquadConfig m_squad = new();
        [SerializeField] private WaveData m_waveData;
        [SerializeField] private ModeOverride m_modeOverride = ModeOverride.UseConfig;
        [SerializeField] private float m_timeScale = 1f;
        [SerializeField] private bool m_drawCameraFrame = true;
        [SerializeField] private bool m_drawSplines = true;
        [SerializeField] private bool m_autoRestartWhenDone = false;

        // ---------- Runtime ----------
        private sealed class Actor
        {
            public Transform tf;
            public Vector3 localOffset;   // Rigid
            public Vector3 target;        // Entry
            public float delay;           // Entry
            public bool active;           // Entry (đã xuất hiện chưa)
        }

        private sealed class SquadSim
        {
            public WaveSquadConfig cfg;
            public FormationMovementMode mode;
            public SplineComputer spline;
            public GameObject splineGO;
            public readonly List<Actor> actors = new();
            public float startDelay;
            // Rigid
            public double percent;
            public int dir = 1;
            public bool stopped;
            public float length;
            public Vector3 anchorPos;
        }

        private readonly List<SquadSim> m_sims = new();
        private GameObject m_root;
        private bool m_running;
        private bool m_paused;
        private float m_elapsed;
        private double m_lastTime;
        private Vector2 m_scroll;

        [MenuItem("Tools/Sonn/Wave System/Wave Formation Test")]
        public static void Open()
        {
            var w = GetWindow<WaveFormationTestWindow>("Wave Formation Test");
            w.minSize = new Vector2(360, 480);
            w.Show();
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            AssemblyReloadEvents.beforeAssemblyReload += StopTest;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            AssemblyReloadEvents.beforeAssemblyReload -= StopTest;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            StopTest();
        }

        private void OnPlayModeChanged(PlayModeStateChange _)
        {
            StopTest();
        }

        // =====================================================================
        // GUI
        // =====================================================================
        private void OnGUI()
        {
            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);
            var so = new SerializedObject(this);
            so.Update();

            EditorGUILayout.LabelField("Camera", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(so.FindProperty(nameof(m_camera)), new GUIContent("Camera", "Để trống = Camera.main"));
            EditorGUILayout.PropertyField(so.FindProperty(nameof(m_planeY)), new GUIContent("Plane Y", "Cao độ mặt phẳng enemy để vẽ khung camera"));
            EditorGUILayout.PropertyField(so.FindProperty(nameof(m_drawCameraFrame)));
            EditorGUILayout.PropertyField(so.FindProperty(nameof(m_drawSplines)));
            if (GUILayout.Button("Align Scene View to Camera (Top-down)"))
            {
                AlignSceneView();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Dữ liệu test", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(so.FindProperty(nameof(m_source)), new GUIContent("Nguồn"));
            if (m_source == InputSource.SingleSquad)
            {
                EditorGUILayout.PropertyField(so.FindProperty(nameof(m_squad)), new GUIContent("Squad"), true);
            }
            else
            {
                EditorGUILayout.PropertyField(so.FindProperty(nameof(m_waveData)), new GUIContent("Wave Data"));
            }
            EditorGUILayout.PropertyField(so.FindProperty(nameof(m_modeOverride)), new GUIContent("Movement Mode", "UseConfig = lấy theo squad; hoặc ép 1 trong 2 chế độ để so sánh"));
            EditorGUILayout.PropertyField(so.FindProperty(nameof(m_timeScale)));
            EditorGUILayout.PropertyField(so.FindProperty(nameof(m_autoRestartWhenDone)), new GUIContent("Tự chạy lại khi xong (EntryAndHold)"));
            so.ApplyModifiedProperties();
            m_timeScale = Mathf.Max(0.05f, m_timeScale);

            EditorGUILayout.Space();
            DrawButtons();

            if (m_running)
            {
                EditorGUILayout.HelpBox($"Time: {m_elapsed:0.00}s" + (m_paused ? "  (Paused)" : ""), MessageType.None);
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawButtons()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.backgroundColor = new Color(0.5f, 1f, 0.5f);
                if (GUILayout.Button(m_running ? "▶ Test lại" : "▶ Test", GUILayout.Height(34)))
                {
                    StartTest();
                }
                GUI.backgroundColor = Color.white;
                using (new EditorGUI.DisabledScope(!m_running))
                {
                    if (GUILayout.Button(m_paused ? "Resume" : "Pause", GUILayout.Height(34)))
                    {
                        m_paused = !m_paused;
                        m_lastTime = EditorApplication.timeSinceStartup;
                    }
                    GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
                    if (GUILayout.Button("■ Stop", GUILayout.Height(34)))
                    {
                        StopTest();
                    }
                    GUI.backgroundColor = Color.white;
                }
            }
        }

        // =====================================================================
        // Test control
        // =====================================================================
        private void StartTest()
        {
            StopTest();

            List<WaveSquadConfig> squads = new();
            if (m_source == InputSource.SingleSquad)
            {
                squads.Add(m_squad);
            }
            else if (m_waveData != null && m_waveData.squads != null)
            {
                squads.AddRange(m_waveData.squads);
            }

            if (squads.Count == 0)
            {
                EditorUtility.DisplayDialog("Wave Formation Test", "Chưa có squad nào để test.", "OK");
                return;
            }

            m_root = new GameObject("__WaveFormationTest") { hideFlags = HideFlags.HideAndDontSave };

            foreach (var cfg in squads)
            {
                if (cfg == null) continue;
                if (cfg.formationData == null)
                {
                    Debug.LogWarning($"[WaveTest] Squad '{cfg.squadName}' thiếu FormationData.");
                    continue;
                }
                if (cfg.splinePrefab == null)
                {
                    Debug.LogWarning($"[WaveTest] Squad '{cfg.squadName}' thiếu Spline prefab.");
                    continue;
                }
                BuildSquad(cfg);
            }

            if (m_sims.Count == 0)
            {
                StopTest();
                return;
            }

            m_running = true;
            m_paused = false;
            m_elapsed = 0f;
            m_lastTime = EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            AlignSceneViewIfNoCamera();
            ApplyFrame(0f, true);
            SceneView.RepaintAll();
        }

        private void StopTest()
        {
            EditorApplication.update -= Tick;
            m_running = false;
            m_sims.Clear();
            if (m_root != null)
            {
                DestroyImmediate(m_root);
                m_root = null;
            }
            SceneView.RepaintAll();
            Repaint();
        }

        private void BuildSquad(WaveSquadConfig cfg)
        {
            var sim = new SquadSim
            {
                cfg = cfg,
                startDelay = Mathf.Max(0f, cfg.delayBeforeSpawn),
                mode = m_modeOverride switch
                {
                    ModeOverride.RigidCluster => FormationMovementMode.RigidCluster,
                    ModeOverride.EntryAndHold => FormationMovementMode.EntryAndHold,
                    _ => cfg.movementMode,
                },
            };

            var splineGO = (GameObject)PrefabUtility.InstantiatePrefab(cfg.splinePrefab.gameObject);
            splineGO.name = $"Spline_{cfg.squadName}";
            splineGO.transform.SetParent(m_root.transform, true);
            sim.splineGO = splineGO;
            sim.spline = splineGO.GetComponent<SplineComputer>();
            sim.spline.RebuildImmediate();
            sim.length = sim.spline.CalculateLength();

            FormationData formation = cfg.formationData;
            var slots = formation.GetOccupiedSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                var actor = new Actor { localOffset = slot.Offset3D };
                actor.tf = CreateEnemyVisual(formation, cfg, $"{cfg.squadName}_{slot.row}_{slot.col}");

                if (sim.mode == FormationMovementMode.EntryAndHold)
                {
                    SlotEntry entry = formation.GetEntry(slot.row, slot.col);
                    int count = sim.spline.pointCount;
                    if (count == 0)
                    {
                        DestroyImmediate(actor.tf.gameObject);
                        continue;
                    }
                    int idx = Mathf.Clamp(entry.splinePointIndex, 0, count - 1);
                    actor.target = sim.spline.GetPoint(idx).position + Vector3.up * cfg.yOffset;
                    actor.delay = entry.spawnDelay;
                    actor.tf.position = actor.target + entry.SideDirection * formation.entryDistance;
                    actor.tf.gameObject.SetActive(false);
                }
                else
                {
                    actor.tf.gameObject.SetActive(false);
                }
                sim.actors.Add(actor);
            }

            if (sim.mode == FormationMovementMode.RigidCluster)
            {
                sim.percent = Mathf.Clamp01((float)cfg.startPercent);
                sim.anchorPos = sim.spline.Evaluate(sim.percent).position + Vector3.up * cfg.yOffset;
            }
            m_sims.Add(sim);
        }

        private Transform CreateEnemyVisual(FormationData formation, WaveSquadConfig cfg, string objName)
        {
            GameObject go;
            if (formation.previewPrefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(formation.previewPrefab);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var col = go.GetComponent<Collider>();
                if (col != null) DestroyImmediate(col);
                go.transform.localScale = Vector3.one * 1.2f;
            }
            go.name = objName;
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(m_root.transform, false);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            return go.transform;
        }

        // =====================================================================
        // Simulation
        // =====================================================================
        private void Tick()
        {
            if (!m_running)
            {
                return;
            }
            double now = EditorApplication.timeSinceStartup;
            float dt = (float)(now - m_lastTime);
            m_lastTime = now;
            if (m_paused)
            {
                return;
            }
            dt = Mathf.Min(dt, 0.1f) * m_timeScale;
            m_elapsed += dt;
            ApplyFrame(dt, false);
            SceneView.RepaintAll();
            Repaint();
        }

        private void ApplyFrame(float dt, bool init)
        {
            bool allDone = true;
            foreach (var sim in m_sims)
            {
                if (sim.spline == null)
                {
                    continue;
                }
                float localT = m_elapsed - sim.startDelay;
                if (localT < 0f)
                {
                    allDone = false;
                    continue;
                }
                if (sim.mode == FormationMovementMode.RigidCluster)
                {
                    StepRigid(sim, init ? 0f : dt);
                    allDone &= sim.stopped;
                }
                else
                {
                    allDone &= StepEntry(sim, localT, init ? 0f : dt);
                }
            }

            if (allDone && m_autoRestartWhenDone && !init)
            {
                StartTest();
            }
        }

        private void StepRigid(SquadSim sim, float dt)
        {
            WaveSquadConfig cfg = sim.cfg;
            if (!sim.stopped && dt > 0f)
            {
                float dist = Mathf.Max(0.1f, cfg.speed) * dt;
                float moved;
                double p = sim.spline.Travel(sim.percent, dist, out moved, sim.dir > 0 ? Spline.Direction.Forward : Spline.Direction.Backward);
                sim.percent = p;
                bool reachedEnd = moved < dist - 1e-4f;
                if (sim.spline.isClosed && cfg.wrapMode == SplineFollower.Wrap.Loop)
                {
                    reachedEnd = false;
                }
                if (reachedEnd)
                {
                    HandleRigidEnd(sim);
                }
            }

            sim.anchorPos = sim.spline.Evaluate(sim.percent).position + Vector3.up * cfg.yOffset;
            foreach (var a in sim.actors)
            {
                a.tf.gameObject.SetActive(true);
                a.tf.position = sim.anchorPos + a.localOffset;
            }
        }

        private static void HandleRigidEnd(SquadSim sim)
        {
            WaveSquadConfig cfg = sim.cfg;
            switch (cfg.wrapMode)
            {
                case SplineFollower.Wrap.Loop:
                    sim.percent = sim.dir > 0 ? 0.0 : 1.0;
                    return;
                case SplineFollower.Wrap.PingPong:
                    sim.dir = -sim.dir;
                    return;
            }

            // Wrap.Default: quyết định theo endAction (giống FormationAnchorFollower với quái còn sống)
            if (cfg.endAction == WaveEndAction.Despawn)
            {
                sim.percent = Mathf.Clamp01((float)cfg.startPercent);
            }
            else
            {
                sim.stopped = true;
            }
        }

        /// <returns>true nếu mọi enemy đã tới đích.</returns>
        private bool StepEntry(SquadSim sim, float localT, float dt)
        {
            WaveSquadConfig cfg = sim.cfg;
            bool done = true;
            foreach (var a in sim.actors)
            {
                if (!a.active)
                {
                    if (localT >= a.delay)
                    {
                        a.active = true;
                        a.tf.gameObject.SetActive(true);
                    }
                    else
                    {
                        done = false;
                        continue;
                    }
                }
                Vector3 pos = Vector3.MoveTowards(a.tf.position, a.target, Mathf.Max(0.1f, cfg.speed) * dt);
                a.tf.position = pos;
                if ((pos - a.target).sqrMagnitude > 0.0001f)
                {
                    done = false;
                }
            }
            return done;
        }

        // =====================================================================
        // Scene view
        // =====================================================================
        private Camera GetCamera()
        {
            return m_camera != null ? m_camera : Camera.main;
        }

        private void AlignSceneView()
        {
            Camera cam = GetCamera();
            var sv = SceneView.lastActiveSceneView;
            if (cam == null || sv == null)
            {
                return;
            }
            if (TryGetFrame(cam, out var corners))
            {
                Vector3 center = (corners[0] + corners[2]) * 0.5f;
                float size = Mathf.Max(Vector3.Distance(corners[0], corners[1]), Vector3.Distance(corners[1], corners[2])) * 0.6f;
                sv.in2DMode = false;
                sv.LookAt(center, Quaternion.Euler(90f, 0f, 0f), size, true);
            }
        }

        private void AlignSceneViewIfNoCamera()
        {
            if (GetCamera() == null)
            {
                return;
            }
            AlignSceneView();
        }

        private bool TryGetFrame(Camera cam, out Vector3[] corners)
        {
            corners = new Vector3[4];
            var plane = new Plane(Vector3.up, new Vector3(0f, m_planeY, 0f));
            Vector2[] vp = { new(0, 0), new(0, 1), new(1, 1), new(1, 0) };
            for (int i = 0; i < 4; i++)
            {
                Ray r = cam.ViewportPointToRay(vp[i]);
                if (!plane.Raycast(r, out float d))
                {
                    return false;
                }
                corners[i] = r.GetPoint(d);
            }
            return true;
        }

        private void OnSceneGUI(SceneView sv)
        {
            if (m_drawCameraFrame)
            {
                Camera cam = GetCamera();
                if (cam != null && TryGetFrame(cam, out var c))
                {
                    Handles.color = Color.yellow;
                    Handles.DrawAAPolyLine(3f, c[0], c[1], c[2], c[3], c[0]);
                }
            }

            if (!m_running || !m_drawSplines)
            {
                return;
            }

            foreach (var sim in m_sims)
            {
                if (sim.spline == null)
                {
                    continue;
                }
                var samples = new SplineSample[64];
                for (int i = 0; i < samples.Length; i++)
                {
                    samples[i] = sim.spline.Evaluate(i / (double)(samples.Length - 1));
                }
                Handles.color = sim.mode == FormationMovementMode.RigidCluster ? Color.cyan : Color.magenta;
                for (int i = 1; i < samples.Length; i++)
                {
                    Handles.DrawLine(samples[i - 1].position, samples[i].position);
                }
                if (sim.mode == FormationMovementMode.EntryAndHold)
                {
                    for (int i = 0; i < sim.spline.pointCount; i++)
                    {
                        Vector3 p = sim.spline.GetPoint(i).position;
                        Handles.DrawWireDisc(p, Vector3.up, 0.5f);
                        Handles.Label(p + Vector3.up * 0.5f, i.ToString());
                    }
                }
                Handles.Label(sim.splineGO.transform.position + Vector3.up, $"{sim.cfg.squadName} [{sim.mode}]");
            }
        }
    }
}
