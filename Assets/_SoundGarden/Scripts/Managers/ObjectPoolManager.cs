using System.Collections.Generic;
using SoundGarden.Interface;
using UnityEngine;

namespace SoundGarden.Managers
{
    public class ObjectPoolManager : MonoBehaviour
    {
        public static ObjectPoolManager Instance { get; private set; }

        private readonly Dictionary<GameObject, Stack<GameObject>> _availableByPrefab = new();
        private readonly Dictionary<GameObject, GameObject> _prefabByInstance = new();
        private readonly HashSet<GameObject> _pooledInstances = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public GameObject RemoveFromPool(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (_availableByPrefab.TryGetValue(prefab, out var available))
            {
                while (available.Count > 0)
                {
                    var instance = available.Pop();
                    _pooledInstances.Remove(instance);
                    if (instance == null)
                    {
                        _prefabByInstance.Remove(instance);
                        continue;
                    }

                    instance.transform.SetParent(parent, false);
                    instance.transform.localScale = prefab.transform.localScale;
                    instance.transform.SetPositionAndRotation(position, rotation);
                    instance.SetActive(true);
                    return instance;
                }
            }

            var created = Instantiate(prefab, position, rotation, parent);
            _prefabByInstance.Add(created, prefab);
            created.SetActive(true);
            return created;
        }

        public bool AddToPool(GameObject instance)
        {
            return instance != null && _prefabByInstance.TryGetValue(instance, out var prefab) && AddToPool(instance, prefab);
        }

        // Use this overload to adopt an instance created outside the pool.
        public bool AddToPool(GameObject instance, GameObject prefab)
        {
            if (instance == null || prefab == null || !instance.scene.IsValid() ||
                transform.IsChildOf(instance.transform) ||
                (_prefabByInstance.TryGetValue(instance, out var original) && original != prefab) ||
                !_pooledInstances.Add(instance))
                return false;

            _prefabByInstance[instance] = prefab;
            instance.SetActive(false);
            if (instance != null)
            {
                if (instance.TryGetComponent(out Rigidbody body) && !body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }

                instance.transform.SetParent(transform, false);
                instance.GetComponent<IObjectPool>()?.AddToPool();
            }
            if (instance == null)
            {
                _pooledInstances.Remove(instance);
                _prefabByInstance.Remove(instance);
                return false;
            }

            if (!_availableByPrefab.TryGetValue(prefab, out var available))
            {
                available = new Stack<GameObject>();
                _availableByPrefab.Add(prefab, available);
            }

            available.Push(instance);
            return true;
        }
    }
}
