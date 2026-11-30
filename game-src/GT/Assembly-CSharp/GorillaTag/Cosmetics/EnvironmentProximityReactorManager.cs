using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

namespace GorillaTag.Cosmetics
{
	public class EnvironmentProximityReactorManager : NetworkSceneObject
	{
		public static EnvironmentProximityReactorManager Instance
		{
			get
			{
				return EnvironmentProximityReactorManager.instance;
			}
		}

		private void Awake()
		{
			if (EnvironmentProximityReactorManager.instance != null && EnvironmentProximityReactorManager.instance != this)
			{
				GTDev.LogWarning<string>("[EnvironmentProximityReactorManager] Duplicate instance of the Environment Reactor Manager, destroying.", null);
				Object.Destroy(this);
				return;
			}
			EnvironmentProximityReactorManager.instance = this;
			foreach (EnvironmentProximityReactor environmentProximityReactor in EnvironmentProximityReactorManager.registry)
			{
				if (environmentProximityReactor != null)
				{
					this.RegisterInstance(environmentProximityReactor);
				}
			}
			EnvironmentProximityReactorManager.registry.Clear();
			RoomSystem.PlayerJoinedEvent += new Action<NetPlayer>(this.OnPlayerJoined);
			RoomSystem.PlayerLeftEvent += new Action<NetPlayer>(this.OnPlayerLeft);
			RoomSystem.LeftRoomEvent += new Action(this.OnLeftRoom);
			CosmeticsProximityReactorManager.OnCosmeticRegistered += this.OnCosmeticRegistered;
		}

		private void OnDestroy()
		{
			if (EnvironmentProximityReactorManager.instance == this)
			{
				EnvironmentProximityReactorManager.instance = null;
			}
			if (NetworkSystem.Instance != null)
			{
				RoomSystem.PlayerJoinedEvent -= new Action<NetPlayer>(this.OnPlayerJoined);
				RoomSystem.PlayerLeftEvent -= new Action<NetPlayer>(this.OnPlayerLeft);
				RoomSystem.LeftRoomEvent -= new Action(this.OnLeftRoom);
			}
			CosmeticsProximityReactorManager.OnCosmeticRegistered -= this.OnCosmeticRegistered;
		}

		private void OnPlayerLeft(NetPlayer player)
		{
			this.pendingEvents.Remove(player.ActorNumber);
			for (int i = 0; i < this.reactors.Count; i++)
			{
				EnvironmentProximityReactor environmentProximityReactor = this.reactors[i];
				if (environmentProximityReactor != null)
				{
					environmentProximityReactor.RemoveSharedActor(player.ActorNumber);
				}
			}
		}

		private void OnLeftRoom()
		{
			this.pendingEvents.Clear();
			for (int i = 0; i < this.reactors.Count; i++)
			{
				EnvironmentProximityReactor environmentProximityReactor = this.reactors[i];
				if (environmentProximityReactor != null)
				{
					environmentProximityReactor.ClearRemoteActors();
				}
			}
		}

		private void OnPlayerJoined(NetPlayer newPlayer)
		{
			if (newPlayer.IsLocal || !NetworkSystem.Instance.InRoom)
			{
				return;
			}
			for (int i = 0; i < this.reactors.Count; i++)
			{
				if (this.reactors[i] != null)
				{
					this.reactors[i].SyncStateTo(newPlayer, this);
				}
			}
		}

		public void BroadcastProximityStateTo(NetPlayer target, int reactorId, int blockIndex, bool isBelow)
		{
			if (!NetworkSystem.Instance.InRoom)
			{
				return;
			}
			this.photonView.RPC("ProximityStateRPC", ((PunNetPlayer)target).PlayerRef, new object[] { reactorId, blockIndex, isBelow });
		}

		private bool CheckPlayerRateLimit(NetPlayer sender)
		{
			RigContainer rigContainer;
			return VRRigCache.Instance.TryGetVrrig(sender, out rigContainer) && rigContainer.Rig.fxSettings.callSettings[24].CallLimitSettings.CheckCallTime(Time.unscaledTime);
		}

		private bool SenderHasValidCosmetic(int reactorId, int blockIndex, PhotonMessageInfoWrapped info)
		{
			if (CosmeticsProximityReactorManager.Instance == null)
			{
				return false;
			}
			EnvironmentProximityReactor environmentProximityReactor = null;
			for (int i = 0; i < this.reactors.Count; i++)
			{
				if (this.reactors[i] != null && this.reactors[i].reactorId == reactorId)
				{
					environmentProximityReactor = this.reactors[i];
					break;
				}
			}
			if (environmentProximityReactor == null || blockIndex >= environmentProximityReactor.blocks.Count)
			{
				return false;
			}
			EnvironmentProximityReactor.InteractionBlock interactionBlock = environmentProximityReactor.blocks[blockIndex];
			IReadOnlyList<CosmeticsProximityReactor> cosmetics = CosmeticsProximityReactorManager.Instance.Cosmetics;
			for (int j = 0; j < cosmetics.Count; j++)
			{
				CosmeticsProximityReactor cosmeticsProximityReactor = cosmetics[j];
				if (!(cosmeticsProximityReactor == null))
				{
					VRRig ownerRig = cosmeticsProximityReactor.GetOwnerRig();
					if (!(ownerRig == null) && ownerRig.Creator == info.Sender && interactionBlock.CanTriggerFrom(cosmeticsProximityReactor))
					{
						return true;
					}
				}
			}
			return false;
		}

