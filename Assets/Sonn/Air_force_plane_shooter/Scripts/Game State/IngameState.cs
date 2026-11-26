using Cysharp.Threading.Tasks;
using System;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class IngameState : BaseState
    {
        private bool m_isEndLevel;
        private bool m_isWin;
        private bool m_isChangingState;

        private Player m_player;
        private UIGameplay m_uiGameplay;
        private UISetting m_uiSetting;
        private UIWin m_uiWin;
        private UILose m_uiLose;
        private UITransition m_uiTransition;

        public override void Initialize()
        {
            base.Initialize();
            m_uiGameplay = UIManager.Instance.GetView<UIGameplay>();
            m_uiSetting = UIManager.Instance.GetView<UISetting>();
            m_uiWin = UIManager.Instance.GetView<UIWin>();
            m_uiLose = UIManager.Instance.GetView<UILose>();
            m_uiTransition = UIManager.Instance.GetView<UITransition>();
        }

        public override async UniTask Start()
        {
            await base.Start();
            m_isEndLevel = false;
            m_isChangingState = false;
            m_uiGameplay.SetAction(HandleSettingClicked, HandleShowWinClicked, HandleShowLoseClicked);
            m_uiGameplay.Show();
            StartBattleAfterTransition().Forget(); // không await: transition đang chờ IsStateReady của Start()
        }

        public override void Exit()
        {
            StopBattle();
            m_uiGameplay.SetAction();
            m_uiGameplay.Hide();

            m_uiWin.SetAction();
            m_uiWin.Hide();

            m_uiLose.SetAction();
            m_uiLose.Hide();

            // Thắng thì sang level kế (data tự loop trong WaveController.GetLevelData); làm sau khi ẩn UIGameplay để không nhảy số level trên màn hình
            if (m_isWin)
            {
                m_isWin = false;
                Pref.Level++;
            }

            base.Exit();
        }

        private async UniTaskVoid StartBattleAfterTransition()
        {
            var token = GetCancellationTokenInState();

            // chờ transition reveal xong
            await UniTask.WaitUntil(() => !m_uiTransition.IsPlaying, cancellationToken: token);

            StartBattle();
        }

        private void StartBattle()
        {
            InputManager.Instance.ShowJoystick();
            Player player = SpawnController.Instance.SpawnPlayer();
            player.SetControlEnabled(true);
            m_player = player;
            m_player.OnDied += HandlePlayerDied;
            WaveController.OnLevelCompleted += HandleLevelCompleted;
            WaveController.Instance.StartLevel();
        }

        private void StopBattle()
        {
            WaveController.OnLevelCompleted -= HandleLevelCompleted;
            if (m_player != null)
            {
                m_player.OnDied -= HandlePlayerDied;
                m_player = null;
            }
            WaveController.Instance.StopLevel();
            SpawnController.Instance.DespawnAllEnemies();   // dọn enemy còn sót
            InputManager.Instance.HideJoystick();
            SpawnController.Instance.DespawnPlayer();
        }

        private void HandleSettingClicked()
        {
            m_uiSetting.ShowByAlpha();
            AudioManager.Instance.PlaySFX(SoundType.BUTTON_CLICK);
        }

        private void HandleLevelCompleted() => EndLevelAsync(true).Forget();

        private void HandlePlayerDied() => EndLevelAsync(false).Forget();

        private void HandleShowWinClicked() => EndLevelAsync(true).Forget();

        private void HandleShowLoseClicked() => EndLevelAsync(false).Forget();

        private async UniTaskVoid EndLevelAsync(bool isWin)
        {
            if (m_isEndLevel)
            {
                return;
            }
            m_isEndLevel = true;
            m_isWin = isWin;
            WaveController.Instance.PauseLevel();   // dừng spawn nhưng giữ nguyên enemy, chỉ release khi về mainmenu
            InputManager.Instance.HideJoystick();
            m_player.SetControlEnabled(false);

            // chờ hiệu ứng nổ / bay ra; hủy tự động nếu thoát state
            await UniTask.Delay(TimeSpan.FromSeconds(Const.END_LEVEL_DELAY), cancellationToken: GetCancellationTokenInState());

            if (isWin)
            {
                m_uiWin.SetAction(HandleBackToMainmenu);
                m_uiWin.Show();
                m_uiWin.PlayWinSequence();
            }
            else
            {
                m_uiLose.SetAction(HandleBackToMainmenu);
                m_uiLose.ShowByAlpha();
            }
        }

        private void HandleBackToMainmenu()
        {
            if (m_isChangingState)
            {
                return;
            }
            m_isChangingState = true;
            AudioManager.Instance.PlaySFX(SoundType.BUTTON_CLICK);
            m_uiTransition.TransitionToGamePlay(
                () => RequestStateChange(GameState.MainmenuState),
                null,
                () => GameManager.Instance.CurrentState == GameState.MainmenuState && GameManager.Instance.IsStateReady);
        }
    }
}