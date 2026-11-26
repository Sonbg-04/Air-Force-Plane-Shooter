namespace Sonn.Air_Force_Plane_Shooter
{
    public class Const
    {
        #region LOADING DOTWEEN ANIMATION
        public const float ROTATE_DURATION = 1.1f;
        public const float LOADING_DURATION = 5f;
        public const float LOADING_HOLD_AT_100 = 0.5f;   // thời gian giữ ở 100% trước khi đổi state
        #endregion

        #region ANIMATION BUTTON CLICK
        public const float PRESSED_SCALE = 0.9f;
        public const float PRESS_DURATION = 0.08f;
        public const float RELEASE_DURATION = 0.25f;
        #endregion

        #region SETTINGS KEY SAVE DATA
        public const string SETTING_MUSIC_KEY = "Setting_Music";
        public const string SETTING_SOUND_KEY = "Setting_Sound";
        public const string SETTING_HAPTICS_KEY = "Setting_Haptics";
        #endregion

        #region SETTINGS DOTWEEN ANIMATION
        public const float MOVE_DURATION = 0.25f;
        #endregion

        #region AUDIO DATA
        public const string AUDIO_MANAGER_SCRIPT_NAME = "AudioManager";
        public const string AUDIO_PENDING_SYNC_KEY = "AudioData_PendingSyncGuid";
        public const string MUSIC_ENUM_NAME = "MusicType";
        public const string SOUND_ENUM_NAME = "SoundType";
        #endregion

        #region VFX DATA
        public const string VFX_MANAGER_SCRIPT_NAME = "VFXManager";
        public const string VFX_PENDING_SYNC_KEY = "VFXData_PendingSyncGuid";
        #endregion

        #region LEVEL DATA
        public const string LEVEL_INDEX_KEY = "Level_Index";
        #endregion

        #region TAG
        public const string PLAYER_TAG = "Player";
        #endregion

        #region OTHER
        public const float END_LEVEL_DELAY = 1f;
        #endregion
    }
}