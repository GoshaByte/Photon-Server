using System;
using System.Collections.Generic;
using GorillaLocomotion;
using GorillaNetworking;
using GorillaTagScripts;
using Photon.Pun;
using UnityEngine;

public class TeleportStationManager : MonoBehaviour
{
	public static TeleportStationManager Instance
	{
		get
		{
			return TeleportStationManager.__instance;
		}
	}

	private void Awake()
	{
		if (TeleportStationManager.__instance != null)
		{
			return;
		}
		TeleportStationManager.__instance = this;
	}

	public static void Initialize(GameObject fPersonEffect, GameObject thirdPersonEffectStart, GameObject thirdPersonEffectEnd)
	{
		if (TeleportStationManager.__instance.ready)
		{
			return;
		}
		TeleportStationManager.__instance.firstPersonEffect = Object.Instantiate<GameObject>(fPersonEffect, TeleportStationManager.__instance.transform);
		TeleportStationManager.__instance.thirdPersonEffectStarts = new GameObject[20];
		TeleportStationManager.__instance.thirdPersonEffectEnds = new GameObject[20];
		for (int i = 0; i < 20; i++)
		{
			TeleportStationManager.__instance.thirdPersonEffectStarts[i] = Object.Instantiate<GameObject>(thirdPersonEffectStart, TeleportStationManager.__instance.transform);
			TeleportStationManager.__instance.thirdPersonEffectEnds[i] = Object.Instantiate<GameObject>(thirdPersonEffectEnd, TeleportStationManager.__instance.transform);
		}
		TeleportStationManager.__instance.effectsIndex = 0;
		TeleportStationManager.__instance.ready = true;
	}

	private void Update()
	{
		if (this.firstPersonTPort != null)
		{
			this.firstPersonTPort.Tick(Time.deltaTime, base.gameObject);
			if (this.firstPersonTPort.Done)
			{
				this.firstPersonTPort = null;
			}
		}
		for (int i = this.thirdPersonTPort.Count - 1; i >= 0; i--)
		{
			this.thirdPersonTPort[i].Tick(Time.deltaTime);
			if (this.thirdPersonTPort[i].Done)
			{
				this.thirdPersonTPort.RemoveAt(i);
			}
		}
	}

	public void ThirdPersonTeleport(VRRig rig, int effectTime)
	{
		this.thirdPersonTPort.Add(new TeleportStationManager.TPTPort(rig, effectTime, this.thirdPersonEffectStarts[this.effectsIndex], this.thirdPersonEffectEnds[this.effectsIndex]));
		this.effectsIndex = (this.effectsIndex + 1) % 20;
	}

	public void FirstPersonTeleport(Vector3 targetPos, float targetRot, Vector3 targetSlop, GTZone teleportToZone, GorillaFriendCollider sourceFriendCollider, GorillaFriendCollider destinationFriendCollider, GorillaNetworkJoinTrigger destinationJoinTrigger, int effectTime)
	{
		if (this.firstPersonTPort != null)
		{
			return;
		}
		this.firstPersonTPort = new TeleportStationManager.FPTPort(targetPos, targetRot, targetSlop, teleportToZone, sourceFriendCollider, destinationFriendCollider, destinationJoinTrigger, effectTime, this.firstPersonEffect);
	}

	private static TeleportStationManager __instance;

	private const int _3RD_PERSON_EFFECTS_CACHE_SIZE = 20;

	private GameObject[] thirdPersonEffectStarts = new GameObject[20];

	private GameObject[] thirdPersonEffectEnds = new GameObject[20];

	private GameObject firstPersonEffect;

	private int effectsIndex;

	private TeleportStationManager.FPTPort firstPersonTPort;

	private List<TeleportStationManager.TPTPort> thirdPersonTPort = new List<TeleportStationManager.TPTPort>();

	private bool ready;

	public class FPTPort
	{
		public FPTPort(Vector3 targetPos, float targetRot, Vector3 targetSlop, GTZone teleportToZone, GorillaFriendCollider sourceFriendCollider, GorillaFriendCollider destinationFriendCollider, GorillaNetworkJoinTrigger destinationJoinTrigger, int effectTime, GameObject firstPersonEffect)
		{
			this.targetPos = targetPos;
			this.targetRot = targetRot;
			this.targetSlop = targetSlop;
			this.teleportToZone = teleportToZone;
			this.sourceFriendCollider = sourceFriendCollider;
			this.destinationFriendCollider = destinationFriendCollider;
			this.destinationJoinTrigger = destinationJoinTrigger;
			this.effectTime = (float)effectTime;
			this.effectTimeRemains = (float)effectTime;
			this.firstPersonEffect = firstPersonEffect;
		}

		public int Phase
		{
			get
			{
				return this.phase;
			}
		}

		public float EffectTimeRemains
		{
			get
			{
				return this.effectTimeRemains;
			}
		}

		public bool Done
		{
			get
			{
				return this.phase > 3;
			}
		}

