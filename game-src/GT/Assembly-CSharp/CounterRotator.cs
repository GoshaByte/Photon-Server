using System;
using GorillaLocomotion;
using GorillaTag.Gravity;
using UnityEngine;

public class CounterRotator : MonoBehaviour
{
	private void Start()
	{
		this.startingPosition = this.stabilizedObject.transform.position;
		this.startingRotation = this.stabilizedObject.transform.rotation;
	}

	private void OnDisable()
	{
		this.pendingPlayerMovement = Vector3.zero;
		this.appliedCarryVelocity = Vector3.zero;
		this.targetGravityTilt = Vector3.zero;
		this.smoothedGravityTilt = Vector3.zero;
		this.StopTiltingGravity();
	}

	private void FixedUpdate()
	{
		if (!GTPlayer.hasInstance)
		{
			return;
		}
		if (this.playerMovementMode != CounterRotator.PlayerMovementMode.Velocity && this.appliedCarryVelocity == Vector3.zero)
		{
			return;
		}
		GTPlayer instance = GTPlayer.Instance;
		Vector3 linearVelocity = instance.playerRigidBody.linearVelocity;
		linearVelocity.x = CounterRotator.SubtractTowardsZero(linearVelocity.x, this.appliedCarryVelocity.x);
		linearVelocity.y = CounterRotator.SubtractTowardsZero(linearVelocity.y, this.appliedCarryVelocity.y);
		linearVelocity.z = CounterRotator.SubtractTowardsZero(linearVelocity.z, this.appliedCarryVelocity.z);
		this.appliedCarryVelocity = this.pendingPlayerMovement / Time.fixedDeltaTime;
		this.pendingPlayerMovement = Vector3.zero;
		instance.SetVelocity(linearVelocity + this.appliedCarryVelocity);
	}

	private static float SubtractTowardsZero(float value, float amount)
	{
		if (value > 0f && amount > 0f)
		{
			return Mathf.Max(value - amount, 0f);
		}
		if (value < 0f && amount < 0f)
		{
			return Mathf.Min(value - amount, 0f);
		}
		return value;
	}

	private void LateUpdate()
	{
		object obj = this.playerMovementMode != CounterRotator.PlayerMovementMode.None && GTPlayer.hasInstance;
		Vector3 vector = Vector3.zero;
		object obj2 = obj;
		if (obj2 != null)
		{
			vector = this.stabilizedObject.transform.InverseTransformPoint(GTPlayer.Instance.bodyCollider.transform.position);
		}
		Quaternion quaternion = this.startingRotation * Quaternion.Inverse(this.stabilizedObject.transform.rotation);
		base.transform.rotation = quaternion * base.transform.rotation;
		Vector3 vector2 = this.startingPosition - this.stabilizedObject.transform.position;
		base.transform.position += vector2;
		Vector3 vector3 = Vector3.zero;
		if (obj2 != null)
		{
			vector3 = this.stabilizedObject.transform.TransformPoint(vector) - GTPlayer.Instance.bodyCollider.transform.position;
		}
		if (this.playerMovementMode == CounterRotator.PlayerMovementMode.Velocity)
		{
			this.pendingPlayerMovement += vector3;
		}
		this.UpdateGravityTilt(vector3);
		if (this.gravityCompensator != null)
		{
			this.gravityCompensator.SetGravityDirection(-base.transform.up);
		}
	}

	private void UpdateGravityTilt(Vector3 playerMovement)
	{
		float deltaTime = Time.deltaTime;
		if (deltaTime <= 0f)
		{
			return;
		}
		if (this.playerMovementMode == CounterRotator.PlayerMovementMode.Gravity && playerMovement.sqrMagnitude > 1E-10f)
		{
			this.lastPlayerMovementTime = Time.time;
			this.targetGravityTilt = playerMovement / deltaTime;
		}
		else if (this.playerMovementMode != CounterRotator.PlayerMovementMode.Gravity || Time.time - this.lastPlayerMovementTime > this.gravityReturnDelay)
		{
			this.targetGravityTilt = Vector3.zero;
		}
		float num = ((this.gravitySmoothingTime > 0f) ? (1f - Mathf.Exp(-deltaTime / this.gravitySmoothingTime)) : 1f);
		this.smoothedGravityTilt = Vector3.Lerp(this.smoothedGravityTilt, this.targetGravityTilt, num);
		if (!GTPlayer.hasInstance)
		{
			return;
		}
		if (this.targetGravityTilt == Vector3.zero && this.smoothedGravityTilt.sqrMagnitude < 1E-06f)
		{
			this.smoothedGravityTilt = Vector3.zero;
			this.StopTiltingGravity();
			return;
		}
		Vector3 vector = Vector3.up - this.smoothedGravityTilt * this.gravityTiltPerSpeed;
		if (vector.sqrMagnitude > 1E-06f)
		{
			GTPlayerTransform.Instance.SetPersonalGravityDirection(vector);
			this.isTiltingGravity = true;
		}
	}

	private void StopTiltingGravity()
	{
		if (this.isTiltingGravity && GTPlayer.hasInstance)
		{
			GTPlayerTransform.Instance.SetPersonalGravityDirection(Vector3.up);
		}
		this.isTiltingGravity = false;
	}

	[SerializeField]
	private GameObject stabilizedObject;

	[SerializeField]
	private ChangingBasicGravityZone gravityCompensator;

	[Tooltip("How the stabilized object's correction is passed on to the local player.")]
	[SerializeField]
	private CounterRotator.PlayerMovementMode playerMovementMode = CounterRotator.PlayerMovementMode.Gravity;

	[Header("Gravity mode")]
	[Tooltip("How far gravity tilts per m/s of correction movement. 1 = 45 degrees at 1 m/s.")]
	[SerializeField]
	private float gravityTiltPerSpeed = 0.1f;

	[Tooltip("Time constant for smoothing the gravity tilt, in seconds.")]
	[SerializeField]
	private float gravitySmoothingTime = 0.2f;

	[Tooltip("How long without any correction movement before gravity returns to downwards, in seconds.")]
	[SerializeField]
	private float gravityReturnDelay = 0.5f;

	private Vector3 startingPosition;

	private Quaternion startingRotation;

	private Vector3 pendingPlayerMovement;

	private Vector3 appliedCarryVelocity;

	private Vector3 targetGravityTilt;

	private Vector3 smoothedGravityTilt;

	private float lastPlayerMovementTime = float.NegativeInfinity;

	private bool isTiltingGravity;

	public enum PlayerMovementMode
	{
		None,
		Velocity,
		Gravity
	}
}
