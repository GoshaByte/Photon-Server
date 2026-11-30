using System;
using System.Collections.Generic;
using UnityEngine;

public class ThermalSourceVolume : MonoBehaviour
{
	protected void OnEnable()
	{
		if (this.cachedTransform == null)
		{
			this.cachedTransform = base.transform;
		}
		ThermalManager.Register(this);
	}

	protected void OnDisable()
	{
		ThermalManager.Unregister(this);
	}

	[Tooltip("Temperature in celsius. Default is 20 which is room temperature.")]
	public float celsius = 20f;

	public float innerRadius = 0.1f;

	public float outerRadius = 1f;

	[Tooltip("Exclude these thermal receivers from being impacted by this source")]
	public List<ThermalReceiver> exclusionReceivers = new List<ThermalReceiver>();

	[NonSerialized]
	internal int managerIndex = -1;

	[NonSerialized]
	internal Transform cachedTransform;

	[NonSerialized]
	internal VRRig bodyHeatRig;
}
