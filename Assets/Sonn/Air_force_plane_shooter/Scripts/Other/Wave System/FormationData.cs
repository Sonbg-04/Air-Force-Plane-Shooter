using System;
using System.Collections.Generic;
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

    [CreateAssetMenu(menuName = "Sonn/Wave System/Data/Create New Formation Data")]
    public class FormationData : ScriptableObject
    {
        [Header("Matrix Size")]
        [Min(1)] public int row;
        [Min(1)] public int col;

        [Header("Spacing")]
        public Vector2 spacing;

        [Header("Preview")]
        [Tooltip("Prefab máy bay thử nghiệm để preview đúng kích thước thực tế trên Scene View")]
        public GameObject previewPrefab;

        [Header("Matrix")]
        public int[] matrix;

        public int OccupiedCount
        {
            get
            {
                if (matrix == null) return 0;
                int count = 0;
                for (int i = 0; i < matrix.Length; i++)
                {
                    if (matrix[i] == 1) count++;
                }
                return count;
            }
        }

        private void OnValidate()
        {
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
        }

        public bool IsOccupied(int row, int col)
        {
            if (row < 0 || row >= this.row || col < 0 || col >= this.col)
            {
                return false;
            }
            int index = row * this.col + col;
            return matrix[index] == 1;
        }    

        public Vector2 GetOffset(int r, int c)
        {
            float x = (c - (col - 1) * 0.5f) * spacing.x;
            float y = ((row - 1) * 0.5f - r) * spacing.y;
            return new Vector2(x, y);
        }

        /// <summary>
        /// Lấy offset trong không gian 3D mặt phẳng X-Z (X = x, Y = 0, Z = y).
        /// </summary>
        public Vector3 GetOffset3D(int r, int c)
        {
            Vector2 offset = GetOffset(r, c);
            return new Vector3(offset.x, 0f, offset.y);
        }

        /// <summary>
        /// Lấy toàn bộ các ô có enemy (giá trị 1) trong ma trận.
        /// </summary>
        public List<FormationSlot> GetOccupiedSlots()
        {
            var slots = new List<FormationSlot>();
            for (int r = 0; r < row; r++)
            {
                for (int c = 0; c < col; c++)
                {
                    if (IsOccupied(r, c))
                    {
                        slots.Add(new FormationSlot(r, c, GetOffset(r, c)));
                    }
                }
            }
            return slots;
        }

        /// <summary>
        /// Lấy danh sách ô có enemy trong một hàng cụ thể (phục vụ SequentialTrail spawn theo từng hàng).
        /// </summary>
        public List<FormationSlot> GetOccupiedSlotsInRow(int r)
        {
            var slots = new List<FormationSlot>();
            if (r < 0 || r >= row) return slots;
            for (int c = 0; c < col; c++)
            {
                if (IsOccupied(r, c))
                {
                    slots.Add(new FormationSlot(r, c, GetOffset(r, c)));
                }
            }
            return slots;
        }
    }
}