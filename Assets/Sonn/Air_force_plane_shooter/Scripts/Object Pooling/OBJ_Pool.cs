using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Sonn.Air_Force_Plane_Shooter
{
    /// <summary>
    /// Implement interface này trên object được pool để nhận callback khi spawn/despawn.
    /// </summary>
    public interface IPoolable
    {
        void OnSpawn();
        void OnDespawn();
    }

    /// <summary>
    /// Component tự gắn vào mỗi instance do pool tạo ra.
    /// Biết instance thuộc pool nào và tự thu hồi khi bị SetActive(false).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoolMember : MonoBehaviour
    {
        internal OBJ_Pool.Pool pool;
        internal bool isFree;
        internal int version; // tăng mỗi lần spawn, dùng cho Release có delay

        private void OnDisable()
        {
            // SetActive(false) thủ công vẫn trả object về pool.
            // Chỉ xử lý khi chính object này bị tắt (không phải do cha bị tắt).
            if (pool == null || isFree || gameObject.activeSelf)
            {
                return;
            }
            pool.Reclaim(this);
        }
    }

    /// <summary>
    /// Object pool singleton.
    /// Get / Release là cặp dùng chính. Prewarm để tạo sẵn, Flush để dọn khi reset.
    /// </summary>
    public class OBJ_Pool : SingletonMonoBehaviour<OBJ_Pool>
    {
        // ------------------------------------------------------------------
        // Pool cho 1 prefab
        // ------------------------------------------------------------------
        internal sealed class Pool
        {
            private readonly OBJ_Pool m_owner;
            private readonly GameObject m_prefab;
            private readonly Vector3 m_prefabLocalPos;
            private readonly Vector3 m_prefabScale;
            private readonly Vector2 m_anchorMin;
            private readonly Vector2 m_anchorMax;
            private readonly Vector2 m_pivot;
            private readonly Vector2 m_sizeDelta;
            private readonly Vector3 m_anchoredPos3D;
            private readonly Quaternion m_prefabRotation;
            private readonly bool m_isRect;
            private readonly List<GameObject> m_all = new();
            private readonly Stack<PoolMember> m_frees = new();

            public Pool(OBJ_Pool owner, GameObject prefab)
            {
                m_owner = owner;
                m_prefab = prefab;
                m_prefabLocalPos = prefab.transform.localPosition;
                m_prefabScale = prefab.transform.localScale;
                m_prefabRotation = prefab.transform.localRotation;

                if (prefab.transform is RectTransform rect)
                {
                    m_isRect = true;
                    m_anchorMin = rect.anchorMin;
                    m_anchorMax = rect.anchorMax;
                    m_pivot = rect.pivot;
                    m_sizeDelta = rect.sizeDelta;
                    m_anchoredPos3D = rect.anchoredPosition3D;
                }
            }

            private PoolMember Create()
            {
                GameObject go = Instantiate(m_prefab, m_owner.transform);
                PoolMember member = go.GetComponent<PoolMember>();
                if (member == null)
                {
                    member = go.AddComponent<PoolMember>();
                }
                member.pool = this;
                m_all.Add(go);
                return member;
            }

            public void Prewarm(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    PoolMember m = Create();
                    m.isFree = true;
                    m.gameObject.SetActive(false);
                    m_frees.Push(m);
                }
            }

            public GameObject Spawn(Transform parent, bool usePose, Vector3 pos, Quaternion rot)
            {
                PoolMember member = null;
                while (m_frees.Count > 0)
                {
                    PoolMember m = m_frees.Pop();
                    if (m != null) // bỏ qua object đã bị Destroy
                    {
                        member = m;
                        break;
                    }
                }
                if (member == null)
                {
                    member = Create();
                }
                Transform t = member.transform;
                t.SetParent(parent != null ? parent : null, false);

                // Reset transform về trạng thái prefab (tránh dính trạng thái lần dùng trước)
                t.localScale = m_prefabScale;
                t.localRotation = m_prefabRotation;

                // Reset RectTransform layout (anchors, pivot, size) for pooled UI
                if (m_isRect && t is RectTransform rt)
                {
                    rt.anchorMin = m_anchorMin;
                    rt.anchorMax = m_anchorMax;
                    rt.pivot = m_pivot;
                    rt.sizeDelta = m_sizeDelta;
                }

                if (usePose)
                {
                    t.SetPositionAndRotation(pos, rot);
                }
                else if (m_isRect && t is RectTransform rt2)
                {
                    // Restore prefab anchored position for UI
                    rt2.anchoredPosition3D = m_anchoredPos3D;
                }
                else if (t is not RectTransform)
                {
                    t.localPosition = m_prefabLocalPos;
                }
                member.isFree = false;
                member.version++;
                member.gameObject.SetActive(true);

                // Local list instead of shared m_buffers
                Notify(member, true);
                return member.gameObject;
            }

            // Trả về pool chủ động (gọi từ Release)
            public void Despawn(PoolMember member)
            {
                if (member.isFree)
                {
                    return;
                }
                NotifyDespawn(member);
                member.isFree = true;
                member.transform.SetParent(m_owner.transform, false);
                member.gameObject.SetActive(false);
                m_frees.Push(member);
            }

            // Trả về pool khi object tự bị SetActive(false) (gọi từ PoolMember.OnDisable)
            public void Reclaim(PoolMember member)
            {
                NotifyDespawn(member);
                member.isFree = true;
                m_frees.Push(member); // không SetParent trong OnDisable cho an toàn, Spawn sẽ gắn lại parent
            }

            private void NotifyDespawn(PoolMember member)
            {
                // Local list instead of shared m_buffers
                Notify(member, false);
            }

            // Reentrancy-safe callback dispatch (OnSpawn/OnDespawn may call Get/Release on the same pool)
            private static void Notify(PoolMember member, bool spawn)
            {
                List<IPoolable> buffer = UnityEngine.Pool.ListPool<IPoolable>.Get();
                member.GetComponents(buffer);
                for (int i = 0; i < buffer.Count; i++)
                {
                    if (spawn)
                    {
                        buffer[i].OnSpawn();
                    }
                    else
                    {
                        buffer[i].OnDespawn();
                    }
                }
                UnityEngine.Pool.ListPool<IPoolable>.Release(buffer);
            }

            public void ReleaseAll()
            {
                for (int i = m_all.Count - 1; i >= 0; i--)
                {
                    GameObject go = m_all[i];
                    if (go == null)
                    {
                        m_all.RemoveAt(i);
                        continue;
                    }
                    PoolMember m = go.GetComponent<PoolMember>();
                    if (m != null && !m.isFree)
                    {
                        Despawn(m);
                    }
                }
            }

            public void DestroyAll()
            {
                foreach (GameObject go in m_all)
                {
                    if (go != null)
                    {
                        Destroy(go);
                    }
                }
                m_all.Clear();
                m_frees.Clear();
            }
        }

        // Dữ liệu instance (chết cùng singleton, không bị stale khi đổi scene/reload)
        private readonly Dictionary<GameObject, Pool> m_pools = new();

        private static Pool GetPool(GameObject prefab)
        {
            if (prefab == null)
            {
                Debug.LogError("[OBJ_Pool] Prefab is null.");
                return null;
            }
            OBJ_Pool inst = Instance;
            if (inst == null)
            {
                return null;
            }
            if (!inst.m_pools.TryGetValue(prefab, out Pool pool))
            {
                pool = new Pool(inst, prefab);
                inst.m_pools.Add(prefab, pool);
            }
            return pool;
        }

        // ------------------------------------------------------------------
        // API
        // ------------------------------------------------------------------

        /// <summary>Tạo sẵn <paramref name="count"/> object (đang tắt) để tránh giật khi Instantiate lúc chơi.</summary>
        public static void Prewarm(GameObject prefab, int count)
        {
            GetPool(prefab)?.Prewarm(count);
        }

        /// <summary>Prewarm trải đều qua nhiều frame (mỗi frame <paramref name="perFrame"/> object) để không spike khi loading.</summary>
        public static async UniTask PrewarmAsync(GameObject prefab, int count, int perFrame = 4, CancellationToken ct = default)
        {
            Pool pool = GetPool(prefab);
            if (pool == null)
            {
                return;
            }
            perFrame = Mathf.Max(1, perFrame);
            while (count > 0)
            {
                int n = Mathf.Min(perFrame, count);
                pool.Prewarm(n);
                count -= n;
                if (count > 0)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);

                    // Stop if the pool was flushed (or the singleton destroyed) while waiting,
                    // otherwise we would keep creating orphan objects in a pool that is no longer registered.
                    OBJ_Pool inst = Instance;
                    if (inst == null || !inst.m_pools.TryGetValue(prefab, out Pool current) || current != pool)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>Lấy 1 object từ pool (đã SetActive(true)).</summary>
        public static GameObject Get(GameObject prefab, Transform parent = null)
        {
            return GetPool(prefab)?.Spawn(parent, false, default, default);
        }

        /// <summary>Lấy 1 object và đặt vị trí/góc xoay (world space).</summary>
        public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            return GetPool(prefab)?.Spawn(parent, true, position, rotation);
        }

        /// <summary>Lấy 1 object và trả về luôn component T.</summary>
        public static T Get<T>(T prefab, Transform parent = null) where T : Component
        {
            // log a clear error instead of throwing on prefab.gameObject
            if (prefab == null)
            {
                Debug.LogError("[OBJ_Pool] Prefab is null.");
                return null;
            }
            GameObject go = Get(prefab.gameObject, parent);
            return go != null ? go.GetComponent<T>() : null;
        }

        /// <summary>Trả object về pool. Nếu object không do pool tạo ra thì Destroy.</summary>
        public static void Release(GameObject go)
        {
            if (go == null)
            {
                return;
            }
            PoolMember member = go.GetComponent<PoolMember>();
            if (member == null || member.pool == null)
            {
                Debug.LogWarning($"[OBJ_Pool] '{go.name}' is not pooled -> Destroy.", go);
                Destroy(go);
                return;
            }
            member.pool.Despawn(member);
        }

        public static void Release(Component c)
        {
            if (c != null)
            {
                Release(c.gameObject);
            }
        }

        /// <summary>
        /// Trả object về pool sau <paramref name="delay"/> giây (fire-and-forget bằng UniTask).
        /// An toàn nếu object bị Destroy hoặc bị spawn lại trong lúc chờ.
        /// </summary>
        public static void Release(GameObject go, float delay, bool ignoreTimeScale = false)
        {
            if (go == null)
            {
                return;
            }
            if (delay <= 0f)
            {
                Release(go);
                return;
            }
            PoolMember member = go.GetComponent<PoolMember>();
            if (member == null || member.pool == null)
            {
                // Keep the delay for non-pooled objects (previously destroyed immediately)
                Debug.LogWarning($"[OBJ_Pool] '{go.name}' is not pooled -> Destroy after {delay}s.", go);
                Destroy(go, delay);
                return;
            }
            ReleaseAsync(member, delay, ignoreTimeScale).Forget();
        }

        private static async UniTask ReleaseAsync(PoolMember member, float delay, bool ignoreTimeScale)
        {
            int version = member.version;
            bool cancelled = await UniTask
                .Delay(TimeSpan.FromSeconds(delay), ignoreTimeScale, PlayerLoopTiming.Update, member.GetCancellationTokenOnDestroy())
                .SuppressCancellationThrow();
            if (cancelled)
            {
                return;
            }

            // Object đã được thu hồi/spawn lại trong lúc chờ -> bỏ qua
            if (member != null && !member.isFree && member.version == version)
            {
                member.pool.Despawn(member);
            }
        }

        /// <summary>Trả tất cả object đang dùng của mọi pool về pool.</summary>
        public static void ReleaseAll()
        {
            OBJ_Pool inst = Instance;
            if (inst == null)
            {
                return;
            }

            // Iterate a snapshot, OnDespawn may call Get() on a new prefab and modify m_pools
            foreach (Pool p in new List<Pool>(inst.m_pools.Values))
            {
                p.ReleaseAll();
            }
        }

        /// <summary>Hủy toàn bộ object trong pool và xóa pool.</summary>
        public static void Flush()
        {
            OBJ_Pool inst = Instance;
            if (inst == null)
            {
                return;
            }
            foreach (Pool p in inst.m_pools.Values)
            {
                p.DestroyAll();
            }
            inst.m_pools.Clear();
        }
    }
}