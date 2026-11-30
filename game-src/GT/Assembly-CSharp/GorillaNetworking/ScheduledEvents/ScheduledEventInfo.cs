using System;

namespace GorillaNetworking.ScheduledEvents
{
	public struct ScheduledEventInfo
	{
		public static ScheduledEventInfo None
		{
			get
			{
				return new ScheduledEventInfo
				{
					isActive = false
				};
			}
		}

		public bool isActive;

		public DateTime scheduledStart;
	}
}
