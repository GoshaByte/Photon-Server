using System;
using System.Collections.Generic;
using GorillaExtensions;
using GorillaNetworking;
using Photon.Pun;
using UnityEngine;

public class FreeHoverboardManager : NetworkSceneObject
{
	public static FreeHoverboardManager instance { get; private set; }

	private FreeHoverboardManager.DataPerPlayer GetOrCreatePlayerData(int actorNumber)
	{
		FreeHoverboardManager.DataPerPlayer dataPerPlayer;
		if (!this.perPlayerData.TryGetValue(actorNumber, out dataPerPlayer))
		{
			dataPerPlayer = default(FreeHoverboardManager.DataPerPlayer);
			dataPerPlayer.Init(actorNumber, this.freeBoardPool);
			this.perPlayerData.Add(actorNumber, dataPerPlayer);
		}
		return dataPerPlayer;
	}

	private void Awake()
	{
		FreeHoverboardManager.instance = this;
		for (int i = 0; i < 20; i++)
		{
			FreeHoverboardInstance freeHoverboardInstance = Object.Instantiate<FreeHoverboardInstance>(this.freeHoverboardPrefab);
			freeHoverboardInstance.gameObject.SetActive(false);
			this.freeBoardPool.Push(freeHoverboardInstance);
			this.allBoards.Add(freeHoverboardInstance);
		}
		this.cachedLocalActorNumber = FreeHoverboardManager.LocalActorNumber;
		NetworkSystem.Instance.OnPlayerLeft += this.OnPlayerLeftRoom;
		NetworkSystem.Instance.OnReturnedToSinglePlayer += this.OnLeftRoom;
		NetworkSystem.Instance.OnMultiplayerStarted += this.OnLocalActorNumberMayHaveChanged;
	}

	private static int LocalActorNumber
	{
		get
		{
			NetPlayer localPlayer = NetworkSystem.Instance.LocalPlayer;
			if (localPlayer == null)
			{
				return 0;
			}
			return localPlayer.ActorNumber;
		}
	}

	public static string GetSkinDisplayName(int skinActorNumber)
	{
		if (skinActorNumber == 0 || CosmeticsController.instance == null)
		{
			return null;
		}
		NetPlayer localPlayer = NetworkSystem.Instance.LocalPlayer;
		VRRig vrrig;
		if (localPlayer != null && skinActorNumber == localPlayer.ActorNumber)
		{
			vrrig = VRRig.LocalRig;
		}
		else
		{
			NetPlayer netPlayerByID = NetworkSystem.Instance.GetNetPlayerByID(skinActorNumber);
			RigContainer rigContainer;
			if (netPlayerByID == null || !VRRigCache.Instance.TryGetVrrig(netPlayerByID, out rigContainer))
			{
				return null;
			}
			vrrig = rigContainer.Rig;
		}
		CosmeticsController.CosmeticSet cosmeticSet = ((vrrig != null) ? vrrig.mergedSet : null);
		string text = ((cosmeticSet != null) ? cosmeticSet.items[32].displayName : null);
		if (!string.IsNullOrEmpty(text) && !(text == "NOTHING"))
		{
			return text;
		}
		return null;
	}

	private void RevertSkinsOwnedBy(int skinActorNumber)
	{
		foreach (FreeHoverboardInstance freeHoverboardInstance in this.allBoards)
		{
			freeHoverboardInstance.RevertSkinIfOwnedBy(skinActorNumber);
		}
		foreach (VRRig vrrig in VRRigCache.ActiveRigs)
		{
			vrrig.hoverboardVisual.RevertSkinIfOwnedBy(skinActorNumber);
		}
		if (VRRig.LocalRig != null)
		{
			VRRig.LocalRig.hoverboardVisual.RevertSkinIfOwnedBy(skinActorNumber);
		}
	}

	private void OnLocalActorNumberMayHaveChanged()
	{
		int localActorNumber = FreeHoverboardManager.LocalActorNumber;
		if (localActorNumber != this.cachedLocalActorNumber && VRRig.LocalRig != null)
		{
			HoverboardVisual hoverboardVisual = VRRig.LocalRig.hoverboardVisual;
			hoverboardVisual.SetSkinActorNumber((hoverboardVisual.boardSkinActorNumber == this.cachedLocalActorNumber) ? localActorNumber : 0);
		}
		this.cachedLocalActorNumber = localActorNumber;
	}

	private void OnPlayerLeftRoom(NetPlayer netPlayer)
	{
		FreeHoverboardManager.DataPerPlayer dataPerPlayer;
		if (this.perPlayerData.TryGetValue(netPlayer.ActorNumber, out dataPerPlayer))
		{
			dataPerPlayer.ReturnBoards(this.freeBoardPool);
			this.perPlayerData.Remove(netPlayer.ActorNumber);
		}
		this.RevertSkinsOwnedBy(netPlayer.ActorNumber);
	}

