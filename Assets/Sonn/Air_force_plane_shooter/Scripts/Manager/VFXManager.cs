using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Sonn.Air_force_plane_shooter
{
    public enum VFXType
    {
    }

    public class VFXManager : SingletonMonoBehaviour<VFXManager>
    {
        [SerializeField] private VFXData m_vfxData;

        private Dictionary<VFXType, GameObject> m_prefabs;

        protected override void Awake()
        {
            base.Awake();
            BuildLookup();
        }

        // ------------------------------------------------------------------
        // Lookup
        // ------------------------------------------------------------------

        private void BuildLookup()
        {
            m_prefabs = new Dictionary<VFXType, GameObject>();
            if (m_vfxData == null || m_vfxData.vFXDefinitions == null)
            {
                Debug.LogError("[VFXManager] VFXData is missing or empty.");
                return;
            }
            foreach (VFXDefinition def in m_vfxData.vFXDefinitions)
            {
                if (def == null)
                {
                    continue;
                }
                if (def.vfxPrefab == null)
                {
                    Debug.LogWarning($"[VFXManager] VFX '{def.fXType}' has no prefab assigned.");
                    continue;
                }
                if (!m_prefabs.TryAdd(def.fXType, def.vfxPrefab))
                {
                    Debug.LogWarning($"[VFXManager] Duplicate VFX '{def.fXType}' in VFXData, using the first one.");
                }
            }
        }

        private GameObject ResolvePrefab(VFXType type)
        {
            if (m_prefabs == null)
            {
                BuildLookup();
            }
            if (m_prefabs.TryGetValue(type, out GameObject prefab) && prefab != null)
            {
                return prefab;
            }
            Debug.LogError($"[VFXManager] No prefab found for VFX '{type}'.");
            return null;
        }

        private static GameObject GetPrefab(VFXType type)
        {
            VFXManager inst = Instance;
            return inst != null ? inst.ResolvePrefab(type) : null;
        }

        // ------------------------------------------------------------------
        // API
        // ------------------------------------------------------------------

        /// <summary>Prewarm <paramref name="count"/> instances of this VFX (inactive) to avoid Instantiate spikes in gameplay.</summary>
        public static void Prewarm(VFXType type, int count)
        {
            GameObject prefab = GetPrefab(type);
            if (prefab != null)
            {
                OBJ_Pool.Prewarm(prefab, count);
            }
        }

        /// <summary>Prewarm spread over several frames, use it while loading.</summary>
        public static async UniTask PrewarmAsync(VFXType type, int count, int perFrame = 4, CancellationToken ct = default)
        {
            GameObject prefab = GetPrefab(type);
            if (prefab != null)
            {
                await OBJ_Pool.PrewarmAsync(prefab, count, perFrame, ct);
            }
        }

        /// <summary>Get a VFX from the pool (already active). The caller is responsible for calling Release.</summary>
        public static GameObject Get(VFXType type, Transform parent = null)
        {
            GameObject prefab = GetPrefab(type);
            return prefab != null ? OBJ_Pool.Get(prefab, parent) : null;
        }

        /// <summary>Get a VFX from the pool at a world position/rotation.</summary>
        public static GameObject Get(VFXType type, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            GameObject prefab = GetPrefab(type);
            return prefab != null ? OBJ_Pool.Get(prefab, position, rotation, parent) : null;
        }

        /// <summary>
        /// Fire-and-forget: spawn the VFX and auto release it after <paramref name="lifetime"/> seconds.
        /// If lifetime &lt;= 0 the VFX is not released automatically.
        /// </summary>
        public static GameObject Play(VFXType type, Vector3 position, Quaternion rotation, float lifetime, Transform parent = null, bool ignoreTimeScale = false)
        {
            GameObject go = Get(type, position, rotation, parent);
            if (go != null && lifetime > 0f)
            {
                OBJ_Pool.Release(go, lifetime, ignoreTimeScale);
            }
            return go;
        }

        /// <summary>Same as above with identity rotation.</summary>
        public static GameObject Play(VFXType type, Vector3 position, float lifetime, Transform parent = null, bool ignoreTimeScale = false)
        {
            return Play(type, position, Quaternion.identity, lifetime, parent, ignoreTimeScale);
        }

        /// <summary>Return the VFX to the pool.</summary>
        public static void Release(GameObject vfx)
        {
            OBJ_Pool.Release(vfx);
        }

        /// <summary>Return the VFX to the pool after a delay.</summary>
        public static void Release(GameObject vfx, float delay, bool ignoreTimeScale = false)
        {
            OBJ_Pool.Release(vfx, delay, ignoreTimeScale);
        }
    }
}