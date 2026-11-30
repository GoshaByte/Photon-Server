using System;
using GorillaExtensions;
using GorillaLocomotion.Climbing;
using GorillaTag.Gravity;
using UnityEngine;
using UnityEngine.XR;

namespace GorillaLocomotion
{
	public class GTPlayerTransform : MonkeGravityController
	{
		public static float GravityStrength { get; private set; }

		public static Vector3 GravityForce { get; private set; } = Physics.gravity;

		public static Vector3 Up { get; private set; } = Vector3.up;

		public static Vector3 PhysicsUp { get; private set; } = Vector3.up;

		public static Vector3 Down { get; private set; } = Vector3.down;

		public static Vector3 PhysicsDown { get; private set; } = Vector3.down;

		public static Vector3 Forward { get; private set; } = Vector3.forward;

		public static Vector3 Right { get; private set; } = Vector3.right;

		public static Quaternion BodyRotation
		{
			get
			{
				return GTPlayerTransform.k_bodyTransform.rotation;
			}
		}

		public static bool IgnoreGravityRotation { get; set; } = false;

		public static bool IgnoreGravityForce { get; set; } = false;

		public static Vector3 RotationPosOffsetChange
		{
			get
			{
				return GTPlayerTransform.k_rotationPosOffsetChange;
			}
		}

		public static GTPlayerTransform Instance { get; private set; }

		public static void RotateToUp(in Vector3 targetUp)
		{
			if (targetUp == GTPlayerTransform.Up)
			{
				GTPlayerTransform.Instance.ClearRotationRecovery();
				return;
			}
			Vector3 up = GTPlayerTransform.Up;
			GTPlayerTransform.RotateFromToDirection(in up, in targetUp);
		}

		public static void RotateFromToDirection(in Vector3 currentDir, in Vector3 targetDir)
		{
			Quaternion rotation = GTPlayerTransform.k_rigidBody.rotation;
			Quaternion quaternion = Quaternion.FromToRotation(currentDir, targetDir) * rotation;
			GTPlayerTransform.SetRotation(in quaternion, in rotation);
		}

		public static void RotateBy(in Quaternion rotation)
		{
			Quaternion rotation2 = GTPlayerTransform.k_transform.rotation;
			Quaternion quaternion = rotation2 * rotation;
			GTPlayerTransform.SetRotation(in quaternion, in rotation2);
		}

		public static void SetRotation(in Quaternion targetRotation)
		{
			Quaternion rotation = GTPlayerTransform.k_rigidBody.rotation;
			GTPlayerTransform.SetRotation(in targetRotation, in rotation);
		}

		private static void SetRotation(in Quaternion newRotation, in Quaternion currentRotation)
		{
			readonly ref GTPlayer.HandState leftHandRef = ref GTPlayerTransform.k_playerInstance.LeftHandRef;
			readonly ref GTPlayer.HandState rightHandRef = ref GTPlayerTransform.k_playerInstance.RightHandRef;
			Vector3 position = GTPlayerTransform.k_rigidBody.position;
			Quaternion quaternion = newRotation * Quaternion.Inverse(currentRotation);
			Vector3 position2 = GTPlayerTransform.k_bodyTransform.position;
			Vector3 vector = GTPlayerTransform.GetRotatedDifference(in position, in position2, in quaternion);
			bool flag = false;
			bool flag2 = false;
			GorillaHandClimber currentClimber = GTPlayerTransform.k_playerInstance.CurrentClimber;
			if (GTPlayerTransform.k_playerInstance.isClimbing)
			{
				flag = currentClimber.xrNode == XRNode.LeftHand;
				flag2 = currentClimber.xrNode == XRNode.RightHand;
			}
			if (leftHandRef.wasColliding || leftHandRef.wasSliding || flag)
			{
				Vector3 vector2 = (flag ? currentClimber.transform.position : leftHandRef.lastPosition);
				Vector3 rotatedDifference = GTPlayerTransform.GetRotatedDifference(in position, in vector2, in quaternion);
				Vector3 vector3 = Vector3.Normalize(rotatedDifference);
				RaycastHit raycastHit;
				if (!flag)
				{
					Vector3 vector4 = vector3;
					raycastHit = leftHandRef.lastHitInfo;
					if (Vector3.Dot(vector4, raycastHit.normal) > 0f)
					{
						goto IL_0114;
					}
				}
				vector = rotatedDifference;
				Vector3 vector5 = vector;
				raycastHit = leftHandRef.lastHitInfo;
				vector = vector5 - raycastHit.normal * 0.0001f;
			}
			IL_0114:
			if (rightHandRef.wasColliding || rightHandRef.wasSliding || flag2)
			{
				Vector3 vector6 = (flag2 ? currentClimber.transform.position : rightHandRef.lastPosition);
				Vector3 rotatedDifference2 = GTPlayerTransform.GetRotatedDifference(in position, in vector6, in quaternion);
				Vector3 vector7 = Vector3.Normalize(rotatedDifference2);
				RaycastHit raycastHit;
				if (!flag2)
				{
					Vector3 vector8 = vector7;
					raycastHit = rightHandRef.lastHitInfo;
					if (Vector3.Dot(vector8, raycastHit.normal) > 0f)
					{
						goto IL_01A1;
					}
				}
				vector = rotatedDifference2;
				Vector3 vector9 = vector;
				raycastHit = rightHandRef.lastHitInfo;
				vector = vector9 - raycastHit.normal * 0.0001f;
			}
			IL_01A1:
			GTPlayerTransform.k_rotationPosOffsetChange -= vector;
			Vector3 vector10 = position - vector;
			GTPlayerTransform.k_rigidBody.position = vector10;
			GTPlayerTransform.k_rigidBody.rotation = newRotation;
			GTPlayerTransform.k_transform.SetPositionAndRotation(vector10, newRotation);
			GTPlayerTransform.Up = newRotation * Vector3.up;
			GTPlayerTransform.Down = GTPlayerTransform.Up * -1f;
			GTPlayerTransform.Forward = newRotation * Vector3.forward;
			GTPlayerTransform.Right = newRotation * Vector3.right;
		}

