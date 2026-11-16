using Microsoft.Win32;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class PlayerPrefKeysTool : EditorWindow
    {
        private const int MaxPreviewLength = 60;

        private readonly List<string> m_keys = new();
        private string m_search = string.Empty;
        private Vector2 m_scroll;

        [MenuItem("Tools/Sonn/PlayerPrefs Key Editor")]
        private static void Open()
        {
            GetWindow<PlayerPrefKeysTool>("PlayerPrefs Keys").Show();
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void OnFocus()
        {
            Refresh();
        }

        #region Load keys

        private void Refresh()
        {
            HashSet<string> keys = new(StringComparer.Ordinal);
            foreach (string k in ReadSystemKeys()) keys.Add(k);

            m_keys.Clear();
            m_keys.AddRange(keys);
            m_keys.Sort(StringComparer.OrdinalIgnoreCase);

            Repaint();
        }

        private static IEnumerable<string> ReadSystemKeys()
        {
            List<string> result = new();

#if UNITY_EDITOR_WIN
            string path = @"Software\Unity\UnityEditor\" + PlayerSettings.companyName + @"\" + PlayerSettings.productName;
            try
            {
                using RegistryKey rk = Registry.CurrentUser.OpenSubKey(path);
                if (rk != null)
                {
                    foreach (string name in rk.GetValueNames())
                    {
                        int idx = name.LastIndexOf("_h", StringComparison.Ordinal);
                        result.Add(idx > 0 ? name.Substring(0, idx) : name);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("PlayerPrefKeysTool: cannot read registry - " + e.Message);
            }
#elif UNITY_EDITOR_OSX
            // macOS: ~/Library/Preferences/unity.<company>.<product>.plist (can be binary -> convert with plutil)
            string plist = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Personal),
                "Library/Preferences/unity." + PlayerSettings.companyName + "." + PlayerSettings.productName + ".plist");
            try
            {
                if (System.IO.File.Exists(plist))
                {
                    System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("plutil", "-convert xml1 -o - \"" + plist + "\"")
                    {
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
                    {
                        string xml = p.StandardOutput.ReadToEnd();
                        p.WaitForExit();
                        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(xml, "<key>(.*?)</key>"))
                        {
                            result.Add(m.Groups[1].Value);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("PlayerPrefKeysTool: cannot read plist - " + e.Message);
            }
#endif
            return result;
        }

        #endregion

        #region Delete

        private void DeleteKey(string key)
        {
            if (!EditorUtility.DisplayDialog("Delete PlayerPrefs", "Delete PlayerPrefs key \"" + key + "\"?", "Delete", "Cancel")) return;

            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Refresh();
        }

        #endregion

        #region GUI

        private void OnGUI()
        {
            DrawToolbar();
            DrawList();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                m_search = GUILayout.TextField(m_search, EditorStyles.toolbarSearchField, GUILayout.MinWidth(120));

                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(60)))
                {
                    Refresh();
                }
            }
        }

        private void DrawList()
        {
            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);

            int shown = 0;
            foreach (string key in m_keys)
            {
                if (!IsVisible(key)) continue;
                shown++;

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(key, GUILayout.MinWidth(120));
                    GUILayout.FlexibleSpace();

                    GUIStyle valueStyle = new(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight };
                    GUILayout.Label(GetValuePreview(key), valueStyle, GUILayout.MinWidth(80), GUILayout.MaxWidth(220));

                    if (GUILayout.Button("Delete", GUILayout.Width(55)))
                    {
                        DeleteKey(key);
                        GUIUtility.ExitGUI();
                    }
                }
            }

            if (shown == 0)
            {
                EditorGUILayout.HelpBox(
                    "No keys found. The key list is read from the system (Windows registry / macOS plist).",
                    MessageType.Info);
            }

            EditorGUILayout.EndScrollView();
        }

        #endregion

        #region Helpers

        private bool IsVisible(string key)
        {
            return string.IsNullOrEmpty(m_search)
                   || key.IndexOf(m_search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string GetValuePreview(string key)
        {
            if (!PlayerPrefs.HasKey(key)) return "(not set)";

            string s = PlayerPrefs.GetString(key, null);
            if (!string.IsNullOrEmpty(s))
            {
                s = s.Replace("\n", " ");
                return s.Length > MaxPreviewLength ? s[..MaxPreviewLength] + "..." : s;
            }

            int i = PlayerPrefs.GetInt(key, int.MinValue);
            if (i != int.MinValue) return i.ToString();

            float f = PlayerPrefs.GetFloat(key, float.NaN);
            if (!float.IsNaN(f)) return f.ToString("0.###");

            return "(empty)";
        }

        #endregion
    }
}