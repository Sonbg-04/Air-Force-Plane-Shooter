using System.IO;
using Dreamteck.Splines;
using UnityEditor;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    /// <summary>
    /// Tool hỗ trợ tạo prefab_spline: vẽ khung nhìn thực tế của camera (Perspective) cắt mặt phẳng enemy (y = planeY)
    /// lên Scene View. Point của spline được chỉnh bằng editor Dreamteck có sẵn, tool chỉ hiển thị khung + thông tin + lưu prefab.
    /// </summary>
    public class SplineCameraDesignerWindow : EditorWindow
    {
        private const string DefaultFolder = "Assets/Sonn/Air_Force_Plane_Shooter/Prefabs/Other/Test/Spline";
        private const int SampleCount = 240;

        private static readonly string[] AspectNames =
        {
            "Camera hiện tại", "9:16", "9:18", "9:19.5", "9:20", "3:4", "16:9", "20:9", "4:3"
        };
        private static readonly float[] AspectValues =
        {
            0f, 9f / 16f, 9f / 18f, 9f / 19.5f, 9f / 20f, 3f / 4f, 16f / 9f, 20f / 9f, 4f / 3f
        };

        // --- Settings ---
        [SerializeField] private Camera m_camera;
        [SerializeField] private float m_planeY = 0f;
        [SerializeField] private int m_aspectIndex = 0;
        [SerializeField] private int m_compareAspectIndex = -1;   // -1 = không so sánh
        [SerializeField, Range(0f, 1f)] private float m_margin = 0.25f;
        [SerializeField] private bool m_showFrame = true;
        [SerializeField] private bool m_showMargin = true;
        [SerializeField] private bool m_colorSpline = true;
        [SerializeField] private bool m_fillOutside = true;
        [SerializeField] private float m_previewSpeed = 8f;
        [SerializeField, Range(0f, 1f)] private float m_previewPercent = 0f;
        [SerializeField] private string m_saveName = "Spline_New";
        [SerializeField] private string m_saveFolder = DefaultFolder;
        [SerializeField] private bool m_overwrite = false;

        private SplineComputer m_spline;
        private Vector2 m_scroll;

        // cache thông tin phân tích
        private float m_length;
        private float m_timeInside;
        private float m_enterPercent = -1f;
        private float m_exitPercent = -1f;
        private bool m_anyInside;

        [MenuItem("Tools/Sonn/Wave System/Spline Camera Designer")]
        public static void Open()
        {
            var w = GetWindow<SplineCameraDesignerWindow>("Spline Camera Designer");
            w.minSize = new Vector2(320, 480);
            w.Show();
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            Selection.selectionChanged += OnSelectionChanged;
            OnSelectionChanged();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            Selection.selectionChanged -= OnSelectionChanged;
        }

        private void OnSelectionChanged()
        {
            if (Selection.activeGameObject != null &&
                Selection.activeGameObject.TryGetComponent(out SplineComputer sc))
            {
                m_spline = sc;
                if (!string.IsNullOrEmpty(sc.gameObject.name) && sc.gameObject.scene.IsValid())
                {
                    m_saveName = sc.gameObject.name.Replace("(Clone)", "").Trim();
                }
            }
            Repaint();
            SceneView.RepaintAll();
        }

        // ------------------------------------------------------------------ GUI

        private void OnGUI()
        {
            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);
            DrawCameraSection();
            EditorGUILayout.Space(6);
            DrawSplineSection();
            EditorGUILayout.Space(6);
            DrawInfoSection();
            EditorGUILayout.Space(6);
            DrawSaveSection();
            EditorGUILayout.EndScrollView();
        }

        private void DrawCameraSection()
        {
            EditorGUILayout.LabelField("Khung camera", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            m_camera = (Camera)EditorGUILayout.ObjectField(
                new GUIContent("Camera", "Để trống = dùng Camera.main của scene đang mở"),
                m_camera, typeof(Camera), true);
            m_planeY = EditorGUILayout.FloatField(new GUIContent("Plane Y (enemy)", "Cao độ mặt phẳng enemy"), m_planeY);
            m_aspectIndex = EditorGUILayout.Popup("Aspect", m_aspectIndex, AspectNames);
            string[] compareNames = new string[AspectNames.Length];
            compareNames[0] = "Không so sánh";
            for (int i = 1; i < AspectNames.Length; i++) compareNames[i] = AspectNames[i];
            int compareUi = EditorGUILayout.Popup("So sánh với", m_compareAspectIndex + 1, compareNames);
            m_compareAspectIndex = compareUi - 1;
            m_margin = EditorGUILayout.Slider(new GUIContent("Margin ngoài màn", "Mở rộng khung theo tỉ lệ viewport để thấy vùng spawn ngoài màn hình"), m_margin, 0f, 1f);
            m_showFrame = EditorGUILayout.Toggle("Hiện khung màn hình", m_showFrame);
            m_showMargin = EditorGUILayout.Toggle("Hiện khung margin", m_showMargin);
            m_fillOutside = EditorGUILayout.Toggle("Tô tối vùng ngoài", m_fillOutside);
            if (EditorGUI.EndChangeCheck())
            {
                Analyze();
                SceneView.RepaintAll();
            }
            Camera cam = GetCamera();
            if (cam == null)
            {
                EditorGUILayout.HelpBox("Không tìm thấy camera. Mở scene Gameplay có Camera (tag MainCamera) hoặc kéo camera vào ô trên.", MessageType.Warning);
            }
            else if (cam.orthographic)
            {
                EditorGUILayout.HelpBox("Camera đang là Orthographic - khung vẫn vẽ được nhưng tool này tối ưu cho Perspective.", MessageType.Info);
            }
        }

        private void DrawSplineSection()
        {
            EditorGUILayout.LabelField("Spline", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            m_spline = (SplineComputer)EditorGUILayout.ObjectField("Spline đang chỉnh", m_spline, typeof(SplineComputer), true);
            if (EditorGUI.EndChangeCheck())
            {
                Analyze();
                SceneView.RepaintAll();
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Tạo Spline mới trong scene", GUILayout.Height(24)))
            {
                CreateNewSpline();
            }
            if (GUILayout.Button("Nạp prefab đã chọn", GUILayout.Height(24)))
            {
                LoadSelectedPrefab();
            }
            EditorGUILayout.EndHorizontal();
            m_colorSpline = EditorGUILayout.Toggle("Tô màu trong/ngoài màn", m_colorSpline);
            EditorGUILayout.HelpBox("Chọn GameObject có SplineComputer rồi chỉnh point bằng editor Dreamteck (Edit mode). Khung camera hiện trên Scene View. Nên nhìn Scene View từ trên xuống (Top, phím giữ Shift+click trục Y).", MessageType.None);
        }

        private void DrawInfoSection()
        {
            EditorGUILayout.LabelField("Thông tin & kiểm tra", EditorStyles.boldLabel);
            if (m_spline == null)
            {
                EditorGUILayout.HelpBox("Chưa chọn spline.", MessageType.None);
                return;
            }
            EditorGUI.BeginChangeCheck();
            m_previewSpeed = Mathf.Max(0.01f, EditorGUILayout.FloatField("Speed thử (m/s)", m_previewSpeed));
            m_previewPercent = EditorGUILayout.Slider("Preview vị trí", m_previewPercent, 0f, 1f);
            if (EditorGUI.EndChangeCheck())
            {
                Analyze();
                SceneView.RepaintAll();
            }
            EditorGUILayout.LabelField("Số point", m_spline.pointCount.ToString());
            EditorGUILayout.LabelField("Chiều dài", $"{m_length:0.0} m");
            EditorGUILayout.LabelField("Thời gian bay tổng", $"{m_length / m_previewSpeed:0.00} s");
            if (m_anyInside)
            {
                EditorGUILayout.LabelField("Vào màn hình tại", $"{m_enterPercent * 100f:0.#} %");
                EditorGUILayout.LabelField("Ra khỏi màn hình tại", $"{m_exitPercent * 100f:0.#} %");
                EditorGUILayout.LabelField("Thời gian trong màn hình", $"{m_timeInside:0.00} s");
            }

            // Validate
            if (m_spline.pointCount < 2)
                EditorGUILayout.HelpBox("Spline cần ít nhất 2 point.", MessageType.Error);
            if (m_spline.isClosed)
                EditorGUILayout.HelpBox("Spline đang bật 'Closed' - enemy sẽ quay đầu về point 1. Bỏ tích nếu muốn đi một chiều.", MessageType.Warning);
            if (m_spline.pointCount >= 2 && !m_anyInside)
                EditorGUILayout.HelpBox("Toàn bộ đường bay nằm NGOÀI khung màn hình.", MessageType.Warning);
            if (HasPointOffPlane())
                EditorGUILayout.HelpBox($"Có point lệch khỏi mặt phẳng y = {m_planeY}.", MessageType.Warning);
            if (m_spline.gameObject.scene.IsValid() && !IsRootIdentity(m_spline.transform))
                EditorGUILayout.HelpBox("Transform root của spline khác (0,0,0)/rotation 0/scale 1 - vị trí point khi chạy game có thể lệch so với lúc thiết kế.", MessageType.Warning);
        }

        private void DrawSaveSection()
        {
            EditorGUILayout.LabelField("Lưu prefab", EditorStyles.boldLabel);
            m_saveName = EditorGUILayout.TextField("Tên prefab", m_saveName);
            EditorGUILayout.BeginHorizontal();
            m_saveFolder = EditorGUILayout.TextField("Thư mục", m_saveFolder);
            if (GUILayout.Button("...", GUILayout.Width(28)))
            {
                string abs = EditorUtility.OpenFolderPanel("Chọn thư mục lưu", Application.dataPath, "");
                if (!string.IsNullOrEmpty(abs))
                {
                    string proj = Path.GetFullPath(Directory.GetCurrentDirectory()).Replace('\\', '/');
                    abs = abs.Replace('\\', '/');
                    if (abs.StartsWith(proj))
                        m_saveFolder = abs.Substring(proj.Length).TrimStart('/');
                    else
                        EditorUtility.DisplayDialog("Thư mục không hợp lệ", "Phải chọn thư mục nằm trong project.", "OK");
                }
            }
            if (GUILayout.Button("Mặc định", GUILayout.Width(64)))
            {
                m_saveFolder = DefaultFolder;
            }
            EditorGUILayout.EndHorizontal();
            m_overwrite = EditorGUILayout.Toggle("Ghi đè nếu trùng tên", m_overwrite);
            using (new EditorGUI.DisabledScope(m_spline == null))
            {
                if (GUILayout.Button("Save as Prefab", GUILayout.Height(30)))
                {
                    SavePrefab();
                }
            }
        }

        // ------------------------------------------------------------------ Actions

        private void CreateNewSpline()
        {
            var go = new GameObject("Spline_New");
            Undo.RegisterCreatedObjectUndo(go, "Create Spline");
            go.transform.position = Vector3.zero;
            var sc = go.AddComponent<SplineComputer>();
            Camera cam = GetCamera();
            float z0 = 12f, z1 = -12f;
            if (TryGetFrame(cam, GetAspect(m_aspectIndex, cam), 0f, out var quad))
            {
                float top = Mathf.Max(quad[2].z, quad[3].z);
                float bottom = Mathf.Min(quad[0].z, quad[1].z);
                z0 = top + 3f;
                z1 = bottom - 3f;
            }
            sc.SetPoints(new[]
            {
                new SplinePoint(new Vector3(0f, m_planeY, z0)),
                new SplinePoint(new Vector3(0f, m_planeY, (z0 + z1) * 0.5f)),
                new SplinePoint(new Vector3(0f, m_planeY, z1)),
            });
            sc.Rebuild();
            m_spline = sc;
            m_saveName = go.name;
            Selection.activeGameObject = go;
            Analyze();
            SceneView.RepaintAll();
        }

        private void LoadSelectedPrefab()
        {
            var obj = Selection.activeObject as GameObject;
            if (obj == null || !EditorUtility.IsPersistent(obj) || !obj.TryGetComponent<SplineComputer>(out _))
            {
                EditorUtility.DisplayDialog("Nạp prefab", "Hãy chọn một prefab (trong Project) có SplineComputer.", "OK");
                return;
            }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(obj);
            Undo.RegisterCreatedObjectUndo(inst, "Load Spline Prefab");
            m_spline = inst.GetComponent<SplineComputer>();
            m_saveName = obj.name;
            m_overwrite = true;
            Selection.activeGameObject = inst;
            Analyze();
            SceneView.RepaintAll();
        }

        private void SavePrefab()
        {
            if (m_spline == null) return;
            if (m_spline.pointCount < 2)
            {
                EditorUtility.DisplayDialog("Lưu prefab", "Spline cần ít nhất 2 point.", "OK");
                return;
            }
            if (string.IsNullOrWhiteSpace(m_saveName))
            {
                EditorUtility.DisplayDialog("Lưu prefab", "Tên prefab đang trống.", "OK");
                return;
            }
            string folder = m_saveFolder.Replace('\\', '/').TrimEnd('/');
            EnsureFolder(folder);
            string path = $"{folder}/{m_saveName.Trim()}.prefab";
            if (!m_overwrite && File.Exists(path))
            {
                path = AssetDatabase.GenerateUniqueAssetPath(path);
            }
            GameObject go = m_spline.gameObject;
            GameObject saved = PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.UserAction);
            if (saved != null)
            {
                AssetDatabase.SaveAssets();
                EditorGUIUtility.PingObject(saved);
                Debug.Log($"[SplineCameraDesigner] Đã lưu prefab: {path}", saved);
            }
            else
            {
                Debug.LogError($"[SplineCameraDesigner] Lưu prefab thất bại: {path}");
            }
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        // ------------------------------------------------------------------ Frame math

        private Camera GetCamera()
        {
            return m_camera != null ? m_camera : Camera.main;
        }

        private static float GetAspect(int index, Camera cam)
        {
            if (index <= 0 || index >= AspectValues.Length)
            {
                return cam != null ? cam.aspect : 16f / 9f;
            }
            return AspectValues[index];
        }

        /// <summary>
        /// Tính 4 góc (BL, BR, TR, TL) của khung nhìn camera cắt mặt phẳng y = planeY.
        /// ext mở rộng khung theo tỉ lệ viewport (0.25 = mỗi bên thêm 25%).
        /// </summary>
        private bool TryGetFrame(Camera cam, float aspect, float ext, out Vector3[] quad)
        {
            quad = new Vector3[4];
            if (cam == null)
            {
                return false;
            }
            Transform t = cam.transform;
            Vector3 origin = t.position;
            float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);

            float lo = -ext;
            float hi = 1f + ext;
            Vector2[] uv = { new(lo, lo), new(hi, lo), new(hi, hi), new(lo, hi) };

            for (int i = 0; i < 4; i++)
            {
                Vector3 dir;
                if (cam.orthographic)
                {
                    float h = cam.orthographicSize;
                    float w = h * aspect;
                    origin = t.position + t.right * ((uv[i].x * 2f - 1f) * w) + t.up * ((uv[i].y * 2f - 1f) * h);
                    dir = t.forward;
                }
                else
                {
                    dir = t.forward
                          + t.right * ((uv[i].x * 2f - 1f) * tan * aspect)
                          + t.up * ((uv[i].y * 2f - 1f) * tan);
                }
                if (Mathf.Abs(dir.y) < 1e-5f) return false;
                float dist = (m_planeY - origin.y) / dir.y;
                if (dist <= 0f) return false;
                quad[i] = origin + dir * dist;
                quad[i].y = m_planeY;
            }
            return true;
        }

        private static bool PointInQuadXZ(Vector3 p, Vector3[] q)
        {
            // quad lồi, thứ tự BL, BR, TR, TL (ngược chiều kim đồng hồ nhìn từ trên xuống ở trục X-Z)
            int sign = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = q[i];
                Vector3 b = q[(i + 1) % 4];
                float cross = (b.x - a.x) * (p.z - a.z) - (b.z - a.z) * (p.x - a.x);
                if (Mathf.Abs(cross) < 1e-6f) continue;
                int s = cross > 0 ? 1 : -1;
                if (sign == 0) sign = s;
                else if (sign != s) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ Analyze

        private void Analyze()
        {
            m_length = 0f;
            m_timeInside = 0f;
            m_enterPercent = -1f;
            m_exitPercent = -1f;
            m_anyInside = false;
            if (m_spline == null || m_spline.pointCount < 2)
            {
                return;
            }
            m_length = m_spline.CalculateLength();
            Camera cam = GetCamera();
            if (!TryGetFrame(cam, GetAspect(m_aspectIndex, cam), 0f, out var quad))
            {
                return;
            }
            int insideSamples = 0;
            for (int i = 0; i <= SampleCount; i++)
            {
                float pct = i / (float)SampleCount;
                Vector3 p = m_spline.EvaluatePosition(pct);
                if (PointInQuadXZ(p, quad))
                {
                    insideSamples++;
                    if (!m_anyInside)
                    {
                        m_anyInside = true;
                        m_enterPercent = pct;
                    }
                    m_exitPercent = pct;
                }
            }

            // sample cách đều theo percent -> xấp xỉ thời gian theo tỉ lệ
            float insideRatio = insideSamples / (float)(SampleCount + 1);
            m_timeInside = m_length * insideRatio / m_previewSpeed;
        }

        private bool HasPointOffPlane()
        {
            if (m_spline == null) return false;
            for (int i = 0; i < m_spline.pointCount; i++)
            {
                if (Mathf.Abs(m_spline.GetPoint(i).position.y - m_planeY) > 0.01f) return true;
            }
            return false;
        }

        private static bool IsRootIdentity(Transform t)
        {
            return t.position == Vector3.zero && t.rotation == Quaternion.identity && t.lossyScale == Vector3.one;
        }

        // ------------------------------------------------------------------ Scene View

        private void OnSceneGUI(SceneView sv)
        {
            Camera cam = GetCamera();
            if (cam == null)
            {
                return;
            }
            float aspect = GetAspect(m_aspectIndex, cam);
            bool hasFrame = TryGetFrame(cam, aspect, 0f, out var quad);
            if (!hasFrame)
            {
                Handles.BeginGUI();
                GUI.Label(new Rect(10, 10, 420, 20), "Camera không nhìn xuống mặt phẳng y = " + m_planeY + ".");
                Handles.EndGUI();
                return;
            }

            // Vùng ngoài (tối)
            if (m_showMargin && TryGetFrame(cam, aspect, m_margin, out var outer))
            {
                if (m_fillOutside)
                {
                    Handles.color = new Color(0f, 0f, 0f, 0.18f);
                    Handles.DrawAAConvexPolygon(outer);
                }
                Handles.color = new Color(1f, 0.6f, 0.1f, 0.9f);
                DrawDashedQuad(outer);
            }

            // Khung màn hình thật
            if (m_showFrame)
            {
                if (m_fillOutside)
                {
                    Handles.color = new Color(0.2f, 1f, 0.4f, 0.10f);
                    Handles.DrawAAConvexPolygon(quad);
                }
                Handles.color = new Color(0.2f, 1f, 0.4f, 1f);
                Handles.DrawAAPolyLine(4f, quad[0], quad[1], quad[2], quad[3], quad[0]);
                Handles.Label(quad[3], $"  Screen {AspectNames[m_aspectIndex]} (aspect {aspect:0.00})", EditorStyles.boldLabel);
                DrawCenterLines(quad);
            }

            // So sánh aspect khác
            if (m_compareAspectIndex > 0)
            {
                float a2 = GetAspect(m_compareAspectIndex, cam);
                if (TryGetFrame(cam, a2, 0f, out var q2))
                {
                    Handles.color = new Color(0.3f, 0.7f, 1f, 1f);
                    Handles.DrawAAPolyLine(3f, q2[0], q2[1], q2[2], q2[3], q2[0]);
                    Handles.Label(q2[2], $"  {AspectNames[m_compareAspectIndex]}");
                }
            }

            // Spline tô màu
            if (m_spline != null && m_spline.pointCount >= 2)
            {
                DrawSplineColored(quad);
                DrawPreviewMarker();
            }
        }

        private void DrawSplineColored(Vector3[] quad)
        {
            if (!m_colorSpline) return;

            Vector3 prev = m_spline.EvaluatePosition(0.0);
            bool prevInside = PointInQuadXZ(prev, quad);
            for (int i = 1; i <= SampleCount; i++)
            {
                Vector3 p = m_spline.EvaluatePosition(i / (double)SampleCount);
                bool inside = PointInQuadXZ(p, quad);
                Handles.color = (inside || prevInside) ? new Color(0.1f, 1f, 0.3f) : new Color(1f, 0.25f, 0.2f);
                Handles.DrawAAPolyLine(5f, prev, p);
                prev = p;
                prevInside = inside;
            }

            // đánh dấu điểm đầu / cuối
            Vector3 start = m_spline.EvaluatePosition(0.0);
            Vector3 end = m_spline.EvaluatePosition(1.0);
            Handles.color = Color.white;
            Handles.DrawSolidDisc(start, Vector3.up, 0.35f);
            Handles.Label(start + Vector3.forward * 0.6f, "START");
            Handles.DrawWireDisc(end, Vector3.up, 0.45f);
            Handles.Label(end + Vector3.forward * 0.6f, "END");

            if (m_anyInside)
            {
                Vector3 pin = m_spline.EvaluatePosition(m_enterPercent);
                Vector3 pout = m_spline.EvaluatePosition(m_exitPercent);
                Handles.color = Color.yellow;
                Handles.DrawSolidDisc(pin, Vector3.up, 0.25f);
                Handles.Label(pin + Vector3.right * 0.5f, $"IN {m_enterPercent * 100f:0}%");
                Handles.DrawSolidDisc(pout, Vector3.up, 0.25f);
                Handles.Label(pout + Vector3.right * 0.5f, $"OUT {m_exitPercent * 100f:0}%");
            }
        }

        private void DrawPreviewMarker()
        {
            Vector3 p = m_spline.EvaluatePosition(m_previewPercent);
            Handles.color = Color.cyan;
            Handles.DrawSolidDisc(p, Vector3.up, 0.5f);
            float time = m_previewPercent * m_length / m_previewSpeed;
            Handles.Label(p + Vector3.forward * 0.8f, $"{m_previewPercent * 100f:0}%  t={time:0.00}s");
        }

        private static void DrawDashedQuad(Vector3[] q)
        {
            for (int i = 0; i < 4; i++)
            {
                Handles.DrawDottedLine(q[i], q[(i + 1) % 4], 6f);
            }
        }

        private static void DrawCenterLines(Vector3[] q)
        {
            Handles.color = new Color(1f, 1f, 1f, 0.25f);
            Handles.DrawDottedLine((q[0] + q[3]) * 0.5f, (q[1] + q[2]) * 0.5f, 4f);
            Handles.DrawDottedLine((q[0] + q[1]) * 0.5f, (q[3] + q[2]) * 0.5f, 4f);
        }
    }
}
