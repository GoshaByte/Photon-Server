using System;
using UnityEngine;

namespace GorillaTag.Rendering
{
	public class LocalSkyboxRotationDriver : MonoBehaviour
	{
		private void LateUpdate()
		{
			if (this.rotationSource == null)
			{
				return;
			}
			Shader.SetGlobalMatrix(LocalSkyboxRotationDriver._LocalSkyboxRotation, Matrix4x4.Rotate(this.rotationSource.rotation));
		}

		private void OnDisable()
		{
			Shader.SetGlobalMatrix(LocalSkyboxRotationDriver._LocalSkyboxRotation, Matrix4x4.identity);
		}

		private static readonly int _LocalSkyboxRotation = Shader.PropertyToID("_LocalSkyboxRotation");

		[Tooltip("The sky's rotation mirrors this Transform's world rotation. Only rotation is used - position and scale are ignored.")]
		[SerializeField]
		private Transform rotationSource;
	}
}
