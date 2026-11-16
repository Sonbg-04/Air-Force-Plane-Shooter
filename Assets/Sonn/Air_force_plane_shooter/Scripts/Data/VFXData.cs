using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEditor.Callbacks;
#endif

namespace Sonn.Air_Force_Plane_Shooter
{
    [CreateAssetMenu(fileName = "so_VFXData", menuName = "Sonn/Data/Create New VFX Data")]
    public class VFXData : ScriptableObject
    {
        public List<string> vfxNames;               // Danh sách tên các VFX để tạo thành các enum của VFXType

        public List<VFXDefinition> vFXDefinitions;  // Danh sách các VFX theo tên đã tạo sau khi bấm nút tạo

#if UNITY_EDITOR

        [Serializable]
        private class PendingSync
        {
            public string dataGuid;
            public List<string> names = new();
            public List<string> prefabGuids = new();
        }

        [Button("Generate VFX Enum", ButtonSizes.Large)]
        private void GenerateVFXEnum()
        {
            List<string> names = BuildValidNames();
            string managerPath = FindManagerPath();
            if (string.IsNullOrEmpty(managerPath))
            {
                Debug.LogError("[VFXData] Cannot find VFXManager.cs in the project.");
                return;
            }
            string source = File.ReadAllText(managerPath);
            Regex enumRegex = new(@"enum\s+VFXType\s*\{[^}]*\}", RegexOptions.Singleline);
            if (!enumRegex.IsMatch(source))
            {
                Debug.LogError("[VFXData] Cannot find 'enum VFXType' in VFXManager.cs.");
                return;
            }
            string nl = source.Contains("\r\n") ? "\r\n" : "\n";
            StringBuilder sb = new();
            sb.Append("enum VFXType").Append(nl);
            sb.Append("    {").Append(nl);
            foreach (string name in names)
            {
                sb.Append("        ").Append(name).Append(",").Append(nl);
            }
            sb.Append("    }");
            string enumText = sb.ToString();
            string newSource = enumRegex.Replace(source, m => enumText, 1);
            SavePendingSync(names);
            File.WriteAllText(managerPath, newSource);
            AssetDatabase.Refresh();
            Debug.Log($"[VFXData] VFXType generated with {names.Count} entries. Waiting for recompile...");
        }

        private List<string> BuildValidNames()
        {
            List<string> result = new();
            if (vfxNames == null)
            {
                return result;
            }
            foreach (string raw in vfxNames)
            {
                string valid = ToValidIdentifier(raw);
                if (string.IsNullOrEmpty(valid))
                {
                    continue;
                }
                if (valid != raw)
                {
                    Debug.LogWarning($"[VFXData] \"{raw}\" is not a valid enum name, using \"{valid}\" instead.");
                }
                if (!result.Contains(valid))
                {
                    result.Add(valid);
                }
            }
            return result;
        }

        private static string ToValidIdentifier(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }
            string cleaned = Regex.Replace(raw.Trim(), @"[^a-zA-Z0-9_]", "_");
            if (char.IsDigit(cleaned[0]))
            {
                cleaned = "_" + cleaned;
            }
            return cleaned;
        }

        private static string FindManagerPath()
        {
            return AssetDatabase.FindAssets(Const.VFX_MANAGER_SCRIPT_NAME + " t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == Const.VFX_MANAGER_SCRIPT_NAME);
        }

        private void SavePendingSync(List<string> names)
        {
            PendingSync pending = new()
            {
                dataGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(this))
            };
            foreach (string name in names)
            {
                VFXDefinition old = vFXDefinitions?.Find(d => d.fXType.ToString() == name);
                string prefabGuid = string.Empty;
                if (old != null && old.vfxPrefab != null)
                {
                    prefabGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(old.vfxPrefab));
                }
                pending.names.Add(name);
                pending.prefabGuids.Add(prefabGuid);
            }
            SessionState.SetString(Const.VFX_PENDING_SYNC_KEY, JsonUtility.ToJson(pending));
        }

        [DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            string json = SessionState.GetString(Const.VFX_PENDING_SYNC_KEY, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return;
            }
            SessionState.EraseString(Const.VFX_PENDING_SYNC_KEY);
            PendingSync pending = JsonUtility.FromJson<PendingSync>(json);
            EditorApplication.delayCall += () => ApplyPendingSync(pending);
        }

        private static void ApplyPendingSync(PendingSync pending)
        {
            string dataPath = AssetDatabase.GUIDToAssetPath(pending.dataGuid);
            VFXData data = AssetDatabase.LoadAssetAtPath<VFXData>(dataPath);
            if (data == null)
            {
                return;
            }
            data.vFXDefinitions = new List<VFXDefinition>();
            for (int i = 0; i < pending.names.Count; i++)
            {
                if (!Enum.TryParse(pending.names[i], out VFXType type))
                {
                    Debug.LogError($"[VFXData] VFXType does not contain \"{pending.names[i]}\". Did the compile fail?");
                    continue;
                }
                GameObject prefab = null;
                if (!string.IsNullOrEmpty(pending.prefabGuids[i]))
                {
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(pending.prefabGuids[i]));
                }
                data.vFXDefinitions.Add(new VFXDefinition { fXType = type, vfxPrefab = prefab });
            }
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"[VFXData] vFXDefinitions synced ({data.vFXDefinitions.Count} entries).");
        }
#endif
    }

    [Serializable]
    public class VFXDefinition
    {
        public VFXType fXType;
        public GameObject vfxPrefab;
    }
}