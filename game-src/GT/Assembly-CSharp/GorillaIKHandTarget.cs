using System;
using UnityEngine;

public class GorillaIKHandTarget : MonoBehaviour
{
	private void Start()
	{
		this.thisRigidbody = base.gameObject.GetComponent<Rigidbody>();
	}

	private void FixedUpdate()
	{
		this.thisRigidbody.MovePosition(this.handToStickTo.transform.position);
		base.transform.rotation = this.handToStickTo.transform.rotation;
	}

	public GameObject handToStickTo;

	private Rigidbody thisRigidbody;
}
