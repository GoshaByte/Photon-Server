using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using GorillaExtensions;
using K4os.Compression.LZ4;
using Photon.Pun;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Profiling;

namespace Voxels
{
	public class VoxelManager : NetworkComponent
	{
		public static bool HasAuthority
		{
			get
			{
				return !VoxelManager.InRoom || VoxelManager._instance.IsLocallyOwned;
			}
		}

		public static bool InRoom
		{
			get
			{
				return NetworkSystem.Instance.InRoom;
			}
		}

		protected override void Start()
		{
			base.Start();
			VoxelManager._instance = this;
		}

		internal override void OnEnable()
		{
			base.OnEnable();
			RoomSystem.JoinedRoomEvent += new Action(this.OnNetworkJoinedRoom);
			RoomSystem.LeftRoomEvent += new Action(this.OnNetworkLeftRoom);
			NetworkSystem.Instance.OnPlayerLeft += this.OnPlayerLeft;
			Application.lowMemory += this.OnLowMemory;
		}

		internal override void OnDisable()
		{
			base.OnDisable();
			RoomSystem.JoinedRoomEvent -= new Action(this.OnNetworkJoinedRoom);
			RoomSystem.LeftRoomEvent -= new Action(this.OnNetworkLeftRoom);
			NetworkSystem.Instance.OnPlayerLeft -= this.OnPlayerLeft;
			Application.lowMemory -= this.OnLowMemory;
		}

		private void Update()
		{
			if (VoxelManager._processInitQueus)
			{
				VoxelManager._processInitQueus = false;
				if (!PhotonNetwork.IsMasterClient)
				{
					VoxelManager._initQueues.Clear();
					return;
				}
				if (VoxelManager._worlds.Count == 0)
				{
					return;
				}
				VoxelManager.UpdateTransferLog();
				foreach (NetPlayer netPlayer in RoomSystem.PlayersInRoom)
				{
					VoxelManager.StateInitQueue stateInitQueue;
					if (!netPlayer.IsLocal && VoxelManager._initQueues.TryGetValue(netPlayer.ActorNumber, out stateInitQueue) && !stateInitQueue.IsEmpty)
					{
						if (VoxelManager._sendRate < 10000)
						{
							VoxelManager.SendNextChunk(stateInitQueue);
						}
						if (!stateInitQueue.IsEmpty)
						{
							VoxelManager._processInitQueus = true;
						}
					}
				}
			}
			if (VoxelManager._mineCommandsQueued && Time.realtimeSinceStartup >= VoxelManager._nextMineCommandTime)
			{
				if (!PhotonNetwork.IsMasterClient)
				{
					VoxelManager._mineCommandsQueued = false;
					VoxelManager._mineOpQueues.Clear();
				}
				VoxelManager.SendQueuedMineCommands();
			}
		}

		private void LateUpdate()
		{
			if (VoxelManager._localOperationQueue.Count > 0 && Time.realtimeSinceStartup >= VoxelManager._nextLocalOpTime)
			{
				VoxelManager.ExecuteQueuedLocalOperations();
			}
		}

		private void OnLowMemory()
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (realtimeSinceStartup < VoxelManager._nextLowMemoryLogTime)
			{
				return;
			}
			VoxelManager._nextLowMemoryLogTime = realtimeSinceStartup + 60f;
			long num = 1048576L;
			PersistLog.Log(string.Format("Low memory warning.  Used Memory: {0}M managed, {1}M total", Profiler.GetMonoUsedSizeLong() / num, Profiler.GetTotalAllocatedMemoryLong() / num));
		}

		private static void UpdateTransferLog()
		{
			float num = Time.realtimeSinceStartup - 1f;
			while (VoxelManager._sendHistory.Count > 0 && VoxelManager._sendHistory.Peek().Item1 <= num)
			{
				int item = VoxelManager._sendHistory.Dequeue().Item2;
				VoxelManager._sendRate -= item;
			}
		}

		private static void EnqueueTransferLog(int bytes)
		{
			VoxelManager._sendHistory.Enqueue(new ValueTuple<float, int>(Time.realtimeSinceStartup, bytes));
			VoxelManager._sendRate += bytes;
		}

		public static int[] GetIntArray(int length)
		{
			int[] staticArray = VoxelManager._intArrayBag.GetStaticArray(length);
			for (int i = 0; i < length; i++)
			{
				staticArray[i] = 0;
			}
			return staticArray;
		}

		public static void Register(VoxelWorld world)
		{
			VoxelManager._worlds[world.Id] = world;
			Debug.Log(string.Format("Registered voxel world {0}[{1}]", world.name, world.Id), world);
			if (!VoxelManager.HasAuthority)
			{
				VoxelManager.SendWorldStateRequest(world.Id);
			}
		}

		public static void Unregister(VoxelWorld world)
		{
			VoxelManager._worlds.Remove(world.Id);
			Debug.Log(string.Format("Unregistered voxel world {0}[{1}]", world.name, world.Id), world);
		}

		public static void ReplicateState(VoxelWorld world)
		{
			if (!VoxelManager.InRoom || !VoxelManager.HasAuthority)
			{
				return;
			}
			foreach (NetPlayer netPlayer in RoomSystem.PlayersInRoom)
			{
				if (!netPlayer.IsLocal)
				{
					VoxelManager.SendWorldStateToPlayer(world, netPlayer);
				}
			}
		}

		private void OnNetworkJoinedRoom()
		{
			if (!VoxelManager.HasAuthority)
			{
				VoxelManager.RequestVoxelWorldStates();
			}
		}

		private void OnNetworkLeftRoom()
		{
			VoxelManager._spamChecks.Clear();
		}

