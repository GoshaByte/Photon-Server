using System;
using System.Collections.Generic;

namespace Photon.Pun
{
	internal static class ReusableObjectArray
	{
		internal static object[] GetArray(int size)
		{
			object[] array;
			if (ReusableObjectArray.m_bag.TryGetValue(size, out array))
			{
				return array;
			}
			array = new object[size];
			ReusableObjectArray.m_bag[size] = array;
			return array;
		}

		private static readonly Dictionary<int, object[]> m_bag = new Dictionary<int, object[]>(10);
	}
}
