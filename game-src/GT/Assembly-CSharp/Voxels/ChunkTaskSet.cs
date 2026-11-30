using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Jobs;

namespace Voxels
{
	public class ChunkTaskSet
	{
		public Chunk Chunk
		{
			get
			{
				return this.Chunks[0];
			}
		}

		public bool HasChunks
		{
			get
			{
				if (this.Chunks == null || this.Chunks.Count == 0)
				{
					return false;
				}
				using (List<Chunk>.Enumerator enumerator = this.Chunks.GetEnumerator())
				{
					while (enumerator.MoveNext())
					{
						if (enumerator.Current == null)
						{
							return false;
						}
					}
				}
				return true;
			}
		}

		public bool IsEmpty
		{
			get
			{
				return !this.Current.IsCreated && this.Callback == null && this.Tasks.Count == 0;
			}
		}

		public ChunkTaskSet(VoxelGenerator generator)
		{
			this.Chunks = new List<Chunk>();
			this.Generator = generator;
			this.Tasks = new Queue<ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>>>();
		}

		public ChunkTaskSet(Chunk chunk, VoxelGenerator parameters, [TupleElementNames(new string[] { "task", "callback" })] params ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>>[] tasks)
		{
			this.Chunks = new List<Chunk> { chunk };
			this.Generator = parameters;
			this.Tasks = new Queue<ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>>>(tasks);
		}

		public ChunkTaskSet(IList<Chunk> chunks, VoxelGenerator parameters, [TupleElementNames(new string[] { "task", "callback" })] params ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>>[] tasks)
		{
			this.Chunks = new List<Chunk>(chunks);
			this.Generator = parameters;
			this.Tasks = new Queue<ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>>>(tasks);
		}

		public void AddTask(ChunkTaskSet.ChunkTaskDelegate task, Action<Chunk> callback = null)
		{
			this.Tasks.Enqueue(new ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>>(task, callback));
		}

		public void Start()
		{
			if (this.Current.IsCreated || this.Callback != null)
			{
				throw new InvalidOperationException("Cannot start a ChunkTaskSet that is already running.");
			}
			this.StartNext();
			this.UpdateDirty();
		}

		public void Complete()
		{
			this.CompleteCurrent();
			while (this.StartNext())
			{
				this.CompleteCurrent();
			}
			this.UpdateDirty();
		}

		public bool CompleteIfReady()
		{
			if (this.CompleteCurrentIfReady())
			{
				if (this.Tasks.Count == 0)
				{
					this.UpdateDirty();
					return true;
				}
				this.StartNext();
			}
			this.UpdateDirty();
			return false;
		}

		private bool CompleteCurrentIfReady()
		{
			if (this.Current.IsCompleted)
			{
				this.CompleteCurrent();
				return true;
			}
			return false;
		}

		private void CompleteCurrent()
		{
			this.Current.Complete();
			foreach (Chunk chunk in this.Chunks)
			{
				Action<Chunk> callback = this.Callback;
				if (callback != null)
				{
					callback(chunk);
				}
			}
			this.Current = default(ChunkTask);
			this.Callback = null;
		}

		private bool StartNext()
		{
			if (this.Tasks.Count == 0)
			{
				return false;
			}
			ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>> valueTuple = this.Tasks.Dequeue();
			ValueTuple<ChunkTask, Action<Chunk>> valueTuple2 = this.CreateTask(valueTuple);
			this.Current = valueTuple2.Item1;
			this.Callback = valueTuple2.Item2;
			if (this.Current.IsCompleted)
			{
				this.CompleteCurrent();
				return this.StartNext();
			}
			return true;
		}

		private void UpdateDirty()
		{
			if (this.Current.IsCreated || this.Callback != null || this.Tasks.Count > 0)
			{
				using (List<Chunk>.Enumerator enumerator = this.Chunks.GetEnumerator())
				{
					while (enumerator.MoveNext())
					{
						Chunk chunk = enumerator.Current;
						chunk.IsDirty = false;
					}
					return;
				}
			}
			foreach (Chunk chunk2 in this.Chunks)
			{
				chunk2.IsDirty = chunk2.State < ChunkState.MeshAssigned;
			}
		}

		private ValueTuple<ChunkTask, Action<Chunk>> CreateTask([TupleElementNames(new string[] { "task", "callback" })] ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>> task)
		{
			return this.CreateTask(task.Item1, task.Item2);
		}

		private ValueTuple<ChunkTask, Action<Chunk>> CreateTask(ChunkTaskSet.ChunkTaskDelegate task, Action<Chunk> callback = null)
		{
			if (this.Chunks.Count == 1)
			{
				return new ValueTuple<ChunkTask, Action<Chunk>>((task != null) ? task(this.Chunks[0]) : default(ChunkTask), callback);
			}
			NativeArray<JobHandle> nativeArray = new NativeArray<JobHandle>(this.Chunks.Count, Allocator.Temp, NativeArrayOptions.ClearMemory);
			for (int i = 0; i < this.Chunks.Count; i++)
			{
				nativeArray[i] = ((task != null) ? task(this.Chunks[i]).Handle : default(JobHandle));
			}
			JobHandle jobHandle = JobHandle.CombineDependencies(nativeArray);
			nativeArray.Dispose();
			return new ValueTuple<ChunkTask, Action<Chunk>>(new ChunkTask(this.Chunks[0], jobHandle, null), callback);
		}

		public List<Chunk> Chunks;

		public VoxelGenerator Generator;

		[TupleElementNames(new string[] { "task", "callback" })]
		public Queue<ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>>> Tasks;

		public ChunkTask Current;

		public Action<Chunk> Callback;

		public delegate ChunkTask ChunkTaskDelegate(Chunk chunk);
	}
}