		private void OnPlayerLeft(NetPlayer player)
		{
			if (!VoxelManager.HasAuthority || !VoxelManager.InRoom)
			{
				return;
			}
			VoxelManager.ClearQueuesForPlayer(player);
			VoxelManager._spamChecks.Remove(player.ActorNumber);
		}

		protected override void OnOwnerSwitched(NetPlayer newOwningPlayer)
		{
			this._owner = newOwningPlayer;
			VoxelManager._mineOpQueues.Clear();
			VoxelManager._localOperationQueue.Clear();
			if (!VoxelManager.HasAuthority)
			{
				VoxelManager.RequestVoxelWorldStates();
			}
		}

		protected override void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
		{
		}

		protected override void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
		{
		}

		private static void RequestVoxelWorldStates()
		{
			foreach (int num in VoxelManager._worlds.Keys)
			{
				VoxelManager.SendWorldStateRequest(num);
			}
		}

		public static void RequestWorldState(VoxelWorld world)
		{
			VoxelManager.SendWorldStateRequest(world.Id);
		}

		private static void OnWorldStateRequestReceived(int worldId, PhotonMessageInfoWrapped info)
		{
			VoxelWorld voxelWorld;
			if (VoxelManager._worlds.TryGetValue(worldId, out voxelWorld))
			{
				VoxelManager.SendWorldStateToPlayer(voxelWorld, info.Sender);
			}
		}

		private static void SendWorldStateToPlayer(VoxelWorld world, NetPlayer player)
		{
			VoxelManager.StateInitQueue stateInitQueue;
			if (VoxelManager._initQueues.TryGetValue(player.ActorNumber, out stateInitQueue))
			{
				for (int i = 0; i < stateInitQueue.chunks.Count; i++)
				{
					if (stateInitQueue.chunks[i].worldId == world.Id)
					{
						stateInitQueue.chunks.RemoveAt(i--);
					}
				}
			}
			foreach (Chunk chunk in world.Chunks)
			{
				VoxelManager.QueueChunkForPlayer(chunk, player);
			}
		}

