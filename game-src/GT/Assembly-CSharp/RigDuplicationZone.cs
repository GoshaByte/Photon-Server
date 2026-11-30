using System;
using UnityEngine;

public class RigDuplicationZone : RigDisplacementZone
{
	public static event RigDuplicationZone.RigDuplicationZoneAction OnEnabled;

	public string Id
	{
		get
		{
			return this.id;
		}
	}

	private void OnEnable()
	{
		RigDuplicationZone.OnEnabled += this.RigDuplicationZone_OnEnabled;
		if (RigDuplicationZone.OnEnabled != null)
		{
			RigDuplicationZone.OnEnabled(this);
		}
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		RigDuplicationZone.OnEnabled -= this.RigDuplicationZone_OnEnabled;
	}

	private void RigDuplicationZone_OnEnabled(RigDuplicationZone z)
	{
		if (z == this)
		{
			return;
		}
		if (z.id != this.id)
		{
			return;
		}
		this.SetOtherZone(z);
		z.SetOtherZone(this);
	}

	private void SetOtherZone(RigDuplicationZone z)
	{
		this.otherZone = z;
		if (this.seeSwapFromZone == null)
		{
			this.seeSwapFromZone = this.otherZone;
		}
	}

	public override Vector3 GetDisplacementForRig(VRRig rig, Vector3 undisplacedPosition)
	{
		if (this.seeSwapFromZone == null)
		{
			Debug.LogError("RigDuplicationZone doesn't have an other zone!", base.gameObject);
			return Vector3.zero;
		}
		if (this.seeSwapFromZone.localPlayerInZone)
		{
			return this.seeSwapFromZone.transform.TransformPoint(base.transform.InverseTransformPoint(undisplacedPosition)) - undisplacedPosition;
		}
		return Vector3.zero;
	}

	public override bool IsDisplacingRig(VRRig rig)
	{
		return this.otherZone.localPlayerInZone;
	}

	private RigDuplicationZone otherZone;

	[SerializeField]
	private string id;

	[Tooltip("Leave blank for a regular duplication zone. For a portal effect, set this to the zone from which players looking at this zone should see its contents swapped")]
	[SerializeField]
	private RigDuplicationZone seeSwapFromZone;

	public delegate void RigDuplicationZoneAction(RigDuplicationZone z);
}
