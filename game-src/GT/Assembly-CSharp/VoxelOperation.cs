using System;
using Unity.Mathematics;
using UnityEngine;

public struct VoxelOperation
{
	public VoxelOperation(Vector3 origin, VoxelAction action)
	{
		this.origin = (int3)(origin * 256f);
		this.operationType = action.operation;
		this.radius = (short)(action.radius * 256f);
		this.strength = (short)(action.strength * 256f);
		this.material = action.material;
	}

	public bool IsValid()
	{
		return this.radius > 0 && this.strength > 0 && (this.operationType == OperationType.Add || this.operationType == OperationType.Subtract);
	}

	public override string ToString()
	{
		return string.Join(", ", new object[] { this.origin, this.operationType, this.radius, this.strength, this.material });
	}

	public int3 origin;

	public OperationType operationType;

	public short radius;

	public short strength;

	public byte material;
}
