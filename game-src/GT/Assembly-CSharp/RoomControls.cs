using System;
using System.Collections;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using GorillaNetworking;
using GorillaTag;
using GorillaTagScripts;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public static class RoomControls
{
	public static bool RoomControlsEligible
	{
		get
		{
			return RoomControls.roomControlsEligible;
		}
	}

	public static bool RoomControlsEnabled
	{
		get
		{
			return RoomControls.roomControlsEnabled;
		}
	}

	public static IReadOnlyDictionary<string, long> BlockedPlayers
	{
		get
		{
			return RoomControls.blockedPlayers;
		}
	}

	public static IReadOnlyDictionary<string, long> MutedPlayers
	{
		get
		{
			return RoomControls.mutedPlayers;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void SubscribeToRoomEvents()
	{
		RoomSystem.JoinedRoomEvent += delegate
		{
			PhotonNetwork.AddCallbackTarget(RoomControls.punCallbacks);
			RoomControls.ApplyRoomProperties(PhotonNetwork.CurrentRoom.CustomProperties);
			RoomControls.OnRoomStateLoaded.InvokeSafe();
		};
		RoomSystem.LeftRoomEvent += delegate
		{
			PhotonNetwork.RemoveCallbackTarget(RoomControls.punCallbacks);
			RoomControls.roomControlsEligible = false;
			RoomControls.roomControlsEnabled = false;
			RoomControls.blockedPlayers.Clear();
			RoomControls.mutedPlayers.Clear();
		};
	}

	[OnExitPlay_Run]
	private static void RemovePunCallbacks()
	{
		PhotonNetwork.RemoveCallbackTarget(RoomControls.punCallbacks);
	}

	private static void ApplyRoomProperties(Hashtable properties)
	{
		if (!RoomControls.IsRoomControlsTrusted())
		{
			return;
		}
		object obj;
		if (properties.TryGetValue("roomControlsEligible", out obj))
		{
			RoomControls.roomControlsEligible = obj is bool && (bool)obj;
		}
		object obj2;
		if (properties.TryGetValue("roomControlsEnabled", out obj2))
		{
			RoomControls.roomControlsEnabled = obj2 is bool && (bool)obj2;
		}
		object obj3;
		if (properties.TryGetValue("blockedUsers", out obj3))
		{
			RoomControls.ApplyRoomProperty(obj3 as Hashtable, RoomControls.blockedPlayers);
		}
		object obj4;
		if (properties.TryGetValue("mutedUsers", out obj4))
		{
			RoomControls.ApplyRoomProperty(obj4 as Hashtable, RoomControls.mutedPlayers);
		}
	}

	private static void ReconcileRoomProperties(Hashtable propertiesThatChanged)
	{
		if (!RoomControls.IsRoomControlsTrusted())
		{
			return;
		}
		object obj;
		if (propertiesThatChanged.TryGetValue("roomControlsEligible", out obj))
		{
			RoomControls.roomControlsEligible = obj is bool && (bool)obj;
		}
		object obj2;
		if (propertiesThatChanged.TryGetValue("roomControlsEnabled", out obj2))
		{
			bool flag = obj2 is bool && (bool)obj2;
			if (flag != RoomControls.roomControlsEnabled)
			{
				RoomControls.roomControlsEnabled = flag;
				RoomControls.OnRoomControlsEnabledChanged.InvokeSafe(in flag);
			}
		}
		object obj3;
		if (propertiesThatChanged.TryGetValue("blockedUsers", out obj3))
		{
			RoomControls.ReconcileRoomProperty(obj3 as Hashtable, RoomControls.blockedPlayers, RoomControls.OnPlayerBlockChanged);
		}
		object obj4;
		if (propertiesThatChanged.TryGetValue("mutedUsers", out obj4))
		{
			RoomControls.ReconcileRoomProperty(obj4 as Hashtable, RoomControls.mutedPlayers, RoomControls.OnPlayerMuteChanged);
		}
	}

	private static void ApplyRoomProperty(Hashtable source, Dictionary<string, long> destination)
	{
		destination.Clear();
		if (source == null)
		{
			return;
		}
		foreach (DictionaryEntry dictionaryEntry in source)
		{
			string text = dictionaryEntry.Key as string;
			if (text != null)
			{
				object value = dictionaryEntry.Value;
				if (value is long)
				{
					long num = (long)value;
					destination[text] = num;
				}
			}
		}
	}

	private static void ReconcileRoomProperty(Hashtable source, Dictionary<string, long> destination, DelegateListProcessor<string, bool> onPropertyChanged)
	{
		HashSet<string> hashSet = new HashSet<string>(destination.Keys);
		RoomControls.ApplyRoomProperty(source, destination);
		foreach (string text in destination.Keys)
		{
			if (!hashSet.Remove(text))
			{
				bool flag = true;
				onPropertyChanged.InvokeSafe(in text, in flag);
			}
		}
		foreach (string text2 in hashSet)
		{
			bool flag = false;
			onPropertyChanged.InvokeSafe(in text2, in flag);
		}
	}

	private static bool IsRoomControlsTrusted()
	{
		GorillaServer instance = GorillaServer.Instance;
		return instance != null && instance.CheckRoomControlsEnabledForAnyone();
	}

	public static bool CanModerate()
	{
		string text;
		return RoomControls.CanModerate(out text);
	}

	public static bool CanModerate(out string cannotReason)
	{
		if (!PhotonNetwork.InRoom)
		{
			cannotReason = "Not in a room";
			return false;
		}
		if (!PhotonNetwork.IsMasterClient)
		{
			cannotReason = "The local player is not the master client";
			return false;
		}
		if (!RoomControls.roomControlsEligible)
		{
			cannotReason = "The room is not eligible for room controls";
			return false;
		}
		if (!SubscriptionManager.IsLocalSubscribed())
		{
			cannotReason = "The local player is not a subscriber";
			return false;
		}
		if (!RoomControls.roomControlsEnabled)
		{
			cannotReason = "Room controls are disabled";
			return false;
		}
		cannotReason = null;
		return true;
	}

	public static void KickPlayer(int targetActorNumber)
	{
		if (!RoomControls.CanModerate())
		{
			return;
		}
		PhotonNetwork.RaiseEvent(100, new object[] { targetActorNumber, 0 }, RoomControls.RaiseToMasterClient, SendOptions.SendReliable);
	}

	public static void KickAndBlockPlayer(int targetActorNumber, int howManySeconds = -1)
	{
		if (!RoomControls.CanModerate())
		{
			return;
		}
		object[] array2;
		if (howManySeconds >= 0)
		{
			object[] array = new object[2];
			array[0] = targetActorNumber;
			array2 = array;
			array[1] = howManySeconds;
		}
		else
		{
			(array2 = new object[1])[0] = targetActorNumber;
		}
		object[] array3 = array2;
		PhotonNetwork.RaiseEvent(100, array3, RoomControls.RaiseToMasterClient, SendOptions.SendReliable);
	}

	public static void UnblockPlayer(string targetUserId)
	{
		if (!RoomControls.CanModerate())
		{
			return;
		}
		PhotonNetwork.RaiseEvent(101, new object[] { targetUserId }, RoomControls.RaiseToMasterClient, SendOptions.SendReliable);
	}

	public static void MutePlayer(int targetActorNumber, int howManySeconds = -1)
	{
		if (!RoomControls.CanModerate())
		{
			return;
		}
		object[] array2;
		if (howManySeconds >= 0)
		{
			object[] array = new object[2];
			array[0] = targetActorNumber;
			array2 = array;
			array[1] = howManySeconds;
		}
		else
		{
			(array2 = new object[1])[0] = targetActorNumber;
		}
		object[] array3 = array2;
		PhotonNetwork.RaiseEvent(102, array3, RoomControls.RaiseToMasterClient, SendOptions.SendReliable);
	}

	public static void UnmutePlayer(string targetUserId)
	{
		if (!RoomControls.CanModerate())
		{
			return;
		}
		PhotonNetwork.RaiseEvent(103, new object[] { targetUserId }, RoomControls.RaiseToMasterClient, SendOptions.SendReliable);
	}

	private const byte BlockPlayerEventCode = 100;

	private const byte UnblockPlayerEventCode = 101;

	private const byte MutePlayerEventCode = 102;

	private const byte UnmutePlayerEventCode = 103;

	private const string RoomControlsEligibleRoomPropertyKey = "roomControlsEligible";

	private const string RoomControlsEnabledRoomPropertyKey = "roomControlsEnabled";

	private const string BlockedPlayersRoomPropertyKey = "blockedUsers";

	private const string MutedPlayersRoomPropertyKey = "mutedUsers";

	[OnEnterPlay_Set(false)]
	private static bool roomControlsEligible = false;

	[OnEnterPlay_Set(false)]
	private static bool roomControlsEnabled = false;

	[OnEnterPlay_SetNew]
	public static DelegateListProcessor<bool> OnRoomControlsEnabledChanged = new DelegateListProcessor<bool>();

	[OnEnterPlay_Clear]
	private static readonly Dictionary<string, long> blockedPlayers = new Dictionary<string, long>();

	[OnEnterPlay_SetNew]
	public static DelegateListProcessor<string, bool> OnPlayerBlockChanged = new DelegateListProcessor<string, bool>();

	[OnEnterPlay_Clear]
	private static readonly Dictionary<string, long> mutedPlayers = new Dictionary<string, long>();

	[OnEnterPlay_SetNew]
	public static DelegateListProcessor<string, bool> OnPlayerMuteChanged = new DelegateListProcessor<string, bool>();

	[OnEnterPlay_SetNew]
	public static DelegateListProcessor OnRoomStateLoaded = new DelegateListProcessor();

	private static readonly RoomControls.PunCallbacks punCallbacks = new RoomControls.PunCallbacks();

	private static readonly RaiseEventOptions RaiseToMasterClient = new RaiseEventOptions
	{
		Receivers = ReceiverGroup.MasterClient
	};

	private class PunCallbacks : IInRoomCallbacks
	{
		void IInRoomCallbacks.OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
		{
			RoomControls.ReconcileRoomProperties(propertiesThatChanged);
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

		void IInRoomCallbacks.OnMasterClientSwitched(Player newMasterClient)
		{
		}
	}
}
