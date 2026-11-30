using System;
using Photon.Pun;

public class NetworkComponentCallbacks : NetworkComponent
{
	protected override void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		this.ReadPunData(stream, info);
	}

	protected override void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		this.WritePunData(stream, info);
	}

	public Action ReadData;

	public Action WriteData;

	public Action<PhotonStream, PhotonMessageInfo> ReadPunData;

	public Action<PhotonStream, PhotonMessageInfo> WritePunData;
}
