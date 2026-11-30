using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using GorillaExtensions;
using GorillaGameModes;
using GorillaLocomotion;
using GorillaLocomotion.Swimming;
using GorillaNetworking;
using GorillaTag.Rendering;
using GorillaTagScripts.CustomMapSupport;
using GorillaTagScripts.UI.ModIO;
using GT_CustomMapSupportRuntime;
using Modio;
using Modio.Mods;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.VirtualStumpCustomMaps
{
	public class CustomMapManager : MonoBehaviour, IBuildValidation
	{
		public static bool IsInVStumpOrVHallway
		{
			get
			{
				return CustomMapManager.inVStumpOrVHallway;
			}
		}

		public static bool WaitingForRoomJoin
		{
			get
			{
				return CustomMapManager.waitingForRoomJoin;
			}
		}

		public static bool WaitingForDisconnect
		{
			get
			{
				return CustomMapManager.waitingForDisconnect;
			}
		}

		public static long LoadingMapId
		{
			get
			{
				return CustomMapManager.loadingMapId;
			}
		}

		public static long UnloadingMapId
		{
			get
			{
				return CustomMapManager.unloadingMapId;
			}
		}

		public static MapLoadStatus CurrentLoadStatus
		{
			get
			{
				return CustomMapManager.currentLoadStatus;
			}
		}

		public static int CurrentLoadProgress
		{
			get
			{
				return CustomMapManager.currentLoadProgress;
			}
		}

		public static string CurrentLoadMessage
		{
			get
			{
				return CustomMapManager.currentLoadMessage;
			}
		}

		public bool BuildValidationCheck()
		{
			if (this.defaultTeleporter.IsNull())
			{
				Debug.LogError("CustomMapManager does not have its \"Default Teleporter\" property.");
				return false;
			}
			return true;
		}

		private void Awake()
		{
			if (CustomMapManager.instance == null)
			{
				CustomMapManager.instance = this;
				CustomMapManager.hasInstance = true;
				return;
			}
			if (CustomMapManager.instance != this)
			{
				Object.Destroy(base.gameObject);
			}
		}

		public void OnEnable()
		{
			UGCPermissionManager.UnsubscribeFromUGCEnabled(new Action(this.OnUGCEnabled));
			UGCPermissionManager.SubscribeToUGCEnabled(new Action(this.OnUGCEnabled));
			UGCPermissionManager.UnsubscribeFromUGCDisabled(new Action(this.OnUGCDisabled));
			UGCPermissionManager.SubscribeToUGCDisabled(new Action(this.OnUGCDisabled));
			CMSSerializer.OnTriggerHistoryProcessedForScene.RemoveListener(new UnityAction<string>(CustomMapManager.OnSceneTriggerHistoryProcessed));
			CMSSerializer.OnTriggerHistoryProcessedForScene.AddListener(new UnityAction<string>(CustomMapManager.OnSceneTriggerHistoryProcessed));
			ModIOManager.OnModManagementEvent.RemoveListener(new UnityAction<Mod, Modfile, ModInstallationManagement.OperationType, ModInstallationManagement.OperationPhase>(this.HandleModManagementEvent));
			ModIOManager.OnModManagementEvent.AddListener(new UnityAction<Mod, Modfile, ModInstallationManagement.OperationType, ModInstallationManagement.OperationPhase>(this.HandleModManagementEvent));
			Mod.RemoveChangeListener(ModChangeType.DownloadProgress | ModChangeType.FileState, new Action<Mod, ModChangeType>(CustomMapManager.HandleModFileProgress));
			Mod.AddChangeListener(ModChangeType.DownloadProgress | ModChangeType.FileState, new Action<Mod, ModChangeType>(CustomMapManager.HandleModFileProgress));
			RoomSystem.JoinedRoomEvent -= new Action(this.OnJoinedRoom);
			RoomSystem.JoinedRoomEvent += new Action(this.OnJoinedRoom);
			NetworkSystem.Instance.OnReturnedToSinglePlayer -= this.OnDisconnected;
			NetworkSystem.Instance.OnReturnedToSinglePlayer += this.OnDisconnected;
		}

		public void OnDisable()
		{
			UGCPermissionManager.UnsubscribeFromUGCEnabled(new Action(this.OnUGCEnabled));
			UGCPermissionManager.UnsubscribeFromUGCDisabled(new Action(this.OnUGCDisabled));
			CMSSerializer.OnTriggerHistoryProcessedForScene.RemoveListener(new UnityAction<string>(CustomMapManager.OnSceneTriggerHistoryProcessed));
			ModIOManager.OnModManagementEvent.RemoveListener(new UnityAction<Mod, Modfile, ModInstallationManagement.OperationType, ModInstallationManagement.OperationPhase>(this.HandleModManagementEvent));
			Mod.RemoveChangeListener(ModChangeType.DownloadProgress | ModChangeType.FileState, new Action<Mod, ModChangeType>(CustomMapManager.HandleModFileProgress));
			RoomSystem.JoinedRoomEvent -= new Action(this.OnJoinedRoom);
			NetworkSystem.Instance.OnReturnedToSinglePlayer -= this.OnDisconnected;
		}

		private void OnUGCEnabled()
		{
		}

		private void OnUGCDisabled()
		{
		}

		private void Start()
		{
			CustomMapLoader.Initialize(new Action<MapLoadStatus, int, string>(CustomMapManager.OnMapLoadProgress), new Action<bool>(CustomMapManager.OnMapLoadFinished), new Action<string>(CustomMapManager.OnSceneLoaded), new Action<string>(CustomMapManager.OnSceneUnloaded));
			for (int i = this.virtualStumpTeleportLocations.Count - 1; i >= 0; i--)
			{
				if (this.virtualStumpTeleportLocations[i] == null)
				{
					this.virtualStumpTeleportLocations.RemoveAt(i);
				}
			}
			if (this.defaultTeleporter.IsNull())
			{
				GTDev.LogError<string>("[CustomMapManager::Start] \"Default Teleporter\" property is invalid.", null);
			}
			CustomMapManager.inVStumpOrVHallway = false;
			base.gameObject.SetActive(false);
		}

		private void OnDestroy()
		{
			if (CustomMapManager.instance == this)
			{
				CustomMapManager.instance = null;
				CustomMapManager.hasInstance = false;
			}
			UGCPermissionManager.UnsubscribeFromUGCEnabled(new Action(this.OnUGCEnabled));
			UGCPermissionManager.UnsubscribeFromUGCDisabled(new Action(this.OnUGCDisabled));
			CMSSerializer.OnTriggerHistoryProcessedForScene.RemoveListener(new UnityAction<string>(CustomMapManager.OnSceneTriggerHistoryProcessed));
			ModIOManager.OnModManagementEvent.RemoveListener(new UnityAction<Mod, Modfile, ModInstallationManagement.OperationType, ModInstallationManagement.OperationPhase>(this.HandleModManagementEvent));
			Mod.RemoveChangeListener(ModChangeType.DownloadProgress | ModChangeType.FileState, new Action<Mod, ModChangeType>(CustomMapManager.HandleModFileProgress));
			RoomSystem.JoinedRoomEvent -= new Action(this.OnJoinedRoom);
			NetworkSystem.Instance.OnReturnedToSinglePlayer -= this.OnDisconnected;
		}

		public static void TrackMapDownload(ModId modId)
		{
			CustomMapManager.ResetModFileProgressTracking();
			CustomMapManager.trackedDownloadMapId = modId;
			CustomMapManager.BroadcastMapLoadProgress(MapLoadStatus.Downloading, 0, "WAITING FOR DOWNLOAD");
		}

		public static void StopTrackingMapDownload()
		{
			CustomMapManager.trackedDownloadMapId = ModId.Null;
			if (!CustomMapManager.loadInProgress)
			{
				CustomMapManager.ResetModFileProgressTracking();
				CustomMapManager.BroadcastMapLoadProgress(MapLoadStatus.None, 0, "");
			}
		}

		private static bool IsPlayerWaitingOnMap(ModId modId)
		{
			return (CustomMapManager.loadInProgress && CustomMapManager.loadingMapId == modId) || (CustomMapManager.trackedDownloadMapId != ModId.Null && CustomMapManager.trackedDownloadMapId == modId);
		}

		private static void HandleModFileProgress(Mod mod, ModChangeType changeType)
		{
			if (mod == null || mod.File == null)
			{
				return;
			}
			if (!CustomMapManager.IsPlayerWaitingOnMap(mod.Id))
			{
				return;
			}
			CustomMapManager.BroadcastModFileState(mod);
		}

		private static void BroadcastModFileState(Mod mod)
		{
			if (((mod != null) ? mod.File : null) == null)
			{
				return;
			}
			switch (mod.File.State)
			{
			case ModFileState.None:
			case ModFileState.Queued:
				CustomMapManager.BroadcastModFileProgress(MapLoadStatus.Downloading, 0, "WAITING FOR DOWNLOAD");
				return;
			case ModFileState.Downloading:
				CustomMapManager.BroadcastModFileProgress(MapLoadStatus.Downloading, CustomMapManager.GetFileStatePercent(mod), "DOWNLOADING MAP FILES");
				return;
			case ModFileState.Downloaded:
				CustomMapManager.BroadcastModFileProgress(MapLoadStatus.Installing, 0, "WAITING TO INSTALL");
				return;
			case ModFileState.Installing:
			case ModFileState.Updating:
				CustomMapManager.BroadcastModFileProgress(MapLoadStatus.Installing, CustomMapManager.GetFileStatePercent(mod), "INSTALLING MAP FILES");
				return;
			case ModFileState.Installed:
				if (!CustomMapManager.loadInProgress)
				{
					CustomMapManager.trackedDownloadMapId = ModId.Null;
					CustomMapManager.BroadcastModFileProgress(MapLoadStatus.None, 0, "");
					return;
				}
				break;
			case ModFileState.Uninstalling:
				break;
			case ModFileState.FileOperationFailed:
				CustomMapManager.trackedDownloadMapId = ModId.Null;
				if (!CustomMapManager.loadInProgress)
				{
					CustomMapManager.BroadcastModFileProgress(MapLoadStatus.Error, 0, mod.File.FileStateErrorCause.GetMessage() ?? "MAP DOWNLOAD FAILED");
				}
				break;
			default:
				return;
			}
		}

		private static int GetFileStatePercent(Mod mod)
		{
			return Mathf.Clamp(Mathf.RoundToInt(mod.File.FileStateProgress * 100f), 0, 100);
		}

		private static void ResetModFileProgressTracking()
		{
			CustomMapManager.lastBroadcastFileStatus = MapLoadStatus.None;
			CustomMapManager.lastBroadcastFilePercent = -1;
			CustomMapManager.trackedDownloadMapId = ModId.Null;
		}

		private static void BroadcastModFileProgress(MapLoadStatus status, int percent, string message)
		{
			if (status == CustomMapManager.lastBroadcastFileStatus && percent == CustomMapManager.lastBroadcastFilePercent)
			{
				return;
			}
			CustomMapManager.lastBroadcastFileStatus = status;
			CustomMapManager.lastBroadcastFilePercent = percent;
			CustomMapManager.BroadcastMapLoadProgress(status, percent, message);
		}

		public static void PrefetchCuratedMaps(IReadOnlyList<Mod> curatedMods)
		{
			if (curatedMods == null || UGCPermissionManager.HasNoMapAccess)
			{
				return;
			}
			foreach (Mod mod in curatedMods)
			{
				if (((mod != null) ? mod.File : null) != null && mod.File.State != ModFileState.Installed && !CustomMapManager.curatedPrefetchQueue.Contains(mod.Id))
				{
					CustomMapManager.curatedPrefetchQueue.Add(mod.Id);
				}
			}
			CustomMapManager.RunCuratedMapPrefetch();
		}

		private static async void RunCuratedMapPrefetch()
		{
			if (!CustomMapManager.curatedPrefetchRunning && CustomMapManager.curatedPrefetchQueue.Count != 0)
			{
				CustomMapManager.curatedPrefetchRunning = true;
				try
				{
					while (CustomMapManager.curatedPrefetchQueue.Count > 0)
					{
						ModId curatedModId = CustomMapManager.curatedPrefetchQueue[0];
						await CustomMapManager.PrefetchCuratedMap(curatedModId);
						CustomMapManager.curatedPrefetchQueue.Remove(curatedModId);
						curatedModId = default(ModId);
					}
				}
				catch (Exception ex)
				{
					GTDev.LogError<string>("[CustomMapManager::RunCuratedMapPrefetch] Curated map prefetch failed: " + ex.Message, null);
				}
				finally
				{
					CustomMapManager.curatedPrefetchRunning = false;
				}
			}
		}

		private static async Task PrefetchCuratedMap(ModId curatedModId)
		{
			float waitedSeconds = 0f;
			while (CustomMapManager.IsLoading() && waitedSeconds < 600f)
			{
				await Task.Delay(2000);
				waitedSeconds += 2f;
			}
			if (CustomMapManager.IsLoading())
			{
				GTDev.LogWarning<string>("[CustomMapManager::PrefetchCuratedMap] Gave up waiting on the in-progress map load, skipping prefetch of curated map " + curatedModId.ToString() + ".", null);
			}
			else
			{
				ValueTuple<Error, Mod> valueTuple = await ModIOManager.GetMod(curatedModId, false, null);
				Error item = valueTuple.Item1;
				Mod curatedMod = valueTuple.Item2;
				if (item)
				{
					GTDev.LogError<string>("[CustomMapManager::PrefetchCuratedMap] Failed to get details for curated map " + curatedModId.ToString() + ": " + item.GetMessage(), null);
				}
				else
				{
					Mod mod = curatedMod;
					if (((mod != null) ? mod.File : null) != null)
					{
						ModFileState state = curatedMod.File.State;
						if (state == ModFileState.None || state == ModFileState.Queued)
						{
							GTDev.Log<string>("[CustomMapManager::PrefetchCuratedMap] Downloading curated map " + curatedModId.ToString() + "...", null);
							TaskAwaiter<bool> taskAwaiter = ModIOManager.DownloadMod(curatedModId, null).GetAwaiter();
							if (!taskAwaiter.IsCompleted)
							{
								await taskAwaiter;
								TaskAwaiter<bool> taskAwaiter2;
								taskAwaiter = taskAwaiter2;
								taskAwaiter2 = default(TaskAwaiter<bool>);
							}
							if (!taskAwaiter.GetResult())
							{
								GTDev.LogError<string>("[CustomMapManager::PrefetchCuratedMap] Failed to start the download for curated map " + curatedModId.ToString() + ".", null);
								return;
							}
						}
						for (waitedSeconds = 0f; waitedSeconds < 600f; waitedSeconds += 2f)
						{
							Modfile file = curatedMod.File;
							ModFileState modFileState = ((file != null) ? file.State : ModFileState.None);
							if (modFileState != ModFileState.None && modFileState != ModFileState.Queued && modFileState != ModFileState.Downloading && modFileState != ModFileState.Downloaded && modFileState != ModFileState.Installing)
							{
								break;
							}
							await Task.Delay(2000);
						}
						string[] array = new string[5];
						array[0] = "[CustomMapManager::PrefetchCuratedMap] Curated map ";
						array[1] = curatedModId.ToString();
						array[2] = " prefetch finished in state ";
						int num = 3;
						Modfile file2 = curatedMod.File;
						array[num] = ((file2 != null) ? file2.State.ToString() : null);
						array[4] = ".";
						GTDev.Log<string>(string.Concat(array), null);
					}
				}
			}
		}

		private void HandleModManagementEvent(Mod mod, Modfile modfile, ModInstallationManagement.OperationType jobType, ModInstallationManagement.OperationPhase jobPhase)
		{
			if (CustomMapManager.waitingForModInstall && CustomMapManager.waitingForModInstallId == mod.Id)
			{
				if (CustomMapManager.abortModLoadIds.Contains(mod.Id))
				{
					CustomMapManager.abortModLoadIds.Remove(mod.Id);
					if (CustomMapManager.waitingForModInstallId.Equals(mod.Id))
					{
						CustomMapManager.waitingForModInstall = false;
						CustomMapManager.waitingForModDownload = false;
						CustomMapManager.waitingForModInstallId = ModId.Null;
					}
					return;
				}
				switch (modfile.State)
				{
				case ModFileState.Downloading:
				case ModFileState.Updating:
					CustomMapManager.waitingForModDownload = true;
					return;
				case ModFileState.Downloaded:
					CustomMapManager.waitingForModDownload = false;
					return;
				case ModFileState.Installing:
				case ModFileState.Uninstalling:
					break;
				case ModFileState.Installed:
					CustomMapManager.waitingForModDownload = false;
					this.LoadInstalledMap(mod);
					break;
				case ModFileState.FileOperationFailed:
					switch (jobType)
					{
					case ModInstallationManagement.OperationType.Download:
						Debug.LogError("[CustomMapManager::HandleModManagementEvent] Failed to download map with modID " + mod.Id.ToString() + ", error: " + modfile.FileStateErrorCause.GetMessage());
						CustomMapManager.HandleMapLoadFailed("FAILED TO DOWNLOAD MAP: " + modfile.FileStateErrorCause.GetMessage());
						CustomMapManager.waitingForModDownload = false;
						return;
					case ModInstallationManagement.OperationType.Install:
						Debug.LogError("[CustomMapManager::HandleModManagementEvent] Failed to install map with modID " + mod.Id.ToString() + ", error: " + modfile.FileStateErrorCause.GetMessage());
						CustomMapManager.HandleMapLoadFailed("FAILED TO INSTALL MAP: " + modfile.FileStateErrorCause.GetMessage());
						return;
					case ModInstallationManagement.OperationType.Update:
						Debug.LogError("[CustomMapManager::HandleModManagementEvent] Failed to update map with modID " + mod.Id.ToString() + ", error: " + modfile.FileStateErrorCause.GetMessage());
						CustomMapManager.HandleMapLoadFailed("FAILED TO UPDATE MAP: " + modfile.FileStateErrorCause.GetMessage());
						return;
					default:
						return;
					}
					break;
				default:
					return;
				}
			}
		}

		private static bool IsPlayerInVStump()
		{
			return GorillaComputer.hasInstance && GorillaComputer.instance.IsPlayerInVirtualStump();
		}

		private static void ActivateVStumpRoot()
		{
			CustomMapManager.inVStumpOrVHallway = true;
			if (!CustomMapManager.hasInstance || CustomMapManager.instance.gameObject.activeSelf)
			{
				return;
			}
			GTDev.Log<string>("[CustomMapManager::ActivateVStumpRoot] Enabling the VStump root.", null);
			CustomMapManager.instance.gameObject.SetActive(true);
		}

		private static void DeactivateVStumpRoot(string reason)
		{
			if (!CustomMapManager.hasInstance || !CustomMapManager.instance.gameObject.activeSelf)
			{
				return;
			}
			if (CustomMapManager.inVStumpOrVHallway)
			{
				GTDev.Log<string>("[CustomMapManager::DeactivateVStumpRoot] " + reason + ", but the player is still in the VStump or its hallway; leaving the VStump root active.", null);
				return;
			}
			if (CustomMapManager.IsPlayerInVStump())
			{
				return;
			}
			if (CustomMapManager.exitVirtualStumpPending || CustomMapManager.unloadInProgress)
			{
				GTDev.Log<string>("[CustomMapManager::DeactivateVStumpRoot] " + reason + ", but the exit is still unloading; leaving the VStump root active until EndTeleport.", null);
				return;
			}
			GTDev.Log<string>("[CustomMapManager::DeactivateVStumpRoot] " + reason + "; disabling the VStump root.", null);
			CustomMapManager.instance.gameObject.SetActive(false);
		}

		private static void EnterVStumpGamemode(VirtualStumpTeleporter teleporter)
		{
			if (!GorillaComputer.hasInstance)
			{
				return;
			}
			if (CustomMapManager.preVStumpGamemode == "")
			{
				CustomMapManager.preVStumpGamemode = GorillaComputer.instance.currentGameMode.Value;
			}
			GameModeType gameModeType = CustomMapModeSelector.DefaultGamemodeForLoadedMap;
			if (teleporter.IsNotNull() && teleporter.GetAutoLoadGamemode() != GameModeType.None && teleporter.GetAutoLoadGamemode() != GameModeType.Count)
			{
				gameModeType = teleporter.GetAutoLoadGamemode();
			}
			GorillaComputer.instance.SetGameModeWithoutButton(gameModeType.ToString());
		}

		private static void RestorePreVStumpGamemode(bool applyTeleporterReturnMode)
		{
			if (CustomMapManager.preVStumpGamemode == "" || !GorillaComputer.hasInstance)
			{
				return;
			}
			if (applyTeleporterReturnMode && CustomMapManager.lastUsedTeleporter.IsNotNull() && CustomMapManager.lastUsedTeleporter.GetReturnGamemode() != GameModeType.None && CustomMapManager.lastUsedTeleporter.GetReturnGamemode() != GameModeType.Count)
			{
				GorillaComputer.instance.SetGameModeWithoutButton(CustomMapManager.lastUsedTeleporter.GetReturnGamemode().ToString());
			}
			else
			{
				GorillaComputer.instance.SetGameModeWithoutButton(CustomMapManager.preVStumpGamemode);
			}
			CustomMapManager.preVStumpGamemode = "";
		}

		internal static void TeleportToVirtualStump(VirtualStumpTeleporter fromTeleporter, Action<bool> callback)
		{
			if (UGCPermissionManager.HasNoMapAccess)
			{
				return;
			}
			if (!CustomMapManager.hasInstance || fromTeleporter == null)
			{
				if (callback != null)
				{
					callback(false);
				}
				return;
			}
			CustomMapManager.activateSkipTeleport = false;
			CustomMapManager.activateDeferZoneToNode = false;
			CustomMapManager.activateHasAutoLoadOverride = false;
			CustomMapManager.activateIsActive = false;
			CustomMapManager.ActivateVStumpRoot();
			CustomMapManager.EnterVStumpGamemode(fromTeleporter);
			CustomMapManager.instance.StartCoroutine(CustomMapManager.Internal_TeleportToVirtualStump(fromTeleporter, callback));
		}

		public static void EnterVHallway(VirtualStumpActivateMode mode)
		{
			CustomMapManager.ActivateVStumpRoot();
			if (CustomMapManager.hasInstance)
			{
				CustomMapManager.EnterVStumpGamemode(CustomMapManager.instance.defaultTeleporter);
			}
			CustomMapManager.SetFeaturedMapObjectsHidden(mode > VirtualStumpActivateMode.Custom);
			CustomMapManager.pendingActivateMode = mode;
			CustomMapManager.pendingFeaturedMapId = ModId.Null;
			CustomMapManager.pendingFeaturedMapFetch = CustomMapManager.ResolveFeaturedMapForMode(mode);
			CustomMapManager.TrackPendingFeaturedMap(CustomMapManager.pendingFeaturedMapFetch);
		}

		private static async void TrackPendingFeaturedMap(Task<ModId> fetch)
		{
			ModId modId = await fetch;
			if (fetch == CustomMapManager.pendingFeaturedMapFetch)
			{
				CustomMapManager.pendingFeaturedMapId = modId;
				CustomMapManager.OnFeaturedMapChanged.Invoke(modId);
			}
		}

		public static ModId GetFeaturedMapId()
		{
			if (CustomMapManager.IsFeaturedMapLocked())
			{
				return CustomMapManager.FeaturedLockedMapId;
			}
			if (CustomMapManager.pendingActivateMode == VirtualStumpActivateMode.Custom)
			{
				return ModId.Null;
			}
			return CustomMapManager.pendingFeaturedMapId;
		}

		private static void ClearPendingActivateMode()
		{
			CustomMapManager.pendingActivateMode = VirtualStumpActivateMode.Custom;
			CustomMapManager.pendingFeaturedMapFetch = null;
			if (CustomMapManager.pendingFeaturedMapId != ModId.Null)
			{
				CustomMapManager.pendingFeaturedMapId = ModId.Null;
				CustomMapManager.OnFeaturedMapChanged.Invoke(ModId.Null);
			}
		}

		public static void EnterVStump()
		{
			CustomMapManager.Activate(CustomMapManager.pendingActivateMode, true);
		}

		private static async Task<ModId> ResolveFeaturedMapForMode(VirtualStumpActivateMode mode)
		{
			ModId modId;
			if (mode == VirtualStumpActivateMode.Custom)
			{
				modId = ModId.Null;
			}
			else
			{
				CuratedDestinationsManager.CuratedDoorway doorway = ((mode == VirtualStumpActivateMode.FeatureA) ? CuratedDestinationsManager.CuratedDoorway.Left : CuratedDestinationsManager.CuratedDoorway.Right);
				Task<bool> retrieval = CuratedDestinationsManager.RetrieveCuratedMapsAsync(false);
				TaskAwaiter<Task> taskAwaiter = Task.WhenAny(new Task[]
				{
					retrieval,
					Task.Delay(15000)
				}).GetAwaiter();
				if (!taskAwaiter.IsCompleted)
				{
					await taskAwaiter;
					TaskAwaiter<Task> taskAwaiter2;
					taskAwaiter = taskAwaiter2;
					taskAwaiter2 = default(TaskAwaiter<Task>);
				}
				ModId modId2;
				if (taskAwaiter.GetResult() != retrieval)
				{
					GTDev.LogWarning<string>("[CustomMapManager::ResolveFeaturedMapForMode] Timed out waiting on the curated " + string.Format("maps for {0}; opening the stump without an auto-load.", mode), null);
					modId = ModId.Null;
				}
				else if (!CuratedDestinationsManager.TryGetCuratedModId(doorway, out modId2))
				{
					GTDev.LogWarning<string>("[CustomMapManager::ResolveFeaturedMapForMode] Could not resolve the curated " + string.Format("map for the {0} doorway ({1}); opening the stump without an ", doorway, mode) + "auto-load.", null);
					modId = ModId.Null;
				}
				else
				{
					modId = modId2;
				}
			}
			return modId;
		}

		public static async void Activate(VirtualStumpActivateMode mode, bool hasEntryTeleportNode = true)
		{
			if (!UGCPermissionManager.HasNoMapAccess)
			{
				if (CustomMapManager.hasInstance)
				{
					if (!CustomMapManager.activateIsActive)
					{
						CustomMapManager.activateIsActive = true;
						CustomMapManager.activateCurrentMode = mode;
						CustomMapManager.EnterVirtualStumpZone();
						CustomMapManager.ActivateVStumpRoot();
						CustomMapManager.EnterVStumpGamemode(CustomMapManager.instance.defaultTeleporter);
						CustomMapManager.SetFeaturedMapObjectsHidden(CustomMapManager.IsInFeaturedMode());
						if (GorillaComputer.hasInstance)
						{
							GorillaComputer.instance.SetVStumpRoomModePrefix(CustomMapManager.GetActivateRoomModePrefix());
						}
						ModId modId = await ((CustomMapManager.pendingFeaturedMapFetch != null && CustomMapManager.pendingActivateMode == mode) ? CustomMapManager.pendingFeaturedMapFetch : CustomMapManager.ResolveFeaturedMapForMode(mode));
						if (!CustomMapManager.hasInstance)
						{
							CustomMapManager.activateIsActive = false;
						}
						else if (!CustomMapManager.activateIsActive)
						{
							GTDev.Log<string>("[CustomMapManager::Activate] Entry was cancelled while resolving the featured map; not activating.", null);
						}
						else if (CustomMapManager.instance.defaultTeleporter.IsNull())
						{
							GTDev.LogError<string>("[CustomMapManager::Activate] Default Teleporter is not set; cannot activate.", null);
							CustomMapManager.activateIsActive = false;
						}
						else
						{
							CustomMapManager.activateSkipTeleport = true;
							CustomMapManager.activateDeferZoneToNode = hasEntryTeleportNode;
							CustomMapManager.activateHasAutoLoadOverride = true;
							CustomMapManager.activateAutoLoadModIdOverride = modId;
							if (CustomMapManager.IsInFeaturedMode())
							{
								CustomMapManager.OnFeaturedMapChanged.Invoke(modId);
							}
							CustomMapManager.ActivateVStumpRoot();
							CustomMapManager.instance.StartCoroutine(CustomMapManager.Internal_TeleportToVirtualStump(CustomMapManager.instance.defaultTeleporter, null));
						}
					}
				}
			}
		}

		public static void ExitVStump()
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			if (CustomMapManager.exitVirtualStumpPending)
			{
				return;
			}
			if (!CustomMapManager.IsPlayerInVStump())
			{
				return;
			}
			CustomMapManager.activateIsActive = false;
			CustomMapManager.activateSkipTeleport = true;
			CustomMapManager.ExitVirtualStump(null);
		}

		public static void DisconnectFromRoomAndDisableTeleport()
		{
			if (NetworkSystem.Instance.InRoom)
			{
				NetworkSystem.Instance.ReturnToSinglePlayer();
			}
		}

		public static void ExitVHallway()
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			CustomMapsTerminal.ReleaseLocalTerminalControl();
			CustomMapManager.inVStumpOrVHallway = false;
			CustomMapManager.activateIsActive = false;
			CustomMapManager.ClearPendingActivateMode();
			if (!CustomMapManager.exitVirtualStumpPending && CustomMapManager.IsPlayerInVStump())
			{
				CustomMapManager.activateSkipTeleport = true;
				CustomMapManager.ExitVirtualStump(null);
				return;
			}
			if (!CustomMapManager.exitVirtualStumpPending)
			{
				CustomMapManager.RestorePreVStumpGamemode(false);
			}
			CustomMapManager.DeactivateVStumpRoot("Player left the VStump hallway");
		}

		public static VirtualStumpActivateMode CurrentActivateMode
		{
			get
			{
				return CustomMapManager.activateCurrentMode;
			}
		}

		public static bool IsInFeaturedMode()
		{
			return CustomMapManager.activateCurrentMode == VirtualStumpActivateMode.FeatureA || CustomMapManager.activateCurrentMode == VirtualStumpActivateMode.FeatureB;
		}

		public static bool IsFeaturedMapLocked()
		{
			return CustomMapManager.activateIsActive && CustomMapManager.IsInFeaturedMode() && CustomMapManager.activateAutoLoadModIdOverride != ModId.Null;
		}

		public static ModId FeaturedLockedMapId
		{
			get
			{
				return CustomMapManager.activateAutoLoadModIdOverride;
			}
		}

		private static void SetFeaturedMapObjectsHidden(bool hidden)
		{
			if (!CustomMapManager.hasInstance || CustomMapManager.instance.featuredMapDisabledObjects == null)
			{
				return;
			}
			foreach (GameObject gameObject in CustomMapManager.instance.featuredMapDisabledObjects)
			{
				if (!(gameObject == null))
				{
					gameObject.SetActive(!hidden);
				}
			}
		}

		public static void PrepareFeaturedMapReloadOnRoomChange()
		{
			CustomMapManager.pendingRoomChangeReloadModId = CustomMapManager.GetRoomMapId();
		}

		public static void EnterVirtualStumpZone()
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			if (VRRig.LocalRig.IsNotNull() && VRRig.LocalRig.zoneEntity.IsNotNull())
			{
				VRRig.LocalRig.zoneEntity.DisableZoneChanges();
			}
			ZoneManagement.SetActiveZone(GTZone.customMaps);
			foreach (GameObject gameObject in CustomMapManager.instance.rootObjectsToDeactivateAfterTeleport)
			{
				if (gameObject != null && gameObject.gameObject != null)
				{
					gameObject.gameObject.SetActive(false);
				}
			}
			if (CustomMapManager.instance.virtualStumpZoneShaderSettings.IsNotNull())
			{
				CustomMapManager.instance.virtualStumpZoneShaderSettings.BecomeActiveInstance(false);
				return;
			}
			ZoneShaderSettings.ActivateDefaultSettings();
		}

		public void OnEnteredVirtualStumpZone()
		{
			CustomMapManager.EnterVirtualStumpZone();
		}

		private static string GetActivateRoomModePrefix()
		{
			VirtualStumpActivateMode virtualStumpActivateMode = CustomMapManager.activateCurrentMode;
			if (virtualStumpActivateMode == VirtualStumpActivateMode.FeatureA)
			{
				return "A";
			}
			if (virtualStumpActivateMode != VirtualStumpActivateMode.FeatureB)
			{
				return "C";
			}
			return "B";
		}

		private static ModId GetEffectiveAutoLoadModId()
		{
			if (!CustomMapManager.activateHasAutoLoadOverride)
			{
				if (CustomMapManager.lastUsedTeleporter.IsNotNull())
				{
					ModId modId = CustomMapManager.lastUsedTeleporter.GetAutoLoadMapModId();
					if (modId != ModId.Null)
					{
						return modId;
					}
				}
				return CustomMapManager.lastSelectedMapModId;
			}
			if (!CustomMapManager.IsInFeaturedMode())
			{
				return CustomMapManager.lastSelectedMapModId;
			}
			return CustomMapManager.activateAutoLoadModIdOverride;
		}

		private static bool IsRememberedTerminalPick(ModId autoLoadModId)
		{
			if (autoLoadModId != CustomMapManager.lastSelectedMapModId)
			{
				return false;
			}
			if (CustomMapManager.activateHasAutoLoadOverride)
			{
				return !CustomMapManager.IsInFeaturedMode();
			}
			return CustomMapManager.lastUsedTeleporter.IsNull() || CustomMapManager.lastUsedTeleporter.GetAutoLoadMapModId() == ModId.Null;
		}

		public static void ClearLastSelectedMap()
		{
			CustomMapManager.lastSelectedMapModId = ModId.Null;
			CustomMapManager.lastSelectedMapApproved = false;
			CustomMapManager.lastSelectedMapIsDev = false;
		}

		public static void OnLeftTerminalRoom()
		{
			CustomMapManager.ClearLastSelectedMap();
			CustomMapLoader.CloseTunnelDoor();
		}

		private static IEnumerator Internal_TeleportToVirtualStump(VirtualStumpTeleporter fromTeleporter, Action<bool> callback)
		{
			CustomMapManager.lastUsedTeleporter = fromTeleporter;
			GTDev.Log<string>("[CustomMapManager::TeleportToVirtualStump] Teleporting to Virtual Stump...", null);
			if (!CustomMapManager.activateSkipTeleport)
			{
				PrivateUIRoom.ForceStartOverlay(PrivateUIRoom.OverlaySource.CustomMap, "");
				GorillaTagger.Instance.overrideNotInFocus = true;
			}
			GreyZoneManager greyZoneManager = GreyZoneManager.Instance;
			if (greyZoneManager != null)
			{
				greyZoneManager.ForceStopGreyZone();
			}
			if (CustomMapManager.instance.virtualStumpTeleportLocations.Count > 0)
			{
				int num = Random.Range(0, CustomMapManager.instance.virtualStumpTeleportLocations.Count);
				Transform randTeleportTarget = CustomMapManager.instance.virtualStumpTeleportLocations[num];
				if (!CustomMapManager.activateSkipTeleport)
				{
					CustomMapManager.instance.EnableTeleportHUD(true);
					CustomMapManager.lastUsedTeleporter.PlayTeleportEffects(true, true, CustomMapManager.instance.localTeleportSFXSource, true);
					yield return new WaitForSeconds(0.75f);
				}
				CosmeticsController.instance.ClearCheckoutAndCart(false);
				if (!CustomMapManager.activateSkipTeleport)
				{
					GTPlayer.Instance.TeleportTo(randTeleportTarget, true, false);
				}
				GorillaComputer.instance.SetInVirtualStump(true);
				yield return null;
				if (!CustomMapManager.activateDeferZoneToNode)
				{
					CustomMapManager.EnterVirtualStumpZone();
				}
				CustomMapManager.instance.ghostReactorManager.reactor.EnableGhostReactorForVirtualStump();
				CustomMapManager.currentTeleportCallback = callback;
				CustomMapManager.pendingNewPrivateRoomName = "";
				CustomMapManager.pendingPrivateRoomRegionIndex = -1;
				CustomMapManager.preTeleportInPrivateRoom = false;
				if (NetworkSystem.Instance.InRoom)
				{
					if (NetworkSystem.Instance.SessionIsPrivate)
					{
						CustomMapManager.preTeleportInPrivateRoom = true;
						CustomMapManager.waitingForRoomJoin = true;
						CustomMapManager.pendingNewPrivateRoomName = CustomMapManager.GetActivateRoomModePrefix() + GorillaComputer.instance.VStumpRoomPrepend + NetworkSystem.Instance.RoomName;
						CustomMapManager.pendingPrivateRoomRegionIndex = NetworkSystem.Instance.currentRegionIndex;
					}
					GTDev.Log<string>("[CustomMapManager::TeleportToVirtualStump] Returning to singleplayer...", null);
					CustomMapManager.waitingForLoginDisconnect = true;
					NetworkSystem.Instance.ReturnToSinglePlayer();
				}
				else
				{
					GTDev.Log<string>("[CustomMapManager::TeleportToVirtualStump] Attempting auto-login to mod.io...", null);
					CustomMapManager.AttemptAutoLogin();
				}
				randTeleportTarget = null;
			}
			else
			{
				GTDev.Log<string>("[CustomMapManager::TeleportToVirtualStump] Not Teleporting, virtualStumpTeleportLocations is empty!", null);
				CustomMapManager.EndTeleport(false);
			}
			yield break;
		}

		private static void OnAutoLoginComplete(Error error)
		{
			GTDev.Log<string>(string.Format("[CustomMapManager::OnAutoLoginComplete] Error: {0}", error), null);
			if (!CustomMapManager.hasInstance)
			{
				Debug.LogError("[CustomMapManager::OnAutoLoginComplete] CustomMapManager not initialized!");
				return;
			}
			GTDev.Log<string>(string.Format("[CustomMapManager::OnAutoLoginComplete] Needs to rejoin private room: {0}", CustomMapManager.preTeleportInPrivateRoom), null);
			if (CustomMapManager.preTeleportInPrivateRoom)
			{
				if (NetworkSystem.Instance.netState != NetSystemState.Idle)
				{
					GTDev.Log<string>(string.Format("[CustomMapManager::OnAutoLoginComplete] Netstate not Idle, delaying join attempt. CurrentStatus: {0}", NetworkSystem.Instance.netState), null);
					CustomMapManager.delayedJoinCoroutine = CustomMapManager.instance.StartCoroutine(CustomMapManager.DelayedJoinVStumpPrivateRoom());
				}
				else
				{
					GTDev.Log<string>("[CustomMapManager::OnAutoLoginComplete] joining @ version of private room: " + CustomMapManager.pendingNewPrivateRoomName, null);
					PhotonNetworkController.Instance.AttemptToJoinSpecificRoomWithCallback(CustomMapManager.pendingNewPrivateRoomName, JoinType.Solo, new Action<NetJoinResult>(CustomMapManager.OnJoinSpecificRoomResult), CustomMapManager.pendingPrivateRoomRegionIndex);
				}
			}
			GTDev.Log<string>(string.Format("[CustomMapManager::OnAutoLoginComplete] Waiting For D/C? {0}", CustomMapManager.waitingForDisconnect), null);
			if (!CustomMapManager.preTeleportInPrivateRoom && !CustomMapManager.waitingForDisconnect)
			{
				GTDev.Log<string>("[CustomMapManager::OnAutoLoginComplete] Ending teleport...", null);
				CustomMapManager.EndTeleport(true);
			}
			CustomMapManager.preTeleportInPrivateRoom = false;
		}

		private static IEnumerator DelayedJoinVStumpPrivateRoom()
		{
			GTDev.Log<string>("[CustomMapManager::DelayedJoinVStumpPrivateRoom] waiting for netstate to be Idle", null);
			while (NetworkSystem.Instance.netState != NetSystemState.Idle)
			{
				yield return null;
			}
			GTDev.Log<string>("[CustomMapManager::DelayedJoinVStumpPrivateRoom] joining @ version of private room: " + CustomMapManager.pendingNewPrivateRoomName, null);
			PhotonNetworkController.Instance.AttemptToJoinSpecificRoomWithCallback(CustomMapManager.pendingNewPrivateRoomName, JoinType.Solo, new Action<NetJoinResult>(CustomMapManager.OnJoinSpecificRoomResult), CustomMapManager.pendingPrivateRoomRegionIndex);
			yield break;
		}

		public static void ExitVirtualStump(Action<bool> callback)
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			if (CustomMapManager.lastSelectedMapIsDev)
			{
				CustomMapManager.ClearLastSelectedMap();
			}
			if (CustomMapManager.lastUsedTeleporter.IsNull())
			{
				if (CustomMapManager.instance.defaultTeleporter.IsNull())
				{
					if (callback != null)
					{
						callback(false);
					}
				}
				else
				{
					CustomMapManager.lastUsedTeleporter = CustomMapManager.instance.defaultTeleporter;
				}
			}
			if (CustomMapManager.delayedJoinCoroutine != null)
			{
				CustomMapManager.instance.StopCoroutine(CustomMapManager.delayedJoinCoroutine);
				CustomMapManager.delayedJoinCoroutine = null;
			}
			if (CustomMapManager.delayedTryAutoLoadCoroutine != null)
			{
				CustomMapManager.instance.StopCoroutine(CustomMapManager.delayedTryAutoLoadCoroutine);
				CustomMapManager.delayedTryAutoLoadCoroutine = null;
			}
			BetterDayNightManager.instance.RequestRepopulateLightmaps();
			if (!CustomMapManager.activateSkipTeleport)
			{
				PrivateUIRoom.ForceStartOverlay(PrivateUIRoom.OverlaySource.CustomMap, "");
				GorillaTagger.Instance.overrideNotInFocus = true;
			}
			if (!CustomMapManager.activateSkipTeleport)
			{
				CustomMapManager.instance.EnableTeleportHUD(false);
			}
			CustomMapManager.currentTeleportCallback = callback;
			CustomMapManager.exitVirtualStumpPending = true;
			if (!CustomMapManager.UnloadMap(false))
			{
				CustomMapManager.FinalizeExitVirtualStump();
			}
		}

		private static void FinalizeExitVirtualStump()
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			GTPlayer.Instance.SetHoverActive(false);
			VRRig.LocalRig.hoverboardVisual.SetNotHeld();
			RoomSystem.ClearOverridenRoomSize();
			CosmeticsController.instance.ClearCheckoutAndCart(false);
			foreach (GameObject gameObject in CustomMapManager.instance.rootObjectsToDeactivateAfterTeleport)
			{
				if (gameObject != null)
				{
					gameObject.gameObject.SetActive(true);
				}
			}
			CustomMapManager.RestorePreVStumpGamemode(true);
			if (VRRig.LocalRig.IsNotNull())
			{
				GRPlayer component = VRRig.LocalRig.GetComponent<GRPlayer>();
				if (component != null && component.State == GRPlayer.GRPlayerState.Ghost)
				{
					CustomMapManager.instance.defaultReviveStation.RevivePlayer(component);
				}
			}
			if (!CustomMapManager.activateSkipTeleport)
			{
				ZoneManagement.SetActiveZone(CustomMapManager.lastUsedTeleporter.GetZone());
			}
			if (VRRig.LocalRig.IsNotNull() && VRRig.LocalRig.zoneEntity.IsNotNull())
			{
				VRRig.LocalRig.zoneEntity.EnableZoneChanges();
			}
			GorillaComputer.instance.SetInVirtualStump(false);
			CustomMapManager.activateIsActive = false;
			CustomMapManager.SetFeaturedMapObjectsHidden(false);
			if (!CustomMapManager.activateSkipTeleport)
			{
				GTPlayer.Instance.TeleportTo(CustomMapManager.lastUsedTeleporter.GetReturnTransform(), true, false);
			}
			ZoneShaderSettings.ActivateDefaultSettings();
			VRRig.LocalRig.EnableVStumpReturnWatch(false);
			GTPlayer.Instance.ForceHoverDisallowed();
			CustomMapManager.exitVirtualStumpPending = false;
			if (CustomMapManager.delayedEndTeleportCoroutine != null)
			{
				CustomMapManager.instance.StopCoroutine(CustomMapManager.delayedEndTeleportCoroutine);
			}
			CustomMapManager.delayedEndTeleportCoroutine = CustomMapManager.instance.StartCoroutine(CustomMapManager.DelayedEndTeleport());
			if (CustomMapManager.preTeleportInPrivateRoom)
			{
				CustomMapManager.waitingForRoomJoin = true;
				CustomMapManager.pendingNewPrivateRoomName = GorillaComputer.instance.StripVStumpRoomPrefix(CustomMapManager.pendingNewPrivateRoomName);
				PhotonNetworkController.Instance.AttemptToJoinSpecificRoomWithCallback(CustomMapManager.pendingNewPrivateRoomName, JoinType.Solo, new Action<NetJoinResult>(CustomMapManager.OnJoinSpecificRoomResult), CustomMapManager.pendingPrivateRoomRegionIndex);
				return;
			}
			if (NetworkSystem.Instance.InRoom)
			{
				if (NetworkSystem.Instance.SessionIsPrivate)
				{
					CustomMapManager.waitingForRoomJoin = true;
					CustomMapManager.pendingNewPrivateRoomName = GorillaComputer.instance.StripVStumpRoomPrefix(NetworkSystem.Instance.RoomName);
					CustomMapManager.pendingPrivateRoomRegionIndex = NetworkSystem.Instance.currentRegionIndex;
					PhotonNetworkController.Instance.AttemptToJoinSpecificRoomWithCallback(CustomMapManager.pendingNewPrivateRoomName, JoinType.Solo, new Action<NetJoinResult>(CustomMapManager.OnJoinSpecificRoomResult), CustomMapManager.pendingPrivateRoomRegionIndex);
					return;
				}
				if (CustomMapManager.lastUsedTeleporter.GetExitVStumpJoinTrigger() != null)
				{
					CustomMapManager.waitingForRoomJoin = true;
					GorillaComputer.instance.allowedMapsToJoin = CustomMapManager.lastUsedTeleporter.GetExitVStumpJoinTrigger().myCollider.myAllowedMapsToJoin;
					Debug.Log(string.Format("[CustomMapManager::FinalizeExit] allowedMaps: {0}", GorillaComputer.instance.allowedMapsToJoin));
					PhotonNetworkController.Instance.AttemptToJoinPublicRoom(CustomMapManager.lastUsedTeleporter.GetExitVStumpJoinTrigger(), JoinType.Solo, null, false);
					return;
				}
				NetworkSystem.Instance.ReturnToSinglePlayer();
				return;
			}
			else
			{
				if (CustomMapManager.lastUsedTeleporter.GetExitVStumpJoinTrigger() != null)
				{
					GorillaComputer.instance.allowedMapsToJoin = CustomMapManager.lastUsedTeleporter.GetExitVStumpJoinTrigger().myCollider.myAllowedMapsToJoin;
					Debug.Log(string.Format("[CustomMapManager::FinalizeExit] allowedMaps: {0}", GorillaComputer.instance.allowedMapsToJoin));
					CustomMapManager.waitingForRoomJoin = true;
					PhotonNetworkController.Instance.AttemptToJoinPublicRoom(CustomMapManager.lastUsedTeleporter.GetExitVStumpJoinTrigger(), JoinType.Solo, null, false);
					return;
				}
				CustomMapManager.EndTeleport(true);
				return;
			}
		}

		private static void OnJoinSpecificRoomResult(NetJoinResult result)
		{
			GTDev.Log<string>("[CustomMapManager::OnJoinSpecificRoomResult] Result: " + result.ToString(), null);
			switch (result)
			{
			case NetJoinResult.Failed_Full:
				CustomMapManager.instance.OnJoinRoomFailed();
				return;
			case NetJoinResult.AlreadyInRoom:
				CustomMapManager.instance.OnJoinedRoom();
				return;
			case NetJoinResult.Failed_Other:
				GTDev.Log<string>("[CustomMapManager::OnJoinSpecificRoomResult] Joining " + CustomMapManager.pendingNewPrivateRoomName + " failed, marking for retry... ", null);
				CustomMapManager.waitingForDisconnect = true;
				CustomMapManager.shouldRetryJoin = true;
				return;
			default:
				return;
			}
		}

		private static void OnJoinSpecificRoomResultFailureAllowed(NetJoinResult result)
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			GTDev.Log<string>("[CustomMapManager::OnJoinSpecificRoomResultFailureAllowed] Result: " + result.ToString(), null);
			switch (result)
			{
			case NetJoinResult.Success:
			case NetJoinResult.FallbackCreated:
				return;
			case NetJoinResult.Failed_Full:
			case NetJoinResult.Failed_Other:
				CustomMapManager.instance.OnJoinRoomFailed();
				return;
			case NetJoinResult.AlreadyInRoom:
				CustomMapManager.instance.OnJoinedRoom();
				return;
			default:
				return;
			}
		}

		private static bool IsInVStumpRoom()
		{
			return NetworkSystem.Instance != null && NetworkSystem.Instance.InRoom && GorillaComputer.hasInstance && GorillaComputer.instance.IsVStumpRoomName(NetworkSystem.Instance.RoomName);
		}

		public static bool IsRemotePlayerAtMapTerminal(string playerID)
		{
			return CustomMapManager.IsInVStumpRoom() || CustomMapManager.IsRemotePlayerInVirtualStumpOrHallway(playerID);
		}

		public static bool AreAllPlayersAtMapTerminal()
		{
			return CustomMapManager.IsInVStumpRoom() || CustomMapManager.AreAllPlayersInVirtualStump();
		}

		public static bool CanUnloadSharedMap()
		{
			return !CustomMapManager.IsInVStumpRoom() || !NetworkSystem.Instance.SessionIsPrivate || CustomMapManager.AreAllPlayersInVirtualStump();
		}

		public static bool AreAllPlayersInVirtualStump()
		{
			if (!CustomMapManager.hasInstance || CustomMapManager.instance.virtualStumpPlayerDetector.IsNull())
			{
				return false;
			}
			CustomMapManager.instance.virtualStumpPlayerDetector.RefreshPlayersWithinBounds();
			foreach (VRRig vrrig in VRRigCache.ActiveRigs)
			{
				if (!CustomMapManager.instance.virtualStumpPlayerDetector.playerIDsCurrentlyTouching.Contains(vrrig.creator.UserId))
				{
					return false;
				}
			}
			return true;
		}

		public static bool IsRemotePlayerInVirtualStump(string playerID)
		{
			return CustomMapManager.hasInstance && !CustomMapManager.instance.virtualStumpPlayerDetector.IsNull() && CustomMapManager.instance.virtualStumpPlayerDetector.playerIDsCurrentlyTouching.Contains(playerID);
		}

		public static bool IsRemotePlayerInVirtualStumpOrHallway(string playerID)
		{
			return CustomMapManager.hasInstance && (CustomMapManager.instance.virtualStumpPlayerDetector.playerIDsCurrentlyTouching.Contains(playerID) || CustomMapManager.instance.vhallwayPlayerDetector.playerIDsCurrentlyTouching.Contains(playerID));
		}

		public static bool IsLocalPlayerInVirtualStump()
		{
			return CustomMapManager.hasInstance && !CustomMapManager.instance.virtualStumpPlayerDetector.IsNull() && !VRRig.LocalRig.IsNull() && CustomMapManager.instance.virtualStumpPlayerDetector.playerIDsCurrentlyTouching.Contains(VRRig.LocalRig.creator.UserId);
		}

		private void OnDisconnected()
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			if (GorillaComputer.hasInstance)
			{
				GorillaComputer.instance.IsPlayerInVirtualStump();
			}
			CustomMapManager.ClearRoomMap();
			if (CustomMapManager.waitingForLoginDisconnect)
			{
				CustomMapManager.waitingForLoginDisconnect = false;
				GTDev.Log<string>("[CustomMapManager::OnDisconnected] Attempting auto-login to mod.io...", null);
				CustomMapManager.AttemptAutoLogin();
				return;
			}
			if (CustomMapManager.waitingForDisconnect)
			{
				CustomMapManager.waitingForDisconnect = false;
				if (CustomMapManager.shouldRetryJoin)
				{
					CustomMapManager.shouldRetryJoin = false;
					GTDev.Log<string>("[CustomMapManager::OnDisconnected] Joining " + CustomMapManager.pendingNewPrivateRoomName + " failed previously, retrying once... ", null);
					PhotonNetworkController.Instance.AttemptToJoinSpecificRoomWithCallback(CustomMapManager.pendingNewPrivateRoomName, JoinType.Solo, new Action<NetJoinResult>(CustomMapManager.OnJoinSpecificRoomResultFailureAllowed), CustomMapManager.pendingPrivateRoomRegionIndex);
					return;
				}
				GTDev.Log<string>("[CustomMapManager::OnDisconnected] Ending teleport...", null);
				CustomMapManager.EndTeleport(true);
			}
		}

		private static async Task AttemptAutoLogin()
		{
			GTDev.Log<string>(string.Format("[CustomMapManager::AttemptAutoLogin] delayed end teleport coroutine == null : {0}", CustomMapManager.delayedJoinCoroutine == null), null);
			if (CustomMapManager.delayedEndTeleportCoroutine != null)
			{
				CustomMapManager.instance.StopCoroutine(CustomMapManager.delayedEndTeleportCoroutine);
			}
			CustomMapManager.delayedEndTeleportCoroutine = CustomMapManager.instance.StartCoroutine(CustomMapManager.DelayedEndTeleport());
			Error error = await ModIOManager.Initialize();
			if (error)
			{
				CustomMapManager.OnAutoLoginComplete(error);
			}
			else
			{
				ModIOManager.IsAuthenticated(true);
				CustomMapManager.OnAutoLoginComplete(Error.None);
			}
		}

		private void OnJoinRoomFailed()
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			if (CustomMapManager.waitingForRoomJoin)
			{
				GTDev.Log<string>("[CustomMapManager::OnJoinRoomFailed] Currently waiting for room join, resetting state, ending teleport...", null);
				CustomMapManager.waitingForRoomJoin = false;
				CustomMapManager.EndTeleport(false);
			}
		}

		private static void EndTeleport(bool teleportSuccessful)
		{
			if (CustomMapManager.hasInstance)
			{
				if (CustomMapManager.delayedEndTeleportCoroutine != null)
				{
					CustomMapManager.instance.StopCoroutine(CustomMapManager.delayedEndTeleportCoroutine);
					CustomMapManager.delayedEndTeleportCoroutine = null;
				}
				if (CustomMapManager.delayedJoinCoroutine != null)
				{
					CustomMapManager.instance.StopCoroutine(CustomMapManager.delayedJoinCoroutine);
					CustomMapManager.delayedJoinCoroutine = null;
				}
			}
			CustomMapManager.DisableTeleportHUD();
			GorillaTagger.Instance.overrideNotInFocus = false;
			PrivateUIRoom.StopForcedOverlay(PrivateUIRoom.OverlaySource.CustomMap);
			Action<bool> action = CustomMapManager.currentTeleportCallback;
			if (action != null)
			{
				action(teleportSuccessful);
			}
			CustomMapManager.currentTeleportCallback = null;
			CustomMapManager.DeactivateVStumpRoot("Teleport ended with the player outside the VStump");
			if (teleportSuccessful && GorillaComputer.instance.IsPlayerInVirtualStump())
			{
				CustomMapManager.TryAutoLoadMap();
			}
		}

		private static void TryAutoLoadMap()
		{
			ModId effectiveAutoLoadModId = CustomMapManager.GetEffectiveAutoLoadModId();
			if (effectiveAutoLoadModId == ModId.Null)
			{
				GTDev.Log<string>("[CustomMapManager::TryAutoLoadMap] No map selected, nothing to auto-load.", null);
				return;
			}
			bool flag = false;
			if (CustomMapManager.waitingForRoomJoin)
			{
				GTDev.Log<string>("[CustomMapManager::TryAutoLoadMap] Still waiting for room join, delaying auto-load...", null);
				flag = true;
			}
			else if (NetworkSystem.Instance.InRoom && !NetworkSystem.Instance.IsMasterClient && VirtualStumpSerializer.IsWaitingForRoomInit())
			{
				GTDev.Log<string>("[CustomMapManager::TryAutoLoadMap] Still waiting for room init, delaying auto-load...", null);
				flag = true;
			}
			if (flag)
			{
				CustomMapManager.delayedTryAutoLoadCoroutine = CustomMapManager.instance.StartCoroutine(CustomMapManager.DelayedTryAutoLoad());
				return;
			}
			GTDev.Log<string>("[CustomMapManager::TryAutoLoadMap] Attempting auto-load...", null);
			CustomMapManager.RunAutoLoad(effectiveAutoLoadModId);
		}

		private static GTMapLoadSource GetAutoLoadSource()
		{
			if (!CustomMapManager.activateHasAutoLoadOverride || !CustomMapManager.IsInFeaturedMode())
			{
				return GTMapLoadSource.teleporter;
			}
			return GTMapLoadSource.featured_hallway;
		}

		private static IEnumerator DelayedEndTeleport()
		{
			yield return new WaitForSecondsRealtime(CustomMapManager.instance.maxPostTeleportRoomProcessingTime);
			GTDev.Log<string>("[CustomMapManager::DelayedEndTeleport] Timer expired, force ending teleport...", null);
			CustomMapManager.EndTeleport(false);
			yield break;
		}

		private static IEnumerator DelayedTryAutoLoad()
		{
			while (CustomMapManager.waitingForRoomJoin || VirtualStumpSerializer.IsWaitingForRoomInit())
			{
				yield return new WaitForSeconds(0.1f);
			}
			GTDev.Log<string>("[CustomMapManager::DelayedTryAutoLoad] Room Init finished, attempting auto-load...", null);
			CustomMapManager.RunAutoLoad(CustomMapManager.GetEffectiveAutoLoadModId());
			yield break;
		}

		private static void RunAutoLoad(ModId autoLoadModId)
		{
			if (autoLoadModId == ModId.Null)
			{
				return;
			}
			if (NetworkSystem.Instance.InRoom && NetworkSystem.Instance.SessionIsPrivate && CustomMapManager.IsRememberedTerminalPick(autoLoadModId))
			{
				GTDev.Log<string>("[CustomMapManager::RunAutoLoad] Private room: not auto-loading the remembered pick " + string.Format("{0}, maps load from the tent terminal.", autoLoadModId), null);
				return;
			}
			if (!CustomMapManager.IsInFeaturedMode() && !CustomMapManager.lastSelectedMapApproved && autoLoadModId == CustomMapManager.lastSelectedMapModId)
			{
				GTDev.Log<string>(string.Format("[CustomMapManager::RunAutoLoad] {0} was selected by another player, ", autoLoadModId) + "setting it as the room map without loading.", null);
				if (!NetworkSystem.Instance.InRoom || NetworkSystem.Instance.IsMasterClient)
				{
					CustomMapManager.SetRoomMap(autoLoadModId);
				}
				return;
			}
			GTMapLoadSource autoLoadSource = CustomMapManager.GetAutoLoadSource();
			if (!NetworkSystem.Instance.InRoom || NetworkSystem.Instance.IsMasterClient)
			{
				CustomMapManager.SetRoomMap(autoLoadModId);
				CustomMapManager.LoadMap(autoLoadModId, autoLoadSource, default(GTMapLoadOrigin));
				return;
			}
			ModId roomMapId = CustomMapManager.GetRoomMapId();
			if (roomMapId == autoLoadModId)
			{
				CustomMapManager.LoadMap(autoLoadModId, autoLoadSource, default(GTMapLoadOrigin));
				return;
			}
			if (NetworkSystem.Instance.SessionIsPrivate && roomMapId != ModId.Null && !CustomMapManager.unloadInProgress && CustomMapManager.pendingRoomMapAfterUnload <= 0L)
			{
				GTDev.Log<string>(string.Format("[CustomMapManager::RunAutoLoad] Room is playing {0}, loading it instead of ", roomMapId) + string.Format("the selected map {0}.", autoLoadModId), null);
				CustomMapManager.ApproveAndLoadRoomMap();
			}
		}

		private void OnJoinedRoom()
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			if (CustomMapManager.pendingRoomChangeReloadModId != ModId.Null)
			{
				ModId modId = CustomMapManager.pendingRoomChangeReloadModId;
				CustomMapManager.pendingRoomChangeReloadModId = ModId.Null;
				if (!NetworkSystem.Instance.InRoom || NetworkSystem.Instance.IsMasterClient)
				{
					CustomMapManager.SetRoomMap(modId);
					CustomMapManager.LoadMap(modId, GTMapLoadSource.room_reload, default(GTMapLoadOrigin));
				}
			}
			if (CustomMapManager.waitingForRoomJoin)
			{
				CustomMapManager.waitingForRoomJoin = false;
				GTDev.Log<string>("[CustomMapManager::OnJoinedRoom] Ending teleport...", null);
				CustomMapManager.EndTeleport(true);
				if (CustomMapManager.lastUsedTeleporter.IsNotNull())
				{
					CustomMapManager.lastUsedTeleporter.PlayTeleportEffects(true, false, null, true);
				}
			}
		}

		public static bool UnloadMap(bool returnToSinglePlayerIfInPublic = true)
		{
			if (CustomMapManager.unloadInProgress)
			{
				return false;
			}
			if (!CustomMapLoader.IsMapLoaded() && !CustomMapLoader.IsLoading())
			{
				if (CustomMapManager.loadInProgress)
				{
					GTDev.Log<string>("[CustomMapManager::UnloadMap] Map load is currently in progress... aborting...", null);
					CustomMapManager.abortModLoadIds.AddIfNew(CustomMapManager.loadingMapId);
					bool flag = CustomMapManager.waitingForModDownload;
					CustomMapManager.loadInProgress = false;
					CustomMapManager.loadingMapId = ModId.Null;
					CustomMapManager.waitingForModDownload = false;
					CustomMapManager.waitingForModInstall = false;
					CustomMapManager.waitingForModInstallId = ModId.Null;
					CustomMapManager.ClearRoomMap();
				}
				else
				{
					CustomMapManager.ClearRoomMap();
				}
				return false;
			}
			CustomMapManager.unloadInProgress = true;
			CustomMapManager.unloadingMapId = new ModId(CustomMapLoader.IsMapLoaded() ? CustomMapLoader.LoadedMapModId : CustomMapLoader.GetLoadingMapModId());
			CustomMapManager.OnMapLoadProgress(MapLoadStatus.Unloading, 0, "");
			CustomMapManager.loadInProgress = false;
			CustomMapManager.loadingMapId = ModId.Null;
			CustomMapManager.waitingForModDownload = false;
			CustomMapManager.waitingForModInstall = false;
			CustomMapManager.waitingForModInstallId = ModId.Null;
			CustomMapManager.ClearRoomMap();
			CustomGameMode.LuaScript = "";
			if (CustomGameMode.gameScriptRunner != null)
			{
				CustomGameMode.StopScript();
			}
			CustomMapManager.customMapDefaultZoneShaderSettingsInitialized = false;
			CustomMapManager.customMapDefaultZoneShaderProperties = default(CMSZoneShaderSettings.CMSZoneShaderProperties);
			CustomMapManager.loadedCustomMapDefaultZoneShaderSettings = null;
			if (CustomMapManager.hasInstance)
			{
				CustomMapManager.instance.customMapDefaultZoneShaderSettings.CopySettings(CustomMapManager.instance.virtualStumpZoneShaderSettings, false);
				CustomMapManager.instance.virtualStumpZoneShaderSettings.BecomeActiveInstance(false);
				CustomMapManager.allCustomMapZoneShaderSettings.Clear();
			}
			CustomMapLoader.CloseDoorAndUnloadMap(new Action(CustomMapManager.OnMapUnloadCompleted));
			if (returnToSinglePlayerIfInPublic && NetworkSystem.Instance.InRoom && !NetworkSystem.Instance.SessionIsPrivate)
			{
				NetworkSystem.Instance.ReturnToSinglePlayer();
			}
			return true;
		}

		private static void OnMapUnloadCompleted()
		{
			CustomMapManager.unloadInProgress = false;
			CustomMapManager.currentLoadStatus = MapLoadStatus.None;
			CustomMapManager.currentLoadProgress = 0;
			CustomMapManager.currentLoadMessage = "";
			CustomMapManager.ResetModFileProgressTracking();
			CustomMapManager.OnMapUnloadComplete.Invoke();
			CustomMapManager.currentRoomMapModId = ModId.Null;
			CustomMapManager.currentRoomMapApproved = false;
			CustomMapManager.OnRoomMapChanged.Invoke(ModId.Null);
			if (CustomMapManager.pendingRoomMapAfterUnload > 0L)
			{
				long num = CustomMapManager.pendingRoomMapAfterUnload;
				bool flag = CustomMapManager.pendingRoomMapAfterUnloadLoads;
				CustomMapManager.pendingRoomMapAfterUnload = 0L;
				CustomMapManager.pendingRoomMapAfterUnloadLoads = false;
				if (NetworkSystem.Instance.InRoom)
				{
					if (flag)
					{
						CustomMapManager.SetAndLoadRoomMap(num);
					}
					else
					{
						CustomMapManager.SetRoomMap(num);
					}
				}
			}
			if (CustomMapManager.exitVirtualStumpPending)
			{
				CustomMapManager.FinalizeExitVirtualStump();
			}
		}

		public static void ApplyRoomMapOnJoin(long roomMapId)
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			ModId localMapId = CustomMapManager.GetLocalMapId();
			if (!NetworkSystem.Instance.SessionIsPrivate || !localMapId.IsValid() || localMapId == roomMapId || CustomMapManager.IsFeaturedMapLocked())
			{
				if (roomMapId > 0L)
				{
					CustomMapManager.SetRoomMap(roomMapId);
				}
				return;
			}
			GTDev.Log<string>(string.Format("[CustomMapManager::ApplyRoomMapOnJoin] Local map {0} is not the room map ", localMapId) + string.Format("({0}), unloading it...", roomMapId), null);
			CustomMapManager.pendingRoomMapAfterUnload = roomMapId;
			CustomMapManager.pendingRoomMapAfterUnloadLoads = true;
			if (CustomMapManager.UnloadMap(false))
			{
				return;
			}
			CustomMapManager.pendingRoomMapAfterUnload = 0L;
			CustomMapManager.pendingRoomMapAfterUnloadLoads = false;
			if (roomMapId > 0L)
			{
				CustomMapManager.SetAndLoadRoomMap(roomMapId);
			}
		}

		public static void ApplyRoomMapFromRemote(long roomMapId)
		{
			if (!CustomMapManager.hasInstance || roomMapId <= 0L)
			{
				return;
			}
			if (CustomMapManager.unloadInProgress)
			{
				CustomMapManager.pendingRoomMapAfterUnload = roomMapId;
				CustomMapManager.pendingRoomMapAfterUnloadLoads = false;
				return;
			}
			ModId localMapId = CustomMapManager.GetLocalMapId();
			if (localMapId.IsValid() && localMapId != roomMapId && !CustomMapManager.IsFeaturedMapLocked())
			{
				GTDev.Log<string>(string.Format("[CustomMapManager::ApplyRoomMapFromRemote] Local map {0} is not the new room ", localMapId) + string.Format("map ({0}), unloading it...", roomMapId), null);
				CustomMapManager.pendingRoomMapAfterUnload = roomMapId;
				CustomMapManager.pendingRoomMapAfterUnloadLoads = false;
				if (CustomMapManager.UnloadMap(false))
				{
					return;
				}
				CustomMapManager.pendingRoomMapAfterUnload = 0L;
			}
			CustomMapManager.SetRoomMap(roomMapId);
		}

		private static void SetAndLoadRoomMap(long roomMapId)
		{
			GTDev.Log<string>(string.Format("[CustomMapManager::SetAndLoadRoomMap] Loading room map {0} in place of the unloaded map.", roomMapId), null);
			CustomMapManager.SetRoomMap(roomMapId);
			CustomMapManager.ApproveAndLoadRoomMap();
		}

		private static ModId GetLocalMapId()
		{
			if (CustomMapLoader.IsMapLoaded())
			{
				return CustomMapLoader.LoadedMapModId;
			}
			if (CustomMapManager.loadInProgress)
			{
				return CustomMapManager.loadingMapId;
			}
			if (CustomMapLoader.IsLoading())
			{
				return new ModId(CustomMapLoader.GetLoadingMapModId());
			}
			return ModId.Null;
		}

		public static async Task LoadMap(ModId modId, GTMapLoadSource loadSource = GTMapLoadSource.none, GTMapLoadOrigin loadOrigin = default(GTMapLoadOrigin))
		{
			if (CustomMapManager.hasInstance && !CustomMapManager.loadInProgress)
			{
				if (CustomMapManager.IsFeaturedMapLocked() && modId != CustomMapManager.FeaturedLockedMapId)
				{
					GTDev.LogWarning<string>(string.Format("[CustomMapManager::LoadMap] Blocked map change to {0} - Featured lobby ", modId) + string.Format("is locked to {0}.", CustomMapManager.FeaturedLockedMapId), null);
				}
				else
				{
					if (CustomMapManager.abortModLoadIds.Contains(modId))
					{
						CustomMapManager.abortModLoadIds.Remove(modId);
					}
					if (!CustomMapLoader.IsMapLoaded(modId))
					{
						CustomMapManager.loadInProgress = true;
						CustomMapManager.loadingMapId = modId;
						CustomMapManager.pendingMapLoadSource = loadSource;
						GorillaTelemetry.PostCustomMapLoadEvent(modId._id, loadSource, loadOrigin);
						CustomMapManager.lastSelectedMapModId = modId;
						CustomMapManager.lastSelectedMapApproved = true;
						if (loadSource == GTMapLoadSource.dev_terminal)
						{
							CustomMapManager.lastSelectedMapIsDev = true;
						}
						else if (loadSource != GTMapLoadSource.room_reload)
						{
							CustomMapManager.lastSelectedMapIsDev = false;
						}
						CustomMapManager.waitingForModDownload = false;
						CustomMapManager.waitingForModInstall = false;
						CustomMapManager.waitingForModInstallId = ModId.Null;
						CustomMapManager.ResetModFileProgressTracking();
						CustomMapManager.BroadcastMapLoadProgress(MapLoadStatus.Loading, 0, "PREPARING MAP");
						Error error = Error.None;
						ValueTuple<Error, Mod> valueTuple = await ModIOManager.GetMod(modId, false, null);
						error = valueTuple.Item1;
						Mod item = valueTuple.Item2;
						if (error)
						{
							Debug.LogError("[CustomMapManager::LoadMap] Failed to get details for Mod with modID " + modId.ToString() + ", error: " + error.GetMessage());
							CustomMapManager.HandleMapLoadFailed("FAILED TO GET MAP DETAILS: " + error.GetMessage());
						}
						else if (item.Creator == null)
						{
							CustomMapManager.loadInProgress = false;
							CustomMapManager.loadingMapId = ModId.Null;
						}
						else if (UGCPermissionManager.FeaturedMapsOnly && !ModIOManager.IsFeaturedMap(item))
						{
							GTDev.Log<string>("[CustomMapManager::LoadMap] Blocked loading non-featured map " + modId.ToString() + " ", null);
							CustomMapManager.HandleMapLoadFailed("THIS MAP IS NOT AVAILABLE FOR YOUR ACCOUNT");
						}
						else if (CustomMapManager.abortModLoadIds.Contains(modId))
						{
							GTDev.Log<string>("[CustomMapManager::LoadMap] Aborting load...", null);
							CustomMapManager.abortModLoadIds.Remove(modId);
						}
						else if (item.File != null)
						{
							switch (item.File.State)
							{
							case ModFileState.None:
							case ModFileState.Queued:
							{
								GTDev.Log<string>(string.Format("[CustomMapManager::LoadMap] Downloading mod {0}...", modId), null);
								CustomMapManager.waitingForModDownload = true;
								CustomMapManager.waitingForModInstall = true;
								CustomMapManager.waitingForModInstallId = item.Id;
								CustomMapManager.BroadcastMapLoadProgress(MapLoadStatus.Downloading, 0, "WAITING FOR DOWNLOAD");
								bool flag = await ModIOManager.DownloadMod(modId, null);
								if (CustomMapManager.abortModLoadIds.Contains(modId))
								{
									GTDev.Log<string>("[CustomMapManager::LoadMap] Aborting load...", null);
									CustomMapManager.abortModLoadIds.Remove(modId);
								}
								else if (!flag)
								{
									CustomMapManager.HandleMapLoadFailed("FAILED TO START MAP DOWNLOAD");
								}
								break;
							}
							case ModFileState.Downloading:
							case ModFileState.Updating:
								CustomMapManager.waitingForModDownload = true;
								CustomMapManager.waitingForModInstall = true;
								CustomMapManager.waitingForModInstallId = modId;
								CustomMapManager.BroadcastModFileState(item);
								break;
							case ModFileState.Downloaded:
							case ModFileState.Installing:
								CustomMapManager.waitingForModInstall = true;
								CustomMapManager.waitingForModInstallId = modId;
								CustomMapManager.BroadcastModFileState(item);
								break;
							case ModFileState.Installed:
								CustomMapManager.instance.LoadInstalledMap(item);
								break;
							case ModFileState.Uninstalling:
							case ModFileState.FileOperationFailed:
								Debug.LogError("[CustomMapManager::LoadMap] Failed to load map with modID " + modId.ToString() + ", error: " + item.File.State.ToString());
								CustomMapManager.HandleMapLoadFailed("FAILED TO LOAD MAP: " + item.File.State.ToString());
								break;
							}
						}
					}
				}
			}
		}

		private async Task LoadInstalledMap(Mod installedMod)
		{
			CustomMapManager.waitingForModInstall = false;
			CustomMapManager.waitingForModInstallId = ModId.Null;
			CustomMapTelemetry.SetLoadingMapInfo(installedMod, CustomMapManager.pendingMapLoadSource);
			if (installedMod.File.State != ModFileState.Installed)
			{
				Debug.LogError("[CustomMapManager::LoadInstalledMap] Requested map is not installed!");
				CustomMapManager.HandleMapLoadFailed("MAP IS NOT INSTALLED");
			}
			else
			{
				if (ModIOManager.ValidateInstalledMod(installedMod) && !string.IsNullOrEmpty(installedMod.File.InstallLocation))
				{
					try
					{
						FileInfo[] files = new DirectoryInfo(installedMod.File.InstallLocation).GetFiles("package.json");
						if (files.Length == 0)
						{
							Debug.LogError(string.Concat(new string[]
							{
								"[CustomMapManager::LoadInstalledMap] Directory (",
								installedMod.File.InstallLocation,
								") for mod ",
								installedMod.Name,
								" does not contain a package.json file!"
							}));
							CustomMapManager.HandleMapLoadFailed("COULD NOT FIND PACKAGE.JSON IN MAP FILES");
							return;
						}
						GTDev.Log<string>("[CustomMapManager::LoadInstalledMap] Loading map file: " + files[0].FullName, null);
						CustomMapLoader.LoadMap(installedMod.Id, files[0].FullName);
						goto IL_0240;
					}
					catch (Exception ex)
					{
						Debug.LogError(string.Format("[CustomMapManager::LoadInstalledMap] Failed to load installed map: {0}", ex));
						CustomMapManager.HandleMapLoadFailed(string.Format("FAILED TO LOAD: {0}", ex));
						goto IL_0240;
					}
				}
				CustomMapManager.waitingForModDownload = true;
				CustomMapManager.waitingForModInstall = true;
				CustomMapManager.waitingForModInstallId = installedMod.Id;
				CustomMapManager.ResetModFileProgressTracking();
				CustomMapManager.BroadcastMapLoadProgress(MapLoadStatus.Downloading, 0, "WAITING FOR DOWNLOAD");
				bool flag = await ModIOManager.DownloadMod(installedMod.Id, null);
				if (CustomMapManager.abortModLoadIds.Contains(installedMod.Id))
				{
					GTDev.Log<string>("[CustomMapManager::LoadInstalledMap] Aborting load...", null);
					CustomMapManager.abortModLoadIds.Remove(installedMod.Id);
				}
				else if (!flag)
				{
					CustomMapManager.HandleMapLoadFailed("FAILED TO START MAP DOWNLOAD");
				}
				IL_0240:;
			}
		}

		private static void OnMapLoadProgress(MapLoadStatus loadStatus, int progress, string message)
		{
			if (loadStatus != CustomMapManager.lastLoggedLoadStatus || message != CustomMapManager.lastLoggedLoadMessage)
			{
				CustomMapManager.lastLoggedLoadStatus = loadStatus;
				CustomMapManager.lastLoggedLoadMessage = message;
			}
			CustomMapManager.BroadcastMapLoadProgress(loadStatus, progress, message);
		}

		private static void BroadcastMapLoadProgress(MapLoadStatus loadStatus, int progress, string message)
		{
			CustomMapManager.currentLoadStatus = loadStatus;
			CustomMapManager.currentLoadProgress = progress;
			CustomMapManager.currentLoadMessage = message ?? "";
			CustomMapManager.OnMapLoadStatusChanged.Invoke(loadStatus, progress, message);
		}

		private static void OnMapLoadFinished(bool success)
		{
			CustomMapManager.loadInProgress = false;
			CustomMapManager.loadingMapId = ModId.Null;
			CustomMapManager.waitingForModDownload = false;
			CustomMapManager.waitingForModInstall = false;
			CustomMapManager.waitingForModInstallId = ModId.Null;
			CustomMapManager.currentLoadStatus = MapLoadStatus.None;
			CustomMapManager.currentLoadProgress = 0;
			if (success)
			{
				CustomMapManager.currentLoadMessage = "";
			}
			CustomMapManager.ResetModFileProgressTracking();
			if (success)
			{
				CustomMapTelemetry.OnMapLoadCompleted();
				CustomMapLoader.OpenDoorToMap();
				if (!CustomMapLoader.GetLuauGamemodeScript().IsNullOrEmpty())
				{
					CustomGameMode.LuaScript = CustomMapLoader.GetLuauGamemodeScript();
					if (CustomGameMode.LuaScript != "" && CustomGameMode.GameModeInitialized && CustomGameMode.gameScriptRunner == null)
					{
						CustomGameMode.LuaStart();
					}
				}
			}
			CustomMapManager.OnMapLoadComplete.Invoke(success);
		}

		private static void HandleMapLoadFailed(string message = null)
		{
			CustomMapManager.loadInProgress = false;
			CustomMapManager.loadingMapId = ModId.Null;
			CustomMapManager.waitingForModInstall = false;
			CustomMapManager.waitingForModInstallId = ModId.Null;
			CustomMapManager.pendingMapLoadSource = GTMapLoadSource.none;
			CustomMapTelemetry.ClearLoadingMapInfo();
			CustomMapManager.ResetModFileProgressTracking();
			CustomMapManager.BroadcastMapLoadProgress(MapLoadStatus.Error, 0, message ?? "UNKNOWN ERROR");
			CustomMapManager.OnMapLoadComplete.Invoke(false);
		}

		public static bool IsUnloading()
		{
			return CustomMapManager.unloadInProgress;
		}

		public static bool IsLoading()
		{
			return CustomMapManager.IsLoading(ModId.Null);
		}

		public static bool IsLoading(ModId modId)
		{
			if (!modId.IsValid())
			{
				return CustomMapManager.loadInProgress || CustomMapLoader.IsLoading();
			}
			return CustomMapManager.loadInProgress && CustomMapManager.loadingMapId == modId;
		}

		public static ModId GetRoomMapId()
		{
			if (NetworkSystem.Instance.InRoom)
			{
				if (CustomMapManager.currentRoomMapModId == ModId.Null && NetworkSystem.Instance.IsMasterClient && CustomMapLoader.IsMapLoaded())
				{
					CustomMapManager.currentRoomMapModId = new ModId(CustomMapLoader.LoadedMapModId);
				}
				return CustomMapManager.currentRoomMapModId;
			}
			if (CustomMapManager.IsLoading())
			{
				return CustomMapManager.loadingMapId;
			}
			if (CustomMapLoader.IsMapLoaded())
			{
				return new ModId(CustomMapLoader.LoadedMapModId);
			}
			return ModId.Null;
		}

		public static void SetRoomMap(long modId)
		{
			if (!CustomMapManager.hasInstance || modId == CustomMapManager.currentRoomMapModId._id)
			{
				return;
			}
			if (CustomMapManager.IsFeaturedMapLocked() && modId != CustomMapManager.FeaturedLockedMapId._id)
			{
				GTDev.LogWarning<string>(string.Format("[CustomMapManager::SetRoomMap] Blocked room-map change to {0} - Featured ", modId) + string.Format("lobby is locked to {0}.", CustomMapManager.FeaturedLockedMapId), null);
				return;
			}
			CustomMapManager.currentRoomMapModId = new ModId(modId);
			CustomMapManager.currentRoomMapApproved = false;
			if (CustomMapManager.currentRoomMapModId != CustomMapManager.lastSelectedMapModId)
			{
				CustomMapManager.lastSelectedMapModId = CustomMapManager.currentRoomMapModId;
				CustomMapManager.lastSelectedMapApproved = false;
			}
			CustomMapManager.OnRoomMapChanged.Invoke(CustomMapManager.currentRoomMapModId);
		}

		public static void ClearRoomMap()
		{
			if (!CustomMapManager.hasInstance || CustomMapManager.currentRoomMapModId.Equals(ModId.Null))
			{
				return;
			}
			if (CustomMapManager.IsFeaturedMapLocked())
			{
				return;
			}
			CustomMapManager.currentRoomMapModId = ModId.Null;
			CustomMapManager.currentRoomMapApproved = false;
			CustomMapManager.OnRoomMapChanged.Invoke(ModId.Null);
		}

		public static bool CanLoadRoomMap()
		{
			return CustomMapManager.currentRoomMapModId != ModId.Null;
		}

		public static void ApproveAndLoadRoomMap()
		{
			CustomMapManager.currentRoomMapApproved = true;
			CMSSerializer.ResetSyncedMapObjects();
			CustomMapManager.LoadMap(CustomMapManager.currentRoomMapModId, GTMapLoadSource.room_sync, default(GTMapLoadOrigin));
		}

		public static void RequestEnableTeleportHUD(bool enteringVirtualStump)
		{
			if (CustomMapManager.hasInstance)
			{
				CustomMapManager.instance.EnableTeleportHUD(enteringVirtualStump);
			}
		}

		private void EnableTeleportHUD(bool enteringVirtualStump)
		{
			if (CustomMapManager.teleportingHUD != null)
			{
				CustomMapManager.teleportingHUD.gameObject.SetActive(true);
				CustomMapManager.teleportingHUD.Initialize(enteringVirtualStump);
				return;
			}
			if (this.teleportingHUDPrefab != null)
			{
				Camera main = Camera.main;
				if (main != null)
				{
					GameObject gameObject = Object.Instantiate<GameObject>(this.teleportingHUDPrefab, main.transform);
					if (gameObject != null)
					{
						CustomMapManager.teleportingHUD = gameObject.GetComponent<VirtualStumpTeleportingHUD>();
						if (CustomMapManager.teleportingHUD != null)
						{
							CustomMapManager.teleportingHUD.Initialize(enteringVirtualStump);
						}
					}
				}
			}
		}

		public static void DisableTeleportHUD()
		{
			if (CustomMapManager.teleportingHUD != null)
			{
				CustomMapManager.teleportingHUD.gameObject.SetActive(false);
			}
		}

		public static void LoadZoneTriggered(int[] scenesToLoad, int[] scenesToUnload)
		{
			CustomMapLoader.LoadZoneTriggered(scenesToLoad, scenesToUnload, new Action<string>(CustomMapManager.OnSceneLoaded), new Action<string>(CustomMapManager.OnSceneUnloaded));
		}

		private static void OnSceneLoaded(string sceneName)
		{
			CMSSerializer.ProcessSceneLoad(sceneName);
			CustomMapManager.ProcessZoneShaderSettings(sceneName);
		}

		private static void OnSceneUnloaded(string sceneName)
		{
			CMSSerializer.UnregisterTriggers(sceneName);
			for (int i = CustomMapManager.allCustomMapZoneShaderSettings.Count - 1; i >= 0; i--)
			{
				if (CustomMapManager.allCustomMapZoneShaderSettings[i].IsNull())
				{
					CustomMapManager.allCustomMapZoneShaderSettings.RemoveAt(i);
				}
			}
		}

		private static void OnSceneTriggerHistoryProcessed(string sceneName)
		{
			CapsuleCollider bodyCollider = GTPlayer.Instance.bodyCollider;
			SphereCollider headCollider = GTPlayer.Instance.headCollider;
			Vector3 vector = bodyCollider.transform.TransformPoint(bodyCollider.center);
			float num = Mathf.Max(bodyCollider.height, bodyCollider.radius) * GTPlayer.Instance.scale;
			Collider[] array = new Collider[100];
			Physics.OverlapSphereNonAlloc(vector, num, array);
			foreach (Collider collider in array)
			{
				if (collider != null && collider.gameObject.scene.name.Equals(sceneName))
				{
					CMSTrigger[] components = collider.gameObject.GetComponents<CMSTrigger>();
					for (int j = 0; j < components.Length; j++)
					{
						if (components[j] != null)
						{
							components[j].OnTriggerEnter(bodyCollider);
							components[j].OnTriggerEnter(headCollider);
						}
					}
					CMSLoadingZone[] components2 = collider.gameObject.GetComponents<CMSLoadingZone>();
					for (int k = 0; k < components2.Length; k++)
					{
						if (components2[k] != null)
						{
							components2[k].OnTriggerEnter(bodyCollider);
						}
					}
					CMSZoneShaderSettingsTrigger[] components3 = collider.gameObject.GetComponents<CMSZoneShaderSettingsTrigger>();
					for (int l = 0; l < components3.Length; l++)
					{
						if (components3[l] != null)
						{
							components3[l].OnTriggerEnter(bodyCollider);
						}
					}
					HoverboardAreaTrigger[] components4 = collider.gameObject.GetComponents<HoverboardAreaTrigger>();
					for (int m = 0; m < components4.Length; m++)
					{
						if (components4[m] != null)
						{
							components4[m].OnTriggerEnter(headCollider);
						}
					}
					WaterVolume[] components5 = collider.gameObject.GetComponents<WaterVolume>();
					for (int n = 0; n < components5.Length; n++)
					{
						if (components5[n] != null)
						{
							components5[n].OnTriggerEnter(bodyCollider);
							components5[n].OnTriggerEnter(headCollider);
						}
					}
				}
			}
		}

		public static void SetDefaultZoneShaderSettings(ZoneShaderSettings defaultCustomMapShaderSettings, CMSZoneShaderSettings.CMSZoneShaderProperties defaultZoneShaderProperties)
		{
			if (CustomMapManager.hasInstance)
			{
				CustomMapManager.instance.customMapDefaultZoneShaderSettings.CopySettings(defaultCustomMapShaderSettings, true);
				CustomMapManager.loadedCustomMapDefaultZoneShaderSettings = defaultCustomMapShaderSettings;
				CustomMapManager.customMapDefaultZoneShaderProperties = defaultZoneShaderProperties;
				CustomMapManager.customMapDefaultZoneShaderSettingsInitialized = true;
			}
		}

		private static void ProcessZoneShaderSettings(string loadedSceneName)
		{
			if (CustomMapManager.hasInstance && CustomMapManager.customMapDefaultZoneShaderSettingsInitialized && CustomMapManager.customMapDefaultZoneShaderProperties.isInitialized)
			{
				for (int i = 0; i < CustomMapManager.allCustomMapZoneShaderSettings.Count; i++)
				{
					if (CustomMapManager.allCustomMapZoneShaderSettings[i].IsNotNull() && CustomMapManager.allCustomMapZoneShaderSettings[i] != CustomMapManager.loadedCustomMapDefaultZoneShaderSettings && CustomMapManager.allCustomMapZoneShaderSettings[i].gameObject.scene.name.Equals(loadedSceneName))
					{
						CustomMapManager.allCustomMapZoneShaderSettings[i].ReplaceDefaultValues(CustomMapManager.customMapDefaultZoneShaderProperties, true);
					}
				}
				return;
			}
			if (CustomMapManager.hasInstance && CustomMapManager.instance.virtualStumpZoneShaderSettings.IsNotNull())
			{
				for (int j = 0; j < CustomMapManager.allCustomMapZoneShaderSettings.Count; j++)
				{
					if (CustomMapManager.allCustomMapZoneShaderSettings[j].IsNotNull() && CustomMapManager.allCustomMapZoneShaderSettings[j].gameObject.scene.name.Equals(loadedSceneName))
					{
						CustomMapManager.allCustomMapZoneShaderSettings[j].ReplaceDefaultValues(CustomMapManager.instance.virtualStumpZoneShaderSettings, true);
					}
				}
			}
		}

		public static void AddZoneShaderSettings(ZoneShaderSettings zoneShaderSettings)
		{
			CustomMapManager.allCustomMapZoneShaderSettings.AddIfNew(zoneShaderSettings);
		}

		public static void ActivateDefaultZoneShaderSettings()
		{
			if (CustomMapManager.hasInstance && CustomMapManager.customMapDefaultZoneShaderSettingsInitialized)
			{
				CustomMapManager.instance.customMapDefaultZoneShaderSettings.BecomeActiveInstance(true);
				return;
			}
			if (CustomMapManager.hasInstance)
			{
				CustomMapManager.instance.virtualStumpZoneShaderSettings.BecomeActiveInstance(true);
			}
		}

		public static void ReturnToVirtualStump()
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			if (!GorillaComputer.instance.IsPlayerInVirtualStump())
			{
				return;
			}
			if (CustomMapManager.instance.returnToVirtualStumpTeleportLocation.IsNotNull())
			{
				GTPlayer gtplayer = GTPlayer.Instance;
				if (gtplayer != null)
				{
					CustomMapLoader.ResetToInitialZone(new Action<string>(CustomMapManager.OnSceneLoaded), new Action<string>(CustomMapManager.OnSceneUnloaded));
					gtplayer.TeleportTo(CustomMapManager.instance.returnToVirtualStumpTeleportLocation, true, false);
				}
			}
		}

		public static void ReturnToBrowseRoom()
		{
			if (!CustomMapManager.hasInstance)
			{
				return;
			}
			if (!CustomMapManager.IsPlayerInVStump())
			{
				return;
			}
			if (CustomMapManager.exitVirtualStumpPending)
			{
				return;
			}
			Transform transform;
			if (!CustomMapManager.instance.returnToBrowseRoomTeleportLocation.TryResolve<Transform>(out transform) || transform.IsNull())
			{
				GTDev.LogError<string>("[CustomMapManager::ReturnToBrowseRoom] Return To Browse Room Teleport Location is unset or did not resolve (is the City scene loaded?); returning to the VStump instead.", null);
				CustomMapManager.ReturnToVirtualStump();
				return;
			}
			GTPlayer gtplayer = GTPlayer.Instance;
			if (gtplayer == null)
			{
				return;
			}
			gtplayer.TeleportTo(transform, true, false);
			ZoneManagement.SetActiveZone(CustomMapManager.instance.browseRoomZone);
			CustomMapManager.ExitVHallway();
		}

		public static bool WantsHoldingHandsDisabled()
		{
			if (GorillaComputer.instance.IsPlayerInVirtualStump())
			{
				if (!CustomMapLoader.IsMapLoaded())
				{
					return true;
				}
				if (CustomMapLoader.LoadedMapWantsHoldingHandsDisabled())
				{
					return true;
				}
			}
			return false;
		}

		[OnEnterPlay_SetNull]
		private static volatile CustomMapManager instance;

		[OnEnterPlay_Set(false)]
		private static bool hasInstance = false;

		[SerializeField]
		private Transform returnToVirtualStumpTeleportLocation;

		[Tooltip("Where a custom map's eject button drops the player: the Destinations browse room off the atrium. It has to be an XSceneRef")]
		[SerializeField]
		private XSceneRef returnToBrowseRoomTeleportLocation;

		[SerializeField]
		private GTZone browseRoomZone = GTZone.mall;

		[SerializeField]
		private List<Transform> virtualStumpTeleportLocations;

		[SerializeField]
		private GameObject[] rootObjectsToDeactivateAfterTeleport;

		[Tooltip("Objects SetActive(false) from entering a Featured hallway (A/B) until exit, and SetActive(true) when entering the Custom hallway.")]
		[SerializeField]
		private List<GameObject> featuredMapDisabledObjects;

		[SerializeField]
		private GorillaFriendCollider virtualStumpPlayerDetector;

		[SerializeField]
		private GorillaFriendCollider vhallwayPlayerDetector;

		[SerializeField]
		private ZoneShaderSettings virtualStumpZoneShaderSettings;

		[SerializeField]
		private GhostReactorManager ghostReactorManager;

		[SerializeField]
		private GRReviveStation defaultReviveStation;

		[SerializeField]
		private ZoneShaderSettings customMapDefaultZoneShaderSettings;

		[SerializeField]
		private GameObject teleportingHUDPrefab;

		[SerializeField]
		private AudioSource localTeleportSFXSource;

		[SerializeField]
		private VirtualStumpTeleporter defaultTeleporter;

		[SerializeField]
		private float maxPostTeleportRoomProcessingTime = 15f;

		private static VirtualStumpTeleporter lastUsedTeleporter;

		private static string preVStumpGamemode = "";

		private static bool activateSkipTeleport;

		private static bool activateDeferZoneToNode;

		private static bool activateHasAutoLoadOverride;

		private static ModId activateAutoLoadModIdOverride = ModId.Null;

		private static bool activateIsActive;

		private static VirtualStumpActivateMode activateCurrentMode;

		private static VirtualStumpActivateMode pendingActivateMode = VirtualStumpActivateMode.Custom;

		private const int CuratedMapResolveTimeoutMs = 15000;

		private static Task<ModId> pendingFeaturedMapFetch;

		private static ModId pendingFeaturedMapId = ModId.Null;

		private static ModId pendingRoomChangeReloadModId = ModId.Null;

		private static bool customMapDefaultZoneShaderSettingsInitialized;

		private static ZoneShaderSettings loadedCustomMapDefaultZoneShaderSettings;

		private static CMSZoneShaderSettings.CMSZoneShaderProperties customMapDefaultZoneShaderProperties;

		private static readonly List<ZoneShaderSettings> allCustomMapZoneShaderSettings = new List<ZoneShaderSettings>();

		private static bool loadInProgress = false;

		private static ModId loadingMapId = ModId.Null;

		private static GTMapLoadSource pendingMapLoadSource = GTMapLoadSource.none;

		private static bool unloadInProgress = false;

		private static ModId unloadingMapId = ModId.Null;

		private static List<ModId> abortModLoadIds = new List<ModId>();

		private static bool waitingForModDownload = false;

		private static bool waitingForModInstall = false;

		private static ModId waitingForModInstallId = ModId.Null;

		private static MapLoadStatus currentLoadStatus = MapLoadStatus.None;

		private static int currentLoadProgress = 0;

		private static string currentLoadMessage = "";

		private static MapLoadStatus lastBroadcastFileStatus = MapLoadStatus.None;

		private static int lastBroadcastFilePercent = -1;

		private static ModId trackedDownloadMapId = ModId.Null;

		private static bool preTeleportInPrivateRoom = false;

		private static string pendingNewPrivateRoomName = "";

		private static int pendingPrivateRoomRegionIndex = -1;

		private static Action<bool> currentTeleportCallback;

		private static bool waitingForLoginDisconnect = false;

		private static bool waitingForDisconnect = false;

		private static bool waitingForRoomJoin = false;

		private static bool shouldRetryJoin = false;

		private static bool exitVirtualStumpPending = false;

		private static ModId currentRoomMapModId = ModId.Null;

		private static long pendingRoomMapAfterUnload;

		private static bool pendingRoomMapAfterUnloadLoads;

		private static bool currentRoomMapApproved = false;

		private static ModId lastSelectedMapModId = ModId.Null;

		private static bool lastSelectedMapApproved = false;

		private static bool lastSelectedMapIsDev = false;

		private static VirtualStumpTeleportingHUD teleportingHUD;

		private static Coroutine delayedEndTeleportCoroutine;

		private static Coroutine delayedJoinCoroutine;

		private static Coroutine delayedTryAutoLoadCoroutine;

		public static UnityEvent<ModId> OnRoomMapChanged = new UnityEvent<ModId>();

		public static UnityEvent<MapLoadStatus, int, string> OnMapLoadStatusChanged = new UnityEvent<MapLoadStatus, int, string>();

		public static UnityEvent<bool> OnMapLoadComplete = new UnityEvent<bool>();

		public static UnityEvent OnMapUnloadComplete = new UnityEvent();

		public static UnityEvent OnMapEntered = new UnityEvent();

		public static UnityEvent<ModId> OnFeaturedMapChanged = new UnityEvent<ModId>();

		private const ModChangeType ModFileProgressChanges = ModChangeType.DownloadProgress | ModChangeType.FileState;

		private const string PreparingMessage = "PREPARING MAP";

		private const string DownloadQueuedMessage = "WAITING FOR DOWNLOAD";

		private const string DownloadingMessage = "DOWNLOADING MAP FILES";

		private const string InstallQueuedMessage = "WAITING TO INSTALL";

		private const string InstallingMessage = "INSTALLING MAP FILES";

		public const string PlayersInMapMessage = "ALL PLAYERS MUST BE IN THE TENT BEFORE UNLOADING THE MAP.";

		private const float MaxCuratedPrefetchWaitSeconds = 600f;

		private const int CuratedPrefetchPollIntervalMs = 2000;

		[OnEnterPlay_Clear]
		private static readonly List<ModId> curatedPrefetchQueue = new List<ModId>();

		[OnEnterPlay_Set(false)]
		private static bool curatedPrefetchRunning;

		private static bool inVStumpOrVHallway;

		private static MapLoadStatus lastLoggedLoadStatus;

		private static string lastLoggedLoadMessage;
	}
}
