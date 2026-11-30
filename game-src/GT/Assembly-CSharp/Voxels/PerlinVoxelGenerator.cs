using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Voxels
{
	[Serializable]
	public class PerlinVoxelGenerator : VoxelGenerator
	{
		public override ChunkTask CreateVoxelDataJob(Chunk chunk)
		{
			if (!chunk.Density.IsCreated)
			{
				chunk.Density = new NativeArray<byte>(chunk.VoxelCount, Allocator.Persistent, NativeArrayOptions.ClearMemory);
			}
			if (!chunk.Material.IsCreated)
			{
				chunk.Material = new NativeArray<byte>(chunk.VoxelCount, Allocator.Persistent, NativeArrayOptions.ClearMemory);
			}
			JobHandle jobHandle = new PerlinVoxelGenerator.VoxelDataJob
			{
				chunkPosition = chunk.Id,
				chunkSize = chunk.Size.x,
				dimension = chunk.Dimensions.x,
				noiseScale = this.noiseParameters.NoiseScale,
				groundLevel = this.noiseParameters.GroundLevel,
				heightCompensation = this.noiseParameters.HeightCompensation,
				octaves = this.noiseParameters.Octaves,
				persistence = this.noiseParameters.Persistence,
				heightScale = this.noiseParameters.HeightScale,
				seed = this.Seed,
				voxels = chunk.Density,
				materials = chunk.Material
			}.Schedule(chunk.VoxelCount, 64, default(JobHandle));
			Action action = delegate
			{
				chunk.IsDataGenerated = true;
				chunk.IsMeshGenerated = false;
				chunk.IsDirty = true;
			};
			return new ChunkTask(chunk, jobHandle, action);
		}

		public PerlinVoxelGenerator.NoiseParameters noiseParameters = new PerlinVoxelGenerator.NoiseParameters
		{
			NoiseScale = 0.01f,
			GroundLevel = 0f,
			HeightScale = 0.01f,
			Octaves = 4,
			Persistence = 0.5f
		};

		[Serializable]
		public struct NoiseParameters
		{
			public float NoiseScale;

			public float GroundLevel;

			public float HeightScale;

			public float HeightCompensation;

			public int Octaves;

			public float Persistence;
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
				float3 float2 = new float3((float)this.seed * 1.7f, (float)this.seed * 2.3f, (float)this.seed * 3.1f);
				float3 float3 = @float + float2;
				float num4 = noise.snoise((new float3(@float.x, 0f, @float.z) + float2) * this.noiseScale) + (this.groundLevel - @float.y) / this.heightScale;
				num4 = math.clamp(num4 * this.heightCompensation, -1f, 1f);
				float num5 = this.noiseScale;
				float num6 = 1f;
				for (int i = 0; i < this.octaves; i++)
				{
					num5 *= 2f;
					num6 *= this.persistence;
					num4 += noise.snoise(float3 * num5) * num6;
				}
				if (noise.snoise(float3 * 0.05f) > 0.6f && num4 >= 0f)
				{
					this.materials[index] = 1;
				}
				this.voxels[index] = num4.ToByte();
			}

			public int3 chunkPosition;

			public int chunkSize;

			public int dimension;

			public float noiseScale;

			public float groundLevel;

			public float heightScale;

			public float heightCompensation;

			public int octaves;

			public float persistence;

			public int seed;

			[WriteOnly]
			public NativeArray<byte> voxels;

			[WriteOnly]
			public NativeArray<byte> materials;
		}
	}
}
