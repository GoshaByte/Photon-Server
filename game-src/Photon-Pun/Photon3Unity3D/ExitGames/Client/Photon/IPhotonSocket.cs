using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace ExitGames.Client.Photon
{
	public abstract class IPhotonSocket
	{
		protected IPhotonPeerListener Listener
		{
			get
			{
				return this.peerBase.Listener;
			}
		}

		protected internal int MTU
		{
			get
			{
				return this.peerBase.mtu;
			}
		}

		public PhotonSocketState State { get; protected set; }

		public int SocketErrorCode { get; protected set; }

		public bool Connected
		{
			get
			{
				return this.State == PhotonSocketState.Connected;
			}
		}

		public string ServerAddress { get; protected set; }

		public string ProxyServerAddress { get; protected set; }

		public static string ServerIpAddress { get; protected set; }

		public int ServerPort { get; protected set; }

		public bool AddressResolvedAsIpv6 { get; protected internal set; }

		public string UrlProtocol { get; protected set; }

		public string UrlPath { get; protected set; }

		protected internal string SerializationProtocol
		{
			get
			{
				bool flag = this.peerBase == null || this.peerBase.photonPeer == null;
				string text;
				if (flag)
				{
					text = "GpBinaryV18";
				}
				else
				{
					text = Enum.GetName(typeof(SerializationProtocol), this.peerBase.photonPeer.SerializationProtocolType);
				}
				return text;
			}
		}

		public IPhotonSocket(PeerBase peerBase)
		{
			bool flag = peerBase == null;
			if (flag)
			{
				throw new Exception("Can't init without peer");
			}
			this.Protocol = peerBase.usedTransportProtocol;
			this.peerBase = peerBase;
			this.ConnectAddress = this.peerBase.ServerAddress;
		}

		public virtual bool Connect()
		{
			bool flag = this.State > PhotonSocketState.Disconnected;
			bool flag3;
			if (flag)
			{
				bool flag2 = this.peerBase.debugOut >= DebugLevel.ERROR;
				if (flag2)
				{
					this.peerBase.Listener.DebugReturn(DebugLevel.ERROR, "Connect() failed: connection in State: " + this.State.ToString());
				}
				flag3 = false;
			}
			else
			{
				bool flag4 = this.peerBase == null || this.Protocol != this.peerBase.usedTransportProtocol;
				if (flag4)
				{
					flag3 = false;
				}
				else
				{
					string text;
					ushort num;
					string text2;
					string text3;
					bool flag5 = !this.TryParseAddress(this.peerBase.ServerAddress, out text, out num, out text2, out text3);
					if (flag5)
					{
						bool flag6 = this.peerBase.debugOut >= DebugLevel.ERROR;
						if (flag6)
						{
							this.peerBase.Listener.DebugReturn(DebugLevel.ERROR, "Failed parsing address: " + this.peerBase.ServerAddress);
						}
						flag3 = false;
					}
					else
					{
						IPhotonSocket.ServerIpAddress = string.Empty;
						this.ServerAddress = text;
						this.ServerPort = (int)num;
						this.UrlProtocol = text2;
						this.UrlPath = text3;
						bool flag7 = this.peerBase.debugOut >= DebugLevel.ALL;
						if (flag7)
						{
							this.Listener.DebugReturn(DebugLevel.ALL, string.Concat(new string[]
							{
								"IPhotonSocket.Connect() ",
								this.ServerAddress,
								":",
								this.ServerPort.ToString(),
								" this.Protocol: ",
								this.Protocol.ToString()
							}));
						}
						flag3 = true;
					}
				}
			}
			return flag3;
		}

		public abstract bool Disconnect();

		public abstract PhotonSocketError Send(byte[] data, int length);

		public abstract PhotonSocketError Receive(out byte[] data);

		public void HandleReceivedDatagram(byte[] inBuffer, int length, bool willBeReused)
		{
			ITrafficRecorder trafficRecorder = this.peerBase.photonPeer.TrafficRecorder;
			bool flag = trafficRecorder != null && trafficRecorder.Enabled;
			if (flag)
			{
				trafficRecorder.Record(inBuffer, length, true, this.peerBase.peerID, this);
			}
			bool isSimulationEnabled = this.peerBase.NetworkSimulationSettings.IsSimulationEnabled;
			if (isSimulationEnabled)
			{
				if (willBeReused)
				{
					byte[] array = new byte[length];
					Buffer.BlockCopy(inBuffer, 0, array, 0, length);
					this.peerBase.ReceiveNetworkSimulated(array);
				}
				else
				{
					this.peerBase.ReceiveNetworkSimulated(inBuffer);
				}
			}
			else
			{
				this.peerBase.ReceiveIncomingCommands(inBuffer, length);
			}
		}

		public bool ReportDebugOfLevel(DebugLevel levelOfMessage)
		{
			return this.peerBase.debugOut >= levelOfMessage;
		}

		public void EnqueueDebugReturn(DebugLevel debugLevel, string message)
		{
			this.peerBase.EnqueueDebugReturn(debugLevel, message);
		}

		protected internal void HandleException(StatusCode statusCode)
		{
			this.State = PhotonSocketState.Disconnecting;
			this.peerBase.EnqueueStatusCallback(statusCode);
			this.peerBase.EnqueueActionForDispatch(delegate
			{
				this.peerBase.Disconnect();
			});
		}

		protected internal bool TryParseAddress(string url, out string host, out ushort port, out string scheme, out string absolutePath)
		{
			host = string.Empty;
			port = 0;
			scheme = string.Empty;
			absolutePath = string.Empty;
			bool flag = string.IsNullOrEmpty(url);
			bool flag2;
			if (flag)
			{
				flag2 = false;
			}
			else
			{
				bool flag3 = url.Contains("://");
				string text = (flag3 ? url : ("net.tcp://" + url));
				Uri uri;
				bool flag4 = Uri.TryCreate(text, UriKind.Absolute, out uri);
				bool flag5 = flag4;
				if (flag5)
				{
					host = uri.Host;
					port = ((!flag3 && !url.Contains(string.Format(":{0}", uri.Port))) ? 0 : ((ushort)uri.Port));
					scheme = (flag3 ? uri.Scheme : string.Empty);
					absolutePath = ("/".Equals(uri.AbsolutePath) ? string.Empty : uri.AbsolutePath);
				}
				flag2 = flag4;
			}
			return flag2;
		}

		private bool IpAddressTryParse(string strIP, out IPAddress address)
		{
			address = null;
			bool flag = string.IsNullOrEmpty(strIP);
			bool flag2;
			if (flag)
			{
				flag2 = false;
			}
			else
			{
				string[] array = strIP.Split(new char[] { '.' });
				bool flag3 = array.Length != 4;
				if (flag3)
				{
					flag2 = false;
				}
				else
				{
					byte[] array2 = new byte[4];
					for (int i = 0; i < array.Length; i++)
					{
						string text = array[i];
						byte b = 0;
						bool flag4 = !byte.TryParse(text, out b);
						if (flag4)
						{
							return false;
						}
						array2[i] = b;
					}
					bool flag5 = array2[0] == 0;
					if (flag5)
					{
						flag2 = false;
					}
					else
					{
						address = new IPAddress(array2);
						flag2 = true;
					}
				}
			}
			return flag2;
		}

		protected internal IPAddress[] GetIpAddresses(string hostname)
		{
			IPAddress ipaddress = null;
			bool flag = IPAddress.TryParse(hostname, out ipaddress);
			IPAddress[] array;
			if (flag)
			{
				bool flag2 = ipaddress.AddressFamily == AddressFamily.InterNetworkV6 || this.IpAddressTryParse(hostname, out ipaddress);
				if (flag2)
				{
					array = new IPAddress[] { ipaddress };
				}
				else
				{
					this.HandleException(StatusCode.ServerAddressInvalid);
					array = null;
				}
			}
			else
			{
				IPAddress[] array2;
				try
				{
					array2 = Dns.GetHostAddresses(this.ServerAddress);
				}
				catch (Exception ex)
				{
					try
					{
						IPHostEntry hostByName = Dns.GetHostByName(this.ServerAddress);
						array2 = hostByName.AddressList;
					}
					catch (Exception ex2)
					{
						bool flag3 = this.ReportDebugOfLevel(DebugLevel.WARNING);
						if (flag3)
						{
							DebugLevel debugLevel = DebugLevel.WARNING;
							string[] array3 = new string[6];
							array3[0] = "GetHostAddresses and GetHostEntry() failed for: ";
							array3[1] = this.ServerAddress;
							array3[2] = ". Caught and handled exceptions:\n";
							int num = 3;
							Exception ex3 = ex;
							array3[num] = ((ex3 != null) ? ex3.ToString() : null);
							array3[4] = "\n";
							int num2 = 5;
							Exception ex4 = ex2;
							array3[num2] = ((ex4 != null) ? ex4.ToString() : null);
							this.EnqueueDebugReturn(debugLevel, string.Concat(array3));
						}
						this.HandleException(StatusCode.DnsExceptionOnConnect);
						return null;
					}
				}
				Array.Sort<IPAddress>(array2, new Comparison<IPAddress>(this.AddressSortComparer));
				bool flag4 = this.ReportDebugOfLevel(DebugLevel.INFO);
				if (flag4)
				{
					string[] array4 = array2.Select<IPAddress, string>((IPAddress x) => string.Concat(new string[]
					{
						x.ToString(),
						" (",
						x.AddressFamily.ToString(),
						"(",
						((int)x.AddressFamily).ToString(),
						"))"
					})).ToArray<string>();
					string text = string.Join(", ", array4);
					bool flag5 = this.ReportDebugOfLevel(DebugLevel.INFO);
					if (flag5)
					{
						this.EnqueueDebugReturn(DebugLevel.INFO, string.Concat(new string[]
						{
							this.ServerAddress,
							" resolved to ",
							array4.Length.ToString(),
							" address(es): ",
							text
						}));
					}
				}
				array = array2;
			}
			return array;
		}

		private int AddressSortComparer(IPAddress x, IPAddress y)
		{
			bool flag = x.AddressFamily == y.AddressFamily;
			int num;
			if (flag)
			{
				num = 0;
			}
			else
			{
				num = ((x.AddressFamily == AddressFamily.InterNetworkV6) ? (-1) : 1);
			}
			return num;
		}

		[Obsolete("Use GetIpAddresses instead.")]
		protected internal static IPAddress GetIpAddress(string address)
		{
			IPAddress ipaddress = null;
			bool flag = IPAddress.TryParse(address, out ipaddress);
			IPAddress ipaddress2;
			if (flag)
			{
				ipaddress2 = ipaddress;
			}
			else
			{
				IPHostEntry hostEntry = Dns.GetHostEntry(address);
				IPAddress[] addressList = hostEntry.AddressList;
				foreach (IPAddress ipaddress3 in addressList)
				{
					bool flag2 = ipaddress3.AddressFamily == AddressFamily.InterNetworkV6;
					if (flag2)
					{
						IPhotonSocket.ServerIpAddress = ipaddress3.ToString();
						return ipaddress3;
					}
					bool flag3 = ipaddress == null && ipaddress3.AddressFamily == AddressFamily.InterNetwork;
					if (flag3)
					{
						ipaddress = ipaddress3;
					}
				}
				IPhotonSocket.ServerIpAddress = ((ipaddress != null) ? ipaddress.ToString() : (address + " not resolved"));
				ipaddress2 = ipaddress;
			}
			return ipaddress2;
		}

		protected internal PeerBase peerBase;

		protected readonly ConnectionProtocol Protocol;

		public bool PollReceive;

		public string ConnectAddress;
	}
}
