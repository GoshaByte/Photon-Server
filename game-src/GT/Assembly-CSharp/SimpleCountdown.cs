using System;
using System.Threading.Tasks;
using GorillaNetworking;
using GorillaNetworking.ScheduledEvents;
using Newtonsoft.Json;
using PlayFab;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshPro))]
[AddComponentMenu("GorillaTag/Environment/Simple Countdown")]
public class SimpleCountdown : ObservableBehavior
{
	private async void Start()
	{
		this.tmp = base.GetComponent<TextMeshPro>();
		switch (this.mode)
		{
		case SimpleCountdown.Mode.TitleData:
			while (PlayFabTitleDataCache.Instance == null)
			{
				await Task.Yield();
			}
			PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, new Action<string>(this.OnTD), new Action<PlayFabError>(this.OnTDError), false);
			break;
		case SimpleCountdown.Mode.FixedDate:
			this.ParseDateTime();
			break;
		case SimpleCountdown.Mode.TimeSync:
			if (GorillaComputer.instance != null)
			{
				DateTime serverTime = GorillaComputer.instance.GetServerTime();
				this.dt = this.timeSyncRule.GetPrevious(serverTime);
			}
			break;
		case SimpleCountdown.Mode.EventStart:
		case SimpleCountdown.Mode.EventEnd:
			while (PlayFabTitleDataCache.Instance == null || !TitleDataActivation.UpdatedReferenceDateFromTitleData)
			{
				await Task.Yield();
			}
			PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, new Action<string>(this.OnEventTD), new Action<PlayFabError>(this.OnEventTDError), false);
			break;
		}
	}

	private void OnEventTD(string s)
	{
		TitleDataActivation.TitleDataActivationData titleDataActivationData;
		try
		{
			titleDataActivationData = JsonConvert.DeserializeObject<TitleDataActivation.TitleDataActivationData>(s);
		}
		catch (Exception ex)
		{
			Debug.LogError("SimpleCountdown :: onEventTD ::" + ex.Message + " string was " + s);
			return;
		}
		int num = 0;
		while (titleDataActivationData != null && titleDataActivationData.Data != null && num < titleDataActivationData.Data.Length)
		{
			if (titleDataActivationData.Data[num].TitleDataObjectID == this.titleDataObjectID)
			{
				this.activationData = titleDataActivationData.Data[num];
				return;
			}
			num++;
		}
	}

	private void OnEventTDError(PlayFabError error)
	{
		Debug.LogError(string.Concat(new string[] { "SimpleCountdown component on ", base.name, " failed to get '", this.titleDataKey, "' from title data :: ", error.ErrorMessage }));
	}

	private DateTime GetEventWindowDateTime(DateTime now)
	{
		if (this.activationData == null)
		{
			return now;
		}
		bool flag = false;
		DateTime minValue = DateTime.MinValue;
		TitleDataActivation.AbsoluteDateTimeWindow[] absoluteDateTimeWindow = this.activationData.AbsoluteDateTimeWindow;
		int num = 0;
		while (absoluteDateTimeWindow != null && num < absoluteDateTimeWindow.Length)
		{
			SimpleCountdown.ConsiderTime((this.mode == SimpleCountdown.Mode.EventStart) ? absoluteDateTimeWindow[num].StartDate : absoluteDateTimeWindow[num].EndDate, now, ref flag, ref minValue);
			num++;
		}
		TitleDataActivation.RelativeDateTimeWindow[] relativeDateTimeWindow = this.activationData.RelativeDateTimeWindow;
		int num2 = 0;
		while (relativeDateTimeWindow != null && num2 < relativeDateTimeWindow.Length)
		{
			SimpleCountdown.ConsiderTime((this.mode == SimpleCountdown.Mode.EventStart) ? relativeDateTimeWindow[num2].StartDate : relativeDateTimeWindow[num2].EndDate, now, ref flag, ref minValue);
			num2++;
		}
		if (!flag)
		{
			return now;
		}
		return minValue;
	}

	private static void ConsiderTime(DateTime candidate, DateTime now, ref bool found, ref DateTime target)
	{
		if (candidate <= now)
		{
			return;
		}
		if (found && candidate >= target)
		{
			return;
		}
		found = true;
		target = candidate;
	}

	private void OnTD(string s)
	{
		this.date = s;
		this.ParseDateTime();
	}

	private void OnTDError(PlayFabError error)
	{
		Debug.Log(string.Concat(new string[] { "SimpleCountdown component on ", base.name, " failed to get '", this.titleDataKey, "' from title data. Using Fallback: '", this.date, "'" }));
		this.ParseDateTime();
	}

	private void ParseDateTime()
	{
		if (!DateTime.TryParse(this.date, out this.dt))
		{
			Debug.Log(string.Concat(new string[] { "SimpleCountdown component on ", base.name, " has an unparsable date string: '", this.date, "'" }));
			Object.Destroy(base.gameObject);
		}
	}

	protected override void ObservableSliceUpdate()
	{
		if (GorillaComputer.instance == null)
		{
			return;
		}
		DateTime dateTime = this.dt;
		DateTime serverTime = GorillaComputer.instance.GetServerTime();
		TimeSpan timeSpan;
		if (this.overrideDt < serverTime)
		{
			if (this.overrideDt > DateTime.MinValue)
			{
				Action manualCountdownComplete = this.ManualCountdownComplete;
				if (manualCountdownComplete != null)
				{
					manualCountdownComplete();
				}
				this.overrideDt = DateTime.MinValue;
			}
			if (this.mode == SimpleCountdown.Mode.TimeSync)
			{
				this.dt = this.timeSyncRule.GetNext(serverTime);
			}
			else if (this.mode == SimpleCountdown.Mode.ScheduledEvent)
			{
				double num = ((ScheduledEventManager.Instance != null && ScheduledEventManager.Instance.SecondsUntilEventStart > 0.0) ? ScheduledEventManager.Instance.SecondsUntilEventStart : 0.0);
				this.dt = serverTime.AddSeconds(num);
			}
			else if (this.mode == SimpleCountdown.Mode.EventStart || this.mode == SimpleCountdown.Mode.EventEnd)
			{
				this.dt = this.GetEventWindowDateTime(serverTime);
			}
			timeSpan = this.dt - serverTime;
		}
		else
		{
			timeSpan = this.overrideDt - serverTime;
		}
		if (timeSpan.TotalHours <= (double)this.hourRange.x || timeSpan.TotalHours >= (double)this.hourRange.y)
		{
			timeSpan = timeSpan.Multiply(0.0);
		}
		switch (this.displayFormat)
		{
		case SimpleCountdown.DisplayFormat.DD_HH_MM_SS:
			this.tmp.text = string.Format("{0:00}:{1:00}:{2:00}:{3:00}", new object[] { timeSpan.Days, timeSpan.Hours, timeSpan.Minutes, timeSpan.Seconds });
			return;
		case SimpleCountdown.DisplayFormat.HH_MM_SS:
			this.tmp.text = string.Format("{0:00}:{1:00}:{2:00}", Math.Floor(timeSpan.TotalHours), timeSpan.Minutes, timeSpan.Seconds);
			return;
		case SimpleCountdown.DisplayFormat.DD_HH_MM:
			this.tmp.text = string.Format("{0:00}:{1:00}:{2:00}", timeSpan.Days, timeSpan.Hours, timeSpan.Minutes);
			return;
		case SimpleCountdown.DisplayFormat.HH_MM:
			this.tmp.text = string.Format("{0:00}:{1:00}", Math.Floor(timeSpan.TotalHours), timeSpan.Minutes);
			return;
		case SimpleCountdown.DisplayFormat.MM_SS:
			this.tmp.text = string.Format("{0:00}:{1:00}", Math.Floor(timeSpan.TotalMinutes), timeSpan.Seconds);
			return;
		default:
			return;
		}
	}

	protected override void OnBecameObservable()
	{
	}

	protected override void OnLostObservable()
	{
	}

	public void StartCountdown(int seconds)
	{
		this.overrideDt = GorillaComputer.instance.GetServerTime().AddSeconds((double)seconds);
	}

	[SerializeField]
	private SimpleCountdown.DisplayFormat displayFormat;

	[SerializeField]
	private SimpleCountdown.Mode mode = SimpleCountdown.Mode.TitleData;

	[SerializeField]
	private string titleDataKey;

	[SerializeField]
	private string titleDataObjectID;

	[SerializeField]
	private string date;

	[SerializeField]
	private ServerTimeSyncRule timeSyncRule;

	[SerializeField]
	private Vector2 hourRange = new Vector2(float.MinValue, float.MaxValue);

	private DateTime dt;

	private TitleDataActivation.TitleDataObjectActivationData activationData;

	private TextMeshPro tmp;

	private DateTime overrideDt = DateTime.MinValue;

	public Action ManualCountdownComplete;

	private enum Mode
	{
		None,
		TitleData,
		FixedDate,
		TimeSync,
		ScheduledEvent,
		EventStart,
		EventEnd
	}

	private enum DisplayFormat
	{
		DD_HH_MM_SS,
		HH_MM_SS,
		DD_HH_MM,
		HH_MM,
		MM_SS
	}
}
