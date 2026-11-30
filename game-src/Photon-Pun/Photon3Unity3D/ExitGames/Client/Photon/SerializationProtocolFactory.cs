using System;

namespace ExitGames.Client.Photon
{
	internal static class SerializationProtocolFactory
	{
		internal static IProtocol Create(SerializationProtocol serializationProtocol)
		{
			IProtocol protocol;
			if (serializationProtocol != SerializationProtocol.GpBinaryV18)
			{
				protocol = new Protocol16();
			}
			else
			{
				protocol = new Protocol18();
			}
			return protocol;
		}
	}
}
