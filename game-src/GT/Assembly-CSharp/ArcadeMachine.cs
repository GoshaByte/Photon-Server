using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class ArcadeMachine : NetworkComponent
{
	protected override void Awake()
	{
		base.Awake();
		this.audioSource = base.GetComponent<AudioSource>();
		this.gameSimulator = base.GetComponent<IArcadeSimulator>();
	}

	protected override void Start()
	{
		base.Start();
		RoomSystem.JoinedRoomEvent += new Action(this.OnJoinedRoom);
		RoomSystem.PlayerJoinedEvent += new Action<NetPlayer>(this.OnPlayerEnteredRoom);
	}

	internal override void OnEnable()
	{
		base.OnEnable();
	}

	internal override void OnDisable()
	{
		base.OnDisable();
	}

	[PunRPC]
	private void ArcadeGame_JoinGameData_RPC(double anchorFrameTimestamp, int anchorFrame, object[] frameSerialized, PhotonMessageInfo info)
	{
		MonkeAgent.IncrementRPCCall(info, "ArcadeGame_JoinGameData_RPC");
		if (!info.Sender.IsMasterClient || !double.IsFinite(anchorFrameTimestamp) || frameSerialized == null)
		{
			return;
		}
		this.gameSimulator.JoinGameInProgress(anchorFrameTimestamp, anchorFrame, frameSerialized);
	}

	private void OnJoinedRoom()
	{
		this.gameSimulator.StartGame();
	}

	private void OnPlayerEnteredRoom(NetPlayer newPlayer)
	{
		if (PhotonNetwork.IsMasterClient)
		{
			double num;
			int num2;
			object[] array;
			this.gameSimulator.FinalizeJoinGameData(out num, out num2, out array);
			base.SendRPC("ArcadeGame_JoinGameData_RPC", newPlayer, new object[] { num, num2, array });
		}
	}

	public void BroadcastGameState()
	{
		if (!PhotonNetwork.IsMasterClient)
		{
			return;
		}
		double num;
		int num2;
		object[] array;
		this.gameSimulator.FinalizeJoinGameData(out num, out num2, out array);
		foreach (Player player in PhotonNetwork.PlayerList)
		{
			if (!player.IsLocal)
			{
				base.SendRPC("ArcadeGame_JoinGameData_RPC", player, new object[] { num, num2, array });
			}
		}
	}

	protected override void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
	}

	protected override void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
	}

	private void Update()
	{
		if (Time.time > this.nextBroadcastTimestamp)
		{
			bool flag = this.nextBroadcastTimestamp != 0f && PhotonNetwork.IsMasterClient;
			this.nextBroadcastTimestamp = Time.time + this.broadcastInterval;
			if (flag)
			{
				this.BroadcastGameState();
			}
		}
	}

	[SerializeField]
	private CallLimiter soundCallLimit;

	private int buttonsStateValue;

	private AudioSource audioSource;

	private int audioSourcePriority;

	private ArcadeGame arcadeGameInstance;

	private IArcadeSimulator gameSimulator;

	[SerializeField]
	private float broadcastInterval;

	private float nextBroadcastTimestamp;
}
