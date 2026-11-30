using System;
using UnityEngine;

public class Immobilize : MonoBehaviour
{
	private void Start()
	{
		this.lockedPosition = base.transform.position;
		this.lockedRotation = base.transform.rotation;
	}

	private void LateUpdate()
	{
		base.transform.position = this.lockedPosition;
		base.transform.rotation = this.lockedRotation;
	}

	private Vector3 lockedPosition;

	private Quaternion lockedRotation;
}
