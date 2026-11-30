using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GorillaNetworking;
using GorillaNetworking.ScheduledEvents;
using PlayFab;
using UnityEngine;
using UnityEngine.Events;

public class TimedUnityEventDispatcher : MonoBehaviour, IGorillaSliceableSimple
{
	private async void Initialize()
	{
		if (this.readyState != TimedUnityEventDispatcher.ReadyState.Initializing && this.readyState != TimedUnityEventDispatcher.ReadyState.Ready)
		{
			this.readyState = TimedUnityEventDispatcher.ReadyState.Initializing;
			for (int i = 0; i < this.nodes.Length; i++)
			{
				if (this.nodes[i].DispatchOnInitialize)
				{
					this.nodes[i].Activate(0f);
				}
			}
			switch (this.mode)
			{
			case TimedUnityEventDispatcher.TimedUnityEventDispatcherMode.FIXED:
				this.onDateRetrieved(this.dateTime);
				break;
			case TimedUnityEventDispatcher.TimedUnityEventDispatcherMode.TITLE_DATA:
				while (PlayFabTitleDataCache.Instance == null)
				{
					await Task.Yield();
				}
				PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, new Action<string>(this.onDateRetrieved), new Action<PlayFabError>(this.OnTDError), false);
				break;
			case TimedUnityEventDispatcher.TimedUnityEventDispatcherMode.SCHEDULED_EVENT:
			{
				this.nodeList.Clear();
				for (int j = 0; j < this.nodes.Length; j++)
				{
					this.nodes[j].Initialize();
					if (!this.nodes[j].DispatchOnInitialize)
					{
						this.nodeList.Add(this.nodes[j]);
					}
				}
				this.nodeList.Sort();
				this.activeNodeIndex = 0;
				this.readyState = TimedUnityEventDispatcher.ReadyState.Ready;
				break;
			}
			}
		}
	}

	private void onDateRetrieved(string s)
	{
		try
		{
			this.SetStartDate(DateTime.Parse(s));
			this.readyState = TimedUnityEventDispatcher.ReadyState.Ready;
		}
		catch (Exception ex)
		{
			Debug.LogError("TimedUnityEventDispatcher :: onDateRetrieved :: " + ex.Message + " :: " + ex.StackTrace);
			this.readyState = TimedUnityEventDispatcher.ReadyState.Crashed;
		}
	}

	public void StartNow(float delay)
	{
		throw new Exception("Oops! Function not available in production builds.");
	}

	private void SetStartDate(DateTime d)
	{
		this.nodeList.Clear();
		for (int i = 0; i < this.nodes.Length; i++)
		{
			if (!this.nodes[i].DispatchOnInitialize)
			{
				this.nodes[i].Initialize(d);
				this.nodeList.Add(this.nodes[i]);
			}
		}
		this.nodeList.Sort();
		this.activeNodeIndex = 0;
	}

	private void OnTDError(PlayFabError error)
	{
		Debug.LogError(string.Format("TitleDataDateRefActivation :: onTDError :: {0}", error));
		this.readyState = TimedUnityEventDispatcher.ReadyState.Crashed;
	}

	private void OnEnable()
	{
		this.Initialize();
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
	}

	private void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
	}

	void IGorillaSliceableSimple.SliceUpdate()
	{
		if (this.readyState != TimedUnityEventDispatcher.ReadyState.Ready)
		{
			return;
		}
		TimedUnityEventDispatcher.TimedUnityEventDispatcherMode timedUnityEventDispatcherMode = this.mode;
		if (timedUnityEventDispatcherMode > TimedUnityEventDispatcher.TimedUnityEventDispatcherMode.TITLE_DATA)
		{
			if (timedUnityEventDispatcherMode != TimedUnityEventDispatcher.TimedUnityEventDispatcherMode.SCHEDULED_EVENT)
			{
				return;
			}
			ScheduledEventManager instance = ScheduledEventManager.Instance;
			if (this.activeNodeIndex >= this.nodeList.Count || !instance.DataReady)
			{
				return;
			}
			ScheduledEventPhase currentPhase = instance.CurrentPhase;
			if (currentPhase != ScheduledEventPhase.During && currentPhase != ScheduledEventPhase.After)
			{
				return;
			}
			int num = ((currentPhase == ScheduledEventPhase.After) ? int.MaxValue : instance.EventSubphase);
			TimeSpan timeSpan = instance.EventSubphaseStartTime - instance.PreviousEventSubphaseStartTime;
			while (this.activeNodeIndex < this.nodeList.Count && this.nodeList[this.activeNodeIndex].SubphaseOrder < num)
			{
				TimedUnityEventDispatcher.TimedUnityEventDispatcherNode timedUnityEventDispatcherNode = this.nodeList[this.activeNodeIndex];
				timedUnityEventDispatcherNode.ActivatePersistent((float)(timeSpan - timedUnityEventDispatcherNode.ActivationDelay).TotalSeconds);
				this.activeNodeIndex++;
			}
			if (this.activeNodeIndex < this.nodeList.Count)
			{
				TimedUnityEventDispatcher.TimedUnityEventDispatcherNode timedUnityEventDispatcherNode2 = this.nodeList[this.activeNodeIndex];
				double totalSeconds = (DateTime.Now - instance.EventSubphaseStartTime).TotalSeconds;
				if (timedUnityEventDispatcherNode2.SubphaseOrder == num && totalSeconds >= 0.0)
				{
					timedUnityEventDispatcherNode2.Activate((float)totalSeconds);
					this.activeNodeIndex++;
				}
			}
		}
		else if (this.activeNodeIndex < this.nodeList.Count)
		{
			DateTime serverTime = GorillaComputer.instance.GetServerTime();
			if (serverTime.Year < 2000)
			{
				return;
			}
			if (this.nodeList[this.activeNodeIndex].ActivationTime <= serverTime)
			{
				this.nodeList[this.activeNodeIndex].Activate(serverTime);
				this.activeNodeIndex++;
				return;
			}
		}
	}

	[SerializeField]
	private TimedUnityEventDispatcher.TimedUnityEventDispatcherMode mode;

	[SerializeField]
	private string dateTime;

	[SerializeField]
	private string titleDataKey;

	[SerializeField]
	private TimedUnityEventDispatcher.TimedUnityEventDispatcherNode[] nodes;

	private TimedUnityEventDispatcher.ReadyState readyState;

	private List<TimedUnityEventDispatcher.TimedUnityEventDispatcherNode> nodeList = new List<TimedUnityEventDispatcher.TimedUnityEventDispatcherNode>();

	private int activeNodeIndex;

	private enum TimedUnityEventDispatcherMode
	{
		FIXED,
		TITLE_DATA,
		SCHEDULED_EVENT
	}

	private enum ReadyState
	{
		None,
		Initializing,
		Ready,
		Crashed
	}

	[Serializable]
	private class TimedUnityEventDispatcherNode : IComparable<TimedUnityEventDispatcher.TimedUnityEventDispatcherNode>
	{
		public bool DispatchOnInitialize
		{
			get
			{
				return this.dispatchOnInitialize;
			}
		}

		public int SubphaseOrder
		{
			get
			{
				return this.subphase;
			}
		}

		public DateTime ActivationTime { get; private set; }

		public TimeSpan ActivationDelay { get; private set; }

		public void Initialize(DateTime refTime)
		{
			this.Initialize();
			this.ActivationTime = refTime + this.ActivationDelay;
		}

		public void Initialize()
		{
			this.ActivationDelay = new TimeSpan(this.hrs, this.min, this.sec);
			if (this.afterEvent)
			{
				this.subphase = int.MaxValue;
			}
		}

		public void Activate(DateTime now)
		{
			float num = (float)(now - this.ActivationTime).TotalSeconds;
			this.Activate(num);
		}

		private void Activate()
		{
			this.Activate(0f);
		}

		public void Activate(float late)
		{
			if (late < 1f)
			{
				UnityEvent unityEvent = this.payload;
				if (unityEvent != null)
				{
					unityEvent.Invoke();
				}
			}
			UnityEvent<float> unityEvent2 = this.persistantPayload;
			if (unityEvent2 == null)
			{
				return;
			}
			unityEvent2.Invoke(late);
		}

		public void ActivatePersistent(float late)
		{
			UnityEvent<float> unityEvent = this.persistantPayload;
			if (unityEvent == null)
			{
				return;
			}
			unityEvent.Invoke(late);
		}

		int IComparable<TimedUnityEventDispatcher.TimedUnityEventDispatcherNode>.CompareTo(TimedUnityEventDispatcher.TimedUnityEventDispatcherNode other)
		{
			if (this.SubphaseOrder == other.SubphaseOrder)
			{
				return (this.hrs * 3600 + this.min * 60 + this.sec).CompareTo(other.hrs * 3600 + other.min * 60 + other.sec);
			}
			return this.SubphaseOrder.CompareTo(other.SubphaseOrder);
		}

		[SerializeField]
		private bool dispatchOnInitialize;

		[SerializeField]
		private int subphase;

		[SerializeField]
		private bool afterEvent;

		[SerializeField]
		private int hrs;

		[SerializeField]
		private int min;

		[SerializeField]
		private int sec;

		[SerializeField]
		private UnityEvent payload;

		[SerializeField]
		private UnityEvent<float> persistantPayload;
	}
}
