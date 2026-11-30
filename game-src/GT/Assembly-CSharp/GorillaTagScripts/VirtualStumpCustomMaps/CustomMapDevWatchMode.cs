using System;
using GorillaLocomotion;
using Modio.Mods;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.VirtualStumpCustomMaps
{
	public static class CustomMapDevWatchMode
	{
		public static bool IsWatching
		{
			get
			{
				return CustomMapDevWatchMode.watchedMapId != ModId.Null;
			}
		}

		public static ModId WatchedMapId
		{
			get
			{
				return CustomMapDevWatchMode.watchedMapId;
			}
		}

		public static bool ReturnToPosition
		{
			get
			{
				return CustomMapDevWatchMode.returnToPosition;
			}
		}

		public static bool IsWatchingMap(ModId modId)
		{
			return CustomMapDevWatchMode.IsWatching && CustomMapDevWatchMode.watchedMapId == modId;
		}

		public static void StartWatching(ModId modId)
		{
			if (modId == ModId.Null || CustomMapDevWatchMode.watchedMapId == modId)
			{
				return;
			}
			CustomMapDevWatchMode.AddListeners();
			CustomMapDevWatchMode.StopWatching();
			CustomMapDevWatchMode.watchedMapId = modId;
			GTDev.Log<string>(string.Format("[CustomMapDevWatchMode::StartWatching] Watching map {0} ", modId) + string.Format("(return to position: {0})", CustomMapDevWatchMode.returnToPosition), null);
			UnityEvent<ModId> onWatchStarted = CustomMapDevWatchMode.OnWatchStarted;
			if (onWatchStarted == null)
			{
				return;
			}
			onWatchStarted.Invoke(modId);
		}

		public static void StopWatching()
		{
			if (!CustomMapDevWatchMode.IsWatching)
			{
				return;
			}
			ModId modId = CustomMapDevWatchMode.watchedMapId;
			CustomMapDevWatchMode.watchedMapId = ModId.Null;
			CustomMapDevWatchMode.hasSavedPosition = false;
			GTDev.Log<string>(string.Format("[CustomMapDevWatchMode::StopWatching] Stopped watching map {0}", modId), null);
			UnityEvent<ModId> onWatchStopped = CustomMapDevWatchMode.OnWatchStopped;
			if (onWatchStopped == null)
			{
				return;
			}
			onWatchStopped.Invoke(modId);
		}

		public static void SetReturnToPosition(bool enabled)
		{
			if (CustomMapDevWatchMode.returnToPosition == enabled)
			{
				return;
			}
			CustomMapDevWatchMode.returnToPosition = enabled;
			if (!enabled)
			{
				CustomMapDevWatchMode.hasSavedPosition = false;
			}
			UnityEvent<bool> onReturnToPositionChanged = CustomMapDevWatchMode.OnReturnToPositionChanged;
			if (onReturnToPositionChanged == null)
			{
				return;
			}
			onReturnToPositionChanged.Invoke(enabled);
		}

		public static void CapturePlayerPosition(bool enabled)
		{
			CustomMapDevWatchMode.hasSavedPosition = false;
			if (!enabled)
			{
				return;
			}
			GTPlayer instance = GTPlayer.Instance;
			if (instance == null)
			{
				return;
			}
			CustomMapDevWatchMode.savedPlayerPosition = instance.transform.position;
			CustomMapDevWatchMode.savedPlayerRotation = instance.transform.rotation;
			CustomMapDevWatchMode.hasSavedPosition = true;
		}

		public static bool RestorePlayerPosition(bool enabled)
		{
			if (!CustomMapDevWatchMode.hasSavedPosition || !enabled)
			{
				CustomMapDevWatchMode.hasSavedPosition = false;
				return false;
			}
			CustomMapDevWatchMode.hasSavedPosition = false;
			GTPlayer instance = GTPlayer.Instance;
			if (instance == null)
			{
				return false;
			}
			instance.TeleportTo(CustomMapDevWatchMode.savedPlayerPosition, CustomMapDevWatchMode.savedPlayerRotation, false, false);
			return true;
		}

		public static void ClearSavedPosition()
		{
			CustomMapDevWatchMode.hasSavedPosition = false;
		}

		private static void AddListeners()
		{
			if (CustomMapDevWatchMode.listenersAdded)
			{
				return;
			}
			CustomMapDevWatchMode.listenersAdded = true;
			ModIOManager.OnModIOLoggedOut.AddListener(new UnityAction(CustomMapDevWatchMode.StopWatching));
		}

		[OnEnterPlay_Run]
		private static void ResetWatchedMap()
		{
			CustomMapDevWatchMode.watchedMapId = ModId.Null;
		}

		private static ModId watchedMapId = ModId.Null;

		[OnEnterPlay_Set(true)]
		private static bool returnToPosition = true;

		[OnEnterPlay_Set(false)]
		private static bool listenersAdded;

		private static Vector3 savedPlayerPosition;

		private static Quaternion savedPlayerRotation;

		[OnEnterPlay_Set(false)]
		private static bool hasSavedPosition;

		[OnEnterPlay_SetNew]
		public static UnityEvent<ModId> OnWatchStarted = new UnityEvent<ModId>();

		[OnEnterPlay_SetNew]
		public static UnityEvent<ModId> OnWatchStopped = new UnityEvent<ModId>();

		[OnEnterPlay_SetNew]
		public static UnityEvent<bool> OnReturnToPositionChanged = new UnityEvent<bool>();
	}
}
