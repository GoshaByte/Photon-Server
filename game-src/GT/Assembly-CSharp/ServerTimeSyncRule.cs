using System;
using UnityEngine;

[CreateAssetMenu(fileName = "ServerTimeSyncRule", menuName = "ScriptableObjects/Networking/ServerTimeSyncRule")]
public class ServerTimeSyncRule : ScriptableObject
{
	public DateTime GetPrevious(DateTime dt)
	{
		DateTime dateTime = DateTime.MinValue;
		switch (this.unit)
		{
		case ServerTimeSyncRule.Unit.Hours:
			dateTime = new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, 0, 0);
			dateTime = dateTime.AddHours((double)(-(double)(dt.Hour % this.value)));
			break;
		case ServerTimeSyncRule.Unit.Minutes:
			dateTime = new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, 0);
			dateTime = dateTime.AddMinutes((double)(-(double)(dt.Minute % this.value)));
			break;
		case ServerTimeSyncRule.Unit.Seconds:
			dateTime = new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, dt.Second);
			dateTime = dateTime.AddSeconds((double)(-(double)(dt.Second % this.value)));
			break;
		}
		return dateTime;
	}

	public DateTime GetNext(DateTime dt)
	{
		DateTime dateTime = DateTime.MaxValue;
		switch (this.unit)
		{
		case ServerTimeSyncRule.Unit.Hours:
			dateTime = new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, 0, 0);
			dateTime = dateTime.AddHours((double)(this.value - dt.Hour % this.value));
			break;
		case ServerTimeSyncRule.Unit.Minutes:
			dateTime = new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, 0);
			dateTime = dateTime.AddMinutes((double)(this.value - dt.Minute % this.value));
			break;
		case ServerTimeSyncRule.Unit.Seconds:
			dateTime = new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, dt.Second);
			dateTime = dateTime.AddSeconds((double)(this.value - dt.Second % this.value));
			break;
		}
		return dateTime;
	}

	[SerializeField]
	private ServerTimeSyncRule.Unit unit;

	[SerializeField]
	private int value;

	private enum Unit
	{
		Hours,
		Minutes,
		Seconds
	}
}
