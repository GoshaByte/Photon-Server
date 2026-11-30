using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Ghost Reactor/GR Distillery Deposit")]
public class GRDistilleryDeposit : MonoBehaviour
{
	private void Start()
	{
		this._distillery = base.GetComponentInParent<GRDistillery>();
	}

	private void OnTriggerEnter(Collider other)
	{
	}

	public float hapticStrength;

	public float hapticDuration;

	private GRDistillery _distillery;
}
