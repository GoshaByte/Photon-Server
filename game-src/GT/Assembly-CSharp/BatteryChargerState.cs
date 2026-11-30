using System;
using GorillaExtensions;
using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(XSceneRefTarget))]
[AddComponentMenu("GorillaTag/Environment/Battery Charger State")]
public class BatteryChargerState : NetworkComponent
{
	internal event Action onChargeChanged;

	internal event Action onFullyCharged;

	internal event Action<int> onEventPhaseChanged;

	internal float CurrentCharge
	{
		get
		{
			return this.currentCharge;
		}
	}

	internal float MaxCharge
	{
		get
		{
			return this.maxCharge;
		}
	}

	internal float ChargePercent
	{
		get
		{
			if (this.maxCharge <= 0f)
			{
				return 0f;
			}
			return this.currentCharge / this.maxCharge;
		}
	}

	internal float ChargePerCrankDegree
	{
		get
		{
			return this.chargePerCrankDegree;
		}
	}

	internal int EventPhase
	{
		get
		{
			return this.eventPhase;
		}
	}

	private int LocalActorNr
	{
		get
		{
			if (PhotonNetwork.LocalPlayer == null)
			{
				return -1;
			}
			return PhotonNetwork.LocalPlayer.ActorNumber;
		}
	}

	public void SetChargePerCrankDegree(float chargeRate)
	{
		this.chargePerCrankDegree = chargeRate;
	}

	protected override void Awake()
	{
		base.Awake();
		for (int i = 0; i < 20; i++)
		{
			this.crankSyncs[i].holderActorNr = -1;
		}
	}

	private void Update()
	{
		if (this.activeCrankerCount <= 0 && this.currentCharge > 0f)
		{
			this.currentCharge = Mathf.Max(0f, this.currentCharge - this.drainPerSecond * Time.deltaTime);
			Action action = this.onChargeChanged;
			if (action != null)
			{
				action();
			}
		}
		this.activeCrankerCount = 0;
		for (int i = 0; i < 20; i++)
		{
			if (this.crankSyncs[i].holderActorNr != -1)
			{
				this.activeCrankerCount++;
			}
		}
	}

	internal void UpdateLocalCrankState(int crankIndex, bool isLeftHand, float angle)
	{
		if (crankIndex < 0 || crankIndex >= 20)
		{
			return;
		}
		ref BatteryChargerState.CrankSyncState ptr = ref this.crankSyncs[crankIndex];
		int localActorNr = this.LocalActorNr;
		if (ptr.holderActorNr == localActorNr)
		{
			ptr.isLeftHand = isLeftHand;
			ptr.angle = angle;
		}
	}

	internal static VRRig FindRigForActor(int actorNr)
	{
		RigContainer rigContainer;
		if (VRRigCache.Instance.TryGetVrrig(actorNr, out rigContainer))
		{
			return rigContainer.Rig;
		}
		return null;
	}

	internal bool NotifyCrankGrabbed(int crankIndex, bool isLeftHand)
	{
		if (crankIndex < 0 || crankIndex >= 20)
		{
			return false;
		}
		ref BatteryChargerState.CrankSyncState ptr = ref this.crankSyncs[crankIndex];
		if (ptr.holderActorNr != -1)
		{
			return false;
		}
		ptr.holderActorNr = this.LocalActorNr;
		this.pendingGrabTime[crankIndex] = Time.time;
		if (PhotonNetwork.InRoom)
		{
			base.SendRPC("RPC_BatteryMessage", RpcTarget.MasterClient, new object[]
			{
				isLeftHand ? 0 : 1,
				(byte)crankIndex,
				0f
			});
		}
		return true;
	}

