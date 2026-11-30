using System;
using GorillaNetworking;
using UnityEngine;

public class GorillaFriendColliderHelper : MonoBehaviour
{
	public void Awake()
	{
		GorillaFriendColliderHelper.Instance = this;
	}

	public GorillaFriendCollider FindFriendCollider(string search)
	{
		for (int i = 0; i < this.MappedFriendColliders.Length; i++)
		{
			if (this.MappedFriendColliders[i].ColliderName.Equals(search, StringComparison.OrdinalIgnoreCase))
			{
				return this.MappedFriendColliders[i].Collider;
			}
		}
		return null;
	}

	public GorillaNetworkJoinTrigger FindJoinCollider(string search)
	{
		for (int i = 0; i < this.MappedFriendColliders.Length; i++)
		{
			if (this.MappedFriendColliders[i].ColliderName.Equals(search, StringComparison.OrdinalIgnoreCase))
			{
				return this.MappedFriendColliders[i].JoinTrigger;
			}
		}
		return null;
	}

	public static GorillaFriendColliderHelper Instance;

	public GorillaFriendColliderHelper.FriendColliderPair[] MappedFriendColliders;

	[Serializable]
	public struct FriendColliderPair
	{
		public string ColliderName;

		public GorillaFriendCollider Collider;

		public GorillaNetworkJoinTrigger JoinTrigger;
	}
}
