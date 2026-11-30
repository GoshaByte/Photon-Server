using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaNetworking
{
	public class SubCosmeticSignalReceiver : MonoBehaviour
	{
		public void ReceiveSignal(int signal)
		{
			for (int i = 0; i < this.triggers.Count; i++)
			{
				SubCosmeticSignalReceiver.SignalTrigger signalTrigger = this.triggers[i];
				if (signalTrigger != null && signalTrigger.signal == signal && (!signalTrigger.triggerOnce || !signalTrigger.hasTriggered))
				{
					UnityEvent onSignalReceived = signalTrigger.onSignalReceived;
					if (onSignalReceived != null)
					{
						onSignalReceived.Invoke();
					}
					if (signalTrigger.triggerOnce)
					{
						signalTrigger.hasTriggered = true;
					}
				}
			}
			UnityEvent<int> unityEvent = this.onAnySignal;
			if (unityEvent == null)
			{
				return;
			}
			unityEvent.Invoke(signal);
		}

		[Tooltip("Resets all 'triggerOnce' flags so single-fire triggers can fire again.")]
		public void ResetTriggers()
		{
			for (int i = 0; i < this.triggers.Count; i++)
			{
				if (this.triggers[i] != null)
				{
					this.triggers[i].hasTriggered = false;
				}
			}
		}

		[Header("Signal Triggers")]
		[SerializeField]
		private List<SubCosmeticSignalReceiver.SignalTrigger> triggers = new List<SubCosmeticSignalReceiver.SignalTrigger>();

		[Header("Catch-All")]
		[Tooltip("[Optional] event fired for every received signal regardless of value, after any specific triggers above run")]
		public UnityEvent<int> onAnySignal;

		[Serializable]
		public class SignalTrigger
		{
			[Tooltip("Integer signal value that fires this trigger")]
			public int signal;

			[Tooltip("Events invoked when this signal is received")]
			public UnityEvent onSignalReceived;

			[Tooltip("Fire only once per session, ignoring subsequent broadcasts of the same signal")]
			public bool triggerOnce;

			[NonSerialized]
			public bool hasTriggered;
		}
	}
}
