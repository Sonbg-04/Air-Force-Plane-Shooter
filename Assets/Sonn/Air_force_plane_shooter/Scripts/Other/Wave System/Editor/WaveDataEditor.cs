using UnityEditor;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    [CustomEditor(typeof(WaveData))]
    public class WaveDataEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var wave = (WaveData)target;

            // Header Box
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Wave Overview", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Total Squads: {wave.squads.Count}  |  Total Enemies: {wave.TotalEnemies}", EditorStyles.miniLabel);
            EditorGUILayout.LabelField($"Completion: {wave.completionCondition}  |  Timeout: {(wave.waveDuration > 0 ? wave.waveDuration + "s" : "None")}", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);

            // Draw default properties
            DrawDefaultInspector();

            EditorGUILayout.Space(8);

            // Help info
            EditorGUILayout.HelpBox(
                "Mẹo thiết lập:\n" +
                "• RigidCluster: Phi đội giữ nguyên hình dáng ma trận FormationData và bay cùng nhau theo 1 Anchor Follower.\n" +
                "• SequentialTrail: Từng hàng xuất phát nối đuôi nhau uốn lượn theo Spline; cột (col) xác định độ lệch ngang.",
                MessageType.Info
            );
        }
    }
}
