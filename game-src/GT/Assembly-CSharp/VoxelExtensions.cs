using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Mathematics;
using UnityEngine;
using Voxels;

public static class VoxelExtensions
{
	public static void Mine(this VoxelWorld world, Collision collision, VoxelAction action)
	{
		world.Mine(collision.ToRaycastHit(), action);
	}

	public static void Mine(this VoxelWorld world, RaycastHit hit, VoxelAction action)
	{
		MeshGenerationMode meshGenerationMode = world.MeshGenerationMode;
		if (meshGenerationMode == MeshGenerationMode.MarchingCubes)
		{
			world.Mine_MarchingCubes(hit, action);
			return;
		}
		if (meshGenerationMode != MeshGenerationMode.SurfaceNets)
		{
			throw new ArgumentOutOfRangeException();
		}
		world.Mine_SurfaceNets(hit, action);
	}

	private static void Mine_MarchingCubes(this VoxelWorld world, RaycastHit hit, VoxelAction action)
	{
		action.radius /= world.Scale;
		Vector3 vector = hit.point;
		VoxelExtensions._lastHitPoint = vector;
		int triangleIndex = hit.triangleIndex;
		if (VoxelExtensions._showDebug)
		{
			Debug.DrawLine(Camera.main.transform.position, vector, Color.red, 20f);
		}
		MeshCollider meshCollider = hit.collider as MeshCollider;
		if (meshCollider != null)
		{
			Mesh sharedMesh = meshCollider.sharedMesh;
			if (!sharedMesh)
			{
				Debug.LogError(string.Format("{0} has no mesh!?", meshCollider));
				return;
			}
			if (VoxelExtensions._tris == null)
			{
				VoxelExtensions._tris = new List<int>(65535);
			}
			if (VoxelExtensions._verts == null)
			{
				VoxelExtensions._verts = new List<Vector3>(65535);
			}
			sharedMesh.GetTriangles(VoxelExtensions._tris, 0);
			sharedMesh.GetVertices(VoxelExtensions._verts);
			if (triangleIndex < 0 || triangleIndex >= VoxelExtensions._tris.Count / 3)
			{
				Debug.LogError(string.Format("Invalid triangle index {0} for mesh {1}", triangleIndex, sharedMesh.name));
				return;
			}
			Vector3 vector2 = meshCollider.transform.InverseTransformPoint(vector);
			Vector3 vector3 = VoxelExtensions._verts[VoxelExtensions._tris[triangleIndex * 3]];
			Vector3 vector4 = VoxelExtensions._verts[VoxelExtensions._tris[triangleIndex * 3 + 1]];
			Vector3 vector5 = VoxelExtensions._verts[VoxelExtensions._tris[triangleIndex * 3 + 2]];
			Vector3 vector6 = (((vector2 - vector3).sqrMagnitude < (vector2 - vector4).sqrMagnitude) ? (((vector2 - vector3).sqrMagnitude < (vector2 - vector5).sqrMagnitude) ? vector3 : vector5) : (((vector2 - vector4).sqrMagnitude < (vector2 - vector5).sqrMagnitude) ? vector4 : vector5));
			vector6 = (VoxelExtensions._lastVertex = meshCollider.transform.TransformPoint(vector6));
			if ((hit.point - vector6).sqrMagnitude > world.Scale * 1.6f)
			{
				vector6 = (VoxelExtensions._lastVertex = hit.point);
			}
			if (VoxelExtensions._showDebug)
			{
				Debug.Log(string.Format("Closest vertex to {0}: {1}", vector, vector6));
			}
			if (VoxelExtensions._showDebug)
			{
				Debug.DrawLine(vector, vector6, Color.blue, 20f);
			}
			vector6 = world.GetLocalPosition(vector6);
			vector = vector6.SnapToInt();
			if (VoxelExtensions._cascade && !world.GetDensityAt(vector).IsSolid())
			{
				if (VoxelExtensions._showDebug)
				{
					Debug.Log(string.Format("Hit air at {0}, moving to next voxel", vector));
				}
				if (VoxelExtensions._showDebug)
				{
					Debug.DrawLine(vector, vector + (vector6 - vector).normalized, Color.cyan, 20f);
				}
				vector += (vector6 - vector).normalized;
			}
		}
		VoxelExtensions._lastGridPoint = vector;
		if (VoxelExtensions._showDebug)
		{
			Debug.DrawLine(Camera.main.transform.position, vector, Color.white, 20f);
		}
		int3 @int = vector.RoundToInt();
		if (VoxelExtensions._showDebug)
		{
			Debug.DrawLine(Camera.main.transform.position, @int.ToVector3(), Color.yellow, 20f);
		}
		Vector3Int vector3Int = Vector3Int.one * Mathf.CeilToInt(action.radius);
		Vector3Int vector3Int2 = @int.ToVectorInt() - vector3Int;
		VoxelExtensions._lastBounds = new global::UnityEngine.BoundsInt(vector3Int2, vector3Int * 2);
		VoxelManager.Mine(world, hit.point, hit.normal, vector, action);
	}

