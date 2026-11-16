using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    [CreateAssetMenu(menuName = "Sonn/Data/Create New Player Data")]
    public class PlayerData : ScriptableObject
    {
        [Header("Player Base Stats")]
        public float maxHp;
        public float atk;
    }
}