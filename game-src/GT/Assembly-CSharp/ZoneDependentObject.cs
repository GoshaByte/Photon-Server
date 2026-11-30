using System;
using System.Collections.Generic;
using UnityEngine;

public class ZoneDependentObject : MonoBehaviour
{
	private void Awake()
	{
		ZoneEntityBSP.onPlayerZoneChange += this.OnPlayerZoneChange;
		this.UpdateObjectState();
	}

	private void OnDestroy()
	{
		ZoneEntityBSP.onPlayerZoneChange -= this.OnPlayerZoneChange;
	}

	private void OnPlayerZoneChange(VRRig rig, GTZone fromZone, GTZone toZone)
	{
		string text = "PlayerZoneChange: Player[{0}] {1}->{2}";
		NetPlayer creator = rig.Creator;
		GTDev.LogNoStackTrace<string>(string.Format(text, (creator != null) ? new int?(creator.ActorNumber) : null, fromZone, toZone), null);
		this.UpdateObjectState();
	}

	private void UpdateObjectState()
	{
		if (this.zones.IsAnyPlayerInZones() != base.gameObject.activeSelf)
		{
			base.gameObject.SetActive(this.zones.IsAnyPlayerInZones());
		}
	}

	public List<GTZone> zones = new List<GTZone> { GTZone.forest };
}
