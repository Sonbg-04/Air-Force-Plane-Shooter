#if UNITY_EDITOR
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    public class RenameProjectFolderTool : OdinEditorWindow
    {
        [Title("CÔNG CỤ ĐỔI TÊN NAMESPACE DỰ ÁN")]
        [InfoBox("Chọn một thư mục để quét. Chỉ các file C# trong thư mục đã chọn và những thư mục con bên trong mới được kiểm tra.")]

        [LabelText("Project Name")]
        [OnValueChanged(nameof(UpdateNewNamespace))]
        public string projectName;

        [LabelText("Tiền tố Namespace")]
        [OnValueChanged(nameof(UpdateNewNamespace))]
        public string namespacePrefix;

        [LabelText("Namespace cũ")]
        public string oldNamespace = "Sonn.Air_force_plane_shooter";

        [LabelText("Namespace mới"), ReadOnly]
        public string newNamespace;

        [Title("PHẠM VI QUÉT")]
        [LabelText("Đường dẫn thư mục"), ReadOnly]
        public string folderPath;

        [LabelText("Cập nhật tên sản phẩm trong Player Settings")]
        public bool updateProductName = true;

        [ShowInInspector, ReadOnly, LabelText("Số file tìm thấy")]
        private int FilesFound => m_files.Count;

        [ShowInInspector, ReadOnly, LabelText("Số vị trí khớp")]
        private int OccurrencesFound => m_occurrences;

        private readonly List<string> m_files = new();
        private int m_occurrences;
        private bool m_scanned;

        [MenuItem("Tools/Sonn/Project Renamer")]
        private static void OpenWindow()
        {
            GetWindow<RenameProjectFolderTool>("Đổi tên Namespace").Show();
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            if (string.IsNullOrWhiteSpace(folderPath))
                folderPath = Application.dataPath;

            UpdateNewNamespace();
        }

        [Button("Chọn thư mục", ButtonSizes.Medium)]
        private void BrowseFolder()
        {
            string startPath = Directory.Exists(folderPath)
                ? folderPath
                : Application.dataPath;

            string selectedPath = EditorUtility.OpenFolderPanel(
                "Chọn thư mục cần quét",
                startPath,
                string.Empty
            );

            if (string.IsNullOrWhiteSpace(selectedPath))
            {
                return;
            }

            folderPath = Path.GetFullPath(selectedPath);
            m_scanned = false;
            m_files.Clear();
            m_occurrences = 0;
        }

        private void UpdateNewNamespace()
        {
            string segment = Regex.Replace(
                projectName ?? string.Empty,
                @"[^a-zA-Z0-9_]",
                string.Empty
            );

            if (string.IsNullOrEmpty(segment))
            {
                segment = "MyProject";
            }

            if (char.IsDigit(segment[0]))
            {
                segment = "_" + segment;
            }

            string prefix = (namespacePrefix ?? string.Empty).Trim().Trim('.');
            newNamespace = string.IsNullOrEmpty(prefix)
                ? segment
                : $"{prefix}.{segment}";

            m_scanned = false;
        }

        [Button("Quét thư mục đã chọn", ButtonSizes.Large)]
        [GUIColor(0.4f, 0.75f, 1f)]
        private void ScanProject()
        {
            m_files.Clear();
            m_occurrences = 0;
            m_scanned = false;

            if (string.IsNullOrWhiteSpace(oldNamespace) ||
                string.IsNullOrWhiteSpace(newNamespace))
            {
                EditorUtility.DisplayDialog(
                    "Namespace không hợp lệ",
                    "Namespace cũ và namespace mới không được để trống.",
                    "Đóng"
                );
                return;
            }

            if (oldNamespace == newNamespace)
            {
                EditorUtility.DisplayDialog(
                    "Namespace không hợp lệ",
                    "Namespace cũ và namespace mới đang giống nhau.",
                    "Đóng"
                );
                return;
            }

            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
            {
                EditorUtility.DisplayDialog(
                    "Thư mục không hợp lệ",
                    "Vui lòng nhấn 'Chọn thư mục' và chọn một thư mục đang tồn tại.",
                    "Đóng"
                );
                return;
            }

            try
            {
                ScanDirectory(folderPath);
                m_scanned = true;

                Debug.Log(
                     $"Công cụ đổi Namespace: tìm thấy {m_occurrences} vị trí khớp " +
                    $"trong {m_files.Count} file C#.\nThư mục: {folderPath}"
                );

                EditorUtility.DisplayDialog(
                   "Quét hoàn tất",
                    $"Thư mục:\n{folderPath}\n\n" +
                    $"Số file chứa namespace cũ: {m_files.Count}\n" +
                    $"Tổng số vị trí khớp: {m_occurrences}",
                    "Đóng"
                );
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(
                     "Quét thất bại",
                    $"Không thể quét thư mục đã chọn.\nChi tiết: {e.Message}",
                    "Đóng"
                );
            }
        }

        private void ScanDirectory(string directory)
        {
            foreach (string file in Directory.GetFiles(
                         directory, "*.cs", SearchOption.AllDirectories))
            {
                string content = File.ReadAllText(file);

                if (!content.Contains(oldNamespace))
                {
                    continue;
                }

                int count = Regex.Matches(
                    content,
                    Regex.Escape(oldNamespace)
                ).Count;

                if (count <= 0)
                {
                    continue;
                }

                m_files.Add(file);
                m_occurrences += count;
            }
        }

        [ShowIf(nameof(m_scanned))]
        [Button("Áp dụng thay đổi", ButtonSizes.Large)]
        [GUIColor(1f, 0.65f, 0.3f)]
        private void ApplyChanges()
        {
            if (!m_scanned)
            {
                Debug.LogWarning("Vui lòng quét thư mục đã chọn trước khi áp dụng thay đổi.");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                     "Xác nhận đổi namespace",
                    $"Thư mục được xử lý:\n{folderPath}\n\n" +
                    $"Namespace cũ:\n{oldNamespace}\n\n" +
                    $"Namespace mới:\n{newNamespace}\n\n" +
                    $"Số file dự kiến bị ảnh hưởng: {m_files.Count}\n\n" +
                    "Hãy commit hoặc sao lưu mã nguồn bằng Git trước khi tiếp tục.",
                    "Xác nhận áp dụng",
                    "Hủy"))
            {
                return;
            }

            int changedFiles = 0;

            try
            {
                AssetDatabase.StartAssetEditing();

                foreach (string file in m_files)
                {
                    if (!File.Exists(file))
                    {
                        continue;
                    }

                    string content = File.ReadAllText(file);
                    string updated = content.Replace(oldNamespace, newNamespace);

                    if (updated == content)
                    {
                        continue;
                    }

                    File.WriteAllText(file, updated);
                    changedFiles++;
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(
                    "Đổi namespace thất bại",
                    $"Đã xảy ra lỗi khi cập nhật file.\nChi tiết: {e.Message}",
                    "Đóng"
                );
                return;
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();
            }

            if (updateProductName)
            {
                PlayerSettings.productName = projectName;
            }

            Debug.Log(
                 $"Đã hoàn tất đổi namespace. Số file đã cập nhật: {changedFiles}. " +
                $"Namespace: {oldNamespace} -> {newNamespace}"
            );

            m_scanned = false;
            m_files.Clear();
            m_occurrences = 0;

            EditorUtility.DisplayDialog(
                "Đổi tên hoàn tất",
                $"Đã cập nhật {changedFiles} file C#.\n" +
                $"Namespace mới: {newNamespace}",
                "Đóng"
            );
        }
    }
}
#endif