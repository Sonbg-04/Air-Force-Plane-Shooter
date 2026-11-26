using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public enum EnemyType
    {
        Normal,
        NormalPlane,
    }

    [CreateAssetMenu(menuName = "Sonn/Data/Create New Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        public List<EnemyDefinition> enemyDefinitions;

        public EnemyDefinition GetEnemy(EnemyType type)
        {
            return enemyDefinitions.Find(x => x.type == type);
        }    

        public bool TryGetEnemy(EnemyType type, out EnemyDefinition enemyDefinition)
        {
            enemyDefinition = GetEnemy(type);
            return enemyDefinition != null;
        }    
    }

    [Serializable]
    public class EnemyDefinition
    {
        [Header("Info")]
        public EnemyType type;
        public GameObject enemyVisualPrefab;

        [Header("Stats")]
        public float baseMaxHp;
        public float baseAtk;

        [Header("Bullet")]
        public bool isEnemyPlane;

        [ShowIf(nameof(isEnemyPlane))]
        public GameObject enemyBullet;

        [ShowIf(nameof(isEnemyPlane))]
        public float damage;

        [ShowIf(nameof(isEnemyPlane))]
        public float speed;

        [ShowIf(nameof(isEnemyPlane))]
        public float lifeTime;

        [ShowIf(nameof(isEnemyPlane))]
        public float timeInterval;      // Cứ tầm timeInterval giây thì đạn mới được bắn tiếp

        [Header("UI")]
        public bool isShowUIStateBar;   // Nếu enemy nào show state bar thì bật lên

    }
}