		private static Vector3 GetRotatedDifference(in Vector3 pivotPoint, in Vector3 worldPoint, in Quaternion rotation)
		{
			Vector3 vector = worldPoint - pivotPoint;
			return rotation * vector - vector;
		}

		public static void ApplyRotationOverride(in Quaternion rotation, int frameTime)
		{
			GTPlayerTransform.SetRotation(in rotation);
			GTPlayerTransform.k_rotationOverrideFrameTime = frameTime;
		}

		public static void ResetRotationPositionOffset()
		{
			GTPlayerTransform.k_rotationPosOffsetChange = Vector3.zero;
		}

		public static void TeleportFromTo(Transform sourceNode, Transform targetNode, bool keepVelocity, bool centre, in Vector3? offset = null)
		{
			Vector3 position = GTPlayerTransform.k_rigidBody.position;
			Quaternion rotation = GTPlayerTransform.k_rigidBody.rotation;
			Vector3 vector = sourceNode.InverseTransformPoint(position);
			Vector3 vector2 = targetNode.TransformPoint(vector);
			if (offset != null)
			{
				vector2 += offset.Value;
			}
			Quaternion quaternion = sourceNode.InverseTransformRotation(rotation);
			Quaternion quaternion2 = targetNode.TransformRotation(quaternion);
			GTPlayerTransform.TeleportTo(in vector2, in quaternion2, in rotation, keepVelocity, centre);
		}

		public static void TeleportTo(in Vector3 targetPos, in Quaternion targetRot, bool keepVelocity, bool centre)
		{
			Quaternion rotation = GTPlayerTransform.k_rigidBody.rotation;
			GTPlayerTransform.TeleportTo(in targetPos, in targetRot, in rotation, keepVelocity, centre);
		}

		private static void TeleportTo(in Vector3 targetPos, in Quaternion targetRot, in Quaternion currentRot, bool keepVelocity, bool centre)
		{
			Vector3 vector = targetPos;
			if (centre)
			{
				Vector3 position = GTPlayerTransform.k_rigidBody.position;
				Vector3 vector2 = GTPlayerTransform.k_playerInstance.mainCamera.transform.position - position;
				vector -= vector2;
			}
			GTPlayerTransform.k_rigidBody.isKinematic = true;
			GTPlayerTransform.k_rigidBody.position = vector;
			GTPlayerTransform.k_transform.position = vector;
			GTPlayerTransform.SetRotation(in targetRot, in currentRot);
			GTPlayerTransform.k_rigidBody.isKinematic = false;
			if (keepVelocity)
			{
				Vector3 linearVelocity = GTPlayerTransform.k_rigidBody.linearVelocity;
				GTPlayerTransform.k_rigidBody.linearVelocity = targetRot * Quaternion.Inverse(currentRot) * linearVelocity;
			}
			else
			{
				GTPlayerTransform.k_rigidBody.linearVelocity = Vector3.zero;
			}
			GTPlayerTransform.k_playerInstance.TeleportCleanup();
		}

		protected override void Awake()
		{
			base.Awake();
			if (!base.Register)
			{
				Debug.LogError("GTPlayerTransform: failed to load required references", base.gameObject);
			}
			GTPlayerTransform.Instance = this;
			GTPlayerTransform.k_transform = this.m_targetTransform;
			GTPlayerTransform.k_rigidBody = this.m_targetRigidBody;
			GTPlayerTransform.k_bodyTransform = this.m_gtPlayerBodyTransform;
			GTPlayerTransform.k_playerInstance = this.m_gtPlayerInstance;
			GTPlayerTransform.GravityStrength = Physics.gravity.magnitude * -1f;
			GTPlayerTransform.GravityForce = Physics.gravity;
			GTPlayerTransform.Up = GTPlayerTransform.k_transform.up;
			GTPlayerTransform.Forward = GTPlayerTransform.k_transform.forward;
			GTPlayerTransform.Right = GTPlayerTransform.k_transform.right;
			GTPlayerTransform.Down = GTPlayerTransform.Up * -1f;
			this.m_globalGravityIntent = false;
		}