		private bool SenderIsInRange(int reactorId, int blockIndex, PhotonMessageInfoWrapped info)
		{
			RigContainer rigContainer;
			if (!VRRigCache.Instance.TryGetVrrig(info.Sender, out rigContainer))
			{
				return false;
			}
			EnvironmentProximityReactor environmentProximityReactor = null;
			for (int i = 0; i < this.reactors.Count; i++)
			{
				if (this.reactors[i] != null && this.reactors[i].reactorId == reactorId)
				{
					environmentProximityReactor = this.reactors[i];
					break;
				}
			}
			if (environmentProximityReactor == null || blockIndex >= environmentProximityReactor.blocks.Count)
			{
				return false;
			}
			float num = environmentProximityReactor.blocks[blockIndex].proximityThreshold + this.distanceBuffer;
			return rigContainer.Rig.IsPositionInRange(environmentProximityReactor.transform.position, num);
		}

		private void OnCosmeticRegistered(CosmeticsProximityReactor cosmetic)
		{
			VRRig ownerRig = cosmetic.GetOwnerRig();
			if (ownerRig == null || ownerRig.Creator == null)
			{
				return;
			}
			int actorNumber = ownerRig.Creator.ActorNumber;
			List<EnvironmentProximityReactorManager.PendingProximityEvent> list;
			if (!this.pendingEvents.TryGetValue(actorNumber, out list))
			{
				return;
			}
			float unscaledTime = Time.unscaledTime;
			for (int i = list.Count - 1; i >= 0; i--)
			{
				EnvironmentProximityReactorManager.PendingProximityEvent pendingProximityEvent = list[i];
				if (unscaledTime - pendingProximityEvent.receivedTime > 10f)
				{
					list.RemoveAt(i);
				}
				else if (this.SenderHasValidCosmetic(pendingProximityEvent.reactorId, pendingProximityEvent.blockIndex, pendingProximityEvent.info))
				{
					if (!this.SenderIsInRange(pendingProximityEvent.reactorId, pendingProximityEvent.blockIndex, pendingProximityEvent.info))
					{
						list.RemoveAt(i);
					}
					else
					{
						this.ApplyProximityEventToReactor(pendingProximityEvent.reactorId, pendingProximityEvent.blockIndex, pendingProximityEvent.isBelow, actorNumber);
						list.RemoveAt(i);
					}
				}
			}
			if (list.Count == 0)
			{
				this.pendingEvents.Remove(actorNumber);
			}
		}

		private void Update()
		{
			if (this.pendingEvents.Count == 0)
			{
				return;
			}
			float unscaledTime = Time.unscaledTime;
			foreach (KeyValuePair<int, List<EnvironmentProximityReactorManager.PendingProximityEvent>> keyValuePair in this.pendingEvents)
			{
				List<EnvironmentProximityReactorManager.PendingProximityEvent> value = keyValuePair.Value;
				for (int i = value.Count - 1; i >= 0; i--)
				{
					if (unscaledTime - value[i].receivedTime > 10f)
					{
						value.RemoveAt(i);
					}
				}
			}
			foreach (KeyValuePair<int, List<EnvironmentProximityReactorManager.PendingProximityEvent>> keyValuePair2 in this.pendingEvents)
			{
				if (keyValuePair2.Value.Count == 0)
				{
					this.pendingEvents.Remove(keyValuePair2.Key);
					break;
				}
			}
		}

		private void TryCacheProximityEvent(int reactorId, int blockIndex, bool isBelow, PhotonMessageInfoWrapped info)
		{
			int actorNumber = info.Sender.ActorNumber;
			List<EnvironmentProximityReactorManager.PendingProximityEvent> list;
			if (!this.pendingEvents.TryGetValue(actorNumber, out list))
			{
				list = new List<EnvironmentProximityReactorManager.PendingProximityEvent>();
				this.pendingEvents[actorNumber] = list;
			}
			else if (list.Count >= this.m_maxCachedEvents || list.Exists((EnvironmentProximityReactorManager.PendingProximityEvent e) => e.reactorId == reactorId && e.blockIndex == blockIndex))
			{
				return;
			}
			list.Add(new EnvironmentProximityReactorManager.PendingProximityEvent
			{
				reactorId = reactorId,
				blockIndex = blockIndex,
				isBelow = isBelow,
				info = info,
				receivedTime = Time.unscaledTime
			});
		}

