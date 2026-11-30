using System;
using ExitGames.Client.Photon;
using Photon.Realtime;

namespace Photon.Voice
{
	public class LoadBalancingTransport2 : LoadBalancingTransport
	{
		public LoadBalancingTransport2(ILogger logger = null, ConnectionProtocol connectionProtocol = ConnectionProtocol.Udp)
			: base(logger, connectionProtocol)
		{
			base.LoadBalancingPeer.UseByteArraySlicePoolForEvents = true;
			base.LoadBalancingPeer.ReuseEventInstance = true;
		}

		public override void SendFrame(ArraySegment<byte> data, FrameFlags flags, byte evNumber, byte voiceId, int channelId, int targetPlayerId, bool reliable, LocalVoice localVoice)
		{
			ByteArraySlice byteArraySlice = base.LoadBalancingPeer.ByteArraySlicePool.Acquire(data.Count + 4);
			byteArraySlice.Buffer[0] = 4;
			byteArraySlice.Buffer[1] = voiceId;
			byteArraySlice.Buffer[2] = evNumber;
			byteArraySlice.Buffer[3] = (byte)flags;
			Buffer.BlockCopy(data.Array, 0, byteArraySlice.Buffer, 4, data.Count);
			byteArraySlice.Count = data.Count + 4;
			SendOptions sendOptions = new SendOptions
			{
				Reliability = reliable,
				Channel = base.photonChannelForCodec(localVoice.Info.Codec),
				Encrypt = localVoice.Encrypt
			};
			RaiseEventOptions raiseEventOptions = new RaiseEventOptions();
			if (targetPlayerId == -1)
			{
				raiseEventOptions.TargetActors = new int[] { base.LocalPlayer.ActorNumber };
			}
			else if (targetPlayerId != 0)
			{
				raiseEventOptions.TargetActors = new int[] { targetPlayerId };
			}
			if (localVoice.DebugEchoMode)
			{
				raiseEventOptions.Receivers = ReceiverGroup.All;
			}
			raiseEventOptions.InterestGroup = localVoice.InterestGroup;
			this.OpRaiseEvent(203, byteArraySlice, raiseEventOptions, sendOptions);
			while (base.LoadBalancingPeer.SendOutgoingCommands())
			{
			}
		}

		protected override void onEventActionVoiceClient(EventData ev)
		{
			if (ev.Code == 203)
			{
				this.onVoiceFrameEvent(ev[245], 0, ev.Sender, base.LocalPlayer.ActorNumber);
				return;
			}
			base.onEventActionVoiceClient(ev);
		}

		internal void onVoiceFrameEvent(object content0, int channelId, int playerId, int localPlayerId)
		{
			int num = 0;
			ByteArraySlice byteArraySlice = content0 as ByteArraySlice;
			byte[] array;
			int num2;
			if (byteArraySlice != null)
			{
				array = byteArraySlice.Buffer;
				num2 = byteArraySlice.Count;
				num = byteArraySlice.Offset;
			}
			else
			{
				array = content0 as byte[];
				num2 = array.Length;
			}
			if (array == null || num2 < 3)
			{
				base.LogError("[PV] onVoiceFrameEvent did not receive data (readable as byte[]) " + ((content0 != null) ? content0.ToString() : null), Array.Empty<object>());
				return;
			}
			byte b = array[num];
			byte b2 = array[num + 1];
			byte b3 = array[num + 2];
			FrameFlags frameFlags = (FrameFlags)0;
			if (b > 3)
			{
				frameFlags = (FrameFlags)array[3];
			}
			FrameBuffer frameBuffer;
			if (byteArraySlice != null)
			{
				frameBuffer = new FrameBuffer(byteArraySlice.Buffer, byteArraySlice.Offset + (int)b, num2 - (int)b, frameFlags, byteArraySlice);
			}
			else
			{
				frameBuffer = new FrameBuffer(array, (int)b, num2 - (int)b, frameFlags, null);
			}
			this.voiceClient.onFrame(channelId, playerId, b2, b3, ref frameBuffer, playerId == localPlayerId);
			frameBuffer.Release();
		}

		private const int DATA_OFFSET = 4;
	}
}
