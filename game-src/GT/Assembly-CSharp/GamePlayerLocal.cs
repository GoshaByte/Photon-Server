using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cysharp.Text;
using GorillaLocomotion;
using GorillaLocomotion.Climbing;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.XR;

[AddComponentMenu("GorillaTag/Game Entity/Game Player Local")]
public class GamePlayerLocal : MonoBehaviour, IDelayedExecListener
{
	private void Awake()
	{
		GamePlayerLocal.instance = this;
		this.hands = new GamePlayerLocal.HandData[2];
		this.inputData = new GamePlayerLocal.InputData[2];
		for (int i = 0; i < this.inputData.Length; i++)
		{
			this.inputData[i] = new GamePlayerLocal.InputData(32);
		}
		RoomSystem.JoinedRoomEvent += new Action(this.OnJoinRoom);
		GamePlayerLocal._LoadSnappedPlayerPrefsToCache(this.gamePlayer);
	}

	private void OnJoinRoom()
	{
		this.gamePlayer.MigrateHeldActorNumbers();
	}

	public void OnUpdateInteract()
	{
		for (int i = 0; i < this.inputData.Length; i++)
		{
			this.UpdateInput(i);
		}
		for (int j = 0; j < this.hands.Length; j++)
		{
			this.UpdateHand(this.currGameEntityManager, j);
		}
	}

