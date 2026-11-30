using System;
using UnityEngine;

public class GorillaSetZoneTrigger : GorillaTriggerBox
{
	public override void OnBoxTriggered()
	{
		GTDev.LogNoStackTrace<string>("Triggered set zone box on gameobject " + base.gameObject.name, null);
		ZoneManagement.SetActiveZones(this.zones);
	}

	[SerializeField]
	private GTZone[] zones;
}
