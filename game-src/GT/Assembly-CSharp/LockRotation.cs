using System;
using UnityEngine;

public class LockRotation : MonoBehaviour
{
	private void Start()
	{
		this.lockedRot = base.transform.rotation;
	}

	private void LateUpdate()
	{
		base.transform.rotation = this.lockedRot;
	}

	private Quaternion lockedRot;
}
