using Cysharp.Threading.Tasks;

namespace Sonn.Air_force_plane_shooter
{
    public class MainmenuState : BaseState
    {
        private bool m_isChangingState;

        private UIMainmenu m_uiMainmenu;
        private UISetting m_uiSetting;

        public override void Initialize()
        {
            base.Initialize();
            m_uiMainmenu = UIManager.Instance.GetView<UIMainmenu>();
            m_uiSetting = UIManager.Instance.GetView<UISetting>();
        }

        public override async UniTask Start()
        {
            await base.Start();
            m_isChangingState = false;
            m_uiMainmenu.SetAction(HandleSettingClicked, HandlePlayGameClicked);
            m_uiMainmenu.Show();
        }
        
        public override void Exit()
        {
            m_uiMainmenu.SetAction();
            m_uiMainmenu.Hide();
            base.Exit();
        }

        private void HandleSettingClicked()
        {
            m_uiSetting.ShowByAlpha();
            AudioManager.Instance.PlaySFX(SoundType.BUTTON_CLICK);
        }
        
        private void HandlePlayGameClicked()
        {
            if (m_isChangingState)
            {
                return;
            }
            m_isChangingState = true;
            RequestStateChange(GameState.IngameState);
            AudioManager.Instance.PlaySFX(SoundType.BUTTON_PLAY_GAME_CLICK);
        }
    }
}
