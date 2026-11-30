using System;
using UnityEngine;

namespace GorillaNetworking.ScheduledEvents
{
	public class TestScheduledEventSeenToggleButton : GorillaPressableButton
	{
		public override void Start()
		{
			base.Start();
			this.RefreshFromPrefs();
			this.nextPollTime = Time.time + 1f;
		}

		private void Update()
		{
			if (Time.time < this.nextPollTime)
			{
				return;
			}
			this.nextPollTime = Time.time + 1f;
			this.RefreshFromPrefs();
		}

		public override void ButtonActivation()
		{
			DateTime dateTime = ((GorillaComputer.instance != null) ? GorillaComputer.instance.GetServerTime() : DateTime.UtcNow);
			if (ScheduledEventMatchmaking.HasSeenScheduledEventRecently(dateTime))
			{
				PlayerPrefs.DeleteKey("lastSawScheduledEventTime");
			}
			else
			{
				ScheduledEventMatchmaking.MarkSeenScheduledEventNow(dateTime);
			}
			this.RefreshFromPrefs();
		}

		private void RefreshFromPrefs()
		{
			DateTime dateTime = ((GorillaComputer.instance != null) ? GorillaComputer.instance.GetServerTime() : DateTime.UtcNow);
			this.isOn = ScheduledEventMatchmaking.HasSeenScheduledEventRecently(dateTime);
			this.UpdateColor();
		}

		private const float PollInterval = 1f;

		private float nextPollTime;
	}
}
