using UnityEditor;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    [CustomEditor(typeof(WaveController))]
    public class WaveControllerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var controller = (WaveController)target;

            // Runtime Status Box (Khi đang PlayMode)
            if (Application.isPlaying)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Runtime Wave Status", EditorStyles.boldLabel);

                string statusText = controller.IsRunning
                    ? (controller.IsPaused ? "PAUSED" : "RUNNING")
                    : "STOPPED";

                EditorGUILayout.LabelField("Status:", statusText);
                EditorGUILayout.LabelField("Wave:", $"{(controller.CurrentWaveIndex >= 0 ? (controller.CurrentWaveIndex + 1).ToString() : "-")} / {controller.TotalWaves}");
                EditorGUILayout.LabelField("Alive Enemies in Wave:", controller.CurrentWaveEnemies.Count.ToString());

                EditorGUILayout.Space(4);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(controller.IsRunning ? "Restart Level" : "Start Level", GUILayout.Height(26)))
                {
                    controller.StartLevel();
                }
                if (controller.IsRunning && GUILayout.Button("Stop Level", GUILayout.Height(26)))
                {
                    controller.StopLevel();
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(8);
            }

            // Default inspector
            DrawDefaultInspector();
        }
    }
}
