using System;
using GorillaTag;
using UnityEngine;

[Serializable]
public class RoomSystemEffect
{
	public bool Registered { get; set; }

	public StaticHashWrapper ID
	{
		get
		{
			return this.m_Id;
		}
	}

	public void PlayNetworkedEffect(RigContainer target, PhotonMessageInfoWrapped info)
	{
		this.PlayEffectLocal(target);
	}

	public void PlayEffectNetworked(RigContainer player)
	{
		this.PlayEffectLocal(player);
		if (!this.Registered || !RoomSystem.JoinedRoom)
		{
			return;
		}
		RoomSystem.PlayEffect(this);
	}

	public void PlayEffectLocal(RigContainer player)
	{
	}

	public void EnableNetworking()
	{
		RoomSystem.AddEffect(this);
	}

	public void DisableNetworking()
	{
		RoomSystem.RemoveEffect(this);
	}

	[SerializeField]
	private StaticHashWrapper m_Id;
}
