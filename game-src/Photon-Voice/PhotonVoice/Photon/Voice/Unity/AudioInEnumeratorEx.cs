using System;
using System.Linq;

namespace Photon.Voice.Unity
{
	public static class AudioInEnumeratorEx
	{
		public static bool IDIsValid(this IDeviceEnumerator en, int id)
		{
			return en.Any<DeviceInfo>((DeviceInfo d) => d.IDInt == id);
		}

		public static string NameAtIndex(this IDeviceEnumerator en, int index)
		{
			return en.ElementAtOrDefault<DeviceInfo>(index).Name;
		}

		public static int IDAtIndex(this IDeviceEnumerator en, int index)
		{
			if (index >= 0 && index < en.Count<DeviceInfo>())
			{
				return en.ElementAt<DeviceInfo>(index).IDInt;
			}
			return -1;
		}
	}
}
