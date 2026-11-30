using System;
using System.Collections.Generic;
using System.Linq;
using GorillaTag;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace Pooling
{
	public static class Pool
	{
		static Pool()
		{
			SceneManager.sceneUnloaded += Pool.OnSceneManagerSceneUnload;
		}

		private static void OnSceneManagerSceneUnload(Scene scene)
		{
			Pool.OnSceneChange();
		}

		private static void OnSceneChange()
		{
			GameObject[] array = Pool.poolDict.Keys.ToArray<GameObject>();
			for (int i = 0; i < array.Length; i++)
			{
				Pool.DestroyPool(array[i]);
			}
		}

		public static IObjectPool<GameObject> CreatePool(GameObject prefab, bool collectionChecks = true, int defaultCapacity = 10, int maxPoolSize = 10000)
		{
			global::UnityEngine.Pool.ObjectPool<GameObject> objectPool = new global::UnityEngine.Pool.ObjectPool<GameObject>(new Func<GameObject>(prefab.CreateInstance), new Action<GameObject>(Pool.OnGet), new Action<GameObject>(Pool.OnRelease), new Action<GameObject>(Pool.OnDestroy), collectionChecks, defaultCapacity, maxPoolSize);
			Pool.poolDict[prefab] = objectPool;
			return objectPool;
		}

		public static IObjectPool<GameObject> GetOrCreatePool(GameObject prefab)
		{
			IObjectPool<GameObject> objectPool;
			if (!Pool.poolDict.TryGetValue(prefab, out objectPool))
			{
				objectPool = Pool.CreatePool(prefab, true, 10, 10000);
			}
			return objectPool;
		}

		public static IObjectPool<GameObject> GetPool(GameObject prefab)
		{
			IObjectPool<GameObject> objectPool;
			Pool.poolDict.TryGetValue(prefab, out objectPool);
			return objectPool;
		}

		public static void ChildToPoolRoot(Transform transform)
		{
			if (transform.parent != null)
			{
				transform.SetParent(null);
			}
		}

		public static GameObject CreateInstance(this GameObject prefab)
		{
			GameObject gameObject = Object.Instantiate<GameObject>(prefab);
			gameObject.gameObject.SetActive(false);
			gameObject.name = "[Pooled] " + prefab.name;
			return gameObject;
		}

		public static GameObject Get(this GameObject prefab)
		{
			return prefab.Get(Vector3.zero, Quaternion.identity);
		}

		public static GameObject Get(this GameObject prefab, Transform parent)
		{
			return prefab.Get(parent.position, parent.rotation, parent);
		}

		public static GameObject Get(this GameObject prefab, Vector3 position, Quaternion rotation)
		{
			GameObject gameObject;
			Pool.GetOrCreatePool(prefab).Get(out gameObject);
			gameObject.transform.SetPositionAndRotation(position, rotation);
			gameObject.gameObject.SetActive(true);
			return gameObject;
		}

		public static GameObject Get(this GameObject prefab, Vector3 position, Quaternion rotation, Transform parent)
		{
			GameObject gameObject;
			Pool.GetOrCreatePool(prefab).Get(out gameObject);
			gameObject.transform.SetParent(parent);
			gameObject.transform.SetPositionAndRotation(position, rotation);
			gameObject.gameObject.SetActive(true);
			return gameObject;
		}

		public static GameObject GetUninstantiated(this GameObject prefab)
		{
			return prefab.GetUninstantiated(Vector3.zero, Quaternion.identity);
		}

		public static GameObject GetUninstantiated(this GameObject prefab, Vector3 position, Quaternion rotation)
		{
			GameObject gameObject;
			Pool.GetOrCreatePool(prefab).Get(out gameObject);
			gameObject.transform.SetPositionAndRotation(position, rotation);
			return gameObject;
		}

		public static GameObject GetUninstantiated(this GameObject prefab, Transform parent)
		{
			return prefab.GetUninstantiated(parent.position, parent.rotation, parent);
		}

		public static GameObject GetUninstantiated(this GameObject prefab, Vector3 position, Quaternion rotation, Transform parent)
		{
			GameObject gameObject;
			Pool.GetOrCreatePool(prefab).Get(out gameObject);
			gameObject.transform.SetParent(parent);
			gameObject.transform.SetPositionAndRotation(position, rotation);
			return gameObject;
		}

		public static void Release(this GameObject prefab, GameObject instance)
		{
			if (!instance)
			{
				return;
			}
			IObjectPool<GameObject> objectPool;
			if (Pool.poolDict.TryGetValue(prefab, out objectPool))
			{
				objectPool.Release(instance);
				instance.transform.localScale = prefab.transform.localScale;
			}
		}

		public static void DestroyPool(GameObject prefab)
		{
			IObjectPool<GameObject> pool = Pool.GetPool(prefab);
			if (pool == null)
			{
				return;
			}
			pool.Clear();
			Pool.poolDict.Remove(prefab);
		}

		private static void OnGet(GameObject instance)
		{
		}

		private static void OnRelease(GameObject instance)
		{
			if (GTAppState.isQuitting)
			{
				return;
			}
			instance.SetActive(false);
			Pool.ChildToPoolRoot(instance.transform);
		}

		private static void OnDestroy(GameObject instance)
		{
			Object.Destroy(instance.gameObject);
		}

		private static readonly Dictionary<GameObject, IObjectPool<GameObject>> poolDict = new Dictionary<GameObject, IObjectPool<GameObject>>();

		private const Transform PoolRoot = null;
	}
}
