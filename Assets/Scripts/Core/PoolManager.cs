using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Implement on pooled components to reset state.</summary>
    public interface IPoolable
    {
        void OnSpawned();
        void OnDespawned();
    }

    /// <summary>Added automatically to every pooled instance.</summary>
    public class PooledObject : MonoBehaviour
    {
        [HideInInspector] public GameObject sourcePrefab;
        [HideInInspector] public bool inPool;
    }

    /// <summary>Simple per-prefab object pool (GDD 16.1: pooling for projectiles, enemies, coins, effects).</summary>
    public class PoolManager : MonoBehaviour
    {
        static PoolManager instance;

        readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
        readonly Dictionary<GameObject, Transform> containers = new Dictionary<GameObject, Transform>();
        readonly List<IPoolable> poolableBuffer = new List<IPoolable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        static PoolManager Instance
        {
            get
            {
                if (instance == null)
                    instance = new GameObject("PoolManager").AddComponent<PoolManager>();
                return instance;
            }
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(this); return; }
            instance = this;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            if (prefab == null) return null;
            GameObject go = Spawn(prefab.gameObject, position, rotation);
            return go.GetComponent<T>();
        }

        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            PoolManager pm = Instance;
            if (!pm.pools.TryGetValue(prefab, out Stack<GameObject> stack))
            {
                stack = new Stack<GameObject>();
                pm.pools.Add(prefab, stack);
                Transform container = new GameObject("Pool_" + prefab.name).transform;
                container.SetParent(pm.transform, false);
                pm.containers.Add(prefab, container);
            }

            GameObject go = null;
            while (stack.Count > 0 && go == null) go = stack.Pop();

            if (go == null)
            {
                go = Instantiate(prefab, position, rotation, pm.containers[prefab]);
                go.name = prefab.name;
                PooledObject po = go.GetComponent<PooledObject>();
                if (po == null) po = go.AddComponent<PooledObject>();
                po.sourcePrefab = prefab;
            }
            else
            {
                go.transform.SetPositionAndRotation(position, rotation);
                go.SetActive(true);
            }

            go.GetComponent<PooledObject>().inPool = false;
            pm.poolableBuffer.Clear();
            go.GetComponents(pm.poolableBuffer);
            foreach (IPoolable p in pm.poolableBuffer) p.OnSpawned();
            return go;
        }

        public static void Despawn(GameObject go)
        {
            if (go == null) return;
            PooledObject po = go.GetComponent<PooledObject>();
            if (po == null || instance == null || po.sourcePrefab == null)
            {
                Destroy(go);
                return;
            }
            if (po.inPool) return;

            po.inPool = true;
            instance.poolableBuffer.Clear();
            go.GetComponents(instance.poolableBuffer);
            foreach (IPoolable p in instance.poolableBuffer) p.OnDespawned();
            go.SetActive(false);
            instance.pools[po.sourcePrefab].Push(go);
        }
    }
}
