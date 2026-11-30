using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[AddComponentMenu("GorillaTag/Seasonal/Grabby Tentacle Networking")]
public class GrabbyTentacleNetworking : MonoBehaviourPunCallbacks
{
	public static GrabbyTentacleNetworking Instance { get; private set; }

	private void Awake()
	{
		if (GrabbyTentacleNetworking.Instance != null && GrabbyTentacleNetworking.Instance != this)
		{
			Debug.LogWarning("[GrabbyTentacleNetworking] duplicate instance on " + base.name);
			return;
		}
		GrabbyTentacleNetworking.Instance = this;
		if (this.tablePhotonView == null)
		{
			this.tablePhotonView = base.GetComponent<PhotonView>();
		}
	}

	private void OnDestroy()
	{
		if (GrabbyTentacleNetworking.Instance == this)
		{
			GrabbyTentacleNetworking.Instance = null;
		}
	}

	public void Register(GrabbyTentacleController controller)
	{
		this.registeredController = controller;
	}

	public void Unregister(GrabbyTentacleController controller)
	{
		if (this.registeredController == controller)
		{
			this.registeredController = null;
		}
	}

	public void SendGrab(int tentacleIndex, Player targetPlayer)
	{
		if (!PhotonNetwork.IsMasterClient || this.tablePhotonView == null || targetPlayer == null)
		{
			return;
		}
		this.tablePhotonView.RPC("ApplyTargetRPC", RpcTarget.All, new object[] { tentacleIndex, targetPlayer });
	}

	[PunRPC]
	public void ApplyTargetRPC(int tentacleIndex, Player targetPlayer, PhotonMessageInfo info)
	{
		MonkeAgent.IncrementRPCCall(info, "ApplyTargetRPC");
		if (info.Sender == null || !info.Sender.IsMasterClient)
		{
			return;
		}
		if (targetPlayer == null || this.registeredController == null)
		{
			return;
		}
		RigContainer rigContainer;
		if (!VRRigCache.Instance.TryGetVrrig(targetPlayer, out rigContainer) || rigContainer == null)
		{
			return;
		}
		bool flag = targetPlayer.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber;
		this.registeredController.OnGrabReceived(tentacleIndex, rigContainer.Rig, flag);
	}

	[SerializeField]
	private PhotonView tablePhotonView;

	private GrabbyTentacleController registeredController;
}
