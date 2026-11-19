using Cysharp.Threading.Tasks;
using System;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class IngameState : BaseState
    {
        private bool m_isEndLevel;
        private bool m_isChangingState;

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
            WaveController.Instance.StartLevel();
        }

        private void StopBattle()
        {
            WaveController.Instance.StopLevel();
            InputManager.Instance.HideJoystick();
            SpawnController.Instance.DespawnPlayer();
        }

        private void HandleSettingClicked()
        {
            m_uiSetting.ShowByAlpha();
            AudioManager.Instance.PlaySFX(SoundType.BUTTON_CLICK);
        }

        private void HandleShowWinClicked()
        {
            if (m_isEndLevel)
            {
                return;
            }
            m_isEndLevel = true;
            m_uiWin.SetAction(HandleBackToMainmenu);
            m_uiWin.Show();
            m_uiWin.PlayWinSequence();
        }

        private void HandleShowLoseClicked()
        {
            if (m_isEndLevel)
            {
                return;
            }
            m_isEndLevel = true;
            m_uiLose.SetAction(HandleBackToMainmenu);
            m_uiLose.ShowByAlpha();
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