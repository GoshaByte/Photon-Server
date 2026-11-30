using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace ExitGames.Client.Photon
{
	internal class EnetPeer : PeerBase
	{
		internal override int QueuedIncomingCommandsCount
		{
			get
			{
				int num = 0;
				EnetChannel[] array = this.channelArray;
				lock (array)
				{
					for (int i = 0; i < this.channelArray.Length; i++)
					{
						EnetChannel enetChannel = this.channelArray[i];
						num += enetChannel.incomingReliableCommandsList.Count;
						num += enetChannel.incomingUnreliableCommandsList.Count;
					}
				}
				return num;
			}
		}

		internal override int QueuedOutgoingCommandsCount
		{
			get
			{
				int num = 0;
				EnetChannel[] array = this.channelArray;
				lock (array)
				{
					for (int i = 0; i < this.channelArray.Length; i++)
					{
						EnetChannel enetChannel = this.channelArray[i];
						EnetChannel enetChannel2 = enetChannel;
						lock (enetChannel2)
						{
							num += enetChannel.outgoingReliableCommandsList.Count;
							num += enetChannel.outgoingUnreliableCommandsList.Count;
						}
					}
				}
				return num;
			}
		}

		internal override int SentReliableCommandsCount
		{
			get
			{
				return this.sentReliableCommands.Count;
			}
		}

		private bool sendWindowUpdateRequired
		{
			get
			{
				return Interlocked.CompareExchange(ref this.sendWindowUpdateRequiredBackValue, 1, 1) == 1;
			}
			set
			{
				if (value)
				{
					Interlocked.CompareExchange(ref this.sendWindowUpdateRequiredBackValue, 1, 0);
				}
				else
				{
					Interlocked.CompareExchange(ref this.sendWindowUpdateRequiredBackValue, 0, 1);
				}
			}
		}

		internal EnetPeer()
		{
			this.TrafficPackageHeaderSize = 12;
			this.messageHeader = EnetPeer.udpHeader0xF3;
		}

		internal override bool IsTransportEncrypted()
		{
			return this.datagramEncryptedConnection;
		}

		internal override void Reset()
		{
			base.Reset();
			bool flag = this.photonPeer.PayloadEncryptionSecret != null && this.usedTransportProtocol == ConnectionProtocol.Udp;
			if (flag)
			{
				this.InitEncryption(this.photonPeer.PayloadEncryptionSecret);
			}
			bool flag2 = this.photonPeer.Encryptor != null;
			if (flag2)
			{
				this.isEncryptionAvailable = true;
			}
			this.peerID = (this.photonPeer.EnableServerTracing ? -2 : -1);
			this.challenge = SupportClass.ThreadSafeRandom.Next();
			bool flag3 = this.udpBuffer == null || this.udpBuffer.Length != base.mtu;
			if (flag3)
			{
				this.udpBuffer = new byte[base.mtu];
			}
			this.reliableCommandsSent = 0;
			this.reliableCommandsRepeated = 0;
			this.timeoutInt = 0;
			this.outgoingUnsequencedGroupNumber = 0;
			this.incomingUnsequencedGroupNumber = 0;
			for (int i = 0; i < this.unsequencedWindow.Length; i++)
			{
				this.unsequencedWindow[i] = 0;
			}
			EnetChannel[] array = this.channelArray;
			lock (array)
			{
				EnetChannel[] array2 = this.channelArray;
				bool flag5 = array2.Length != (int)(base.ChannelCount + 1);
				if (flag5)
				{
					array2 = new EnetChannel[(int)(base.ChannelCount + 1)];
				}
				for (byte b = 0; b < base.ChannelCount; b += 1)
				{
					array2[(int)b] = new EnetChannel(b, this.commandBufferSize);
				}
				array2[(int)base.ChannelCount] = new EnetChannel(byte.MaxValue, this.commandBufferSize);
				this.channelArray = array2;
			}
			List<NCommand> list = this.sentReliableCommands;
			lock (list)
			{
				this.sentReliableCommands.Clear();
			}
			this.outgoingAcknowledgementsPool = new StreamBuffer(0);
		}

		internal void ApplyRandomizedSequenceNumbers()
		{
			bool flag = !this.photonPeer.RandomizeSequenceNumbers;
			if (!flag)
			{
				EnetChannel[] array = this.channelArray;
				lock (array)
				{
					for (int i = 0; i < this.channelArray.Length; i++)
					{
						EnetChannel enetChannel = this.channelArray[i];
						int num = (int)this.photonPeer.RandomizedSequenceNumbers[i % this.photonPeer.RandomizedSequenceNumbers.Length];
						bool gcmDatagramEncryption = this.photonPeer.GcmDatagramEncryption;
						if (gcmDatagramEncryption)
						{
							enetChannel.incomingReliableSequenceNumber += num;
							enetChannel.outgoingReliableSequenceNumber += num;
							enetChannel.highestReceivedAck += num;
							enetChannel.outgoingReliableUnsequencedNumber += num;
						}
						else
						{
							enetChannel.incomingReliableSequenceNumber = num;
							enetChannel.outgoingReliableSequenceNumber = num;
							enetChannel.highestReceivedAck = num;
							enetChannel.outgoingReliableUnsequencedNumber = num;
						}
					}
				}
			}
		}

		private EnetChannel GetChannel(byte channelNumber)
		{
			return (channelNumber == byte.MaxValue) ? this.channelArray[this.channelArray.Length - 1] : this.channelArray[(int)channelNumber];
		}

		internal override bool Connect(string ipport, string proxyServerAddress, string appID, object photonToken)
		{
			bool flag = this.PhotonSocket.Connect();
			bool flag2;
			if (flag)
			{
				bool trafficStatsEnabled = base.TrafficStatsEnabled;
				if (trafficStatsEnabled)
				{
					base.TrafficStatsOutgoing.ControlCommandBytes += 44;
					base.TrafficStatsOutgoing.ControlCommandCount++;
				}
				this.peerConnectionState = ConnectionStateValue.Connecting;
				flag2 = true;
			}
			else
			{
				flag2 = false;
			}
			return flag2;
		}

		public override void OnConnect()
		{
			this.QueueOutgoingReliableCommand(this.nCommandPool.Acquire(this, 2, null, byte.MaxValue));
		}

		internal override void Disconnect()
		{
			bool flag = this.peerConnectionState == ConnectionStateValue.Disconnected || this.peerConnectionState == ConnectionStateValue.Disconnecting;
			if (!flag)
			{
				bool flag2 = this.sentReliableCommands != null;
				if (flag2)
				{
					List<NCommand> list = this.sentReliableCommands;
					lock (list)
					{
						this.sentReliableCommands.Clear();
					}
				}
				EnetChannel[] array = this.channelArray;
				lock (array)
				{
					foreach (EnetChannel enetChannel in this.channelArray)
					{
						enetChannel.clearAll();
					}
				}
				bool isSimulationEnabled = base.NetworkSimulationSettings.IsSimulationEnabled;
				base.NetworkSimulationSettings.IsSimulationEnabled = false;
				NCommand ncommand = this.nCommandPool.Acquire(this, 4, null, byte.MaxValue);
				this.peerConnectionState = ConnectionStateValue.Disconnecting;
				this.QueueOutgoingReliableCommand(ncommand);
				this.SendOutgoingCommands();
				bool trafficStatsEnabled = base.TrafficStatsEnabled;
				if (trafficStatsEnabled)
				{
					base.TrafficStatsOutgoing.CountControlCommand(ncommand.Size);
				}
				base.NetworkSimulationSettings.IsSimulationEnabled = isSimulationEnabled;
				this.PhotonSocket.Disconnect();
				this.peerConnectionState = ConnectionStateValue.Disconnected;
				base.EnqueueStatusCallback(StatusCode.Disconnect);
				byte[] array3 = this.udpBuffer;
				lock (array3)
				{
					this.datagramEncryptedConnection = false;
				}
			}
		}

		internal override void StopConnection()
		{
			bool flag = this.PhotonSocket != null;
			if (flag)
			{
				this.PhotonSocket.Disconnect();
			}
			this.peerConnectionState = ConnectionStateValue.Disconnected;
			bool flag2 = base.Listener != null;
			if (flag2)
			{
				base.Listener.OnStatusChanged(StatusCode.Disconnect);
			}
		}

		internal override void FetchServerTimestamp()
		{
			bool flag = this.peerConnectionState != ConnectionStateValue.Connected || !this.ApplicationIsInitialized;
			if (flag)
			{
				bool flag2 = base.debugOut >= DebugLevel.INFO;
				if (flag2)
				{
					base.EnqueueDebugReturn(DebugLevel.INFO, "FetchServerTimestamp() was skipped, as the client is not connected. Current ConnectionState: " + this.peerConnectionState.ToString());
				}
			}
			else
			{
				this.CreateAndEnqueueCommand(12, null, byte.MaxValue);
			}
		}

		internal override bool DispatchIncomingCommands()
		{
			int count = this.CommandQueue.Count;
			bool flag = count > 0;
			if (flag)
			{
				for (int i = 0; i < count; i++)
				{
					Queue<NCommand> commandQueue = this.CommandQueue;
					lock (commandQueue)
					{
						NCommand ncommand = this.CommandQueue.Dequeue();
						this.ExecuteCommand(ncommand);
					}
				}
			}
			for (;;)
			{
				Queue<PeerBase.MyAction> actionQueue = this.ActionQueue;
				PeerBase.MyAction myAction;
				lock (actionQueue)
				{
					bool flag4 = this.ActionQueue.Count <= 0;
					if (flag4)
					{
						break;
					}
					myAction = this.ActionQueue.Dequeue();
				}
				myAction();
			}
			NCommand ncommand2 = null;
			EnetChannel[] array = this.channelArray;
			lock (array)
			{
				for (int j = 0; j < this.channelArray.Length; j++)
				{
					EnetChannel enetChannel = this.channelArray[j];
					bool flag6 = enetChannel.incomingUnsequencedCommandsList.Count > 0;
					if (flag6)
					{
						ncommand2 = enetChannel.incomingUnsequencedCommandsList.Dequeue();
						break;
					}
					bool flag7 = enetChannel.incomingUnreliableCommandsList.Count > 0;
					if (flag7)
					{
						int num = int.MaxValue;
						foreach (int num2 in enetChannel.incomingUnreliableCommandsList.Keys)
						{
							NCommand ncommand3 = enetChannel.incomingUnreliableCommandsList[num2];
							bool flag8 = num2 < enetChannel.incomingUnreliableSequenceNumber || ncommand3.reliableSequenceNumber < enetChannel.incomingReliableSequenceNumber;
							if (flag8)
							{
								PhotonPeer photonPeer = this.photonPeer;
								int countDiscarded = photonPeer.CountDiscarded;
								photonPeer.CountDiscarded = countDiscarded + 1;
								this.commandsToRemove.Enqueue(num2);
							}
							else
							{
								bool flag9 = num2 < num;
								if (flag9)
								{
									bool flag10 = ncommand3.reliableSequenceNumber > enetChannel.incomingReliableSequenceNumber;
									if (!flag10)
									{
										num = num2;
									}
								}
							}
						}
						NonAllocDictionary<int, NCommand> incomingUnreliableCommandsList = enetChannel.incomingUnreliableCommandsList;
						while (this.commandsToRemove.Count > 0)
						{
							int num3 = this.commandsToRemove.Dequeue();
							NCommand ncommand4 = incomingUnreliableCommandsList[num3];
							incomingUnreliableCommandsList.Remove(num3);
							ncommand4.FreePayload();
							ncommand4.Release();
						}
						bool flag11 = num < int.MaxValue;
						if (flag11)
						{
							this.photonPeer.DeltaUnreliableNumber = num - enetChannel.incomingUnreliableSequenceNumber;
							ncommand2 = enetChannel.incomingUnreliableCommandsList[num];
						}
						bool flag12 = ncommand2 != null;
						if (flag12)
						{
							enetChannel.incomingUnreliableCommandsList.Remove(ncommand2.unreliableSequenceNumber);
							enetChannel.incomingUnreliableSequenceNumber = ncommand2.unreliableSequenceNumber;
							break;
						}
					}
					bool flag13 = ncommand2 == null && enetChannel.incomingReliableCommandsList.Count > 0;
					if (flag13)
					{
						enetChannel.incomingReliableCommandsList.TryGetValue(enetChannel.incomingReliableSequenceNumber + 1, out ncommand2);
						bool flag14 = ncommand2 == null;
						if (!flag14)
						{
							bool flag15 = ncommand2.commandType != 8;
							if (flag15)
							{
								enetChannel.incomingReliableSequenceNumber = ncommand2.reliableSequenceNumber;
								enetChannel.incomingReliableCommandsList.Remove(ncommand2.reliableSequenceNumber);
								break;
							}
							bool flag16 = ncommand2.fragmentsRemaining > 0;
							if (flag16)
							{
								ncommand2 = null;
							}
							else
							{
								enetChannel.incomingReliableSequenceNumber = ncommand2.reliableSequenceNumber + ncommand2.fragmentCount - 1;
								enetChannel.incomingReliableCommandsList.Remove(ncommand2.reliableSequenceNumber);
							}
							break;
						}
					}
				}
			}
			bool flag17 = ncommand2 != null && ncommand2.Payload != null;
			bool flag19;
			if (flag17)
			{
				this.ByteCountCurrentDispatch = ncommand2.Size;
				this.CommandInCurrentDispatch = ncommand2;
				bool flag18 = this.DeserializeMessageAndCallback(ncommand2.Payload);
				this.CommandInCurrentDispatch = null;
				ncommand2.FreePayload();
				ncommand2.Release();
				flag19 = true;
			}
			else
			{
				flag19 = false;
			}
			return flag19;
		}

		private int GetFragmentLength()
		{
			bool flag = this.fragmentLength == 0 || base.mtu != this.fragmentLengthMtuValue;
			if (flag)
			{
				this.fragmentLengthMtuValue = base.mtu;
				this.fragmentLength = base.mtu - 12 - 36;
				this.fragmentLengthDatagramEncrypt = ((this.photonPeer.Encryptor == null) ? 0 : this.photonPeer.Encryptor.CalculateFragmentLength());
			}
			return this.datagramEncryptedConnection ? this.fragmentLengthDatagramEncrypt : this.fragmentLength;
		}

		private int CalculatePacketSize(int inSize)
		{
			bool flag = this.datagramEncryptedConnection;
			int num;
			if (flag)
			{
				num = this.photonPeer.Encryptor.CalculateEncryptedSize(inSize + 7);
			}
			else
			{
				num = inSize;
			}
			return num;
		}

		private int CalculateInitialOffset()
		{
			bool flag = this.datagramEncryptedConnection;
			int num;
			if (flag)
			{
				num = 5;
			}
			else
			{
				int num2 = 12;
				bool crcEnabled = this.photonPeer.CrcEnabled;
				if (crcEnabled)
				{
					num2 += 4;
				}
				num = num2;
			}
			return num;
		}

		internal override bool SendAcksOnly()
		{
			bool flag = this.peerConnectionState == ConnectionStateValue.Disconnected;
			bool flag2;
			if (flag)
			{
				flag2 = false;
			}
			else
			{
				bool flag3 = this.PhotonSocket == null || !this.PhotonSocket.Connected;
				if (flag3)
				{
					flag2 = false;
				}
				else
				{
					byte[] array = this.udpBuffer;
					lock (array)
					{
						int num = 0;
						this.udpBufferIndex = this.CalculateInitialOffset();
						this.udpCommandCount = 0;
						StreamBuffer streamBuffer = this.outgoingAcknowledgementsPool;
						lock (streamBuffer)
						{
							num = this.SerializeAckToBuffer();
							this.timeLastSendAck = base.timeInt;
						}
						bool flag6 = base.timeInt > this.timeoutInt && this.sentReliableCommands.Count > 0;
						if (flag6)
						{
							int num2 = base.timeInt + 100;
							List<NCommand> list = this.sentReliableCommands;
							lock (list)
							{
								int num3 = 0;
								for (int i = 0; i < this.sentReliableCommands.Count; i++)
								{
									NCommand ncommand = this.sentReliableCommands[i];
									int num4 = ncommand.commandSentTime + ncommand.roundTripTimeout;
									bool flag8 = base.timeInt > num4;
									if (flag8)
									{
										bool flag9 = this.SerializeCommandToBuffer(ncommand, true);
										bool flag10 = flag9;
										if (flag10)
										{
											bool flag11 = base.debugOut >= DebugLevel.ALL;
											if (flag11)
											{
												base.Listener.DebugReturn(DebugLevel.ALL, string.Format("Resending: {0}. now: {1} rtt/var: {2}/{3} last recv: {4} didFit: {5}", new object[]
												{
													ncommand,
													base.timeInt,
													this.roundTripTime,
													this.roundTripTimeVariance,
													base.timeInt - this.timestampOfLastReceive,
													flag9
												}));
											}
											this.reliableCommandsRepeated++;
										}
										else
										{
											num3++;
											num2 = this.timeoutInt;
											bool flag12 = base.mtu - this.udpBufferIndex < 80;
											if (flag12)
											{
												break;
											}
										}
									}
									else
									{
										bool flag13 = num4 < num2;
										if (flag13)
										{
											num2 = num4;
										}
									}
								}
								num += num3;
								this.timeoutInt = num2;
							}
						}
						bool flag14 = this.udpCommandCount <= 0;
						if (flag14)
						{
							flag2 = false;
						}
						else
						{
							bool trafficStatsEnabled = base.TrafficStatsEnabled;
							if (trafficStatsEnabled)
							{
								TrafficStats trafficStatsOutgoing = base.TrafficStatsOutgoing;
								int totalPacketCount = trafficStatsOutgoing.TotalPacketCount;
								trafficStatsOutgoing.TotalPacketCount = totalPacketCount + 1;
								base.TrafficStatsOutgoing.TotalCommandsInPackets += (int)this.udpCommandCount;
							}
							this.SendData(this.udpBuffer, this.udpBufferIndex);
							flag2 = num > 0;
						}
					}
				}
			}
			return flag2;
		}

		internal override bool SendOutgoingCommands()
		{
			bool flag = this.peerConnectionState == ConnectionStateValue.Disconnected;
			bool flag2;
			if (flag)
			{
				flag2 = false;
			}
			else
			{
				bool flag3 = !this.PhotonSocket.Connected;
				if (flag3)
				{
					flag2 = false;
				}
				else
				{
					byte[] array = this.udpBuffer;
					lock (array)
					{
						int num = 0;
						this.udpBufferIndex = this.CalculateInitialOffset();
						this.udpCommandCount = 0;
						this.timeLastSendOutgoing = base.timeInt;
						StreamBuffer streamBuffer = this.outgoingAcknowledgementsPool;
						lock (streamBuffer)
						{
							bool flag6 = this.outgoingAcknowledgementsPool.Length > 0;
							if (flag6)
							{
								num = this.SerializeAckToBuffer();
								this.timeLastSendAck = base.timeInt;
							}
						}
						bool flag7 = base.timeInt > this.timeoutInt && this.sentReliableCommands.Count > 0;
						if (flag7)
						{
							int num2 = base.timeInt + 100;
							List<NCommand> list = this.sentReliableCommands;
							lock (list)
							{
								int num3 = 0;
								for (int i = 0; i < this.sentReliableCommands.Count; i++)
								{
									NCommand ncommand = this.sentReliableCommands[i];
									int num4 = ncommand.commandSentTime + ncommand.roundTripTimeout;
									bool flag9 = base.timeInt > num4;
									if (flag9)
									{
										bool flag10 = (int)ncommand.commandSentCount > this.photonPeer.SentCountAllowance || base.timeInt > ncommand.timeoutTime;
										if (flag10)
										{
											bool flag11 = base.debugOut >= DebugLevel.WARNING;
											if (flag11)
											{
												base.Listener.DebugReturn(DebugLevel.WARNING, string.Format("Timeout-disconnect! Command: {0} now: {1} challenge: {2}", ncommand, base.timeInt, Convert.ToString(this.challenge, 16)));
												bool flag12 = base.debugOut >= DebugLevel.INFO;
												if (flag12)
												{
													base.Listener.DebugReturn(DebugLevel.INFO, string.Format("QueuedOutgoing: {0} channel.LowestUnAckd: {1} sentReliableCommands: {2}", this.QueuedOutgoingCommandsCount, this.GetChannel(ncommand.commandChannelID).lowestUnacknowledgedSequenceNumber, this.sentReliableCommands.Count));
												}
											}
											this.peerConnectionState = ConnectionStateValue.Zombie;
											base.EnqueueStatusCallback(StatusCode.TimeoutDisconnect);
											this.Disconnect();
											ncommand.Release();
											return false;
										}
										bool flag13 = this.SerializeCommandToBuffer(ncommand, true);
										bool flag14 = flag13;
										if (flag14)
										{
											bool flag15 = base.debugOut >= DebugLevel.ALL;
											if (flag15)
											{
												base.Listener.DebugReturn(DebugLevel.ALL, string.Format("Resending: {0}. now: {1} rtt/var: {2}/{3} last recv: {4}", new object[]
												{
													ncommand,
													base.timeInt,
													this.roundTripTime,
													this.roundTripTimeVariance,
													base.timeInt - this.timestampOfLastReceive
												}));
											}
											this.reliableCommandsRepeated++;
										}
										else
										{
											num3++;
											num2 = this.timeoutInt;
											bool flag16 = base.mtu - this.udpBufferIndex < 80;
											if (flag16)
											{
												break;
											}
										}
									}
									else
									{
										bool flag17 = num4 < num2;
										if (flag17)
										{
											num2 = num4;
										}
									}
								}
								num += num3;
								this.timeoutInt = num2;
							}
						}
						bool flag18 = this.peerConnectionState == ConnectionStateValue.Connected && base.timePingInterval > 0 && this.sentReliableCommands.Count == 0 && base.timeInt - this.timeLastAckReceive > base.timePingInterval && this.CalculatePacketSize(this.udpBufferIndex + 12) <= base.mtu;
						if (flag18)
						{
							NCommand ncommand2 = this.nCommandPool.Acquire(this, 5, null, byte.MaxValue);
							this.QueueOutgoingReliableCommand(ncommand2);
							bool trafficStatsEnabled = base.TrafficStatsEnabled;
							if (trafficStatsEnabled)
							{
								base.TrafficStatsOutgoing.CountControlCommand(ncommand2.Size);
							}
						}
						bool sendWindowUpdateRequired = this.sendWindowUpdateRequired;
						if (sendWindowUpdateRequired)
						{
							this.UpdateSendWindow();
						}
						EnetChannel[] array2 = this.channelArray;
						lock (array2)
						{
							for (int j = 0; j < this.channelArray.Length; j++)
							{
								EnetChannel enetChannel = this.channelArray[j];
								EnetChannel enetChannel2 = enetChannel;
								lock (enetChannel2)
								{
									int num5 = enetChannel.lowestUnacknowledgedSequenceNumber + this.photonPeer.SendWindowSize;
									num += this.SerializeToBuffer(enetChannel.outgoingReliableCommandsList, num5);
									num += this.SerializeToBuffer(enetChannel.outgoingUnreliableCommandsList, num5);
								}
							}
						}
						bool flag21 = this.udpCommandCount <= 0;
						if (flag21)
						{
							flag2 = false;
						}
						else
						{
							bool trafficStatsEnabled2 = base.TrafficStatsEnabled;
							if (trafficStatsEnabled2)
							{
								TrafficStats trafficStatsOutgoing = base.TrafficStatsOutgoing;
								int totalPacketCount = trafficStatsOutgoing.TotalPacketCount;
								trafficStatsOutgoing.TotalPacketCount = totalPacketCount + 1;
								base.TrafficStatsOutgoing.TotalCommandsInPackets += (int)this.udpCommandCount;
							}
							this.SendData(this.udpBuffer, this.udpBufferIndex);
							flag2 = num > 0;
						}
					}
				}
			}
			return flag2;
		}

		private void UpdateSendWindow()
		{
			this.sendWindowUpdateRequired = false;
			bool flag = this.photonPeer.SendWindowSize <= 0;
			if (!flag)
			{
				bool flag2 = this.sentReliableCommands.Count == 0;
				if (flag2)
				{
					EnetChannel[] array = this.channelArray;
					lock (array)
					{
						for (int i = 0; i < this.channelArray.Length; i++)
						{
							EnetChannel enetChannel = this.channelArray[i];
							enetChannel.reliableCommandsInFlight = 0;
							enetChannel.lowestUnacknowledgedSequenceNumber = enetChannel.highestReceivedAck + 1;
						}
					}
				}
				else
				{
					this.channelsToUpdateLowestSent.Clear();
					EnetChannel[] array2 = this.channelArray;
					lock (array2)
					{
						for (int j = 0; j < this.channelArray.Length; j++)
						{
							EnetChannel enetChannel2 = this.channelArray[j];
							bool flag5 = enetChannel2.ChannelNumber != byte.MaxValue && enetChannel2.reliableCommandsInFlight > 0;
							if (flag5)
							{
								this.channelsToUpdateLowestSent.Add(enetChannel2.ChannelNumber);
							}
						}
					}
					bool flag6 = this.lowestSentSequenceNumber == null || this.lowestSentSequenceNumber.Length != this.channelArray.Length;
					if (flag6)
					{
						this.lowestSentSequenceNumber = new int[this.channelArray.Length];
					}
					else
					{
						for (int k = 0; k < this.lowestSentSequenceNumber.Length; k++)
						{
							this.lowestSentSequenceNumber[k] = 0;
						}
					}
					List<NCommand> list = this.sentReliableCommands;
					lock (list)
					{
						for (int l = 0; l < this.sentReliableCommands.Count; l++)
						{
							NCommand ncommand = this.sentReliableCommands[l];
							bool flag8 = ncommand.IsFlaggedUnsequenced || ncommand.commandChannelID == byte.MaxValue;
							if (!flag8)
							{
								int commandChannelID = (int)ncommand.commandChannelID;
								bool flag9 = this.channelsToUpdateLowestSent.Contains(ncommand.commandChannelID);
								if (flag9)
								{
									bool flag10 = this.lowestSentSequenceNumber[commandChannelID] == 0;
									if (flag10)
									{
										this.lowestSentSequenceNumber[commandChannelID] = ncommand.reliableSequenceNumber;
									}
									this.channelsToUpdateLowestSent.Remove(ncommand.commandChannelID);
									bool flag11 = this.channelsToUpdateLowestSent.Count == 0;
									if (flag11)
									{
										break;
									}
								}
							}
						}
					}
					EnetChannel[] array3 = this.channelArray;
					lock (array3)
					{
						for (int m = 0; m < this.channelArray.Length; m++)
						{
							EnetChannel enetChannel3 = this.channelArray[m];
							enetChannel3.lowestUnacknowledgedSequenceNumber = ((this.lowestSentSequenceNumber[m] > 0) ? this.lowestSentSequenceNumber[m] : (enetChannel3.highestReceivedAck + 1));
						}
					}
				}
			}
		}

		internal override bool EnqueuePhotonMessage(StreamBuffer opBytes, SendOptions sendParams)
		{
			byte b = 7;
			bool flag = sendParams.DeliveryMode == DeliveryMode.UnreliableUnsequenced;
			if (flag)
			{
				b = 11;
			}
			else
			{
				bool flag2 = sendParams.DeliveryMode == DeliveryMode.ReliableUnsequenced;
				if (flag2)
				{
					b = 14;
				}
				else
				{
					bool flag3 = sendParams.DeliveryMode == DeliveryMode.Reliable;
					if (flag3)
					{
						b = 6;
					}
				}
			}
			return this.CreateAndEnqueueCommand(b, opBytes, sendParams.Channel);
		}

		internal bool CreateAndEnqueueCommand(byte commandType, StreamBuffer payload, byte channelNumber)
		{
			EnetChannel channel = this.GetChannel(channelNumber);
			this.ByteCountLastOperation = 0;
			int num = this.GetFragmentLength();
			bool flag = num == 0;
			if (flag)
			{
				num = 1000;
				base.EnqueueDebugReturn(DebugLevel.WARNING, "Value of currentFragmentSize should not be 0. Corrected to 1000.");
			}
			bool flag2 = payload == null || payload.Length <= num;
			if (flag2)
			{
				NCommand ncommand = this.nCommandPool.Acquire(this, commandType, payload, channel.ChannelNumber);
				bool isFlaggedReliable = ncommand.IsFlaggedReliable;
				if (isFlaggedReliable)
				{
					this.QueueOutgoingReliableCommand(ncommand);
					this.ByteCountLastOperation = ncommand.Size;
					bool trafficStatsEnabled = base.TrafficStatsEnabled;
					if (trafficStatsEnabled)
					{
						base.TrafficStatsOutgoing.CountReliableOpCommand(ncommand.Size);
						base.TrafficStatsGameLevel.CountOperation(ncommand.Size);
					}
				}
				else
				{
					this.QueueOutgoingUnreliableCommand(ncommand);
					this.ByteCountLastOperation = ncommand.Size;
					bool trafficStatsEnabled2 = base.TrafficStatsEnabled;
					if (trafficStatsEnabled2)
					{
						base.TrafficStatsOutgoing.CountUnreliableOpCommand(ncommand.Size);
						base.TrafficStatsGameLevel.CountOperation(ncommand.Size);
					}
				}
			}
			else
			{
				bool flag3 = commandType == 14 || commandType == 11;
				int num2 = (payload.Length + num - 1) / num;
				int num3 = (flag3 ? channel.outgoingReliableUnsequencedNumber : channel.outgoingReliableSequenceNumber) + 1;
				byte[] buffer = payload.GetBuffer();
				int num4 = 0;
				for (int i = 0; i < payload.Length; i += num)
				{
					bool flag4 = payload.Length - i < num;
					if (flag4)
					{
						num = payload.Length - i;
					}
					StreamBuffer streamBuffer = PeerBase.MessageBufferPoolGet();
					streamBuffer.Write(buffer, i, num);
					NCommand ncommand2 = this.nCommandPool.Acquire(this, flag3 ? 15 : 8, streamBuffer, channel.ChannelNumber);
					ncommand2.fragmentNumber = num4;
					ncommand2.startSequenceNumber = num3;
					ncommand2.fragmentCount = num2;
					ncommand2.totalLength = payload.Length;
					ncommand2.fragmentOffset = i;
					this.QueueOutgoingReliableCommand(ncommand2);
					this.ByteCountLastOperation += ncommand2.Size;
					bool trafficStatsEnabled3 = base.TrafficStatsEnabled;
					if (trafficStatsEnabled3)
					{
						base.TrafficStatsOutgoing.CountFragmentOpCommand(ncommand2.Size);
						base.TrafficStatsGameLevel.CountOperation(ncommand2.Size);
					}
					num4++;
				}
				PeerBase.MessageBufferPoolPut(payload);
			}
			return true;
		}

		internal int SerializeAckToBuffer()
		{
			this.outgoingAcknowledgementsPool.Seek(0L, SeekOrigin.Begin);
			while (this.outgoingAcknowledgementsPool.Position + 20 <= this.outgoingAcknowledgementsPool.Length)
			{
				bool flag = this.CalculatePacketSize(this.udpBufferIndex + 20) > base.mtu;
				if (flag)
				{
					bool flag2 = base.debugOut >= DebugLevel.ALL;
					if (flag2)
					{
						base.Listener.DebugReturn(DebugLevel.ALL, "UDP package is full. Commands in Package: " + this.udpCommandCount.ToString() + ". bytes left in queue: " + this.outgoingAcknowledgementsPool.Position.ToString());
					}
					break;
				}
				int num;
				byte[] bufferAndAdvance = this.outgoingAcknowledgementsPool.GetBufferAndAdvance(20, out num);
				Buffer.BlockCopy(bufferAndAdvance, num, this.udpBuffer, this.udpBufferIndex, 20);
				this.udpBufferIndex += 20;
				this.udpCommandCount += 1;
			}
			this.outgoingAcknowledgementsPool.Compact();
			this.outgoingAcknowledgementsPool.Position = this.outgoingAcknowledgementsPool.Length;
			return this.outgoingAcknowledgementsPool.Length / 20;
		}

		internal int SerializeToBuffer(Queue<NCommand> commandList, int channelSequenceLimit)
		{
			while (commandList.Count > 0)
			{
				NCommand ncommand = commandList.Peek();
				bool flag = ncommand == null;
				if (flag)
				{
					commandList.Dequeue();
				}
				else
				{
					bool flag2 = ncommand.IsFlaggedReliable && ncommand.commandChannelID != byte.MaxValue && this.photonPeer.SendWindowSize > 0;
					if (flag2)
					{
						bool flag3 = ncommand.reliableSequenceNumber >= channelSequenceLimit;
						if (flag3)
						{
							return 0;
						}
					}
					bool flag4 = this.SerializeCommandToBuffer(ncommand, false);
					bool flag5 = flag4;
					if (!flag5)
					{
						bool flag6 = base.debugOut >= DebugLevel.ALL;
						if (flag6)
						{
							base.Listener.DebugReturn(DebugLevel.ALL, "UDP package is full. Commands in Package: " + this.udpCommandCount.ToString() + " commandList.Count: " + commandList.Count.ToString());
						}
						break;
					}
					commandList.Dequeue();
				}
			}
			return commandList.Count;
		}

		private bool SerializeCommandToBuffer(NCommand command, bool commandIsInSentQueue = false)
		{
			bool flag = command == null;
			bool flag2;
			if (flag)
			{
				flag2 = true;
			}
			else
			{
				bool flag3 = this.CalculatePacketSize(this.udpBufferIndex + command.Size) > base.mtu;
				if (flag3)
				{
					flag2 = false;
				}
				else
				{
					command.SerializeHeader(this.udpBuffer, ref this.udpBufferIndex);
					bool flag4 = command.SizeOfPayload > 0;
					if (flag4)
					{
						Buffer.BlockCopy(command.Serialize(), 0, this.udpBuffer, this.udpBufferIndex, command.SizeOfPayload);
						this.udpBufferIndex += command.SizeOfPayload;
					}
					this.udpCommandCount += 1;
					bool isFlaggedReliable = command.IsFlaggedReliable;
					if (isFlaggedReliable)
					{
						this.QueueSentCommand(command, commandIsInSentQueue);
					}
					else
					{
						command.FreePayload();
						command.Release();
					}
					flag2 = true;
				}
			}
			return flag2;
		}

		internal void SendData(byte[] data, int length)
		{
			try
			{
				bool flag = this.datagramEncryptedConnection;
				if (flag)
				{
					this.SendDataEncrypted(data, length);
				}
				else
				{
					int num = 0;
					Protocol.Serialize(this.peerID, data, ref num);
					data[2] = (this.photonPeer.CrcEnabled ? 204 : 0);
					data[3] = this.udpCommandCount;
					num = 4;
					Protocol.Serialize(base.timeInt, data, ref num);
					Protocol.Serialize(this.challenge, data, ref num);
					bool crcEnabled = this.photonPeer.CrcEnabled;
					if (crcEnabled)
					{
						Protocol.Serialize(0, data, ref num);
						uint num2 = SupportClass.CalculateCrc(data, length);
						num -= 4;
						Protocol.Serialize((int)num2, data, ref num);
					}
					this.SendToSocket(data, length);
				}
			}
			catch (Exception ex)
			{
				bool flag2 = base.debugOut >= DebugLevel.ERROR;
				if (flag2)
				{
					base.Listener.DebugReturn(DebugLevel.ERROR, ex.ToString());
				}
				SupportClass.WriteStackTrace(ex);
			}
		}

		private void SendToSocket(byte[] data, int length)
		{
			this.bytesOut += (long)length;
			ITrafficRecorder trafficRecorder = this.photonPeer.TrafficRecorder;
			bool flag = trafficRecorder != null && trafficRecorder.Enabled;
			if (flag)
			{
				trafficRecorder.Record(data, length, false, this.peerID, this.PhotonSocket);
			}
			bool isSimulationEnabled = base.NetworkSimulationSettings.IsSimulationEnabled;
			if (isSimulationEnabled)
			{
				byte[] array = new byte[length];
				Buffer.BlockCopy(data, 0, array, 0, length);
				base.SendNetworkSimulated(array);
			}
			else
			{
				int timeInt = base.timeInt;
				this.PhotonSocket.Send(data, length);
				int num = base.timeInt - timeInt;
				bool flag2 = num > this.longestSentCall;
				if (flag2)
				{
					this.longestSentCall = num;
				}
			}
		}

		private void SendDataEncrypted(byte[] data, int length)
		{
			bool flag = this.bufferForEncryption == null || this.bufferForEncryption.Length != base.mtu;
			if (flag)
			{
				this.bufferForEncryption = new byte[base.mtu];
			}
			byte[] array = this.bufferForEncryption;
			int num = 0;
			Protocol.Serialize(this.peerID, array, ref num);
			array[2] = 1;
			num++;
			Protocol.Serialize(this.challenge, array, ref num);
			data[0] = this.udpCommandCount;
			int num2 = 1;
			Protocol.Serialize(base.timeInt, data, ref num2);
			int num3 = array.Length - num;
			this.photonPeer.Encryptor.Encrypt2(data, length, array, array, num, ref num3);
			this.SendToSocket(array, num3 + num);
		}

		internal void QueueSentCommand(NCommand command, bool commandIsAlreadyInSentQueue = false)
		{
			command.commandSentTime = base.timeInt;
			bool flag = command.roundTripTimeout == 0;
			if (flag)
			{
				command.roundTripTimeout = Math.Min(this.roundTripTime + 4 * this.roundTripTimeVariance, this.photonPeer.InitialResendTimeMax);
				command.timeoutTime = base.timeInt + base.DisconnectTimeout;
				this.reliableCommandsSent++;
			}
			else
			{
				bool flag2 = command.commandSentCount <= this.photonPeer.QuickResendAttempts && this.sentReliableCommands.Count < 25;
				if (!flag2)
				{
					command.roundTripTimeout *= 2;
				}
			}
			command.commandSentCount += 1;
			int num = command.commandSentTime + command.roundTripTimeout;
			bool flag3 = num < this.timeoutInt;
			if (flag3)
			{
				this.timeoutInt = num;
			}
			bool flag4 = !commandIsAlreadyInSentQueue;
			if (flag4)
			{
				EnetChannel channel = this.GetChannel(command.commandChannelID);
				channel.reliableCommandsInFlight++;
				List<NCommand> list = this.sentReliableCommands;
				lock (list)
				{
					this.sentReliableCommands.Add(command);
				}
			}
		}

		internal void QueueOutgoingReliableCommand(NCommand command)
		{
			EnetChannel channel = this.GetChannel(command.commandChannelID);
			EnetChannel enetChannel = channel;
			lock (enetChannel)
			{
				bool flag2 = command.reliableSequenceNumber == 0;
				if (flag2)
				{
					bool isFlaggedUnsequenced = command.IsFlaggedUnsequenced;
					if (isFlaggedUnsequenced)
					{
						EnetChannel enetChannel2 = channel;
						int num = enetChannel2.outgoingReliableUnsequencedNumber + 1;
						enetChannel2.outgoingReliableUnsequencedNumber = num;
						command.reliableSequenceNumber = num;
					}
					else
					{
						EnetChannel enetChannel3 = channel;
						int num = enetChannel3.outgoingReliableSequenceNumber + 1;
						enetChannel3.outgoingReliableSequenceNumber = num;
						command.reliableSequenceNumber = num;
					}
				}
				channel.outgoingReliableCommandsList.Enqueue(command);
			}
		}

		internal void QueueOutgoingUnreliableCommand(NCommand command)
		{
			EnetChannel channel = this.GetChannel(command.commandChannelID);
			EnetChannel enetChannel = channel;
			lock (enetChannel)
			{
				bool isFlaggedUnsequenced = command.IsFlaggedUnsequenced;
				if (isFlaggedUnsequenced)
				{
					command.reliableSequenceNumber = 0;
					int num = this.outgoingUnsequencedGroupNumber + 1;
					this.outgoingUnsequencedGroupNumber = num;
					command.unsequencedGroupNumber = num;
				}
				else
				{
					command.reliableSequenceNumber = channel.outgoingReliableSequenceNumber;
					EnetChannel enetChannel2 = channel;
					int num = enetChannel2.outgoingUnreliableSequenceNumber + 1;
					enetChannel2.outgoingUnreliableSequenceNumber = num;
					command.unreliableSequenceNumber = num;
				}
				bool flag2 = !this.photonPeer.SendInCreationOrder;
				if (flag2)
				{
					channel.outgoingUnreliableCommandsList.Enqueue(command);
				}
				else
				{
					channel.outgoingReliableCommandsList.Enqueue(command);
				}
			}
		}

		internal void QueueOutgoingAcknowledgement(NCommand readCommand, int sendTime)
		{
			StreamBuffer streamBuffer = this.outgoingAcknowledgementsPool;
			lock (streamBuffer)
			{
				int num;
				byte[] bufferAndAdvance = this.outgoingAcknowledgementsPool.GetBufferAndAdvance(20, out num);
				NCommand.CreateAck(bufferAndAdvance, num, readCommand, sendTime);
			}
		}

		internal override void ReceiveIncomingCommands(byte[] inBuff, int inDataLength)
		{
			this.timestampOfLastReceive = base.timeInt;
			bool flag = this.peerConnectionState == ConnectionStateValue.Disconnected;
			if (!flag)
			{
				try
				{
					int num = 0;
					short num2;
					Protocol.Deserialize(out num2, inBuff, ref num);
					byte b = inBuff[num++];
					bool flag2 = b == 1;
					byte b2;
					if (flag2)
					{
						bool flag3 = this.photonPeer.Encryptor == null;
						if (flag3)
						{
							return;
						}
						int num3;
						Protocol.Deserialize(out num3, inBuff, ref num);
						bool flag4 = num3 != this.challenge;
						if (flag4)
						{
							this.packetLossByChallenge++;
							return;
						}
						int num4;
						inBuff = this.photonPeer.Encryptor.Decrypt2(inBuff, num, inDataLength - num, inBuff, out num4);
						bool flag5 = !this.datagramEncryptedConnection;
						if (flag5)
						{
							byte[] array = this.udpBuffer;
							lock (array)
							{
								this.datagramEncryptedConnection = true;
								this.fragmentLength = 0;
							}
						}
						num = 0;
						b2 = inBuff[num++];
						Protocol.Deserialize(out this.serverSentTime, inBuff, ref num);
						this.bytesIn += (long)inDataLength;
					}
					else
					{
						bool flag7 = this.datagramEncryptedConnection;
						if (flag7)
						{
							bool flag8 = base.debugOut >= DebugLevel.WARNING;
							if (flag8)
							{
								base.EnqueueDebugReturn(DebugLevel.WARNING, "Ignored received package. Connection requires Datagram Encryption but received unencrypted datagram.");
							}
							return;
						}
						b2 = inBuff[num++];
						Protocol.Deserialize(out this.serverSentTime, inBuff, ref num);
						int num3;
						Protocol.Deserialize(out num3, inBuff, ref num);
						bool flag9 = num3 != this.challenge;
						if (flag9)
						{
							this.packetLossByChallenge++;
							bool flag10 = this.peerConnectionState != ConnectionStateValue.Disconnected && base.debugOut >= DebugLevel.ALL;
							if (flag10)
							{
								base.EnqueueDebugReturn(DebugLevel.ALL, "Ignored received package due to wrong challenge. Received:" + num3.ToString() + " local: " + this.challenge.ToString());
							}
							return;
						}
						bool flag11 = b == 204;
						if (flag11)
						{
							int num5;
							Protocol.Deserialize(out num5, inBuff, ref num);
							this.bytesIn += 4L;
							num -= 4;
							Protocol.Serialize(0, inBuff, ref num);
							uint num6 = SupportClass.CalculateCrc(inBuff, inDataLength);
							bool flag12 = num5 != (int)num6;
							if (flag12)
							{
								this.packetLossByCrc++;
								bool flag13 = this.peerConnectionState != ConnectionStateValue.Disconnected && base.debugOut >= DebugLevel.INFO;
								if (flag13)
								{
									base.EnqueueDebugReturn(DebugLevel.INFO, string.Format("Ignored package due to wrong CRC. Incoming:  {0:X} Local: {1:X}", (uint)num5, num6));
								}
								return;
							}
						}
						this.bytesIn += 12L;
					}
					bool trafficStatsEnabled = base.TrafficStatsEnabled;
					if (trafficStatsEnabled)
					{
						TrafficStats trafficStatsIncoming = base.TrafficStatsIncoming;
						int totalPacketCount = trafficStatsIncoming.TotalPacketCount;
						trafficStatsIncoming.TotalPacketCount = totalPacketCount + 1;
						base.TrafficStatsIncoming.TotalCommandsInPackets += (int)b2;
					}
					bool flag14 = (int)b2 > this.commandBufferSize || b2 <= 0;
					if (flag14)
					{
						base.EnqueueDebugReturn(DebugLevel.ERROR, "too many/few incoming commands in package: " + b2.ToString() + " > " + this.commandBufferSize.ToString());
					}
					bool flag15 = false;
					for (int i = 0; i < (int)b2; i++)
					{
						NCommand ncommand = this.nCommandPool.Acquire(this, inBuff, ref num);
						bool flag16 = ncommand.commandType == 1 || ncommand.commandType == 16;
						if (flag16)
						{
							this.ExecuteCommand(ncommand);
							flag15 = true;
						}
						else
						{
							Queue<NCommand> commandQueue = this.CommandQueue;
							lock (commandQueue)
							{
								this.CommandQueue.Enqueue(ncommand);
							}
						}
						bool isFlaggedReliable = ncommand.IsFlaggedReliable;
						if (isFlaggedReliable)
						{
							this.QueueOutgoingAcknowledgement(ncommand, this.serverSentTime);
							bool trafficStatsEnabled2 = base.TrafficStatsEnabled;
							if (trafficStatsEnabled2)
							{
								base.TrafficStatsIncoming.TimestampOfLastReliableCommand = base.timeInt;
								base.TrafficStatsOutgoing.CountControlCommand(20);
							}
						}
					}
					bool flag18 = flag15;
					if (flag18)
					{
						this.sendWindowUpdateRequired = true;
					}
				}
				catch (Exception ex)
				{
					bool flag19 = base.debugOut >= DebugLevel.ERROR;
					if (flag19)
					{
						base.EnqueueDebugReturn(DebugLevel.ERROR, string.Format("Exception while reading commands from incoming data: {0}", ex));
					}
					SupportClass.WriteStackTrace(ex);
				}
			}
		}

		internal void ExecuteCommand(NCommand command)
		{
			switch (command.commandType)
			{
			case 1:
			case 16:
			{
				bool trafficStatsEnabled = base.TrafficStatsEnabled;
				if (trafficStatsEnabled)
				{
					base.TrafficStatsIncoming.TimestampOfLastAck = base.timeInt;
					base.TrafficStatsIncoming.CountControlCommand(command.Size);
				}
				this.timeLastAckReceive = base.timeInt;
				this.lastRoundTripTime = base.timeInt - command.ackReceivedSentTime;
				bool flag = this.lastRoundTripTime < 0 || this.lastRoundTripTime > 10000;
				if (flag)
				{
					bool flag2 = base.debugOut >= DebugLevel.INFO;
					if (flag2)
					{
						base.EnqueueDebugReturn(DebugLevel.INFO, "Measured lastRoundtripTime is suspicious: " + this.lastRoundTripTime.ToString() + " for command: " + ((command != null) ? command.ToString() : null));
					}
					this.lastRoundTripTime = this.roundTripTime * 4;
				}
				NCommand ncommand = this.RemoveSentReliableCommand(command.ackReceivedReliableSequenceNumber, (int)command.commandChannelID, command.commandType == 16);
				command.Release();
				bool flag3 = ncommand != null;
				if (flag3)
				{
					ncommand.FreePayload();
					EnetChannel channel = this.GetChannel(ncommand.commandChannelID);
					EnetChannel enetChannel = channel;
					lock (enetChannel)
					{
						bool flag5 = ncommand.reliableSequenceNumber > channel.highestReceivedAck;
						if (flag5)
						{
							channel.highestReceivedAck = ncommand.reliableSequenceNumber;
						}
						channel.reliableCommandsInFlight--;
					}
					bool flag6 = ncommand.commandType == 12;
					if (flag6)
					{
						bool flag7 = this.lastRoundTripTime <= this.roundTripTime;
						if (flag7)
						{
							this.serverTimeOffset = this.serverSentTime + (this.lastRoundTripTime >> 1) - base.timeInt;
							this.serverTimeOffsetIsAvailable = true;
						}
						else
						{
							this.FetchServerTimestamp();
						}
					}
					else
					{
						base.UpdateRoundTripTimeAndVariance(this.lastRoundTripTime);
						bool flag8 = ncommand.commandType == 4 && this.peerConnectionState == ConnectionStateValue.Disconnecting;
						if (flag8)
						{
							bool flag9 = base.debugOut >= DebugLevel.INFO;
							if (flag9)
							{
								base.EnqueueDebugReturn(DebugLevel.INFO, "Received ACK for previously sent Disconnect command.");
							}
							base.EnqueueActionForDispatch(delegate
							{
								this.PhotonSocket.Disconnect();
							});
						}
						else
						{
							bool flag10 = ncommand.commandType == 2;
							if (flag10)
							{
								bool flag11 = this.lastRoundTripTime < 0;
								if (!flag11)
								{
									bool flag12 = this.lastRoundTripTime <= 15;
									if (flag12)
									{
										this.roundTripTime = 15;
										this.roundTripTimeVariance = 5;
									}
									else
									{
										this.roundTripTime = this.lastRoundTripTime;
									}
								}
							}
						}
					}
					ncommand.Release();
				}
				break;
			}
			case 2:
			case 5:
			{
				bool trafficStatsEnabled2 = base.TrafficStatsEnabled;
				if (trafficStatsEnabled2)
				{
					base.TrafficStatsIncoming.CountControlCommand(command.Size);
				}
				command.Release();
				break;
			}
			case 3:
			{
				bool trafficStatsEnabled3 = base.TrafficStatsEnabled;
				if (trafficStatsEnabled3)
				{
					base.TrafficStatsIncoming.CountControlCommand(command.Size);
				}
				bool flag13 = this.peerConnectionState == ConnectionStateValue.Connecting;
				if (flag13)
				{
					byte[] array = base.WriteInitRequest();
					this.CreateAndEnqueueCommand(6, new StreamBuffer(array), 0);
					bool randomizeSequenceNumbers = this.photonPeer.RandomizeSequenceNumbers;
					if (randomizeSequenceNumbers)
					{
						this.ApplyRandomizedSequenceNumbers();
					}
					this.peerConnectionState = ConnectionStateValue.Connected;
				}
				command.Release();
				break;
			}
			case 4:
			{
				bool trafficStatsEnabled4 = base.TrafficStatsEnabled;
				if (trafficStatsEnabled4)
				{
					base.TrafficStatsIncoming.CountControlCommand(command.Size);
				}
				StatusCode statusCode = StatusCode.DisconnectByServerReasonUnknown;
				bool flag14 = command.reservedByte == 1;
				if (flag14)
				{
					statusCode = StatusCode.DisconnectByServerLogic;
				}
				else
				{
					bool flag15 = command.reservedByte == 2;
					if (flag15)
					{
						statusCode = StatusCode.DisconnectByServerTimeout;
					}
					else
					{
						bool flag16 = command.reservedByte == 3;
						if (flag16)
						{
							statusCode = StatusCode.DisconnectByServerUserLimit;
						}
					}
				}
				bool flag17 = base.debugOut >= DebugLevel.INFO;
				if (flag17)
				{
					base.Listener.DebugReturn(DebugLevel.INFO, string.Concat(new string[]
					{
						"Server ",
						base.ServerAddress,
						" sent disconnect. PeerId: ",
						((ushort)this.peerID).ToString(),
						" RTT/Variance:",
						this.roundTripTime.ToString(),
						"/",
						this.roundTripTimeVariance.ToString(),
						" reason byte: ",
						command.reservedByte.ToString(),
						" peerConnectionState: ",
						this.peerConnectionState.ToString()
					}));
				}
				bool flag18 = this.peerConnectionState != ConnectionStateValue.Disconnected && this.peerConnectionState != ConnectionStateValue.Disconnecting;
				if (flag18)
				{
					base.EnqueueStatusCallback(statusCode);
					this.Disconnect();
				}
				command.Release();
				break;
			}
			case 6:
			case 7:
			case 11:
			case 14:
			{
				bool trafficStatsEnabled5 = base.TrafficStatsEnabled;
				if (trafficStatsEnabled5)
				{
					bool isFlaggedReliable = command.IsFlaggedReliable;
					if (isFlaggedReliable)
					{
						base.TrafficStatsIncoming.CountReliableOpCommand(command.Size);
					}
					else
					{
						base.TrafficStatsIncoming.CountUnreliableOpCommand(command.Size);
					}
				}
				bool flag19 = this.peerConnectionState == ConnectionStateValue.Connected && this.QueueIncomingCommand(command);
				bool flag20 = !flag19;
				if (flag20)
				{
					command.Release();
				}
				break;
			}
			case 8:
			case 15:
			{
				bool flag21 = this.peerConnectionState != ConnectionStateValue.Connected;
				if (flag21)
				{
					command.Release();
				}
				else
				{
					bool trafficStatsEnabled6 = base.TrafficStatsEnabled;
					if (trafficStatsEnabled6)
					{
						base.TrafficStatsIncoming.CountFragmentOpCommand(command.Size);
					}
					bool flag22 = command.fragmentNumber > command.fragmentCount || command.fragmentOffset >= command.totalLength || command.fragmentOffset + command.Payload.Length > command.totalLength;
					if (flag22)
					{
						bool flag23 = base.debugOut >= DebugLevel.ERROR;
						if (flag23)
						{
							base.Listener.DebugReturn(DebugLevel.ERROR, "Received fragment has bad size: " + ((command != null) ? command.ToString() : null));
						}
						command.Release();
					}
					else
					{
						bool flag24 = command.commandType == 8;
						EnetChannel channel2 = this.GetChannel(command.commandChannelID);
						NCommand ncommand2 = null;
						bool flag25 = channel2.TryGetFragment(command.startSequenceNumber, flag24, out ncommand2);
						bool flag26 = flag25 && ncommand2.fragmentsRemaining <= 0;
						if (flag26)
						{
							command.Release();
						}
						else
						{
							bool flag27 = this.QueueIncomingCommand(command);
							bool flag28 = !flag27;
							if (flag28)
							{
								command.Release();
							}
							else
							{
								bool flag29 = command.reliableSequenceNumber != command.startSequenceNumber;
								if (flag29)
								{
									bool flag30 = flag25;
									if (flag30)
									{
										ncommand2.fragmentsRemaining--;
									}
								}
								else
								{
									ncommand2 = command;
									ncommand2.fragmentsRemaining--;
									NCommand ncommand3 = null;
									int num = command.startSequenceNumber + 1;
									while (ncommand2.fragmentsRemaining > 0 && num < ncommand2.startSequenceNumber + ncommand2.fragmentCount)
									{
										bool flag31 = channel2.TryGetFragment(num++, flag24, out ncommand3);
										if (flag31)
										{
											ncommand2.fragmentsRemaining--;
										}
									}
								}
								bool flag32 = ncommand2 == null || ncommand2.fragmentsRemaining > 0;
								if (!flag32)
								{
									StreamBuffer streamBuffer = PeerBase.MessageBufferPoolGet();
									streamBuffer.Position = 0;
									streamBuffer.SetCapacityMinimum(ncommand2.totalLength);
									byte[] buffer = streamBuffer.GetBuffer();
									for (int i = ncommand2.startSequenceNumber; i < ncommand2.startSequenceNumber + ncommand2.fragmentCount; i++)
									{
										NCommand ncommand4;
										bool flag33 = channel2.TryGetFragment(i, flag24, out ncommand4);
										if (!flag33)
										{
											throw new Exception("startCommand.fragmentsRemaining was 0 but not all fragments were found to be combined!");
										}
										Buffer.BlockCopy(ncommand4.Payload.GetBuffer(), 0, buffer, ncommand4.fragmentOffset, ncommand4.Payload.Length);
										ncommand4.FreePayload();
										channel2.RemoveFragment(ncommand4.reliableSequenceNumber, flag24);
										bool flag34 = ncommand4.fragmentNumber > 0;
										if (flag34)
										{
											ncommand4.Release();
										}
									}
									streamBuffer.SetLength((long)ncommand2.totalLength);
									ncommand2.Payload = streamBuffer;
									ncommand2.Size = 12 * ncommand2.fragmentCount + ncommand2.totalLength;
									bool flag35 = flag24;
									if (flag35)
									{
										channel2.incomingReliableCommandsList.Add(ncommand2.startSequenceNumber, ncommand2);
									}
									else
									{
										channel2.incomingUnsequencedCommandsList.Enqueue(ncommand2);
									}
								}
							}
						}
					}
				}
				break;
			}
			}
		}

		internal bool QueueIncomingCommand(NCommand command)
		{
			EnetChannel channel = this.GetChannel(command.commandChannelID);
			bool flag = channel == null;
			bool flag3;
			if (flag)
			{
				bool flag2 = base.debugOut >= DebugLevel.ERROR;
				if (flag2)
				{
					base.Listener.DebugReturn(DebugLevel.ERROR, "Received command for non-existing channel: " + command.commandChannelID.ToString());
				}
				flag3 = false;
			}
			else
			{
				bool isFlaggedReliable = command.IsFlaggedReliable;
				if (isFlaggedReliable)
				{
					bool isFlaggedUnsequenced = command.IsFlaggedUnsequenced;
					if (isFlaggedUnsequenced)
					{
						flag3 = channel.QueueIncomingReliableUnsequenced(command);
					}
					else
					{
						bool flag4 = command.reliableSequenceNumber <= channel.incomingReliableSequenceNumber;
						if (flag4)
						{
							bool flag5 = base.debugOut >= DebugLevel.ALL;
							if (flag5)
							{
								base.Listener.DebugReturn(DebugLevel.ALL, "incoming command " + ((command != null) ? command.ToString() : null) + " is old (not saving it). Dispatched incomingReliableSequenceNumber: " + channel.incomingReliableSequenceNumber.ToString());
							}
							flag3 = false;
						}
						else
						{
							bool flag6 = channel.ContainsReliableSequenceNumber(command.reliableSequenceNumber);
							if (flag6)
							{
								bool flag7 = base.debugOut >= DebugLevel.ALL;
								if (flag7)
								{
									IPhotonPeerListener listener = base.Listener;
									DebugLevel debugLevel = DebugLevel.ALL;
									string[] array = new string[6];
									array[0] = "Info: command was received before! Old/New: ";
									int num = 1;
									NCommand ncommand = channel.FetchReliableSequenceNumber(command.reliableSequenceNumber);
									array[num] = ((ncommand != null) ? ncommand.ToString() : null);
									array[2] = "/";
									array[3] = ((command != null) ? command.ToString() : null);
									array[4] = " inReliableSeq#: ";
									array[5] = channel.incomingReliableSequenceNumber.ToString();
									listener.DebugReturn(debugLevel, string.Concat(array));
								}
								flag3 = false;
							}
							else
							{
								channel.incomingReliableCommandsList.Add(command.reliableSequenceNumber, command);
								flag3 = true;
							}
						}
					}
				}
				else
				{
					bool flag8 = command.commandFlags == 0;
					if (flag8)
					{
						bool flag9 = command.reliableSequenceNumber < channel.incomingReliableSequenceNumber;
						if (flag9)
						{
							PhotonPeer photonPeer = this.photonPeer;
							int num2 = photonPeer.CountDiscarded;
							photonPeer.CountDiscarded = num2 + 1;
							bool flag10 = base.debugOut >= DebugLevel.ALL;
							if (flag10)
							{
								base.Listener.DebugReturn(DebugLevel.ALL, "incoming reliable-seq# < Dispatched-rel-seq#. not saved.");
							}
							flag3 = false;
						}
						else
						{
							bool flag11 = command.unreliableSequenceNumber <= channel.incomingUnreliableSequenceNumber;
							if (flag11)
							{
								PhotonPeer photonPeer2 = this.photonPeer;
								int num2 = photonPeer2.CountDiscarded;
								photonPeer2.CountDiscarded = num2 + 1;
								bool flag12 = base.debugOut >= DebugLevel.ALL;
								if (flag12)
								{
									base.Listener.DebugReturn(DebugLevel.ALL, "incoming unreliable-seq# < Dispatched-unrel-seq#. not saved.");
								}
								flag3 = false;
							}
							else
							{
								bool flag13 = channel.ContainsUnreliableSequenceNumber(command.unreliableSequenceNumber);
								if (flag13)
								{
									bool flag14 = base.debugOut >= DebugLevel.ALL;
									if (flag14)
									{
										IPhotonPeerListener listener2 = base.Listener;
										DebugLevel debugLevel2 = DebugLevel.ALL;
										string text = "command was received before! Old/New: ";
										NCommand ncommand2 = channel.incomingUnreliableCommandsList[command.unreliableSequenceNumber];
										listener2.DebugReturn(debugLevel2, text + ((ncommand2 != null) ? ncommand2.ToString() : null) + "/" + ((command != null) ? command.ToString() : null));
									}
									flag3 = false;
								}
								else
								{
									channel.incomingUnreliableCommandsList.Add(command.unreliableSequenceNumber, command);
									flag3 = true;
								}
							}
						}
					}
					else
					{
						bool flag15 = command.commandFlags == 2;
						if (flag15)
						{
							int unsequencedGroupNumber = command.unsequencedGroupNumber;
							int num3 = command.unsequencedGroupNumber % 128;
							bool flag16 = unsequencedGroupNumber >= this.incomingUnsequencedGroupNumber + 128;
							if (flag16)
							{
								this.incomingUnsequencedGroupNumber = unsequencedGroupNumber - num3;
								for (int i = 0; i < this.unsequencedWindow.Length; i++)
								{
									this.unsequencedWindow[i] = 0;
								}
							}
							else
							{
								bool flag17 = unsequencedGroupNumber < this.incomingUnsequencedGroupNumber || (this.unsequencedWindow[num3 / 32] & (1 << num3 % 32)) != 0;
								if (flag17)
								{
									return false;
								}
							}
							this.unsequencedWindow[num3 / 32] |= 1 << num3 % 32;
							channel.incomingUnsequencedCommandsList.Enqueue(command);
							flag3 = true;
						}
						else
						{
							flag3 = false;
						}
					}
				}
			}
			return flag3;
		}

		internal NCommand RemoveSentReliableCommand(int ackReceivedReliableSequenceNumber, int ackReceivedChannel, bool isUnsequenced)
		{
			NCommand ncommand = null;
			List<NCommand> list = this.sentReliableCommands;
			lock (list)
			{
				foreach (NCommand ncommand2 in this.sentReliableCommands)
				{
					bool flag2 = ncommand2 != null && ncommand2.reliableSequenceNumber == ackReceivedReliableSequenceNumber && (int)ncommand2.commandChannelID == ackReceivedChannel && ncommand2.IsFlaggedUnsequenced == isUnsequenced;
					if (flag2)
					{
						ncommand = ncommand2;
						break;
					}
				}
				bool flag3 = ncommand != null;
				if (flag3)
				{
					this.sentReliableCommands.Remove(ncommand);
				}
				else
				{
					bool flag4 = base.debugOut >= DebugLevel.ALL && this.peerConnectionState != ConnectionStateValue.Connected && this.peerConnectionState != ConnectionStateValue.Disconnecting;
					if (flag4)
					{
						base.EnqueueDebugReturn(DebugLevel.ALL, string.Format("No sent command for ACK (Ch: {0} Sq#: {1}). PeerState: {2}.", ackReceivedReliableSequenceNumber, ackReceivedChannel, this.peerConnectionState));
					}
				}
			}
			return ncommand;
		}

		internal string CommandListToString(NCommand[] list)
		{
			bool flag = base.debugOut < DebugLevel.ALL;
			string text;
			if (flag)
			{
				text = string.Empty;
			}
			else
			{
				StringBuilder stringBuilder = new StringBuilder();
				for (int i = 0; i < list.Length; i++)
				{
					stringBuilder.Append(i.ToString() + "=");
					stringBuilder.Append(list[i]);
					stringBuilder.Append(" # ");
				}
				text = stringBuilder.ToString();
			}
			return text;
		}

		private const int CRC_LENGTH = 4;

		private const int EncryptedDataGramHeaderSize = 7;

		private const int EncryptedHeaderSize = 5;

		private const int QUICK_RESEND_QUEUELIMIT = 25;

		internal NCommandPool nCommandPool = new NCommandPool();

		private List<NCommand> sentReliableCommands = new List<NCommand>();

		private int sendWindowUpdateRequiredBackValue = 0;

		private StreamBuffer outgoingAcknowledgementsPool;

		internal const int UnsequencedWindowSize = 128;

		internal readonly int[] unsequencedWindow = new int[4];

		internal int outgoingUnsequencedGroupNumber;

		internal int incomingUnsequencedGroupNumber;

		private byte udpCommandCount;

		private byte[] udpBuffer;

		private int udpBufferIndex;

		private byte[] bufferForEncryption;

		private int commandBufferSize = 100;

		internal int challenge;

		internal int reliableCommandsRepeated;

		internal int reliableCommandsSent;

		internal int serverSentTime;

		internal static readonly byte[] udpHeader0xF3 = new byte[] { 243, 2 };

		protected bool datagramEncryptedConnection;

		private EnetChannel[] channelArray = new EnetChannel[0];

		private const byte ControlChannelNumber = 255;

		protected internal const short PeerIdForConnect = -1;

		protected internal const short PeerIdForConnectTrace = -2;

		private Queue<int> commandsToRemove = new Queue<int>();

		private int fragmentLength = 0;

		private int fragmentLengthDatagramEncrypt = 0;

		private int fragmentLengthMtuValue = 0;

		private Queue<NCommand> CommandQueue = new Queue<NCommand>();

		private readonly HashSet<byte> channelsToUpdateLowestSent = new HashSet<byte>();

		private int[] lowestSentSequenceNumber;
	}
}
