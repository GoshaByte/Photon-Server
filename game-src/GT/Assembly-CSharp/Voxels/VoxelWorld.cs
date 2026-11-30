using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Voxels
{
	[DefaultExecutionOrder(5)]
	public class VoxelWorld : MonoBehaviour
	{
		public Transform Root
		{
			get
			{
				if (!this.root)
				{
					return base.transform;
				}
				return this.root;
			}
		}

		public IEnumerable<Chunk> Chunks
		{
			get
			{
				return this.chunks.Values;
			}
		}

		public bool Initialized { get; private set; }

		public bool IsInfinite
		{
			get
			{
				return this.worldType == VoxelWorld.WorldType.Infinite;
			}
		}

		public global::UnityEngine.BoundsInt WorldBounds
		{
			get
			{
				return this.worldBounds;
			}
		}

		public int Id { get; private set; }

		public bool UpdateWorld
		{
			get
			{
				return this._updateWorld;
			}
			set
			{
				this._updateWorld = value;
			}
		}

		public int3 ChunkSize { get; private set; }

		public int VoxelDimension { get; private set; }

		public int VoxelCount { get; private set; }

		public MeshGenerationMode MeshGenerationMode
		{
			get
			{
				return this.generator.meshParameters.MeshGenerationMode;
			}
		}

		public bool WorldGenerationComplete
		{
			get
			{
				return this.chunks.Count > 0 && this.chunksToGenerate.Count == 0;
			}
		}

		public static bool ExistsFor(Scene scene)
		{
			return VoxelWorld.WorldLookup.ContainsKey(scene.GetHashCode());
		}

		public static bool ExistsFor(GameObject gameObject)
		{
			return VoxelWorld.ExistsFor(gameObject.scene);
		}

		public static bool ExistsFor(Component component)
		{
			return VoxelWorld.ExistsFor(component.gameObject.scene);
		}

		public static void SetFor(Scene scene, VoxelWorld voxelWorld)
		{
			if (!VoxelWorld.WorldLookup.TryAdd(scene.GetHashCode(), voxelWorld))
			{
				throw new InvalidOperationException(string.Format("Scene {0} already has a VoxelWorld set.", scene));
			}
		}

		public static void SetFor(GameObject gameObject, VoxelWorld voxelWorld)
		{
			VoxelWorld.SetFor(gameObject.scene, voxelWorld);
		}

		public static void SetFor(Component component, VoxelWorld voxelWorld)
		{
			VoxelWorld.SetFor(component.gameObject.scene, voxelWorld);
		}

		public static VoxelWorld GetFor(Scene scene)
		{
			VoxelWorld voxelWorld;
			if (!VoxelWorld.WorldLookup.TryGetValue(scene.GetHashCode(), out voxelWorld))
			{
				Debug.LogError(string.Format("No VoxelWorld found for scene {0}", scene));
			}
			return voxelWorld;
		}

		public static VoxelWorld GetFor(GameObject gameObject)
		{
			return VoxelWorld.GetFor(gameObject.scene);
		}

		public static VoxelWorld GetFor(Component component)
		{
			return VoxelWorld.GetFor(component.gameObject.scene);
		}

		private void Awake()
		{
			if (this.registerAsSceneWorld && !VoxelWorld.ExistsFor(this))
			{
				VoxelWorld.SetFor(base.gameObject, this);
			}
			MeshGenerationMode meshGenerationMode = this.generator.meshParameters.MeshGenerationMode;
			if (meshGenerationMode != MeshGenerationMode.MarchingCubes)
			{
				if (meshGenerationMode != MeshGenerationMode.SurfaceNets)
				{
					throw new ArgumentOutOfRangeException();
				}
				Chunk.Pad = 2;
			}
			else
			{
				Chunk.Pad = 1;
			}
			if (!this.target)
			{
				this.target = base.transform;
			}
			if (!this.root)
			{
				this.root = base.transform;
			}
			this.Id = this.GenerateHashcodeFromPath();
		}

		private void Start()
		{
			if (this.worldType == VoxelWorld.WorldType.Bounded)
			{
				this.OptimizeWorld();
			}
			this.generator.InitWorld(this);
			Chunk.DefaultSize = this.chunkSize;
			this.ChunkSize = Chunk.DefaultSize;
			this.VoxelDimension = this.chunkSize + Chunk.Pad;
			this.VoxelCount = this.VoxelDimension * this.VoxelDimension * this.VoxelDimension;
			int num = this.viewDistance * 2 + 1;
			this.chunksToGenerate = new NativeHashSet<int3>(num * num * num, Allocator.Persistent);
			this.sortedChunks = new NativeList<int3>(Allocator.Persistent);
			this.ConfigurePools();
			this.Initialized = true;
		}

		private void OnEnable()
		{
			VoxelManager.Register(this);
		}

		private void OnDisable()
		{
			if (ApplicationQuittingState.IsQuitting)
			{
				return;
			}
			VoxelManager.Unregister(this);
		}

		private void OnDestroy()
		{
			if (this.persistChanges)
			{
				this.SaveChunks();
			}
			foreach (Chunk chunk in this.chunks.Values)
			{
				chunk.Dispose();
			}
			if (this.sortedChunks.IsCreated)
			{
				this.sortedChunks.Dispose();
			}
			if (this.chunksToGenerate.IsCreated)
			{
				this.chunksToGenerate.Dispose();
			}
			this.sortedChunks = default(NativeList<int3>);
			this.chunksToGenerate = default(NativeHashSet<int3>);
		}

		private void Update()
		{
			if (!this._updateWorld)
			{
				return;
			}
			if (this.generationQueueChanged)
			{
				this.sortJobHandle.Complete();
				this.sortedChunkCount = this.sortedChunks.Length;
				this.chunkSortIndex = 0;
				this.generationQueueChanged = false;
			}
			foreach (ChunkTaskSet chunkTaskSet in this.chunkJobs.Values)
			{
				if (chunkTaskSet.CompleteIfReady())
				{
					this.HandleJobCompletion(chunkTaskSet);
				}
			}
			foreach (int3 @int in this.completedJobs)
			{
				this.chunkJobs.Remove(@int);
			}
			this.completedJobs.Clear();
			using (Dictionary<int3, Chunk>.ValueCollection.Enumerator enumerator3 = this.chunks.Values.GetEnumerator())
			{
				while (enumerator3.MoveNext())
				{
					Chunk chunk = enumerator3.Current;
					if (chunk.IsDirty)
					{
						this.chunksToGenerate.Add(chunk.Id);
						this.generationQueueChanged = true;
					}
				}
				goto IL_0155;
			}
			IL_011E:
			int num = this.chunkSortIndex;
			this.chunkSortIndex = num + 1;
			int3 int2 = this.sortedChunks[num];
			this.chunksToGenerate.Remove(int2);
			this.ProcessChunk(int2);
			IL_0155:
			if (this.chunkSortIndex >= this.sortedChunks.Length || this.chunkJobs.Count >= this.maxJobs)
			{
				this.UpdateVisibleChunks(false);
				return;
			}
			goto IL_011E;
		}

		private void SaveChunks()
		{
			Debug.Log("Saving chunks...");
			foreach (Chunk chunk in this.chunks.Values)
			{
				if (chunk.IsDataChanged)
				{
					ChunkIO.SaveChunk(new ChunkDTO(chunk));
				}
			}
		}

		private void ConfigurePools()
		{
			this._chunkPool = new global::UnityEngine.Pool.ObjectPool<Chunk>(() => new Chunk(int3.zero, this.ChunkSize, -1), delegate(Chunk chunk)
			{
			}, delegate(Chunk chunk)
			{
				if (chunk.Component)
				{
					this._chunkComponentPool.Release(chunk.Component);
					chunk.SetComponent(null);
				}
				chunk.Clear();
			}, delegate(Chunk chunk)
			{
				chunk.Dispose();
			}, true, 100, 100);
			this._chunkComponentPool = new global::UnityEngine.Pool.ObjectPool<ChunkComponent>(() => Object.Instantiate<ChunkComponent>(this.chunkPrefab), delegate(ChunkComponent chunkComponent)
			{
				chunkComponent.gameObject.SetActive(false);
				chunkComponent.transform.SetParent(base.transform, false);
			}, delegate(ChunkComponent chunkComponent)
			{
				if (chunkComponent.meshFilter.sharedMesh)
				{
					Mesh sharedMesh = chunkComponent.meshFilter.sharedMesh;
					chunkComponent.meshFilter.sharedMesh = null;
					chunkComponent.meshCollider.sharedMesh = null;
					this._meshPool.Release(sharedMesh);
				}
				chunkComponent.gameObject.SetActive(false);
			}, delegate(ChunkComponent chunkComponent)
			{
				if (chunkComponent)
				{
					Object.Destroy(chunkComponent.gameObject);
				}
			}, true, 100, 100);
			this._meshPool = new global::UnityEngine.Pool.ObjectPool<Mesh>(() => new Mesh(), null, delegate(Mesh mesh)
			{
				mesh.Clear(false);
			}, null, true, 100, 100);
		}

		public bool TryGetChunk(int3 chunkId, out Chunk chunk)
		{
			return this.chunks.TryGetValue(chunkId, out chunk);
		}

		private Chunk GetPooledChunk(int3 chunkId)
		{
			Chunk chunk = this._chunkPool.Get();
			chunk.World = this;
			chunk.Id = chunkId;
			return chunk;
		}

		private Chunk CreateOrLoadChunk(int3 chunkId)
		{
			Chunk pooledChunk = this.GetPooledChunk(chunkId);
			ChunkDTO chunkDTO;
			if (this.persistChanges && ChunkIO.TryLoadChunk(chunkId, out chunkDTO))
			{
				pooledChunk.SetFrom(chunkDTO);
			}
			else
			{
				pooledChunk.Id = chunkId;
			}
			return pooledChunk;
		}

		public void SetChunkFrom(ChunkDTO dto)
		{
			Chunk pooledChunk;
			if (!this.chunks.TryGetValue(dto.Id, out pooledChunk))
			{
				pooledChunk = this.GetPooledChunk(dto.Id);
				this.chunks[dto.Id] = pooledChunk;
			}
			pooledChunk.SetFrom(dto);
		}

		public void UpdateChunkFrom(ChunkDTO dto)
		{
			Chunk pooledChunk;
			if (!this.chunks.TryGetValue(dto.Id, out pooledChunk))
			{
				pooledChunk = this.GetPooledChunk(dto.Id);
				this.chunks[dto.Id] = pooledChunk;
				pooledChunk.SetFrom(dto);
				return;
			}
			pooledChunk.UpdateFrom(dto);
		}

		private void Save(Chunk chunk)
		{
			if (chunk.IsDataChanged)
			{
				ChunkIO.SaveChunk(new ChunkDTO(chunk));
			}
		}

		private void Unload(Chunk chunk)
		{
			if (this.persistChanges)
			{
				this.Save(chunk);
			}
			this._chunkPool.Release(chunk);
		}

		private void UpdateVisibleChunks(bool isFirstTime = false)
		{
			int3 chunkIdForWorldPosition = this.GetChunkIdForWorldPosition(this.target.position);
			if (chunkIdForWorldPosition.Equals(this.playerChunk) && !this.generationQueueChanged)
			{
				return;
			}
			this.playerChunk = chunkIdForWorldPosition;
			this.generationQueueChanged = true;
			VoxelWorld.WorldType worldType = this.worldType;
			if (worldType != VoxelWorld.WorldType.Infinite)
			{
				if (worldType != VoxelWorld.WorldType.Bounded)
				{
					throw new ArgumentOutOfRangeException();
				}
				ValueTuple<int3, int3> chunkBoundsForLocalBounds = this.GetChunkBoundsForLocalBounds(this.worldBounds, false);
				int3 item = chunkBoundsForLocalBounds.Item1;
				int3 item2 = chunkBoundsForLocalBounds.Item2;
				for (int i = item.x; i <= item2.x; i++)
				{
					for (int j = item.y; j <= item2.y; j++)
					{
						for (int k = item.z; k <= item2.z; k++)
						{
							int3 @int = new int3(i, j, k);
							if (!this.chunks.ContainsKey(@int) && !this.chunksToGenerate.Contains(@int))
							{
								this.chunksToGenerate.Add(@int);
							}
						}
					}
				}
			}
			else
			{
				for (int l = -this.viewDistance; l <= this.viewDistance; l++)
				{
					for (int m = -this.viewDistance; m <= this.viewDistance; m++)
					{
						for (int n = -this.viewDistance; n <= this.viewDistance; n++)
						{
							int3 int2 = this.playerChunk + new int3(l, m, n);
							if (!this.chunks.ContainsKey(int2) && !this.chunksToGenerate.Contains(int2))
							{
								this.chunksToGenerate.Add(int2);
							}
						}
					}
				}
			}
			SortChunksJob sortChunksJob = new SortChunksJob
			{
				ChunkSet = this.chunksToGenerate,
				SortedChunks = this.sortedChunks
			};
			this.sortJobHandle = sortChunksJob.Schedule(default(JobHandle));
			if (this.worldType == VoxelWorld.WorldType.Infinite)
			{
				int num = this.viewDistance + 2;
				this.chunksToRemove.Clear();
				foreach (int3 int3 in this.chunks.Keys)
				{
					if (Mathf.Abs(int3.x - this.playerChunk.x) > num || Mathf.Abs(int3.y - this.playerChunk.y) > num || Mathf.Abs(int3.z - this.playerChunk.z) > num)
					{
						this.chunksToRemove.Add(int3);
					}
				}
				foreach (int3 int4 in this.chunksToRemove)
				{
					Chunk chunk;
					if (this.chunks.TryGetValue(int4, out chunk))
					{
						ChunkTaskSet chunkTaskSet;
						if (this.chunkJobs.TryGetValue(int4, out chunkTaskSet))
						{
							chunkTaskSet.Complete();
							this.chunkJobs.Remove(int4);
						}
						this.Unload(chunk);
						this.chunks.Remove(int4);
					}
				}
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private int3 GetChunkIdForWorldPosition(Vector3 worldPosition)
		{
			return this.GetLocalPosition(worldPosition).LocalPositionToChunkId(this.ChunkSize);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private int3 GetChunkIdForLocalPosition(Vector3 voxelWorldPosition)
		{
			return voxelWorldPosition.LocalPositionToChunkId(this.ChunkSize);
		}

		public void SetWorldType(VoxelWorld.WorldType newWorldType, bool force = false)
		{
			if (!force && this.worldType == newWorldType)
			{
				return;
			}
			this.worldType = newWorldType;
			this.RegenerateAllChunks();
		}

		public void SetWorldBounds(global::UnityEngine.BoundsInt bounds)
		{
			this.worldBounds = bounds;
			this.SetWorldType(VoxelWorld.WorldType.Bounded, true);
		}

		public static void SaveWorld(Scene scene)
		{
			VoxelWorld @for = VoxelWorld.GetFor(scene);
			foreach (Chunk chunk in @for.chunks.Values)
			{
				@for.Save(chunk);
			}
		}

		public static void ResetWorld(Scene scene)
		{
			ChunkIO.DeleteWorld();
			VoxelWorld @for = VoxelWorld.GetFor(scene);
			if (@for)
			{
				@for.RegenerateAllChunks();
			}
		}

		private void RegenerateAllChunks()
		{
			if (!this.Initialized)
			{
				return;
			}
			foreach (ChunkTaskSet chunkTaskSet in this.chunkJobs.Values)
			{
				chunkTaskSet.Complete();
			}
			this.chunkJobs.Clear();
			this.completedJobs.Clear();
			this.chunksToGenerate.Clear();
			this.sortedChunks.Clear();
			foreach (Chunk chunk in this.chunks.Values)
			{
				chunk.Clear();
			}
			this.generationQueueChanged = true;
		}

		private void OptimizeWorld()
		{
			global::UnityEngine.BoundsInt boundsInt = this.generator.GetWorldBounds();
			if (boundsInt != default(global::UnityEngine.BoundsInt))
			{
				if (!this.root || this.root == base.transform)
				{
					this.root = new GameObject("VoxelWorldRoot").transform;
					this.root.SetParent(base.transform);
					this.root.localPosition = Vector3.zero;
					this.root.localRotation = Quaternion.identity;
					this.root.localScale = Vector3.one;
				}
				else if (this.root.parent != base.transform)
				{
					this.root.SetParent(base.transform, true);
					this.root.localRotation = Quaternion.identity;
					this.root.localScale = Vector3.one;
				}
				Vector3Int vector3Int = Vector3Int.one - boundsInt.min;
				Debug.Log(string.Format("Min: {0} Shift: {1}", boundsInt.min, vector3Int));
				this.generator.ShiftWorldBounds(vector3Int);
				this.root.localPosition += -vector3Int * this.Scale;
				if (this.worldType == VoxelWorld.WorldType.Bounded)
				{
					this.worldBounds = this.generator.GetWorldBounds();
					this.OptimizeChunkSize();
				}
			}
		}

		private void OptimizeChunkSize()
		{
			if (this.worldType == VoxelWorld.WorldType.Bounded)
			{
				Vector3Int vector3Int = math.max(this.worldBounds.min.ToInt3() + this.worldBounds.size.ToInt3(), this.worldBounds.size.ToInt3()).ToVectorInt();
				vector3Int += Vector3Int.one;
				int num = Mathf.Max(new int[] { vector3Int.x, vector3Int.y, vector3Int.z });
				this.chunkSize = Mathf.Min(Mathf.Max(1, num), 32);
				return;
			}
			this.chunkSize = 32;
		}

		public void ResetChunk(int3 chunkId)
		{
			Chunk chunk;
			if (!this.chunks.TryGetValue(chunkId, out chunk))
			{
				return;
			}
			if (!chunk.IsDataChanged)
			{
				return;
			}
			ChunkTaskSet chunkTaskSet;
			if (this.chunkJobs.TryGetValue(chunkId, out chunkTaskSet))
			{
				chunkTaskSet.Complete();
				this.RemoveChunkTask(chunkTaskSet);
			}
			chunk.IsDataGenerated = false;
			chunk.IsDirty = true;
		}

		private void ProcessChunk(int3 chunkId)
		{
			Chunk chunk;
			if (!this.chunks.TryGetValue(chunkId, out chunk))
			{
				chunk = this.CreateOrLoadChunk(chunkId);
				this.chunks[chunkId] = chunk;
			}
			if (!chunk.IsDirty)
			{
				Debug.LogWarning(string.Format("{0} is not dirty, skipping processing", chunk));
				return;
			}
			chunk.IsDirty = false;
			ChunkTaskSet chunkTaskSet = new ChunkTaskSet(chunk, this.generator, Array.Empty<ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>>>());
			ChunkState state = chunk.State;
			if (state < ChunkState.VoxelDataGenerated)
			{
				chunkTaskSet.AddTask(new ChunkTaskSet.ChunkTaskDelegate(this.generator.CreateVoxelDataJob), null);
			}
			if (state < ChunkState.MeshDataGenerated)
			{
				if (this.generator.PostProcessMesh)
				{
					chunkTaskSet.AddTask(new ChunkTaskSet.ChunkTaskDelegate(this.generator.CreateMeshDataJob), null);
					chunkTaskSet.AddTask(new ChunkTaskSet.ChunkTaskDelegate(this.generator.CreateMeshPostProcessJob), new Action<Chunk>(this.CreateChunkMesh));
				}
				else
				{
					chunkTaskSet.AddTask(new ChunkTaskSet.ChunkTaskDelegate(this.generator.CreateMeshDataJob), new Action<Chunk>(this.CreateChunkMesh));
				}
			}
			else if (state < ChunkState.MeshCreated)
			{
				chunkTaskSet.AddTask(null, new Action<Chunk>(this.CreateChunkMesh));
			}
			if (state < ChunkState.CollisionBaked)
			{
				chunkTaskSet.AddTask(new ChunkTaskSet.ChunkTaskDelegate(ChunkTask.CreateCollisionJob), new Action<Chunk>(this.AssignMesh));
			}
			else if (state < ChunkState.MeshAssigned)
			{
				chunkTaskSet.AddTask(null, new Action<Chunk>(this.AssignMesh));
			}
			if (!chunkTaskSet.IsEmpty)
			{
				this.AddChunkTask(chunkTaskSet);
				chunkTaskSet.Start();
				return;
			}
			Debug.LogWarning(string.Format("{0} was dirty but nothing to do?", chunk));
		}

		private void MeshChunkImmediately(Chunk chunk)
		{
			this.generator.CreateMeshDataJob(chunk).Complete();
			if (this.generator.PostProcessMesh)
			{
				this.generator.CreateMeshPostProcessJob(chunk).Complete();
			}
			chunk.Mesh = this.CreateMesh(chunk);
			if (chunk.Mesh)
			{
				ChunkTask.CreateCollisionJob(chunk).Complete();
			}
			this.AssignMesh(chunk);
			this.chunkJobs.Remove(chunk.Id);
		}

		private void MeshChunks(List<Chunk> chunks)
		{
			if (chunks.Count == 0)
			{
				return;
			}
			ChunkTaskSet chunkTaskSet = new ChunkTaskSet(chunks, this.generator, Array.Empty<ValueTuple<ChunkTaskSet.ChunkTaskDelegate, Action<Chunk>>>());
			if (this.generator.PostProcessMesh)
			{
				chunkTaskSet.AddTask(new ChunkTaskSet.ChunkTaskDelegate(this.generator.CreateMeshDataJob), null);
				chunkTaskSet.AddTask(new ChunkTaskSet.ChunkTaskDelegate(this.generator.CreateMeshPostProcessJob), new Action<Chunk>(this.CreateChunkMesh));
			}
			else
			{
				chunkTaskSet.AddTask(new ChunkTaskSet.ChunkTaskDelegate(this.generator.CreateMeshDataJob), new Action<Chunk>(this.CreateChunkMesh));
			}
			chunkTaskSet.AddTask(new ChunkTaskSet.ChunkTaskDelegate(ChunkTask.CreateCollisionJob), new Action<Chunk>(this.AssignMesh));
			this.AddChunkTask(chunkTaskSet);
			chunkTaskSet.Start();
		}

		private void AddChunkTask(ChunkTaskSet chunkTask)
		{
			foreach (Chunk chunk in chunkTask.Chunks)
			{
				this.chunkJobs.Add(chunk.Id, chunkTask);
			}
		}

		private void RemoveChunkTask(ChunkTaskSet chunkTask)
		{
			foreach (Chunk chunk in chunkTask.Chunks)
			{
				this.chunkJobs.Remove(chunk.Id);
			}
		}

		private void CreateChunkMesh(Chunk chunk)
		{
			chunk.Mesh = this.CreateMesh(chunk);
		}

		private Mesh CreateMesh(Chunk chunk)
		{
			if (chunk.VertexCount == 0)
			{
				chunk.DisposeMeshData();
				chunk.IsMeshCreated = true;
				return null;
			}
			int vertexCount = chunk.VertexCount;
			Mesh mesh = this._meshPool.Get();
			if (vertexCount > chunk.VertexData.Length)
			{
				Debug.LogError(string.Format("Vertex count {0} exceeds allocated vertex data length {1} for chunk {2}. This is likely a bug in the meshing job.", vertexCount, chunk.VertexData.Length, chunk.Id));
				return null;
			}
			mesh.SetVertexBufferParams(vertexCount, MeshVertexData.VertexBufferMemoryLayout);
			mesh.SetIndexBufferParams(vertexCount, IndexFormat.UInt16);
			mesh.SetVertexBufferData<MeshVertexData>(chunk.VertexData, 0, 0, vertexCount, 0, MeshUpdateFlags.DontValidateIndices);
			mesh.SetIndexBufferData<ushort>(chunk.TriangleData, 0, 0, vertexCount, MeshUpdateFlags.DontValidateIndices);
			mesh.subMeshCount = 1;
			mesh.SetSubMesh(0, new SubMeshDescriptor(0, vertexCount, MeshTopology.Triangles), MeshUpdateFlags.Default);
			mesh.RecalculateBounds();
			chunk.DisposeMeshData();
			chunk.IsMeshCreated = true;
			return mesh;
		}

		private void AssignMesh(Chunk chunk)
		{
			Mesh mesh = chunk.Mesh;
			if (mesh)
			{
				if (!chunk.Component)
				{
					ChunkComponent chunkComponent = this._chunkComponentPool.Get();
					chunkComponent.transform.SetParent(this.root, false);
					chunkComponent.transform.localScale = Vector3.one * this.worldScale;
					chunkComponent.transform.localPosition = (chunk.Id * this.ChunkSize).ToVector3() * this.worldScale;
					chunk.SetComponent(chunkComponent);
				}
				Mesh sharedMesh = chunk.MeshFilter.sharedMesh;
				chunk.MeshFilter.sharedMesh = mesh;
				chunk.MeshCollider.sharedMesh = mesh;
				if (sharedMesh)
				{
					this._meshPool.Release(sharedMesh);
				}
				chunk.GameObject.SetActive(true);
			}
			else if (chunk.Component)
			{
				this._chunkComponentPool.Release(chunk.Component);
				chunk.SetComponent(null);
			}
			chunk.IsMeshAssigned = true;
			chunk.IsDirty = false;
		}

		private void PrepForOperationOnChunks(global::UnityEngine.BoundsInt bounds)
		{
			VoxelWorld._opBounds = bounds;
			this.GetChunksForBounds(VoxelWorld._opBounds, ref VoxelWorld._opChunks);
			VoxelWorld._opChangedChunks.Clear();
			VoxelWorld._opChunkJobs.Clear();
			foreach (Chunk chunk in VoxelWorld._opChunks)
			{
				ChunkTaskSet chunkTaskSet;
				if (this.chunkJobs.TryGetValue(chunk.Id, out chunkTaskSet))
				{
					chunkTaskSet.Complete();
					if (!VoxelWorld._opChunkJobs.Contains(chunkTaskSet))
					{
						VoxelWorld._opChunkJobs.Add(chunkTaskSet);
					}
				}
			}
		}

		private void FinalizeOperationOnChunks(bool immediate)
		{
			foreach (ChunkTaskSet chunkTaskSet in VoxelWorld._opChunkJobs)
			{
				for (int i = 0; i < chunkTaskSet.Chunks.Count; i++)
				{
					Chunk chunk = chunkTaskSet.Chunks[i];
					if (VoxelWorld._opChangedChunks.Contains(chunk))
					{
						this.chunkJobs.Remove(chunk.Id);
						if (chunkTaskSet.Chunks.Count > 1)
						{
							chunkTaskSet.Chunks.RemoveAt(i--);
						}
					}
					else
					{
						this.completedJobs.Add(chunk.Id);
					}
				}
			}
			if (VoxelWorld._opChangedChunks.Count > 0)
			{
				if (immediate)
				{
					this.MeshChunks(VoxelWorld._opChangedChunks);
					return;
				}
				foreach (Chunk chunk2 in VoxelWorld._opChangedChunks)
				{
					chunk2.IsMeshGenerated = false;
					chunk2.IsDirty = true;
				}
			}
		}

		public void SetVoxelDensityCustom(global::UnityEngine.BoundsInt worldBounds, Func<int3, byte, byte> setDensityFunction, bool immediate = true)
		{
			VoxelWorld.<>c__DisplayClass117_0 CS$<>8__locals1 = new VoxelWorld.<>c__DisplayClass117_0();
			CS$<>8__locals1.<>4__this = this;
			CS$<>8__locals1.setDensityFunction = setDensityFunction;
			this.PrepForOperationOnChunks(worldBounds);
			this.ForEachChunk(VoxelWorld._opChunks, new Action(CS$<>8__locals1.<SetVoxelDensityCustom>g__SetVoxelDensityInChunk|0));
			this.FinalizeOperationOnChunks(immediate);
		}

		public void SetVoxelDataCustom(global::UnityEngine.BoundsInt worldBounds, [TupleElementNames(new string[] { "density", "material", "density", "material" })] Func<int3, ValueTuple<byte, byte>, ValueTuple<byte, byte>> setDataFunction, bool immediate = true)
		{
			VoxelWorld._opSetDataFunction = setDataFunction;
			this.PrepForOperationOnChunks(worldBounds);
			this.ForEachChunk(VoxelWorld._opChunks, new Action(this.<SetVoxelDataCustom>g__SetVoxelDataInChunk|118_0));
			this.FinalizeOperationOnChunks(immediate);
		}

		public void SetVoxelDataCustom(int3[] voxels, [TupleElementNames(new string[] { "density", "material", "density", "material" })] Func<int3, ValueTuple<byte, byte>, ValueTuple<byte, byte>> setDataFunction, bool immediate = true)
		{
			VoxelWorld.<>c__DisplayClass119_0 CS$<>8__locals1 = new VoxelWorld.<>c__DisplayClass119_0();
			CS$<>8__locals1.<>4__this = this;
			CS$<>8__locals1.voxels = voxels;
			CS$<>8__locals1.immediate = immediate;
			CS$<>8__locals1.setDataFunction = setDataFunction;
			global::UnityEngine.BoundsInt boundsFor = VoxelWorld.GetBoundsFor(CS$<>8__locals1.voxels);
			this.ForEachChunkInBounds(boundsFor, new Action(CS$<>8__locals1.<SetVoxelDataCustom>g__SetVoxelDataInChunk|0));
		}

		public void SetVoxels(global::UnityEngine.BoundsInt bounds, Voxel[] voxels, bool immediate = true)
		{
			VoxelWorld.<>c__DisplayClass120_0 CS$<>8__locals1 = new VoxelWorld.<>c__DisplayClass120_0();
			CS$<>8__locals1.<>4__this = this;
			CS$<>8__locals1.immediate = immediate;
			CS$<>8__locals1.voxels = voxels;
			bounds.GetVoxelCount();
			this.ForEachChunkInBounds(bounds, new Action(CS$<>8__locals1.<SetVoxels>g__SetVoxelDataInChunk|0));
		}

		public void SetVoxelDensity(global::UnityEngine.BoundsInt bounds, byte[] data, bool immediate = true)
		{
			VoxelWorld.<>c__DisplayClass121_0 CS$<>8__locals1 = new VoxelWorld.<>c__DisplayClass121_0();
			CS$<>8__locals1.<>4__this = this;
			CS$<>8__locals1.immediate = immediate;
			CS$<>8__locals1.data = data;
			this.ForEachChunkInBounds(bounds, new Action(CS$<>8__locals1.<SetVoxelDensity>g__SetVoxelDensityInChunk|0));
		}

		public byte GetVoxelMaterial(int3 voxelId)
		{
			int3 @int = voxelId.LocalPositionToChunkId(this.ChunkSize);
			Chunk chunk;
			if (!this.chunks.TryGetValue(@int, out chunk))
			{
				return 0;
			}
			int3 int2 = voxelId - chunk.Id * chunk.Size;
			int num = int2.x + this.VoxelDimension * (int2.y + this.VoxelDimension * int2.z);
			return chunk.Material[num];
		}

		public byte GetVoxelDensity(int3 voxelId)
		{
			int3 @int = voxelId.LocalPositionToChunkId(this.ChunkSize);
			Chunk chunk;
			if (!this.chunks.TryGetValue(@int, out chunk))
			{
				return 0;
			}
			int3 int2 = voxelId - chunk.Id * chunk.Size;
			int num = int2.x + this.VoxelDimension * (int2.y + this.VoxelDimension * int2.z);
			return chunk.Density[num];
		}

		public Voxel GetVoxelData(int3 voxelId)
		{
			int3 @int = voxelId.LocalPositionToChunkId(this.ChunkSize);
			Chunk chunk;
			if (!this.chunks.TryGetValue(@int, out chunk))
			{
				return default(Voxel);
			}
			int3 int2 = voxelId - chunk.Id * chunk.Size;
			int num = int2.x + this.VoxelDimension * (int2.y + this.VoxelDimension * int2.z);
			return new Voxel(chunk.Material[num], chunk.Density[num]);
		}

		public void SetVoxelMaterial(int3 voxelId, byte material)
		{
			int3 @int = voxelId.LocalPositionToChunkId(this.ChunkSize);
			Chunk chunk;
			if (!this.chunks.TryGetValue(@int, out chunk))
			{
				return;
			}
			int3 int2 = voxelId - chunk.Id * chunk.Size;
			int num = int2.x + this.VoxelDimension * (int2.y + this.VoxelDimension * int2.z);
			chunk.Material[num] = material;
		}

		public void SetVoxelDensity(int3 voxelId, byte density)
		{
			int3 @int = voxelId.LocalPositionToChunkId(this.ChunkSize);
			Chunk chunk;
			if (!this.chunks.TryGetValue(@int, out chunk))
			{
				return;
			}
			int3 int2 = voxelId - chunk.Id * chunk.Size;
			int num = int2.x + this.VoxelDimension * (int2.y + this.VoxelDimension * int2.z);
			chunk.Density[num] = density;
		}

		public void SetVoxelData(int3 voxelId, Voxel data)
		{
			int3 @int = voxelId.LocalPositionToChunkId(this.ChunkSize);
			Chunk chunk;
			if (!this.chunks.TryGetValue(@int, out chunk))
			{
				return;
			}
			int3 int2 = voxelId - chunk.Id * chunk.Size;
			int num = int2.x + this.VoxelDimension * (int2.y + this.VoxelDimension * int2.z);
			chunk.Material[num] = data.Material;
			chunk.Density[num] = data.Density;
		}

		public static global::UnityEngine.BoundsInt GetBoundsFor(int3[] voxels)
		{
			int3 @int = new int3(int.MaxValue, int.MaxValue, int.MaxValue);
			int3 int2 = new int3(int.MinValue, int.MinValue, int.MinValue);
			foreach (int3 int3 in voxels)
			{
				@int = math.min(int3, @int);
				int2 = math.max(int3, int2);
			}
			return new global::UnityEngine.BoundsInt
			{
				min = @int.ToVectorInt(),
				max = int2.ToVectorInt()
			};
		}

		[return: TupleElementNames(new string[] { "min", "max" })]
		public ValueTuple<int3, int3> GetChunkBoundsForLocalBounds(global::UnityEngine.BoundsInt worldBounds, bool includeLLC = false)
		{
			return new ValueTuple<int3, int3>((worldBounds.min - (includeLLC ? (Vector3Int.one * Chunk.Pad) : Vector3Int.zero)).LocalPositionToChunkId(this.ChunkSize), worldBounds.max.LocalPositionToChunkId(this.ChunkSize));
		}

		public bool BoundsChunksLoaded(global::UnityEngine.BoundsInt localWorldBounds, bool includeLLC = false)
		{
			if (!this.Initialized)
			{
				return false;
			}
			ValueTuple<int3, int3> chunkBoundsForLocalBounds = this.GetChunkBoundsForLocalBounds(localWorldBounds, includeLLC);
			int3 item = chunkBoundsForLocalBounds.Item1;
			int3 item2 = chunkBoundsForLocalBounds.Item2;
			for (int i = item.x; i <= item2.x; i++)
			{
				for (int j = item.y; j <= item2.y; j++)
				{
					for (int k = item.z; k <= item2.z; k++)
					{
						int3 @int = new int3(i, j, k);
						Chunk chunk;
						if (!this.chunks.TryGetValue(@int, out chunk))
						{
							return false;
						}
						if (chunk.State < ChunkState.MeshAssigned)
						{
							return false;
						}
					}
				}
			}
			return true;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private Vector3Int ClampToWorldBounds(Vector3Int coord)
		{
			if (this.worldType == VoxelWorld.WorldType.Bounded)
			{
				coord.Clamp(this.worldBounds.min, this.worldBounds.max);
			}
			return coord;
		}

		private void ForEachChunkInBounds(global::UnityEngine.BoundsInt bounds, Action action)
		{
			VoxelWorld._opBounds = bounds;
			int3 @int = this.ClampToWorldBounds(bounds.min - Vector3Int.one * Chunk.Pad).LocalPositionToChunkId(this.ChunkSize);
			int3 int2 = this.ClampToWorldBounds(bounds.max).LocalPositionToChunkId(this.ChunkSize);
			for (int i = @int.x; i <= int2.x; i++)
			{
				for (int j = @int.y; j <= int2.y; j++)
				{
					for (int k = @int.z; k <= int2.z; k++)
					{
						int3 int3 = new int3(i, j, k);
						Chunk chunk;
						if (this.chunks.TryGetValue(int3, out chunk))
						{
							VoxelWorld._opChunk = chunk;
							action();
						}
						else
						{
							Debug.LogError(string.Format("Couldn't find chunk {0} to perform operation", int3));
						}
					}
				}
			}
		}

		private void ForEachChunk(List<Chunk> opChunks, Action action)
		{
			foreach (Chunk chunk in opChunks)
			{
				VoxelWorld._opChunk = chunk;
				action();
			}
		}

		public bool ChunksHaveJobs(global::UnityEngine.BoundsInt worldBounds)
		{
			this.GetChunksForBounds(worldBounds, ref this._tempChunkList);
			return this.ChunksHaveJobs(this._tempChunkList);
		}

		public bool ChunksHaveJobs(IList<Chunk> chunks)
		{
			foreach (Chunk chunk in chunks)
			{
				if (this.chunkJobs.ContainsKey(chunk.Id))
				{
					return true;
				}
			}
			return false;
		}

		public void GetChunksForBounds(global::UnityEngine.BoundsInt worldBounds, ref List<Chunk> list)
		{
			if (list == null)
			{
				list = new List<Chunk>();
			}
			list.Clear();
			int3 @int = this.ClampToWorldBounds(worldBounds.min - Vector3Int.one * Chunk.Pad).LocalPositionToChunkId(this.ChunkSize);
			int3 int2 = this.ClampToWorldBounds(worldBounds.max).LocalPositionToChunkId(this.ChunkSize);
			for (int i = @int.x; i <= int2.x; i++)
			{
				for (int j = @int.y; j <= int2.y; j++)
				{
					for (int k = @int.z; k <= int2.z; k++)
					{
						int3 int3 = new int3(i, j, k);
						Chunk chunk;
						if (this.chunks.TryGetValue(int3, out chunk))
						{
							list.Add(chunk);
						}
					}
				}
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Chunk GetChunkForLocalPosition(int3 worldPosition)
		{
			return this.chunks.GetValueOrDefault(worldPosition.LocalPositionToChunkId(this.ChunkSize));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Chunk GetChunkForLocalPosition(Vector3 worldPosition)
		{
			return this.chunks.GetValueOrDefault(worldPosition.LocalPositionToChunkId(this.ChunkSize));
		}

		private void ForEachVoxelInChunkInBounds(global::UnityEngine.BoundsInt worldBounds, Chunk chunk, Action<int3, int3, int, byte> action)
		{
			int3 @int = new int3(worldBounds.min.x, worldBounds.min.y, worldBounds.min.z);
			int3 int2 = new int3(worldBounds.max.x, worldBounds.max.y, worldBounds.max.z);
			int3 int3 = chunk.Id * chunk.Size;
			int3 int4 = int3 + chunk.Dimensions - 1;
			@int.x = math.max(@int.x, int3.x);
			@int.y = math.max(@int.y, int3.y);
			@int.z = math.max(@int.z, int3.z);
			int2.x = math.min(int2.x, int4.x);
			int2.y = math.min(int2.y, int4.y);
			int2.z = math.min(int2.z, int4.z);
			if (@int.x > int2.x || @int.y > int2.y || @int.z > int2.z)
			{
				Debug.LogWarning(string.Format("No overlap between chunk {0} and bounds {1}", chunk.Id, worldBounds));
				return;
			}
			for (int i = @int.x; i <= int2.x; i++)
			{
				for (int j = @int.y; j <= int2.y; j++)
				{
					for (int k = @int.z; k <= int2.z; k++)
					{
						int3 int5 = new int3(i, j, k);
						int3 int6 = int5 - chunk.Id * chunk.Size;
						int num = int6.x + this.VoxelDimension * (int6.y + this.VoxelDimension * int6.z);
						byte b = chunk.Density[num];
						action(int5, int6, num, b);
					}
				}
			}
		}

		private void ForEachVoxelInChunkInBounds(global::UnityEngine.BoundsInt worldBounds, Chunk chunk, Action<int3, int3, int, byte, byte> action)
		{
			int3 @int = new int3(worldBounds.min.x, worldBounds.min.y, worldBounds.min.z);
			int3 int2 = new int3(worldBounds.max.x, worldBounds.max.y, worldBounds.max.z);
			int3 int3 = chunk.Id * chunk.Size;
			int3 int4 = int3 + chunk.Dimensions - 1;
			@int.x = math.max(@int.x, int3.x);
			@int.y = math.max(@int.y, int3.y);
			@int.z = math.max(@int.z, int3.z);
			int2.x = math.min(int2.x, int4.x);
			int2.y = math.min(int2.y, int4.y);
			int2.z = math.min(int2.z, int4.z);
			if (@int.x > int2.x || @int.y > int2.y || @int.z > int2.z)
			{
				Debug.LogWarning(string.Format("No overlap between chunk {0} and bounds {1}", chunk.Id, worldBounds));
				return;
			}
			for (int i = @int.x; i <= int2.x; i++)
			{
				for (int j = @int.y; j <= int2.y; j++)
				{
					for (int k = @int.z; k <= int2.z; k++)
					{
						int3 int5 = new int3(i, j, k);
						int3 int6 = int5 - chunk.Id * chunk.Size;
						int num = int6.x + this.VoxelDimension * (int6.y + this.VoxelDimension * int6.z);
						byte b = chunk.Density[num];
						byte b2 = chunk.Material[num];
						action(int5, int6, num, b, b2);
					}
				}
			}
		}

		private void ForEachSpecifiedVoxelInChunk(int3[] voxels, Chunk chunk, Action<int3, int3, int, byte, byte> action)
		{
			int3 @int = chunk.Id * chunk.Size;
			int3 int2 = @int + chunk.Dimensions - 1;
			foreach (int3 int3 in voxels)
			{
				if (int3.IsInBounds(@int, int2))
				{
					int3 int4 = int3 - chunk.Id * chunk.Size;
					int num = int4.x + this.VoxelDimension * (int4.y + this.VoxelDimension * int4.z);
					byte b = chunk.Density[num];
					byte b2 = chunk.Material[num];
					action(int3, int4, num, b, b2);
				}
			}
		}

		private void HandleJobCompletion(ChunkTaskSet chunkTask)
		{
			if (!chunkTask.HasChunks)
			{
				Debug.LogError("Chunk is null in HandleJobCompletion");
			}
			foreach (Chunk chunk in chunkTask.Chunks)
			{
				if (!this.completedJobs.Contains(chunk.Id))
				{
					this.completedJobs.Add(chunk.Id);
				}
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public byte GetDensityAt(Vector3 voxelWorldPosition)
		{
			return this.GetDensityAt(voxelWorldPosition.ToInt3(), 0);
		}

		public byte GetDensityAt(int3 voxelWorldPosition, byte defaultDensity = 0)
		{
			Chunk chunkForLocalPosition = this.GetChunkForLocalPosition(voxelWorldPosition);
			if (chunkForLocalPosition != null && chunkForLocalPosition.IsDataGenerated)
			{
				int3 localPosition = chunkForLocalPosition.GetLocalPosition(voxelWorldPosition);
				return chunkForLocalPosition.Density[localPosition.x + this.VoxelDimension * (localPosition.y + this.VoxelDimension * localPosition.z)];
			}
			return defaultDensity;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void SetDensityAt(Vector3 voxelWorldPosition, byte density)
		{
			this.SetDensityAt(voxelWorldPosition.ToInt3(), density);
		}

		public void SetDensityAt(int3 voxelWorldPosition, byte density)
		{
			Chunk chunkForLocalPosition = this.GetChunkForLocalPosition(voxelWorldPosition);
			if (chunkForLocalPosition != null && chunkForLocalPosition.IsDataGenerated)
			{
				int3 localPosition = chunkForLocalPosition.GetLocalPosition(voxelWorldPosition);
				int num = localPosition.x + this.VoxelDimension * (localPosition.y + this.VoxelDimension * localPosition.z);
				if (chunkForLocalPosition.Density[num] != density)
				{
					chunkForLocalPosition.Density[num] = density;
					chunkForLocalPosition.IsDataChanged = true;
					chunkForLocalPosition.IsMeshCreated = false;
					chunkForLocalPosition.IsDirty = true;
					return;
				}
			}
			else
			{
				Debug.LogWarning(string.Format("No chunk found for world position {0}, cannot set density.", voxelWorldPosition));
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector3 GetLocalPosition(Vector3 worldPosition)
		{
			return Matrix4x4.TRS(this.root.position, this.root.rotation, Vector3.one * this.worldScale).inverse.MultiplyPoint(worldPosition);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector3 GetWorldPosition(Vector3 localPosition)
		{
			return Matrix4x4.TRS(this.root.position, this.root.rotation, Vector3.one * this.worldScale).MultiplyPoint(localPosition);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector3 GetWorldPosition(int3 localPosition)
		{
			return this.GetWorldPosition(localPosition.ToVector3());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int3 GetVoxelForWorldPosition(Vector3 worldPosition)
		{
			return this.GetLocalPosition(worldPosition).RoundToInt();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int3 GetVoxelForLocalPosition(Vector3 localPosition)
		{
			return localPosition.RoundToInt();
		}

		public float Scale
		{
			get
			{
				return this.worldScale;
			}
		}

		private void OnDrawGizmos()
		{
			if (this.worldType == VoxelWorld.WorldType.Bounded)
			{
				Transform transform = this.Root;
				Matrix4x4 matrix4x = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one * this.worldScale);
				Vector3 vector = this.worldBounds.min;
				Vector3 vector2 = this.worldBounds.max;
				Vector3 vector3 = (vector + vector2) / 2f;
				Vector3 vector4 = vector2 - vector;
				Gizmos.color = Color.green;
				Gizmos.DrawLine(base.transform.position, matrix4x.MultiplyPoint(vector3));
				Gizmos.matrix = matrix4x;
				Gizmos.DrawWireCube(vector3, vector4);
			}
			VoxelGenerator voxelGenerator = this.generator;
			if (voxelGenerator == null)
			{
				return;
			}
			voxelGenerator.DrawGizmos(this);
		}

		[CompilerGenerated]
		private void <SetVoxelDataCustom>g__SetVoxelDataInChunk|118_0()
		{
			VoxelWorld._opAnyChanged = false;
			this.ForEachVoxelInChunkInBounds(VoxelWorld._opBounds, VoxelWorld._opChunk, new Action<int3, int3, int, byte, byte>(VoxelWorld.<SetVoxelDataCustom>g__SetVoxelData|118_1));
			if (VoxelWorld._opAnyChanged)
			{
				VoxelWorld._opChunk.IsDataChanged = true;
				VoxelWorld._opChangedChunks.Add(VoxelWorld._opChunk);
			}
		}

		[CompilerGenerated]
		internal static void <SetVoxelDataCustom>g__SetVoxelData|118_1(int3 voxelWorldPosition, int3 voxelLocalPosition, int voxelIndex, byte density, byte material)
		{
			ValueTuple<byte, byte> valueTuple = VoxelWorld._opSetDataFunction(voxelWorldPosition, new ValueTuple<byte, byte>(density, material));
			byte item = valueTuple.Item1;
			byte item2 = valueTuple.Item2;
			if (item != density || item2 != material)
			{
				VoxelWorld._opChunk.Density[voxelIndex] = item;
				VoxelWorld._opChunk.Material[voxelIndex] = item2;
				VoxelWorld._opAnyChanged = true;
			}
		}

		private static readonly Dictionary<int, VoxelWorld> WorldLookup = new Dictionary<int, VoxelWorld>();

		[Header("World Settings")]
		public VoxelMaterialSet MaterialSet;

		[SerializeReference]
		public VoxelGenerator generator;

		[SerializeField]
		private VoxelWorld.WorldType worldType;

		[SerializeField]
		private global::UnityEngine.BoundsInt worldBounds;

		[SerializeField]
		private float worldScale = 1f;

		[SerializeField]
		private int chunkSize = 32;

		[SerializeField]
		private int viewDistance = 5;

		[SerializeField]
		private int maxJobs = 10;

		[SerializeField]
		private bool registerAsSceneWorld = true;

		[SerializeField]
		private bool persistChanges = true;

		[Header("References")]
		[SerializeField]
		private ChunkComponent chunkPrefab;

		[SerializeField]
		private Transform target;

		[SerializeField]
		private Transform root;

		protected Dictionary<int3, Chunk> chunks = new Dictionary<int3, Chunk>();

		private Dictionary<int3, ChunkTaskSet> chunkJobs = new Dictionary<int3, ChunkTaskSet>();

		private List<int3> completedJobs = new List<int3>();

		protected NativeHashSet<int3> chunksToGenerate;

		protected NativeList<int3> sortedChunks;

		protected int chunkSortIndex;

		protected JobHandle sortJobHandle;

		protected int sortedChunkCount;

		protected int3 playerChunk = new int3(int.MaxValue, int.MaxValue, int.MaxValue);

		protected bool generationQueueChanged;

		private List<int3> chunksToRemove = new List<int3>();

		private global::UnityEngine.Pool.ObjectPool<Chunk> _chunkPool;

		private global::UnityEngine.Pool.ObjectPool<ChunkComponent> _chunkComponentPool;

		private global::UnityEngine.Pool.ObjectPool<Mesh> _meshPool;

		private bool _updateWorld = true;

		private static global::UnityEngine.BoundsInt _opBounds;

		private static List<Chunk> _opChunks = new List<Chunk>();

		private static List<Chunk> _opChangedChunks = new List<Chunk>();

		private static List<ChunkTaskSet> _opChunkJobs = new List<ChunkTaskSet>();

		private static Chunk _opChunk;

		private static bool _opAnyChanged;

		[TupleElementNames(new string[] { "density", "material", "density", "material" })]
		private static Func<int3, ValueTuple<byte, byte>, ValueTuple<byte, byte>> _opSetDataFunction;

		private List<Chunk> _tempChunkList;

		public enum WorldType
		{
			Infinite,
			Bounded
		}
	}
}