	private static void Mine_SurfaceNets(this VoxelWorld world, RaycastHit hit, VoxelAction action)
	{
		action.radius /= world.Scale;
		Vector3 vector = hit.point;
		VoxelExtensions._lastHitPoint = vector;
		if (VoxelExtensions._showDebug)
		{
			Debug.DrawLine(Camera.main.transform.position, vector, Color.red, 20f);
		}
		Vector3 localPosition = world.GetLocalPosition(VoxelExtensions.GetTriangleCenter(hit));
		vector = localPosition.SnapToInt();
		if (VoxelExtensions._cascade && world.GetDensityAt(vector) == 0)
		{
			if (VoxelExtensions._showDebug)
			{
				Debug.Log(string.Format("Hit air at {0}, moving to next voxel", vector));
			}
			int3 closestCardinalNeighbour = vector.ToInt3().GetClosestCardinalNeighbour(localPosition - hit.normal * 0.5f);
			if (VoxelExtensions._showDebug)
			{
				Debug.DrawLine(vector, closestCardinalNeighbour.ToFloat3(), Color.cyan, 20f);
			}
			vector = closestCardinalNeighbour.ToFloat3();
		}
		VoxelExtensions._lastGridPoint = vector;
		if (VoxelExtensions._showDebug)
		{
			Debug.DrawLine(Camera.main.transform.position, vector, Color.white, 20f);
		}
		int3 @int = vector.RoundToInt();
		if (VoxelExtensions._showDebug)
		{
			Debug.DrawLine(Camera.main.transform.position, @int.ToVector3(), Color.yellow, 20f);
		}
		Vector3Int vector3Int = Vector3Int.one * Mathf.CeilToInt(action.radius);
		Vector3Int vector3Int2 = @int.ToVectorInt() - vector3Int;
		VoxelExtensions._lastBounds = new global::UnityEngine.BoundsInt(vector3Int2, vector3Int * 2);
		VoxelManager.Mine(world, hit.point, hit.normal, vector, action);
	}

	private static void AddMined(byte material, int amount)
	{
		if ((int)material < VoxelExtensions._opMined.Length)
		{
			VoxelExtensions._opTotalMined += amount;
			VoxelExtensions._opMined[(int)material] += amount;
		}
	}

