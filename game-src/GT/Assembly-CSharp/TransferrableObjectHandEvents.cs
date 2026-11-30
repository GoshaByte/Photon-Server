using System;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Cosmetics/Transferrable Object Hand Events")]
public class TransferrableObjectHandEvents : MonoBehaviour
{
	private void Awake()
	{
		if (this.transferrableObject == null)
		{
			this.transferrableObject = base.GetComponentInParent<TransferrableObject>();
		}
	}

	private void OnEnable()
	{
		if (this.transferrableObject == null)
		{
			return;
		}
		this.transferrableObject.OnPositionStateChanged += this.HandlePositionStateChanged;
		this.currentHand = TransferrableObjectHandEvents.HeldHand.Unknown;
		this.HandlePositionStateChanged(this.transferrableObject);
	}

	private void OnDisable()
	{
		if (this.transferrableObject != null)
		{
			this.transferrableObject.OnPositionStateChanged -= this.HandlePositionStateChanged;
		}
	}

	private void HandlePositionStateChanged(TransferrableObject obj)
	{
		TransferrableObjectHandEvents.HeldHand heldHand = (obj.InLeftHand() ? TransferrableObjectHandEvents.HeldHand.Left : (obj.InRightHand() ? TransferrableObjectHandEvents.HeldHand.Right : TransferrableObjectHandEvents.HeldHand.NotHeld));
		if (heldHand == this.currentHand)
		{
			return;
		}
		this.currentHand = heldHand;
		if (heldHand != TransferrableObjectHandEvents.HeldHand.Left)
		{
			if (heldHand != TransferrableObjectHandEvents.HeldHand.Right)
			{
				UnityEvent unityEvent = this.onNotHeld;
				if (unityEvent == null)
				{
					return;
				}
				unityEvent.Invoke();
				return;
			}
			else
			{
				UnityEvent unityEvent2 = this.onHeldRight;
				if (unityEvent2 == null)
				{
					return;
				}
				unityEvent2.Invoke();
				return;
			}
		}
		else
		{
			UnityEvent unityEvent3 = this.onHeldLeft;
			if (unityEvent3 == null)
			{
				return;
			}
			unityEvent3.Invoke();
			return;
		}
	}

	[SerializeField]
	private TransferrableObject transferrableObject;

	[SerializeField]
	private UnityEvent onHeldLeft;

	[SerializeField]
	private UnityEvent onHeldRight;

	[SerializeField]
	private UnityEvent onNotHeld;

	private TransferrableObjectHandEvents.HeldHand currentHand;

	private enum HeldHand
	{
		Unknown,
		NotHeld,
		Left,
		Right
	}
}
