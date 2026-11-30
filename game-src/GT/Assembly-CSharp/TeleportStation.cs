using System;
using GorillaExtensions;
using GorillaNetworking;
using GorillaTagScripts;
using UnityEngine;

public class TeleportStation : MonoBehaviour
{
	private void Start()
	{
		if (!this.sourceFriendColliderRef.TryResolve<GorillaFriendCollider>(out this.sourceFriendCollider))
		{
			this.LogUnresolvedRef("sourceFriendColliderRef", this.sourceFriendColliderRef);
		}
		if (!this.destinationFriendColliderRef.TryResolve<GorillaFriendCollider>(out this.destinationFriendCollider))
		{
			this.LogUnresolvedRef("destinationFriendColliderRef", this.destinationFriendColliderRef);
		}
		if (!this.destinationJoinTriggerRef.TryResolve<GorillaNetworkJoinTrigger>(out this.destinationJoinTrigger))
		{
			this.LogUnresolvedRef("destinationJoinTriggerRef", this.destinationJoinTriggerRef);
		}
	}

	private void LogUnresolvedRef(string refName, XSceneRef xSceneRef)
	{
		Debug.LogError(string.Concat(new string[]
		{
			"TeleportStation: Unable to resolve XSceneRef `",
			refName,
			"` ",
			string.Format("(TargetScene={0}, TargetID={1}). ", xSceneRef.TargetScene, xSceneRef.TargetID),
			"The target scene may not be loaded or the target GameObject may be inactive. Path=",
			base.transform.GetPathQ()
		}), this);
	}

	public void Attempt1PTeleport(PhotonMessageInfoWrapped info)
	{
		TeleportStationManager.Instance.FirstPersonTeleport(this.targetPos, this.targetRot, this.targetSlop, this.teleportToZone, this.sourceFriendCollider, this.destinationFriendCollider, this.destinationJoinTrigger, this.effectTime);
	}

	public void Attempt3PTeleport(PhotonMessageInfoWrapped info)
	{
		RigContainer rigContainer;
		if (VRRigCache.Instance.TryGetVrrig(info.Sender, out rigContainer))
		{
			TeleportStationManager.Instance.ThirdPersonTeleport(rigContainer.Rig, this.effectTime);
			if (!NetworkSystem.Instance.SessionIsPrivate && FriendshipGroupDetection.Instance.IsInParty && FriendshipGroupDetection.Instance.IsInMyGroup(info.Sender.UserId))
			{
				NetPlayer localPlayer = NetworkSystem.Instance.LocalPlayer;
				if (this.sourceFriendCollider.playerIDsCurrentlyTouching.Contains(localPlayer.UserId))
				{
					this.Attempt1PTeleport(info);
					return;
				}
				FriendshipGroupDetection.Instance.LeaveParty();
			}
		}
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

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.magenta;
		Gizmos.DrawWireSphere(this.targetPos, 3f);
	}

	[SerializeField]
	private Transform target;

	[SerializeField]
	private Vector3 targetPos;

	[SerializeField]
	private float targetRot;

	[SerializeField]
	private Vector3 targetSlop;

	[SerializeField]
	private GTZone teleportToZone;

	[SerializeField]
	private XSceneRef sourceFriendColliderRef;

	[SerializeField]
	private XSceneRef destinationFriendColliderRef;

	[SerializeField]
	private XSceneRef destinationJoinTriggerRef;

	private GorillaFriendCollider sourceFriendCollider;

	private GorillaFriendCollider destinationFriendCollider;

	private GorillaNetworkJoinTrigger destinationJoinTrigger;

	[SerializeField]
	private int effectTime;
}
