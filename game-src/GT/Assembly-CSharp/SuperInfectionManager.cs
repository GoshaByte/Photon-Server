using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using GorillaExtensions;
using GorillaGameModes;
using GorillaTag;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Pool;

[DefaultExecutionOrder(0)]
[AddComponentMenu("GorillaTag/Super Infection/Super Infection Manager")]
public class SuperInfectionManager : MonoBehaviour, IGameEntityZoneComponent, IFactoryItemProvider
{
	public bool HasSIZonePlatform
	{
		get
		{
			return this.zoneSuperInfectionRef.TargetID != 0;
		}
	}

	public bool HasActiveTryOnDispenser
	{
		get
		{
			return this.tryOnDispenserCount > 0;
		}
	}

	internal void RegisterTryOnDispenser()
	{
		this.tryOnDispenserCount++;
	}

	internal void UnregisterTryOnDispenser()
	{
		this.tryOnDispenserCount = Mathf.Max(this.tryOnDispenserCount - 1, 0);
	}

	private void Awake()
	{
		GameEntityManager gameEntityManager = this.gameEntityManager;
		gameEntityManager.OnEntityRemoved = (Action<GameEntity>)Delegate.Combine(gameEntityManager.OnEntityRemoved, new Action<GameEntity>(this.OnEntityRemoved));
	}

	public void OnEnableZoneSuperInfection(SuperInfection zone)
	{
		this.zoneSuperInfection = zone;
		if (this.PendingZoneInit)
		{
			this.PendingZoneInit = false;
			this.OnZoneInit();
		}
		if (!this.hasInitialized)
		{
			List<GameEntity> list = new List<GameEntity>();
			SIResourceRegion[] resourceRegions = this.zoneSuperInfection.resourceRegions;
			for (int i = 0; i < resourceRegions.Length; i++)
			{
				GameEntity component = resourceRegions[i].resourcePrefab.GetComponent<GameEntity>();
				list.Add(component);
				this.resourceEntityTypeIds.Add(component.gameObject.name.GetStaticHash());
			}
			GameEntityManager.AddToFactory(list);
		}
		this.hasInitialized = true;
		if (this.gameEntityManager.PendingTableData)
		{
			this.gameEntityManager.ResolveTableData();
		}
	}

	private void OnEnable()
	{
		if (!SuperInfectionManager.siManagerByZone.TryAdd(this.gameEntityManager.zone, this))
		{
			Debug.LogError("[GT/SuperInfectionManager]  ERROR!!!  " + string.Format("Tried to add a duplicate Manager for zone `{0}`. Did you forget to change the ", this.gameEntityManager.zone) + "zone on the GameEntityManager on GameObject at path: " + base.transform.GetPathQ(), this);
			return;
		}
		GameMode.OnStartGameMode += this._OnStartGameMode;
	}

	private void OnDisable()
	{
		SuperInfectionManager.siManagerByZone.Remove(this.gameEntityManager.zone);
		GameMode.OnStartGameMode -= this._OnStartGameMode;
	}

	private void _OnStartGameMode(GameModeType newGameModeType)
	{
		if (!this.gameEntityManager.IsAuthority())
		{
			return;
		}
		List<GameEntityId> list;
		using (CollectionPool<List<GameEntityId>, GameEntityId>.Get(out list))
		{
			ESuperGameModes esuperGameModes = (ESuperGameModes)(1 << (int)newGameModeType);
			foreach (GameEntity gameEntity in this.gameEntityManager.GetGameEntities())
			{
				SIGadget sigadget;
				SITechTreePage sitechTreePage;
				if (!(gameEntity == null) && gameEntity.TryGetComponent<SIGadget>(out sigadget) && this.techTreeSO.TryGetTreePage(sigadget.PageId, out sitechTreePage) && (sitechTreePage.excludedGameModes & esuperGameModes) != (ESuperGameModes)0)
				{
					list.Add(gameEntity.id);
				}
			}
			if (list.Count > 0)
			{
				this.gameEntityManager.RequestDestroyItems(list);
			}
		}
	}

	public static SuperInfectionManager GetSIManagerForZone(GTZone targetZone)
	{
		SuperInfectionManager superInfectionManager;
		if (SuperInfectionManager.siManagerByZone.TryGetValue(targetZone, out superInfectionManager))
		{
			return superInfectionManager;
		}
		return null;
	}

	public bool IsSupercharged
	{
		get
		{
			return false;
		}
	}

	public void OnZoneCreate()
	{
	}

