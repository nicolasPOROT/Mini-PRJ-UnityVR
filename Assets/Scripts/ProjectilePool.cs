using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Shared, expandable pool for fruit and bomb projectiles.</summary>
public static class ProjectilePool
{
    private sealed class Pool
    {
        public readonly Stack<GameObject> Inactive = new Stack<GameObject>();
        public Transform Root;
    }

    private static readonly Dictionary<GameObject, Pool> Pools = new Dictionary<GameObject, Pool>();
    private static readonly HashSet<GameObject> Active = new HashSet<GameObject>();
    private static Transform poolRoot;

    public static int ActiveCount => Active.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPoolState()
    {
        Active.Clear();
        Pools.Clear();
        poolRoot = null;
    }

    public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            Debug.LogError("A fruit or bomb prefab is missing from CanonShoot.");
            return null;
        }

        Pool pool = GetPool(prefab);
        GameObject instance = pool.Inactive.Count > 0
            ? pool.Inactive.Pop()
            : CreateInstance(prefab, pool);

        instance.transform.SetParent(null);
        instance.transform.SetPositionAndRotation(position, rotation);
        ResetPhysics(instance);
        Active.Add(instance);
        instance.SetActive(true);
        return instance;
    }

    public static void Return(GameObject instance)
    {
        if (instance == null || !instance.TryGetComponent(out PooledProjectile pooled))
        {
            if (instance != null) DestroyObject(instance);
            return;
        }

        if (!Active.Remove(instance)) return;

        if (!Pools.TryGetValue(pooled.Prefab, out Pool pool) || pool.Root == null)
        {
            instance.SetActive(false);
            DestroyObject(instance);
            return;
        }

        ResetPhysics(instance);
        instance.SetActive(false);
        instance.transform.SetParent(pool.Root);
        pool.Inactive.Push(instance);
    }

    public static void ReturnAll()
    {
        var outstanding = new List<GameObject>(Active);
        foreach (GameObject instance in outstanding)
        {
            Return(instance);
        }
    }

    internal static void ForgetDestroyed(GameObject instance)
    {
        Active.Remove(instance);
    }

    public static IEnumerator CleanupLoop(Transform origin, float interval, float minHeightOffset, float maxDistance)
    {
        var wait = new WaitForSeconds(interval);
        var outside = new List<GameObject>();
        float maxDistanceSquared = maxDistance * maxDistance;

        while (true)
        {
            yield return wait;

            Vector3 center = origin.position;
            foreach (GameObject instance in Active)
            {
                if (instance == null) continue;

                Vector3 offset = instance.transform.position - center;
                float horizontalDistanceSquared = offset.x * offset.x + offset.z * offset.z;
                if (offset.y < minHeightOffset || horizontalDistanceSquared > maxDistanceSquared)
                {
                    outside.Add(instance);
                }
            }

            // Returning an object removes it from Active.
            foreach (GameObject instance in outside)
            {
                if (instance == null || !Active.Contains(instance)) continue;

                if (instance.TryGetComponent(out SliceableObject sliceable))
                {
                    sliceable.ResolveMiss();
                }
                else
                {
                    Return(instance);
                }
            }
            outside.Clear();
        }
    }

    private static Pool GetPool(GameObject prefab)
    {
        // The pool shares the gameplay scene's lifetime and its Addressables handles.
        if (poolRoot == null)
        {
            Pools.Clear();
            poolRoot = new GameObject("Projectile Pool").transform;
        }

        if (!Pools.TryGetValue(prefab, out Pool pool))
        {
            GameObject rootObject = new GameObject(prefab.name + " Pool");
            rootObject.transform.SetParent(poolRoot);
            pool = new Pool { Root = rootObject.transform };
            Pools.Add(prefab, pool);
        }

        return pool;
    }

    private static GameObject CreateInstance(GameObject prefab, Pool pool)
    {
        GameObject instance = Object.Instantiate(prefab, pool.Root);
        instance.SetActive(false);
        PooledProjectile pooled = instance.GetComponent<PooledProjectile>();
        if (pooled == null) pooled = instance.AddComponent<PooledProjectile>();
        pooled.Prefab = prefab;
        return instance;
    }

    private static void ResetPhysics(GameObject instance)
    {
        foreach (Rigidbody body in instance.GetComponentsInChildren<Rigidbody>(true))
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
        }
    }

    private static void DestroyObject(GameObject instance)
    {
        if (Application.isPlaying) Object.Destroy(instance);
        else Object.DestroyImmediate(instance);
    }

}