		private static bool WorldIsQueuedForPlayer(VoxelWorld world, NetPlayer player)
		{
			VoxelManager.StateInitQueue stateInitQueue;
			if (!VoxelManager._initQueues.TryGetValue(player.ActorNumber, out stateInitQueue))
			{
				return false;
			}
			using (List<VoxelManager.ChunkInitState>.Enumerator enumerator = stateInitQueue.chunks.GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					if (enumerator.Current.worldId == world.Id)
					{
						return true;
					}
				}
			}
			return false;
		}

		private static void ClearQueuesForPlayer(NetPlayer player)
		{
			VoxelManager.StateInitQueue stateInitQueue;
			if (VoxelManager._initQueues.TryGetValue(player.ActorNumber, out stateInitQueue))
			{
				stateInitQueue.chunks.Clear();
				stateInitQueue.mineOps.Clear();
				stateInitQueue.operations.Clear();
			}
			List<VoxelManager.VoxelMineOperation> list;
			if (VoxelManager._mineOpQueues.TryGetValue(player.ActorNumber, out list))
			{
				list.Clear();
			}
		}

		private static VoxelManager.StateInitQueue GetOrCreateQueueForPlayer(NetPlayer player)
		{
			VoxelManager.StateInitQueue stateInitQueue;
			if (!VoxelManager._initQueues.TryGetValue(player.ActorNumber, out stateInitQueue))
			{
				stateInitQueue = new VoxelManager.StateInitQueue(player);
				VoxelManager._initQueues[player.ActorNumber] = stateInitQueue;
			}
			return stateInitQueue;
		}

		private static void QueueChunkForPlayer(Chunk chunk, NetPlayer player)
		{
			VoxelManager.StateInitQueue orCreateQueueForPlayer = VoxelManager.GetOrCreateQueueForPlayer(player);
			byte[] array = null;
			int num = 0;
			if (chunk.IsDataChanged)
			{
				ChunkDTO chunkDTO = new ChunkDTO(chunk);
				array = ChunkIO.SerializeChunk(in chunkDTO);
				num = array.Length;
			}
			VoxelManager.ChunkInitState chunkInitState = new VoxelManager.ChunkInitState
			{
				numSerializedBytes = 0,
				totalSerializedBytes = num,
				worldId = chunk.World.Id,
				chunkId = chunk.Id,
				hash = (chunk.World.Id ^ chunk.Id.GetHashCode()),
				serializedChunkState = array
			};
			orCreateQueueForPlayer.chunks.Add(chunkInitState);
			VoxelManager._processInitQueus = true;
		}

		private static void QueueOperationForPlayer(VoxelWorld world, NetPlayer player, global::UnityEngine.BoundsInt bounds, byte[] data)
		{
			VoxelManager.StateInitQueue stateInitQueue;
			if (!VoxelManager._initQueues.TryGetValue(player.ActorNumber, out stateInitQueue))
			{
				stateInitQueue = new VoxelManager.StateInitQueue();
				VoxelManager._initQueues[player.ActorNumber] = stateInitQueue;
			}
			VoxelManager.VoxelOperationResult voxelOperationResult = new VoxelManager.VoxelOperationResult
			{
				worldId = world.Id,
				bounds = bounds,
				data = data
			};
			stateInitQueue.operations.Add(voxelOperationResult);
			VoxelManager._processInitQueus = true;
		}

		private static void QueueMineOperationForPlayer(NetPlayer player, VoxelManager.VoxelMineOperation op)
		{
			VoxelManager.StateInitQueue stateInitQueue;
			if (!VoxelManager._initQueues.TryGetValue(player.ActorNumber, out stateInitQueue))
			{
				stateInitQueue = new VoxelManager.StateInitQueue();
				VoxelManager._initQueues[player.ActorNumber] = stateInitQueue;
			}
			stateInitQueue.mineOps.Add(op);
			VoxelManager._processInitQueus = true;
		}

		private static void QueueMineCommand(NetPlayer player, VoxelManager.VoxelMineOperation operation)
		{
			List<VoxelManager.VoxelMineOperation> list;
			if (!VoxelManager._mineOpQueues.TryGetValue(player.ActorNumber, out list))
			{
				list = new List<VoxelManager.VoxelMineOperation>();
				VoxelManager._mineOpQueues[player.ActorNumber] = list;
			}
			list.Add(operation);
			VoxelManager._mineCommandsQueued = true;
		}

		private static void SendQueuedMineCommands()
		{
			int num = 0;
			int num2 = 0;
			VoxelManager._mineCommandsQueued = false;
			foreach (NetPlayer netPlayer in RoomSystem.PlayersInRoom)
			{
				List<VoxelManager.VoxelMineOperation> list;
				if (!netPlayer.IsLocal && VoxelManager._mineOpQueues.TryGetValue(netPlayer.ActorNumber, out list) && list.Count != 0)
				{
					num += list.Count;
					int num3 = Mathf.Min(20, list.Count);
					VoxelManager.SendMineCommand(netPlayer, VoxelManager.GetSpanFor(list, 0, num3));
					list.RemoveRange(0, num3);
					num2 += list.Count;
					if (list.Count > 0)
					{
						VoxelManager._mineCommandsQueued = true;
					}
				}
			}
			VoxelManager._nextMineCommandTime = Time.realtimeSinceStartup + VoxelManager._mineCommandInterval;
		}

		private static void QueueMineOperation(VoxelManager.VoxelMineOperation op, NetPlayer sender)
		{
			VoxelManager._localOperationQueue.Add(new ValueTuple<NetPlayer, VoxelManager.VoxelMineOperation>(sender, op));
		}

		private static void ExecuteQueuedLocalOperations()
		{
			bool hasAuthority = VoxelManager.HasAuthority;
			VoxelManager._nextLocalOpTime = Time.realtimeSinceStartup + VoxelManager._localOpInterval;
			int count = VoxelManager._localOperationQueue.Count;
			for (int i = 0; i < VoxelManager._localOperationQueue.Count; i++)
			{
				ValueTuple<NetPlayer, VoxelManager.VoxelMineOperation> valueTuple = VoxelManager._localOperationQueue[i];
				NetPlayer item = valueTuple.Item1;
				VoxelManager.VoxelMineOperation item2 = valueTuple.Item2;
				VoxelWorld voxelWorld;
				if (!VoxelManager._worlds.TryGetValue(item2.worldId, out voxelWorld))
				{
					Debug.LogError(string.Format("[VOX] Unable to perform queued local operation on invalid world {0}", item2.worldId));
					VoxelManager._localOperationQueue.RemoveAtSwapBack<ValueTuple<NetPlayer, VoxelManager.VoxelMineOperation>>(i--);
				}
				else
				{
					global::UnityEngine.BoundsInt bounds = voxelWorld.GetBounds(item2.op.origin, (int)item2.op.radius);
					if (!voxelWorld.ChunksHaveJobs(bounds))
					{
						int[] array = voxelWorld.PerformLocalMiningOperation(item2, false);
						if (hasAuthority)
						{
							VoxelManager.ProcessMiningResult(item, voxelWorld, array);
						}
						VoxelManager._localOperationQueue.RemoveAtSwapBack<ValueTuple<NetPlayer, VoxelManager.VoxelMineOperation>>(i--);
					}
				}
			}
		}

		private static void ProcessMiningResult(NetPlayer player, VoxelWorld world, int[] amounts)
		{
			for (int i = 0; i < amounts.Length; i++)
			{
				if (amounts[i] != 0)
				{
					VoxelEvents.HandleResourceMinedAuthority(player, world, amounts);
					return;
				}
			}
		}

		private static void SendNextChunk(VoxelManager.StateInitQueue queue)
		{
			NetPlayer player = queue.player;
			if (queue.currentChunk != null)
			{
				VoxelManager.ChunkInitState currentChunk = queue.currentChunk;
				VoxelManager.SendNextPacketForChunk(currentChunk, player);
				if (currentChunk.numSerializedBytes == currentChunk.totalSerializedBytes)
				{
					queue.currentChunk = null;
					return;
				}
			}
			else
			{
				if (queue.chunks.Count > 0)
				{
					VoxelManager.ChunkInitState chunkInitState = queue.chunks[0];
					VoxelManager.SendStartChunk(player, chunkInitState.worldId, chunkInitState.chunkId, chunkInitState.hash, chunkInitState.totalSerializedBytes);
					if (chunkInitState.totalSerializedBytes > 0)
					{
						queue.currentChunk = chunkInitState;
					}
					queue.chunks.RemoveAt(0);
					return;
				}
				if (queue.mineOps.Count > 0)
				{
					int num = Mathf.Min(20, queue.mineOps.Count);
					VoxelManager.SendMineCommand(player, VoxelManager.GetSpanFor(queue.mineOps, 0, num));
					queue.mineOps.RemoveRange(0, num);
					return;
				}
				if (queue.operations.Count > 0)
				{
					VoxelManager.VoxelOperationResult voxelOperationResult = queue.operations[0];
					VoxelManager.SendSetDensity(player, voxelOperationResult.worldId, voxelOperationResult.bounds, voxelOperationResult.data);
					queue.operations.RemoveAt(0);
				}
			}
		}

		private static Span<VoxelManager.VoxelMineOperation> GetSpanFor(List<VoxelManager.VoxelMineOperation> ops, int start, int count)
		{
			if (VoxelManager._mineOpArray == null || VoxelManager._mineOpArray.Length < count)
			{
				VoxelManager._mineOpArray = new VoxelManager.VoxelMineOperation[count * 2];
			}
			ops.CopyTo(start, VoxelManager._mineOpArray, 0, count);
			return VoxelManager._mineOpArray.AsSpan<VoxelManager.VoxelMineOperation>(start, count);
		}

		private static void SendNextPacketForChunk(VoxelManager.ChunkInitState chunkState, NetPlayer player)
		{
			int numSerializedBytes = chunkState.numSerializedBytes;
			int num = Mathf.Min(chunkState.totalSerializedBytes - numSerializedBytes, 1000);
			if (num <= 0)
			{
				return;
			}
			Array.Copy(chunkState.serializedChunkState, numSerializedBytes, VoxelManager._packetData, 0, num);
			chunkState.numSerializedBytes += num;
			VoxelManager.SendContinueChunk(player, chunkState.hash, num, VoxelManager._packetData);
			VoxelManager.EnqueueTransferLog(num);
			int numSerializedBytes2 = chunkState.numSerializedBytes;
			int totalSerializedBytes = chunkState.totalSerializedBytes;
		}

		private static void OnStartChunkReceived(int worldId, int3 chunkId, int hash, int size)
		{
			int chunkIndex = VoxelManager._localInitQueue.GetChunkIndex(hash);
			if (chunkIndex >= 0)
			{
				VoxelManager._localInitQueue.chunks.RemoveAt(chunkIndex);
			}
			VoxelWorld voxelWorld;
			if (!VoxelManager._worlds.TryGetValue(worldId, out voxelWorld))
			{
				return;
			}
			Chunk chunk;
			if (!voxelWorld.TryGetChunk(chunkId, out chunk))
			{
				return;
			}
			if (size > 0)
			{
				VoxelManager.ChunkInitState chunkInitState = new VoxelManager.ChunkInitState
				{
					worldId = worldId,
					hash = hash,
					serializedChunkState = new byte[size],
					numSerializedBytes = 0,
					totalSerializedBytes = size
				};
				VoxelManager._localInitQueue.chunks.Add(chunkInitState);
				return;
			}
			voxelWorld.ResetChunk(chunkId);
		}

		private static void OnChunkPacketReceived(int hash, int size, byte[] data)
		{
			if (size > data.Length)
			{
				return;
			}
			int chunkIndex = VoxelManager._localInitQueue.GetChunkIndex(hash);
			if (chunkIndex < 0)
			{
				return;
			}
			VoxelManager.ChunkInitState chunkInitState = VoxelManager._localInitQueue.chunks[chunkIndex];
			if (chunkInitState.numSerializedBytes + size > chunkInitState.totalSerializedBytes)
			{
				return;
			}
			Array.Copy(data, 0, chunkInitState.serializedChunkState, chunkInitState.numSerializedBytes, size);
			chunkInitState.numSerializedBytes += size;
			if (chunkInitState.numSerializedBytes == chunkInitState.totalSerializedBytes)
			{
				ChunkDTO chunkDTO;
				VoxelWorld voxelWorld;
				if (ChunkIO.TryDeserializeChunk(in chunkInitState.serializedChunkState, out chunkDTO) && VoxelManager._worlds.TryGetValue(chunkDTO.WorldId, out voxelWorld))
				{
					voxelWorld.UpdateChunkFrom(chunkDTO);
				}
				VoxelManager._localInitQueue.chunks.RemoveAt(chunkIndex);
			}
		}

		private static void SendDensity(VoxelWorld world, global::UnityEngine.BoundsInt bounds)
		{
			byte[] array;
			VoxelManager.GetDensityForBounds(world, bounds, out array);
			byte[] array2 = LZ4Pickler.Pickle(array, LZ4Level.L00_FAST);
			foreach (NetPlayer netPlayer in RoomSystem.PlayersInRoom)
			{
				if (!netPlayer.IsLocal)
				{
					if (VoxelManager.WorldIsQueuedForPlayer(world, netPlayer))
					{
						VoxelManager.QueueOperationForPlayer(world, netPlayer, bounds, array2);
					}
					else
					{
						VoxelManager.SendSetDensity(netPlayer, world.Id, bounds, array2);
					}
				}
			}
		}

		public static void PerformOperation(VoxelWorld world, Vector3 position, VoxelAction action)
		{
			position = world.GetLocalPosition(position);
			action.radius /= world.Scale;
			if (!VoxelManager.InRoom)
			{
				world.PerformLocalOperation(position, action, true);
				return;
			}
			if (VoxelManager.HasAuthority)
			{
				VoxelManager.OperateAuthority(world, position, action);
				return;
			}
			world.PerformLocalOperation(position, action, true);
			VoxelManager.SendOperationRequest(world.Id, position, action);
		}

		private static void OperateAuthority(VoxelWorld world, Vector3 localPosition, VoxelAction action)
		{
			world.PerformLocalOperation(localPosition, action, true);
			global::UnityEngine.BoundsInt bounds = world.GetBounds(localPosition, action.radius);
			VoxelManager.SendDensity(world, bounds);
		}

		private static void OnOperationRequestReceived(int worldId, Vector3 localPosition, VoxelAction action, PhotonMessageInfoWrapped info)
		{
			VoxelWorld voxelWorld;
			if (!VoxelManager._worlds.TryGetValue(worldId, out voxelWorld))
			{
				return;
			}
			global::UnityEngine.BoundsInt bounds = voxelWorld.GetBounds(localPosition, action.radius);
			if (bounds.GetVoxelCount() > 1000)
			{
				GTDev.LogError<string>(string.Format("Received voxel operation request was too large [{0} = {1} voxels]", bounds, bounds.GetVoxelCount()), null);
				return;
			}
			VoxelManager.OperateAuthority(voxelWorld, localPosition, action);
		}

		public static void Mine(VoxelWorld world, Vector3 hitPoint, Vector3 hitNormal, Vector3 origin, VoxelAction action)
		{
			VoxelManager.VoxelMineOperation voxelMineOperation = new VoxelManager.VoxelMineOperation(world, hitPoint, hitNormal, origin, action);
			if (!VoxelManager.InRoom)
			{
				world.PerformLocalMiningOperation(voxelMineOperation, true);
				return;
			}
			if (VoxelManager.HasAuthority)
			{
				VoxelManager.MineAuthority(world, voxelMineOperation, null);
				return;
			}
			world.PerformLocalMiningOperation(voxelMineOperation, true);
			VoxelManager.SendMineOperationRequest(voxelMineOperation);
		}

		private static void MineAuthority(VoxelWorld world, VoxelManager.VoxelMineOperation op, NetPlayer sender = null)
		{
			if (sender == null)
			{
				sender = NetworkSystem.Instance.LocalPlayer;
			}
			if (sender.IsLocal)
			{
				int[] array = world.PerformLocalMiningOperation(op, true);
				VoxelManager.ProcessMiningResult(sender, world, array);
			}
			else
			{
				VoxelManager.QueueMineOperation(op, sender);
			}
			foreach (NetPlayer netPlayer in RoomSystem.PlayersInRoom)
			{
				if (!netPlayer.IsLocal && netPlayer != sender)
				{
					if (VoxelManager.WorldIsQueuedForPlayer(world, netPlayer))
					{
						VoxelManager.QueueMineOperationForPlayer(netPlayer, op);
					}
					else
					{
						VoxelManager.QueueMineCommand(netPlayer, op);
					}
				}
			}
		}

		private static void OnMineRequestReceived(VoxelManager.VoxelMineOperation op, PhotonMessageInfoWrapped info)
		{
			VoxelWorld voxelWorld;
			if (!VoxelManager._worlds.TryGetValue(op.worldId, out voxelWorld))
			{
				return;
			}
			VoxelManager.MineAuthority(voxelWorld, op, info.Sender);
		}

		private static void GetVoxelsForBounds(VoxelWorld world, global::UnityEngine.BoundsInt bounds, out Voxel[] voxels)
		{
			int voxelCount = bounds.GetVoxelCount();
			voxels = new Voxel[voxelCount];
			int num = 0;
			for (int i = bounds.min.x; i <= bounds.max.x; i++)
			{
				for (int j = bounds.min.y; j <= bounds.max.y; j++)
				{
					for (int k = bounds.min.z; k <= bounds.max.z; k++)
					{
						voxels[num++] = world.GetVoxelData(new int3(i, j, k));
					}
				}
			}
		}

		private static void GetDensityForBounds(VoxelWorld world, global::UnityEngine.BoundsInt bounds, out byte[] voxels)
		{
			int voxelCount = bounds.GetVoxelCount();
			voxels = VoxelManager._byteArrayBag.GetStaticArray(voxelCount);
			int num = 0;
			for (int i = bounds.min.x; i <= bounds.max.x; i++)
			{
				for (int j = bounds.min.y; j <= bounds.max.y; j++)
				{
					for (int k = bounds.min.z; k <= bounds.max.z; k++)
					{
						voxels[num++] = world.GetVoxelDensity(new int3(i, j, k));
					}
				}
			}
		}

		private static void OnSetDensityReceived(int worldId, global::UnityEngine.BoundsInt bounds, byte[] data)
		{
			VoxelWorld voxelWorld;
			if (!VoxelManager._worlds.TryGetValue(worldId, out voxelWorld))
			{
				return;
			}
			byte[] array;
			if (!Utils.LZ4TryUnpickle(data, 2000, -1, out array))
			{
				return;
			}
			if (bounds.GetVoxelCount() != array.Length)
			{
				return;
			}
			voxelWorld.SetVoxelDensity(bounds, array, false);
		}

		private static void OnMineCommandReceived(VoxelManager.VoxelMineOperation op)
		{
			VoxelManager.QueueMineOperation(op, null);
		}

		internal static bool IsValidAuthorityRPC(PhotonMessageInfoWrapped info, VoxelManager.RPC eventType)
		{
			return ((VoxelManager.HasAuthority && VoxelManager.InRoom) || info.Sender.IsLocal) && !VoxelManager.IsSpamming(info, eventType);
		}

		internal static bool IsValidClientRPC(PhotonMessageInfoWrapped info, VoxelManager.RPC eventType)
		{
			return (info.Sender.IsMasterClient || info.Sender.IsLocal) && !VoxelManager.IsSpamming(info, eventType);
		}

		internal static bool IsSpamming(PhotonMessageInfoWrapped info, VoxelManager.RPC eventType)
		{
			return !VoxelManager.GetSpamChecksForUser(info.senderID)[(int)eventType].CheckCallTime(Time.unscaledTime);
		}

		internal static CallLimiter[] GetSpamChecksForUser(int userID)
		{
			CallLimiter[] array;
			if (!VoxelManager._spamChecks.TryGetValue(userID, out array))
			{
				array = new CallLimiter[]
				{
					new CallLimiter(10, 30f, 0.5f),
					new CallLimiter(10, 1f, 0.5f),
					new CallLimiter(20, 1f, 0.5f),
					new CallLimiter(10, 1f, 0.5f),
					new CallLimiter(100, 1f, 0.5f),
					new CallLimiter(20, 1f, 0.5f),
					new CallLimiter(50, 1f, 0.5f),
					new CallLimiter(20, 1f, 0.5f)
				};
				VoxelManager._spamChecks[userID] = array;
			}
			return array;
		}

		internal static void RegisterNetEventCallbacks()
		{
			RoomSystem.netEventCallbacks[100] = new Action<object[], PhotonMessageInfoWrapped>(VoxelManager.DeserializeWorldStateRequest);
			RoomSystem.netEventCallbacks[101] = new Action<object[], PhotonMessageInfoWrapped>(VoxelManager.DeserializeOperationRequest);
			RoomSystem.netEventCallbacks[102] = new Action<object[], PhotonMessageInfoWrapped>(VoxelManager.DeserializeMineOperationRequest);
			RoomSystem.netEventCallbacks[103] = new Action<object[], PhotonMessageInfoWrapped>(VoxelManager.DeserializeStartChunk);
			RoomSystem.netEventCallbacks[104] = new Action<object[], PhotonMessageInfoWrapped>(VoxelManager.DeserializeContinueChunk);
			RoomSystem.netEventCallbacks[105] = new Action<object[], PhotonMessageInfoWrapped>(VoxelManager.DeserializeSetDensity);
			RoomSystem.netEventCallbacks[106] = new Action<object[], PhotonMessageInfoWrapped>(VoxelManager.DeserializeMineCommand);
		}

		private static void SendWorldStateRequest(int worldId)
		{
			RoomSystem.SendEvent(100, new object[] { worldId }, in NetworkSystemRaiseEvent.neoMaster, true);
		}

		internal static void DeserializeWorldStateRequest(object[] eventData, PhotonMessageInfoWrapped info)
		{
			MonkeAgent.IncrementRPCCall(info, "DeserializeWorldStateRequest");
			if (!VoxelManager.IsValidAuthorityRPC(info, VoxelManager.RPC.WorldRequest))
			{
				return;
			}
			int num;
			if (!eventData.TryDeserializeTo<int>(out num))
			{
				return;
			}
			VoxelManager.OnWorldStateRequestReceived(num, info);
		}

		private static void SendOperationRequest(int worldId, Vector3 localPosition, VoxelAction action)
		{
			object[] array = new object[] { worldId, localPosition, action };
			RoomSystem.SendEvent(101, array, in NetworkSystemRaiseEvent.neoMaster, true);
		}

		private static void DeserializeOperationRequest(object[] eventData, PhotonMessageInfoWrapped info)
		{
			MonkeAgent.IncrementRPCCall(info, "DeserializeOperationRequest");
			if (!VoxelManager.IsValidAuthorityRPC(info, VoxelManager.RPC.OperationRequest))
			{
				return;
			}
			int num;
			Vector3 vector;
			VoxelAction voxelAction;
			if (!eventData.TryDeserializeTo<int, Vector3, VoxelAction>(out num, out vector, out voxelAction))
			{
				return;
			}
			float num2 = 10000f;
			if (!(in vector).IsValid(in num2) || !voxelAction.IsValid() || voxelAction.radius > 5f)
			{
				return;
			}
			VoxelManager.OnOperationRequestReceived(num, vector, voxelAction, info);
		}

		private static void SendMineOperationRequest(VoxelManager.VoxelMineOperation op)
		{
			object[] array = new object[] { op };
			RoomSystem.SendEvent(102, array, in NetworkSystemRaiseEvent.neoMaster, true);
		}

		private static void DeserializeMineOperationRequest(object[] eventData, PhotonMessageInfoWrapped info)
		{
			MonkeAgent.IncrementRPCCall(info, "DeserializeMineOperationRequest");
			if (!VoxelManager.IsValidAuthorityRPC(info, VoxelManager.RPC.MineRequest))
			{
				return;
			}
			VoxelManager.VoxelMineOperation voxelMineOperation;
			if (!eventData.TryDeserializeTo<VoxelManager.VoxelMineOperation>(out voxelMineOperation))
			{
				return;
			}
			if (!VoxelManager._worlds.ContainsKey(voxelMineOperation.worldId))
			{
				return;
			}
			if (!voxelMineOperation.IsValid())
			{
				return;
			}
			VoxelManager.OnMineRequestReceived(voxelMineOperation, info);
		}

		private static void SendStartChunk(NetPlayer player, int worldId, int3 chunkId, int hash, int totalSerializedBytes)
		{
			object[] array = new object[] { worldId, chunkId, hash, totalSerializedBytes };
			RoomSystem.SendEvent(103, array, in player, true);
		}

		private static void DeserializeStartChunk(object[] eventData, PhotonMessageInfoWrapped info)
		{
			int num;
			int3 @int;
			int num2;
			int num3;
			if (!eventData.TryDeserializeTo<int, int3, int, int>(out num, out @int, out num2, out num3))
			{
				return;
			}
			if (num3 > 0)
			{
				MonkeAgent.IncrementRPCCall(info, "DeserializeStartChunk");
			}
			if (!VoxelManager.IsValidClientRPC(info, (num3 > 0) ? VoxelManager.RPC.StartChunk : VoxelManager.RPC.StartEmptyChunk))
			{
				return;
			}
			VoxelManager.OnStartChunkReceived(num, @int, num2, num3);
		}

		private static void SendContinueChunk(NetPlayer player, int hash, int size, byte[] data)
		{
			if (data.Length > 1000)
			{
				Debug.LogError(string.Format("Attempted to send ContinueChunk() with too many bytes ({0})", data.Length));
				return;
			}
			object[] array = new object[] { hash, size, data };
			RoomSystem.SendEvent(104, array, in player, true);
		}

		private static void DeserializeContinueChunk(object[] eventData, PhotonMessageInfoWrapped info)
		{
			MonkeAgent.IncrementRPCCall(info, "DeserializeContinueChunk");
			if (!VoxelManager.IsValidClientRPC(info, VoxelManager.RPC.ContinueChunk))
			{
				return;
			}
			int num;
			int num2;
			byte[] array;
			if (!eventData.TryDeserializeTo<int, int, byte[]>(out num, out num2, out array))
			{
				return;
			}
			if (num2 < 1 || num2 > 1000 || num2 > array.Length)
			{
				return;
			}
			VoxelManager.OnChunkPacketReceived(num, num2, array);
		}

		private static void SendSetDensity(NetPlayer player, int worldId, global::UnityEngine.BoundsInt bounds, byte[] data)
		{
			if (data.Length > 1000)
			{
				Debug.LogError(string.Format("Attempted to send SetDensity() with too many bytes ({0})", data.Length));
				return;
			}
			object[] array = new object[] { worldId, bounds, data };
			RoomSystem.SendEvent(105, array, in player, true);
			VoxelManager.EnqueueTransferLog(data.Length);
		}

		private static void DeserializeSetDensity(object[] eventData, PhotonMessageInfoWrapped info)
		{
			MonkeAgent.IncrementRPCCall(info, "DeserializeSetDensity");
			if (!VoxelManager.IsValidClientRPC(info, VoxelManager.RPC.SetDensity))
			{
				return;
			}
			int num;
			global::UnityEngine.BoundsInt boundsInt;
			byte[] array;
			if (!eventData.TryDeserializeTo<int, global::UnityEngine.BoundsInt, byte[]>(out num, out boundsInt, out array))
			{
				return;
			}
			if ((in boundsInt).BoundsMinMaxHasMaxValues())
			{
				return;
			}
			if (array.Length > 1000)
			{
				return;
			}
			VoxelManager.OnSetDensityReceived(num, boundsInt, array);
		}

		private static void SendMineCommand(NetPlayer player, Span<VoxelManager.VoxelMineOperation> ops)
		{
			object[] array = new object[] { ops.ToArray() };
			RoomSystem.SendEvent(106, array, in player, true);
		}

		private static void DeserializeMineCommand(object[] eventData, PhotonMessageInfoWrapped info)
		{
			MonkeAgent.IncrementRPCCall(info, "DeserializeMineCommand");
			if (!VoxelManager.IsValidClientRPC(info, VoxelManager.RPC.MineCommand))
			{
				return;
			}
			VoxelManager.VoxelMineOperation[] array;
			if (!eventData.TryDeserializeTo<VoxelManager.VoxelMineOperation[]>(out array))
			{
				return;
			}
			if (array.Length > 20)
			{
				return;
			}
			foreach (VoxelManager.VoxelMineOperation voxelMineOperation in array)
			{
				if (VoxelManager._worlds.ContainsKey(voxelMineOperation.worldId) && voxelMineOperation.IsValid())
				{
					VoxelManager.OnMineCommandReceived(voxelMineOperation);
				}
			}
		}

		private void TestHitPoint()
		{
			VoxelManager.<TestHitPoint>g__Test|103_0(new float[] { 1f, 10f, 100f, 1000f, 10000f, 25000f });
		}

		[CompilerGenerated]
		internal static void <TestHitPoint>g__Test|103_0(float[] magnitudes)
		{
			VoxelWorld voxelWorld = Object.FindAnyObjectByType<VoxelWorld>();
			if (voxelWorld)
			{
				Debug.Log(string.Format("Testing HitPoint with world {0}", voxelWorld), voxelWorld);
				foreach (float num in magnitudes)
				{
					float num2 = 0f;
					for (int j = 0; j < 100; j++)
					{
						Vector3 vector = new Vector3(global::UnityEngine.Random.Range(-num, num), global::UnityEngine.Random.Range(-num, num), global::UnityEngine.Random.Range(-num, num));
						Vector3 localPosition = voxelWorld.GetLocalPosition(vector);
						VoxelManager.VoxelMineOperation voxelMineOperation = new VoxelManager.VoxelMineOperation(voxelWorld, vector, Vector3.one, localPosition, default(VoxelAction));
						Vector3 worldPosition = voxelWorld.GetWorldPosition(voxelMineOperation.localHitPoint);
						num2 = Mathf.Max(num2, (vector - worldPosition).magnitude);
					}
					Debug.Log(string.Format("[HPTest] Magnitude: {0} Max diff: {1}", num, num2));
				}
				return;
			}
			Debug.LogError("[VOX][HPTest] Can't text HitPoint without at least one VoxelWorld in scene!");
		}

		public const int OP_SCALE = 256;

		private const int MAX_DATA_SIZE = 1000;

		private static VoxelManager _instance;

		private static Dictionary<int, VoxelWorld> _worlds = new Dictionary<int, VoxelWorld>();

		private static StaticArrayBag<byte> _byteArrayBag = new StaticArrayBag<byte>();

		private static StaticArrayBag<int> _intArrayBag = new StaticArrayBag<int>();

		private NetPlayer _owner;

		private static Dictionary<int, VoxelManager.StateInitQueue> _initQueues = new Dictionary<int, VoxelManager.StateInitQueue>();

		private static VoxelManager.StateInitQueue _localInitQueue = new VoxelManager.StateInitQueue();

		private static byte[] _packetData = new byte[1000];

		private static bool _processInitQueus;

		[TupleElementNames(new string[] { "time", "bytes" })]
		private static Queue<ValueTuple<float, int>> _sendHistory = new Queue<ValueTuple<float, int>>();

		private static int _sendRate;

		private const int MAX_DATA_RATE = 10000;

		private static Dictionary<int, List<VoxelManager.VoxelMineOperation>> _mineOpQueues = new Dictionary<int, List<VoxelManager.VoxelMineOperation>>();

		private const int _maxMineCommandLength = 20;

		private static float _mineCommandInterval = 0.1f;

		private static float _nextMineCommandTime;

		private static bool _mineCommandsQueued;

		[TupleElementNames(new string[] { "player", "op" })]
		private static List<ValueTuple<NetPlayer, VoxelManager.VoxelMineOperation>> _localOperationQueue = new List<ValueTuple<NetPlayer, VoxelManager.VoxelMineOperation>>();

		private static float _localOpInterval = 0.1f;

		private static float _nextLocalOpTime;

		private const float LOW_MEMORY_LOG_COOLDOWN = 60f;

		private static float _nextLowMemoryLogTime;

		private static VoxelManager.VoxelMineOperation[] _mineOpArray;

		private static Dictionary<int, CallLimiter[]> _spamChecks = new Dictionary<int, CallLimiter[]>();

		public class StateInitQueue
		{
			public bool IsEmpty
			{
				get
				{
					return this.currentChunk == null && this.chunks.Count == 0 && this.mineOps.Count == 0 && this.operations.Count == 0;
				}
			}

			public StateInitQueue()
			{
			}

			public StateInitQueue(NetPlayer player)
			{
				this.player = player;
			}

			public int GetChunkIndex(int hash)
			{
				for (int i = 0; i < this.chunks.Count; i++)
				{
					if (this.chunks[i].hash == hash)
					{
						return i;
					}
				}
				return -1;
			}

			public VoxelManager.ChunkInitState GetChunkState(int hash)
			{
				foreach (VoxelManager.ChunkInitState chunkInitState in this.chunks)
				{
					if (chunkInitState.hash == hash)
					{
						return chunkInitState;
					}
				}
				return null;
			}

			public NetPlayer player;

			public List<VoxelManager.ChunkInitState> chunks = new List<VoxelManager.ChunkInitState>();

			public List<VoxelManager.VoxelMineOperation> mineOps = new List<VoxelManager.VoxelMineOperation>();

			public List<VoxelManager.VoxelOperationResult> operations = new List<VoxelManager.VoxelOperationResult>();

			public VoxelManager.ChunkInitState currentChunk;
		}

		public struct VoxelOperationResult
		{
			public int worldId;

			public global::UnityEngine.BoundsInt bounds;

			public byte[] data;
		}

		public struct VoxelMineOperation
		{
			public Vector3 localHitPoint
			{
				get
				{
					return this.op.origin / 256 + this._hitOffset;
				}
				set
				{
					this._hitOffset = (half3)(value - this.op.origin / 256);
				}
			}

			public Vector3 hitNormal
			{
				get
				{
					return new Vector3((float)this._normX / 255f * 2f - 1f, (float)this._normY / 255f * 2f - 1f, (float)this._normZ / 255f * 2f - 1f);
				}
				set
				{
					ValueTuple<byte, byte, byte> valueTuple = VoxelManager.VoxelMineOperation.NormalToBytes(value);
					this._normX = valueTuple.Item1;
					this._normY = valueTuple.Item2;
					this._normZ = valueTuple.Item3;
				}
			}

			public VoxelMineOperation(VoxelWorld world, Vector3 hitPoint, Vector3 hitNormal, Vector3 origin, VoxelAction action)
			{
				this.worldId = world.Id;
				this.op = new VoxelOperation(origin, action);
				this._hitOffset = (half3)(world.GetLocalPosition(hitPoint) - this.op.origin / 256);
				ValueTuple<byte, byte, byte> valueTuple = VoxelManager.VoxelMineOperation.NormalToBytes(hitNormal);
				this._normX = valueTuple.Item1;
				this._normY = valueTuple.Item2;
				this._normZ = valueTuple.Item3;
				if (math.length(this._hitOffset) >= 5f)
				{
					Debug.LogError(string.Format("[VOX] {0}-{1}={2} [{3:F4}]", new object[]
					{
						hitPoint,
						world.GetWorldPosition(this.localHitPoint),
						hitPoint - world.GetWorldPosition(this.localHitPoint),
						(hitPoint - world.GetWorldPosition(this.localHitPoint)).magnitude
					}));
				}
				Debug.Log(string.Format("[VOX] {0}-{1}={2} [{3:F4}]", new object[]
				{
					hitPoint,
					world.GetWorldPosition(this.localHitPoint),
					hitPoint - world.GetWorldPosition(this.localHitPoint),
					(hitPoint - world.GetWorldPosition(this.localHitPoint)).magnitude
				}));
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			[return: TupleElementNames(new string[] { "x", "y", "z" })]
			private static ValueTuple<byte, byte, byte> NormalToBytes(Vector3 hitNormal)
			{
				return new ValueTuple<byte, byte, byte>((byte)((hitNormal.x * 0.5f + 0.5f) * 255f), (byte)((hitNormal.y * 0.5f + 0.5f) * 255f), (byte)((hitNormal.z * 0.5f + 0.5f) * 255f));
			}

			public override string ToString()
			{
				return string.Join(", ", new object[] { this.worldId, this.localHitPoint, this.hitNormal, this.op });
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			public bool IsValid()
			{
				Vector3 localHitPoint = this.localHitPoint;
				float num = 10000f;
				return (in localHitPoint).IsValid(in num) && this.hitNormal.sqrMagnitude >= 0.5f && this.op.IsValid();
			}

			public int worldId;

			private half3 _hitOffset;

			private byte _normX;

			private byte _normY;

			private byte _normZ;

			public VoxelOperation op;
		}

		public class ChunkInitState
		{
			public int worldId;

			public int3 chunkId;

			public int hash;

			public byte[] serializedChunkState;

			public int numSerializedBytes;

			public int totalSerializedBytes;
		}

		public enum RPC
		{
			WorldRequest,
			OperationRequest,
			MineRequest,
			StartChunk,
			StartEmptyChunk,
			ContinueChunk,
			SetDensity,
			MineCommand,
			Count
		}
	}
}
