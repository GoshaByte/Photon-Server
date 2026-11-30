using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Seasonal/Bee Perch Point")]
public class BeePerchPoint : MonoBehaviour
{
	public Vector3 GetPoint()
	{
		return base.transform.TransformPoint(this.localPosition);
	}

	[SerializeField]
	private Vector3 localPosition;
}
