using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public class LoadingState : BaseState
    {
        private UILoading m_uiLoading;

        public override void Initialize()
        {
            base.Initialize();
            m_uiLoading = UIManager.Instance.GetView<UILoading>();
        }

        public override async UniTask Start()
        {
            await base.Start();
            m_uiLoading.Show();

            var ct = GetCancellationTokenInState();
            float startTime = Time.realtimeSinceStartup;

            var prewarmTask = DoPrewarm(ct);

            while (true)
            {
                float t = Mathf.Clamp01((Time.realtimeSinceStartup - startTime) / Const.LOADING_DURATION);
                bool prewarmDone = prewarmTask.Status != UniTaskStatus.Pending;

                // hết giờ mà prewarm chưa xong thì giữ ở 99%, không báo 100% khi chưa thật sự xong
                if (t >= 1f && !prewarmDone)
                {
                    m_uiLoading.SetProgress(0.99f);
                }
                else
                {
                    m_uiLoading.SetProgress(t);
                    if (t >= 1f)
                    {
                        break;
                    }
                }

                await UniTask.Yield(ct);
            }

            await prewarmTask; // để bắt exception nếu prewarm lỗi

            await UniTask.Delay((int)(Const.LOADING_HOLD_AT_100 * 1000), DelayType.Realtime, cancellationToken: ct);

            RequestStateChange(GameState.MainmenuState);
        }

        public override void Exit()
        {
            m_uiLoading.HideByAlpha();
            base.Exit();
        }

        /// <summary>
        /// Prewarm các object pool trong thời gian loading để tránh Instantiate spike khi gameplay bắt đầu.
        /// Thêm các lời gọi PrewarmAsync tại đây khi có prefab cần prewarm.
        /// </summary>
        private async UniTask DoPrewarm(CancellationToken ct)
        {
            // Ví dụ: await VFXManager.PrewarmAsync(VFXType.SomeEffect, 10, perFrame: 4, ct);
            // Ví dụ: await OBJ_Pool.PrewarmAsync(somePrefab, 20, perFrame: 5, ct);
            await UniTask.CompletedTask;
        }
    }
}
