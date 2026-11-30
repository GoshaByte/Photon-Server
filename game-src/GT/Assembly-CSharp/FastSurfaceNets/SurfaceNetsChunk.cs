using System;
using Cysharp.Threading.Tasks;
using GorillaExtensions;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Voxels;

namespace FastSurfaceNets
{
	[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
	public class SurfaceNetsChunk : MonoBehaviour
	{
		private void Awake()
		{
			if (this.autoGenerate)
			{
				this.BuildChunk();
			}
		}

		private void OnDestroy()
		{
			if (this.sdf.IsCreated)
			{
				this.sdf.Dispose();
				this.sdf = default(NativeArray<byte>);
			}
		}

		public async void BuildChunk()
		{
			this.chunkPosition = this.Id * 32;
			this.shape = new int3(34);
			int num = this.shape.x * this.shape.y * this.shape.z;
			if (this.sdf.IsCreated)
			{
				this.sdf.Dispose();
				this.sdf = default(NativeArray<byte>);
			}
			this.sdf = new NativeArray<byte>(num, Allocator.Persistent, NativeArrayOptions.ClearMemory);
			this.FillChunk();
			SurfaceNetsBuffer buffer = new SurfaceNetsBuffer(32768, 65536, num, Allocator.TempJob);
			this.min = new int3(0);
			this.max = this.shape - 1;
			JobHandle handle = SurfaceNets.Generate(this.sdf, this.shape, this.min, this.max, buffer, default(JobHandle));
			while (!handle.IsCompleted)
			{
				await UniTask.Yield();
			}
			handle.Complete();
			Debug.Log(string.Format("{0} generated {1} vertices, {2} normals, {3}({4}) triangles.", new object[]
			{
				base.name,
				buffer.Vertices.Length,
				buffer.Normals.Length,
				buffer.Triangles.Length / 3,
				buffer.Triangles.Length
			}), this);
			if (buffer.Triangles.Length != 0)
			{
				if (this.parameters.customNormals)
				{
					MeshUtilities.MeshData meshData = MeshUtilities.SplitByAngle(buffer.Vertices.AsArray(), buffer.Triangles.AsArray(), this.parameters.normalThreshold, this.parameters.areaWeightedNormals, Allocator.TempJob);
					ref NativeList<float3> ptr = ref buffer.Vertices;
					NativeList<float3> nativeList = meshData.Vertices;
					NativeList<float3> nativeList2 = buffer.Vertices;
					ptr = nativeList;
					meshData.Vertices = nativeList2;
					ptr = ref buffer.Normals;
					nativeList2 = meshData.Normals;
					nativeList = buffer.Normals;
					ptr = nativeList2;
					meshData.Normals = nativeList;
					ref NativeList<int> ptr2 = ref buffer.Triangles;
					NativeList<int> triangles = meshData.Triangles;
					NativeList<int> triangles2 = buffer.Triangles;
					ptr2 = triangles;
					meshData.Triangles = triangles2;
					meshData.Dispose();
				}
				this.mesh = new Mesh
				{
					indexFormat = ((buffer.Vertices.Length > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16)
				};
				this.mesh.SetVertices<float3>(buffer.Vertices.AsArray());
				this.mesh.SetTriangles(buffer.Triangles.AsArray().ToArray(), 0, false);
				if (this.parameters.recalculateNormals)
				{
					this.mesh.RecalculateNormals();
				}
				else
				{
					this.mesh.SetNormals<float3>(buffer.Normals.AsArray());
				}
				this.mesh.RecalculateBounds();
				buffer.Dispose();
				base.GetComponent<MeshFilter>().sharedMesh = this.mesh;
				base.gameObject.GetOrAddComponent<MeshCollider>().sharedMesh = this.mesh;
			}
		}

		private void FillChunk()
		{
			if (this.parameters.generateShape)
			{
				int x = this.shape.x;
				int num = this.shape.x * this.shape.y;
				int3 @int = this.parameters.shapeMin - this.chunkPosition + this.min;
				int3 int2 = this.parameters.shapeMax - this.chunkPosition + this.min;
				for (int i = 0; i < this.shape.z; i++)
				{
					for (int j = 0; j < this.shape.y; j++)
					{
						int num2 = i * num + j * x;
						for (int k = 0; k < this.shape.x; k++)
						{
							float num3;
							if (this.parameters.generateShape)
							{
								num3 = ((k >= @int.x && k <= int2.x && j >= @int.y && j <= int2.y && i >= @int.z && i <= int2.z) ? 1f : (-1f));
							}
							else
							{
								float3 @float = (this.chunkPosition + new int3(k, j, i)).ToFloat3();
								num3 = noise.snoise(@float * this.parameters.noiseScale) - @float.y / this.parameters.heightScale;
							}
							this.sdf[num2 + k] = num3.ToByte();
						}
					}
				}
				return;
			}
			new FillChunkJob
			{
				sdf = this.sdf,
				shape = this.shape,
				chunkPosition = this.chunkPosition,
				shapeMin = this.parameters.shapeMin,
				shapeMax = this.parameters.shapeMax,
				noiseScale = this.parameters.noiseScale,
				heightScale = this.parameters.heightScale,
				min = this.min,
				max = this.max,
				strideY = this.shape.x,
				strideZ = this.shape.x * this.shape.y
			}.Schedule(this.shape.x * this.shape.y * this.shape.z, 64, default(JobHandle)).Complete();
		}

		private void OnDrawGizmosSelected()
		{
			if (!this.mesh || this.mesh.vertexCount < 3)
			{
				return;
			}
			Gizmos.color = Color.green;
			int vertexCount = this.mesh.vertexCount;
			Vector3[] vertices = this.mesh.vertices;
			Vector3[] normals = this.mesh.normals;
			for (int i = 0; i < vertexCount; i++)
			{
				Gizmos.DrawLine(base.transform.position + vertices[i], base.transform.position + vertices[i] + normals[i] * 0.25f);
			}
		}

		public int3 Id;

		public GenerationParameters parameters;

		public const int ChunkSize = 32;

		public bool autoGenerate = true;

		private const int Pad = 1;

		private int3 chunkPosition;

		private NativeArray<byte> sdf;

		private int3 min;

		private int3 max;

		private int3 shape;

		private Mesh mesh;
	}
}
