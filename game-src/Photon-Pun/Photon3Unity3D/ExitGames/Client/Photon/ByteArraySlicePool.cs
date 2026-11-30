using System;
using System.Collections.Generic;

namespace ExitGames.Client.Photon
{
	public class ByteArraySlicePool
	{
		public int MinStackIndex
		{
			get
			{
				return this.minStackIndex;
			}
			set
			{
				this.minStackIndex = ((value > 0) ? ((value < 31) ? value : 31) : 1);
			}
		}

		public int AllocationCounter
		{
			get
			{
				return this.allocationCounter;
			}
		}

		public ByteArraySlicePool()
		{
			Stack<ByteArraySlice>[] array = this.poolTiers;
			lock (array)
			{
				this.poolTiers[0] = new Stack<ByteArraySlice>();
			}
		}

		public ByteArraySlice Acquire(byte[] buffer, int offset = 0, int count = 0)
		{
			Stack<ByteArraySlice>[] array = this.poolTiers;
			ByteArraySlice byteArraySlice;
			lock (array)
			{
				Stack<ByteArraySlice> stack = this.poolTiers[0];
				lock (stack)
				{
					byteArraySlice = this.PopOrCreate(this.poolTiers[0], 0);
				}
			}
			byteArraySlice.Buffer = buffer;
			byteArraySlice.Offset = offset;
			byteArraySlice.Count = count;
			return byteArraySlice;
		}

		public ByteArraySlice Acquire(int minByteCount)
		{
			bool flag = minByteCount < 0;
			if (flag)
			{
				throw new Exception(typeof(ByteArraySlice).Name + " requires a positive minByteCount.");
			}
			int i = this.minStackIndex;
			bool flag2 = minByteCount > 0;
			if (flag2)
			{
				int num = minByteCount - 1;
				while (i < 32)
				{
					bool flag3 = num >> i == 0;
					if (flag3)
					{
						break;
					}
					i++;
				}
			}
			Stack<ByteArraySlice>[] array = this.poolTiers;
			ByteArraySlice byteArraySlice;
			lock (array)
			{
				Stack<ByteArraySlice> stack = this.poolTiers[i];
				bool flag5 = stack == null;
				if (flag5)
				{
					stack = new Stack<ByteArraySlice>();
					this.poolTiers[i] = stack;
				}
				Stack<ByteArraySlice> stack2 = stack;
				lock (stack2)
				{
					byteArraySlice = this.PopOrCreate(stack, i);
				}
			}
			return byteArraySlice;
		}

		private ByteArraySlice PopOrCreate(Stack<ByteArraySlice> stack, int stackIndex)
		{
			lock (stack)
			{
				bool flag2 = stack.Count > 0;
				if (flag2)
				{
					return stack.Pop();
				}
			}
			ByteArraySlice byteArraySlice = new ByteArraySlice(this, stackIndex);
			this.allocationCounter++;
			return byteArraySlice;
		}

		internal bool Release(ByteArraySlice slice, int stackIndex)
		{
			bool flag = slice == null || stackIndex < 0;
			bool flag2;
			if (flag)
			{
				flag2 = false;
			}
			else
			{
				bool flag3 = stackIndex == 0;
				if (flag3)
				{
					slice.Buffer = null;
				}
				Stack<ByteArraySlice>[] array = this.poolTiers;
				lock (array)
				{
					Stack<ByteArraySlice> stack = this.poolTiers[stackIndex];
					lock (stack)
					{
						this.poolTiers[stackIndex].Push(slice);
					}
				}
				flag2 = true;
			}
			return flag2;
		}

		public void ClearPools(int lower = 0, int upper = 2147483647)
		{
			int num = this.minStackIndex;
			for (int i = 0; i < 32; i++)
			{
				int num2 = 1 << i;
				bool flag = num2 < lower;
				if (!flag)
				{
					bool flag2 = num2 > upper;
					if (!flag2)
					{
						Stack<ByteArraySlice>[] array = this.poolTiers;
						lock (array)
						{
							bool flag4 = this.poolTiers[i] != null;
							if (flag4)
							{
								Stack<ByteArraySlice> stack = this.poolTiers[i];
								lock (stack)
								{
									this.poolTiers[i].Clear();
								}
							}
						}
					}
				}
			}
		}

		private int minStackIndex = 7;

		internal readonly Stack<ByteArraySlice>[] poolTiers = new Stack<ByteArraySlice>[32];

		private int allocationCounter;
	}
}
