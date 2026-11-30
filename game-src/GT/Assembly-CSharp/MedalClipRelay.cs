using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class MedalClipRelay : MonoBehaviour, IGorillaSliceableSimple
{
	[RuntimeInitializeOnLoadMethod]
	private static void RuntimeInitializeOnLoad()
	{
		MedalClipRelay._url = string.Empty;
		MedalClipRelay._APIKey = string.Empty;
		MedalClipRelay._clips = null;
		MedalClipRelay._clipStreaks = null;
		MedalClipRelay._clipsTypes = null;
	}

	private void Start()
	{
		MedalClipRelay._url = this.url;
		MedalClipRelay._APIKey = this.APIKey;
		MedalClipRelay._clips = new Dictionary<MedalClipRelay.MedalClip.ClipType, MedalClipRelay.MedalClip>();
		for (int i = 0; i < this.clips.Length; i++)
		{
			MedalClipRelay._clips.Add(this.clips[i].MyClipType, this.clips[i]);
		}
		MedalClipRelay._clipStreaks = new Dictionary<MedalClipRelay.MedalClip.ClipType, MedalClipRelay.MedalClipStreak>();
		MedalClipRelay._clipsTypes = new List<MedalClipRelay.MedalClip.ClipType>();
	}

	private void OnEnable()
	{
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
	}

	private void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
	}

	public static void Clip(MedalClipRelay.MedalClip.ClipType ct)
	{
		if (MedalClipRelay._clips == null)
		{
			return;
		}
		MedalClipRelay.MedalClip medalClip;
		if (!MedalClipRelay._clips.TryGetValue(ct, out medalClip) || medalClip == null)
		{
			return;
		}
		if (medalClip.ReqOccurances > 1 && medalClip.ReqTimeWindow > 0f)
		{
			if (!MedalClipRelay._clipStreaks.ContainsKey(medalClip.MyClipType))
			{
				MedalClipRelay._clipStreaks.Add(medalClip.MyClipType, new MedalClipRelay.MedalClipStreak
				{
					reqOccurances = medalClip.ReqOccurances,
					reqTimeWindow = medalClip.ReqTimeWindow,
					firstOccuranceTime = Time.time
				});
			}
			MedalClipRelay._clipStreaks[medalClip.MyClipType].lastOccuranceTime = Time.time;
			MedalClipRelay._clipStreaks[medalClip.MyClipType].occurances++;
			return;
		}
		UnityWebRequest unityWebRequest = UnityWebRequest.Post(MedalClipRelay._url, medalClip.Payload, "application/json; charset=utf-8");
		unityWebRequest.SetRequestHeader("publicKey", MedalClipRelay._APIKey);
		unityWebRequest.SendWebRequest();
	}

	public void RequestClip(MedalClipRelay.MedalClip.ClipType ct)
	{
		MedalClipRelay.Clip(ct);
	}

	void IGorillaSliceableSimple.SliceUpdate()
	{
		if (MedalClipRelay._clips == null)
		{
			return;
		}
		MedalClipRelay._clipsTypes.Clear();
		foreach (KeyValuePair<MedalClipRelay.MedalClip.ClipType, MedalClipRelay.MedalClipStreak> keyValuePair in MedalClipRelay._clipStreaks)
		{
			if (keyValuePair.Value.lastOccuranceTime + keyValuePair.Value.reqTimeWindow < Time.time)
			{
				if (MedalClipRelay._clips.ContainsKey(keyValuePair.Key) && keyValuePair.Value.occurances >= keyValuePair.Value.reqOccurances)
				{
					int num = Mathf.CeilToInt(keyValuePair.Value.lastOccuranceTime - keyValuePair.Value.firstOccuranceTime + (float)MedalClipRelay._clips[keyValuePair.Key].CaptureDelayMs / 1000f - keyValuePair.Value.reqTimeWindow);
					UnityWebRequest unityWebRequest = UnityWebRequest.Post(MedalClipRelay._url, MedalClipRelay.MedalClip.GetPayload(MedalClipRelay._clips[keyValuePair.Key].EventId, MedalClipRelay._clips[keyValuePair.Key].EventName, num, MedalClipRelay._clips[keyValuePair.Key].CaptureDelayMs), "application/json; charset=utf-8");
					unityWebRequest.SetRequestHeader("publicKey", MedalClipRelay._APIKey);
					unityWebRequest.SendWebRequest();
				}
				MedalClipRelay._clipsTypes.Add(keyValuePair.Key);
			}
		}
		foreach (MedalClipRelay.MedalClip.ClipType clipType in MedalClipRelay._clipsTypes)
		{
			MedalClipRelay._clipStreaks.Remove(clipType);
		}
	}

	[SerializeField]
	private string url = "http://localhost:12665/api/v1/event/invoke";

	[SerializeField]
	private string APIKey = "pub_WsOlLdOhswUDwW1hwF3qxj0VwqVTO3U7";

	[SerializeField]
	private MedalClipRelay.MedalClip[] clips;

	private static string _url;

	private static string _APIKey;

	private static Dictionary<MedalClipRelay.MedalClip.ClipType, MedalClipRelay.MedalClip> _clips;

	private static Dictionary<MedalClipRelay.MedalClip.ClipType, MedalClipRelay.MedalClipStreak> _clipStreaks;

	private static List<MedalClipRelay.MedalClip.ClipType> _clipsTypes;

	[Serializable]
	public class MedalClip
	{
		public string Payload
		{
			get
			{
				return MedalClipRelay.MedalClip.GetPayload(this.EventId, this.eventName, this.Duration, this.captureDelayMs);
			}
		}

		public MedalClipRelay.MedalClip.ClipType MyClipType
		{
			get
			{
				return this.clipType;
			}
		}

		public string EventId
		{
			get
			{
				return this.eventId;
			}
		}

		public string EventName
		{
			get
			{
				return this.eventName;
			}
		}

		public int ReqOccurances
		{
			get
			{
				return this.reqOccurances;
			}
		}

		public float ReqTimeWindow
		{
			get
			{
				return this.reqTimeWindow;
			}
		}

		public int Duration
		{
			get
			{
				return this.duration;
			}
			set
			{
				this.duration = value;
			}
		}

		public int CaptureDelayMs
		{
			get
			{
				return this.captureDelayMs;
			}
			set
			{
				this.captureDelayMs = value;
			}
		}

		public static string GetPayload(string eventId, string eventName, int duration, int captureDelayMs)
		{
			return string.Format("{{\"eventId\":\"{0}\",\"eventName\":\"{1}\",\"triggerActions\":[\"SaveClip\"],\"clipOptions\":{{\"duration\":{2},\"captureDelayMs\":{3}}}}}", new object[] { eventId, eventName, duration, captureDelayMs });
		}

		[SerializeField]
		private MedalClipRelay.MedalClip.ClipType clipType;

		[SerializeField]
		private string eventId;

		[SerializeField]
		private string eventName;

		[SerializeField]
		private int duration = 15;

		[SerializeField]
		private int captureDelayMs = 10000;

		[SerializeField]
		private int reqOccurances = 1;

		[SerializeField]
		private float reqTimeWindow;

		public enum ClipType
		{
			Tag,
			TagStreak
		}
	}

	public class MedalClipStreak
	{
		public float firstOccuranceTime;

		public float lastOccuranceTime;

		public int occurances;

		public int reqOccurances;

		public float reqTimeWindow;
	}
}
