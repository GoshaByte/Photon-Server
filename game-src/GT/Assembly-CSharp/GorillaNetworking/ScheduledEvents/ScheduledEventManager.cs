using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using PlayFab;
using UnityEngine;

namespace GorillaNetworking.ScheduledEvents
{
	[RequireComponent(typeof(PhotonView))]
	public class ScheduledEventManager : MonoBehaviour, IGorillaSliceableSimple, IInRoomCallbacks, IPunObservable
	{
		public static ScheduledEventManager Instance { get; private set; }

		public TimeSpan GracePeriod
		{
			get
			{
				return this.gracePeriodDuration;
			}
		}

		public bool DataReady
		{
			get
			{
				return !this.fetchInFlight;
			}
		}

		public bool IsResolved
		{
			get
			{
				return this.startKind > ScheduledEventManager.StartKind.Unresolved;
			}
		}

		public bool HasEvent
		{
			get
			{
				return this.startKind == ScheduledEventManager.StartKind.Scheduled;
			}
		}

		public double SecondsUntilEventStart
		{
			get
			{
				if (!this.HasEvent)
				{
					return 0.0;
				}
				return PhotonTimestamp.Now.SecondsUntil(this.scheduledStart);
			}
		}

		public ScheduledEventPhase CurrentPhase
		{
			get
			{
				return this.currentPhase;
			}
		}

		public int EventSubphase
		{
			get
			{
				return this.eventSubphase;
			}
		}

		public DateTime PreviousEventSubphaseStartTime { get; private set; }

		public DateTime EventSubphaseStartTime { get; private set; }

		public event Action OnChanged;

		public event Action<ScheduledEventPhase> OnPhaseChanged;

		public event Action<int> OnSubphaseChanged;

		public void SetEventSubphase(int subphase)
		{
			if (subphase == this.eventSubphase)
			{
				return;
			}
			if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient)
			{
				return;
			}
			this.eventSubphase = subphase;
			this.PreviousEventSubphaseStartTime = this.EventSubphaseStartTime;
			this.EventSubphaseStartTime = DateTime.Now;
			Action<int> onSubphaseChanged = this.OnSubphaseChanged;
			if (onSubphaseChanged == null)
			{
				return;
			}
			onSubphaseChanged(subphase);
		}

		private void Awake()
		{
			if (ScheduledEventManager.Instance != null && ScheduledEventManager.Instance != this)
			{
				Object.Destroy(this);
				return;
			}
			ScheduledEventManager.Instance = this;
			this.currentPhase = ScheduledEventPhase.None;
		}

		private async void Start()
		{
			if (this.useForcedEventTime)
			{
				this.ApplyForcedEventTime();
			}
			else if (!string.IsNullOrEmpty(this.titleDataKey))
			{
				await this.FetchReferenceDate();
			}
			PhotonNetwork.AddCallbackTarget(this);
			if (NetworkSystem.Instance != null)
			{
				NetworkSystem.Instance.OnMultiplayerStarted += this.OnMultiplayerStarted;
				NetworkSystem.Instance.OnReturnedToSinglePlayer += this.OnReturnedToSinglePlayer;
				if (NetworkSystem.Instance.InRoom)
				{
					this.OnMultiplayerStarted();
				}
			}
			if (GorillaComputer.instance != null)
			{
				GorillaComputer instance = GorillaComputer.instance;
				instance.OnServerTimeUpdated = (Action)Delegate.Combine(instance.OnServerTimeUpdated, new Action(this.OnServerTimeUpdated));
			}
		}

		private void OnDestroy()
		{
			PhotonNetwork.RemoveCallbackTarget(this);
			if (NetworkSystem.Instance != null)
			{
				NetworkSystem.Instance.OnMultiplayerStarted -= this.OnMultiplayerStarted;
				NetworkSystem.Instance.OnReturnedToSinglePlayer -= this.OnReturnedToSinglePlayer;
			}
			if (GorillaComputer.instance != null)
			{
				GorillaComputer instance = GorillaComputer.instance;
				instance.OnServerTimeUpdated = (Action)Delegate.Remove(instance.OnServerTimeUpdated, new Action(this.OnServerTimeUpdated));
			}
			if (ScheduledEventManager.Instance == this)
			{
				ScheduledEventManager.Instance = null;
			}
		}

