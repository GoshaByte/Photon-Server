using System;
using GorillaGameModes;

namespace GorillaNetworking
{
	public class GorillaNetworkRankedJoinTrigger : GorillaNetworkJoinTrigger
	{
		public override string GetFullDesiredGameModeString()
		{
			return new GameModeString
			{
				zone = this.networkZone,
				gameType = base.GetDesiredGameType()
			}.ToString();
		}

		public override void OnBoxTriggered()
		{
			GorillaComputer.instance.allowedMapsToJoin = this.myCollider.myAllowedMapsToJoin;
			PhotonNetworkController.Instance.ClearDeferredJoin();
			PhotonNetworkController.Instance.AttemptToJoinRankedPublicRoom(this, JoinType.Solo);
		}
	}
}