	internal void NotifyCrankReleased(int crankIndex, float finalAngle)
	{
		if (crankIndex < 0 || crankIndex >= 20)
		{
			return;
		}
		this.FlushCrankRPC();
		BatteryChargerState.CrankSyncState[] array = this.crankSyncs;
		array[crankIndex].holderActorNr = -1;
		array[crankIndex].angle = finalAngle;
		this.pendingGrabTime[crankIndex] = 0f;
		if (PhotonNetwork.InRoom)
		{
			base.SendRPC("RPC_BatteryMessage", RpcTarget.All, new object[]
			{
				2,
				(byte)crankIndex,
				finalAngle
			});
		}
	}

	internal void NotifyCrankInput(int crankIndex, float degrees)
	{
		if (crankIndex < 0 || crankIndex >= 20)
		{
			return;
		}
		float num = Mathf.Abs(degrees) * this.chargePerCrankDegree;
		if (num <= 0f)
		{
			return;
		}
		float num2 = this.currentCharge;
		this.currentCharge = Mathf.Clamp(this.currentCharge + num, 0f, this.maxCharge);
		Action action = this.onChargeChanged;
		if (action != null)
		{
			action();
		}
		if (num2 < this.maxCharge && this.currentCharge >= this.maxCharge)
		{
			Action action2 = this.onFullyCharged;
			if (action2 != null)
			{
				action2();
			}
		}
		if (PhotonNetwork.InRoom)
		{
			this.pendingCrankCharge = this.currentCharge;
			this.pendingCrankIndex = crankIndex;
			if (Time.time >= this.nextCrankRPCTimestamp)
			{
				this.FlushCrankRPC();
			}
		}
	}

	private void FlushCrankRPC()
	{
		if (this.pendingCrankIndex < 0 || this.pendingCrankCharge <= 0f)
		{
			return;
		}
		base.SendRPC("RPC_BatteryMessage", RpcTarget.MasterClient, new object[]
		{
			3,
			(byte)this.pendingCrankIndex,
			this.pendingCrankCharge
		});
		this.nextCrankRPCTimestamp = Time.time + 1f;
		this.pendingCrankIndex = -1;
	}

	public void DisableNetworking()
	{
		this.m_disableNetworking = true;
	}

	public void EnableNetworking()
	{
		this.m_disableNetworking = false;
	}

	[PunRPC]
	public void RPC_BatteryMessage(byte msgType, byte crankIndex, float floatParam, PhotonMessageInfo info)
	{
		if (this.m_disableNetworking)
		{
			return;
		}
		MonkeAgent.IncrementRPCCall(info, "RPC_BatteryMessage");
		if (crankIndex >= 20)
		{
			return;
		}
		switch (msgType)
		{
		case 0:
		case 1:
		{
			if (!PhotonNetwork.IsMasterClient)
			{
				return;
			}
			ref BatteryChargerState.CrankSyncState ptr = ref this.crankSyncs[(int)crankIndex];
			if (ptr.holderActorNr == -1)
			{
				ptr.holderActorNr = info.Sender.ActorNumber;
				ptr.isLeftHand = msgType == 0;
				return;
			}
			break;
		}
		case 2:
		{
			ref BatteryChargerState.CrankSyncState ptr2 = ref this.crankSyncs[(int)crankIndex];
			if (ptr2.holderActorNr == info.Sender.ActorNumber)
			{
				ptr2.holderActorNr = -1;
				ptr2.angle = floatParam.ClampSafe(-360f, 360f);
				return;
			}
			break;
		}
		case 3:
		{
			if (!PhotonNetwork.IsMasterClient)
			{
				return;
			}
			if (this.crankSyncs[(int)crankIndex].holderActorNr != info.Sender.ActorNumber)
			{
				return;
			}
			float num = this.currentCharge;
			this.currentCharge = floatParam.ClampSafe(0f, this.maxCharge);
			Action action = this.onChargeChanged;
			if (action != null)
			{
				action();
			}
			if (num < this.maxCharge && this.currentCharge >= this.maxCharge)
			{
				Action action2 = this.onFullyCharged;
				if (action2 == null)
				{
					return;
				}
				action2();
			}
			break;
		}
		default:
			return;
		}
	}

