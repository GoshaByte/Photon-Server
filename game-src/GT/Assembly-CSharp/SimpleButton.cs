using System;
using UnityEngine;
using UnityEngine.Events;

public class SimpleButton : MonoBehaviour, IClickable
{
	protected void OnTriggerEnter(Collider collider)
	{
		if (this.activator != null || Time.time - this.pressTime < this.coolDown)
		{
			return;
		}
		GorillaTriggerColliderHandIndicator componentInParent = collider.gameObject.GetComponentInParent<GorillaTriggerColliderHandIndicator>();
		if (!componentInParent)
		{
			return;
		}
		this.activator = collider.gameObject;
		this.pressTime = Time.time;
		if (this.audioCLipIndex > 0)
		{
			GorillaTagger.Instance.offlineVRRig.PlayHandTapLocal(this.audioCLipIndex, componentInParent.isLeftHand, 0.05f);
			GorillaTagger.Instance.StartVibration(componentInParent.isLeftHand, GorillaTagger.Instance.tapHapticStrength / 2f, GorillaTagger.Instance.tapHapticDuration);
		}
		this.DoPress(componentInParent.isLeftHand);
	}

	protected void OnTriggerExit(Collider collider)
	{
		if (this.activator == collider.gameObject)
		{
			this.activator = null;
			this.pressTime = Time.time;
			UnityEvent release = this.Release;
			if (release == null)
			{
				return;
			}
			release.Invoke();
		}
	}

	private void DoPress(bool isLeft)
	{
		UnityEvent press = this.Press;
		if (press != null)
		{
			press.Invoke();
		}
		this.handlePress(isLeft);
	}

	protected virtual void handlePress(bool isLeft)
	{
	}

	public void Click(bool leftHand = false)
	{
		this.DoPress(false);
	}

	protected GameObject activator;

	private float pressTime;

	[SerializeField]
	private float coolDown = 0.1f;

	[SerializeField]
	private int audioCLipIndex = 67;

	[SerializeField]
	private UnityEvent Press;

	[SerializeField]
	private UnityEvent Release;
}
