using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Voxels
{
	public class SDFVoxelGenerator : VoxelGenerator
	{
		public override ChunkTask CreateVoxelDataJob(Chunk chunk)
		{
			NativeArray<SDFVoxelGenerator.SDFPrimitive> opBuffer = new NativeArray<SDFVoxelGenerator.SDFPrimitive>(this.Primitives, Allocator.TempJob);
			if (!chunk.Density.IsCreated)
			{
				chunk.Density = new NativeArray<byte>(chunk.VoxelCount, Allocator.Persistent, NativeArrayOptions.ClearMemory);
			}
			if (!chunk.Material.IsCreated)
			{
				chunk.Material = new NativeArray<byte>(chunk.VoxelCount, Allocator.Persistent, NativeArrayOptions.ClearMemory);
			}
			JobHandle jobHandle = new SDFVoxelGenerator.VoxelDataJob
			{
				chunkPosition = chunk.Id,
				chunkSize = chunk.Size.x,
				dimension = chunk.Dimensions.x,
				blocky = this.Blocky,
				seed = this.Seed,
				voxels = chunk.Density,
				materials = chunk.Material,
				fill = this.fill,
				operations = opBuffer,
				heightScale = this.NoiseScale,
				noiseScale = this.Frequency,
				octaves = this.Octaves,
				persistence = this.Persistence
			}.Schedule(chunk.VoxelCount, 64, default(JobHandle));
			Action action = delegate
			{
				chunk.IsDataGenerated = true;
				chunk.IsMeshGenerated = false;
				chunk.IsDirty = true;
				opBuffer.Dispose();
			};
			return new ChunkTask(chunk, jobHandle, action);
		}

		public override void DrawGizmos(VoxelWorld world)
		{
			Transform root = world.Root;
			Gizmos.matrix = Matrix4x4.TRS(root.position, root.rotation, root.lossyScale * world.Scale);
			foreach (SDFVoxelGenerator.SDFPrimitive sdfprimitive in this.Primitives)
			{
				Gizmos.color = ((sdfprimitive.Operation == SDFVoxelGenerator.Operation.Add) ? Color.green : Color.red);
				SDFVoxelGenerator.Shape shape = sdfprimitive.Shape;
				if (shape != SDFVoxelGenerator.Shape.Sphere)
				{
					if (shape != SDFVoxelGenerator.Shape.Cube)
					{
						throw new ArgumentOutOfRangeException();
					}
					Gizmos.DrawWireCube(sdfprimitive.Position, sdfprimitive.Size);
					Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, 0.1f);
					Gizmos.DrawCube(sdfprimitive.Position, sdfprimitive.Size);
				}
				else
				{
					Gizmos.DrawWireSphere(sdfprimitive.Position, sdfprimitive.Radius);
				}
			}
		}

		public override global::UnityEngine.BoundsInt GetWorldBounds()
		{
			if (this.Primitives.Length < 1)
			{
				return default(global::UnityEngine.BoundsInt);
			}
			Bounds bounds = this.Primitives[0].GetBounds();
			foreach (SDFVoxelGenerator.SDFPrimitive sdfprimitive in this.Primitives)
			{
				bounds.Encapsulate(sdfprimitive.GetBounds());
			}
			bounds.size += Vector3.one * (2f + math.max(this.NoiseScale * 2f, 0f));
			return new global::UnityEngine.BoundsInt(bounds.min.FloorToVectorInt(), bounds.size.CeilToVectorInt());
		}

		public override void ShiftWorldBounds(Vector3Int worldShift)
		{
			float3 @float = new float3((float)worldShift.x, (float)worldShift.y, (float)worldShift.z);
			for (int i = 0; i < this.Primitives.Length; i++)
			{
				SDFVoxelGenerator.SDFPrimitive[] primitives = this.Primitives;
				int num = i;
				primitives[num].Position = primitives[num].Position + @float;
			}
		}

		public override void InitWorld(VoxelWorld world)
		{
			world.SetWorldBounds(this.GetWorldBounds());
		}

		public void SetPrimitive(global::UnityEngine.BoundsInt worldBounds, byte material = 0)
		{
			Vector3 vector = (worldBounds.min + worldBounds.max) / 2f;
			this.Primitives = new SDFVoxelGenerator.SDFPrimitive[1];
			this.Primitives[0] = new SDFVoxelGenerator.SDFPrimitive
			{
				Operation = SDFVoxelGenerator.Operation.Add,
				Shape = SDFVoxelGenerator.Shape.Cube,
				Position = vector,
				Size = worldBounds.size,
				Material = material
			};
		}

		public byte fill;

		public bool Blocky;

		[Header("Noise")]
		public float NoiseScale;

		public float Frequency = 0.1f;

		public int Octaves = 1;

		public float Persistence = 0.5f;

		public SDFVoxelGenerator.SDFPrimitive[] Primitives;

		public enum Operation
		{
			Add,
			Subtract
		}

		public enum Shape
		{
			Sphere,
			Cube
		}

		[Serializable]
		public struct SDFPrimitive
		{
			private bool ShowRadius
			{
				get
				{
					return this.Shape == SDFVoxelGenerator.Shape.Sphere;
				}
			}

			private bool ShowSize
			{
				get
				{
					return !this.ShowRadius;
				}
			}

			public Bounds GetBounds()
			{
				SDFVoxelGenerator.Shape shape = this.Shape;
				Vector3 vector;
				if (shape != SDFVoxelGenerator.Shape.Sphere)
				{
					if (shape != SDFVoxelGenerator.Shape.Cube)
					{
						vector = Vector3.zero;
					}
					else
					{
						vector = this.Size;
					}
				}
				else
				{
					vector = new Vector3(this.Radius * 2f, this.Radius * 2f, this.Radius * 2f);
				}
				Vector3 vector2 = vector;
				return new Bounds(this.Position, vector2);
			}

			public SDFVoxelGenerator.Operation Operation;

			public SDFVoxelGenerator.Shape Shape;

			public float3 Position;

			public float Radius;

			public float3 Size;

			public byte Material;
		}

		[BurstCompile]
		public struct VoxelDataJob : IJobParallelFor
		{
			public void Execute(int index)
			{
				int num = index % this.dimension;
				int num2 = index / this.dimension % this.dimension;
				int num3 = index / (this.dimension * this.dimension);
				float3 @float = new float3((float)(this.chunkPosition.x * this.chunkSize + num), (float)(this.chunkPosition.y * this.chunkSize + num2), (float)(this.chunkPosition.z * this.chunkSize + num3));
				byte b = this.fill;
				float num4 = -1f;
				float num5 = float.MaxValue;
				float num6 = float.MaxValue;
				byte material = this.fill;
				SDFVoxelGenerator.SDFPrimitive sdfprimitive = default(SDFVoxelGenerator.SDFPrimitive);
				foreach (SDFVoxelGenerator.SDFPrimitive sdfprimitive2 in this.operations)
				{
					float distance = SDFVoxelGenerator.VoxelDataJob.GetDistance(sdfprimitive2, @float);
					if ((sdfprimitive2.Operation != SDFVoxelGenerator.Operation.Subtract || (num5 <= 0f && distance <= 0f)) && (distance <= 0f || distance < num5))
					{
						sdfprimitive = sdfprimitive2;
						num5 = distance;
						if (sdfprimitive2.Operation == SDFVoxelGenerator.Operation.Add)
						{
							num6 = num5;
							material = sdfprimitive2.Material;
						}
					}
				}
				if (num5 < 3.4028235E+38f)
				{
					SDFVoxelGenerator.Operation operation = sdfprimitive.Operation;
					if (operation != SDFVoxelGenerator.Operation.Add)
					{
						if (operation != SDFVoxelGenerator.Operation.Subtract)
						{
							throw new ArgumentOutOfRangeException();
						}
						num4 = num5;
					}
					else
					{
						num4 = -num5;
					}
					if (this.heightScale > 0f)
					{
						float3 float2 = new float3((float)this.seed * 1.7f, (float)this.seed * 2.3f, (float)this.seed * 3.1f);
						float3 float3 = @float + float2;
						float num7 = noise.snoise(float3 * this.noiseScale) * this.heightScale;
						float num8 = this.noiseScale;
						float num9 = 1f;
						for (int i = 0; i < this.octaves; i++)
						{
							num8 *= 2f;
							num9 *= this.persistence;
							num7 += noise.snoise(float3 * num8) * num9 * this.heightScale;
						}
						num4 += num7;
					}
					if (num4 > -1.75f && num6 < 3.4028235E+38f)
					{
						b = material;
					}
				}
				this.materials[index] = b;
				byte b2 = num4.ToByte();
				if (this.blocky)
				{
					b2 = (b2.IsSolid() ? byte.MaxValue : 0);
				}
				this.voxels[index] = b2;
			}

			private static float GetDistance(SDFVoxelGenerator.SDFPrimitive primitive, float3 position)
			{
				SDFVoxelGenerator.Shape shape = primitive.Shape;
				if (shape == SDFVoxelGenerator.Shape.Sphere)
				{
					return math.distance(primitive.Position, position) - primitive.Radius;
				}
				if (shape != SDFVoxelGenerator.Shape.Cube)
				{
					return float.MaxValue;
				}
				float3 @float = primitive.Size * 0.5f;
				float3 float2 = math.abs(position - primitive.Position) - @float;
				float num = math.length(math.max(float2, 0f));
				float num2 = math.min(math.max(float2.x, math.max(float2.y, float2.z)), 0f);
				return num + num2;
			}

			public int3 chunkPosition;

			public int chunkSize;

			public int dimension;

			public bool blocky;

			public float noiseScale;

			public float heightScale;

			public int octaves;

			public float persistence;

			public int seed;

			[WriteOnly]
			public NativeArray<byte> voxels;

			[WriteOnly]
			public NativeArray<byte> materials;

			public byte fill;

			[ReadOnly]
			public NativeArray<SDFVoxelGenerator.SDFPrimitive> operations;
		}
	}
}
