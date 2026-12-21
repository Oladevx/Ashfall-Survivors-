using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshfallSurvivors
{
    /// <summary>Small main-thread pool for high-churn prototype combat objects.</summary>
    public sealed class ObjectPoolService : MonoBehaviour
    {
        readonly Dictionary<string, Queue<GameObject>> pools = new Dictionary<string, Queue<GameObject>>();

        public GameObject Rent(string key, Func<GameObject> factory)
        {
            if (!pools.TryGetValue(key, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>();
                pools.Add(key, queue);
            }
            GameObject instance = null;
            while (queue.Count > 0 && instance == null) instance = queue.Dequeue();
            if (instance == null)
            {
                instance = factory();
            }
            instance.transform.SetParent(null, true);
            instance.SetActive(true);
            return instance;
        }

        public void Release(GameObject instance, string key)
        {
            if (instance == null || !instance.activeSelf) return;
            if (!pools.TryGetValue(key, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>();
                pools.Add(key, queue);
            }
            instance.SetActive(false);
            instance.transform.SetParent(transform, false);
            queue.Enqueue(instance);
        }

        public int PooledCount
        {
            get { int count = 0; foreach (var pair in pools) count += pair.Value.Count; return count; }
        }
    }
}
