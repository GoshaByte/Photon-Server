using System;
using GorillaLocomotion;
using GorillaTagScripts.VirtualStumpCustomMaps;
using UnityEngine;

[AddComponentMenu("GorillaTag/Virtual Stump/V Hallway Enter Trigger")]
public class VHallwayEnterTrigger : MonoBehaviour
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
		CustomMapManager.EnterVHallway(this.mode);
	}

	public void OnTriggerExit(Collider other)
	{
		if (other == GTPlayer.Instance.headCollider)
		{
			this.armed = true;
		}
	}

	[Tooltip("Which hallway this is: FeatureA -> featured map 0, FeatureB -> featured map 1, Custom -> open the stump with no auto-load.")]
	[SerializeField]
	private VirtualStumpActivateMode mode = VirtualStumpActivateMode.FeatureA;

	private bool armed = true;
}
