using System;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;                                      

#if UNITY_EDITOR
using System.IO;                                                 
using System.Text;                                                 
using System.Text.RegularExpressions;                               
using UnityEditor;                                                  
using UnityEditor.Callbacks;                                        
#endif

namespace Sonn.Air_Force_Plane_Shooter
{
    [CreateAssetMenu(fileName = "so_AudioData", menuName = "Sonn/Data/Create New Audio Data")]
    public class AudioData : ScriptableObject
    {
        public List<string> musicAudioNames;                        // Danh sách tên loại nhạc để tạo enum. VD: BackgroundMusic, BackgroundMusicGameplay, ...
        public List<string> soundAudioNames;                        // Danh sách tên loại âm thanh để tạo enum. VD: SFX_Button_Click, SFX_Hit, ...

        public List<MusicAudioDefinition> musicAudioDefinitions;    // Danh sách nhạc gán với type
        public List<SoundAudioDefinition> sfxAudioDefinitions;      // Danh sách âm thanh gán với type

#if UNITY_EDITOR
        private static readonly HashSet<string> CSharpKeywords = new(
            ("abstract as base bool break byte case catch char checked class const continue decimal default delegate do double " +
             "else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal " +
             "is lock long namespace new null object operator out override params private protected public readonly ref return " +
             "sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked " +
             "unsafe ushort using virtual void volatile while").Split(' '));

        [Button("Generate Enums", ButtonSizes.Large), PropertyOrder(-1)]
        private void GenerateEnums()
        {
            string scriptPath = FindAudioManagerPath();
            if (string.IsNullOrEmpty(scriptPath))
            {
                Debug.LogError($"[AudioData] Cannot find {Const.AUDIO_MANAGER_SCRIPT_NAME}.cs in the project.");
                return;
            }
            string source = File.ReadAllText(scriptPath);
            string result = source;
            if (!TryReplaceEnum(ref result, Const.MUSIC_ENUM_NAME, musicAudioNames))
            {
                return;
            }
            if (!TryReplaceEnum(ref result, Const.SOUND_ENUM_NAME, soundAudioNames))
            {
                return;
            }
            if (result == source)
            {
                SyncDefinitions();
                return;
            }
            SessionState.SetString(Const.AUDIO_PENDING_SYNC_KEY, AssetDatabase.GetAssetPath(this));
            File.WriteAllText(scriptPath, result, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(scriptPath);
            Debug.Log($"[AudioData] Enums generated in {scriptPath}. Waiting for recompile to sync definitions...");
        }

        [Button("Sync Definitions", ButtonSizes.Medium), PropertyOrder(-1)]
        public void SyncDefinitions()
        {
            Undo.RecordObject(this, "Sync Audio Definitions");
            Dictionary<string, AudioClip> oldMusic = new();
            foreach (MusicAudioDefinition def in musicAudioDefinitions ?? new List<MusicAudioDefinition>())
            {
                string key = string.IsNullOrEmpty(def.musicAudioName) ? def.musicType.ToString() : def.musicAudioName;
                oldMusic.TryAdd(key, def.musicAudioClip);
            }
            Dictionary<string, AudioClip> oldSfx = new();
            foreach (SoundAudioDefinition def in sfxAudioDefinitions ?? new List<SoundAudioDefinition>())
            {
                string key = string.IsNullOrEmpty(def.soundAudioName) ? def.sfxType.ToString() : def.soundAudioName;
                oldSfx.TryAdd(key, def.sfxAudioClip);
            }
            List<MusicAudioDefinition> newMusic = new();
            HashSet<string> seenMusic = new();
            foreach (string raw in musicAudioNames ?? new List<string>())
            {
                string name = SanitizeName(raw);
                if (name == null || !seenMusic.Add(name))
                {
                    continue;
                }
                if (!Enum.TryParse(name, false, out MusicType type))
                {
                    Debug.LogWarning($"[AudioData] '{name}' not found in {Const.MUSIC_ENUM_NAME}. Run Generate Enums first.");
                    continue;
                }
                oldMusic.TryGetValue(name, out AudioClip clip);
                newMusic.Add(new MusicAudioDefinition { musicAudioName = name, musicType = type, musicAudioClip = clip });
            }
            List<SoundAudioDefinition> newSfx = new();
            HashSet<string> seenSfx = new();
            foreach (string raw in soundAudioNames ?? new List<string>())
            {
                string name = SanitizeName(raw);
                if (name == null || !seenSfx.Add(name))
                {
                    continue;
                }
                if (!Enum.TryParse(name, false, out SoundType type))
                {
                    Debug.LogWarning($"[AudioData] '{name}' not found in {Const.SOUND_ENUM_NAME}. Run Generate Enums first.");
                    continue;
                }
                oldSfx.TryGetValue(name, out AudioClip clip);
                newSfx.Add(new SoundAudioDefinition { soundAudioName = name, sfxType = type, sfxAudioClip = clip });
            }
            musicAudioDefinitions = newMusic;
            sfxAudioDefinitions = newSfx;
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AudioData] Synced {newMusic.Count} music and {newSfx.Count} sfx definitions.");
        }

