using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GorillaNetworking;
using PlayFab;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class TitleDataDateRefActivation : MonoBehaviour, IGorillaSliceableSimple
{
	private async void Initialize()
	{
		if (this.readyState != TitleDataDateRefActivation.ReadyState.Initializing && this.readyState != TitleDataDateRefActivation.ReadyState.Ready)
		{
			this.readyState = TitleDataDateRefActivation.ReadyState.Initializing;
			if (this.titleDataKey.IsNullOrEmpty())
			{
				this.OnTD("1/1/3001");
			}
			else
			{
				while (PlayFabTitleDataCache.Instance == null)
				{
					await Task.Yield();
				}
				PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, new Action<string>(this.OnTD), new Action<PlayFabError>(this.OnTDError), false);
			}
		}
	}

	private void OnTD(string s)
	{
		try
		{
			this.setStartDate(DateTime.Parse(s));
			this.readyState = TitleDataDateRefActivation.ReadyState.Ready;
		}
		catch (Exception ex)
		{
			Debug.LogError("TitleDataDateRefActivation :: onTD :: " + ex.Message + " :: " + ex.StackTrace);
			this.readyState = TitleDataDateRefActivation.ReadyState.Crashed;
		}
	}

	public void StartNow(float delay)
	{
		this.setStartDate(GorillaComputer.instance.GetServerTime().AddSeconds((double)delay));
	}

	private void setStartDate(DateTime d)
	{
		this.nodeList.Clear();
		for (int i = 0; i < this.nodes.Length; i++)
		{
			this.nodes[i].Initialize(d);
			this.nodeList.Add(this.nodes[i]);
		}
		this.nodeList.Sort();
		this.activations = 0;
	}

	private void OnTDError(PlayFabError error)
	{
		Debug.LogError(string.Format("TitleDataDateRefActivation :: onTDError :: {0}", error));
		this.readyState = TitleDataDateRefActivation.ReadyState.Crashed;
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
		if (this.readyState != TitleDataDateRefActivation.ReadyState.Ready || this.nodeList.Count == 0)
		{
			return;
		}
		DateTime serverTime = GorillaComputer.instance.GetServerTime();
		if (serverTime.Year < 2000)
		{
			return;
		}
		if (this.tmpStatus != null)
		{
			this.tmpStatus.text = string.Format("action {0} of {1} in {2:g} s", this.activations + 1, this.nodes.Length, this.nodeList[0].ActivationTime - GorillaComputer.instance.GetServerTime());
		}
		if (this.nodeList[0].ActivationTime <= serverTime)
		{
			this.nodeList[0].Activate(serverTime);
			this.nodeList.RemoveAt(0);
			this.activations++;
		}
	}

	[SerializeField]
	private string titleDataKey;

	[SerializeField]
	private TitleDataDateRefActivation.TitleDataDateRefActivationTarget[] nodes;

	[SerializeField]
	private TMP_Text tmpStatus;

	private TitleDataDateRefActivation.ReadyState readyState;

	private List<TitleDataDateRefActivation.TitleDataDateRefActivationTarget> nodeList = new List<TitleDataDateRefActivation.TitleDataDateRefActivationTarget>();

	private int activations;

	private enum ReadyState
	{
		None,
		Initializing,
		Ready,
		Crashed
	}

	[Serializable]
	private class TitleDataDateRefActivationTarget : IComparable<TitleDataDateRefActivation.TitleDataDateRefActivationTarget>
	{
		public GameObject GameObject
		{
			get
			{
				return this.gameObject;
			}
		}

		public DateTime ActivationTime
		{
			get
			{
				return this.dateTime;
			}
		}

		public void Initialize(DateTime refTime)
		{
			this.dateTime = refTime.AddHours((double)this.hrs).AddMinutes((double)this.min).AddSeconds((double)this.sec);
		}

		public void Activate(DateTime now)
		{
			float num = (float)(now - this.dateTime).TotalSeconds;
			this.Activate(num);
		}

		public void Activate()
		{
			this.Activate(0f);
		}

		private void Activate(float late)
		{
			if (this.gameObject != null)
			{
				this.gameObject.SetActive(this.activationState);
			}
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

		int IComparable<TitleDataDateRefActivation.TitleDataDateRefActivationTarget>.CompareTo(TitleDataDateRefActivation.TitleDataDateRefActivationTarget other)
		{
			return (this.hrs * 3600 + this.min * 60 + this.sec).CompareTo(other.hrs * 3600 + other.min * 60 + other.sec);
		}

		[SerializeField]
		private bool activationState;

		[SerializeField]
		private GameObject gameObject;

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

		private DateTime dateTime = DateTime.MaxValue;
	}
}
