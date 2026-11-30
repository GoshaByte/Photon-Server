using System;
using Photon.Pun;

public class ArcadeMachineJoystickNetworkState : NetworkComponent
{
	private new void Awake()
	{
		this.joystick = base.GetComponent<ArcadeMachineJoystick>();
	}

	protected override void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		this.joystick.ReadDataPUN(stream, info);
	}

	protected override void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		this.joystick.WriteDataPUN(stream, info);
	}

	private ArcadeMachineJoystick joystick;
}
