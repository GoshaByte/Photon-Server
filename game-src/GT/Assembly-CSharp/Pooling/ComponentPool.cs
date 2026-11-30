using System;
using System.Collections.Generic;
using System.Linq;
using GorillaTag;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace Pooling
{
	public static class ComponentPool<T> where T : Component
	{
		static ComponentPool()
		{
			SceneManager.sceneUnloaded += ComponentPool<T>.OnSceneManagerSceneUnload;
		}

		private static void OnSceneManagerSceneUnload(Scene scene)
		{
			ComponentPool<T>.OnSceneWillChange();
		}

		private static void OnSceneWillChange()
		{
			T[] array = ComponentPool<T>.poolDict.Keys.ToArray<T>();
			for (int i = 0; i < array.Length; i++)
			{
				ComponentPool<T>.DestroyPool(array[i]);
			}
		}

		public static IObjectPool<T> CreatePool(T prefab, bool collectionChecks = true, int defaultCapacity = 10, int maxPoolSize = 10000)
		{
			global::UnityEngine.Pool.ObjectPool<T> objectPool = new global::UnityEngine.Pool.ObjectPool<T>(new Func<T>(prefab.CreateComponentInstance<T>), new Action<T>(ComponentPool<T>.OnGet), new Action<T>(ComponentPool<T>.OnRelease), new Action<T>(ComponentPool<T>.OnDestroy), collectionChecks, defaultCapacity, maxPoolSize);
			ComponentPool<T>.poolDict[prefab] = objectPool;
			return objectPool;
		}

		public static IObjectPool<T> GetOrCreatePool(T prefab)
		{
			IObjectPool<T> objectPool;
			if (!ComponentPool<T>.poolDict.TryGetValue(prefab, out objectPool))
			{
				objectPool = ComponentPool<T>.CreatePool(prefab, true, 10, 10000);
			}
			return objectPool;
		}

		public static IObjectPool<T> GetPool(T prefab)
		{
			IObjectPool<T> objectPool;
			ComponentPool<T>.poolDict.TryGetValue(prefab, out objectPool);
			return objectPool;
		}

		public static void ChildToPoolRoot(Transform transform)
		{
			if (transform.parent != null)
			{
				transform.SetParent(null);
			}
		}

		public static void Release(T prefab, T instance)
		{
			IObjectPool<T> objectPool;
			if (ComponentPool<T>.poolDict.TryGetValue(prefab, out objectPool))
			{
				objectPool.Release(instance);
			}
		}

		public static void DestroyPool(T prefab)
		{
			IObjectPool<T> pool = ComponentPool<T>.GetPool(prefab);
			if (pool == null)
			{
				return;
			}
			pool.Clear();
			ComponentPool<T>.poolDict.Remove(prefab);
		}

		private static void OnGet(T instance)
		{
		}

		private static void OnRelease(T instance)
		{
			if (GTAppState.isQuitting)
			{
				return;
			}
			instance.gameObject.SetActive(false);
			ComponentPool<T>.ChildToPoolRoot(instance.transform);
		}

		private static void OnDestroy(T instance)
		{
			Object.Destroy(instance.gameObject);
		}

		private static readonly Dictionary<T, IObjectPool<T>> poolDict = new Dictionary<T, IObjectPool<T>>();

		private const Transform PoolRoot = null;
	}
}
