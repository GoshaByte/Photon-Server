using System;
using GorillaLocomotion;
using UnityEngine;

public class LocalRigStickyTrap : MonoBehaviour
{
	public void Capture()
	{
		int actorNumber = VRRig.LocalRig.Creator.ActorNumber;
		GTPlayer instance = GTPlayer.Instance;
		if (instance == null)
		{
			return;
		}
		instance.disableMovement = true;
		instance.SetGravityOverride(base.gameObject, null);
		Transform transform = this.anchorPoints[actorNumber % this.anchorPoints.Length];
		instance.TeleportTo(transform.position, transform.rotation, false, true);
	}

	public void Release()
	{
		GTPlayer instance = GTPlayer.Instance;
		if (instance == null)
		{
			return;
		}
		instance.disableMovement = false;
		instance.UnsetGravityOverride(base.gameObject);
	}

	[SerializeField]
	private Transform[] anchorPoints;
}
