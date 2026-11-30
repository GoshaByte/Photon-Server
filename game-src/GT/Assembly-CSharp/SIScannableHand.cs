using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Super Infection/SI Scannable Hand")]
public class SIScannableHand : MonoBehaviour
{
	private void Awake()
	{
		this.parentPlayer = base.GetComponentInParent<SIPlayer>();
	}

	public SIPlayer parentPlayer;
}
