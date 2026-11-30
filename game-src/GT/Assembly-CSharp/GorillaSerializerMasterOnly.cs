using System;
using Photon.Pun;

internal abstract class GorillaSerializerMasterOnly : GorillaWrappedSerializer
{
	protected override bool ValidOnSerialize(PhotonStream stream, in PhotonMessageInfo info)
	{
		return info.Sender == PhotonNetwork.MasterClient;
	}
}
