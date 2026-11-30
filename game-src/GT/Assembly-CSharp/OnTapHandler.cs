using System;
using UnityEngine;
using UnityEngine.Events;

public class OnTapHandler : Tappable
{
	public override void OnTapLocal(float tapStrength, float tapTime, PhotonMessageInfoWrapped sender)
	{
		UnityEvent onTapEvents = this.OnTapEvents;
		if (onTapEvents == null)
		{
			return;
		}
		onTapEvents.Invoke();
	}

	public override void OnGrabLocal(float tapTime, PhotonMessageInfoWrapped sender)
	{
		UnityEvent onGrabEvents = this.OnGrabEvents;
		if (onGrabEvents == null)
		{
			return;
		}
		onGrabEvents.Invoke();
	}

	public override void OnReleaseLocal(float tapTime, PhotonMessageInfoWrapped sender)
	{
		UnityEvent onReleaseEvents = this.OnReleaseEvents;
		if (onReleaseEvents == null)
		{
			return;
		}
		onReleaseEvents.Invoke();
	}

	[SerializeField]
	private UnityEvent OnTapEvents;

	[SerializeField]
	private UnityEvent OnGrabEvents;

	[SerializeField]
	private UnityEvent OnReleaseEvents;
}