	public void DebugSlotsReport(string header)
	{
		try
		{
			string text = "[SlotsReport] {0} | currManager={1} localActor={2} | slots: ";
			GameEntityManager gameEntityManager = this.currGameEntityManager;
			object obj = ((gameEntityManager != null) ? new GTZone?(gameEntityManager.zone) : null);
			Player localPlayer = PhotonNetwork.LocalPlayer;
			string text2 = string.Format(text, header, obj, (localPlayer != null) ? localPlayer.ActorNumber : (-1));
			for (int i = 0; i < 4; i++)
			{
				GameEntity gameEntity;
				GamePlayer.SlotData slotData;
				if (this.gamePlayer.TryGetSlotEntity(i, out gameEntity))
				{
					if (gameEntity != null)
					{
						string text3 = text2;
						string text4 = "[{0}: id={1} '{2}' type={3} mgr={4}] ";
						object[] array = new object[5];
						array[0] = i;
						array[1] = gameEntity.id.index;
						array[2] = gameEntity.name;
						array[3] = gameEntity.typeId;
						int num = 4;
						GameEntityManager manager = gameEntity.manager;
						array[num] = ((manager != null) ? new GTZone?(manager.zone) : null);
						text2 = text3 + string.Format(text4, array);
					}
					else
					{
						text2 += string.Format("[{0}: STALE entity returned by TryGetSlotEntity!] ", i);
					}
				}
				else if (this.gamePlayer.TryGetSlotData(i, out slotData))
				{
					string text5 = text2;
					string text6 = "[{0}: rawId={1} mgr={2} ORPHANED_SLOT_DATA] ";
					object obj2 = i;
					object obj3 = slotData.entityId.index;
					GameEntityManager entityManager = slotData.entityManager;
					text2 = text5 + string.Format(text6, obj2, obj3, (entityManager != null) ? new GTZone?(entityManager.zone) : null);
				}
				else
				{
					text2 += string.Format("[{0}: empty] ", i);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private void UpdateInput(int handIndex)
	{
		XRNode xrnode = this.GetXRNode(handIndex);
		GamePlayerLocal.InputDataMotion inputDataMotion = default(GamePlayerLocal.InputDataMotion);
		inputDataMotion.position = ControllerInputPoller.DevicePosition(xrnode);
		inputDataMotion.rotation = ControllerInputPoller.DeviceRotation(xrnode);
		inputDataMotion.velocity = ControllerInputPoller.DeviceVelocity(xrnode);
		inputDataMotion.angVelocity = ControllerInputPoller.DeviceAngularVelocity(xrnode);
		inputDataMotion.time = Time.timeAsDouble;
		this.inputData[handIndex].AddInput(inputDataMotion);
	}

	private void UpdateHand(GameEntityManager emptyHandManager, int handIndex)
	{
		GameEntityManager gameEntityManager;
		if (!this.gamePlayer.GetGrabbedGameEntityIdAndManager(handIndex, out gameEntityManager).IsValid())
		{
			this.UpdateHandEmpty(emptyHandManager, handIndex);
			return;
		}
		this.UpdateHandHolding(gameEntityManager, handIndex);
	}

	public void MigrateToEntityManager(GameEntityManager newEntityManager)
	{
		if (this.currGameEntityManager == newEntityManager && !this.pendingFullMigration)
		{
			return;
		}
		this.pendingFullMigration = false;
		this.DebugSlotsReport(string.Format("Pre-Migrate to zone={0}", (newEntityManager != null) ? new GTZone?(newEntityManager.zone) : null));
		for (int i = 0; i < 4; i++)
		{
			GamePlayer.SlotData slotData;
			if (this.gamePlayer.TryGetSlotData(i, out slotData) && !(slotData.entityManager == null) && !(slotData.entityManager == newEntityManager))
			{
				GameEntity gameEntity = slotData.entityManager.GetGameEntity(slotData.entityId);
				if (!(gameEntity == null) && gameEntity.IsScenePlaced)
				{
					slotData.entityManager.ReleaseScenePlacedHold(gameEntity);
					this.gamePlayer.ClearSlot(i);
					if (GamePlayer.IsGrabSlot(i))
					{
						this.ClearGrabbed(i);
					}
				}
			}
		}
		if (newEntityManager.IsAuthority())
		{
			this.gamePlayer.AuthorityMigrateToEntityManager(newEntityManager);
		}
		this.currGameEntityManager = newEntityManager;
		List<GameEntityCreateData> list;
		if (this.joinWithItemsSentForCurrentMigration)
		{
			this.joinWithItemsSentForCurrentMigration = false;
		}
		else if (GamePlayerLocal.TryGetMigrationRecoveryList(newEntityManager, out list))
		{
			this.currGameEntityManager.RequestMigrationRecovery(list);
		}
		this.DebugSlotsReport(string.Format("Post-Migrate to zone={0}", (newEntityManager != null) ? new GTZone?(newEntityManager.zone) : null));
	}

	public void SetGrabbed(GameEntityId gameBallId, int handIndex)
	{
		GamePlayerLocal.HandData handData = this.hands[handIndex];
		handData.gripPressedTime = (gameBallId.IsValid() ? 0.0 : handData.gripPressedTime);
		this.hands[handIndex] = handData;
		if (handIndex == 0)
		{
			EquipmentInteractor.instance.disableLeftGrab = gameBallId.IsValid();
			return;
		}
		EquipmentInteractor.instance.disableRightGrab = gameBallId.IsValid();
	}

	public void ClearGrabbedIfHeld(GameEntityId gameBallId, GameEntityManager manager)
	{
		for (int i = 0; i <= 1; i++)
		{
			if (this.gamePlayer.IsInSlot(i, gameBallId.index, manager))
			{
				this.ClearGrabbed(i);
			}
		}
	}

	public void ClearGrabbed(int handIndex)
	{
		this.SetGrabbed(GameEntityId.Invalid, handIndex);
	}

	private void UpdateStuckState()
	{
		bool flag = false;
		for (int i = 0; i < this.hands.Length; i++)
		{
			if (this.gamePlayer.GetGrabbedGameEntityId(i).IsValid())
			{
				flag = true;
				break;
			}
		}
		GTPlayer.Instance.disableMovement = flag;
	}

	private void UpdateHandEmpty(GameEntityManager gameEntityManager, int handIndex)
	{
		if (gameEntityManager == null)
		{
			bool flag = (GamePlayer.IsLeftHand(handIndex) ? (EquipmentInteractor.instance.isLeftGrabbing && ControllerInputPoller.GetGrab(XRNode.LeftHand)) : (EquipmentInteractor.instance.isRightGrabbing && ControllerInputPoller.GetGrab(XRNode.RightHand)));
			if (flag)
			{
				bool gripWasHeld = this.hands[handIndex].gripWasHeld;
			}
			GamePlayerLocal.HandData handData = this.hands[handIndex];
			handData.gripWasHeld = flag;
			this.hands[handIndex] = handData;
			return;
		}
		if (this.gamePlayer.IsGrabbingDisabled())
		{
			return;
		}
		GamePlayerLocal.HandData handData2 = this.hands[handIndex];
		bool flag2 = GamePlayer.IsLeftHand(handIndex);
		bool flag3 = (flag2 ? (EquipmentInteractor.instance.isLeftGrabbing && ControllerInputPoller.GetGrab(XRNode.LeftHand)) : (EquipmentInteractor.instance.isRightGrabbing && ControllerInputPoller.GetGrab(XRNode.RightHand)));
		double timeAsDouble = Time.timeAsDouble;
		bool flag4 = flag3 && !handData2.gripWasHeld;
		if (flag4)
		{
			handData2.gripPressedTime = timeAsDouble;
		}
		double num = timeAsDouble - handData2.gripPressedTime;
		handData2.gripWasHeld = flag3;
		bool flag5 = (flag2 ? ControllerInputPoller.GetIndexPressed(XRNode.LeftHand) : ControllerInputPoller.GetIndexPressed(XRNode.RightHand));
		if (flag5 && !handData2.gripWasHeld)
		{
			handData2.triggerPressedTime = timeAsDouble;
		}
		double num2 = timeAsDouble - handData2.triggerPressedTime;
		handData2.triggerWasHeld = flag5;
		this.hands[handIndex] = handData2;
		if (flag3 && num < 0.15000000596046448)
		{
			Transform handTransform = this.gamePlayer.GetHandTransform(handIndex);
			Vector3 position = handTransform.position;
			Vector3 vector = Vector3.Lerp(position, this.GetFingerTransform(handIndex).position, 0.5f);
			Vector3 vector2 = position;
			Quaternion rotation = handTransform.rotation;
			bool flag6;
			GameEntityId gameEntityId = gameEntityManager.TryGrabLocal(position, vector, flag2, out vector2, out flag6);
			if (flag4)
			{
				if (gameEntityId.IsValid())
				{
					gameEntityManager.GetGameEntity(gameEntityId);
				}
				else
				{
					gameEntityManager.LogGrabDiagnostics(position, flag2, handIndex);
				}
			}
			if (gameEntityId.IsValid())
			{
				Vector3 vector3 = (flag6 ? vector : position);
				Transform transform = handTransform;
				GameEntity gameEntity = gameEntityManager.GetGameEntity(gameEntityId);
				Vector3 vector4 = gameEntity.transform.position + (vector3 - vector2);
				Quaternion quaternion = gameEntity.transform.rotation;
				GameGrabbable component = gameEntity.GetComponent<GameGrabbable>();
				GameGrab gameGrab;
				if (component && component.GetBestGrabPoint(position, rotation, handIndex, out gameGrab))
				{
					vector4 = gameGrab.position;
					quaternion = gameGrab.rotation;
				}
				Vector3 vector5 = transform.InverseTransformPoint(vector4);
				Quaternion quaternion2 = Quaternion.Inverse(transform.rotation) * quaternion;
				gameEntityManager.RequestGrabEntity(gameEntityId, flag2, vector5, quaternion2);
				if (gameEntity.GetComponent<GameEntityDelayedDestroy>() == null)
				{
					GamePlayerLocal.SetGrabSlotRecoveryData(handIndex, gameEntity.typeId, gameEntity.createData, vector5, quaternion2);
					int num3 = 1 - handIndex;
					if (GamePlayer.IsGrabSlot(num3) && GamePlayerLocal.slotsRecoveryData[num3].entityTypeId == gameEntity.typeId)
					{
						GamePlayerLocal.SetSlotRecoveryData(num3, -1, 0L);
					}
				}
			}
		}
		if (flag5 && num2 < 0.15000000596046448)
		{
			Vector3 position2 = this.gamePlayer.GetHandTransform(handIndex).position;
			GameTriggerInteractable gameTriggerInteractable = null;
			float num4 = float.MaxValue;
			int num5 = 0;
			while (num5 < GameTriggerInteractable.LocalInteractableTriggers.Count && !GameTriggerInteractable.LocalInteractableTriggers[num5].triggerInteractionActive)
			{
				if (GameTriggerInteractable.LocalInteractableTriggers[num5].PointWithinInteractableArea(position2))
				{
					float magnitude = (GameTriggerInteractable.LocalInteractableTriggers[num5].interactableCenter.position - position2).magnitude;
					if (magnitude <= num4)
					{
						num4 = magnitude;
						gameTriggerInteractable = GameTriggerInteractable.LocalInteractableTriggers[num5];
					}
				}
				num5++;
			}
			if (gameTriggerInteractable != null)
			{
				gameTriggerInteractable.BeginTriggerInteraction(handIndex);
			}
		}
		if (!flag5)
		{
			this.ClearTriggerInteractables(handIndex);
		}
	}

	private void UpdateHandHolding(GameEntityManager gameEntityManager, int handIndex)
	{
		if (gameEntityManager == null)
		{
			return;
		}
		XRNode xrnode = this.GetXRNode(handIndex);
		bool flag = GamePlayer.IsLeftHand(handIndex);
		if (!(flag ? (EquipmentInteractor.instance.isLeftGrabbing && ControllerInputPoller.GetGrab(XRNode.LeftHand)) : (EquipmentInteractor.instance.isRightGrabbing && ControllerInputPoller.GetGrab(XRNode.RightHand))))
		{
			GameEntityId grabbedGameEntityId = this.gamePlayer.GetGrabbedGameEntityId(handIndex);
			GameEntity gameEntity = gameEntityManager.GetGameEntity(grabbedGameEntityId);
			GamePlayerLocal.SetSlotRecoveryData(handIndex, -1, 0L);
			GameSnappable component = gameEntity.GetComponent<GameSnappable>();
			if (component != null)
			{
				SuperInfectionSnapPoint superInfectionSnapPoint = component.BestSnapPoint();
				if (superInfectionSnapPoint != null)
				{
					gameEntityManager.RequestSnapEntity(grabbedGameEntityId, flag, superInfectionSnapPoint.jointType);
					int num;
					if (gameEntity.GetComponent<GameEntityDelayedDestroy>() == null && GameSnappable.TryGetJointToSnapIndex(superInfectionSnapPoint.jointType, out num))
					{
						GamePlayerLocal.SetSlotRecoveryData(num, gameEntity.typeId, gameEntity.createData);
						GamePlayerLocal.SaveSnapSlotsRateLimited();
					}
					return;
				}
			}
			GameDockable component2 = gameEntity.GetComponent<GameDockable>();
			if (component2 != null)
			{
				GameEntityId gameEntityId = component2.BestDock();
				if (gameEntityId != GameEntityId.Invalid)
				{
					Transform dockablePoint = component2.GetDockablePoint();
					Quaternion quaternion = Quaternion.Inverse(Quaternion.Inverse(component2.transform.rotation) * dockablePoint.rotation);
					Vector3 vector = quaternion * -component2.transform.InverseTransformPoint(dockablePoint.position);
					GameEntity gameEntity2 = gameEntityManager.GetGameEntity(gameEntityId);
					if (gameEntity2 != null)
					{
						GameDock component3 = gameEntity2.GetComponent<GameDock>();
						if (component3 != null)
						{
							Transform dockMarker = component3.dockMarker;
							Vector3 vector2 = dockMarker.transform.TransformPoint(vector);
							vector = gameEntity2.transform.InverseTransformPoint(vector2);
							Quaternion quaternion2 = dockMarker.rotation * quaternion;
							quaternion = Quaternion.Inverse(gameEntity2.transform.rotation) * quaternion2;
						}
					}
					gameEntityManager.RequestAttachEntity(grabbedGameEntityId, gameEntityId, 0, vector, quaternion);
					return;
				}
			}
			Vector3 vector3 = ControllerInputPoller.DeviceAngularVelocity(xrnode);
			Quaternion quaternion3 = ControllerInputPoller.DeviceRotation(xrnode);
			Quaternion handRotOffset = GTPlayer.Instance.GetHandRotOffset(flag);
			Transform transform = GorillaTagger.Instance.offlineVRRig.transform;
			Quaternion rotation = GTPlayer.Instance.turnParent.transform.rotation;
			GamePlayerLocal.InputData inputData = this.inputData[handIndex];
			Vector3 vector4 = inputData.GetMaxSpeed(0f, 0.05f) * inputData.GetAvgVel(0f, 0.05f).normalized;
			vector4 = rotation * vector4;
			vector4 *= transform.localScale.x * gameEntity.throwVelocity;
			vector3 = rotation * quaternion3 * handRotOffset * vector3;
			this.gamePlayer.GetGrabbedGameEntityId(handIndex);
			GorillaVelocityTracker bodyVelocityTracker = GTPlayer.Instance.bodyVelocityTracker;
			vector4 += bodyVelocityTracker.GetAverageVelocity(true, 0.05f, false);
			vector4 = Vector3.ClampMagnitude(vector4, 39.99f);
			gameEntityManager.RequestThrowEntity(grabbedGameEntityId, flag, GTPlayer.Instance.HeadCenterPosition, vector4, vector3);
		}
		this.ClearTriggerInteractables(handIndex);
	}

	private XRNode GetXRNode(int handIndex)
	{
		if (handIndex != 0)
		{
			return XRNode.RightHand;
		}
		return XRNode.LeftHand;
	}

	private Transform GetFingerTransform(int handIndex)
	{
		GorillaTagger gorillaTagger = GorillaTagger.Instance;
		Transform transform;
		if (handIndex != 0)
		{
			if (handIndex != 1)
			{
				transform = null;
			}
			else
			{
				transform = gorillaTagger.rightHandTriggerCollider.transform;
			}
		}
		else
		{
			transform = gorillaTagger.leftHandTriggerCollider.transform;
		}
		return transform;
	}

	public Vector3 GetHandVelocity(int handIndex)
	{
		Quaternion rotation = GTPlayer.Instance.turnParent.transform.rotation;
		GamePlayerLocal.InputData inputData = this.inputData[handIndex];
		Vector3 vector = inputData.GetMaxSpeed(0f, 0.05f) * inputData.GetAvgVel(0f, 0.05f).normalized;
		vector = rotation * vector;
		return vector * base.transform.localScale.x;
	}

	public Vector3 GetHandAngularVelocity(int handIndex)
	{
		object obj = ((handIndex == 0) ? 4 : 5);
		Quaternion rotation = GTPlayer.Instance.turnParent.transform.rotation;
		object obj2 = obj;
		Quaternion quaternion = ControllerInputPoller.DeviceRotation(obj2);
		Vector3 vector = ControllerInputPoller.DeviceAngularVelocity(obj2);
		return rotation * -(Quaternion.Inverse(quaternion) * vector);
	}

	public float GetHandSpeed(int handIndex)
	{
		return this.inputData[handIndex].GetMaxSpeed(0f, 0.05f);
	}

	public static bool IsHandHolding(XRNode xrNode)
	{
		return GamePlayerLocal.instance.gamePlayer.IsSlotOccupied((xrNode == XRNode.LeftHand) ? 0 : 1);
	}

	public void PlayCatchFx(bool isLeftHand)
	{
		GorillaTagger.Instance.StartVibration(isLeftHand, GorillaTagger.Instance.tapHapticStrength, 0.1f);
	}

	public void PlayThrowFx(bool isLeftHand)
	{
		GorillaTagger.Instance.StartVibration(isLeftHand, GorillaTagger.Instance.tapHapticStrength * 0.15f, 0.1f);
	}

	public void ClearTriggerInteractables(int handIndex)
	{
		for (int i = 0; i < GameTriggerInteractable.LocalInteractableTriggers.Count; i++)
		{
			if (GameTriggerInteractable.LocalInteractableTriggers[i].triggerInteractionActive && GameTriggerInteractable.LocalInteractableTriggers[i].handIndex == handIndex)
			{
				GameTriggerInteractable.LocalInteractableTriggers[i].EndTriggerInteraction();
			}
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static void SetSlotRecoveryData(int slot, int typeId, long createData)
	{
		if (!GamePlayer.IsSlot(slot))
		{
			return;
		}
		if (typeId == -2147483647)
		{
			return;
		}
		GamePlayerLocal.SlotRecoveryData slotRecoveryData = GamePlayerLocal.slotsRecoveryData[slot];
		slotRecoveryData.entityTypeId = typeId;
		slotRecoveryData.createData = createData;
		GamePlayerLocal.slotsRecoveryData[slot] = slotRecoveryData;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static void SetGrabSlotRecoveryData(int slot, int typeId, long createData, Vector3 pos, Quaternion rot)
	{
		if (!GamePlayer.IsGrabSlot(slot))
		{
			return;
		}
		GamePlayerLocal.SetSlotRecoveryData(slot, typeId, createData);
		GamePlayerLocal.GrabSlotExtraRecoveryData grabSlotExtraRecoveryData = GamePlayerLocal.grabSlotsExtraRecoveryData[slot];
		grabSlotExtraRecoveryData.pos = pos;
		grabSlotExtraRecoveryData.rot = rot;
		GamePlayerLocal.grabSlotsExtraRecoveryData[slot] = grabSlotExtraRecoveryData;
	}

	internal static void SaveSnapSlotsRateLimited()
	{
		if (GamePlayerLocal.snapSlotsSave_isQueued)
		{
			return;
		}
		if (GamePlayerLocal.snapSlotsSave_lastTime + 2f < Time.unscaledTime)
		{
			GamePlayerLocal._SaveSnapSlotsImmediately();
			return;
		}
		GamePlayerLocal.snapSlotsSave_isQueued = true;
		GTDelayedExec.Add(GamePlayerLocal.instance, 2f, 0);
	}

	void IDelayedExecListener.OnDelayedAction(int contextId)
	{
		GamePlayerLocal._SaveSnapSlotsImmediately();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void _SaveSnapSlotsImmediately()
	{
		GamePlayerLocal.snapSlotsSave_isQueued = false;
		GamePlayerLocal.snapSlotsSave_lastTime = Time.unscaledTime;
		int num = GamePlayerLocal._SnapSlotsSave_GetHash(GamePlayerLocal.slotsRecoveryData);
		if (num == GamePlayerLocal.snapSlotsSave_lastSavedHash)
		{
			return;
		}
		GamePlayerLocal.snapSlotsSave_lastSavedHash = num;
		using (Utf16ValueStringBuilder utf16ValueStringBuilder = ZString.CreateStringBuilder(true))
		{
			for (int i = 2; i <= 3; i++)
			{
				GamePlayerLocal.SlotRecoveryData slotRecoveryData = GamePlayerLocal.slotsRecoveryData[i];
				if (slotRecoveryData.entityTypeId != -1)
				{
					utf16ValueStringBuilder.Append(i);
					utf16ValueStringBuilder.Append(",");
					utf16ValueStringBuilder.Append(slotRecoveryData.entityTypeId);
					utf16ValueStringBuilder.Append(",");
					utf16ValueStringBuilder.Append(slotRecoveryData.createData);
					utf16ValueStringBuilder.Append("|");
				}
			}
			PlayerPrefs.SetString("GT_SnappedItems_V1", utf16ValueStringBuilder.ToString());
			PlayerPrefs.Save();
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void _LoadSnappedPlayerPrefsToCache(GamePlayer gamePlayer)
	{
		for (int i = 0; i < 4; i++)
		{
			GamePlayerLocal.slotsRecoveryData[i] = new GamePlayerLocal.SlotRecoveryData
			{
				entityTypeId = -1,
				createData = 0L
			};
		}
		for (int j = 0; j < 2; j++)
		{
			GamePlayerLocal.grabSlotsExtraRecoveryData[j] = new GamePlayerLocal.GrabSlotExtraRecoveryData
			{
				pos = Vector3.zero,
				rot = Quaternion.identity
			};
		}
		string[] array = PlayerPrefs.GetString("GT_SnappedItems_V1").Split('|', StringSplitOptions.RemoveEmptyEntries);
		for (int k = 0; k < array.Length; k++)
		{
			string[] array2 = array[k].Split(',', StringSplitOptions.None);
			int num;
			int num2;
			long num3;
			if (array2.Length >= 3 && int.TryParse(array2[0], out num) && num < 4 && GamePlayer.IsSnapSlot(num) && int.TryParse(array2[1], out num2) && long.TryParse(array2[2], out num3))
			{
				GamePlayerLocal.slotsRecoveryData[num] = new GamePlayerLocal.SlotRecoveryData
				{
					entityTypeId = num2,
					createData = num3
				};
			}
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int _SnapSlotsSave_GetHash(GamePlayerLocal.SlotRecoveryData[] slotsCache)
	{
		int num = 67466746;
		for (int i = 2; i <= 3; i++)
		{
			GamePlayerLocal.SlotRecoveryData slotRecoveryData = slotsCache[i];
			num = StaticHash.Compute(num, i.GetStaticHash(), slotRecoveryData.entityTypeId.GetStaticHash(), slotRecoveryData.createData.GetStaticHash());
		}
		return num;
	}

	public static bool TryGetMigrationRecoveryList(GameEntityManager newEntityManager, out List<GameEntityCreateData> out_recoveryList)
	{
		out_recoveryList = GamePlayerLocal._migrationRecoveryList;
		GamePlayerLocal._migrationRecoveryList.Clear();
		GamePlayer gamePlayer = GamePlayerLocal.instance.gamePlayer;
		for (int i = 0; i < 4; i++)
		{
			GamePlayerLocal.SlotRecoveryData slotRecoveryData = GamePlayerLocal.slotsRecoveryData[i];
			int entityTypeId = slotRecoveryData.entityTypeId;
			bool flag = entityTypeId != -1 && newEntityManager.FactoryPrefabById(entityTypeId) != null;
			GamePlayer.SlotData slotData;
			bool flag2 = gamePlayer.TryGetSlotData(i, out slotData);
			if (flag || flag2)
			{
				bool flag3 = newEntityManager != null && newEntityManager == slotData.entityManager;
				GameEntity gameEntity = (flag3 ? newEntityManager.GetGameEntity(slotData.entityId) : null);
				bool flag4 = gameEntity != null;
				int num = (flag4 ? gameEntity.typeId : (-1));
				bool flag5 = num != -1;
				bool flag6 = entityTypeId == num;
				if (!flag3 || !flag4 || !flag6)
				{
					string text = (flag ? "[GamePlayerLocal]  TryGetMigrationRecoveryList: Recovering from mismatch between migrated entities and recovery data." : "[GamePlayerLocal]  ERROR!!!  TryGetMigrationRecoveryList: UNRECOVERABLE mismatch between migrated entities and recovery data.");
					Debug.unityLogger.Log(flag ? LogType.Log : LogType.Error, text);
					if (flag)
					{
						long createData = slotRecoveryData.createData;
						if (newEntityManager.LocalValidateMigrationRecoveryItem(entityTypeId, ref createData))
						{
							bool flag7 = false;
							for (int j = 0; j < 4; j++)
							{
								GamePlayer.SlotData slotData2;
								if (j != i && gamePlayer.TryGetSlotData(j, out slotData2) && !(slotData2.entityManager == null))
								{
									GameEntity gameEntity2 = slotData2.entityManager.GetGameEntity(slotData2.entityId);
									if (gameEntity2 != null && gameEntity2.typeId == entityTypeId)
									{
										flag7 = true;
										break;
									}
								}
							}
							if (flag7)
							{
								GamePlayerLocal.SetSlotRecoveryData(i, -1, 0L);
							}
							else
							{
								GamePlayerLocal._migrationRecoveryList.Add(new GameEntityCreateData
								{
									entityTypeId = entityTypeId,
									position = (GamePlayer.IsGrabSlot(i) ? GamePlayerLocal.grabSlotsExtraRecoveryData[i].pos : Vector3.zero),
									rotation = (GamePlayer.IsGrabSlot(i) ? GamePlayerLocal.grabSlotsExtraRecoveryData[i].rot : Quaternion.identity),
									createData = createData,
									createdByEntityId = -1,
									slotIndex = i
								});
							}
						}
					}
				}
			}
		}
		return GamePlayerLocal._migrationRecoveryList.Count > 0;
	}

	private const string preLog = "[GamePlayerLocal]  ";

	private const string preErr = "[GamePlayerLocal]  ERROR!!!  ";

	public GamePlayer gamePlayer;

	private GamePlayerLocal.HandData[] hands;

	public const int MAX_INPUT_HISTORY = 32;

	private GamePlayerLocal.InputData[] inputData;

	private const string SNAP_SLOTS_SAVE_KEY = "GT_SnappedItems_V1";

	private const float SNAP_SLOTS_SAVE__INTERVAL = 2f;

	[OnEnterPlay_Set(false)]
	private static bool snapSlotsSave_isQueued;

	[OnEnterPlay_Set(0)]
	private static int snapSlotsSave_lastSavedHash;

	[OnEnterPlay_Set(0)]
	private static int snapSlotsSave_frameWhenQueued;

	[OnEnterPlay_Set(0f)]
	private static float snapSlotsSave_lastTime;

	private static readonly GamePlayerLocal.SlotRecoveryData[] slotsRecoveryData = new GamePlayerLocal.SlotRecoveryData[4];

	private static readonly GamePlayerLocal.GrabSlotExtraRecoveryData[] grabSlotsExtraRecoveryData = new GamePlayerLocal.GrabSlotExtraRecoveryData[2];

	[OnEnterPlay_SetNull]
	public static volatile GamePlayerLocal instance;

	[NonSerialized]
	public GameEntityManager currGameEntityManager;

	[NonSerialized]
	internal bool joinWithItemsSentForCurrentMigration;

	[NonSerialized]
	internal bool pendingFullMigration;

	private static readonly List<GameEntityCreateData> _migrationRecoveryList = new List<GameEntityCreateData>(4);

	private enum HandGrabState
	{
		Empty,
		Holding
	}

	private struct HandData
	{
		public GamePlayerLocal.HandGrabState grabState;

		public bool gripWasHeld;

		public bool triggerWasHeld;

		public double gripPressedTime;

		public double triggerPressedTime;
	}

	public struct InputDataMotion
	{
		public double time;

		public Vector3 position;

		public Quaternion rotation;

		public Vector3 velocity;

		public Vector3 angVelocity;
	}

	public class InputData
	{
		public InputData(int maxInputs)
		{
			this.maxInputs = maxInputs;
			this.inputMotionHistory = new List<GamePlayerLocal.InputDataMotion>(maxInputs);
		}

		public void AddInput(GamePlayerLocal.InputDataMotion data)
		{
			if (this.inputMotionHistory.Count >= this.maxInputs)
			{
				this.inputMotionHistory.RemoveAt(0);
			}
			this.inputMotionHistory.Add(data);
		}

		public float GetMaxSpeed(float ignoreRecent, float window)
		{
			double timeAsDouble = Time.timeAsDouble;
			double num = timeAsDouble - (double)ignoreRecent - (double)window;
			double num2 = timeAsDouble - (double)ignoreRecent;
			float num3 = 0f;
			for (int i = this.inputMotionHistory.Count - 1; i >= 0; i--)
			{
				GamePlayerLocal.InputDataMotion inputDataMotion = this.inputMotionHistory[i];
				if (inputDataMotion.time <= num2)
				{
					if (inputDataMotion.time < num)
					{
						break;
					}
					float sqrMagnitude = inputDataMotion.velocity.sqrMagnitude;
					if (sqrMagnitude > num3)
					{
						num3 = sqrMagnitude;
					}
				}
			}
			return Mathf.Sqrt(num3);
		}

		public Vector3 GetAvgVel(float ignoreRecent, float window)
		{
			double timeAsDouble = Time.timeAsDouble;
			double num = timeAsDouble - (double)ignoreRecent - (double)window;
			double num2 = timeAsDouble - (double)ignoreRecent;
			Vector3 vector = Vector3.zero;
			int num3 = 0;
			for (int i = this.inputMotionHistory.Count - 1; i >= 0; i--)
			{
				GamePlayerLocal.InputDataMotion inputDataMotion = this.inputMotionHistory[i];
				if (inputDataMotion.time <= num2)
				{
					if (inputDataMotion.time < num)
					{
						break;
					}
					vector += inputDataMotion.velocity;
					num3++;
				}
			}
			if (num3 == 0)
			{
				return Vector3.zero;
			}
			return vector / (float)num3;
		}

		public int maxInputs;

		public List<GamePlayerLocal.InputDataMotion> inputMotionHistory;
	}

	public struct SlotRecoveryData
	{
		public int entityTypeId;

		public long createData;
	}

	public struct GrabSlotExtraRecoveryData
	{
		public Vector3 pos;

		public Quaternion rot;
	}
}
