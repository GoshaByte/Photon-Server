using System;
using System.Collections;
using System.Threading.Tasks;
using GorillaNetworking;
using Modio.Mods;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.VirtualStumpCustomMaps
{
	public class CustomMapUpdateWatcher : MonoBehaviour
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Bootstrap()
		{
			if (CustomMapUpdateWatcher.instance != null)
			{
				return;
			}
			GameObject gameObject = new GameObject("CustomMapUpdateWatcher");
			Object.DontDestroyOnLoad(gameObject);
			CustomMapUpdateWatcher.instance = gameObject.AddComponent<CustomMapUpdateWatcher>();
		}

		private void OnEnable()
		{
			CustomMapDevWatchMode.OnWatchStarted.AddListener(new UnityAction<ModId>(this.OnWatchStarted));
			CustomMapDevWatchMode.OnWatchStopped.AddListener(new UnityAction<ModId>(this.OnWatchStopped));
			if (CustomMapDevWatchMode.IsWatching)
			{
				this.OnWatchStarted(CustomMapDevWatchMode.WatchedMapId);
			}
		}

		private void OnDisable()
		{
			CustomMapDevWatchMode.OnWatchStarted.RemoveListener(new UnityAction<ModId>(this.OnWatchStarted));
			CustomMapDevWatchMode.OnWatchStopped.RemoveListener(new UnityAction<ModId>(this.OnWatchStopped));
			this.TeardownPolling();
			this.roomUpdateCoroutine = null;
			this.hasRoomUpdate = false;
			this.reloadInProgress = false;
		}

		private void OnWatchStarted(ModId modId)
		{
			if (modId == ModId.Null)
			{
				return;
			}
			this.watchedModId = modId;
			CustomMapManager.OnMapUnloadComplete.RemoveListener(new UnityAction(this.OnMapUnloaded));
			CustomMapManager.OnMapUnloadComplete.AddListener(new UnityAction(this.OnMapUnloaded));
			if (!this.hmdCallbackHooked)
			{
				OVRManager.HMDMounted += this.OnHmdMounted;
				this.hmdCallbackHooked = true;
			}
			if (this.pollCoroutine != null)
			{
				base.StopCoroutine(this.pollCoroutine);
			}
			this.pollCoroutine = base.StartCoroutine(this.PollLoop());
			GTDev.Log<string>(string.Format("[CustomMapUpdateWatcher] Watching map {0} for updates.", modId), null);
		}

		private void OnWatchStopped(ModId modId)
		{
			this.TeardownPolling();
			GTDev.Log<string>("[CustomMapUpdateWatcher] Stopped watching.", null);
		}

		private void TeardownPolling()
		{
			this.watchedModId = ModId.Null;
			CustomMapManager.OnMapUnloadComplete.RemoveListener(new UnityAction(this.OnMapUnloaded));
			if (this.hmdCallbackHooked)
			{
				OVRManager.HMDMounted -= this.OnHmdMounted;
				this.hmdCallbackHooked = false;
			}
			if (this.pollCoroutine != null)
			{
				base.StopCoroutine(this.pollCoroutine);
				this.pollCoroutine = null;
			}
		}

		private static void StopWatch()
		{
			CustomMapDevWatchMode.StopWatching();
		}

		private void OnMapUnloaded()
		{
			if (this.reloadInProgress)
			{
				return;
			}
			GTDev.Log<string>("[CustomMapUpdateWatcher] Watched map unloaded; stopping watch.", null);
			CustomMapUpdateWatcher.StopWatch();
		}

		private void OnHmdMounted()
		{
			this.TriggerCheck();
		}

		private IEnumerator PollLoop()
		{
			WaitForSeconds wait = new WaitForSeconds(10f);
			while (CustomMapDevWatchMode.IsWatching)
			{
				yield return wait;
				if (!CustomMapDevWatchMode.IsWatching)
				{
					break;
				}
				if (!CustomMapUpdateWatcher.IsPlayerInStump())
				{
					CustomMapUpdateWatcher.StopWatch();
					break;
				}
				this.TriggerCheck();
			}
			yield break;
		}

		private void TriggerCheck()
		{
			if (!CustomMapDevWatchMode.IsWatching || this.checkInProgress || this.reloadInProgress)
			{
				return;
			}
			if (!CustomMapUpdateWatcher.CanReloadNow())
			{
				return;
			}
			if (CustomMapManager.IsLoading() || CustomMapManager.IsUnloading())
			{
				return;
			}
			this.CheckForUpdate();
		}

		private async Task CheckForUpdate()
		{
			this.checkInProgress = true;
			try
			{
				ModId modId = this.watchedModId;
				long num = await ModIOManager.GetNewerModfileId(modId);
				if (CustomMapDevWatchMode.IsWatchingMap(modId) && !this.reloadInProgress)
				{
					if (num > 0L && CustomMapUpdateWatcher.CanReloadNow() && CustomMapUpdateWatcher.IsPlayerInStump() && !CustomMapManager.IsLoading() && !CustomMapManager.IsUnloading())
					{
						GTDev.Log<string>(string.Format("[CustomMapUpdateWatcher] Newer version of {0} found; reloading.", modId), null);
						bool returnToPosition = CustomMapDevWatchMode.ReturnToPosition;
						if (VirtualStumpSerializer.Instance != null)
						{
							VirtualStumpSerializer.Instance.SendRoomMapUpdated(modId, num, returnToPosition);
						}
						base.StartCoroutine(this.ReloadSequence(modId, returnToPosition));
					}
					modId = default(ModId);
				}
			}
			finally
			{
				this.checkInProgress = false;
			}
		}

		public static void OnRoomMapUpdated(ModId modId, long modfileId, bool returnToPosition)
		{
			if (CustomMapUpdateWatcher.instance == null || modId == ModId.Null || modfileId <= 0L)
			{
				return;
			}
			CustomMapUpdateWatcher.instance.hasRoomUpdate = true;
			CustomMapUpdateWatcher.instance.roomUpdateModId = modId;
			CustomMapUpdateWatcher.instance.roomUpdateModfileId = modfileId;
			CustomMapUpdateWatcher.instance.roomUpdateReturnToPosition = returnToPosition;
			if (CustomMapUpdateWatcher.instance.roomUpdateCoroutine == null)
			{
				CustomMapUpdateWatcher.instance.roomUpdateCoroutine = CustomMapUpdateWatcher.instance.StartCoroutine(CustomMapUpdateWatcher.instance.ApplyRoomUpdates());
			}
		}

		private IEnumerator ApplyRoomUpdates()
		{
			while (this.hasRoomUpdate)
			{
				while (this.reloadInProgress || CustomMapManager.IsLoading() || CustomMapManager.IsUnloading())
				{
					yield return null;
				}
				this.hasRoomUpdate = false;
				ModId modId = this.roomUpdateModId;
				long modfileId = this.roomUpdateModfileId;
				bool returnToPosition = this.roomUpdateReturnToPosition;
				if (CustomMapUpdateWatcher.IsInPrivateRoom() && CustomMapLoader.IsMapLoaded(modId))
				{
					Task<bool> waitForModfile = ModIOManager.WaitForModfileToInstall(modId, modfileId);
					while (!waitForModfile.IsCompleted)
					{
						yield return null;
					}
					if (waitForModfile.Status != TaskStatus.RanToCompletion || !waitForModfile.Result)
					{
						GTDev.Log<string>(string.Format("[CustomMapUpdateWatcher] Modfile {0} of {1} is already installed or ", modfileId, modId) + "not available; not reloading.", null);
					}
					else if (!this.hasRoomUpdate)
					{
						if (CustomMapManager.IsLoading() || CustomMapManager.IsUnloading())
						{
							this.hasRoomUpdate = true;
						}
						else if (CustomMapUpdateWatcher.IsInPrivateRoom() && CustomMapLoader.IsMapLoaded(modId))
						{
							GTDev.Log<string>(string.Format("[CustomMapUpdateWatcher] Room watcher updated {0}; reloading.", modId), null);
							yield return this.ReloadSequence(modId, returnToPosition);
							modId = default(ModId);
							waitForModfile = null;
						}
					}
				}
			}
			this.roomUpdateCoroutine = null;
			yield break;
		}

		private IEnumerator ReloadSequence(ModId modId, bool returnToPosition)
		{
			this.reloadInProgress = true;
			CustomMapDevWatchMode.CapturePlayerPosition(returnToPosition);
			CustomMapManager.ReturnToVirtualStump();
			yield return null;
			bool unloadComplete = false;
			UnityAction onUnloaded = delegate
			{
				unloadComplete = true;
			};
			CustomMapManager.OnMapUnloadComplete.AddListener(onUnloaded);
			if (CustomMapManager.UnloadMap(false))
			{
				float unloadDeadline = Time.time + 30f;
				while (!unloadComplete && Time.time < unloadDeadline)
				{
					yield return null;
				}
			}
			CustomMapManager.OnMapUnloadComplete.RemoveListener(onUnloaded);
			bool loadComplete = false;
			bool loadSucceeded = false;
			UnityAction<bool> onLoaded = delegate(bool ok)
			{
				loadComplete = true;
				loadSucceeded = ok;
			};
			CustomMapManager.OnMapLoadComplete.AddListener(onLoaded);
			CustomMapManager.SetRoomMap(modId);
			CustomMapManager.LoadMap(modId, GTMapLoadSource.room_reload, default(GTMapLoadOrigin));
			float reloadDeadline = Time.time + 300f;
			while (!loadComplete && Time.time < reloadDeadline)
			{
				yield return null;
			}
			CustomMapManager.OnMapLoadComplete.RemoveListener(onLoaded);
			if (loadSucceeded)
			{
				yield return null;
				GTDev.Log<string>(CustomMapDevWatchMode.RestorePlayerPosition(returnToPosition) ? "[CustomMapUpdateWatcher] Reload complete; restored player position." : "[CustomMapUpdateWatcher] Reload complete (no position restore).", null);
			}
			else
			{
				GTDev.LogWarning<string>("[CustomMapUpdateWatcher] Reload did not complete successfully; leaving the player where they are.", null);
				CustomMapDevWatchMode.ClearSavedPosition();
			}
			this.reloadInProgress = false;
			if (CustomMapDevWatchMode.IsWatching && !CustomMapUpdateWatcher.IsPlayerInStump())
			{
				CustomMapUpdateWatcher.StopWatch();
			}
			yield break;
		}

		private static bool CanReloadNow()
		{
			NetworkSystem networkSystem = NetworkSystem.Instance;
			return networkSystem == null || !networkSystem.InRoom || (networkSystem.SessionIsPrivate && CustomMapsTerminal.IsDriver);
		}

		private static bool IsInPrivateRoom()
		{
			NetworkSystem networkSystem = NetworkSystem.Instance;
			return networkSystem != null && networkSystem.InRoom && networkSystem.SessionIsPrivate;
		}

		private static bool IsPlayerInStump()
		{
			return GorillaComputer.hasInstance && GorillaComputer.instance.IsPlayerInVirtualStump();
		}

		private void OnDestroy()
		{
			CustomMapDevWatchMode.OnWatchStarted.RemoveListener(new UnityAction<ModId>(this.OnWatchStarted));
			CustomMapDevWatchMode.OnWatchStopped.RemoveListener(new UnityAction<ModId>(this.OnWatchStopped));
			this.TeardownPolling();
		}

		private const float PollIntervalSeconds = 10f;

		private const float UnloadTimeoutSeconds = 30f;

		private const float ReloadTimeoutSeconds = 300f;

		private static CustomMapUpdateWatcher instance;

		private ModId watchedModId = ModId.Null;

		private Coroutine pollCoroutine;

		private bool checkInProgress;

		private bool reloadInProgress;

		private bool hmdCallbackHooked;

		private bool hasRoomUpdate;

		private ModId roomUpdateModId = ModId.Null;

		private long roomUpdateModfileId;

		private bool roomUpdateReturnToPosition;

		private Coroutine roomUpdateCoroutine;
	}
}
