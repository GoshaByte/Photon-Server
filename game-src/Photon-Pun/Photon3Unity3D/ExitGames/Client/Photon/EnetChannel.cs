using System;
using System.Collections.Generic;

namespace ExitGames.Client.Photon
{
	internal class EnetChannel
	{
		public EnetChannel(byte channelNumber, int commandBufferSize)
		{
			this.ChannelNumber = channelNumber;
			this.incomingReliableCommandsList = new NonAllocDictionary<int, NCommand>((uint)commandBufferSize);
			this.incomingUnreliableCommandsList = new NonAllocDictionary<int, NCommand>((uint)commandBufferSize);
			this.incomingUnsequencedCommandsList = new Queue<NCommand>();
			this.incomingUnsequencedFragments = new NonAllocDictionary<int, NCommand>(29U);
			this.outgoingReliableCommandsList = new Queue<NCommand>(commandBufferSize);
			this.outgoingUnreliableCommandsList = new Queue<NCommand>(commandBufferSize);
		}

		public bool ContainsUnreliableSequenceNumber(int unreliableSequenceNumber)
		{
			return this.incomingUnreliableCommandsList.ContainsKey(unreliableSequenceNumber);
		}

		public NCommand FetchUnreliableSequenceNumber(int unreliableSequenceNumber)
		{
			return this.incomingUnreliableCommandsList[unreliableSequenceNumber];
		}

		public bool ContainsReliableSequenceNumber(int reliableSequenceNumber)
		{
			return this.incomingReliableCommandsList.ContainsKey(reliableSequenceNumber);
		}

		public NCommand FetchReliableSequenceNumber(int reliableSequenceNumber)
		{
			return this.incomingReliableCommandsList[reliableSequenceNumber];
		}

		public bool TryGetFragment(int reliableSequenceNumber, bool isSequenced, out NCommand fragment)
		{
			bool flag;
			if (isSequenced)
			{
				flag = this.incomingReliableCommandsList.TryGetValue(reliableSequenceNumber, out fragment);
			}
			else
			{
				flag = this.incomingUnsequencedFragments.TryGetValue(reliableSequenceNumber, out fragment);
			}
			return flag;
		}

		public void RemoveFragment(int reliableSequenceNumber, bool isSequenced)
		{
			if (isSequenced)
			{
				this.incomingReliableCommandsList.Remove(reliableSequenceNumber);
			}
			else
			{
				this.incomingUnsequencedFragments.Remove(reliableSequenceNumber);
			}
		}

		public void clearAll()
		{
			lock (this)
			{
				this.incomingReliableCommandsList.Clear();
				this.incomingUnreliableCommandsList.Clear();
				this.incomingUnsequencedCommandsList.Clear();
				this.incomingUnsequencedFragments.Clear();
				this.outgoingReliableCommandsList.Clear();
				this.outgoingUnreliableCommandsList.Clear();
			}
		}

		public bool QueueIncomingReliableUnsequenced(NCommand command)
		{
			bool flag = command.reliableSequenceNumber <= this.reliableUnsequencedNumbersCompletelyReceived;
			bool flag2;
			if (flag)
			{
				flag2 = false;
			}
			else
			{
				bool flag3 = this.reliableUnsequencedNumbersReceived.Contains(command.reliableSequenceNumber);
				if (flag3)
				{
					flag2 = false;
				}
				else
				{
					bool flag4 = command.reliableSequenceNumber == this.reliableUnsequencedNumbersCompletelyReceived + 1;
					if (flag4)
					{
						this.reliableUnsequencedNumbersCompletelyReceived++;
					}
					else
					{
						this.reliableUnsequencedNumbersReceived.Add(command.reliableSequenceNumber);
					}
					while (this.reliableUnsequencedNumbersReceived.Contains(this.reliableUnsequencedNumbersCompletelyReceived + 1))
					{
						this.reliableUnsequencedNumbersCompletelyReceived++;
						this.reliableUnsequencedNumbersReceived.Remove(this.reliableUnsequencedNumbersCompletelyReceived);
					}
					bool flag5 = command.commandType == 15;
					if (flag5)
					{
						this.incomingUnsequencedFragments.Add(command.reliableSequenceNumber, command);
					}
					else
					{
						this.incomingUnsequencedCommandsList.Enqueue(command);
					}
					flag2 = true;
				}
			}
			return flag2;
		}

		internal byte ChannelNumber;

		internal NonAllocDictionary<int, NCommand> incomingReliableCommandsList;

		internal NonAllocDictionary<int, NCommand> incomingUnreliableCommandsList;

		internal Queue<NCommand> incomingUnsequencedCommandsList;

		internal NonAllocDictionary<int, NCommand> incomingUnsequencedFragments;

		internal Queue<NCommand> outgoingReliableCommandsList;

		internal Queue<NCommand> outgoingUnreliableCommandsList;

		internal int incomingReliableSequenceNumber;

		internal int incomingUnreliableSequenceNumber;

		internal int outgoingReliableSequenceNumber;

		internal int outgoingUnreliableSequenceNumber;

		internal int outgoingReliableUnsequencedNumber;

		private int reliableUnsequencedNumbersCompletelyReceived;

		private HashSet<int> reliableUnsequencedNumbersReceived = new HashSet<int>();

		internal int highestReceivedAck;

		internal int reliableCommandsInFlight;

		internal int lowestUnacknowledgedSequenceNumber;
	}
}