		public void Tick(float deltaTime, GameObject go)
		{
			GTPlayer instance = GTPlayer.Instance;
			if (instance == null)
			{
				Debug.LogError("[TeleportStation] GTPlayer.Instance is null.");
				return;
			}
			switch (this.phase)
			{
			case 0:
				instance.disableMovement = true;
				instance.SetGravityOverride(go, null);
				this.firstPersonEffect.transform.parent = Camera.main.transform;
				this.firstPersonEffect.transform.localPosition = Vector3.zero;
				this.firstPersonEffect.SetActive(true);
				this.phase++;
				break;
			case 1:
				if (this.effectTimeRemains < this.effectTime / 2f)
				{
					Physics.SyncTransforms();
					this.phase++;
				}
				break;
			case 2:
				this.targetPos.x = this.targetPos.x + Random.Range(-this.targetSlop.x, this.targetSlop.x);
				this.targetPos.z = this.targetPos.z + Random.Range(-this.targetSlop.z, this.targetSlop.z);
				this.phase++;
				instance.TeleportTo(this.targetPos, Quaternion.Euler(0f, this.targetRot + Random.Range(-this.targetSlop.y, this.targetSlop.y), 0f), false, true);
				if (this.teleportToZone != GTZone.none)
				{
					ZoneManagement.SetActiveZone(this.teleportToZone);
				}
				GTPlayerTransform.Instance.ClearAllGravityZones();
				if (NetworkSystem.Instance.InRoom)
				{
					int num = this.LowestActorNumberInFriendCollider();
					if (!NetworkSystem.Instance.SessionIsPrivate && num == NetworkSystem.Instance.LocalPlayer.ActorNumber)
					{
						this.SetupFriendGroup(this.sourceFriendCollider, this.destinationFriendCollider, true);
						RoomSystem.SendElevatorFollowCommand(PhotonNetworkController.Instance.shuffler, PhotonNetworkController.Instance.keyStr, this.sourceFriendCollider, this.destinationFriendCollider);
						PhotonNetwork.SendAllOutgoingCommands();
						if (FriendshipGroupDetection.Instance.IsInParty)
						{
							PhotonNetworkController.Instance.AttemptToJoinPublicRoom(this.destinationJoinTrigger, JoinType.ForceJoinWithParty, null, false);
						}
						else
						{
							PhotonNetworkController.Instance.AttemptToJoinPublicRoom(this.destinationJoinTrigger, JoinType.JoinWithNearby, null, false);
						}
					}
				}
				else
				{
					this.SetupFriendGroup(this.sourceFriendCollider, this.destinationFriendCollider, false);
					PhotonNetworkController.Instance.AttemptToJoinPublicRoom(this.destinationJoinTrigger, JoinType.JoinWithNearby, null, false);
				}
				break;
			case 3:
				if (this.effectTimeRemains <= 0f)
				{
					this.firstPersonEffect.SetActive(false);
					this.firstPersonEffect.transform.parent = go.transform;
					this.firstPersonEffect.transform.localPosition = Vector3.zero;
					instance.disableMovement = false;
					instance.UnsetGravityOverride(go);
					this.phase++;
				}
				break;
			}
			this.effectTimeRemains -= deltaTime;
		}

		private int LowestActorNumberInFriendCollider()
		{
			this.sourceFriendCollider.RefreshPlayersWithinBounds();
			this.destinationFriendCollider.RefreshPlayersWithinBounds();
			int num = int.MaxValue;
			NetPlayer[] allNetPlayers = NetworkSystem.Instance.AllNetPlayers;
			for (int i = 0; i < allNetPlayers.Length; i++)
			{
				if (num > allNetPlayers[i].ActorNumber && (this.sourceFriendCollider.playerIDsCurrentlyTouching.Contains(allNetPlayers[i].UserId) || this.destinationFriendCollider.playerIDsCurrentlyTouching.Contains(allNetPlayers[i].UserId)))
				{
					num = allNetPlayers[i].ActorNumber;
				}
			}
			return num;
		}

		private void SetupFriendGroup(GorillaFriendCollider source, GorillaFriendCollider destination, bool refreshFriendList = false)
		{
			if (refreshFriendList)
			{
				PhotonNetworkController.Instance.SetFriendIDList(source.playerIDsCurrentlyTouching);
				PhotonNetworkController.Instance.AddFriendIDs(destination.playerIDsCurrentlyTouching);
			}
			PhotonNetworkController.Instance.shuffler = Random.Range(0, 99).ToString().PadLeft(2, '0') + Random.Range(0, 99999999).ToString().PadLeft(8, '0');
			PhotonNetworkController.Instance.keyStr = Random.Range(0, 99999999).ToString().PadLeft(8, '0');
		}

		private Vector3 targetPos;

		private float targetRot;

		private Vector3 targetSlop;

		private GTZone teleportToZone;

		private GorillaFriendCollider sourceFriendCollider;

		private GorillaFriendCollider destinationFriendCollider;

		private GorillaNetworkJoinTrigger destinationJoinTrigger;

		private float effectTime;

		private float effectTimeRemains;

		private GameObject firstPersonEffect;

		private int phase;
	}

	public class TPTPort
	{
		public TPTPort(VRRig rig, int effectTime, GameObject startEffect, GameObject endEffect)
		{
			this.rig = rig;
			this.effectTimeRemains = (float)effectTime;
			this.startEffect = startEffect;
			this.endEffect = endEffect;
		}

		public float EffectTimeRemains
		{
			get
			{
				return this.effectTimeRemains;
			}
		}

		public bool Done
		{
			get
			{
				return this.phase > 1;
			}
		}

		public void Tick(float deltaTime)
		{
			int num = this.phase;
			if (num != 0)
			{
				if (num == 1)
				{
					if (this.effectTimeRemains <= 0f)
					{
						this.rig.ReactivateAllRenderers();
						this.endEffect.transform.position = this.rig.transform.position;
						this.endEffect.SetActive(true);
						this.phase++;
					}
				}
			}
			else
			{
				this.rig.DeactivateAllRenderers();
				this.startEffect.transform.position = this.rig.transform.position;
				this.startEffect.SetActive(true);
				this.phase++;
			}
			this.effectTimeRemains -= deltaTime;
		}

		private VRRig rig;

		private float effectTimeRemains;

		private GameObject startEffect;

		private GameObject endEffect;

		private int phase;
	}
}
