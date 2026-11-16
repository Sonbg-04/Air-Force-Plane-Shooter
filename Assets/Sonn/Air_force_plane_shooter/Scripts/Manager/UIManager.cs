using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    public class UIManager : SingletonMonoBehaviour<UIManager>
    {
        [Header("UI References")]
        [SerializeField] private List<BaseView> m_views;

        private bool m_isInitialized;
        private Dictionary<Type, BaseView> m_viewMap;

        public async UniTask Initialize(CancellationToken cancellationToken)
        {
            if (m_isInitialized)
            {
                return;
            }
            m_viewMap = new Dictionary<Type, BaseView>(m_views.Count);
            foreach (var item in m_views)
            {
                m_viewMap[item.GetType()] = item;
                item.Initialize(cancellationToken);
            }
            await UniTask.Yield(PlayerLoopTiming.Update);
            m_isInitialized = true;
            Debug.Log("UIManager initialized", this);
        }

        public T GetView<T>() where T : BaseView
        {
            if (m_viewMap != null && m_viewMap.TryGetValue(typeof(T), out BaseView view))
            {
                return view as T;
            }
            foreach (var item in m_views)
            {
                if (item is T targetView)
                {
                    return targetView;
                }
            }
            Debug.LogWarning($"Không tìm thấy View: {typeof(T).Name}", this);
            return null;
        }
    }
}