		private void ApplyProximityEventToReactor(int reactorId, int blockIndex, bool isBelow, int senderActorNumber)
		{
			for (int i = 0; i < this.reactors.Count; i++)
			{
				EnvironmentProximityReactor environmentProximityReactor = this.reactors[i];
				if (!(environmentProximityReactor == null) && environmentProximityReactor.reactorId == reactorId)
				{
					environmentProximityReactor.ApplySharedProximity(blockIndex, isBelow, senderActorNumber);
					return;
				}
			}
		}

		private void RegisterInstance(EnvironmentProximityReactor reactor)
		{
			if (reactor == null)
			{
				return;
			}
			if (this.idSet.Add(reactor.reactorId))
			{
				this.reactors.Add(reactor);
			}
		}

		private void UnregisterInstance(EnvironmentProximityReactor reactor)
		{
			if (reactor == null)
			{
				return;
			}
			if (!this.idSet.Remove(reactor.reactorId))
			{
				return;
			}
			this.reactors.Remove(reactor);
		}

		public static void Register(EnvironmentProximityReactor reactor)
		{
			if (EnvironmentProximityReactorManager.instance != null)
			{
				EnvironmentProximityReactorManager.instance.RegisterInstance(reactor);
				return;
			}
			EnvironmentProximityReactorManager.registry.Add(reactor);
		}

		public static void Unregister(EnvironmentProximityReactor reactor)
		{
			if (EnvironmentProximityReactorManager.instance != null)
			{
				EnvironmentProximityReactorManager.instance.UnregisterInstance(reactor);
				return;
			}
			EnvironmentProximityReactorManager.registry.Remove(reactor);
		}

		public void BroadcastProximityState(int reactorId, int blockIndex, bool isBelow)
		{
			if (!NetworkSystem.Instance.InRoom)
			{
				return;
			}
			this.photonView.RPC("ProximityStateRPC", RpcTarget.Others, new object[] { reactorId, blockIndex, isBelow });
		}

		[PunRPC]
		public void ProximityStateRPC(int reactorId, int blockIndex, bool isBelow, PhotonMessageInfo info)
		{
			this.ApplyProximityStateShared(reactorId, blockIndex, isBelow, new PhotonMessageInfoWrapped(info));
		}

		private void ApplyProximityStateShared(int reactorId, int blockIndex, bool isBelow, PhotonMessageInfoWrapped info)
		{
			MonkeAgent.IncrementRPCCall(info, "ApplyProximityStateShared");
			if (blockIndex < 0)
			{
				return;
			}
			if (!this.idSet.Contains(reactorId))
			{
				MonkeAgent.instance.SendReport("Sent invalid reactorId in ProximityStateRPC", info.Sender.UserId, info.Sender.NickName);
				return;
			}
			if (!this.CheckPlayerRateLimit(info.Sender))
			{
				return;
			}
			if (!isBelow)
			{
				List<EnvironmentProximityReactorManager.PendingProximityEvent> list;
				if (this.pendingEvents.TryGetValue(info.Sender.ActorNumber, out list))
				{
					list.RemoveAll((EnvironmentProximityReactorManager.PendingProximityEvent e) => e.reactorId == reactorId && e.blockIndex == blockIndex);
				}
				this.ApplyProximityEventToReactor(reactorId, blockIndex, false, info.Sender.ActorNumber);
				return;
			}
			if (!this.SenderHasValidCosmetic(reactorId, blockIndex, info))
			{
				this.TryCacheProximityEvent(reactorId, blockIndex, isBelow, info);
				return;
			}
			if (!this.SenderIsInRange(reactorId, blockIndex, info))
			{
				MonkeAgent.instance.SendReport("Sent ProximityStateRPC from out of range", info.Sender.UserId, info.Sender.NickName);
				return;
			}
			this.ApplyProximityEventToReactor(reactorId, blockIndex, isBelow, info.Sender.ActorNumber);
		}

		private static EnvironmentProximityReactorManager instance;

		[SerializeField]
		private List<EnvironmentProximityReactor> reactors = new List<EnvironmentProximityReactor>();

		private readonly HashSet<int> idSet = new HashSet<int>();

		private readonly Dictionary<int, List<EnvironmentProximityReactorManager.PendingProximityEvent>> pendingEvents = new Dictionary<int, List<EnvironmentProximityReactorManager.PendingProximityEvent>>();

		private float distanceBuffer = 3f;

		private const float cosmeticSyncTimeout = 10f;

		[SerializeField]
		private int m_maxCachedEvents = 10;

		private static readonly HashSet<EnvironmentProximityReactor> registry = new HashSet<EnvironmentProximityReactor>();

		private struct PendingProximityEvent
		{
			public int reactorId;

			public int blockIndex;

			public bool isBelow;

			public PhotonMessageInfoWrapped info;

			public float receivedTime;
		}
	}
}
