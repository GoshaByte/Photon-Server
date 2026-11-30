using System;
using ExitGames.Client.Photon;
using Photon.Realtime;

namespace Photon.Pun
{
	internal static class CustomTypes
	{
		internal static void Register()
		{
			PhotonPeer.RegisterType(typeof(Player), 80, new SerializeStreamMethod(CustomTypes.SerializePhotonPlayer), new DeserializeStreamMethod(CustomTypes.DeserializePhotonPlayer));
		}

		private static short SerializePhotonPlayer(StreamBuffer outStream, object customobject)
		{
			int actorNumber = ((Player)customobject).ActorNumber;
			byte[] array = CustomTypes.memPlayer;
			short num2;
			lock (array)
			{
				byte[] array2 = CustomTypes.memPlayer;
				int num = 0;
				Protocol.Serialize(actorNumber, array2, ref num);
				outStream.Write(array2, 0, 4);
				num2 = 4;
			}
			return num2;
		}

		private static object DeserializePhotonPlayer(StreamBuffer inStream, short length)
		{
			if (length != 4)
			{
				return null;
			}
			byte[] array = CustomTypes.memPlayer;
			int num2;
			lock (array)
			{
				inStream.Read(CustomTypes.memPlayer, 0, (int)length);
				int num = 0;
				Protocol.Deserialize(out num2, CustomTypes.memPlayer, ref num);
			}
			if (PhotonNetwork.CurrentRoom != null)
			{
				return PhotonNetwork.CurrentRoom.GetPlayer(num2, false);
			}
			return null;
		}

		public static readonly byte[] memPlayer = new byte[4];
	}
}
