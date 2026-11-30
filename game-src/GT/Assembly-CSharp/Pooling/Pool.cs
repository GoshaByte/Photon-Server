using System;
using System.Collections.Generic;
using System.Linq;
using GorillaTag;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace Pooling
{
	public static class Pool<T> where T : Component, IPoolable<T>
	{
		static Pool()
		{
			SceneManager.sceneUnloaded += Pool<T>.OnSceneManagerSceneUnload;
		}

		private static void OnSceneManagerSceneUnload(Scene scene)
		{
			Pool<T>.OnSceneChange();
		}

		private static void OnSceneChange()
		{
			T[] array = Pool<T>.poolDict.Keys.ToArray<T>();
			for (int i = 0; i < array.Length; i++)
			{
				Pool<T>.DestroyPool(array[i]);
			}
		}

		public static IObjectPool<T> CreatePool(T prefab, bool collectionChecks = true, int defaultCapacity = 10, int maxPoolSize = 10000)
		{
			global::UnityEngine.Pool.ObjectPool<T> objectPool = new global::UnityEngine.Pool.ObjectPool<T>(new Func<T>(prefab.CreateInstance<T>), new Action<T>(Pool<T>.OnGet), new Action<T>(Pool<T>.OnRelease), new Action<T>(Pool<T>.OnDestroy), collectionChecks, defaultCapacity, maxPoolSize);
			Pool<T>.poolDict[prefab] = objectPool;
			return objectPool;
		}

		public static IObjectPool<T> GetOrCreatePool(T prefab)
		{
			IObjectPool<T> objectPool;
			if (!Pool<T>.poolDict.TryGetValue(prefab, out objectPool))
			{
				objectPool = Pool<T>.CreatePool(prefab, true, 10, 10000);
			}
			return objectPool;
		}

		public static IObjectPool<T> GetPool(T prefab)
		{
			IObjectPool<T> objectPool;
			Pool<T>.poolDict.TryGetValue(prefab, out objectPool);
			return objectPool;
		}

		public static void ChildToPoolRoot(Transform transform)
		{
			if (transform.parent != null)
			{
				transform.SetParent(null);
			}
		}

		public static T Get(T prefab, Vector3 position, Quaternion rotation, Action<T> beforeEnable = null)
		{
			T t;
			Pool<T>.GetOrCreatePool(prefab).Get(out t);
			t.transform.SetPositionAndRotation(position, rotation);
			if (beforeEnable != null)
			{
				beforeEnable(t);
			}
			t.gameObject.SetActive(true);
			t.OnPostGet();
			return t;
		}

		public static T Get(T prefab, Vector3 position, Quaternion rotation, Transform parent, Action<T> beforeEnable = null)
		{
			T t;
			Pool<T>.GetOrCreatePool(prefab).Get(out t);
			t.transform.SetParent(parent);
			t.transform.SetPositionAndRotation(position, rotation);
			t.transform.localScale = prefab.transform.localScale;
			if (beforeEnable != null)
			{
				beforeEnable(t);
			}
			t.gameObject.SetActive(true);
			t.OnPostGet();
			return t;
		}

		public static void DestroyPool(T prefab)
		{
			IObjectPool<T> pool = Pool<T>.GetPool(prefab);
			if (pool == null)
			{
				return;
			}
			pool.Clear();
			Pool<T>.poolDict.Remove(prefab);
		}

		private static void OnGet(T instance)
		{
			instance.OnPreGet();
		}

		private static void OnRelease(T instance)
		{
			if (GTAppState.isQuitting)
			{
				return;
			}
			instance.gameObject.SetActive(false);
			instance.OnRelease();
			Pool<T>.ChildToPoolRoot(instance.transform);
		}

		private static void OnDestroy(T instance)
		{
			if (!instance)
			{
				return;
			}
			Object.Destroy(instance.gameObject);
		}

		private static readonly Dictionary<T, IObjectPool<T>> poolDict = new Dictionary<T, IObjectPool<T>>();

		private const Transform PoolRoot = null;
	}
}
