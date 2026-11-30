using System;

[Serializable]
public struct VoxelAction
{
	public VoxelAction(OperationType operation, float radius, float strength, byte material = 0)
	{
		this.operation = operation;
		this.radius = radius;
		this.strength = strength;
		this.material = material;
	}

	public bool IsValid()
	{
		return float.IsFinite(this.radius) && this.radius > 0f && float.IsFinite(this.strength) && this.strength > 0f && (this.operation == OperationType.Add || this.operation == OperationType.Subtract);
	}

	public OperationType operation;

	public float radius;

	public float strength;

	public byte material;
}
