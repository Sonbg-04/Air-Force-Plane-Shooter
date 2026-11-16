using Cysharp.Threading.Tasks;
using System;
using System.Threading;

namespace Sonn.Air_force_plane_shooter
{
    public interface IState
    {
        /// <summary>
        /// request change state
        /// </summary>
        IObservable<int> OnRequestStateChange();

        /// <summary>
        /// init state
        /// </summary>
        void Initialize();

        /// <summary>
        /// start state
        /// </summary>
        UniTask Start();

        /// <summary>
        /// update state
        /// </summary>
        void Update();

        /// <summary>
        /// exit state
        /// </summary>
        void Exit();

        /// <summary>
        /// destroy state
        /// </summary>
        void Dispose();

        /// <summary>
        /// create cancellationtoken in state
        /// </summary>
        CancellationToken GetCancellationTokenInState();

        /// <summary>
        /// create cancellationtoken in game
        /// </summary>
        CancellationToken GetCancellationTokenInGame();
    }
}