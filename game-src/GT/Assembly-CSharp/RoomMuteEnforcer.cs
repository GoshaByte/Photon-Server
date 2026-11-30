using System;
using UnityEngine;

public class RoomMuteEnforcer : MonoBehaviour
{
	private void OnEnable()
	{
		RoomControls.OnPlayerMuteChanged += new Action<string, bool>(this.SetRoomMute);
		VRRigCache.OnRigActivated += this.SyncRoomMute;
		RoomControls.OnRoomStateLoaded += new Action(this.SyncAllRoomMutes);
	}

	private void OnDisable()
	{
		RoomControls.OnPlayerMuteChanged -= new Action<string, bool>(this.SetRoomMute);
		VRRigCache.OnRigActivated -= this.SyncRoomMute;
		RoomControls.OnRoomStateLoaded -= new Action(this.SyncAllRoomMutes);
	}

	private void SetRoomMute(string userId, bool muted)
	{
		foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
		{
			NetPlayer creator = rigContainer.Creator;
			if (((creator != null) ? creator.UserId : null) == userId)
			{
				rigContainer.SetMuted(RigContainer.MuteReason.Room, muted);
				break;
			}
		}
	}

	private void SyncRoomMute(RigContainer rig)
	{
		if (rig.Creator != null)
		{
			rig.SetMuted(RigContainer.MuteReason.Room, RoomControls.MutedPlayers.ContainsKey(rig.Creator.UserId));
		}
	}

	private void SyncAllRoomMutes()
	{
		foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
		{
			this.SyncRoomMute(rigContainer);
		}
	}
}
