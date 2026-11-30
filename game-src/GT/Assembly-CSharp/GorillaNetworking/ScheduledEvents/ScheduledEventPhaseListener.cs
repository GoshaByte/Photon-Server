using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaNetworking.ScheduledEvents
{
	public class ScheduledEventPhaseListener : MonoBehaviour
	{
		private void OnEnable()
		{
			if (ScheduledEventManager.Instance == null)
			{
				base.StartCoroutine(this.OnEnableDefered());
				return;
			}
			ScheduledEventManager.Instance.OnPhaseChanged += this.OnPhaseChange;
		}

		private IEnumerator OnEnableDefered()
		{
			while (ScheduledEventManager.Instance == null)
			{
				yield return null;
			}
			this.OnEnable();
			yield break;
		}

		private void OnPhaseChange(ScheduledEventPhase phase)
		{
			switch (phase)
			{
			case ScheduledEventPhase.Before:
			{
				UnityEvent<float> onBefore = this._onBefore;
				if (onBefore == null)
				{
					return;
				}
				onBefore.Invoke((float)ScheduledEventManager.Instance.SecondsUntilEventStart);
				return;
			}
			case ScheduledEventPhase.During:
			{
				UnityEvent<float> onDuring = this._onDuring;
				if (onDuring == null)
				{
					return;
				}
				onDuring.Invoke((float)ScheduledEventManager.Instance.SecondsUntilEventStart);
				return;
			}
			case ScheduledEventPhase.After:
			{
				UnityEvent<float> onAfter = this._onAfter;
				if (onAfter == null)
				{
					return;
				}
				onAfter.Invoke((float)ScheduledEventManager.Instance.SecondsUntilEventStart);
				return;
			}
			case ScheduledEventPhase.NoEvent:
			{
				UnityEvent<float> onNoEvent = this._onNoEvent;
				if (onNoEvent == null)
				{
					return;
				}
				onNoEvent.Invoke((float)ScheduledEventManager.Instance.SecondsUntilEventStart);
				return;
			}
			default:
				return;
			}
		}

		private void OnDisable()
		{
			ScheduledEventManager.Instance.OnPhaseChanged -= this.OnPhaseChange;
		}

		public void DebugStartCountdown()
		{
			ScheduledEventManager.Instance.DebugStartCountdown();
		}

		[SerializeField]
		private UnityEvent<float> _onBefore;

		[SerializeField]
		private UnityEvent<float> _onDuring;

		[SerializeField]
		private UnityEvent<float> _onAfter;

		[SerializeField]
		private UnityEvent<float> _onNoEvent;
	}
}
