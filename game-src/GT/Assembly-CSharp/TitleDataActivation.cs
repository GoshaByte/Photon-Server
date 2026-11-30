using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GorillaNetworking;
using Newtonsoft.Json;
using PlayFab;
using UnityEngine;

public class TitleDataActivation : MonoBehaviour, IGorillaSliceableSimple
{
	[RuntimeInitializeOnLoadMethod]
	private static async void RuntimeInit()
	{
		TitleDataActivation.ReferenceDate = DateTime.Parse("1/1/2001");
		TitleDataActivation.UpdatedReferenceDateFromTitleData = false;
		while (PlayFabTitleDataCache.Instance == null)
		{
			await Task.Yield();
		}
		PlayFabTitleDataCache.Instance.GetTitleData("ActivationReferenceDate", new Action<string>(TitleDataActivation.OnTDReferenceDate), new Action<PlayFabError>(TitleDataActivation.OnTDReferenceDateError), false);
	}

	private static void OnTDReferenceDate(string s)
	{
		if (!DateTime.TryParse(s, out TitleDataActivation.ReferenceDate))
		{
			Debug.LogError("TitleDataActivation :: OnTDReferenceDate :: No Reference Date Set!!");
			return;
		}
		TitleDataActivation.UpdatedReferenceDateFromTitleData = true;
	}

	private static void OnTDReferenceDateError(PlayFabError error)
	{
		Debug.LogError("TitleDataActivation :: OnTDReferenceDateError :: No Reference Date Set!! :: " + error.ErrorMessage);
	}

	public bool IsActive
	{
		get
		{
			return this.onOffState;
		}
	}

	public event Action<bool> OnActivationStateChanged;

