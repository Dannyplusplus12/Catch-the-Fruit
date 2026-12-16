using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatchTheFruit
{
    public class ObjectPooler : MonoBehaviour
    {
        public static ObjectPooler Instance { get; private set; }

        [Serializable]
        public class PoolDefinition
        {
            public string key;
            public GameObject prefab;
            public int initialSize = 8;
            public int maxSize = 40;
        }

        [SerializeField] private List<PoolDefinition> pools = new List<PoolDefinition>();

        private readonly Dictionary<string, Queue<GameObject>> _available = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, PoolDefinition> _definitions = new Dictionary<string, PoolDefinition>();
        private readonly Dictionary<string, int> _totalCreated = new Dictionary<string, int>();
        private readonly HashSet<(string key, GameObject obj)> _activeObjects = new HashSet<(string, GameObject)>();
        private Transform _poolContainer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _poolContainer = new GameObject("PooledObjects").transform;
            _poolContainer.SetParent(transform);

            InitializePools();
        }

        private void InitializePools()
        {
            for (int i = 0; i < pools.Count; i++)
            {
                PoolDefinition def = pools[i];
                if (string.IsNullOrEmpty(def.key) || def.prefab == null) continue;

                var queue = new Queue<GameObject>(def.initialSize);
                _available[def.key] = queue;
                _definitions[def.key] = def;
                _totalCreated[def.key] = 0;

                for (int j = 0; j < def.initialSize; j++)
                {
                    GameObject obj = CreateInstance(def.key);
                    if (obj != null) queue.Enqueue(obj);
                }
            }
        }

        private GameObject CreateInstance(string key)
        {
            if (!_definitions.TryGetValue(key, out PoolDefinition def) || def.prefab == null)
                return null;

            GameObject obj = Instantiate(def.prefab, _poolContainer);
            obj.SetActive(false);
            _totalCreated[key] = _totalCreated[key] + 1;
            return obj;
        }

        public GameObject Spawn(string key, Vector3 position, Quaternion rotation)
        {
            if (!_available.TryGetValue(key, out Queue<GameObject> queue))
            {
                Debug.LogWarning($"[ObjectPooler] No pool registered for key '{key}'.");
                return null;
            }

            GameObject obj = null;
            while (queue.Count > 0 && obj == null)
            {
                obj = queue.Dequeue();
            }

            if (obj == null)
            {
                PoolDefinition def = _definitions[key];
                if (_totalCreated[key] < def.maxSize)
                {
                    obj = CreateInstance(key);
                }
                else
                {
                    return null;
                }
            }

            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            _activeObjects.Add((key, obj));
            return obj;
        }

        public void Return(string key, GameObject obj)
        {
            if (obj == null) return;

            _activeObjects.Remove((key, obj));
            obj.SetActive(false);
            obj.transform.SetParent(_poolContainer);

            if (_available.TryGetValue(key, out Queue<GameObject> queue))
            {
                queue.Enqueue(obj);
            }
            else
            {
                Destroy(obj);
            }
        }

        public void ReturnAllActive()
        {
            var copy = new List<(string key, GameObject obj)>(_activeObjects);
            for (int i = 0; i < copy.Count; i++)
            {
                Return(copy[i].key, copy[i].obj);
            }
            _activeObjects.Clear();
        }
    }
}
