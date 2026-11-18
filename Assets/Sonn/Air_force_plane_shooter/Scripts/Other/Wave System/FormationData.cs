using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    [Serializable]
    public struct FormationSlot
    {
        public int row;
        public int col;
        public Vector2 offset;

        public FormationSlot(int row, int col, Vector2 offset)
        {
            this.row = row;
            this.col = col;
            this.offset = offset;
        }

        /// <summary>
        /// Offset trong không gian 3D mặt phẳng X-Z của game top-down (X: trái-phải, Z: trước-sau, Y = 0).
        /// </summary>
        public readonly Vector3 Offset3D => new(offset.x, 0f, offset.y);
    }

    /// <summary>Hướng enemy bay vào từ ngoài màn hình (mặt phẳng X-Z, top-down).</summary>
    public enum EntrySide
    {
        Top,
        Left,
        Right,
        Bottom
    }

    /// <summary>
    /// Cấu hình lối vào của 1 ô trong formation (chỉ dùng cho FormationMovementMode.EntryAndHold).
    /// </summary>
    [Serializable]
    public struct SlotEntry
    {
        [Header("Hướng bay vào từ ngoài màn hình")]
        public EntrySide side;

        [Header("Chỉ số point (từ 0) trên spline mẫu mà enemy sẽ bay tới và đứng lại")]
        [Min(0)] public int splinePointIndex;

        [Header("Thời gian chờ trước khi enemy này xuất hiện (giây)")]
        [Min(0f)] public float spawnDelay;

        public readonly Vector3 SideDirection
        {
            get
            {
                return side switch
                {
                    EntrySide.Left => Vector3.left,
                    EntrySide.Right => Vector3.right,
                    EntrySide.Bottom => Vector3.back,
                    _ => Vector3.forward,               // Top
                };
            }
        }
    }

    [CreateAssetMenu(menuName = "Sonn/Wave System/Data/Create New Formation Data")]
    public class FormationData : ScriptableObject
    {
        [Header("Matrix Size")]
        [Min(1)] public int row;
        [Min(1)] public int col;

        [Header("Spacing")]
        public Vector2 spacing;

        [Header("Preview")]
        public bool showPreview = true;

        [ShowIf(nameof(showPreview))]
        [Tooltip("Prefab máy bay thử nghiệm để preview đúng kích thước thực tế trên Scene View")]
        public GameObject previewPrefab;

        [Header("Matrix")]
        public int[] matrix;

        [Header("Entry (chỉ dùng cho movementMode = EntryAndHold)")]
        public bool useEntryAndHold = false;

        [ShowIf(nameof(useEntryAndHold))]
        [Min(0f)]
        [Header("Khoảng cách spawn ngoài màn hình tính từ điểm đích (m)")]
        public float entryDistance = 20f;

        [ShowIf(nameof(useEntryAndHold))]
        [Header("Cấu hình lối vào từng ô (cùng thứ tự với matrix: row * col + col)")]
        public SlotEntry[] entries;

        public SlotEntry GetEntry(int r, int c)
        {
            int index = r * col + c;
            if (entries == null || index < 0 || index >= entries.Length)
            {
                return default;
            }
            return entries[index];
        }

        // Cache danh sách slot (sắp xếp theo hàng) để tránh cấp phát mỗi lần spawn. Được reset trong OnValidate.
        [NonSerialized] private List<FormationSlot> m_slotsCache;

        public int OccupiedCount => GetOccupiedSlots().Count;

        private void OnValidate()
        {
            m_slotsCache = null;
            int size = row * col;
            if (matrix == null)
            {
                matrix = new int[size];
            }
            else if (matrix.Length != size)
            {
                Array.Resize(ref matrix, size);
            }
            for (int i = 0; i < matrix.Length; i++)
            {
                matrix[i] = matrix[i] == 0 ? 0 : 1;
            }
            if (entries == null)
            {
                entries = new SlotEntry[size];
            }
            else if (entries.Length != size)
            {
                Array.Resize(ref entries, size);
            }
        }

        public bool IsOccupied(int row, int col)
        {
            if (matrix == null || row < 0 || row >= this.row || col < 0 || col >= this.col)
            {
                return false;
            }
            int index = row * this.col + col;
            return index < matrix.Length && matrix[index] == 1;
        }

        public Vector2 GetOffset(int r, int c)
        {
            float x = (c - (col - 1) * 0.5f) * spacing.x;
            float y = ((row - 1) * 0.5f - r) * spacing.y;
            return new Vector2(x, y);
        }

        /// <summary>
        /// Toàn bộ các ô có enemy (giá trị 1), sắp xếp theo hàng rồi cột. Danh sách được cache - KHÔNG chỉnh sửa.
        /// Muốn lấy theo hàng, lọc theo slot.row.
        /// </summary>
        public IReadOnlyList<FormationSlot> GetOccupiedSlots()
        {
            if (m_slotsCache == null)
            {
                m_slotsCache = new List<FormationSlot>();
                for (int r = 0; r < row; r++)
                {
                    for (int c = 0; c < col; c++)
                    {
                        if (IsOccupied(r, c))
                        {
                            m_slotsCache.Add(new FormationSlot(r, c, GetOffset(r, c)));
                        }
                    }
                }
            }
            return m_slotsCache;
        }
    }
}
