using System;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[AddComponentMenu("GorillaTag/Seasonal/Grabby Tentacle Controller")]
public class GrabbyTentacleController : MonoBehaviour
{
	private void OnEnable()
	{
		if (this.tentacles != null)
		{
			int num = this.tentacles.Length;
		}
		this.nextAttemptTimestamp = 0f;
		this.grabbedBefore.Clear();
		if (GrabbyTentacleNetworking.Instance != null)
		{
			GrabbyTentacleNetworking.Instance.Register(this);
			return;
		}
		Debug.LogError("[GrabbyTentacleController] No GrabbyTentacleNetworking.Instance at OnEnable — is the main scene loaded?");
	}

	private void OnDisable()
	{
		if (GrabbyTentacleNetworking.Instance != null)
		{
			GrabbyTentacleNetworking.Instance.Unregister(this);
		}
	}

	private void Update()
	{
		if (PhotonNetwork.InRoom && (!PhotonNetwork.IsMasterClient || GrabbyTentacleNetworking.Instance == null))
		{
			return;
		}
		if (this.tentacles == null || this.tentacles.Length == 0 || this.grabRegion == null)
		{
			return;
		}
		int num = 0;
		while (num < this.tentacles.Length && this.nextAttemptTimestamp <= Time.time)
		{
			TentacleTracker tentacleTracker = this.tentacles[num];
			if (!(tentacleTracker == null) && !tentacleTracker.gameObject.activeSelf)
			{
				this.nextAttemptTimestamp = Time.time + Random.Range(this.minRetryDelay, this.maxRetryDelay);
				Player player = this.PickTarget();
				if (player != null)
				{
					this.grabbedBefore.Add(player.ActorNumber);
					if (PhotonNetwork.InRoom)
					{
						GrabbyTentacleNetworking.Instance.SendGrab(num, player);
					}
					else
					{
						this.OnGrabReceived(num, VRRig.LocalRig, true);
					}
				}
			}
			num++;
		}
	}

	private Player PickTarget()
	{
		this.candidateBuffer.Clear();
		this.freshCandidates.Clear();
		IReadOnlyList<VRRig> activeRigs = VRRigCache.ActiveRigs;
		for (int i = 0; i < activeRigs.Count; i++)
		{
			VRRig vrrig = activeRigs[i];
			if (!(vrrig == null) && vrrig.Creator != null && !vrrig.Creator.IsNull && !this.IsRigCurrentlyGrabbed(vrrig))
			{
				Vector3 vector = ((vrrig.head != null && vrrig.head.rigTarget != null) ? vrrig.head.rigTarget.position : vrrig.transform.position);
				if (!(this.grabRegion.ClosestPoint(vector) != vector))
				{
					this.candidateBuffer.Add(vrrig);
					if (!this.grabbedBefore.Contains(vrrig.Creator.ActorNumber))
					{
						this.freshCandidates.Add(vrrig);
					}
				}
			}
		}
		List<VRRig> list = ((this.freshCandidates.Count > 0) ? this.freshCandidates : this.candidateBuffer);
		if (list.Count == 0)
		{
			return null;
		}
		VRRig vrrig2 = list[Random.Range(0, list.Count)];
		Room currentRoom = PhotonNetwork.CurrentRoom;
		if (currentRoom == null)
		{
			return null;
		}
		return currentRoom.GetPlayer(vrrig2.Creator.ActorNumber, false);
	}

	private bool IsRigCurrentlyGrabbed(VRRig rig)
	{
		for (int i = 0; i < this.tentacles.Length; i++)
		{
			TentacleTracker tentacleTracker = this.tentacles[i];
			if (tentacleTracker != null && tentacleTracker.gameObject.activeSelf && tentacleTracker.currentTargetRig == rig)
			{
				return true;
			}
		}
		return false;
	}

	public void OnGrabReceived(int tentacleIndex, VRRig targetRig, bool isLocalPlayer)
	{
		if (this.tentacles == null || tentacleIndex < 0 || tentacleIndex >= this.tentacles.Length)
		{
			return;
		}
		TentacleTracker tentacleTracker = this.tentacles[tentacleIndex];
		if (tentacleTracker == null)
		{
			return;
		}
		tentacleTracker.BeginGrab(targetRig, isLocalPlayer);
	}

	[SerializeField]
	private TentacleTracker[] tentacles;

	[SerializeField]
	private BoxCollider grabRegion;

	[SerializeField]
	private float minRetryDelay = 1f;

	[SerializeField]
	private float maxRetryDelay = 2f;

	private float nextAttemptTimestamp;

	private readonly HashSet<int> grabbedBefore = new HashSet<int>();

	private readonly List<VRRig> candidateBuffer = new List<VRRig>(16);

	private readonly List<VRRig> freshCandidates = new List<VRRig>(16);
}
