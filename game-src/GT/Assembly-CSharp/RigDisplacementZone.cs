using System;
using UnityEngine;

public abstract class RigDisplacementZone : MonoBehaviour
{
	protected virtual void OnTriggerEnter(Collider other)
	{
		VRRig component = other.GetComponent<VRRig>();
		if (component == null)
		{
			return;
		}
		component.SetDisplacementZone(this);
		if (component.isLocal)
		{
			this.localPlayerInZone = true;
		}
	}

	protected virtual void OnTriggerExit(Collider other)
	{
		VRRig component = other.GetComponent<VRRig>();
		if (component == null)
		{
			return;
		}
		component.ClearDisplacementZone(this);
		if (component.isLocal)
		{
			this.localPlayerInZone = false;
		}
	}

	protected virtual void OnDisable()
	{
		if (!this.localPlayerInZone)
		{
			return;
		}
		this.localPlayerInZone = false;
		if (VRRig.LocalRig != null)
		{
			VRRig.LocalRig.ClearDisplacementZone(this);
		}
	}

	public abstract Vector3 GetDisplacementForRig(VRRig rig, Vector3 undisplacedPosition);

	public abstract bool IsDisplacingRig(VRRig rig);

	protected bool localPlayerInZone;
}
