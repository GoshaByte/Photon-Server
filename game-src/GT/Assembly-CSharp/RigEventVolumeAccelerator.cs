using System;
using GorillaLocomotion;
using UnityEngine;

[RequireComponent(typeof(RigEventVolume))]
public class RigEventVolumeAccelerator : MonoBehaviour
{
	private void Awake()
	{
		this.rev = base.GetComponent<RigEventVolume>();
		if (Mathf.Abs(this.multiplier) < 100f)
		{
			if (this.multiplier < 0f)
			{
				this.multiplier = -100f;
				return;
			}
			this.multiplier = 100f;
		}
	}

	private void FixedUpdate()
	{
		if (!this.rev.LocalRigPresent)
		{
			return;
		}
		GTPlayer.Instance.AddForce(GTPlayer.Instance.AveragedVelocity * this.multiplier * Time.fixedDeltaTime, ForceMode.Acceleration);
	}

	private const float min_mult = 100f;

	private RigEventVolume rev;

	[SerializeField]
	private float multiplier;
}
