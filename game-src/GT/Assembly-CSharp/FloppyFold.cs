using System;
using GorillaTag;
using GorillaTag.CosmeticSystem;
using Unity.Cinemachine;
using UnityEngine;

[AddComponentMenu("GorillaTag/Cosmetics/Floppy Fold")]
public class FloppyFold : MonoBehaviour, ISpawnable
{
	public bool IsSpawned { get; set; }

	public ECosmeticSelectSide CosmeticSelectedSide { get; set; }

	private void Start()
	{
		Vector3 vector = FloppyFold.AxisVector(this.LocalRotationAxis);
		this.angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(this.LocalCenterOfMass, vector), Vector3.ProjectOnPlane(base.transform.localRotation * this.LocalCenterOfMass, vector), vector);
		this.Reanchor();
	}

	public void OnSpawn(VRRig rig)
	{
		this.rigRoot = ((rig != null) ? rig.transform : null);
		this.Reanchor();
	}

	public void OnDespawn()
	{
		this.rigRoot = null;
	}

	private void Reanchor()
	{
		this.velocity = Vector3.zero;
		this.lastWorldPosition = base.transform.TransformPoint(this.LocalCenterOfMass);
		this.RememberInRigSpace();
	}

	private void RememberInRigSpace()
	{
		if (this.rigRoot == null)
		{
			return;
		}
		this.lastRigLocalPosition = this.rigRoot.InverseTransformPoint(this.lastWorldPosition);
		this.lastRigLocalVelocity = this.rigRoot.InverseTransformVector(this.velocity);
	}

	private void Update()
	{
		float deltaTime = Time.deltaTime;
		if (deltaTime <= 0f)
		{
			return;
		}
		if (this.IgnorePlayerMovement && this.rigRoot != null)
		{
			this.lastWorldPosition = this.rigRoot.TransformPoint(this.lastRigLocalPosition);
			this.velocity = this.rigRoot.TransformVector(this.lastRigLocalVelocity);
		}
		Vector3 vector = FloppyFold.AxisVector(this.LocalRotationAxis);
		Vector3 normalized = base.transform.parent.TransformDirection(vector).normalized;
		Vector3 position = base.transform.position;
		Vector3 vector2 = (base.transform.TransformPoint(this.LocalCenterOfMass) - position).ProjectOntoPlane(normalized);
		if (vector2.sqrMagnitude <= Mathf.Epsilon)
		{
			return;
		}
		Vector3 vector3 = (this.lastWorldPosition + this.velocity * deltaTime - position).ProjectOntoPlane(normalized);
		float num = Vector3.SignedAngle(vector2, vector3, normalized);
		num *= Mathf.Exp(-this.drag * deltaTime);
		num = Mathf.MoveTowards(num, 0f, this.localFriction * deltaTime * deltaTime);
		num += 57.29578f * Vector3.Dot(Vector3.Cross(vector2, Vector3.down * this.gravity), normalized) / vector2.sqrMagnitude * deltaTime * deltaTime;
		this.angle += num;
		if (this.angle > this.freeMaxAngle)
		{
			this.angle -= (this.angle - this.freeMaxAngle) * this.springStrength * deltaTime * deltaTime;
		}
		else if (this.angle < this.freeMinAngle)
		{
			this.angle += (this.freeMinAngle - this.angle) * this.springStrength * deltaTime * deltaTime;
		}
		this.angle = Mathf.Clamp(this.angle, this.minAngle, this.maxAngle);
		base.transform.localRotation = Quaternion.AngleAxis(this.angle, vector);
		Vector3 vector4 = base.transform.TransformPoint(this.LocalCenterOfMass);
		this.velocity = (vector4 - this.lastWorldPosition) / deltaTime;
		this.lastWorldPosition = vector4;
		this.RememberInRigSpace();
	}

	private static Vector3 AxisVector(FloppyFold.Axis axis)
	{
		if (axis == FloppyFold.Axis.X)
		{
			return Vector3.right;
		}
		if (axis != FloppyFold.Axis.Y)
		{
			return Vector3.forward;
		}
		return Vector3.up;
	}

	[SerializeField]
	private FloppyFold.Axis LocalRotationAxis;

	[SerializeField]
	private Vector3 LocalCenterOfMass = Vector3.forward;

	[SerializeField]
	private float minAngle = -45f;

	[SerializeField]
	private float maxAngle = 45f;

	[SerializeField]
	private float freeMinAngle = -30f;

	[SerializeField]
	private float freeMaxAngle = 30f;

	[SerializeField]
	private float springStrength = 400f;

	[SerializeField]
	private float drag;

	[SerializeField]
	private float gravity;

	[SerializeField]
	private float localFriction;

	[SerializeField]
	private bool IgnorePlayerMovement;

	private Transform rigRoot;

	private float angle;

	private Vector3 lastWorldPosition;

	private Vector3 velocity;

	private Vector3 lastRigLocalPosition;

	private Vector3 lastRigLocalVelocity;

	public enum Axis
	{
		X,
		Y,
		Z
	}
}
