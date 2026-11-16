using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UniRx;
using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    public class BaseState : IState
    {
        // token dùng chung cho toàn game (set 1 lần từ GameManager)
        private static CancellationToken m_cancellationTokenInGame;

        // token riêng cho state, tạo mới mỗi lần Start, hủy khi Exit
        private CancellationTokenSource m_cancellationTokenSourceInState;

        /// <summary>
        /// số lần state này được Start
        /// </summary>
        protected int LoopCount;

        /// <summary>
        /// true khi state đã kết thúc -> bỏ qua Update / Exit / RequestStateChange
        /// </summary>
        protected bool AlreadyDone;

        /// <summary>
        /// thông báo khi state hoàn thành
        /// </summary>
        protected Subject<int> CloseNotify;

        public static void SetCancellationTokenInGame(CancellationToken cancellationToken)
        {
            m_cancellationTokenInGame = cancellationToken;
        }

        public IObservable<int> OnRequestStateChange()
        {
            // tạo sẵn để GameManager subscribe được cả trước khi Start
            CloseNotify ??= new Subject<int>();
            return CloseNotify;
        }

        public virtual void Initialize()
        {
            LoopCount = 0;
        }

        public virtual async UniTask Start()
        {
            AlreadyDone = false;
            LoopCount++;

            // giữ Subject nếu đã có người subscribe, chỉ tạo mới khi chưa có (sau Exit sẽ là null)
            CloseNotify ??= new Subject<int>();

            // token riêng của state
            m_cancellationTokenSourceInState = new CancellationTokenSource();

            await UniTask.Yield();
        }

        public virtual void Update()
        {
            if (AlreadyDone)
            {
                return;
            }
        }

        public virtual void Exit()
        {
            Cleanup();
        }

        public virtual void Dispose()
        {
            Cleanup();
        }

        private void Cleanup()
        {
            if (AlreadyDone)
            {
                return;
            }
            AlreadyDone = true;
            if (CloseNotify != null)
            {
                CloseNotify.Dispose();
                CloseNotify = null;
            }
            if (m_cancellationTokenSourceInState != null)
            {
                m_cancellationTokenSourceInState.Cancel();
                m_cancellationTokenSourceInState.Dispose();
                m_cancellationTokenSourceInState = null;
            }
        }

        public CancellationToken GetCancellationTokenInState()
        {
            return m_cancellationTokenSourceInState != null
                ? m_cancellationTokenSourceInState.Token
                : CancellationToken.None;
        }

        public CancellationToken GetCancellationTokenInGame()
        {
            return m_cancellationTokenInGame;
        }

        /// <summary>
        /// yêu cầu chuyển state tiếp theo
        /// </summary>
        private void RequestStateChange(int result)
        {
            if (AlreadyDone)
            {
                return;
            }
            if (result == 0)
            {
                return;
            }
            if (CloseNotify == null)
            {
                return;
            }
            CloseNotify.OnNext(result);
        }

        /// <summary>
        /// yêu cầu chuyển sang state đích, kiểm tra theo stateMatrix của GameManager
        /// </summary>
        protected void RequestStateChange(GameState target)
        {
            if (AlreadyDone)
            {
                return;
            }
            int result = GameManager.Instance.GetResultToState(target);
            if (result == 0)
            {
                Debug.LogWarning($"[BaseState] {GetType().Name} không có đường chuyển tới {target} trong stateMatrix");
                return;
            }
            RequestStateChange(result);
        }
    }
}