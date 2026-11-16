using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    [CreateAssetMenu(menuName = "Sonn/Data/Create New Player Data")]
    public class PlayerData : ScriptableObject
    {
        [Header("Player Base Stats")]
        public float maxHp;
        public float atk;
    }
}