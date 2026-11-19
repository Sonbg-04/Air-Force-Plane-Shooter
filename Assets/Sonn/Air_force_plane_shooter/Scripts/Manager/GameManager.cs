using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UniRx;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    public enum GameState
    {
        None,           // trạng thái trước khi vào state đầu tiên
        LoadingState,
        TutorialState,
        MainmenuState,
        IngameState,
    }

    public class GameManager : SingletonMonoBehaviour<GameManager>
    {
        private IState m_currentIState;
        private GameState m_currentState;
        private GameState m_nextState;
        private GameState m_lastState;

        // subscription của state hiện tại, dispose khi thoát state
        private IDisposable m_stateSubscription;

        private bool m_initialized;
        private Dictionary<GameState, IState> m_stateMap;

        public GameState CurrentState => m_currentState;
        public GameState NextState => m_nextState;
        public GameState LastState => m_lastState;
        public IState CurrentIState => m_currentIState;

        private bool m_isStateReady;

        /// <summary>
        /// true khi state hiện tại đã chạy xong Start() (load xong, UI đã sẵn sàng)
        /// </summary>
        public bool IsStateReady => m_isStateReady;

        public T GetCurrentStateClass<T>() where T : class, IState
        {
            return m_currentIState as T;
        }

        public IState GetStateWithKey(GameState state)
        {
            return m_stateMap[state];
        }

        private void Start()
        {
            // token tự hủy khi GameManager bị destroy, cũng là token "in game" của mọi state
            Install(this.GetCancellationTokenOnDestroy()).Forget();
        }

        // result từ state là 1-based: result 1 -> phần tử đầu tiên của mảng
        // ví dụ: RequestStateChange(1) ở LoadingState -> MainmenuState
        private readonly Dictionary<GameState, GameState[]> m_stateMatrix = new()
        {
            { GameState.LoadingState,  new[] { GameState.MainmenuState } },  //, GameState.TutorialState } }, để sau này làm Tutorial
            // { GameState.TutorialState, new[] { GameState.IngameState } }, để sau này làm Tutorial
            { GameState.MainmenuState, new[] { GameState.IngameState } },
            { GameState.IngameState,   new[] { GameState.MainmenuState } },
        };

        private Dictionary<GameState, IState> CreateStateMap()
        {
            var map = new Dictionary<GameState, IState>
            {
                { GameState.None, new BaseState() },
                { GameState.LoadingState, new LoadingState() },
                //{ GameState.TutorialState, new TutorialState() }, để sau này làm Tutorial
                { GameState.MainmenuState, new MainmenuState() },
                { GameState.IngameState, new IngameState() }
            };
            return map;
        }

        private async UniTask Install(CancellationToken cancellationToken)
        {
            BaseState.SetCancellationTokenInGame(cancellationToken);
            m_stateMap = CreateStateMap();

            m_currentState = GameState.None;
            m_nextState = GameState.LoadingState;
            m_currentIState = null;

            // Khởi tạo UI trước để các state có thể cache view reference trong Initialize()
            await UIManager.Instance.Initialize(cancellationToken);

            foreach (var state in m_stateMap.Values)
            {
                state.Initialize();
            }

            m_initialized = true;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            // chỉ dọn tài nguyên, không gọi Exit() vì Exit() thường động vào UI vốn có thể đã bị hủy
            m_stateSubscription?.Dispose();
            m_stateSubscription = null;
            m_currentIState = null;
            if (m_stateMap != null)
            {
                foreach (var state in m_stateMap.Values)
                {
                    state.Dispose();
                }
            }
            m_initialized = false;
        }

        private void Update()
        {
            if (!m_initialized)
            {
                return;
            }
            if (m_nextState != m_currentState)
            {
                ChangeState();
                return;
            }
            m_currentIState?.Update();
        }

        private void ChangeState()
        {
            EndCurrentState();
            StartState(m_nextState);
        }

        private void StartState(GameState nextState)
        {
            m_isStateReady = false;
            m_currentState = nextState;
            if (!m_stateMap.TryGetValue(m_currentState, out var state))
            {
                Debug.LogWarning($"[GameManager] state not found: {m_currentState}");
                m_isStateReady = true;
                return;
            }
            m_currentIState = state;
            m_stateSubscription = m_currentIState.OnRequestStateChange().Subscribe(result =>
            {
                m_nextState = GetNextState(m_currentState, result);
            });

            // không await: Start của state có thể chạy lâu (delay, load...), không được chặn Update
            RunStateStart(m_currentIState, nextState).Forget();

            Debug.Log("state current: " + m_currentState);
        }

        private async UniTaskVoid RunStateStart(IState state, GameState startedState)
        {
            await state.Start();

            // chỉ đánh dấu ready nếu state này vẫn là state hiện tại (chưa bị đổi sang state khác)
            if (m_currentState == startedState && m_currentIState == state)
            {
                m_isStateReady = true;
            }
        }

        private void EndCurrentState()
        {
            m_lastState = m_currentState;
            m_stateSubscription?.Dispose();
            m_stateSubscription = null;
            if (m_currentIState != null)
            {
                m_currentIState.Exit();
                m_currentIState = null;
            }
        }

        /// <summary>
        /// đổi state đích thành result (1-based) theo stateMatrix của state hiện tại
        /// trả về 0 nếu state hiện tại không được phép chuyển tới state đích
        /// </summary>
        public int GetResultToState(GameState target)
        {
            if (!m_stateMatrix.TryGetValue(m_currentState, out var stateList))
            {
                return 0;
            }
            int index = Array.IndexOf(stateList, target);
            return index < 0 ? 0 : index + 1;
        }

        private GameState GetNextState(GameState state, int result)
        {
            if (result == 0)
            {
                return m_currentState;
            }
            result--;
            if (!m_stateMatrix.TryGetValue(state, out var stateList))
            {
                return m_currentState;
            }
            if (result < 0 || result >= stateList.Length)
            {
                return m_currentState;
            }
            return stateList[result];
        }
    }
}