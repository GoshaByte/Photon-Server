using System;
using GorillaLocomotion;
using UnityEngine;

public class RadialMaterialFade : MonoBehaviour
{
	private void Update()
	{
		if (this.material == null || this.target == null)
		{
			return;
		}
		Camera mainCamera = GTPlayer.Instance.mainCamera;
		if (mainCamera == null)
		{
			return;
		}
		float num = Vector3.Distance(mainCamera.transform.position, this.target.position);
		float num2 = Mathf.InverseLerp(this.minDistance, this.maxDistance, num);
		float num3 = Mathf.Lerp(this.alphaAtMinDistance, this.alphaAtMaxDistance, num2);
		Color color = this.material.GetColor(RadialMaterialFade.colorID);
		color.a = num3;
		this.material.SetColor(RadialMaterialFade.colorID, color);
	}

	[SerializeField]
	private Material material;

	[SerializeField]
	private Transform target;

	[Header("Distance")]
	[SerializeField]
	private float minDistance = 1f;

	[SerializeField]
	private float maxDistance = 10f;

	[Header("Alpha")]
	[SerializeField]
	[Range(0f, 1f)]
	private float alphaAtMinDistance;

	[SerializeField]
	[Range(0f, 1f)]
	private float alphaAtMaxDistance = 1f;

	private static readonly int colorID = Shader.PropertyToID("_Color");
}