	public void SetEventPhase(int phase)
	{
		if ((PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient) || phase == this.eventPhase)
		{
			return;
		}
		this.eventPhase = phase;
		Action<int> action = this.onEventPhaseChanged;
		if (action == null)
		{
			return;
		}
		action(phase);
	}

	protected override void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		if (this.m_disableNetworking)
		{
			return;
		}
		stream.SendNext(this.currentCharge);
		stream.SendNext(this.eventPhase);
		for (int i = 0; i < 20; i++)
		{
			stream.SendNext(this.crankSyncs[i].holderActorNr);
			stream.SendNext(this.crankSyncs[i].isLeftHand);
			stream.SendNext(this.crankSyncs[i].angle);
		}
	}

	protected override void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		if (!info.Sender.IsMasterClient || this.m_disableNetworking)
		{
			return;
		}
		float num = (float)stream.ReceiveNext();
		int num2 = (int)stream.ReceiveNext();
		int localActorNr = this.LocalActorNr;
		int i = 0;
		while (i < 20)
		{
			int num3 = (int)stream.ReceiveNext();
			bool flag = (bool)stream.ReceiveNext();
			float num4 = (float)stream.ReceiveNext();
			if (this.pendingGrabTime[i] <= 0f || this.crankSyncs[i].holderActorNr != localActorNr)
			{
				goto IL_00D7;
			}
			if (num3 == localActorNr)
			{
				this.pendingGrabTime[i] = 0f;
				goto IL_00D7;
			}
			if (num3 != -1)
			{
				this.pendingGrabTime[i] = 0f;
				goto IL_00D7;
			}
			if (Time.time - this.pendingGrabTime[i] > 1f)
			{
				this.pendingGrabTime[i] = 0f;
				goto IL_00D7;
			}
			IL_0113:
			i++;
			continue;
			IL_00D7:
			this.crankSyncs[i].holderActorNr = num3;
			this.crankSyncs[i].isLeftHand = flag;
			this.crankSyncs[i].angle = num4;
			goto IL_0113;
		}
		bool flag2 = false;
		for (int j = 0; j < 20; j++)
		{
			if (this.crankSyncs[j].holderActorNr == localActorNr)
			{
				flag2 = true;
				break;
			}
		}
		if (!flag2)
		{
			this.currentCharge = num;
		}
		Action action = this.onChargeChanged;
		if (action != null)
		{
			action();
		}
		if (num2 != this.eventPhase)
		{
			this.eventPhase = num2;
			Action<int> action2 = this.onEventPhaseChanged;
			if (action2 == null)
			{
				return;
			}
			action2(this.eventPhase);
		}
	}

	internal const int MAX_CRANKS = 20;

	[Header("Charging")]
	[Tooltip("Charge added per degree of crank rotation (across all cranks)")]
	[SerializeField]
	private float chargePerCrankDegree = 0.001f;

	[Tooltip("Charge drains at this rate per second when no one is cranking")]
	[SerializeField]
	private float drainPerSecond = 0.02f;

	[Tooltip("Maximum charge level (0 to 1)")]
	[SerializeField]
	private float maxCharge = 1f;

	private float currentCharge;

	private int activeCrankerCount;

	private int eventPhase = -1;

	internal BatteryChargerState.CrankSyncState[] crankSyncs = new BatteryChargerState.CrankSyncState[20];

	private const float GRAB_GRACE_PERIOD = 1f;

	private float[] pendingGrabTime = new float[20];

	private const float CRANK_RPC_INTERVAL = 1f;

	private float nextCrankRPCTimestamp;

	private float pendingCrankCharge;

	private int pendingCrankIndex = -1;

	private bool m_disableNetworking;

	internal struct CrankSyncState
	{
		public int holderActorNr;

		public bool isLeftHand;

		public float angle;
	}

	private enum BatteryMsg : byte
	{
		CrankGrabLeft,
		CrankGrabRight,
		CrankRelease,
		CrankInput
	}
}