		public override void ApplyGravityUpRotation(in Vector3 upDir, float speed)
		{
			if (GTPlayerTransform.IgnoreGravityRotation || GTPlayerTransform.k_rotationOverrideFrameTime >= Time.frameCount - 1)
			{
				return;
			}
			if (base.InstantRotation)
			{
				GTPlayerTransform.RotateToUp(in upDir);
				return;
			}
			float num = Vector3.Angle(GTPlayerTransform.Up, upDir);
			float num2 = num * 0.017453292f;
			if (num > this.m_smallRotationAngleThreshold)
			{
				GTPlayerTransform.k_useFastRotation = true;
			}
			float num3 = (GTPlayerTransform.k_useFastRotation ? speed : (this.m_smallRotationSpeed * Time.fixedDeltaTime));
			Vector3 vector;
			if (num2 <= num3)
			{
				vector = upDir;
				GTPlayerTransform.k_useFastRotation = false;
			}
			else
			{
				Vector3 vector2 = upDir;
				if (Mathf.Approximately(num, 180f))
				{
					switch (this.m_preferredRotationDirection)
					{
					case RotationDirection.Forward:
						vector2 = GTPlayerTransform.k_bodyTransform.forward;
						break;
					case RotationDirection.Backward:
						vector2 = GTPlayerTransform.k_bodyTransform.forward * -1f;
						break;
					case RotationDirection.Left:
						vector2 = GTPlayerTransform.k_bodyTransform.right * -1f;
						break;
					case RotationDirection.Right:
						vector2 = GTPlayerTransform.k_bodyTransform.right;
						break;
					}
				}
				vector = Vector3.RotateTowards(GTPlayerTransform.Up, vector2, num3, 0f);
			}
			GTPlayerTransform.RotateToUp(in vector);
		}

		public override void ApplyGravityForce(in Vector3 force, ForceMode forceType = ForceMode.Acceleration)
		{
			GTPlayerTransform.GravityForce = force;
			Vector3 vector = GTPlayerTransform.GravityForce;
			GTPlayerTransform.GravityStrength = vector.magnitude * -1f;
			if (GTPlayerTransform.IgnoreGravityForce || GTPlayerTransform.k_playerInstance.isClimbing || GTPlayerTransform.k_playerInstance.GravityOverrideCount > 0)
			{
				return;
			}
			vector = force * GTPlayerTransform.k_playerInstance.scale;
			base.ApplyGravityForce(in vector, forceType);
		}

		public override Vector3 GetWorldPoint()
		{
			return GTPlayerTransform.k_bodyTransform.position;
		}

		public override float Scale
		{
			get
			{
				return VRRig.LocalRig.scaleFactor;
			}
		}

		public override void CallBack()
		{
			if (GTPlayerTransform.IgnoreGravityForce || GTPlayerTransform.k_playerInstance.isClimbing || GTPlayerTransform.k_playerInstance.GravityOverrideCount > 0)
			{
				return;
			}
			base.CallBack();
			GTPlayerTransform.PhysicsUp = base.GravityUp;
			GTPlayerTransform.PhysicsDown = base.GravityDown;
			if (base.GravityZonesCount > 0)
			{
				return;
			}
			if (GTPlayerTransform.Up != GTPlayerTransform.PhysicsUp)
			{
				Vector3 physicsUp = GTPlayerTransform.PhysicsUp;
				this.ApplyGravityUpRotation(in physicsUp, MonkeGravityManager.DefaultGravityInfo.rotationSpeed * Time.fixedDeltaTime);
			}
		}

		private static Vector3 k_rotationPosOffsetChange = Vector3.zero;

		private static Transform k_transform;

		private static Rigidbody k_rigidBody;

		private static Transform k_bodyTransform;

		private static GTPlayer k_playerInstance;

		private static int k_rotationOverrideFrameTime;

		private static bool k_useFastRotation;

		[SerializeField]
		private Transform m_gtPlayerBodyTransform;

		[SerializeField]
		private GTPlayer m_gtPlayerInstance;

		[Header("Slow rotation for small angles")]
		[Tooltip("If rotating less than this distance (degrees), use the slow speed.")]
		[SerializeField]
		private float m_smallRotationAngleThreshold = 45f;

		[Tooltip("Rotation speed (rad/s) used for rotations less than the small-angle threshold.")]
		[SerializeField]
		private float m_smallRotationSpeed = 5f;
	}
}