		private void OnEnable()
		{
			if (ScheduledEventManager.Instance == this)
			{
				GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
			}
		}

		private void OnDisable()
		{
			GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
		}

		public void SliceUpdate()
		{
			this.RefreshPhase();
		}

		public void Register(ScheduledEventControlledObject obj)
		{
			if (obj == null)
			{
				return;
			}
			this.registered.Add(obj);
			this.ApplyPhaseTo(obj);
		}

		public void Unregister(ScheduledEventControlledObject obj)
		{
			this.registered.Remove(obj);
		}

		private void ApplyPhaseTo(ScheduledEventControlledObject obj)
		{
			if (obj == null || obj.gameObject == null)
			{
				return;
			}
			bool flag = obj.MatchesPhase(this.currentPhase);
			if (obj.gameObject.activeSelf != flag)
			{
				obj.gameObject.SetActive(flag);
			}
		}

		private void ApplyPhaseToAll()
		{
			foreach (ScheduledEventControlledObject scheduledEventControlledObject in this.registered)
			{
				this.ApplyPhaseTo(scheduledEventControlledObject);
			}
		}

		private void RefreshPhase()
		{
			this.MaintainRoomStateAsMaster();
			ScheduledEventPhase scheduledEventPhase = this.ComputePhase();
			if (scheduledEventPhase == this.currentPhase)
			{
				return;
			}
			if (scheduledEventPhase == ScheduledEventPhase.During && this.currentPhase == ScheduledEventPhase.Before && NetworkSystem.Instance != null && NetworkSystem.Instance.InRoom && NetworkSystem.Instance.IsMasterClient && this.lastKnownState == "regular")
			{
				this.SetRoomState("event-in-progress");
			}
			this.currentPhase = scheduledEventPhase;
			if (scheduledEventPhase == ScheduledEventPhase.During)
			{
				this.SetEventSubphase(0);
			}
			Action<ScheduledEventPhase> onPhaseChanged = this.OnPhaseChanged;
			if (onPhaseChanged != null)
			{
				onPhaseChanged(scheduledEventPhase);
			}
			this.ApplyPhaseToAll();
		}

		private ScheduledEventPhase ComputePhase()
		{
			if (this.showEndedInRoom)
			{
				return ScheduledEventPhase.After;
			}
			if (this.lastKnownState == "event-in-progress")
			{
				return ScheduledEventPhase.During;
			}
			if (this.HasEvent)
			{
				if (!(PhotonTimestamp.Now >= this.scheduledStart))
				{
					return ScheduledEventPhase.Before;
				}
				return ScheduledEventPhase.During;
			}
			else
			{
				if (!(NetworkSystem.Instance != null) || !NetworkSystem.Instance.InRoom)
				{
					return this.ComputeOfflinePhase();
				}
				if (!this.useForcedEventTime && string.IsNullOrEmpty(this.titleDataKey))
				{
					return ScheduledEventPhase.NoEvent;
				}
				if (this.IsResolved)
				{
					return ScheduledEventPhase.After;
				}
				return ScheduledEventPhase.Before;
			}
		}

		private ScheduledEventPhase ComputeOfflinePhase()
		{
			if (!this.useForcedEventTime && string.IsNullOrEmpty(this.titleDataKey))
			{
				return ScheduledEventPhase.NoEvent;
			}
			if (!this.scheduledStartKnown)
			{
				return ScheduledEventPhase.Before;
			}
			DateTime serverTime = GorillaComputer.instance.GetServerTime();
			ScheduledEventInfo current = this.GetCurrent(serverTime);
			bool flag = ScheduledEventMatchmaking.HasSeenScheduledEventRecently(serverTime);
			if (ScheduledEventMatchmaking.ResolveCreateState(current, serverTime, flag) == "post-event")
			{
				return ScheduledEventPhase.After;
			}
			if (!current.isActive)
			{
				return ScheduledEventPhase.After;
			}
			return ScheduledEventPhase.Before;
		}

