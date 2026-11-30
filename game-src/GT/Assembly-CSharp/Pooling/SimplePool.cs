using System;
using UnityEngine.Pool;

namespace Pooling
{
	public static class SimplePool<T> where T : class, new()
	{
		public static T Get()
		{
			return SimplePool<T>.s_Pool.Get();
		}

		public static PooledObject<T> Get(out T value)
		{
			return SimplePool<T>.s_Pool.Get(out value);
		}

		public static void Release(T toRelease)
		{
			SimplePool<T>.s_Pool.Release(toRelease);
		}

		private static readonly ObjectPool<T> s_Pool = new ObjectPool<T>(() => new T(), null, null, null, true, 10, 10000);
	}
}