	public static int[] PerformLocalMiningOperation(this VoxelWorld world, VoxelManager.VoxelMineOperation mineOp, bool immediate = true)
	{
		VoxelOperation op = mineOp.op;
		Vector3 worldPosition = world.GetWorldPosition(mineOp.localHitPoint);
		Vector3 hitNormal = mineOp.hitNormal;
		VoxelExtensions._lastBounds = world.GetBounds(op.origin, (int)op.radius);
		VoxelExtensions._opMaterialSet = world.MaterialSet;
		VoxelExtensions._op = op;
		VoxelExtensions._opTotalMined = 0;
		VoxelExtensions._opMined = VoxelManager.GetIntArray(world.MaterialSet.Materials.Length);
		OperationType operationType = VoxelExtensions._op.operationType;
		if (operationType != OperationType.Subtract)
		{
			if (operationType != OperationType.Add)
			{
				throw new ArgumentOutOfRangeException();
			}
			world.SetVoxelDataCustom(VoxelExtensions._lastBounds, new Func<int3, ValueTuple<byte, byte>, ValueTuple<byte, byte>>(VoxelExtensions.UnMineAt), immediate);
		}
		else
		{
			world.SetVoxelDataCustom(VoxelExtensions._lastBounds, new Func<int3, ValueTuple<byte, byte>, ValueTuple<byte, byte>>(VoxelExtensions.MineAt), immediate);
			if (VoxelExtensions._opTotalMined > 0)
			{
				VoxelEvents.HandleResourceMined(world, worldPosition, hitNormal, VoxelExtensions._opMined);
			}
		}
		return VoxelExtensions._opMined;
	}

	public static void PerformLocalOperation(this VoxelWorld world, Vector3 localPosition, VoxelAction action, bool immediate = true)
	{
		global::UnityEngine.BoundsInt bounds = world.GetBounds(localPosition, action.radius);
		VoxelExtensions._opAction = action;
		VoxelExtensions._opOrigin = localPosition;
		OperationType operation = VoxelExtensions._opAction.operation;
		if (operation == OperationType.Subtract)
		{
			world.SetVoxelDensityCustom(bounds, new Func<int3, byte, byte>(VoxelExtensions.SubtractAt), immediate);
			return;
		}
		if (operation != OperationType.Add)
		{
			throw new ArgumentOutOfRangeException();
		}
		world.SetVoxelDensityCustom(bounds, new Func<int3, byte, byte>(VoxelExtensions.AddAt), immediate);
	}

	[return: TupleElementNames(new string[] { "density", "material" })]
	private static ValueTuple<byte, byte> MineAt(int3 point, [TupleElementNames(new string[] { "density", "material" })] ValueTuple<byte, byte> data)
	{
		byte item = data.Item1;
		byte item2 = data.Item2;
		int num = (int)VoxelExtensions._op.strength / VoxelExtensions._opMaterialSet.GetHardness(item2);
		int num2 = VoxelExtensions.FastDistance(VoxelExtensions._op.origin, point * 256);
		byte b = ((num2 > (int)VoxelExtensions._op.radius) ? item : ((byte)math.clamp((int)item - num * VoxelExtensions.IntLerp(255, 0, num2, (int)VoxelExtensions._op.radius) / 256, 0, 255)));
		if (VoxelExtensions._showDebug && item != b)
		{
			Debug.Log(string.Format("Hit at {0}->{1}=d{2:F2} with density {3}[{4}] -> {5}[{6}]", new object[]
			{
				VoxelExtensions._op.origin,
				point,
				num2,
				item,
				item.ToFloat(),
				b,
				b.ToFloat()
			}));
		}
		if (item.IsSolid())
		{
			int num3 = (int)((item - b) / 10);
			VoxelExtensions.AddMined(item2, num3);
		}
		return new ValueTuple<byte, byte>(b, item2);
	}

