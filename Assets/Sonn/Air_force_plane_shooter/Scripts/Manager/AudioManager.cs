using System.Collections.Generic;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public enum MusicType
    {
    }

    public enum SoundType
    {
        BUTTON_CLICK,
        BUTTON_PLAY_GAME_CLICK,
        LOSE,
        SHOW_POPUP,
        WIN_1,
        WIN_2,
    }

    public class AudioManager : SingletonMonoBehaviour<AudioManager>
    {
        [SerializeField] private AudioData m_audioData;
        [SerializeField] private AudioSource m_musicSource;
        [SerializeField] private AudioSource m_sfxSource;

        private readonly Dictionary<MusicType, AudioClip> m_musicClips = new();
        private readonly Dictionary<SoundType, AudioClip> m_sfxClips = new();

        private MusicType? m_currentMusic;

        protected override void Awake()
        {
            base.Awake();
            BuildLookup();                        
        }

        private void OnEnable()
        {
            Pref.OnSettingChanged += OnSettingChanged;
        }

        private void OnDisable()
        {
            Pref.OnSettingChanged -= OnSettingChanged;
        }

        public void PlayMusic(MusicType musicType)
        {
            if (m_musicSource == null)
            {
                Debug.LogError("[AudioManager] Music AudioSource is not assigned.");
                return;
            }
            if (!m_musicClips.TryGetValue(musicType, out AudioClip clip) || clip == null)
            {
                Debug.LogWarning($"[AudioManager] No AudioClip assigned for music '{musicType}'.");
                return;
            }
            m_currentMusic = musicType;
            if (m_musicSource.clip != clip)
            {
                m_musicSource.clip = clip;
            }
            if (!Pref.IsMusicOn)
            {
                m_musicSource.Stop();
                return;
            }
            if (!m_musicSource.isPlaying)
            {
                m_musicSource.Play();
            }
        }

        public void PlaySFX(SoundType soundType, bool useHaptic = true)
        {
            if (useHaptic)
            {
                HapticController.Play(HapticType.Selection);
            }
            if (m_sfxSource == null) 
            {
                return; 
            }
            if (!Pref.IsSoundOn)
            {
                return;
            }
            if (!m_sfxClips.TryGetValue(soundType, out AudioClip clip) || clip == null) 
            {
                return; 
            }
            m_sfxSource.PlayOneShot(clip);
        }

        private void BuildLookup()
        {
            m_musicClips.Clear();
            m_sfxClips.Clear();
            if (m_audioData == null)
            {
                Debug.LogError("[AudioManager] AudioData is not assigned.");
                return;
            }
            foreach (MusicAudioDefinition def in m_audioData.musicAudioDefinitions)
            {
                m_musicClips.TryAdd(def.musicType, def.musicAudioClip);
            }
            foreach (SoundAudioDefinition def in m_audioData.sfxAudioDefinitions)
            {
                m_sfxClips.TryAdd(def.sfxType, def.sfxAudioClip);
            }
        }

        private void OnSettingChanged(SettingType type, bool isOn)
        {
            if (type != SettingType.Music || m_musicSource == null)
            {
                return;
            }
            if (isOn)
            {
                if (m_currentMusic.HasValue)
                {
                    PlayMusic(m_currentMusic.Value);
                }
            }
            else
            {
                m_musicSource.Stop();
            }
        }
    }
}