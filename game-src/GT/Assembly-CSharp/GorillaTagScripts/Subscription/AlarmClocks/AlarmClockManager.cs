using System;
using System.Collections;
using System.Collections.Generic;
using GorillaLocomotion;
using GorillaNetworking;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.Subscription.AlarmClocks
{
	[DefaultExecutionOrder(10000)]
	public sealed class AlarmClockManager : MonoBehaviour
	{
		public static AlarmClockManager Instance { get; private set; }

		public bool Initialized { get; private set; }

		[field: OnEnterPlay_SetNull]
		public static event Action<string> OnActiveKeyChanged;

		public string ActiveKey { get; private set; } = "";

		private void Start()
		{
			if (AlarmClockManager.Instance != null)
			{
				Debug.LogError("Duplicate instance of singleton class AlarmClockManager.");
				Object.Destroy(this);
				return;
			}
			if (this._defaultSpawn == null)
			{
				Debug.LogError("No default spawn set in AlarmClockManager.");
				Object.Destroy(this);
				return;
			}
			AlarmClockManager.Instance = this;
			this.ActiveKey = PlayerPrefs.GetString("AlarmClock");
			if (!string.IsNullOrEmpty(this.ActiveKey))
			{
				AlarmClockManager.AlarmClockData clockData = this.GetClockData(this.ActiveKey);
				if (clockData != null && clockData.SpawnPoint != this._defaultSpawn)
				{
					this._activeClockData = clockData;
					this._teleportTarget = clockData.SpawnPoint;
					this.SendTelemetryEvent("wake_begin", this.ActiveKey);
					this._wakeUpCoroutine = base.StartCoroutine(this.PerformWakeUpSequence());
					return;
				}
			}
			this.Initialized = true;
		}

		private IEnumerator PerformWakeUpSequence()
		{
			while (!GTPlayer.hasInstance)
			{
				yield return null;
			}
			GTPlayer.Instance.disableMovement = true;
			while (!GorillaTagger.hasInstance || !GorillaTagger.Instance.mainCamera)
			{
				yield return null;
			}
			while (PrivateUIRoom.GetInOverlay())
			{
				yield return null;
			}
			PrivateUIRoom.ForceStartOverlay(PrivateUIRoom.OverlaySource.AlarmClock, this._loadingMessage);
			base.StartCoroutine(this.WakeUpTimeout());
			PersistLog.Log(string.Format("[AC][F{0}] Waiting for feature flags.", Time.frameCount));
			for (;;)
			{
				GorillaServer instance = GorillaServer.Instance;
				if (instance == null || instance.FeatureFlagsReady)
				{
					break;
				}
				yield return null;
			}
			GorillaServer instance2 = GorillaServer.Instance;
			if (instance2 != null && instance2.CheckAlarmClocksEnabled())
			{
				PersistLog.Log(string.Format("[AC][F{0}] Waiting for game systems", Time.frameCount));
				while (!AlarmClockManager.GameSystemsLoaded())
				{
					yield return null;
				}
				PersistLog.Log(string.Format("[AC][F{0}] Game systems loaded", Time.frameCount));
				if (!this._activeClockData.VIMOnly || (PlayFabAuthenticator.instance && SubscriptionManager.IsLocalSubscribed()))
				{
					this.RequestLoadZones();
					yield return null;
					if (!this._activeClockData.SkipZoneReadyWait)
					{
						while (!this.AllZonesLoaded())
						{
							while (ZoneManagement.instance.AnyActiveLoadOps())
							{
								yield return null;
							}
							if (!this.AllZonesLoaded())
							{
								PersistLog.Log(string.Format("[AC][F{0}] Missing zones.  Requested:{1} Active: {2}", Time.frameCount, string.Join<GTZone>(", ", this._activeClockData.Zones), string.Join<GTZone>(", ", this.GetActiveZones())));
								this.RequestLoadZones();
								yield return null;
							}
						}
						PersistLog.Log(string.Format("[AC][F{0}] All zones loaded.", Time.frameCount));
					}
					else
					{
						PersistLog.Log(string.Format("[AC][F{0}] Skipped zone load check.", Time.frameCount));
					}
					this._wakeUpCommitted = true;
					foreach (XSceneRef xsceneRef in this._activeClockData.Objects)
					{
						GameObject gameObject;
						if (xsceneRef.TryResolve(out gameObject))
						{
							gameObject.SetActive(true);
						}
					}
					yield return null;
					GTPlayer.Instance.TeleportTo(this._teleportTarget, true, false);
					yield return null;
					int fixAttempts = 0;
					while ((GTPlayer.Instance.mainCamera.transform.position - this._teleportTarget.position).sqrMagnitude > this._wrongWarpTolerance * this._wrongWarpTolerance)
					{
						int i = fixAttempts + 1;
						fixAttempts = i;
						if (i > 10)
						{
							break;
						}
						PersistLog.Log(string.Format("[AC][F{0}] AlarmClockManager attempting wrong warp fix. (Off by {1:F2})", Time.frameCount, GTPlayer.Instance.mainCamera.transform.position - this._teleportTarget.position));
						GTPlayer.Instance.TeleportTo(this._teleportTarget, true, false);
						yield return null;
					}
					AlarmClockManager.ReleaseOverlay();
					UnityEvent onWakeUp = this.OnWakeUp;
					if (onWakeUp != null)
					{
						onWakeUp.Invoke();
					}
					UnityEvent onSpawn = this._activeClockData.OnSpawn;
					if (onSpawn != null)
					{
						onSpawn.Invoke();
					}
					this.SendTelemetryEvent("wake_complete", this.ActiveKey);
				}
				else
				{
					if (PlayFabAuthenticator.instance == null)
					{
						PersistLog.Log(string.Format("[AC][F{0}] AlarmClockManager failed wake up because PlayFabAuthenticator was null.", Time.frameCount));
					}
					else if (PlayFabAuthenticator.instance.loginFailed)
					{
						PersistLog.Log(string.Format("[AC][F{0}] AlarmClockManager failed wake up because login failed.", Time.frameCount));
					}
					this.SendTelemetryEvent("wake_abort", this.ActiveKey);
					PersistLog.Log("VIM Only destination [" + this.ActiveKey + "] and no subscription.  Clearing clock data and warping home.");
					base.StartCoroutine(this.ClearClockAndReturnToDefaultSpawn());
				}
			}
			else
			{
				PersistLog.Log(string.Format("[AC][F{0}] Alarm clocks disabled.", Time.frameCount));
				this.SendTelemetryEvent("wake_abort_disabled", this.ActiveKey);
			}
			this.Initialized = true;
			AlarmClockManager.ReleaseOverlay();
			yield break;
		}

		private static void ReleaseOverlay()
		{
			PrivateUIRoom.StopForcedOverlay(PrivateUIRoom.OverlaySource.AlarmClock);
			if (GTPlayer.hasInstance && !PrivateUIRoom.GetInOverlay())
			{
				GTPlayer.Instance.disableMovement = false;
			}
		}

		private IEnumerator WakeUpTimeout()
		{
			float elapsed = 0f;
			while (elapsed < this._wakeUpTimeout)
			{
				yield return null;
				if (this.Initialized || this._wakeUpCommitted)
				{
					yield break;
				}
				if (!PrivateUIRoom.IsOverlayHeldByOthers(PrivateUIRoom.OverlaySource.AlarmClock))
				{
					elapsed += Time.unscaledDeltaTime;
				}
			}
			if (this._wakeUpCoroutine != null)
			{
				base.StopCoroutine(this._wakeUpCoroutine);
			}
			PersistLog.Log(string.Format("[AC][F{0}] Wake-up to [{1}] timed out after {2}s.  Clearing clock data and warping home.", Time.frameCount, this.ActiveKey, this._wakeUpTimeout));
			this.SendTelemetryEvent("wake_timeout", this.ActiveKey);
			yield return this.ClearClockAndReturnToDefaultSpawn();
			yield break;
		}

		public static void ToggleAlarmClock(AlarmClock clock)
		{
			AlarmClockManager.Instance.ToggleAlarmClockInternal(clock);
		}

		private void ToggleAlarmClockInternal(AlarmClock clock)
		{
			if (this.ActiveKey == clock.Key)
			{
				AlarmClock activeClock = this._activeClock;
				if (activeClock != null)
				{
					UnityEvent onDeactivate = activeClock.OnDeactivate;
					if (onDeactivate != null)
					{
						onDeactivate.Invoke();
					}
				}
				this._activeClock = null;
				this.ActiveKey = "";
				this.SendTelemetryEvent("unset", clock.Key);
			}
			else
			{
				AlarmClock activeClock2 = this._activeClock;
				if (activeClock2 != null)
				{
					UnityEvent onDeactivate2 = activeClock2.OnDeactivate;
					if (onDeactivate2 != null)
					{
						onDeactivate2.Invoke();
					}
				}
				this._activeClock = clock;
				AlarmClock activeClock3 = this._activeClock;
				if (activeClock3 != null)
				{
					UnityEvent onActivate = activeClock3.OnActivate;
					if (onActivate != null)
					{
						onActivate.Invoke();
					}
				}
				this.ActiveKey = clock.Key;
				this.SendTelemetryEvent("set", clock.Key);
			}
			PlayerPrefs.SetString("AlarmClock", this.ActiveKey);
			PlayerPrefs.Save();
			Action<string> onActiveKeyChanged = AlarmClockManager.OnActiveKeyChanged;
			if (onActiveKeyChanged == null)
			{
				return;
			}
			onActiveKeyChanged(this.ActiveKey);
		}

		private void OnDestroy()
		{
			if (AlarmClockManager.Instance == this)
			{
				AlarmClockManager.Instance = null;
			}
		}

		private void SendTelemetryEvent(string eventType, string key)
		{
			if (this._telemetryDict == null)
			{
				this._telemetryDict = new Dictionary<string, object>();
			}
			this._telemetryDict["event_type"] = eventType;
			this._telemetryDict["clock_key"] = key;
			GorillaTelemetry.EnqueueTelemetryEvent("alarmclock_event", this._telemetryDict, null);
		}

		[UsedImplicitly]
		private bool AllUniqueClockKeys()
		{
			HashSet<string> hashSet = new HashSet<string>();
			foreach (AlarmClockManager.AlarmClockData alarmClockData in this._clockData)
			{
				if (!hashSet.Add(alarmClockData.Key))
				{
					return false;
				}
			}
			return true;
		}

		private static bool GameSystemsLoaded()
		{
			return (ZoneManagement.instance && ZoneManagement.instance.Initialized && CosmeticsController.instance && CosmeticsController.instance.v2_isCosmeticPlayFabCatalogDataLoaded && CosmeticsV2Spawner_Dirty.isPrepared && SubscriptionManager.LocalSubscriptionDataInitialized) || (PlayFabAuthenticator.instance != null && PlayFabAuthenticator.instance.loginFailed) || PlayFabAuthenticator.instance == null;
		}

		private bool AllZonesLoaded()
		{
			if (ZoneManagement.instance.AnyActiveLoadOps())
			{
				return false;
			}
			foreach (GTZone gtzone in this._activeClockData.Zones)
			{
				if (!ZoneManagement.instance.IsSceneLoaded(gtzone))
				{
					return false;
				}
				if (!ZoneManagement.IsZoneLoaded(gtzone))
				{
					PersistLog.Log(string.Format("[AC][F{0}] ZoneManagement reports Zone {1} is loaded but SceneManager says no.", Time.frameCount, gtzone));
					return false;
				}
			}
			return true;
		}

		private List<GTZone> GetActiveZones()
		{
			List<GTZone> list = new List<GTZone>();
			foreach (object obj in Enum.GetValues(typeof(GTZone)))
			{
				GTZone gtzone = (GTZone)obj;
				if (ZoneManagement.IsInZone(gtzone))
				{
					list.Add(gtzone);
				}
			}
			return list;
		}

		private void RequestLoadZones()
		{
			if (this._zonesBeforeWakeUp == null)
			{
				this._zonesBeforeWakeUp = this.GetActiveZones().ToArray();
			}
			PersistLog.Log(string.Format("[AC][F{0}] Requesting zones: {1}", Time.frameCount, string.Join<GTZone>(", ", this._activeClockData.Zones)));
			ZoneManagement.SetActiveZones(this._activeClockData.Zones);
		}

		private static bool ZoneScenesLoaded(GTZone[] zones)
		{
			foreach (GTZone gtzone in zones)
			{
				if (!ZoneManagement.instance.IsSceneLoaded(gtzone))
				{
					return false;
				}
			}
			return true;
		}

		private AlarmClockManager.AlarmClockData GetClockData(string key)
		{
			foreach (AlarmClockManager.AlarmClockData alarmClockData in this._clockData)
			{
				if (alarmClockData.Key == key)
				{
					return alarmClockData;
				}
			}
			return null;
		}

		public static bool IsVIMOnly(string key)
		{
			if (!AlarmClockManager.Instance)
			{
				return false;
			}
			AlarmClockManager.AlarmClockData clockData = AlarmClockManager.Instance.GetClockData(key);
			return clockData != null && clockData.VIMOnly;
		}

		private void StartTracking()
		{
			base.StartCoroutine(this.DoTracking());
		}

		private void StopTracking(float delay)
		{
			Debug.Log(string.Format("[AC][F{0}] STOP TRACKING", Time.frameCount));
			this._trackingEndTime = Time.time + delay;
		}

		private IEnumerator DoTracking()
		{
			this._trackingEndTime = float.PositiveInfinity;
			while (Time.time < this._trackingEndTime)
			{
				Debug.Log(string.Format("[AC][F{0}] Pos: {1} Off:[{2}] Distance: {3}[R{4}][C{5}]", new object[]
				{
					Time.frameCount,
					GTPlayer.Instance.transform.position,
					GTPlayer.Instance.LastPosition - this._teleportTarget.position,
					(GTPlayer.Instance.LastPosition - this._teleportTarget.position).magnitude,
					(GTPlayer.Instance.playerRigidBody.position - this._teleportTarget.position).magnitude,
					(GTPlayer.Instance.mainCamera.transform.position - this._teleportTarget.position).magnitude
				}));
				yield return null;
			}
			yield break;
		}

		private IEnumerator ClearClockAndReturnToDefaultSpawn()
		{
			PlayerPrefs.SetString("AlarmClock", "");
			PlayerPrefs.Save();
			this.ActiveKey = "";
			Action<string> onActiveKeyChanged = AlarmClockManager.OnActiveKeyChanged;
			if (onActiveKeyChanged != null)
			{
				onActiveKeyChanged(this.ActiveKey);
			}
			GTZone[] zonesBeforeWakeUp = this._zonesBeforeWakeUp;
			if (zonesBeforeWakeUp != null && zonesBeforeWakeUp.Length > 0)
			{
				PersistLog.Log(string.Format("[AC][F{0}] Restoring zones: {1}", Time.frameCount, string.Join<GTZone>(", ", this._zonesBeforeWakeUp)));
				ZoneManagement.SetActiveZones(this._zonesBeforeWakeUp);
				float giveUpTime = Time.realtimeSinceStartup + 10f;
				while (!AlarmClockManager.ZoneScenesLoaded(this._zonesBeforeWakeUp) && Time.realtimeSinceStartup < giveUpTime)
				{
					yield return null;
				}
			}
			if (GTPlayer.hasInstance)
			{
				GTPlayer.Instance.TeleportTo(this._defaultSpawn, true, false);
			}
			this.Initialized = true;
			yield return null;
			AlarmClockManager.ReleaseOverlay();
			yield break;
		}

		public const string SaveDataKey = "AlarmClock";

		private const float ZoneRestoreTimeout = 10f;

		[SerializeField]
		private string _loadingMessage = "";

		[SerializeField]
		private float _wrongWarpTolerance = 0.1f;

		[Tooltip("Real-time seconds the wake-up may spend on its loading overlay before it gives up, clears the alarm clock and returns the player to the default spawn. Time behind another window (EULA, k-ID, etc) doesn't count.")]
		[SerializeField]
		private float _wakeUpTimeout = 45f;

		[SerializeField]
		private AlarmClockManager.AlarmClockData[] _clockData = new AlarmClockManager.AlarmClockData[0];

		[SerializeField]
		private Transform _defaultSpawn;

		public UnityEvent OnWakeUp;

		private Transform _teleportTarget;

		private AlarmClockManager.AlarmClockData _activeClockData;

		[CanBeNull]
		private AlarmClock _activeClock;

		private Dictionary<string, object> _telemetryDict;

		private Coroutine _wakeUpCoroutine;

		private bool _wakeUpCommitted;

		private GTZone[] _zonesBeforeWakeUp;

		private float _trackingEndTime;

		[Serializable]
		public class AlarmClockData
		{
			public string Key;

			public bool VIMOnly;

			public GTZone[] Zones;

			[Tooltip("Skip waiting for the zone scenes to report loaded. Use for zones with no real backing scene (e.g. customMaps / the virtual stump), which are activated by object toggling and would otherwise never satisfy the load check and hang the wake-up.")]
			public bool SkipZoneReadyWait;

			public XSceneRef[] Objects;

			public Transform SpawnPoint;

			public UnityEvent OnSpawn;
		}
	}
}
