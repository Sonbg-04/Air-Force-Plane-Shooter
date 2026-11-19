using UnityEditor;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    [CustomEditor(typeof(FormationData))]
    public class FormationDataEditor : Editor
    {
        private SerializedProperty m_row;
        private SerializedProperty m_col;
        private SerializedProperty m_spacing;
        private SerializedProperty m_showPreview;
        private SerializedProperty m_previewPrefab;
        private SerializedProperty m_matrix;
        private SerializedProperty m_useEntryAndHold;
        private SerializedProperty m_entries;
        private SerializedProperty m_entryDistance;

        private int m_previousRows;
        private int m_previousCols;
        private Vector2 m_matrixScroll;

        private GUIStyle m_cellStyle;
        private GUIStyle m_activeCellStyle;
        private GUIStyle m_sceneLabelStyle;

        // Scene Preview Settings
        private static bool s_showScenePreview = true;
        private static bool s_showCoordinateLabels = true;
        private static bool s_showBoundingBox = true;
        private static Vector3 s_previewOrigin = Vector3.zero;

        private void OnEnable()
        {
            m_row = serializedObject.FindProperty("row");
            m_col = serializedObject.FindProperty("col");
            m_spacing = serializedObject.FindProperty("spacing");
            m_showPreview = serializedObject.FindProperty("showPreview");
            m_previewPrefab = serializedObject.FindProperty("previewPrefab");
            m_matrix = serializedObject.FindProperty("matrix");
            m_useEntryAndHold = serializedObject.FindProperty("useEntryAndHold");
            m_entries = serializedObject.FindProperty("entries");
            m_entryDistance = serializedObject.FindProperty("entryDistance");
            m_previousRows = Mathf.Max(1, m_row.intValue);
            m_previousCols = Mathf.Max(1, m_col.intValue);
            CreateStyles();
            SceneView.duringSceneGui -= OnDuringSceneGUI;
            SceneView.duringSceneGui += OnDuringSceneGUI;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnDuringSceneGUI;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if (m_cellStyle == null)
            {
                CreateStyles();
            }
            EditorGUILayout.LabelField("Formation Settings", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(m_row, new GUIContent("Rows"));
            EditorGUILayout.PropertyField(m_col, new GUIContent("Columns"));
            EditorGUILayout.PropertyField(m_spacing, new GUIContent("Cell Spacing (X: Ngang, Y: Dọc)"));
            EditorGUILayout.PropertyField(m_showPreview, new GUIContent("Show Preview"));
            if (m_showPreview.boolValue)
            {
                EditorGUILayout.PropertyField(m_previewPrefab, new GUIContent("Preview Prefab (Kéo prefab máy bay vào đây)"));
            }
            bool valuesChanged = EditorGUI.EndChangeCheck();
            m_row.intValue = Mathf.Max(1, m_row.intValue);
            m_col.intValue = Mathf.Max(1, m_col.intValue);
            int rows = m_row.intValue;
            int cols = m_col.intValue;
            if (valuesChanged ||
                rows != m_previousRows ||
                cols != m_previousCols ||
                m_matrix.arraySize != rows * cols)
            {
                ResizeMatrixPreservingCells(rows, cols);
                SceneView.RepaintAll();
            }

            // Bảng thông tin kích thước và cảnh báo chồng chéo + Scene Preview (chỉ hiện khi bật Show Preview)
            if (m_showPreview.boolValue)
            {
                // Đo kích thước máy bay thật từ previewPrefab nếu có
                GameObject prefab = (GameObject)m_previewPrefab.objectReferenceValue;
                Vector3 planeRealSize = GetPrefabRealSize(prefab);

                Vector2 spacingVal = m_spacing.vector2Value;
                float totalWidth = (cols - 1) * spacingVal.x;
                float totalLength = (rows - 1) * spacingVal.y;

                // Bảng thông tin kích thước và cảnh báo chồng chéo
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Phân Tích Kích Thước Thực Tế", EditorStyles.boldLabel);

                if (prefab != null)
                {
                    EditorGUILayout.LabelField($"• Kích thước thật của máy bay ({prefab.name}):", $"Rộng: {planeRealSize.x:F1}m  |  Dài: {planeRealSize.z:F1}m");
                    bool overlapX = spacingVal.x < planeRealSize.x;
                    bool overlapZ = spacingVal.y < planeRealSize.z;
                    if (overlapX || overlapZ)
                    {
                        EditorGUILayout.HelpBox(
                            $"⚠️ CẢNH BÁO CHỒNG CHÉO (RÍU RÍT):\n" +
                            (overlapX ? $"• Spacing X ({spacingVal.x:F1}m) < Chiều rộng máy bay ({planeRealSize.x:F1}m) -> Cần tăng Spacing X tối thiểu {planeRealSize.x:F1}m để không bị chạm cánh!\n" : "") +
                            (overlapZ ? $"• Spacing Y ({spacingVal.y:F1}m) < Chiều dài máy bay ({planeRealSize.z:F1}m) -> Cần tăng Spacing Y tối thiểu {planeRealSize.z:F1}m để không đè đầu/đuôi!" : ""),
                            MessageType.Warning
                        );
                    }
                    else
                    {
                        float gapX = spacingVal.x - planeRealSize.x;
                        float gapZ = spacingVal.y - planeRealSize.z;
                        EditorGUILayout.HelpBox($"✓ Khoảng cách an toàn giữa 2 máy bay: Ngang = {gapX:F1}m, Dọc = {gapZ:F1}m. Khi vào game sẽ hiển thị đẹp và chuẩn xác y như Scene View!", MessageType.Info);
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox("💡 Hãy kéo Prefab máy bay (ví dụ prefab_Enemy) vào ô 'Preview Prefab' ở trên để Editor hiển thị chính xác 100% kích thước thật trên Scene View!", MessageType.Info);
                }
                EditorGUILayout.LabelField($"• Chiều rộng phủ bì cả đội hình: {totalWidth:F1}m");
                EditorGUILayout.LabelField($"• Chiều dài phủ bì cả đội hình: {totalLength:F1}m");
                EditorGUILayout.EndVertical();

                // Bảng điều khiển Scene Preview
                DrawScenePreviewControls(totalWidth, totalLength);
            }

            EditorGUILayout.Space(8);
            DrawMatrixEditor(rows, cols);
            EditorGUILayout.Space(8);
            DrawEntryEditor(rows, cols);
            serializedObject.ApplyModifiedProperties();
            m_previousRows = rows;
            m_previousCols = cols;
        }

        private Vector3 GetPrefabRealSize(GameObject prefab)
        {
            if (prefab == null)
            {
                return new Vector3(50f, 10f, 40f); // Default estimated plane size
            }

            // Ưu tiên đọc từ BoxCollider
            if (prefab.TryGetComponent<BoxCollider>(out var boxCol))
            {
                return Vector3.Scale(boxCol.size, prefab.transform.localScale);
            }

            // Hoặc đọc từ renderers
            var renderers = prefab.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    b.Encapsulate(renderers[i].bounds);
                }
                return b.size;
            }

            return new Vector3(50f, 10f, 40f);
        }

        private void DrawScenePreviewControls(float totalWidth, float totalLength)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Scene View Preview", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            s_showScenePreview = EditorGUILayout.Toggle("Hiển thị trên Scene View", s_showScenePreview);
            if (s_showScenePreview)
            {
                EditorGUI.indentLevel++;
                s_showCoordinateLabels = EditorGUILayout.Toggle("Hiện tọa độ từng ô (X, Z)", s_showCoordinateLabels);
                s_showBoundingBox = EditorGUILayout.Toggle("Hiện khung bao phủ bì", s_showBoundingBox);
                s_previewOrigin = EditorGUILayout.Vector3Field("Tọa độ gốc Preview", s_previewOrigin);
                EditorGUI.indentLevel--;
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Đặt gốc về (0, 0, 0)", GUILayout.Height(22)))
                {
                    s_previewOrigin = Vector3.zero;
                    SceneView.RepaintAll();
                }
                if (GUILayout.Button("Focus Camera vào đội hình", GUILayout.Height(22)))
                {
                    FocusSceneCamera(totalWidth, totalLength);
                }
                EditorGUILayout.EndHorizontal();
            }
            if (EditorGUI.EndChangeCheck())
            {
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndVertical();
        }

        private void FocusSceneCamera(float width, float length)
        {
            if (SceneView.lastActiveSceneView != null)
            {
                Bounds bounds = new(s_previewOrigin, new Vector3(Mathf.Max(width + 40f, 100f), 10f, Mathf.Max(length + 40f, 100f)));
                SceneView.lastActiveSceneView.Frame(bounds, false);
            }
        }

        private void OnDuringSceneGUI(SceneView sceneView)
        {
            if (!s_showScenePreview)
            {
                return;
            }
            var data = (FormationData)target;
            if (data == null || !data.showPreview || data.row <= 0 || data.col <= 0 || data.matrix == null)
            {
                return;
            }
            int rows = data.row;
            int cols = data.col;
            Vector2 spacing = data.spacing;

            // Kích thước thật của máy bay
            Vector3 planeSize = GetPrefabRealSize(data.previewPrefab);

            // Handle di chuyển vị trí gốc Preview
            EditorGUI.BeginChangeCheck();
            Vector3 newOrigin = Handles.PositionHandle(s_previewOrigin, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(data, "Move Formation Preview Origin");
                s_previewOrigin = newOrigin;
                Repaint();
            }

            // Vẽ tâm gốc đội hình
            Handles.color = Color.yellow;
            Handles.DrawWireDisc(s_previewOrigin, Vector3.up, planeSize.x * 0.2f);
            Handles.Label(s_previewOrigin + Vector3.back * (planeSize.z * 0.5f), "★ Formation Center (0, 0)", EditorStyles.boldLabel);

            m_sceneLabelStyle ??= new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.white }
                };
            bool overlapX = spacing.x < planeSize.x;
            bool overlapZ = spacing.y < planeSize.z;
            Color planeColor = (overlapX || overlapZ)
                ? new Color(1f, 0.35f, 0.2f, 0.95f) // Đỏ/Cam cảnh báo nếu đè lên nhau
                : new Color(0.15f, 0.8f, 1f, 0.95f);  // Cyan nếu an toàn

            // Vẽ toàn bộ các ô trong ma trận trên mặt phẳng X-Z theo kích thước thật
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    Vector2 offset = data.GetOffset(r, c);
                    Vector3 worldPos = s_previewOrigin + new Vector3(offset.x, 0f, offset.y);
                    bool isOccupied = data.IsOccupied(r, c);

                    if (isOccupied)
                    {
                        // Vẽ máy bay theo đúng tỷ lệ thật của prefab
                        DrawRealPlaneGizmo(worldPos, planeSize, planeColor);

                        if (s_showCoordinateLabels)
                        {
                            Handles.Label(
                                worldPos + Vector3.forward * (planeSize.z * 0.65f),
                                $"[{r}, {c}]\nX:{offset.x:F1} | Z:{offset.y:F1}",
                                m_sceneLabelStyle
                            );
                        }
                    }
                    else
                    {
                        // Ô trống
                        Handles.color = new Color(1f, 1f, 1f, 0.15f);
                        Handles.DrawWireDisc(worldPos, Vector3.up, planeSize.x * 0.2f);

                        if (s_showCoordinateLabels)
                        {
                            Handles.Label(
                                worldPos + Vector3.forward * (planeSize.z * 0.25f),
                                $"[{r}, {c}]",
                                m_sceneLabelStyle
                            );
                        }
                    }
                }
            }

            // Vẽ khung bao phủ bì (Bounding Box)
            if (s_showBoundingBox && rows > 0 && cols > 0)
            {
                DrawBoundingBox(data, rows, cols, spacing, planeSize);
            }
        }

        private void DrawRealPlaneGizmo(Vector3 center, Vector3 size, Color color)
        {
            Handles.color = color;
            float halfW = size.x * 0.5f;
            float halfL = size.z * 0.5f;

            // Khung bao quanh kích thước máy bay thật
            Vector3 c0 = center + new Vector3(-halfW, 0, -halfL);
            Vector3 c1 = center + new Vector3(halfW, 0, -halfL);
            Vector3 c2 = center + new Vector3(halfW, 0, halfL);
            Vector3 c3 = center + new Vector3(-halfW, 0, halfL);
            Handles.color = new Color(color.r, color.g, color.b, 0.35f);
            Handles.DrawLine(c0, c1);
            Handles.DrawLine(c1, c2);
            Handles.DrawLine(c2, c3);
            Handles.DrawLine(c3, c0);

            // Mô hình máy bay chuẩn tỉ lệ
            Handles.color = color;
            Vector3 nose = center + Vector3.forward * halfL;
            Vector3 wingLeft = center - Vector3.right * halfW - Vector3.forward * (halfL * 0.2f);
            Vector3 wingRight = center + Vector3.right * halfW - Vector3.forward * (halfL * 0.2f);
            Vector3 tailLeft = center - Vector3.right * (halfW * 0.3f) - Vector3.forward * halfL;
            Vector3 tailRight = center + Vector3.right * (halfW * 0.3f) - Vector3.forward * halfL;
            Vector3 bodyCenter = center - Vector3.forward * (halfL * 0.4f);

            Handles.DrawLine(nose, wingLeft);
            Handles.DrawLine(wingLeft, bodyCenter);
            Handles.DrawLine(bodyCenter, wingRight);
            Handles.DrawLine(wingRight, nose);
            Handles.DrawLine(tailLeft, tailRight);
            Handles.DrawLine(bodyCenter, (tailLeft + tailRight) * 0.5f);

            // Mũi tên hướng tiến
            Handles.color = new Color(color.r, color.g, color.b, 0.7f);
            Handles.DrawLine(center, center + Vector3.forward * (halfL * 1.3f));
        }

        private void DrawBoundingBox(FormationData data, int rows, int cols, Vector2 spacing, Vector3 planeSize)
        {
            Vector2 minOffset = data.GetOffset(rows - 1, 0);
            Vector2 maxOffset = data.GetOffset(0, cols - 1);

            float halfW = planeSize.x * 0.5f;
            float halfL = planeSize.z * 0.5f;

            Vector3 cornerBL = s_previewOrigin + new Vector3(minOffset.x - halfW, 0f, minOffset.y - halfL);
            Vector3 cornerBR = s_previewOrigin + new Vector3(maxOffset.x + halfW, 0f, minOffset.y - halfL);
            Vector3 cornerTR = s_previewOrigin + new Vector3(maxOffset.x + halfW, 0f, maxOffset.y + halfL);
            Vector3 cornerTL = s_previewOrigin + new Vector3(minOffset.x - halfW, 0f, maxOffset.y + halfL);

            Handles.color = new Color(1f, 0.85f, 0.2f, 0.6f);
            Handles.DrawLine(cornerBL, cornerBR);
            Handles.DrawLine(cornerBR, cornerTR);
            Handles.DrawLine(cornerTR, cornerTL);
            Handles.DrawLine(cornerTL, cornerBL);

            // Thước đo Spacing X
            if (cols > 1)
            {
                Vector3 p0 = s_previewOrigin + new Vector3(data.GetOffset(0, 0).x, 0f, maxOffset.y + halfL + spacing.y * 0.2f);
                Vector3 p1 = s_previewOrigin + new Vector3(data.GetOffset(0, 1).x, 0f, maxOffset.y + halfL + spacing.y * 0.2f);
                Handles.color = new Color(0.2f, 1f, 0.4f, 0.9f);
                Handles.DrawLine(p0, p1);
                Handles.Label((p0 + p1) * 0.5f + Vector3.forward * 4f, $"Spacing X: {spacing.x:F1}m", m_sceneLabelStyle);
            }

            // Thước đo Spacing Z
            if (rows > 1)
            {
                Vector3 p0 = s_previewOrigin + new Vector3(minOffset.x - halfW - spacing.x * 0.2f, 0f, data.GetOffset(1, 0).y);
                Vector3 p1 = s_previewOrigin + new Vector3(minOffset.x - halfW - spacing.x * 0.2f, 0f, data.GetOffset(0, 0).y);
                Handles.color = new Color(0.2f, 1f, 0.4f, 0.9f);
                Handles.DrawLine(p0, p1);
                Handles.Label((p0 + p1) * 0.5f - Vector3.right * 10f, $"Spacing Z: {spacing.y:F1}m", m_sceneLabelStyle);
            }
        }

        private void ResizeMatrixPreservingCells(int newRows, int newCols)
        {
            int oldRows = Mathf.Max(1, m_previousRows);
            int oldCols = Mathf.Max(1, m_previousCols);
            int[] oldValues = new int[m_matrix.arraySize];
            for (int i = 0; i < m_matrix.arraySize; i++)
            {
                oldValues[i] = m_matrix.GetArrayElementAtIndex(i).intValue;
            }
            int[] newValues = new int[newRows * newCols];
            int copyRows = Mathf.Min(oldRows, newRows);
            int copyCols = Mathf.Min(oldCols, newCols);
            for (int row = 0; row < copyRows; row++)
            {
                for (int col = 0; col < copyCols; col++)
                {
                    int oldIndex = row * oldCols + col;
                    int newIndex = row * newCols + col;
                    if (oldIndex < oldValues.Length)
                    {
                        newValues[newIndex] = oldValues[oldIndex] == 0 ? 0 : 1;
                    }
                }
            }
            m_matrix.arraySize = newValues.Length;
            for (int i = 0; i < newValues.Length; i++)
            {
                m_matrix.GetArrayElementAtIndex(i).intValue = newValues[i];
            }
            ResizeEntriesPreservingCells(oldRows, oldCols, newRows, newCols);
        }

        private void ResizeEntriesPreservingCells(int oldRows, int oldCols, int newRows, int newCols)
        {
            int oldCount = m_entries.arraySize;
            var oldSides = new int[oldCount];
            var oldPoints = new int[oldCount];
            var oldDelays = new float[oldCount];
            for (int i = 0; i < oldCount; i++)
            {
                SerializedProperty e = m_entries.GetArrayElementAtIndex(i);
                oldSides[i] = e.FindPropertyRelative("side").enumValueIndex;
                oldPoints[i] = e.FindPropertyRelative("splinePointIndex").intValue;
                oldDelays[i] = e.FindPropertyRelative("spawnDelay").floatValue;
            }
            m_entries.arraySize = newRows * newCols;
            for (int i = 0; i < m_entries.arraySize; i++)
            {
                SerializedProperty e = m_entries.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("side").enumValueIndex = 0;
                e.FindPropertyRelative("splinePointIndex").intValue = 0;
                e.FindPropertyRelative("spawnDelay").floatValue = 0f;
            }
            int copyRows = Mathf.Min(oldRows, newRows);
            int copyCols = Mathf.Min(oldCols, newCols);
            for (int r = 0; r < copyRows; r++)
            {
                for (int c = 0; c < copyCols; c++)
                {
                    int oldIndex = r * oldCols + c;
                    if (oldIndex >= oldCount)
                    {
                        continue;
                    }
                    SerializedProperty e = m_entries.GetArrayElementAtIndex(r * newCols + c);
                    e.FindPropertyRelative("side").enumValueIndex = oldSides[oldIndex];
                    e.FindPropertyRelative("splinePointIndex").intValue = oldPoints[oldIndex];
                    e.FindPropertyRelative("spawnDelay").floatValue = oldDelays[oldIndex];
                }
            }
        }

        private void DrawEntryEditor(int rows, int cols)
        {
            if (m_entries.arraySize != rows * cols)
            {
                m_entries.arraySize = rows * cols;
            }
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.PropertyField(m_useEntryAndHold, new GUIContent("Dùng cho EntryAndHold"));
            if (!m_useEntryAndHold.boolValue)
            {
                EditorGUILayout.EndVertical();
                return;
            }
            EditorGUILayout.HelpBox(
                "Mỗi ô có enemy: chọn hướng bay vào, chỉ số point (từ 0) trên spline mẫu của squad mà enemy sẽ bay tới và đứng lại, và độ trễ xuất hiện.",
                MessageType.Info);
            EditorGUILayout.PropertyField(m_entryDistance, new GUIContent("Khoảng cách spawn ngoài màn hình (m)"));
            EditorGUILayout.Space(4);
            bool any = false;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int index = r * cols + c;
                    if (m_matrix.GetArrayElementAtIndex(index).intValue != 1)
                    {
                        continue;
                    }
                    any = true;
                    SerializedProperty e = m_entries.GetArrayElementAtIndex(index);
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"[{r},{c}]", GUILayout.Width(46));
                    EditorGUILayout.PropertyField(e.FindPropertyRelative("side"), GUIContent.none, GUILayout.Width(70));
                    EditorGUILayout.LabelField("Point", GUILayout.Width(34));
                    EditorGUILayout.PropertyField(e.FindPropertyRelative("splinePointIndex"), GUIContent.none, GUILayout.Width(40));
                    EditorGUILayout.LabelField("Delay", GUILayout.Width(36));
                    EditorGUILayout.PropertyField(e.FindPropertyRelative("spawnDelay"), GUIContent.none, GUILayout.Width(50));
                    EditorGUILayout.EndHorizontal();
                }
            }
            if (!any)
            {
                EditorGUILayout.LabelField("Chưa có ô nào được bật trong ma trận.", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndVertical();
        }

        private void DrawMatrixEditor(int rows, int cols)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Formation Matrix", EditorStyles.boldLabel);
            int occupiedCount = CountOccupiedCells();
            GUILayout.FlexibleSpace();
            GUILayout.Label(
                $"{occupiedCount} / {rows * cols} occupied",
                EditorStyles.miniLabel
            );
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox(
                "Click a cell to toggle it. 1 = Enemy, 0 = Empty.",
                MessageType.Info
            );
            DrawMatrixToolbar();
            EditorGUILayout.Space(4);
            m_matrixScroll = EditorGUILayout.BeginScrollView(
                m_matrixScroll,
                GUILayout.MinHeight(Mathf.Min(rows * 36 + 12, 300))
            );
            for (int row = 0; row < rows; row++)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(
                    row.ToString(),
                    GUILayout.Width(22),
                    GUILayout.Height(30)
                );
                for (int col = 0; col < cols; col++)
                {
                    int index = row * cols + col;
                    SerializedProperty cell = m_matrix.GetArrayElementAtIndex(index);
                    bool isOccupied = cell.intValue == 1;
                    Color previousColor = GUI.backgroundColor;
                    GUI.backgroundColor = isOccupied
                        ? new Color(0.25f, 0.65f, 1f)
                        : new Color(0.72f, 0.72f, 0.72f);
                    if (GUILayout.Button(
                        isOccupied ? "1" : "0",
                        isOccupied ? m_activeCellStyle : m_cellStyle,
                        GUILayout.Width(34),
                        GUILayout.Height(30)))
                    {
                        cell.intValue = isOccupied ? 0 : 1;
                        SceneView.RepaintAll();
                    }
                    GUI.backgroundColor = previousColor;
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(
                "Columns →",
                EditorStyles.miniLabel
            );
            EditorGUILayout.EndVertical();
        }

        private void DrawMatrixToolbar()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Clear All", GUILayout.Height(24)))
            {
                SetAllCells(0);
                SceneView.RepaintAll();
            }
            if (GUILayout.Button("Fill All", GUILayout.Height(24)))
            {
                SetAllCells(1);
                SceneView.RepaintAll();
            }
            if (GUILayout.Button("Invert", GUILayout.Height(24)))
            {
                InvertCells();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void SetAllCells(int value)
        {
            for (int i = 0; i < m_matrix.arraySize; i++)
            {
                m_matrix.GetArrayElementAtIndex(i).intValue = value;
            }
        }

        private void InvertCells()
        {
            for (int i = 0; i < m_matrix.arraySize; i++)
            {
                SerializedProperty cell = m_matrix.GetArrayElementAtIndex(i);
                cell.intValue = cell.intValue == 1 ? 0 : 1;
            }
        }

        private int CountOccupiedCells()
        {
            int count = 0;
            for (int i = 0; i < m_matrix.arraySize; i++)
            {
                if (m_matrix.GetArrayElementAtIndex(i).intValue == 1)
                {
                    count++;
                }
            }
            return count;
        }

        private void CreateStyles()
        {
            m_cellStyle = new GUIStyle(EditorStyles.miniButton)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            m_activeCellStyle = new GUIStyle(EditorStyles.miniButton)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white },
                hover = { textColor = Color.white },
                active = { textColor = Color.white }
            };
        }
    }
}
