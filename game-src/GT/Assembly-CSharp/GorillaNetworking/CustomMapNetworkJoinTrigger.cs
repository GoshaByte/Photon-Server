using System;
using GorillaGameModes;

namespace GorillaNetworking
{
	public class CustomMapNetworkJoinTrigger : GorillaNetworkJoinTrigger
	{
		public override void OnBoxTriggered()
		{
			if (CustomMapNetworkJoinTrigger.SuppressJoins)
			{
				return;
			}
			base.OnBoxTriggered();
		}

		public override string GetFullDesiredGameModeString()
		{
			return new GameModeString
			{
				zone = this.networkZone,
				queue = GorillaComputer.instance.currentQueue,
				gameType = base.GetDesiredGameType(),
				modId = CustomMapLoader.LoadedMapModId.ToString(),
				modFileId = CustomMapLoader.LoadedMapModFileId.ToString()
			}.ToString();
		}

		public override byte GetRoomSize(bool subscribed)
		{
			return Math.Min(RoomSystem.GetRoomSizeFromSettings(this.zone, base.GetDesiredGameModeType(), false, subscribed), RoomSystem.GetVStumpPublicMapSize());
		}

		[OnEnterPlay_Set(false)]
		public static bool SuppressJoins;
	}
}