	private void OnLeftRoom()
	{
		foreach (KeyValuePair<int, FreeHoverboardManager.DataPerPlayer> keyValuePair in this.perPlayerData)
		{
			keyValuePair.Value.ReturnBoards(this.freeBoardPool);
		}
		this.perPlayerData.Clear();
		this.OnLocalActorNumberMayHaveChanged();
	}

	private void SpawnBoard(FreeHoverboardManager.DataPerPlayer playerData, int boardIndex, Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 avelocity, Color boardColor, Vector3 globalScale, int skinActorNumber, bool droppedByLocalPlayer)
	{
		FreeHoverboardInstance freeHoverboardInstance = ((boardIndex == 0) ? playerData.board0 : playerData.board1);
		freeHoverboardInstance.transform.position = position;
		freeHoverboardInstance.transform.rotation = rotation;
		freeHoverboardInstance.transform.SetScale(globalScale);
		freeHoverboardInstance.Rigidbody.linearVelocity = velocity;
		freeHoverboardInstance.Rigidbody.angularVelocity = avelocity;
		freeHoverboardInstance.SetColor(boardColor);
		freeHoverboardInstance.gameObject.SetActive(true);
		if (droppedByLocalPlayer && VRRig.LocalRig != null)
		{
			BoardSkinVisual orCreateSkinVisual = VRRig.LocalRig.hoverboardVisual.GetOrCreateSkinVisual();
			string skinDisplayName = FreeHoverboardManager.GetSkinDisplayName(skinActorNumber);
			if (skinDisplayName != null && orCreateSkinVisual.SkinDisplayName == skinDisplayName && orCreateSkinVisual.TryTransferSkinTo(freeHoverboardInstance.GetOrCreateSkinVisual()))
			{
				orCreateSkinVisual.TryAttachPendingSkin();
			}
		}
		freeHoverboardInstance.SetSkinActorNumber(skinActorNumber);
		int ownerActorNumber = freeHoverboardInstance.ownerActorNumber;
		NetPlayer localPlayer = NetworkSystem.Instance.LocalPlayer;
		int? num = ((localPlayer != null) ? new int?(localPlayer.ActorNumber) : null);
		if ((ownerActorNumber == num.GetValueOrDefault()) & (num != null))
		{
			this.localPlayerLastSpawnedBoardIndex = boardIndex;
		}
	}

	public void SendDropBoardRPC(Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 avelocity, Color boardColor, Vector3 globalScale, int skinActorNumber)
	{
		FreeHoverboardManager.DataPerPlayer orCreatePlayerData = this.GetOrCreatePlayerData(NetworkSystem.Instance.LocalPlayer.ActorNumber);
		int num = ((!orCreatePlayerData.board0.gameObject.activeSelf) ? 0 : ((!orCreatePlayerData.board1.gameObject.activeSelf) ? 1 : (1 - this.localPlayerLastSpawnedBoardIndex)));
		if (PhotonNetwork.InRoom)
		{
			long num2 = BitPackUtils.PackWorldPosForNetwork(position);
			int num3 = BitPackUtils.PackQuaternionForNetwork(rotation);
			long num4 = BitPackUtils.PackWorldPosForNetwork(velocity);
			long num5 = BitPackUtils.PackWorldPosForNetwork(avelocity);
			short num6 = BitPackUtils.PackColorForNetwork(boardColor);
			this.photonView.RPC("DropBoard_RPC", RpcTarget.All, new object[]
			{
				num == 1,
				num2,
				num3,
				num4,
				num5,
				num6,
				skinActorNumber
			});
			return;
		}
		this.SpawnBoard(orCreatePlayerData, num, position, rotation, velocity, avelocity, boardColor, globalScale, skinActorNumber, true);
	}

	[PunRPC]
	public void DropBoard_RPC(bool boardIndex1, long positionPacked, int rotationPacked, long velocityPacked, long avelocityPacked, short colorPacked, int skinActorNumber, PhotonMessageInfo info)
	{
		MonkeAgent.IncrementRPCCall(info, "DropBoard_RPC");
		int num = (boardIndex1 ? 1 : 0);
		FreeHoverboardManager.DataPerPlayer orCreatePlayerData = this.GetOrCreatePlayerData(info.Sender.ActorNumber);
		if (info.Sender != PhotonNetwork.LocalPlayer && !orCreatePlayerData.spamCheck.CheckCallTime(Time.unscaledTime))
		{
			return;
		}
		RigContainer rigContainer;
		if (!VRRigCache.Instance.TryGetVrrig(info.Sender, out rigContainer))
		{
			return;
		}
		Vector3 vector = BitPackUtils.UnpackWorldPosFromNetwork(positionPacked);
		if (!rigContainer.Rig.IsPositionInRange(vector, 5f))
		{
			return;
		}
		if (NetworkSystem.Instance.GetNetPlayerByID(skinActorNumber) == null)
		{
			skinActorNumber = 0;
		}
		this.SpawnBoard(orCreatePlayerData, num, vector, BitPackUtils.UnpackQuaternionFromNetwork(rotationPacked), BitPackUtils.UnpackWorldPosFromNetwork(velocityPacked), BitPackUtils.UnpackWorldPosFromNetwork(avelocityPacked), BitPackUtils.UnpackColorFromNetwork(colorPacked), rigContainer.transform.lossyScale, skinActorNumber, info.Sender == PhotonNetwork.LocalPlayer);
	}

