using System;
using UnityEngine;

namespace Pooling
{
	public static class ComponentPoolExts
	{
		public static T CreateComponentInstance<T>(this T prefab) where T : Component
		{
			T t = Object.Instantiate<T>(prefab);
			t.gameObject.SetActive(false);
			t.name = "[Pooled] " + prefab.name;
			return t;
		}

		public static T GetInstance<T>(this T prefab) where T : Component
		{
			return prefab.GetInstance(Vector3.zero, Quaternion.identity);
		}

		public static T GetInstance<T>(this T prefab, Vector3 position, Quaternion rotation) where T : Component
		{
			T t;
			ComponentPool<T>.GetOrCreatePool(prefab).Get(out t);
			t.transform.SetPositionAndRotation(position, rotation);
			t.gameObject.SetActive(true);
			return t;
		}

		public static T GetUninstantiated<T>(this T prefab, Transform parent) where T : Component
		{
			return prefab.GetUninstantiated(parent.position, parent.rotation, parent);
		}

		public static T GetUninstantiated<T>(this T prefab, Vector3 position, Quaternion rotation, Transform parent) where T : Component
		{
			T t;
			ComponentPool<T>.GetOrCreatePool(prefab).Get(out t);
			t.transform.SetParent(parent);
			t.transform.SetPositionAndRotation(position, rotation);
			return t;
		}

		public static T GetUninstantiated<T>(this T prefab, Vector3 position, Quaternion rotation) where T : Component
		{
			T t;
			ComponentPool<T>.GetOrCreatePool(prefab).Get(out t);
			if (t.gameObject.activeSelf)
			{
				t.gameObject.SetActive(false);
			}
			t.transform.SetPositionAndRotation(position, rotation);
			return t;
		}

		public static void ReleaseInstance<T>(this T prefab, T instance) where T : Component
		{
			ComponentPool<T>.Release(prefab, instance);
		}
	}
}
