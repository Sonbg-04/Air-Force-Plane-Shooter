using Sirenix.OdinInspector.Editor;
using UnityEditor;

namespace Sonn.Air_Force_Plane_Shooter
{
    [CustomEditor(typeof(WaveData))]
    public class WaveDataEditor : OdinEditor
    {
        public override void OnInspectorGUI()
        {
            var wave = (WaveData)target;

            // Header Box
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Wave Overview", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Total Squads: {wave.squads.Count}  |  Total Enemies: {wave.TotalEnemies}", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Completion: all enemies cleared", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(6);

            // Draw default properties (Odin)
            base.OnInspectorGUI();

            EditorGUILayout.Space(8);

            // Help info
            EditorGUILayout.HelpBox(
                "Mẹo thiết lập:\n" +
                "• RigidCluster: Phi đội giữ nguyên hình dáng ma trận FormationData và bay cùng nhau theo 1 Anchor Follower.\n" +
                "• EntryAndHold: Mỗi enemy bay vào từ hướng cấu hình trong FormationData, tới 1 point của spline mẫu rồi đứng yên.",
                MessageType.Info
            );
        }
    }
}
