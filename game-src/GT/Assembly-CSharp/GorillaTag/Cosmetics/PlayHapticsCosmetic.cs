using System;
using GorillaLocomotion;
using UnityEngine;

namespace GorillaTag.Cosmetics
{
	public class PlayHapticsCosmetic : MonoBehaviour
	{
		private void Awake()
		{
			this.parentTransferable = base.GetComponentInParent<TransferrableObject>();
			this.myHeldItem = base.GetComponentInParent<IHeldItem>();
		}

		public void PlayHaptics()
		{
			GorillaTagger.Instance.StartVibration(this.leftHand, this.hapticStrength, this.hapticDuration);
		}

		public void PlayHapticsTransferableObject()
		{
			this.PlayHapticsHeldItem();
		}

		public void PlayHapticsHeldItem()
		{
			bool flag;
			if (!(this.parentTransferable != null))
			{
				IHeldItem heldItem = this.myHeldItem;
				flag = heldItem != null && heldItem.IsMyItem();
			}
			else
			{
				flag = this.parentTransferable.IsMyItem();
			}
			if (!flag)
			{
				return;
			}
			bool flag2;
			if (!(this.parentTransferable != null))
			{
				IHeldItem heldItem2 = this.myHeldItem;
				flag2 = heldItem2 != null && heldItem2.InLeftHand();
			}
			else
			{
				flag2 = this.parentTransferable.InLeftHand();
			}
			bool flag3 = flag2;
			GorillaTagger.Instance.StartVibration(flag3, this.hapticStrength, this.hapticDuration);
		}

		public void PlayHaptics(bool isLeftHand)
		{
			GorillaTagger.Instance.StartVibration(isLeftHand, this.hapticStrength, this.hapticDuration);
		}

		public void PlayHapticsBothHands(bool isLeftHand)
		{
			this.PlayHaptics(false);
			this.PlayHaptics(true);
		}

		public void PlayHaptics(bool isLeftHand, float value)
		{
			GorillaTagger.Instance.StartVibration(isLeftHand, this.hapticStrength, this.hapticDuration);
		}

		public void PlayHapticsBothHands(bool isLeftHand, float value)
		{
			this.PlayHaptics(false, value);
			this.PlayHaptics(true, value);
		}

		public void PlayHaptics(bool isLeftHand, Collider other)
		{
			GorillaTagger.Instance.StartVibration(isLeftHand, this.hapticStrength, this.hapticDuration);
		}

		public void PlayHapticsBothHands(bool isLeftHand, Collider other)
		{
			this.PlayHaptics(false, other);
			this.PlayHaptics(true, other);
		}

		public void PlayHaptics(bool isLeftHand, Collision other)
		{
			GorillaTagger.Instance.StartVibration(isLeftHand, this.hapticStrength, this.hapticDuration);
		}

		public void PlayHapticsBothHands(bool isLeftHand, Collision other)
		{
			this.PlayHaptics(false, other);
			this.PlayHaptics(true, other);
		}

		public void PlayHapticsByButtonValue(bool isLeftHand, float strength)
		{
			float num = Mathf.InverseLerp(this.minHapticStrengthThreshold, this.maxHapticStrengthThreshold, strength);
			GorillaTagger.Instance.StartVibration(isLeftHand, num, this.hapticDuration);
		}

		public void PlayHapticsByButtonValueBothHands(bool isLeftHand, float strength)
		{
			this.PlayHapticsByButtonValue(false, strength);
			this.PlayHapticsByButtonValue(true, strength);
		}

		public void PlayHapticsByVelocity(bool isLeftHand, float velocity)
		{
			float num = GTPlayer.Instance.GetInteractPointVelocityTracker(isLeftHand).GetAverageVelocity(true, 0.15f, false).magnitude;
			num = Mathf.InverseLerp(this.minHapticStrengthThreshold, this.maxHapticStrengthThreshold, num);
			GorillaTagger.Instance.StartVibration(isLeftHand, num, this.hapticDuration);
		}

		public void PlayHapticsByVelocityBothHands(bool isLeftHand, float velocity)
		{
			this.PlayHapticsByVelocity(false, velocity);
			this.PlayHapticsByVelocity(true, velocity);
		}

		[SerializeField]
		private float hapticDuration;

		[SerializeField]
		private float hapticStrength;

		[SerializeField]
		private float minHapticStrengthThreshold;

		[SerializeField]
		private float maxHapticStrengthThreshold;

		[Tooltip("Only check this box if you are not setting the left/hand right from the subscriber")]
		[SerializeField]
		private bool leftHand;

		private TransferrableObject parentTransferable;

		private IHeldItem myHeldItem;
	}
}