	public void SendGrabBoardRPC(FreeHoverboardInstance board, bool isDespawn = false)
	{
		if (!isDespawn && VRRig.LocalRig != null && board.gameObject.activeSelf)
		{
			board.GetOrCreateSkinVisual().TryTransferSkinToPending(VRRig.LocalRig.hoverboardVisual.GetOrCreateSkinVisual());
		}
		if (PhotonNetwork.InRoom)
		{
			this.photonView.RPC("GrabBoard_RPC", RpcTarget.All, new object[]
			{
				board.ownerActorNumber,
				board.boardIndex == 1
			});
			board.gameObject.SetActive(false);
			return;
		}
		board.gameObject.SetActive(false);
	}

	[PunRPC]
	public void GrabBoard_RPC(int ownerActorNumber, bool boardIndex1, PhotonMessageInfo info)
	{
		MonkeAgent.IncrementRPCCall(info, "GrabBoard_RPC");
		int num = (boardIndex1 ? 1 : 0);
		if (NetworkSystem.Instance.GetNetPlayerByID(ownerActorNumber) == null)
		{
			return;
		}
		FreeHoverboardManager.DataPerPlayer orCreatePlayerData = this.GetOrCreatePlayerData(ownerActorNumber);
		if (info.Sender != PhotonNetwork.LocalPlayer && !orCreatePlayerData.spamCheck.CheckCallTime(Time.unscaledTime))
		{
			return;
		}
		FreeHoverboardInstance board = orCreatePlayerData.GetBoard(num);
		if (board.IsNull())
		{
			return;
		}
		if (info.Sender.ActorNumber != ownerActorNumber)
		{
			RigContainer rigContainer;
			if (!VRRigCache.Instance.TryGetVrrig(info.Sender, out rigContainer))
			{
				return;
			}
			if (!rigContainer.Rig.IsPositionInRange(board.transform.position, 5f))
			{
				return;
			}
			if (!board.IsGrabbableAtScale(rigContainer.Rig.transform.lossyScale.x))
			{
				return;
			}
		}
		board.gameObject.SetActive(false);
	}

	public void PreserveMaxHoverboardsConstraint(int actorNumber)
	{
		FreeHoverboardManager.DataPerPlayer dataPerPlayer;
		if (!this.perPlayerData.TryGetValue(actorNumber, out dataPerPlayer))
		{
			return;
		}
		if (dataPerPlayer.board0.gameObject.activeSelf && dataPerPlayer.board1.gameObject.activeSelf)
		{
			FreeHoverboardInstance board = dataPerPlayer.GetBoard(1 - this.localPlayerLastSpawnedBoardIndex);
			this.SendGrabBoardRPC(board, true);
		}
	}

	[SerializeField]
	private FreeHoverboardInstance freeHoverboardPrefab;

	private Stack<FreeHoverboardInstance> freeBoardPool = new Stack<FreeHoverboardInstance>(20);

	private List<FreeHoverboardInstance> allBoards = new List<FreeHoverboardInstance>(20);

	private const int NumPlayers = 10;

	public const int NoSkinActorNumber = 0;

	private int cachedLocalActorNumber;

	private const int NumFreeBoardsPerPlayer = 2;

	private int localPlayerLastSpawnedBoardIndex;

	private Dictionary<int, FreeHoverboardManager.DataPerPlayer> perPlayerData = new Dictionary<int, FreeHoverboardManager.DataPerPlayer>();

	private struct DataPerPlayer
	{
		public void Init(int actorNumber, Stack<FreeHoverboardInstance> freeBoardPool)
		{
			this.board0 = freeBoardPool.Pop();
			this.board0.ownerActorNumber = actorNumber;
			this.board0.boardIndex = 0;
			this.board1 = freeBoardPool.Pop();
			this.board1.ownerActorNumber = actorNumber;
			this.board1.boardIndex = 1;
			this.spamCheck = new CallLimiterWithCooldown(5f, 10, 1f);
		}

		public void ReturnBoards(Stack<FreeHoverboardInstance> freeBoardPool)
		{
			this.board0.gameObject.SetActive(false);
			freeBoardPool.Push(this.board0);
			this.board1.gameObject.SetActive(false);
			freeBoardPool.Push(this.board1);
		}

		public FreeHoverboardInstance GetBoard(int boardIndex)
		{
			if (boardIndex != 1)
			{
				return this.board0;
			}
			return this.board1;
		}

		public FreeHoverboardInstance board0;

		public FreeHoverboardInstance board1;

		public CallLimiterWithCooldown spamCheck;
	}
}