		private void OnServerTimeUpdated()
		{
			if (this.useForcedEventTime)
			{
				return;
			}
			if (!string.IsNullOrEmpty(this.titleDataKey) && !this.fetchInFlight)
			{
				this.FetchReferenceDate();
			}
		}

		private void ApplyForcedEventTime()
		{
			if (string.IsNullOrEmpty(this.forceEventTime))
			{
				Debug.Log("ScheduledEventManager :: useForcedEventTime is true but forceEventTime is empty");
				return;
			}
			DateTime dateTime;
			if (!DateTime.TryParse(this.forceEventTime, out dateTime))
			{
				Debug.Log("ScheduledEventManager :: could not parse forceEventTime '" + this.forceEventTime + "'");
				return;
			}
			this.scheduledStartUtc = ((dateTime.Kind == DateTimeKind.Utc) ? dateTime : DateTime.SpecifyKind(dateTime, DateTimeKind.Local)).ToUniversalTime();
			this.scheduledStartKnown = true;
		}

		private async Task FetchReferenceDate()
		{
			this.fetchInFlight = true;
			while (PlayFabTitleDataCache.Instance == null)
			{
				await Task.Yield();
			}
			PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, new Action<string>(this.OnTitleData), new Action<PlayFabError>(this.OnTitleDataError), false);
			PlayFabTitleDataCache.Instance.GetTitleData(this.graceTitleDataKey, new Action<string>(this.OnGraceTitleData), new Action<PlayFabError>(this.OnGraceTitleDataError), false);
		}

		private void OnTitleData(string raw)
		{
			this.fetchInFlight = false;
			DateTime dateTime;
			if (!DateTime.TryParse(raw, out dateTime))
			{
				Debug.Log("ScheduledEventManager :: could not parse title data '" + raw + "' for key " + this.titleDataKey);
				return;
			}
			this.scheduledStartUtc = ((dateTime.Kind == DateTimeKind.Unspecified) ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc) : dateTime.ToUniversalTime());
			this.scheduledStartKnown = true;
		}

		private void OnTitleDataError(PlayFabError error)
		{
			this.fetchInFlight = false;
			Debug.Log(string.Format("ScheduledEventManager :: title data fetch failed: {0}", error));
		}

		private void OnGraceTitleData(string raw)
		{
			this.fetchInFlight = false;
			if (!TimeSpan.TryParse(raw, out this.gracePeriodDuration))
			{
				Debug.Log("ScheduledEventManager :: could not parse time interval '" + raw + "' for key " + this.graceTitleDataKey);
				return;
			}
		}

		private void OnGraceTitleDataError(PlayFabError error)
		{
			this.fetchInFlight = false;
			Debug.Log(string.Format("ScheduledEventManager :: grace title data fetch failed: {0}", error));
			this.gracePeriodDuration = TimeSpan.FromMinutes(10.0);
		}

		public ScheduledEventInfo GetCurrent(DateTime serverNow)
		{
			if (!this.scheduledStartKnown)
			{
				return ScheduledEventInfo.None;
			}
			DateTime dateTime = this.scheduledStartUtc + this.gracePeriodDuration;
			if (serverNow >= dateTime)
			{
				return ScheduledEventInfo.None;
			}
			return new ScheduledEventInfo
			{
				isActive = true,
				scheduledStart = this.scheduledStartUtc
			};
		}

		private void OnMultiplayerStarted()
		{
			this.lastKnownState = this.ReadRoomState();
			this.showEndedInRoom = this.lastKnownState == "post-event";
			if (NetworkSystem.Instance.IsMasterClient && this.startKind == ScheduledEventManager.StartKind.Unresolved)
			{
				PhotonTimestamp? photonTimestamp = this.ComputeStartTime();
				if (photonTimestamp != null)
				{
					this.SetStartState(ScheduledEventManager.StartKind.Scheduled, photonTimestamp.Value);
				}
				else
				{
					this.SetStartState(ScheduledEventManager.StartKind.NoEvent, default(PhotonTimestamp));
				}
			}
			this.RefreshPhase();
		}

		private void OnReturnedToSinglePlayer()
		{
			this.lastKnownState = null;
			this.showEndedInRoom = false;
			this.SetStartState(ScheduledEventManager.StartKind.Unresolved, default(PhotonTimestamp));
			this.RefreshPhase();
		}

		public void OnShowEnded()
		{
			if (this.currentPhase == ScheduledEventPhase.During)
			{
				this.PreviousEventSubphaseStartTime = this.EventSubphaseStartTime;
				this.EventSubphaseStartTime = DateTime.Now;
			}
			if (!NetworkSystem.Instance.InRoom || !NetworkSystem.Instance.IsMasterClient)
			{
				return;
			}
			this.SetRoomState("post-event");
		}

		public void DebugStartCountdown()
		{
			if (!NetworkSystem.Instance.InRoom || !NetworkSystem.Instance.IsMasterClient)
			{
				return;
			}
			this.showEndedInRoom = false;
			if (this.lastKnownState != "regular")
			{
				this.SetRoomState("regular");
			}
			this.SetStartState(ScheduledEventManager.StartKind.Scheduled, PhotonTimestamp.Now + 5.0);
		}

		private string ReadRoomState()
		{
			if (PhotonNetwork.CurrentRoom == null)
			{
				return null;
			}
			object obj;
			if (PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue("scheduledEventState", out obj))
			{
				return obj as string;
			}
			return null;
		}

		private void SetRoomState(string state)
		{
			if (PhotonNetwork.CurrentRoom == null)
			{
				return;
			}
			Hashtable hashtable = new Hashtable { { "scheduledEventState", state } };
			PhotonNetwork.CurrentRoom.SetCustomProperties(hashtable, null, null);
		}

		void IInRoomCallbacks.OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
		{
			object obj;
			if (!propertiesThatChanged.TryGetValue("scheduledEventState", out obj))
			{
				return;
			}
			string text = this.lastKnownState;
			string text2 = obj as string;
			this.lastKnownState = text2;
			if (text == "event-in-progress" && text2 == "post-event")
			{
				ScheduledEventMatchmaking.MarkSeenScheduledEventNow(GorillaComputer.instance.GetServerTime());
			}
			if (text2 == "post-event")
			{
				this.showEndedInRoom = true;
			}
			else if (text2 == "event-in-progress")
			{
				this.showEndedInRoom = false;
			}
			this.RefreshPhase();
		}

		void IInRoomCallbacks.OnMasterClientSwitched(Player newMasterClient)
		{
		}

		void IInRoomCallbacks.OnPlayerEnteredRoom(Player newPlayer)
		{
		}

		void IInRoomCallbacks.OnPlayerLeftRoom(Player otherPlayer)
		{
		}

		void IInRoomCallbacks.OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
		{
		}

		private void MaintainRoomStateAsMaster()
		{
			if (NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom || !NetworkSystem.Instance.IsMasterClient)
			{
				return;
			}
			if (this.lastKnownState != "post-event")
			{
				return;
			}
			DateTime serverTime = GorillaComputer.instance.GetServerTime();
			if (ScheduledEventMatchmaking.GracePeriodEnded(this.GetCurrent(serverTime), serverTime))
			{
				this.SetRoomState("regular");
				this.lastKnownState = "regular";
			}
		}

		private PhotonTimestamp? ComputeStartTime()
		{
			if (this.lastKnownState == "event-in-progress" || this.lastKnownState == "post-event")
			{
				return null;
			}
			DateTime serverTime = GorillaComputer.instance.GetServerTime();
			ScheduledEventInfo current = this.GetCurrent(serverTime);
			if (!current.isActive)
			{
				return null;
			}
			double totalSeconds = (current.scheduledStart - serverTime).TotalSeconds;
			double num = 300.0;
			double num2 = Math.Max(totalSeconds, num);
			return new PhotonTimestamp?(PhotonTimestamp.Now + num2);
		}

		void IPunObservable.OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
		{
			if (stream.IsWriting)
			{
				double num;
				switch (this.startKind)
				{
				case ScheduledEventManager.StartKind.Unresolved:
					num = double.NaN;
					break;
				case ScheduledEventManager.StartKind.NoEvent:
					num = -1.0;
					break;
				case ScheduledEventManager.StartKind.Scheduled:
					num = this.scheduledStart.Value;
					break;
				default:
					num = double.NaN;
					break;
				}
				double num2 = num;
				stream.SendNext(num2);
				stream.SendNext(this.eventSubphase);
				return;
			}
			double num3 = (double)stream.ReceiveNext();
			if (!double.IsFinite(num3))
			{
				this.SetStartState(ScheduledEventManager.StartKind.Unresolved, default(PhotonTimestamp));
			}
			else if (num3 < 0.0)
			{
				this.SetStartState(ScheduledEventManager.StartKind.NoEvent, default(PhotonTimestamp));
			}
			else
			{
				this.SetStartState(ScheduledEventManager.StartKind.Scheduled, new PhotonTimestamp(num3));
			}
			int num4 = (int)stream.ReceiveNext();
			if (num4 != this.eventSubphase)
			{
				this.eventSubphase = num4;
				Action<int> onSubphaseChanged = this.OnSubphaseChanged;
				if (onSubphaseChanged == null)
				{
					return;
				}
				onSubphaseChanged(this.eventSubphase);
			}
		}

		private void SetStartState(ScheduledEventManager.StartKind kind, PhotonTimestamp ts)
		{
			if (kind == this.startKind)
			{
				if (kind != ScheduledEventManager.StartKind.Scheduled)
				{
					return;
				}
				if (ts.Value == this.scheduledStart.Value)
				{
					return;
				}
			}
			this.startKind = kind;
			this.scheduledStart = ts;
			Action onChanged = this.OnChanged;
			if (onChanged != null)
			{
				onChanged();
			}
			this.RefreshPhase();
		}

		internal void AddMinutes(int m)
		{
			this.scheduledStart = this.scheduledStart.AddSeconds((double)(m * -60));
		}

		public const int SCHEDULED_EVENT_MAX_DELAY_MINUTES = 5;

		public const int SCHEDULED_EVENT_SEEN_COOLDOWN_HOURS = 12;

		[Header("Schedule")]
		[SerializeField]
		[Tooltip("PlayFab Title Data key whose value parses as a DateTime (date + time of day). Empty = no event configured.")]
		private string titleDataKey;

		[SerializeField]
		[Tooltip("PlayFab Title Data key whose value parses as an ElapsedTime (e.g. \"00:10:00\").")]
		private string graceTitleDataKey;

		[SerializeField]
		[Tooltip("If true, ignore titleDataKey and use forceEventTime instead. For local testing without editing PlayFab Title Data.")]
		private bool useForcedEventTime;

		[SerializeField]
		[Tooltip("Event start time in LOCAL time (parsed via DateTime.Parse). Only used when useForcedEventTime is true. Example: 2026-04-21 14:30:00")]
		private string forceEventTime;

		private DateTime scheduledStartUtc = DateTime.MinValue;

		private TimeSpan gracePeriodDuration = TimeSpan.FromMinutes(10.0);

		private bool scheduledStartKnown;

		private bool fetchInFlight;

		private ScheduledEventManager.StartKind startKind;

		private PhotonTimestamp scheduledStart;

		private string lastKnownState;

		private bool showEndedInRoom;

		private ScheduledEventPhase currentPhase;

		private int eventSubphase = -1;

		private readonly HashSet<ScheduledEventControlledObject> registered = new HashSet<ScheduledEventControlledObject>();

		private enum StartKind
		{
			Unresolved,
			NoEvent,
			Scheduled
		}
	}
}
