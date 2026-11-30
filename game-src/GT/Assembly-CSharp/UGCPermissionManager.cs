using System;
using GorillaNetworking;
using KID.Model;
using UnityEngine;

[AddComponentMenu("GorillaTag/KID/UGC Permission Manager")]
internal class UGCPermissionManager : MonoBehaviour
{
	public static void UsePlayFabSafety()
	{
		UGCPermissionManager.permissions = new UGCPermissionManager.PlayFabPermissions(new Action<UGCAccessLevel>(UGCPermissionManager.SetAccessLevel));
		UGCPermissionManager.permissions.Initialize();
	}

	public static void UseKID()
	{
		UGCPermissionManager.permissions = new UGCPermissionManager.KIDPermissions(new Action<UGCAccessLevel>(UGCPermissionManager.SetAccessLevel));
		UGCPermissionManager.permissions.Initialize();
	}

	public static bool IsUGCDisabled
	{
		get
		{
			return UGCPermissionManager.accessLevel.GetValueOrDefault() != UGCAccessLevel.Full;
		}
	}

	public static bool FeaturedMapsOnly
	{
		get
		{
			return UGCPermissionManager.accessLevel.GetValueOrDefault() == UGCAccessLevel.FeaturedMapsOnly;
		}
	}

	public static bool HasNoMapAccess
	{
		get
		{
			return UGCPermissionManager.accessLevel.GetValueOrDefault() == UGCAccessLevel.Disabled;
		}
	}

	public static void CheckPermissions()
	{
		UGCPermissionManager.IUGCPermissions iugcpermissions = UGCPermissionManager.permissions;
		if (iugcpermissions == null)
		{
			return;
		}
		iugcpermissions.CheckPermissions();
	}

	public static void SubscribeToUGCEnabled(Action callback)
	{
		UGCPermissionManager.onUGCEnabled = (Action)Delegate.Combine(UGCPermissionManager.onUGCEnabled, callback);
	}

	public static void UnsubscribeFromUGCEnabled(Action callback)
	{
		UGCPermissionManager.onUGCEnabled = (Action)Delegate.Remove(UGCPermissionManager.onUGCEnabled, callback);
	}

	public static void SubscribeToUGCDisabled(Action callback)
	{
		UGCPermissionManager.onUGCDisabled = (Action)Delegate.Combine(UGCPermissionManager.onUGCDisabled, callback);
	}

	public static void UnsubscribeFromUGCDisabled(Action callback)
	{
		UGCPermissionManager.onUGCDisabled = (Action)Delegate.Remove(UGCPermissionManager.onUGCDisabled, callback);
	}

	public static void SubscribeToVirtualStumpEnabled(Action callback)
	{
		UGCPermissionManager.onVirtualStumpEnabled = (Action)Delegate.Combine(UGCPermissionManager.onVirtualStumpEnabled, callback);
	}

	public static void UnsubscribeFromVirtualStumpEnabled(Action callback)
	{
		UGCPermissionManager.onVirtualStumpEnabled = (Action)Delegate.Remove(UGCPermissionManager.onVirtualStumpEnabled, callback);
	}

	public static void SubscribeToVirtualStumpDisabled(Action callback)
	{
		UGCPermissionManager.onVirtualStumpDisabled = (Action)Delegate.Combine(UGCPermissionManager.onVirtualStumpDisabled, callback);
	}

	public static void UnsubscribeFromVirtualStumpDisabled(Action callback)
	{
		UGCPermissionManager.onVirtualStumpDisabled = (Action)Delegate.Remove(UGCPermissionManager.onVirtualStumpDisabled, callback);
	}

	private static void SetAccessLevel(UGCAccessLevel level)
	{
		UGCAccessLevel? ugcaccessLevel = UGCPermissionManager.accessLevel;
		if ((level == ugcaccessLevel.GetValueOrDefault()) & (ugcaccessLevel != null))
		{
			return;
		}
		bool flag = UGCPermissionManager.accessLevel != null;
		ugcaccessLevel = UGCPermissionManager.accessLevel;
		UGCAccessLevel ugcaccessLevel2 = UGCAccessLevel.Full;
		bool flag2 = (ugcaccessLevel.GetValueOrDefault() == ugcaccessLevel2) & (ugcaccessLevel != null);
		bool flag3;
		if (UGCPermissionManager.accessLevel != null)
		{
			ugcaccessLevel = UGCPermissionManager.accessLevel;
			ugcaccessLevel2 = UGCAccessLevel.Disabled;
			flag3 = !((ugcaccessLevel.GetValueOrDefault() == ugcaccessLevel2) & (ugcaccessLevel != null));
		}
		else
		{
			flag3 = false;
		}
		bool flag4 = flag3;
		UGCPermissionManager.accessLevel = new UGCAccessLevel?(level);
		bool flag5 = level == UGCAccessLevel.Full;
		bool flag6 = level > UGCAccessLevel.Disabled;
		if (!flag || flag2 != flag5)
		{
			if (flag5)
			{
				Action action = UGCPermissionManager.onUGCEnabled;
				if (action != null)
				{
					action();
				}
			}
			else
			{
				Action action2 = UGCPermissionManager.onUGCDisabled;
				if (action2 != null)
				{
					action2();
				}
			}
		}
		if (!flag || flag4 != flag6)
		{
			if (flag6)
			{
				Action action3 = UGCPermissionManager.onVirtualStumpEnabled;
				if (action3 == null)
				{
					return;
				}
				action3();
				return;
			}
			else
			{
				Action action4 = UGCPermissionManager.onVirtualStumpDisabled;
				if (action4 == null)
				{
					return;
				}
				action4();
			}
		}
	}

