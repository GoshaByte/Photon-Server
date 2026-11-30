using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaNetworking.ScheduledEvents
{
	public class ScheduledEventActivation : MonoBehaviour
	{
		private void OnEnable()
		{
			if (ScheduledEventManager.Instance == null)
			{
				base.StartCoroutine(this.SubscribeWhenReady());
				return;
			}
			this.Subscribe();
		}

		private IEnumerator SubscribeWhenReady()
		{
			while (ScheduledEventManager.Instance == null)
			{
				yield return null;
			}
			if (base.isActiveAndEnabled)
			{
				this.Subscribe();
			}
			yield break;
		}

		private void Subscribe()
		{
			if (this.subscribed)
			{
				return;
			}
			this.subscribed = true;
			ScheduledEventManager.Instance.OnPhaseChanged += this.OnPhaseChanged;
			ScheduledEventManager.Instance.OnSubphaseChanged += this.OnSubphaseChanged;
			this.currentPhase = ScheduledEventManager.Instance.CurrentPhase;
			this.currentSubphase = ScheduledEventManager.Instance.EventSubphase;
			this.ApplyAll();
		}

		private void OnDisable()
		{
			if (this.subscribed && ScheduledEventManager.Instance != null)
			{
				ScheduledEventManager.Instance.OnPhaseChanged -= this.OnPhaseChanged;
				ScheduledEventManager.Instance.OnSubphaseChanged -= this.OnSubphaseChanged;
			}
			this.subscribed = false;
		}

		private void OnPhaseChanged(ScheduledEventPhase phase)
		{
			this.currentPhase = phase;
			this.ApplyAll();
		}

		private void OnSubphaseChanged(int subphase)
		{
			this.currentSubphase = subphase;
			if (this.currentPhase == ScheduledEventPhase.During)
			{
				this.ApplyAll();
			}
		}

		private void ApplyAll()
		{
			if (this.nodes == null)
			{
				return;
			}
			for (int i = 0; i < this.nodes.Length; i++)
			{
				this.nodes[i].Apply(this.currentPhase, this.currentSubphase);
			}
		}

		[SerializeField]
		private ScheduledEventActivation.ScheduledEventActivationTarget[] nodes;

		private bool subscribed;

		private ScheduledEventPhase currentPhase = ScheduledEventPhase.None;

		private int currentSubphase = -1;

		[Serializable]
		private class ScheduledEventActivationTarget
		{
			public bool MatchesPhase(ScheduledEventPhase phase)
			{
				switch (phase)
				{
				case ScheduledEventPhase.Before:
					return this.enableBefore;
				case ScheduledEventPhase.During:
					return this.enableDuring;
				case ScheduledEventPhase.After:
					return this.enableAfter;
				case ScheduledEventPhase.NoEvent:
					return this.enableIfNoEvent;
				default:
					return false;
				}
			}

			public bool IsActive(ScheduledEventPhase phase, int subphase)
			{
				return this.MatchesPhase(phase) && (phase != ScheduledEventPhase.During || this.duringSubphases == null || this.duringSubphases.Length == 0 || Array.IndexOf<int>(this.duringSubphases, subphase) >= 0);
			}

			public void Apply(ScheduledEventPhase phase, int subphase)
			{
				if (this.gameObject == null)
				{
					return;
				}
				bool flag = this.IsActive(phase, subphase);
				if (this.gameObject.activeSelf == flag)
				{
					return;
				}
				this.gameObject.SetActive(flag);
				if (flag)
				{
					UnityEvent unityEvent = this.onActivate;
					if (unityEvent == null)
					{
						return;
					}
					unityEvent.Invoke();
					return;
				}
				else
				{
					UnityEvent unityEvent2 = this.onDeactivate;
					if (unityEvent2 == null)
					{
						return;
					}
					unityEvent2.Invoke();
					return;
				}
			}

			[SerializeField]
			private GameObject gameObject;

			[SerializeField]
			private bool enableBefore;

			[SerializeField]
			private bool enableDuring;

			[SerializeField]
			private bool enableAfter;

			[SerializeField]
			private bool enableIfNoEvent;

			[Tooltip("Subphases (ScheduledEventManager.EventSubphase) in which this object is active during the event. Leave empty to be active for the entire During phase regardless of subphase.")]
			[SerializeField]
			private int[] duringSubphases;

			[SerializeField]
			private UnityEvent onActivate;

			[SerializeField]
			private UnityEvent onDeactivate;
		}
	}
}
