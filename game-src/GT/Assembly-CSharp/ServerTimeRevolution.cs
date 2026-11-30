using System;
using UnityEngine;

public class ServerTimeRevolution : MonoBehaviour
{
	private void LateUpdate()
	{
		double totalSeconds = (DateTime.UtcNow - this.anchor).TotalSeconds;
		double num = (double)this.orbit.x * Math.Sin(totalSeconds * this.speed);
		double num2 = (double)this.orbit.y * Math.Cos(totalSeconds * this.speed);
		double num3 = (double)this.orbit.z * Math.Cos(totalSeconds * this.speed);
		base.transform.position = this.pivot.position + this.pivotOffset + new Vector3((float)num, (float)num2, (float)num3);
	}

	[SerializeField]
	private Vector3 orbit;

	[SerializeField]
	private Transform pivot;

	[SerializeField]
	private Vector3 pivotOffset;

	[SerializeField]
	private double speed = 1.0;

	private DateTime anchor = new DateTime(2026, 4, 1);
}
