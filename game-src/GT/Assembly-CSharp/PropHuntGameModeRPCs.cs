using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Seasonal/Prop Hunt Game Mode RP Cs")]
internal class PropHuntGameModeRPCs : RPCNetworkBase
{
	public override void SetClassTarget(IWrappedSerializable target, GorillaWrappedSerializer netHandler)
	{
		this.propHuntManager = (GorillaPropHuntGameManager)target;
		this.serializer = (GameModeSerializer)netHandler;
	}

	private GameModeSerializer serializer;

	private GorillaPropHuntGameManager propHuntManager;
}