	private async void Initialize()
	{
		if (!this.initialized)
		{
			List<GameObject> list = new List<GameObject>();
			for (int i = 0; i < base.transform.childCount; i++)
			{
				GameObject gameObject = base.transform.GetChild(i).gameObject;
				gameObject.SetActive(false);
				list.Add(gameObject);
			}
			this.gameObjects = list.ToArray();
			this.initialized = true;
			if (!this.titleDataKey.IsNullOrEmpty())
			{
				while (PlayFabTitleDataCache.Instance == null || !TitleDataActivation.UpdatedReferenceDateFromTitleData)
				{
					await Task.Yield();
				}
				PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, new Action<string>(this.OnTD), new Action<PlayFabError>(this.OnTDError), false);
			}
		}
	}

	private void OnTD(string s)
	{
		TitleDataActivation.TitleDataActivationData titleDataActivationData = null;
		try
		{
			titleDataActivationData = JsonConvert.DeserializeObject<TitleDataActivation.TitleDataActivationData>(s);
		}
		catch (Exception ex)
		{
			Debug.LogError("TitleDataActivation :: OnTD ::" + ex.Message + " string was " + s);
			return;
		}
		if (((titleDataActivationData != null) ? titleDataActivationData.Data : null) != null)
		{
			for (int i = 0; i < titleDataActivationData.Data.Length; i++)
			{
				if (titleDataActivationData.Data[i].TitleDataObjectID == this.titleDataObjectID)
				{
					this.activationData = titleDataActivationData.Data[i];
					return;
				}
			}
			return;
		}
		Debug.LogError("TitleDataActivation :: OnTD :: no Data in " + this.titleDataKey + ", string was " + s);
	}

	private void OnTDError(PlayFabError error)
	{
		Debug.LogError(string.Format("TitleDataActivation on {0} :: OnTDError :: {1} :: {2}", AssetUtils.GetGameObjectPath(base.gameObject), this.titleDataKey, error));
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
		if (this.activationData == null)
		{
			return;
		}
		DateTime serverTime = GorillaComputer.instance.GetServerTime();
		if (serverTime.Year < 2000)
		{
			return;
		}
		bool flag = false;
		float num = 0f;
		int num2 = 0;
		while (this.activationData.AbsoluteDateTimeWindow != null && num2 < this.activationData.AbsoluteDateTimeWindow.Length && !flag)
		{
			this.activationData.AbsoluteDateTimeWindow[num2].IsInWindow(serverTime, out flag, out num);
			num2++;
		}
		int num3 = 0;
		while (this.activationData.RelativeDateTimeWindow != null && num3 < this.activationData.RelativeDateTimeWindow.Length && !flag)
		{
			this.activationData.RelativeDateTimeWindow[num3].IsInWindow(serverTime, out flag, out num);
			num3++;
		}
		if (flag != this.onOffState)
		{
			this.SetState(flag, num);
			this.onOffState = flag;
			Action<bool> onActivationStateChanged = this.OnActivationStateChanged;
			if (onActivationStateChanged == null)
			{
				return;
			}
			onActivationStateChanged(flag);
		}
	}

	private void SetState(bool onOff, float delayedActivation)
	{
		for (int i = 0; i < this.gameObjects.Length; i++)
		{
			this.gameObjects[i].SetActive(onOff);
			if (onOff && delayedActivation > 0f)
			{
				Animator[] componentsInChildren = this.gameObjects[i].GetComponentsInChildren<Animator>();
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					int fullPathHash = componentsInChildren[j].GetCurrentAnimatorStateInfo(0).fullPathHash;
					componentsInChildren[j].PlayInFixedTime(fullPathHash, 0, delayedActivation);
				}
			}
		}
	}

	public float GetDelayedActivationTime()
	{
		DateTime serverTime = GorillaComputer.instance.GetServerTime();
		if (serverTime.Year < 2000)
		{
			return 0f;
		}
		bool flag = false;
		float num = 0f;
		int num2 = 0;
		while (this.activationData.AbsoluteDateTimeWindow != null && num2 < this.activationData.AbsoluteDateTimeWindow.Length && !flag)
		{
			this.activationData.AbsoluteDateTimeWindow[num2].IsInWindow(serverTime, out flag, out num);
			num2++;
		}
		int num3 = 0;
		while (this.activationData.RelativeDateTimeWindow != null && num3 < this.activationData.RelativeDateTimeWindow.Length && !flag)
		{
			this.activationData.RelativeDateTimeWindow[num3].IsInWindow(serverTime, out flag, out num);
			num3++;
		}
		return Mathf.Max(0f, num);
	}

	public void PlayAnimatorAtScheduledTime(Animator animator)
	{
		float delayedActivationTime = this.GetDelayedActivationTime();
		int fullPathHash = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
		animator.PlayInFixedTime(fullPathHash, 0, this.GetDelayedActivationTime());
		AudioSource[] componentsInChildren = animator.GetComponentsInChildren<AudioSource>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (componentsInChildren[i].playOnAwake && componentsInChildren[i].clip != null && componentsInChildren[i].clip.length > delayedActivationTime)
			{
				componentsInChildren[i].time = delayedActivationTime;
			}
		}
	}

	public static DateTime ReferenceDate = DateTime.Parse("1/1/2001");

	public static bool UpdatedReferenceDateFromTitleData = false;

	[SerializeField]
	private string titleDataKey;

	[SerializeField]
	private string titleDataObjectID;

	private TitleDataActivation.TitleDataObjectActivationData activationData;

	private GameObject[] gameObjects;

	private bool initialized;

	private bool onOffState;

	[Serializable]
	public class TitleDataActivationData
	{
		public TitleDataActivation.TitleDataObjectActivationData[] Data
		{
			get
			{
				return this.data;
			}
			set
			{
				this.data = value;
			}
		}

		[SerializeField]
		private TitleDataActivation.TitleDataObjectActivationData[] data;

		private bool validated;
	}

	[Serializable]
	public class TitleDataObjectActivationData
	{
		public string TitleDataObjectID
		{
			get
			{
				return this.titleDataObjectID;
			}
			set
			{
				this.titleDataObjectID = value;
			}
		}

		public TitleDataActivation.AbsoluteDateTimeWindow[] AbsoluteDateTimeWindow
		{
			get
			{
				return this.absoluteDateTimeWindow;
			}
			set
			{
				this.absoluteDateTimeWindow = value;
			}
		}

		public TitleDataActivation.RelativeDateTimeWindow[] RelativeDateTimeWindow
		{
			get
			{
				return this.relativeDateTimeWindow;
			}
			set
			{
				this.relativeDateTimeWindow = value;
			}
		}

		[SerializeField]
		private string titleDataObjectID;

		[SerializeField]
		private TitleDataActivation.AbsoluteDateTimeWindow[] absoluteDateTimeWindow;

		[SerializeField]
		private TitleDataActivation.RelativeDateTimeWindow[] relativeDateTimeWindow;

		private bool validated;
	}

	[Serializable]
	public class AbsoluteDateTimeWindow
	{
		[JsonIgnore]
		public DateTime StartDate
		{
			get
			{
				return this.dtStart;
			}
		}

		[JsonIgnore]
		public DateTime EndDate
		{
			get
			{
				return this.dtEnd;
			}
		}

		public string StartDateTime
		{
			get
			{
				return this.startDateTime;
			}
			set
			{
				if (DateTime.TryParse(value, out this.dtStart))
				{
					this.startDateTime = this.dtStart.ToString();
				}
			}
		}

		public string EndDateTime
		{
			get
			{
				return this.endDateTime;
			}
			set
			{
				if (DateTime.TryParse(value, out this.dtEnd))
				{
					this.endDateTime = this.dtEnd.ToString();
				}
			}
		}

		public void IsInWindow(DateTime d, out bool inRange, out float delay)
		{
			inRange = d >= this.dtStart && d <= this.dtEnd;
			delay = (float)(d - this.dtStart).TotalSeconds;
		}

		protected DateTime dtStart;

		protected DateTime dtEnd;

		[SerializeField]
		private string startDateTime;

		[SerializeField]
		private string endDateTime;
	}

	[Serializable]
	public class RelativeDateTimeWindow
	{
		[JsonIgnore]
		public DateTime StartDate
		{
			get
			{
				return this.dtStart;
			}
		}

		[JsonIgnore]
		public DateTime EndDate
		{
			get
			{
				return this.dtEnd;
			}
		}

		public TitleDataActivation.RelativeDateTime StartDateTime
		{
			get
			{
				return this.startDateTime;
			}
			set
			{
				this.startDateTime = value;
				this.dtStart = TitleDataActivation.ReferenceDate.AddDays((double)this.startDateTime.DaysPast).AddHours((double)this.startDateTime.Hours).AddMinutes((double)this.startDateTime.Minutes)
					.AddSeconds((double)this.startDateTime.Seconds);
			}
		}

		public TitleDataActivation.RelativeDateTime EndDateTime
		{
			get
			{
				return this.endDateTime;
			}
			set
			{
				this.endDateTime = value;
				this.dtEnd = TitleDataActivation.ReferenceDate.AddDays((double)this.endDateTime.DaysPast).AddHours((double)this.endDateTime.Hours).AddMinutes((double)this.endDateTime.Minutes)
					.AddSeconds((double)this.endDateTime.Seconds);
			}
		}

		public void IsInWindow(DateTime d, out bool inRange, out float delay)
		{
			inRange = d >= this.dtStart && d <= this.dtEnd;
			delay = (float)(d - this.dtStart).TotalSeconds;
		}

		protected DateTime dtStart;

		protected DateTime dtEnd;

		[SerializeField]
		private TitleDataActivation.RelativeDateTime startDateTime;

		[SerializeField]
		private TitleDataActivation.RelativeDateTime endDateTime;
	}

	[Serializable]
	public struct RelativeDateTime
	{
		public int DaysPast;

		public int Hours;

		public int Minutes;

		public int Seconds;
	}
}