	[return: TupleElementNames(new string[] { "density", "material" })]
	private static ValueTuple<byte, byte> UnMineAt(int3 point, [TupleElementNames(new string[] { "density", "material" })] ValueTuple<byte, byte> data)
	{
		byte item = data.Item1;
		byte b = data.Item2;
		int num = (int)VoxelExtensions._op.strength / VoxelExtensions._opMaterialSet.GetHardness(b);
		int num2 = VoxelExtensions.FastDistance(VoxelExtensions._op.origin, point * 256);
		byte b2 = (((float)num2 > VoxelExtensions._opAction.radius) ? item : ((byte)math.clamp((int)item + num * VoxelExtensions.IntLerp(255, 0, num2, (int)VoxelExtensions._op.radius) / 256, 0, 255)));
		if (item != b2)
		{
			b = VoxelExtensions._opAction.material;
		}
		if (VoxelExtensions._showDebug && item != b2)
		{
			Debug.Log(string.Format("Unmined at {0}->{1}=d{2:F2} with density {3}[{4}] -> {5}[{6}]", new object[]
			{
				VoxelExtensions._op.origin,
				point,
				num2,
				item,
				item.ToFloat(),
				b2,
				b2.ToFloat()
			}));
		}
		if (!item.IsSolid() && b2.IsSolid())
		{
			int num3 = (int)((float)(b2 - item) / 10f);
			VoxelExtensions.AddMined(b, num3);
		}
		return new ValueTuple<byte, byte>(b2, b);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static byte SubtractAt(int3 point, byte density)
	{
		float num = math.distance(VoxelExtensions._opOrigin, point);
		if (num <= VoxelExtensions._opAction.radius)
		{
			return (byte)math.clamp((float)density - VoxelExtensions._opAction.strength * math.lerp(255f, 0f, num / VoxelExtensions._opAction.radius), 0f, 255f);
		}
		return density;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static byte AddAt(int3 point, byte density)
	{
		float num = math.distance(VoxelExtensions._opOrigin, point);
		if (num <= VoxelExtensions._opAction.radius)
		{
			return (byte)math.clamp((float)density + VoxelExtensions._opAction.strength * math.lerp(255f, 0f, num / VoxelExtensions._opAction.radius), 0f, 255f);
		}
		return density;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	[return: TupleElementNames(new string[] { "density", "materialID" })]
	private static ValueTuple<byte, byte> SetVoxelAt(int3 point, [TupleElementNames(new string[] { "density", "materialId" })] ValueTuple<byte, byte> data)
	{
		return new ValueTuple<byte, byte>(VoxelExtensions._opDensity, VoxelExtensions._opMaterialId);
	}

	public static void PerformAction(this VoxelWorld world, Vector3 position, VoxelAction action)
	{
		VoxelManager.PerformOperation(world, position, action);
	}

	public static void Dig(this VoxelWorld world, Vector3 position, float radius, float strength)
	{
		VoxelManager.PerformOperation(world, position, new VoxelAction(OperationType.Subtract, radius, strength, 0));
	}

	public static void Add(this VoxelWorld world, Vector3 position, float radius, float strength)
	{
		VoxelManager.PerformOperation(world, position, new VoxelAction(OperationType.Add, radius, strength, 0));
	}

	public static void SetVoxel(this VoxelWorld world, int x, int y, int z, byte density, byte materialId)
	{
		VoxelExtensions.<>c__DisplayClass32_0 CS$<>8__locals1 = new VoxelExtensions.<>c__DisplayClass32_0();
		CS$<>8__locals1.density = density;
		CS$<>8__locals1.materialId = materialId;
		Vector3Int vector3Int = new Vector3Int(x, y, z);
		global::UnityEngine.BoundsInt boundsInt = new global::UnityEngine.BoundsInt(vector3Int, Vector3Int.zero);
		world.SetVoxelDataCustom(boundsInt, new Func<int3, ValueTuple<byte, byte>, ValueTuple<byte, byte>>(CS$<>8__locals1.<SetVoxel>g__SetVoxelAt|0), true);
	}

	public static void SetVoxels(this VoxelWorld world, global::UnityEngine.BoundsInt worldBounds, byte density, byte materialId, bool immediate = true)
	{
		VoxelExtensions._opDensity = density;
		VoxelExtensions._opMaterialId = materialId;
		world.SetVoxelDataCustom(worldBounds, new Func<int3, ValueTuple<byte, byte>, ValueTuple<byte, byte>>(VoxelExtensions.SetVoxelAt), immediate);
	}

	public static void SetVoxels(this VoxelWorld world, int3[] voxels, byte density, byte materialId, bool immediate = true)
	{
		VoxelExtensions._opDensity = density;
		VoxelExtensions._opMaterialId = materialId;
		world.SetVoxelDataCustom(voxels, new Func<int3, ValueTuple<byte, byte>, ValueTuple<byte, byte>>(VoxelExtensions.SetVoxelAt), immediate);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int GetVoxelCount(this global::UnityEngine.BoundsInt bounds)
	{
		return (bounds.max.x - bounds.min.x + 1) * (bounds.max.y - bounds.min.y + 1) * (bounds.max.z - bounds.min.z + 1);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Contains(this global::UnityEngine.BoundsInt a, global::UnityEngine.BoundsInt b)
	{
		return a.Contains(b.min) && a.Contains(b.max);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static global::UnityEngine.BoundsInt Union(this global::UnityEngine.BoundsInt a, global::UnityEngine.BoundsInt b)
	{
		return new global::UnityEngine.BoundsInt(VectorUtilities.Min(a.min, b.min), VectorUtilities.Max(a.max, b.max));
	}

	public static global::UnityEngine.BoundsInt GetBounds(this VoxelWorld world, int3 point, int radius)
	{
		int3 @int = point / 256;
		int3 int2 = point - @int * 256;
		@int += new int3(VoxelExtensions.<GetBounds>g__Round|38_0(int2.x), VoxelExtensions.<GetBounds>g__Round|38_0(int2.y), VoxelExtensions.<GetBounds>g__Round|38_0(int2.z));
		int num = VoxelExtensions.<GetBounds>g__Ceil|38_1(radius);
		return new global::UnityEngine.BoundsInt((@int - num).ToVectorInt(), new int3(num * 2).ToVectorInt());
	}

	public static global::UnityEngine.BoundsInt GetBounds(this VoxelWorld world, float3 point, float radius)
	{
		int3 voxelForLocalPosition = world.GetVoxelForLocalPosition(point);
		int num = Mathf.CeilToInt(radius);
		return new global::UnityEngine.BoundsInt((voxelForLocalPosition - num).ToVectorInt(), new int3(num * 2).ToVectorInt());
	}

	private static Vector3 GetTriangleCenter(RaycastHit hit)
	{
		ValueTuple<Vector3, Vector3, Vector3> worldTriangle = VoxelExtensions.GetWorldTriangle(hit);
		Vector3 item = worldTriangle.Item1;
		Vector3 item2 = worldTriangle.Item2;
		Vector3 item3 = worldTriangle.Item3;
		return (item + item2 + item3) / 3f;
	}

	[return: TupleElementNames(new string[] { "v1", "v2", "v3" })]
	private static ValueTuple<Vector3, Vector3, Vector3> GetWorldTriangle(RaycastHit hit)
	{
		MeshCollider meshCollider = hit.collider as MeshCollider;
		if (meshCollider == null)
		{
			return new ValueTuple<Vector3, Vector3, Vector3>(Vector3.zero, Vector3.zero, Vector3.zero);
		}
		int triangleIndex = hit.triangleIndex;
		Mesh sharedMesh = meshCollider.sharedMesh;
		if (!sharedMesh)
		{
			Debug.LogError(string.Format("{0} has no mesh!?", meshCollider));
			return default(ValueTuple<Vector3, Vector3, Vector3>);
		}
		if (VoxelExtensions._tris == null)
		{
			VoxelExtensions._tris = new List<int>(65535);
		}
		if (VoxelExtensions._verts == null)
		{
			VoxelExtensions._verts = new List<Vector3>(65535);
		}
		sharedMesh.GetTriangles(VoxelExtensions._tris, 0);
		sharedMesh.GetVertices(VoxelExtensions._verts);
		if (triangleIndex < 0 || triangleIndex >= VoxelExtensions._tris.Count / 3)
		{
			Debug.LogError(string.Format("Invalid triangle index {0} for mesh {1}", triangleIndex, sharedMesh.name));
			return default(ValueTuple<Vector3, Vector3, Vector3>);
		}
		Transform transform = meshCollider.transform;
		Vector3 vector = transform.TransformPoint(VoxelExtensions._verts[VoxelExtensions._tris[triangleIndex * 3]]);
		Vector3 vector2 = transform.TransformPoint(VoxelExtensions._verts[VoxelExtensions._tris[triangleIndex * 3 + 1]]);
		Vector3 vector3 = transform.TransformPoint(VoxelExtensions._verts[VoxelExtensions._tris[triangleIndex * 3 + 2]]);
		return new ValueTuple<Vector3, Vector3, Vector3>(vector, vector2, vector3);
	}

	public static string GetFullPath(this Component component)
	{
		if (!component)
		{
			return "";
		}
		return component.gameObject.GetFullPath() + "/" + component.GetType().Name;
	}

	public static string GetFullPath(this GameObject go)
	{
		if (!go)
		{
			return "";
		}
		string text = go.name;
		Transform transform = go.transform.parent;
		while (transform)
		{
			text = transform.name + "/" + text;
			transform = transform.parent;
		}
		return go.scene.name + "/" + text;
	}

	public static int GenerateHashcodeFromPath(this Component component)
	{
		return component.GetFullPath().GetHashCode();
	}

	public static int GenerateHashcodeFromPath(this GameObject go)
	{
		return go.GetFullPath().GetHashCode();
	}

	public static int FastDistance(int3 a, int3 b)
	{
		int3 @int = math.abs(a - b);
		int num = @int.x;
		int num2 = @int.y;
		int num3 = @int.z;
		if (num < num2)
		{
			int num4 = num2;
			int num5 = num;
			num = num4;
			num2 = num5;
		}
		if (num < num3)
		{
			int num6 = num3;
			int num5 = num;
			num = num6;
			num3 = num5;
		}
		if (num2 < num3)
		{
			int num7 = num3;
			int num5 = num2;
			num2 = num7;
			num3 = num5;
		}
		int num8 = num;
		int num9 = num2;
		int num10 = num3;
		return num8 + (num9 >> 1) + (num10 >> 2);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int IntLerp(int start, int end, int t, int tMax)
	{
		t = t * 256 / tMax;
		t = math.clamp(t, 0, 256);
		return start + (int)((long)t * (long)(end - start) / 256L);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int IntLerp(int start, int end, int t)
	{
		t = math.clamp(t, 0, 256);
		return start + (int)((long)t * (long)(end - start) / 256L);
	}

	[CompilerGenerated]
	internal static int <GetBounds>g__Round|38_0(int value)
	{
		int num = 128;
		if (value < -num)
		{
			return -1;
		}
		if (value <= num)
		{
			return 0;
		}
		return 1;
	}

	[CompilerGenerated]
	internal static int <GetBounds>g__Ceil|38_1(int value)
	{
		int num = value / 256;
		if (value - num * 256 > 0)
		{
			num++;
		}
		return num;
	}

	private static global::UnityEngine.BoundsInt _lastBounds;

	private static Vector3 _lastHitPoint;

	private static Vector3 _lastGridPoint;

	private static Vector3 _lastVertex;

	private static bool _showDebug;

	private static bool _centerOnly;

	private static bool _cascade = true;

	private static List<int> _tris;

	private static List<Vector3> _verts;

	private static VoxelMaterialSet _opMaterialSet;

	private static VoxelOperation _op;

	private static VoxelAction _opAction;

	private static Vector3 _opOrigin;

	private static int _opTotalMined;

	private static int[] _opMined;

	private static byte _opDensity;

	private static byte _opMaterialId;
}
