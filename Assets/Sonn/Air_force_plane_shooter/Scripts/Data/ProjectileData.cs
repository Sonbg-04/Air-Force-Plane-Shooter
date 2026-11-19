using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public enum ProjectileType
    {
        Bullet,
        // Sau mở rộng thêm các loại khác 
    }

    [CreateAssetMenu(menuName = "Sonn/Data/Create New Projectile Data")]
    public class ProjectileData : ScriptableObject
    {
        public List<ProjectileDefinition> projectileDefinitions;

#if UNITY_EDITOR

        // Cảnh báo nếu có 2 definition trùng type
        private void OnValidate()
        {
            var seen = new HashSet<ProjectileType>();
            foreach (var def in projectileDefinitions)
            {
                if (!seen.Add(def.type))
                {
                    Debug.LogWarning($"[ProjectileData] Trùng type '{def.type}' trong '{name}'.", this);
                }
            }
        }
#endif

        public bool TryGetDefinition(ProjectileType type, out ProjectileDefinition definition)
        {
            for (int i = 0; i < projectileDefinitions.Count; i++)
            {
                if (projectileDefinitions[i].type == type)
                {
                    definition = projectileDefinitions[i];
                    return true;
                }
            }
            definition = null;
            return false;
        }
    }

    [Serializable]
    public class ProjectileDefinition
    {
        [Header("Info")]
        public ProjectileType type;

        [Header("Prefab")]
        public GameObject projectilePrefab;
        
        [Header("Stats (Với speed > moveSpeed của player)")]
        public float damage;
        public float speed;
        public float lifeTime;

        [Header("Fire Pattern")]
        public float fireInterval;  // Giây giữa 2 lượt bắn
        public int bulletCount;     // Số viên đạn mỗi lượt
        public float spreadAngle;   // Góc xòe (độ), chỉ dùng khi bulletCount > 1
    }
}