	[OnEnterPlay_SetNull]
	private static UGCPermissionManager.IUGCPermissions permissions;

	[OnEnterPlay_SetNull]
	private static Action onUGCEnabled;

	[OnEnterPlay_SetNull]
	private static Action onUGCDisabled;

	[OnEnterPlay_SetNull]
	private static Action onVirtualStumpEnabled;

	[OnEnterPlay_SetNull]
	private static Action onVirtualStumpDisabled;

	private static UGCAccessLevel? accessLevel;

	private interface IUGCPermissions
	{
		void Initialize();

		void CheckPermissions();
	}

	private class PlayFabPermissions : UGCPermissionManager.IUGCPermissions
	{
		public PlayFabPermissions(Action<UGCAccessLevel> setAccessLevel)
		{
			this.setAccessLevel = setAccessLevel;
		}

		public void Initialize()
		{
			bool safety = PlayFabAuthenticator.instance.GetSafety();
			Action<UGCAccessLevel> action = this.setAccessLevel;
			if (action == null)
			{
				return;
			}
			action(safety ? UGCAccessLevel.Disabled : UGCAccessLevel.Full);
		}

		public void CheckPermissions()
		{
		}

		private Action<UGCAccessLevel> setAccessLevel;
	}

	private class KIDPermissions : UGCPermissionManager.IUGCPermissions
	{
		public KIDPermissions(Action<UGCAccessLevel> setAccessLevel)
		{
			this.setAccessLevel = setAccessLevel;
		}

		private void SetAccessLevel(UGCAccessLevel level)
		{
			Action<UGCAccessLevel> action = this.setAccessLevel;
			if (action == null)
			{
				return;
			}
			action(level);
		}

		public void Initialize()
		{
			Debug.Log("[UGCPermissionManager][KID] Initializing with KID");
			this.CheckPermissions();
			KIDManager.RegisterSessionUpdatedCallback_UGC(new Action<bool, Permission.ManagedByEnum>(this.OnKIDSessionUpdate));
		}

		public void CheckPermissions()
		{
			Permission permissionDataByFeature = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Mods);
			bool item = KIDManager.CheckFeatureOptIn(EKIDFeatures.Mods, null).Item2;
			this.ProcessPermissionKID(item, permissionDataByFeature.Enabled, permissionDataByFeature.ManagedBy);
		}

		private void OnKIDSessionUpdate(bool isEnabled, Permission.ManagedByEnum managedBy)
		{
			Debug.Log("[UGCPermissionManager][KID] KID session update.");
			bool item = KIDManager.CheckFeatureOptIn(EKIDFeatures.Mods, null).Item2;
			this.ProcessPermissionKID(item, isEnabled, managedBy);
		}

		private void ProcessPermissionKID(bool hasOptedIn, bool isEnabled, Permission.ManagedByEnum managedBy)
		{
			Debug.LogFormat("[UGCPermissionManager][KID] Process KID permissions - opted in: [{0}], enabled: [{1}], managedBy: [{2}].", new object[] { hasOptedIn, isEnabled, managedBy });
			if (managedBy == Permission.ManagedByEnum.PROHIBITED)
			{
				Debug.Log("[UGCPermissionManager][KID] KID UGC prohibited.");
				this.SetAccessLevel(UGCAccessLevel.Disabled);
				return;
			}
			if (managedBy != Permission.ManagedByEnum.PLAYER)
			{
				if (managedBy == Permission.ManagedByEnum.GUARDIAN)
				{
					Debug.LogFormat("[UGCPermissionManager][KID] KID UGC managed by guardian. (opted in: [{0}], enabled: [{1}])", new object[] { hasOptedIn, isEnabled });
					this.SetAccessLevel(isEnabled ? UGCAccessLevel.Full : UGCAccessLevel.FeaturedMapsOnly);
				}
				return;
			}
			if (isEnabled)
			{
				Debug.Log("[UGCPermissionManager][KID] KID UGC managed by player and enabled - opting in and enabling UGC.");
				if (!hasOptedIn)
				{
					KIDManager.SetFeatureOptIn(EKIDFeatures.Mods, true);
				}
				this.SetAccessLevel(UGCAccessLevel.Full);
				return;
			}
			Debug.LogFormat("[UGCPermissionManager][KID] KID UGC managed by player and disabled by default - using opt in status. (opted in: [{0}])", new object[] { hasOptedIn });
			this.SetAccessLevel(hasOptedIn ? UGCAccessLevel.Full : UGCAccessLevel.FeaturedMapsOnly);
		}

		private Action<UGCAccessLevel> setAccessLevel;
	}
}
