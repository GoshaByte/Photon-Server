using System;
using UnityEngine;

public class EnableSkeletonOverlays : MonoBehaviour
{
	private void OnEnable()
	{
		Shader.SetGlobalFloat(this._BlackAndWhite, 1f);
		GorillaBodyRenderer.EnableSkeletonOverlays(this.bodyMaterial, this.skeletonMaterial);
	}

	private void OnDisable()
	{
		Shader.SetGlobalFloat(this._BlackAndWhite, 0f);
		GorillaBodyRenderer.DisableSkeletonOverlays();
	}

	[SerializeField]
	private Material bodyMaterial;

	[SerializeField]
	private Material skeletonMaterial;

	private ShaderHashId _BlackAndWhite = "_GreyZoneActive";
}
