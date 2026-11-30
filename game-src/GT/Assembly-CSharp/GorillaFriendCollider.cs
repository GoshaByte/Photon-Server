using System;
using System.Collections.Generic;
using GorillaNetworking;
using GTMathUtil;
using Unity.Profiling;
using UnityEngine;

public class GorillaFriendCollider : MonoBehaviour, IGorillaSliceableSimple
{
	private void Awake()
	{
		this.thisCapsule = base.GetComponent<CapsuleCollider>();
		this.thisBox = base.GetComponent<BoxCollider>();
		if (!GorillaFriendCollider.updateAdded)
		{
			GorillaFriendCollider.updateAdded = true;
			VRRigCache.OnActiveRigsChanged += GorillaFriendCollider.UpdateActiveRigs;
			GorillaFriendCollider.UpdateActiveRigs();
		}
	}

	private static void UpdateActiveRigs()
	{
		VRRigCache.Instance.GetActiveRigs(GorillaFriendCollider.playerRigs);
	}

	private void OnEnable()
	{
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	private void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	public void RegisterUI(JoinTriggerUI joinUI)
	{
		this.ui = joinUI;
	}

	public void UnregisterUI()
	{
		this.ui = null;
	}

	private void AddUserID(in string userID)
	{
		if (this.playerIDsCurrentlyTouching.Contains(userID))
		{
			return;
		}
		this.playerIDsCurrentlyTouching.Add(userID);
	}

	public void SliceUpdate()
	{
		using (GorillaFriendCollider.profiler_SliceUpdate.Auto())
		{
			if (NetworkSystem.Instance.InRoom || this.runCheckWhileNotInRoom)
			{
				this.RefreshPlayersWithinBounds();
			}
		}
	}

	public void RefreshPlayersWithinBounds()
	{
		int count = this.playerIDsCurrentlyTouching.Count;
		List<GorillaFriendCollider.TouchingPlayerInfo> prevPlayerIDsCurrentlyTouching = this.m_prevPlayerIDsCurrentlyTouching;
		List<GorillaFriendCollider.TouchingPlayerInfo> list = this.playerIDsCurrentlyTouching;
		this.playerIDsCurrentlyTouching = prevPlayerIDsCurrentlyTouching;
		this.m_prevPlayerIDsCurrentlyTouching = list;
		this.playerIDsCurrentlyTouching.Clear();
		int num = -1;
		bool flag = this.thisBox != null;
		bool flag2 = this.thisCapsule != null;
		for (int i = 0; i < GorillaFriendCollider.playerRigs.Count; i++)
		{
			VRRig vrrig = GorillaFriendCollider.playerRigs[i];
			string userId = vrrig.creator.UserId;
			float y = vrrig.bodyTransform.transform.position.y;
			if ((!this.applyCapsuleYLimits || (y >= this.capsuleColliderYLimits.x && y <= this.capsuleColliderYLimits.y)) && ((flag && WithinBounds.PointWithinBoxColliderBounds(vrrig.rigContainer.SpeakerHead.position, this.thisBox)) || (!flag && flag2 && WithinBounds.PointWithinCapsuleColliderBounds(vrrig.rigContainer.SpeakerHead.position, this.thisCapsule))))
			{
				if (vrrig.isLocal)
				{
					num = this.playerIDsCurrentlyTouching.Count;
				}
				int num2 = this.FindPrevTouchingIndex(userId);
				this.playerIDsCurrentlyTouching.Add((num2 > -1) ? this.m_prevPlayerIDsCurrentlyTouching[num2] : new GorillaFriendCollider.TouchingPlayerInfo(userId, Time.time));
			}
		}
		if (!NetworkSystem.Instance.InRoom)
		{
			return;
		}
		if (num > -1 && GorillaComputer.instance.friendJoinCollider != this)
		{
			GorillaComputer.instance.allowedMapsToJoin = this.myAllowedMapsToJoin;
			GorillaComputer.instance.friendJoinCollider = this;
			GorillaComputer.instance.UpdateScreen();
		}
		if (this.updatePartyZoneCallbacks && count != this.playerIDsCurrentlyTouching.Count && this.ui != null)
		{
			this.ui.TriggerUpdateUI();
		}
	}

	private int FindPrevTouchingIndex(string userid)
	{
		for (int i = 0; i < this.m_prevPlayerIDsCurrentlyTouching.Count; i++)
		{
			if (this.m_prevPlayerIDsCurrentlyTouching[i].UserID == userid)
			{
				return i;
			}
		}
		return -1;
	}

	public List<GorillaFriendCollider.TouchingPlayerInfo> playerIDsCurrentlyTouching = new List<GorillaFriendCollider.TouchingPlayerInfo>(20);

	private List<GorillaFriendCollider.TouchingPlayerInfo> m_prevPlayerIDsCurrentlyTouching = new List<GorillaFriendCollider.TouchingPlayerInfo>(20);

	private CapsuleCollider thisCapsule;

	private BoxCollider thisBox;

	[Tooltip("If using a capsule collider, the player position can be checked against these minimum and maximum Y limits (world position) to make it behave more like a cylinder check")]
	public bool applyCapsuleYLimits;

	[Tooltip("If the player's Y world position is lower than Limits.x or higher than Limits.y, they will not be considered \"Inside\" the friend collider")]
	public Vector2 capsuleColliderYLimits = Vector2.zero;

	public bool runCheckWhileNotInRoom;

	public string[] myAllowedMapsToJoin;

	private readonly Collider[] overlapColliders = new Collider[20];

	public bool manualRefreshOnly;

	[Tooltip("If true, then when the number of players in the collider changes call the zone callbacks.")]
	public bool updatePartyZoneCallbacks;

	private JoinTriggerUI ui;

	private float _nextUpdateTime = -1f;

	private static List<VRRig> playerRigs = new List<VRRig>();

	private static bool updateAdded = false;

	private static readonly ProfilerMarker profiler_SliceUpdate = new ProfilerMarker("GT/FriendCollider.SliceUpdate");

	[Serializable]
	public struct TouchingPlayerInfo : IEquatable<GorillaFriendCollider.TouchingPlayerInfo>
	{
		public string UserID { readonly get; private set; }

		public float EnteredTime { readonly get; private set; }

		public TouchingPlayerInfo(string userid, float enteredTime)
		{
			this.EnteredTime = enteredTime;
			this.UserID = userid;
		}

		bool IEquatable<GorillaFriendCollider.TouchingPlayerInfo>.Equals(GorillaFriendCollider.TouchingPlayerInfo other)
		{
			return !string.IsNullOrEmpty(this.UserID) && !string.IsNullOrEmpty(other.UserID) && this.UserID == other.UserID;
		}

		public static implicit operator GorillaFriendCollider.TouchingPlayerInfo(string userid)
		{
			return new GorillaFriendCollider.TouchingPlayerInfo(userid, 0f);
		}

		public static implicit operator string(GorillaFriendCollider.TouchingPlayerInfo playerInfo)
		{
			return playerInfo.UserID;
		}
	}
}
