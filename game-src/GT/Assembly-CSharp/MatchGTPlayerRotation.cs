using System;
using GorillaLocomotion;
using UnityEngine;

public class MatchGTPlayerRotation : MonoBehaviour
{
	private void LateUpdate()
	{
		if (this.matchPosition)
		{
			base.transform.position = GTPlayer.Instance.mainCamera.transform.position;
		}
		if (this.matchRotation)
		{
			base.transform.rotation = GTPlayer.Instance.transform.rotation;
		}
	}

	public bool matchPosition;

	public bool matchRotation;
}
