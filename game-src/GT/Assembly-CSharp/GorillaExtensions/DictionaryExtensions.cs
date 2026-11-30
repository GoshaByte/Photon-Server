using System;
using System.Collections.Generic;

namespace GorillaExtensions
{
	public static class DictionaryExtensions
	{
		public static TValue GetOrCreate<TKey, TValue>(this IDictionary<TKey, TValue> dict, TKey key) where TValue : new()
		{
			TValue tvalue;
			if (dict.TryGetValue(key, out tvalue))
			{
				return tvalue;
			}
			dict[key] = new TValue();
			return dict[key];
		}
	}
}
