using System;
using UnityEngine;

namespace GorillaTag
{
	[RequireComponent(typeof(VRRigCollection))]
	public class CosmeticCameraDisableNotifier : MonoBehaviour
	{
		private void Awake()
		{
			if (!base.TryGetComponent<VRRigCollection>(out this._vrrigCollection))
			{
				this._vrrigCollection = this.AddComponent<VRRigCollection>();
			}
			VRRigCollection vrrigCollection = this._vrrigCollection;
			vrrigCollection.playerEnteredCollection = (Action<RigContainer>)Delegate.Combine(vrrigCollection.playerEnteredCollection, new Action<RigContainer>(this.PlayerEnteredTryOnSpace));
			VRRigCollection vrrigCollection2 = this._vrrigCollection;
			vrrigCollection2.playerLeftCollection = (Action<RigContainer>)Delegate.Combine(vrrigCollection2.playerLeftCollection, new Action<RigContainer>(this.PlayerLeftTryOnSpace));
		}

		private void LateUpdate()
		{
			bool flag = !this._localPlayerInside && (this._displayRenderer == null || this._displayRenderer.isVisible);
			if (this._cosmeticCamera.enabled != flag)
			{
				this._cosmeticCamera.enabled = flag;
			}
		}

		private void PlayerEnteredTryOnSpace(RigContainer playerRig)
		{
			if (playerRig.Rig.isLocal)
			{
				this._localPlayerInside = true;
			}
		}

		private void PlayerLeftTryOnSpace(RigContainer playerRig)
		{
			if (playerRig.Rig.isLocal)
			{
				this._localPlayerInside = false;
			}
		}

		private VRRigCollection _vrrigCollection;

		[SerializeField]
		private Camera _cosmeticCamera;

		[Tooltip("Surface showing the camera's render texture. When set, the camera only renders while this is visible.")]
		[SerializeField]
		private Renderer _displayRenderer;

		private bool _localPlayerInside;
	}
}
