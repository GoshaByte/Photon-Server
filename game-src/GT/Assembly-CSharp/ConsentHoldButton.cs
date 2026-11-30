using System;
using UnityEngine;

public class ConsentHoldButton : MonoBehaviour
{
	public event Action HoldComplete;

	public void SetInteractable(bool value)
	{
		this.interactable = value;
		if (!value)
		{
			this.ResetHold();
		}
		if (this.canvasGroup == null)
		{
			this.canvasGroup = base.GetComponent<CanvasGroup>();
			if (this.canvasGroup == null)
			{
				this.canvasGroup = base.gameObject.AddComponent<CanvasGroup>();
			}
		}
		this.canvasGroup.alpha = (value ? 1f : this.disabledAlpha);
	}

	public void ResetHold()
	{
		this.pressing = false;
		this.elapsed = 0f;
		this.pressingCollider = null;
		if (this.fill != null)
		{
			this.fill.localScale = new Vector3(0f, 1f, 1f);
		}
	}

	private void OnDisable()
	{
		this.ResetHold();
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!this.interactable || this.pressing || Time.time < this.cooldownUntil)
		{
			return;
		}
		GorillaTriggerColliderHandIndicator componentInParent = other.GetComponentInParent<GorillaTriggerColliderHandIndicator>();
		if (componentInParent == null)
		{
			return;
		}
		if ((componentInParent.isLeftHand && !this.leftHandPressable) || (!componentInParent.isLeftHand && !this.rightHandPressable))
		{
			return;
		}
		this.pressing = true;
		this.elapsed = 0f;
		this.pressingCollider = other;
		this.pressingHandIsLeft = componentInParent.isLeftHand;
		if (GorillaTagger.Instance != null)
		{
			GorillaTagger.Instance.StartVibration(componentInParent.isLeftHand, GorillaTagger.Instance.tapHapticStrength * this.feedback.pressHapticScale, GorillaTagger.Instance.tapHapticDuration);
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (this.pressing && other == this.pressingCollider)
		{
			this.ResetHold();
		}
	}

	private void Update()
	{
		if (!this.pressing)
		{
			return;
		}
		if (this.pressingCollider == null || !this.pressingCollider.gameObject.activeInHierarchy)
		{
			this.ResetHold();
			return;
		}
		this.elapsed += Time.deltaTime;
		float num = ((this.holdDurationSeconds > 0f) ? Mathf.Clamp01(this.elapsed / this.holdDurationSeconds) : 1f);
		if (this.fill != null)
		{
			this.fill.localScale = new Vector3(num, 1f, 1f);
		}
		if (GorillaTagger.Instance != null)
		{
			GorillaTagger.Instance.StartVibration(this.pressingHandIsLeft, GorillaTagger.Instance.tapHapticStrength * this.feedback.holdPulseHapticScale, Time.fixedDeltaTime);
		}
		if (num >= 1f)
		{
			bool flag = this.pressingHandIsLeft;
			this.ResetHold();
			this.cooldownUntil = Time.time + this.feedback.retriggerCooldownSeconds;
			if (GorillaTagger.Instance != null)
			{
				GorillaTagger.Instance.offlineVRRig.PlayHandTapLocal(this.feedback.completeSoundIndex, flag, this.feedback.completeSoundVolume);
				GorillaTagger.Instance.StartVibration(flag, GorillaTagger.Instance.tapHapticStrength * this.feedback.completeHapticScale, GorillaTagger.Instance.tapHapticDuration);
			}
			Action holdComplete = this.HoldComplete;
			if (holdComplete == null)
			{
				return;
			}
			holdComplete();
		}
	}

	[Tooltip("Seconds the button must be held before it triggers.")]
	[SerializeField]
	private float holdDurationSeconds = 1.5f;

	[SerializeField]
	private bool leftHandPressable;

	[SerializeField]
	private bool rightHandPressable = true;

	[Tooltip("Stretched child image scaled on X from 0 to 1 while held (pivot must be on the left edge).")]
	[SerializeField]
	private RectTransform fill;

	[SerializeField]
	private ConsentHoldButton.Feedback feedback = ConsentHoldButton.Feedback.Default;

	[Tooltip("Alpha applied to the button while it is not interactable.")]
	[SerializeField]
	private float disabledAlpha = 0.35f;

	private bool pressing;

	private float elapsed;

	private Collider pressingCollider;

	private bool pressingHandIsLeft;

	private float cooldownUntil;

	private bool interactable = true;

	private CanvasGroup canvasGroup;

	[Serializable]
	public struct Feedback
	{
		public static ConsentHoldButton.Feedback Default
		{
			get
			{
				return new ConsentHoldButton.Feedback
				{
					completeSoundIndex = 67,
					completeSoundVolume = 0.1f,
					pressHapticScale = 0.5f,
					holdPulseHapticScale = 0.25f,
					completeHapticScale = 1f,
					retriggerCooldownSeconds = 0.25f
				};
			}
		}

		[Tooltip("Hand-tap sound index passed to VRRig.PlayHandTapLocal when the hold completes.")]
		public int completeSoundIndex;

		public float completeSoundVolume;

		[Tooltip("Haptic strength while touching the button, as a multiplier on GorillaTagger.tapHapticStrength.")]
		public float pressHapticScale;

		[Tooltip("Haptic strength of the per-frame pulse while holding, as a multiplier on GorillaTagger.tapHapticStrength.")]
		public float holdPulseHapticScale;

		[Tooltip("Haptic strength when the hold completes, as a multiplier on GorillaTagger.tapHapticStrength.")]
		public float completeHapticScale;

		[Tooltip("Seconds after a completed hold before the button can be pressed again.")]
		public float retriggerCooldownSeconds;
	}
}
