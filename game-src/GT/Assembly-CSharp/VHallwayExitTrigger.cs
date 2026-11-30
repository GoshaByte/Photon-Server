using System;
using GorillaLocomotion;
using GorillaTagScripts.VirtualStumpCustomMaps;
using UnityEngine;

[AddComponentMenu("GorillaTag/Virtual Stump/V Hallway Exit Trigger")]
public class VHallwayExitTrigger : MonoBehaviour
{
	public void OnTriggerEnter(Collider other)
	{
		if (!this.armed)
		{
			return;
		}
		if (other != GTPlayer.Instance.headCollider)
		{
			return;
		}
		this.armed = false;
		CustomMapManager.ExitVHallway();
	}

	public void OnTriggerExit(Collider other)
	{
		if (other == GTPlayer.Instance.headCollider)
		{
			this.armed = true;
		}
	}

	private bool armed = true;
}
