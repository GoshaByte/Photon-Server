using System;
using GorillaLocomotion;
using GorillaNetworking;
using UnityEngine;

[AddComponentMenu("GorillaTag/Virtual Stump/Force Disable Hoverboard Trigger")]
public class ForceDisableHoverboardTrigger : MonoBehaviour
{
	public void OnTriggerEnter(Collider other)
	{
		if (other == GTPlayer.Instance.headCollider)
		{
			GTPlayer.Instance.AddHoverDisabler(this);
		}
	}

	public void OnTriggerExit(Collider other)
	{
		if (other == GTPlayer.Instance.headCollider)
		{
			if (this.reEnableOnlyInVStump && !GorillaComputer.instance.IsPlayerInVirtualStump())
			{
				GTPlayer.Instance.ForceHoverDisallowed();
				return;
			}
			GTPlayer.Instance.RemoveHoverDisabler(this);
		}
	}

	private void OnDisable()
	{
		if (ApplicationQuittingState.IsQuitting)
		{
			return;
		}
		GTPlayer instance = GTPlayer.Instance;
		if (instance != null)
		{
			instance.RemoveHoverDisabler(this);
		}
	}

	public bool reEnableOnlyInVStump = true;
}
