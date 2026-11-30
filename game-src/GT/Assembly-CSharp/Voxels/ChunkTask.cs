using System;
using Unity.Jobs;

namespace Voxels
{
	public struct ChunkTask
	{
		public bool IsCreated
		{
			get
			{
				return !this.Handle.Equals(default(JobHandle));
			}
		}

		public bool IsCompleted
		{
			get
			{
				return this.Handle.IsCompleted;
			}
		}

		public bool CompleteIfReady()
		{
			if (this.Handle.IsCompleted)
			{
				this.Complete();
				return true;
			}
			return false;
		}

		public void Complete()
		{
			this.Handle.Complete();
			Action onJobComplete = this._onJobComplete;
			if (onJobComplete != null)
			{
				onJobComplete();
			}
			this._onJobComplete = null;
		}

		public ChunkTask(Chunk chunk, JobHandle handle, Action onComplete = null)
		{
			this.Chunk = chunk;
			this.Handle = handle;
			this._onJobComplete = onComplete;
		}

		public static ChunkTask CreateCollisionJob(Chunk chunk)
		{
			if (chunk.Mesh == null)
			{
				chunk.IsCollisionBaked = true;
				chunk.IsDirty = true;
				return default(ChunkTask);
			}
			JobHandle jobHandle = new CollisionJob
			{
				MeshId = chunk.Mesh.GetEntityId()
			}.Schedule(default(JobHandle));
			Action action = delegate
			{
				chunk.IsCollisionBaked = true;
				chunk.IsDirty = true;
			};
			return new ChunkTask
			{
				Handle = jobHandle,
				_onJobComplete = action,
				Chunk = chunk
			};
		}

		public Chunk Chunk;

		public JobHandle Handle;

		private Action _onJobComplete;
	}
}
