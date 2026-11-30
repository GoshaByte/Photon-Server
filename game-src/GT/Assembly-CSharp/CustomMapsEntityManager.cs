using System;
using GorillaNetworking;
using UnityEngine;

[AddComponentMenu("GorillaTag/Virtual Stump/Custom Maps Entity Manager")]
public class CustomMapsEntityManager : GameEntityManager
{
	private static bool IsOverrideEnabled()
	{
		GorillaServer instance = GorillaServer.Instance;
		return instance != null && instance.CheckIsVStumpGrabbablesFixEnabled();
	}

	public override bool IsPositionInManagerBounds(Vector3 pos)
	{
		return (CustomMapLoader.CanLoadEntities && CustomMapsEntityManager.IsOverrideEnabled()) || base.IsPositionInManagerBounds(pos);
	}

	protected override bool IsInZone()
	{
		if (!CustomMapLoader.CanLoadEntities || !CustomMapsEntityManager.IsOverrideEnabled())
		{
			return base.IsInZone();
		}
		bool flag = true;
		for (int i = 0; i < this.zoneComponents.Count; i++)
		{
			flag &= this.zoneComponents[i].IsZoneReady();
		}
		return flag;
	}
}