        private static string FindAudioManagerPath()
        {
            string[] guids = AssetDatabase.FindAssets($"{Const.AUDIO_MANAGER_SCRIPT_NAME} t:MonoScript");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == Const.AUDIO_MANAGER_SCRIPT_NAME)
                {
                    return path;
                }
            }
            return null;
        }

        private static bool TryReplaceEnum(ref string source, string enumName, List<string> names)
        {
            Regex enumRegex = new(@"(public\s+enum\s+" + enumName + @"\s*\{)[^}]*(\})");
            if (!enumRegex.IsMatch(source))
            {
                Debug.LogError($"[AudioData] Cannot find 'public enum {enumName}' in {Const.AUDIO_MANAGER_SCRIPT_NAME}.cs.");
                return false;
            }
            StringBuilder body = new();
            body.AppendLine();
            HashSet<string> seen = new();
            foreach (string raw in names ?? new List<string>())
            {
                string name = SanitizeName(raw);
                if (name == null)
                {
                    continue;
                }
                if (!seen.Add(name))
                {
                    Debug.LogWarning($"[AudioData] Duplicate name '{name}' in {enumName} list, skipped.");
                    continue;
                }
                body.AppendLine($"        {name},");
            }
            body.Append("    ");
            source = enumRegex.Replace(source, m => m.Groups[1].Value + body + m.Groups[2].Value);
            return true;
        }

        private static string SanitizeName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }
            string name = Regex.Replace(raw.Trim(), @"[^A-Za-z0-9_]", "_");
            if (char.IsDigit(name[0]) || CSharpKeywords.Contains(name))
            {
                name = "_" + name;
            }
            return name;
        }
#endif
    }

    [Serializable]
    public class MusicAudioDefinition
    {
        [ReadOnly] public string musicAudioName;
        public MusicType musicType;
        public AudioClip musicAudioClip;
    }

    [Serializable]
    public class SoundAudioDefinition
    {
        [ReadOnly] public string soundAudioName;
        public SoundType sfxType;
        public AudioClip sfxAudioClip;
    }

#if UNITY_EDITOR
    public static class AudioDataEditorHooks
    {
        [DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            string assetPath = SessionState.GetString(Const.AUDIO_PENDING_SYNC_KEY, string.Empty);
            if (string.IsNullOrEmpty(assetPath))
            {
                return;
            }
            SessionState.EraseString(Const.AUDIO_PENDING_SYNC_KEY);
            EditorApplication.delayCall += () =>
            {
                AudioData data = AssetDatabase.LoadAssetAtPath<AudioData>(assetPath);
                if (data != null)
                { 
                    data.SyncDefinitions(); 
                }
            };
        }
    }
#endif
}