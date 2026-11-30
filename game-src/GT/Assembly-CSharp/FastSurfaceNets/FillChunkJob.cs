using System;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Voxels;

namespace FastSurfaceNets
{
	internal struct FillChunkJob : IJobParallelFor
	{
		public void Execute(int index)
		{
			int num = index / this.strideZ;
			int num2 = index % this.strideZ / this.strideY;
			int num3 = index % this.strideY;
			float3 @float = (this.chunkPosition + new int3(num3, num2, num)).ToFloat3();
			float num4 = noise.snoise(@float * this.noiseScale) - @float.y / this.heightScale;
			this.sdf[index] = num4.ToByte();
		}

		[WriteOnly]
		public NativeArray<byte> sdf;

		[ReadOnly]
		public int3 shape;

		[ReadOnly]
		public int3 chunkPosition;

		[ReadOnly]
		public int3 shapeMin;

		[ReadOnly]
		public int3 shapeMax;

		[ReadOnly]
		public float noiseScale;

		[ReadOnly]
		public float heightScale;

		[ReadOnly]
		public int3 min;

		[ReadOnly]
		public int3 max;

		[ReadOnly]
		public int strideY;

		[ReadOnly]
		public int strideZ;
	}
}