	public void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		if (this.zoneSuperInfection == null)
		{
			return;
		}
		if (!this.gameEntityManager.IsAuthority())
		{
			return;
		}
		for (int i = 0; i < this.zoneSuperInfection.siTerminals.Length; i++)
		{
			this.zoneSuperInfection.siTerminals[i].WriteDataPUN(stream, info);
		}
		for (int j = 0; j < this.zoneSuperInfection.siDeposits.Length; j++)
		{
			this.zoneSuperInfection.siDeposits[j].WriteDataPUN(stream, info);
		}
		this.zoneSuperInfection.questBoard.WriteDataPUN(stream, info);
	}

	public void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		if (this.zoneSuperInfection == null)
		{
			return;
		}
		if (!this.gameEntityManager.IsAuthorityPlayer(info.Sender))
		{
			return;
		}
		for (int i = 0; i < this.zoneSuperInfection.siTerminals.Length; i++)
		{
			this.zoneSuperInfection.siTerminals[i].ReadDataPUN(stream, info);
		}
		for (int j = 0; j < this.zoneSuperInfection.siDeposits.Length; j++)
		{
			this.zoneSuperInfection.siDeposits[j].ReadDataPUN(stream, info);
		}
		this.zoneSuperInfection.questBoard.ReadDataPUN(stream, info);
	}

	void IGameEntityZoneComponent.SerializeZoneData(BinaryWriter writer)
	{
		if (this.zoneSuperInfection == null)
		{
			return;
		}
		for (int i = 0; i < this.zoneSuperInfection.siTerminals.Length; i++)
		{
			this.zoneSuperInfection.siTerminals[i].SerializeZoneData(writer);
		}
	}

	void IGameEntityZoneComponent.DeserializeZoneData(BinaryReader reader)
	{
		if (this.zoneSuperInfection == null)
		{
			return;
		}
		for (int i = 0; i < this.zoneSuperInfection.siTerminals.Length; i++)
		{
			this.zoneSuperInfection.siTerminals[i].DeserializeZoneData(reader);
		}
	}

	public void SerializeZoneEntityData(BinaryWriter writer, GameEntity entity)
	{
	}

	public void DeserializeZoneEntityData(BinaryReader reader, GameEntity entity)
	{
	}

	void IGameEntityZoneComponent.SerializeZonePlayerData(BinaryWriter writer, int actorNumber)
	{
		SIPlayer siplayer = SIPlayer.Get(actorNumber);
		if (siplayer == null)
		{
			Debug.LogError(string.Format("SuperInfectionManager.SerializeZonePlayerData: no SIPlayer for actor {0}, writing placeholder data.", actorNumber));
			SIPlayer.SerializePlaceholderNetworkState(writer);
			return;
		}
		siplayer.SerializeNetworkState(writer, siplayer.gamePlayer.rig.Creator);
	}

	void IGameEntityZoneComponent.DeserializeZonePlayerData(BinaryReader reader, int actorNumber)
	{
		SIPlayer siplayer = SIPlayer.Get(actorNumber);
		SIPlayer.DeserializeNetworkStateAndBurn(reader, siplayer, this);
	}

	public bool IsZoneReady()
	{
		if (!this.HasSIZonePlatform)
		{
			return NetworkSystem.Instance.InRoom && VRRig.LocalRig.zoneEntity.currentZone == this.gameEntityManager.zone;
		}
		return NetworkSystem.Instance.InRoom && SuperInfectionManager.IsSuperGameMode() && this.zoneSuperInfection.IsNotNull() && VRRig.LocalRig.zoneEntity.currentZone == this.gameEntityManager.zone && SIProgression.Instance != null && SIProgression.Instance._treeReady;
	}

	public bool ShouldClearZone()
	{
		if (!this.HasSIZonePlatform)
		{
			return false;
		}
		if (GameMode.ActiveGameMode != null)
		{
			GameModeType gameModeType = GameMode.ActiveGameMode.GameType();
			return gameModeType != GameModeType.SuperInfect && gameModeType != GameModeType.SuperCasual;
		}
		return false;
	}

	public static bool IsSuperGameMode()
	{
		return GameMode.CurrentGameModeType == GameModeType.SuperInfect || GameMode.CurrentGameModeType == GameModeType.SuperCasual;
	}

	public void OnCreateGameEntity(GameEntity entity)
	{
		SIGadget component = entity.GetComponent<SIGadget>();
		bool flag = (entity.createData & long.MinValue) != 0L;
		if (component != null)
		{
			SIPlayer siplayer = SIPlayer.Get((int)(entity.createData & (long)((ulong)(-1))));
			if (siplayer != null)
			{
				int num = 0;
				for (int i = siplayer.activePlayerGadgets.Count - 1; i >= 0; i--)
				{
					GameEntity gameEntityFromNetId = this.gameEntityManager.GetGameEntityFromNetId(siplayer.activePlayerGadgets[i]);
					if (gameEntityFromNetId == null)
					{
						siplayer.activePlayerGadgets.RemoveAt(i);
					}
					else
					{
						num++;
						if (num >= siplayer.TotalGadgetLimit)
						{
							this.gameEntityManager.DestroyItemLocal(gameEntityFromNetId.id);
							break;
						}
					}
				}
				if (!siplayer.activePlayerGadgets.Contains(entity.GetNetId()))
				{
					siplayer.activePlayerGadgets.Add(entity.GetNetId());
				}
			}
			SIUpgradeSet siupgradeSet = new SIUpgradeSet((int)((entity.createData & 9223372032559808512L) >> 32));
			siupgradeSet = component.FilterUpgradeNodes(siupgradeSet);
			component.ApplyUpgradeNodes(siupgradeSet);
			component.RefreshUpgradeVisuals(siupgradeSet);
			if (this.zoneSuperInfection != null)
			{
				this.zoneSuperInfection.AddGadget(component);
			}
			if (flag)
			{
				entity.shouldDestroyOnZoneExit = true;
				GameEntityDelayedDestroy gameEntityDelayedDestroy = entity.gameObject.AddComponent<GameEntityDelayedDestroy>();
				gameEntityDelayedDestroy.Configure(SIGadgetDispenser.g_tryOnOptions);
				gameEntityDelayedDestroy.ResetTimer();
			}
		}
		List<SuperInfectionSnapPoint> list;
		using (CollectionPool<List<SuperInfectionSnapPoint>, SuperInfectionSnapPoint>.Get(out list))
		{
			entity.GetComponentsInChildren<SuperInfectionSnapPoint>(true, list);
			foreach (SuperInfectionSnapPoint superInfectionSnapPoint in list)
			{
				this.RegisterSnapPoint(superInfectionSnapPoint);
			}
		}
	}

	public void OnZoneClear(ZoneClearReason reason)
	{
		SuperInfection superInfection = this.zoneSuperInfection;
		if (superInfection != null)
		{
			superInfection.OnZoneClear(reason);
		}
		SIPlayer localPlayer = SIPlayer.LocalPlayer;
		if (localPlayer != null)
		{
			localPlayer.Reset();
		}
		SIPlayer.ClearPlayerCache();
		this.allSnapPoints.Clear();
	}

	public void OnZoneInit()
	{
		if (this.zoneSuperInfection == null && this.HasSIZonePlatform)
		{
			this.PendingZoneInit = true;
			return;
		}
		if (!SuperInfectionManager.IsSuperGameMode())
		{
			return;
		}
		SuperInfectionManager.activeSuperInfectionManager = this;
		if (this.gameEntityManager.IsAuthority() && this.zoneSuperInfection != null)
		{
			this.TestSpawnGadget();
		}
		if (this.zoneSuperInfection != null)
		{
			this.zoneSuperInfection.OnZoneInit();
		}
		if (SIPlayer.Get(NetworkSystem.Instance.LocalPlayer.ActorNumber) != null)
		{
			this.progression.Init();
			if (this.progression.ClientReady)
			{
				SIPlayer.SetAndBroadcastProgression();
			}
			else
			{
				this.progression.OnClientReady += this.<OnZoneInit>g__WhenReady|52_0;
			}
		}
		this.allSnapPoints.Clear();
		foreach (GameEntity gameEntity in this.gameEntityManager.GetGameEntities())
		{
			if (!(gameEntity == null))
			{
				List<SuperInfectionSnapPoint> list;
				using (CollectionPool<List<SuperInfectionSnapPoint>, SuperInfectionSnapPoint>.Get(out list))
				{
					gameEntity.GetComponentsInChildren<SuperInfectionSnapPoint>(true, list);
					foreach (SuperInfectionSnapPoint superInfectionSnapPoint in list)
					{
						this.RegisterSnapPoint(superInfectionSnapPoint);
					}
				}
			}
		}
	}

	public void RegisterSnapPoint(SuperInfectionSnapPoint snapPoint)
	{
		List<SuperInfectionSnapPoint> list;
		if (!this.allSnapPoints.TryGetValue(snapPoint.jointType, out list))
		{
			list = (this.allSnapPoints[snapPoint.jointType] = new List<SuperInfectionSnapPoint>());
		}
		list.Add(snapPoint);
	}

	public void UnregisterSnapPoint(SuperInfectionSnapPoint snapPoint)
	{
		if (this.allSnapPoints.ContainsKey(snapPoint.jointType))
		{
			this.allSnapPoints[snapPoint.jointType].Remove(snapPoint);
			if (this.allSnapPoints[snapPoint.jointType].Count == 0)
			{
				this.allSnapPoints.Remove(snapPoint.jointType);
			}
		}
	}

	public IEnumerable<SuperInfectionSnapPoint> GetPoints(SnapJointType jointType)
	{
		foreach (KeyValuePair<SnapJointType, List<SuperInfectionSnapPoint>> keyValuePair in this.allSnapPoints)
		{
			if ((keyValuePair.Key & jointType) != SnapJointType.None)
			{
				foreach (SuperInfectionSnapPoint superInfectionSnapPoint in keyValuePair.Value)
				{
					yield return superInfectionSnapPoint;
				}
				List<SuperInfectionSnapPoint>.Enumerator enumerator2 = default(List<SuperInfectionSnapPoint>.Enumerator);
			}
		}
		Dictionary<SnapJointType, List<SuperInfectionSnapPoint>>.Enumerator enumerator = default(Dictionary<SnapJointType, List<SuperInfectionSnapPoint>>.Enumerator);
		yield break;
		yield break;
	}

	public SuperInfectionSnapPoint FindNearestSnapPoint(SnapJointType jointType, Vector3 origin, float maxDist, bool includeOccupied = false)
	{
		SuperInfectionSnapPoint superInfectionSnapPoint = null;
		float num = maxDist * maxDist;
		foreach (SuperInfectionSnapPoint superInfectionSnapPoint2 in this.GetPoints(jointType))
		{
			if (!(superInfectionSnapPoint2 == null) && superInfectionSnapPoint2.isActiveAndEnabled && (includeOccupied || !superInfectionSnapPoint2.HasSnapped()))
			{
				float sqrMagnitude = (superInfectionSnapPoint2.transform.position - origin).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					superInfectionSnapPoint = superInfectionSnapPoint2;
					num = sqrMagnitude;
				}
			}
		}
		return superInfectionSnapPoint;
	}

	public void CallRPC(SuperInfectionManager.ClientToAuthorityRPC clientToAuthorityRPC, object[] data)
	{
		if (NetworkSystem.Instance.InRoom)
		{
			this.photonView.RPC("SIClientToAuthorityRPC", this.gameEntityManager.GetAuthorityPlayer(), new object[]
			{
				(int)clientToAuthorityRPC,
				data
			});
		}
	}

	public void CallRPC(SuperInfectionManager.ClientToClientRPC clientToClientRPC, object[] data)
	{
		if (NetworkSystem.Instance.InRoom)
		{
			this.photonView.RPC("SIClientToClientRPC", RpcTarget.Others, new object[]
			{
				(int)clientToClientRPC,
				data
			});
		}
	}

	public void CallRPC(SuperInfectionManager.AuthorityToClientRPC authorityToClientRPC, object[] data)
	{
		if (NetworkSystem.Instance.InRoom)
		{
			this.photonView.RPC("SIAuthorityToClientRPC", RpcTarget.Others, new object[]
			{
				(int)authorityToClientRPC,
				data
			});
		}
	}

	public void CallRPC(SuperInfectionManager.AuthorityToClientRPC authorityToClientRPC, int actorNr, object[] data)
	{
		if (NetworkSystem.Instance.InRoom)
		{
			this.photonView.RPC("SIAuthorityToClientRPC", NetworkSystem.Instance.GetNetPlayerByID(actorNr).GetPlayerRef(), new object[]
			{
				(int)authorityToClientRPC,
				data
			});
		}
	}

	[PunRPC]
	public void SIClientToAuthorityRPC(int clientToAuthorityRPCEnum, object[] data, PhotonMessageInfo info)
	{
		if (!this.gameEntityManager.IsValidAuthorityRPC(info.Sender))
		{
			return;
		}
		if (data == null)
		{
			return;
		}
		SIPlayer siplayer = SIPlayer.Get(info.Sender.ActorNumber);
		if (siplayer.IsNull() || !siplayer.clientToAuthorityRPCLimiter.CheckCallTime(Time.unscaledTime))
		{
			return;
		}
		this.ProcessClientToAuthorityRPC(clientToAuthorityRPCEnum, data, info);
	}

	public void ProcessClientToAuthorityRPC(int clientToAuthorityRPCEnum, object[] data, PhotonMessageInfo info)
	{
		switch (clientToAuthorityRPCEnum)
		{
		case 0:
		{
			if (this.zoneSuperInfection == null)
			{
				return;
			}
			if (data.Length != 4)
			{
				return;
			}
			int num;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num))
			{
				return;
			}
			int num2;
			if (!GameEntityManager.ValidateDataType<int>(data[1], out num2))
			{
				return;
			}
			int num3;
			if (!GameEntityManager.ValidateDataType<int>(data[2], out num3))
			{
				return;
			}
			int num4;
			if (!GameEntityManager.ValidateDataType<int>(data[3], out num4))
			{
				return;
			}
			if (num4 < 0 || num4 >= this.zoneSuperInfection.siTerminals.Length)
			{
				return;
			}
			if (!Enum.IsDefined(typeof(SITouchscreenButton.SITouchscreenButtonType), (SITouchscreenButton.SITouchscreenButtonType)num))
			{
				return;
			}
			if (!Enum.IsDefined(typeof(SICombinedTerminal.TerminalSubFunction), (SICombinedTerminal.TerminalSubFunction)num3))
			{
				return;
			}
			this.zoneSuperInfection.siTerminals[num4].TouchscreenButtonPressed((SITouchscreenButton.SITouchscreenButtonType)num, num2, info.Sender.ActorNumber, (SICombinedTerminal.TerminalSubFunction)num3);
			return;
		}
		case 1:
		{
			if (this.zoneSuperInfection == null)
			{
				return;
			}
			if (data.Length != 1)
			{
				return;
			}
			int num5;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num5))
			{
				return;
			}
			if (num5 < 0 || num5 >= this.zoneSuperInfection.siTerminals.Length)
			{
				return;
			}
			SIPlayer siplayer = SIPlayer.Get(info.Sender.ActorNumber);
			if (siplayer == null)
			{
				return;
			}
			SICombinedTerminal sicombinedTerminal = this.zoneSuperInfection.siTerminals[num5];
			if (!siplayer.gamePlayer.rig.IsPositionInRange(sicombinedTerminal.transform.position, 3f))
			{
				return;
			}
			sicombinedTerminal.PlayerHandScanned(info.Sender.ActorNumber);
			return;
		}
		case 2:
		{
			if (this.zoneSuperInfection == null)
			{
				return;
			}
			if (data.Length != 2)
			{
				return;
			}
			int num6;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num6))
			{
				return;
			}
			int num7;
			if (!GameEntityManager.ValidateDataType<int>(data[1], out num7))
			{
				return;
			}
			if (num7 < 0 || num7 >= this.zoneSuperInfection.siDeposits.Length)
			{
				return;
			}
			GameEntity gameEntityFromNetId = this.gameEntityManager.GetGameEntityFromNetId(num6);
			if (gameEntityFromNetId == null)
			{
				return;
			}
			SIResourceDeposit siresourceDeposit = this.zoneSuperInfection.siDeposits[num7];
			if ((gameEntityFromNetId.transform.position - siresourceDeposit.transform.position).IsLongerThan(3f))
			{
				return;
			}
			SIResource component = gameEntityFromNetId.GetComponent<SIResource>();
			if (component != null)
			{
				siresourceDeposit.ResourceDeposited(component);
				return;
			}
			break;
		}
		case 3:
		{
			if (data.Length != 2)
			{
				return;
			}
			int num8;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num8))
			{
				return;
			}
			int num9;
			if (!GameEntityManager.ValidateDataType<int>(data[1], out num9))
			{
				return;
			}
			GameEntity gameEntityFromNetId2 = this.gameEntityManager.GetGameEntityFromNetId(num8);
			if (!gameEntityFromNetId2)
			{
				return;
			}
			SIGadget component2 = gameEntityFromNetId2.GetComponent<SIGadget>();
			if (component2)
			{
				component2.ProcessClientToAuthorityRPC(info, num9, null);
				return;
			}
			break;
		}
		case 4:
		{
			if (data.Length != 3)
			{
				return;
			}
			int num10;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num10))
			{
				return;
			}
			int num11;
			if (!GameEntityManager.ValidateDataType<int>(data[1], out num11))
			{
				return;
			}
			object[] array;
			if (!GameEntityManager.ValidateDataType<object[]>(data[2], out array))
			{
				return;
			}
			GameEntity gameEntityFromNetId3 = this.gameEntityManager.GetGameEntityFromNetId(num10);
			if (!gameEntityFromNetId3)
			{
				return;
			}
			SIGadget component3 = gameEntityFromNetId3.GetComponent<SIGadget>();
			if (component3)
			{
				component3.ProcessClientToAuthorityRPC(info, num11, array);
			}
			break;
		}
		case 5:
			break;
		default:
			return;
		}
	}

	[PunRPC]
	public void SIAuthorityToClientRPC(int authorityToClientRPCEnum, object[] data, PhotonMessageInfo info)
	{
		if (!this.gameEntityManager.IsValidClientRPC(info.Sender))
		{
			return;
		}
		if (data == null)
		{
			return;
		}
		SIPlayer siplayer = SIPlayer.Get(info.Sender.ActorNumber);
		if (siplayer.IsNull() || !siplayer.authorityToClientRPCLimiter.CheckCallTime(Time.unscaledTime))
		{
			return;
		}
		this.ProcessAuthorityToClientRPC(authorityToClientRPCEnum, data, info);
	}

	public void ProcessAuthorityToClientRPC(int authorityToClientRPCEnum, object[] data, PhotonMessageInfo info)
	{
		switch (authorityToClientRPCEnum)
		{
		case 3:
		{
			if (data.Length != 2)
			{
				return;
			}
			int num;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num))
			{
				return;
			}
			int num2;
			if (!GameEntityManager.ValidateDataType<int>(data[1], out num2))
			{
				return;
			}
			GameEntity gameEntityFromNetId = this.gameEntityManager.GetGameEntityFromNetId(num);
			if (!gameEntityFromNetId)
			{
				return;
			}
			SIGadget component = gameEntityFromNetId.GetComponent<SIGadget>();
			if (component)
			{
				component.ProcessAuthorityToClientRPC(info, num2, null);
				return;
			}
			break;
		}
		case 4:
		{
			if (data.Length != 3)
			{
				return;
			}
			int num3;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num3))
			{
				return;
			}
			int num4;
			if (!GameEntityManager.ValidateDataType<int>(data[1], out num4))
			{
				return;
			}
			object[] array;
			if (!GameEntityManager.ValidateDataType<object[]>(data[2], out array))
			{
				return;
			}
			GameEntity gameEntityFromNetId2 = this.gameEntityManager.GetGameEntityFromNetId(num3);
			if (!gameEntityFromNetId2)
			{
				return;
			}
			SIGadget component2 = gameEntityFromNetId2.GetComponent<SIGadget>();
			if (component2)
			{
				component2.ProcessAuthorityToClientRPC(info, num4, array);
				return;
			}
			break;
		}
		case 5:
		{
			if (data.Length != 1)
			{
				return;
			}
			Vector3 vector;
			if (!GameEntityManager.ValidateDataType<Vector3>(data[0], out vector))
			{
				return;
			}
			if (SIPlayer.LocalPlayer)
			{
				SIPlayer.LocalPlayer.TriggerIdolDepositedCelebration(vector);
				return;
			}
			break;
		}
		case 6:
			break;
		default:
			return;
		}
	}

	[PunRPC]
	public void SIClientToClientRPC(int clientToClientRPCEnum, object[] data, PhotonMessageInfo info)
	{
		if (data == null)
		{
			return;
		}
		SIPlayer siplayer = SIPlayer.Get(info.Sender.ActorNumber);
		if (siplayer.IsNull() || !siplayer.clientToClientRPCLimiter.CheckCallTime(Time.unscaledTime))
		{
			return;
		}
		this.ProcessClientToClientRPC(clientToClientRPCEnum, data, info);
	}

	public void ProcessClientToClientRPC(int clientToClientRPCEnum, object[] data, PhotonMessageInfo info)
	{
		switch (clientToClientRPCEnum)
		{
		case 0:
		{
			SIPlayer siplayer = SIPlayer.Get(info.Sender.ActorNumber);
			if (siplayer == null)
			{
				return;
			}
			if (data.Length != 8)
			{
				return;
			}
			int[] array;
			if (!GameEntityManager.ValidateDataType<int[]>(data[0], out array))
			{
				return;
			}
			int[] array2;
			if (!GameEntityManager.ValidateDataType<int[]>(data[1], out array2))
			{
				return;
			}
			bool[][] array3;
			if (!GameEntityManager.ValidateDataType<bool[][]>(data[2], out array3))
			{
				return;
			}
			int num;
			if (!GameEntityManager.ValidateDataType<int>(data[3], out num))
			{
				return;
			}
			int num2;
			if (!GameEntityManager.ValidateDataType<int>(data[4], out num2))
			{
				return;
			}
			int num3;
			if (!GameEntityManager.ValidateDataType<int>(data[5], out num3))
			{
				return;
			}
			int[] array4;
			if (!GameEntityManager.ValidateDataType<int[]>(data[6], out array4))
			{
				return;
			}
			int[] array5;
			if (!GameEntityManager.ValidateDataType<int[]>(data[7], out array5))
			{
				return;
			}
			siplayer.UpdateProgression(array, array2, array3, num, num2, num3, array4, array5);
			if (this.zoneSuperInfection != null)
			{
				this.zoneSuperInfection.RefreshStations(info.Sender.ActorNumber);
				return;
			}
			break;
		}
		case 1:
		{
			if (data.Length != 5)
			{
				return;
			}
			if (SIPlayer.Get(info.Sender.ActorNumber) == null)
			{
				return;
			}
			int num4;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num4))
			{
				return;
			}
			Vector3 vector;
			if (GameEntityManager.ValidateDataType<Vector3>(data[1], out vector))
			{
				float num5 = 10000f;
				if ((in vector).IsValid(in num5))
				{
					Vector3 vector2;
					if (GameEntityManager.ValidateDataType<Vector3>(data[2], out vector2))
					{
						num5 = 10000f;
						if ((in vector2).IsValid(in num5))
						{
							Vector3 vector3;
							if (GameEntityManager.ValidateDataType<Vector3>(data[3], out vector3))
							{
								num5 = 10000f;
								if ((in vector3).IsValid(in num5))
								{
									Quaternion quaternion;
									if (!GameEntityManager.ValidateDataType<Quaternion>(data[4], out quaternion) || !(in quaternion).IsValid())
									{
										return;
									}
									GameEntity gameEntityFromNetId = this.gameEntityManager.GetGameEntityFromNetId(num4);
									if (gameEntityFromNetId == null)
									{
										return;
									}
									if (gameEntityFromNetId.heldByActorNumber != info.Sender.ActorNumber && gameEntityFromNetId.snappedByActorNumber != info.Sender.ActorNumber)
									{
										return;
									}
									SIGadgetDashYoyo component = gameEntityFromNetId.GetComponent<SIGadgetDashYoyo>();
									if (component == null)
									{
										return;
									}
									component.RemoteThrowYoYoTarget(vector, vector2, vector3, quaternion);
									return;
								}
							}
							return;
						}
					}
					return;
				}
			}
			return;
		}
		case 2:
		{
			if (data.Length != 2)
			{
				return;
			}
			int num6;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num6))
			{
				return;
			}
			int num7;
			if (!GameEntityManager.ValidateDataType<int>(data[1], out num7))
			{
				return;
			}
			GameEntity gameEntityFromNetId2 = this.gameEntityManager.GetGameEntityFromNetId(num6);
			if (!gameEntityFromNetId2)
			{
				return;
			}
			SIGadget component2 = gameEntityFromNetId2.GetComponent<SIGadget>();
			if (component2)
			{
				component2.ProcessClientToClientRPC(info, num7, null);
				return;
			}
			break;
		}
		case 3:
		{
			if (data.Length != 3)
			{
				return;
			}
			int num8;
			if (!GameEntityManager.ValidateDataType<int>(data[0], out num8))
			{
				return;
			}
			int num9;
			if (!GameEntityManager.ValidateDataType<int>(data[1], out num9))
			{
				return;
			}
			object[] array6;
			if (!GameEntityManager.ValidateDataType<object[]>(data[2], out array6))
			{
				return;
			}
			GameEntity gameEntityFromNetId3 = this.gameEntityManager.GetGameEntityFromNetId(num8);
			if (!gameEntityFromNetId3)
			{
				return;
			}
			SIGadget component3 = gameEntityFromNetId3.GetComponent<SIGadget>();
			if (component3)
			{
				component3.ProcessClientToClientRPC(info, num9, array6);
			}
			break;
		}
		default:
			return;
		}
	}

	[ContextMenu("Spawn Debug Object")]
	private void TestSpawnGadget()
	{
		this.testSpawner.Spawn(this.gameEntityManager);
	}

	public IEnumerable<GameEntity> GetFactoryItems()
	{
		return this.techTreeSO.SpawnableEntities;
	}

	private void OnEntityRemoved(GameEntity entity)
	{
		SIGadget sigadget;
		entity.TryGetComponent<SIGadget>(out sigadget);
		if (this.zoneSuperInfection != null && sigadget != null)
		{
			this.zoneSuperInfection.RemoveGadget(sigadget);
		}
		if (sigadget == null)
		{
			return;
		}
		SIPlayer siplayer = SIPlayer.Get((int)(entity.createData & (long)((ulong)(-1))));
		if (siplayer != null && siplayer.activePlayerGadgets.Contains(entity.GetNetId()))
		{
			siplayer.activePlayerGadgets.Remove(entity.GetNetId());
		}
	}

	public long ProcessMigratedGameEntityCreateData(GameEntity entity, long createData)
	{
		if (entity.GetComponent<SIGadget>() == null)
		{
			return createData;
		}
		return (createData & -4294967296L) | ((long)SIPlayer.LocalPlayer.ActorNr & (long)((ulong)(-1)));
	}

	public bool ValidateMigratedGameEntity(int netId, int entityTypeId, Vector3 position, Quaternion rotation, long createData, int actorNr)
	{
		if (!this.IsSuperInfectionEntityType(entityTypeId) || !SuperInfectionManager.IsSuperGameMode())
		{
			return false;
		}
		SIPlayer.Get(actorNr);
		if ((createData & -9223372036854775808L) != 0L)
		{
			return false;
		}
		GameObject gameObject = this.gameEntityManager.FactoryPrefabById(entityTypeId);
		if (gameObject == null)
		{
			return false;
		}
		if (gameObject.GetComponent<SIGadget>() == null)
		{
			return false;
		}
		SIPlayer siplayer = SIPlayer.Get(actorNr);
		if (siplayer == null)
		{
			return false;
		}
		SIPlayer siplayer2 = SIPlayer.Get((int)(createData & (long)((ulong)(-1))));
		if (siplayer != siplayer2)
		{
			return false;
		}
		int num = 0;
		for (int i = 0; i < siplayer.activePlayerGadgets.Count; i++)
		{
			GameEntity gameEntityFromNetId = this.gameEntityManager.GetGameEntityFromNetId(siplayer.activePlayerGadgets[i]);
			if (((gameEntityFromNetId != null) ? gameEntityFromNetId.GetComponent<SIGadget>() : null) != null)
			{
				num++;
			}
		}
		if (num > siplayer.TotalGadgetLimit)
		{
			return false;
		}
		SIUpgradeType siupgradeType;
		if (this.techTreeSO.TryGetUpgradeTypeByEntityTypeId(entityTypeId, out siupgradeType))
		{
			bool flag = siplayer.CurrentProgression.IsUnlocked(siupgradeType);
			bool flag2 = SuperInfectionManager._ValidatePlayerHasGadgetUpgrades(createData, siplayer, siupgradeType);
			new SIUpgradeSet((int)((createData & 9223372032559808512L) >> 32));
			siplayer.GetUpgrades((SITechTreePageId)siupgradeType.GetPageId());
			if (!flag || !flag2)
			{
				return false;
			}
		}
		return true;
	}

	public bool ValidateCreateMultipleItems(int zoneId, byte[] compressedStateData, int EntityCount)
	{
		return false;
	}

	private bool IsSuperInfectionEntityType(int entityTypeId)
	{
		return this.techTreeSO.IsSpawnableEntityTypeId(entityTypeId) || this.resourceEntityTypeIds.Contains(entityTypeId) || entityTypeId == SuperInfectionManager.MonkeIdolEntityTypeId;
	}

	public bool ValidateDeserializeItem(int nedId, int entityTypeId, Vector3 position, Quaternion rotation)
	{
		return this.IsSuperInfectionEntityType(entityTypeId) && SuperInfectionManager.IsSuperGameMode();
	}

	public bool ValidateCreateItem(int nedId, int entityTypeId, Vector3 position, Quaternion rotation, long createData, int createdByEntityNetId)
	{
		this.gameEntityManager.IsAuthority();
		if (!this.IsSuperInfectionEntityType(entityTypeId) || !SuperInfectionManager.IsSuperGameMode())
		{
			return false;
		}
		SIUpgradeType siupgradeType;
		if (!this.techTreeSO.TryGetUpgradeTypeByEntityTypeId(entityTypeId, out siupgradeType))
		{
			return true;
		}
		if ((createData & -9223372036854775808L) != 0L)
		{
			return this.HasActiveTryOnDispenser;
		}
		SIPlayer siplayer = SIPlayer.Get((int)(createData & (long)((ulong)(-1))));
		if (siplayer == null)
		{
			return false;
		}
		bool flag = siplayer.CurrentProgression.IsUnlocked(siupgradeType);
		bool flag2 = SuperInfectionManager._ValidatePlayerHasGadgetUpgrades(createData, siplayer, siupgradeType);
		if (!flag || !flag2)
		{
			new SIUpgradeSet((int)((createData & 9223372032559808512L) >> 32));
			siplayer.GetUpgrades((SITechTreePageId)siupgradeType.GetPageId());
		}
		return flag && flag2;
	}

	private static bool _ValidatePlayerHasGadgetUpgrades(long createData, SIPlayer siPlayer, SIUpgradeType upgradeType)
	{
		SIUpgradeSet siupgradeSet = new SIUpgradeSet((int)((createData & 9223372032559808512L) >> 32));
		SIUpgradeSet upgrades = siPlayer.GetUpgrades((SITechTreePageId)upgradeType.GetPageId());
		return (siupgradeSet.GetBits() & ~upgrades.GetBits()) == 0;
	}

	public bool ValidateCreateItemBatchSize(int size)
	{
		return true;
	}

	public void ClearPlayerGadgets(SIPlayer siPlayer)
	{
		for (int i = siPlayer.activePlayerGadgets.Count - 1; i >= 0; i--)
		{
			if (i < siPlayer.activePlayerGadgets.Count && siPlayer.activePlayerGadgets[i] >= 0)
			{
				GameEntity gameEntityFromNetId = this.gameEntityManager.GetGameEntityFromNetId(siPlayer.activePlayerGadgets[i]);
				if (!(gameEntityFromNetId == null) && !(gameEntityFromNetId.id == GameEntityId.Invalid))
				{
					this.gameEntityManager.RequestDestroyItem(gameEntityFromNetId.id);
				}
			}
		}
		siPlayer.activePlayerGadgets.Clear();
	}

	[CompilerGenerated]
	private void <OnZoneInit>g__WhenReady|52_0()
	{
		this.progression.OnClientReady -= this.<OnZoneInit>g__WhenReady|52_0;
		SIPlayer.SetAndBroadcastProgression();
	}

	private const string preLog = "[GT/SuperInfectionManager]  ";

	private const string preErr = "[GT/SuperInfectionManager]  ERROR!!!  ";

	public GameEntityManager gameEntityManager;

	public TestSpawnGadget testSpawner;

	public PhotonView photonView;

	public XSceneRef zoneSuperInfectionRef;

	[NonSerialized]
	public SuperInfection zoneSuperInfection;

	[SerializeField]
	private SITechTreeSO techTreeSO;

	[SerializeField]
	private SIProgression progression;

	[DebugReadout]
	public static SuperInfectionManager activeSuperInfectionManager;

	public static Dictionary<GTZone, SuperInfectionManager> siManagerByZone = new Dictionary<GTZone, SuperInfectionManager>();

	private static List<VRRig> tempRigs = new List<VRRig>(20);

	private static List<VRRig> tempRigs2 = new List<VRRig>(20);

	private readonly Dictionary<SnapJointType, List<SuperInfectionSnapPoint>> allSnapPoints = new Dictionary<SnapJointType, List<SuperInfectionSnapPoint>>();

	private const float rpcProximityCheckRange = 3f;

	private bool PendingZoneInit;

	private int tryOnDispenserCount;

	private bool hasInitialized;

	private readonly HashSet<int> resourceEntityTypeIds = new HashSet<int>();

	private const int roomFXTypeCount = 5;

	private static readonly int MonkeIdolEntityTypeId = "SIMonkeIdol".GetStaticHash();

	public enum ClientToAuthorityRPC
	{
		CombinedTerminalButtonPress,
		CombinedTerminalHandScan,
		ResourceDepositDeposited,
		CallEntityRPC,
		CallEntityRPCData,
		RequestStartRoomFX
	}

	public enum RoomFXType
	{
		Underwater,
		LunarMode,
		ConstLowG,
		Bouncy,
		Supercharge
	}

	public enum AuthorityToClientRPC
	{
		TechPointGranted,
		ResourceDepositTechPointGranted,
		ResourceDepositTechPointRejected,
		CallEntityRPC,
		CallEntityRPCData,
		TriggerMonkeIdolDepositCelebration,
		StartRoomFX
	}

	public enum ClientToClientRPC
	{
		BroadcastProgression,
		LaunchDashYoyo,
		CallEntityRPC,
		CallEntityRPCData
	}
}
