using System;
using System.Runtime.CompilerServices;
using PlayFab.Json;

namespace GorillaExtensions
{
	[NullableContext(1)]
	[Nullable(0)]
	public static class JsonObjectExtensions
	{
		[return: Nullable(2)]
		public static T GetValue<[Nullable(2)] T>(this JsonObject obj, string key)
		{
			object obj2;
			if (!obj.TryGetValue(key, out obj2))
			{
				return default(T);
			}
			if (obj2 is T)
			{
				return (T)((object)obj2);
			}
			return default(T);
		}

		public static bool TryGetValue<[Nullable(2)] T>(this JsonObject obj, string key, [Nullable(2)] out T t)
		{
			t = obj.GetValue<T>(key);
			return t != null;
		}
	}
}
