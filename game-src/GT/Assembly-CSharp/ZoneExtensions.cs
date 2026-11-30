using System;
using System.Collections.Generic;

public static class ZoneExtensions
{
	public static bool IsAnyPlayerInZone(this GTZone zone)
	{
		using (IEnumerator<VRRig> enumerator = VRRigCache.ActiveRigs.GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				if (enumerator.Current.zoneEntity.currentZone == zone)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool IsAnyPlayerInZones(this IList<GTZone> zones)
	{
		if (zones == null)
		{
			return false;
		}
		foreach (VRRig vrrig in VRRigCache.ActiveRigs)
		{
			if (zones.Contains(vrrig.zoneEntity.currentZone))
			{
				return true;
			}
		}
		return false;
	}
}
