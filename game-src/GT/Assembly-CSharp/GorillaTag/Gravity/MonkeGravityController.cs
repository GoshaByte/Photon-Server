using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using GorillaExtensions;
using GT_CustomMapSupportRuntime;
using UnityEngine;

namespace GorillaTag.Gravity
{
	public class MonkeGravityController : MonoBehaviour, ICallbackUnique, ICallBack
	{
		public Collider ActivatorCollider
		{
			get
			{
				return this.m_activatorCollider;
			}
		}

		public Rigidbody TargetRigidBody
		{
			get
			{
				return this.m_targetRigidBody;
			}
		}

		public Transform TargetTransform
		{
			get
			{
				return this.m_targetTransform;
			}
		}

		public virtual float Scale
		{
			get
			{
				return this.TargetTransform.localScale.x;
			}
		}

		protected bool InstantRotation
		{
			get
			{
				return this.m_instantRotation;
			}
		}

		protected bool OverrideForceMode
		{
			get
			{
				return this.m_overrideForceMode;
			}
		}

		public RotationDirection PreferredRotationDirection
		{
			get
			{
				return this.m_preferredRotationDirection;
			}
			set
			{
				this.m_preferredRotationDirection = value;
			}
		}

		public bool Register
		{
			get
			{
				return this.m_register;
			}
		}

		public Vector3 GravityUp { get; private set; } = Vector3.up;

		public Vector3 GravityDown { get; private set; } = Vector3.down;

		public float GravityMultiplier { get; set; } = 1f;

		public Vector3 PersonalGravityDirection { get; set; } = Vector3.up;

		public void SetPersonalGravityDirection(Vector3 direction)
		{
			this.PersonalGravityDirection = direction.normalized;
		}

		public void SetPersonalGravityDirection(Transform reference)
		{
			this.PersonalGravityDirection = reference.up;
		}

		public int GravityZonesCount
		{
			get
			{
				return this.m_gravityZones.Count;
			}
		}

		public bool GlobalGravityIntent
		{
			get
			{
				return this.m_globalGravityIntent;
			}
			set
			{
				this.m_globalGravityIntent = value;
			}
		}

		bool ICallbackUnique.Registered { get; set; }

		protected virtual void Awake()
		{
			if (this.m_targetRigidBody.IsNull())
			{
				this.m_targetRigidBody = base.GetComponent<Rigidbody>();
			}
			if (this.m_targetTransform.IsNull())
			{
				this.m_targetTransform = base.transform;
			}
			if (this.m_alwaysInZone.IsNull() && this.m_activatorCollider.IsNull())
			{
				this.m_activatorCollider = base.GetComponentInChildren<Collider>();
				if (this.m_activatorCollider.IsNull())
				{
					return;
				}
			}
			if (this.m_targetRigidBody.IsNull())
			{
				return;
			}
			this.m_register = true;
		}

		protected virtual void OnEnable()
		{
			if (!this.m_register)
			{
				return;
			}
			this.m_globalGravityIntent = this.m_targetRigidBody.useGravity;
			this.m_targetRigidBody.useGravity = false;
			MonkeGravityManager.AddMonkeGravityController(this);
			if (this.m_alwaysInZone != null)
			{
				this.m_alwaysInZone.AddTarget(this);
			}
		}

		protected virtual void OnDisable()
		{
			if (!this.m_register)
			{
				return;
			}
			this.m_targetRigidBody.useGravity = this.m_globalGravityIntent;
			MonkeGravityManager.RemoveMonkeGravityController(this);
			this.ClearAllGravityZones();
		}

		private ValueTuple<Vector3, Vector3, float, bool> ProcessGravityZones(in Vector3 position)
		{
			MonkeGravityController.<>c__DisplayClass61_0 CS$<>8__locals1;
			CS$<>8__locals1.<>4__this = this;
			CS$<>8__locals1.cumulativeVelocity = Vector3.zero;
			CS$<>8__locals1.cumulativeGravityDirection = Vector3.zero;
			CS$<>8__locals1.totalRotationSpeed = 0f;
			CS$<>8__locals1.rotationCount = 0;
			BasicGravityZone basicGravityZone = null;
			float num = float.MaxValue;
			int num2 = int.MinValue;
			int gravityZonesCount = this.GravityZonesCount;
			BasicGravityZone basicGravityZone2 = null;
			for (int i = 0; i < gravityZonesCount; i++)
			{
				BasicGravityZone basicGravityZone3 = this.m_gravityZones[i];
				int authorityLevel = basicGravityZone3.AuthorityLevel;
				if (authorityLevel > num2)
				{
					num2 = authorityLevel;
				}
				if (authorityLevel == this.m_highestAuthorityLevel)
				{
					basicGravityZone2 = basicGravityZone3;
					float sqrMagnitude = (basicGravityZone2.transform.position - position).sqrMagnitude;
					if (sqrMagnitude < num)
					{
						num = sqrMagnitude;
						basicGravityZone = basicGravityZone2;
					}
					GravityZoneRule gravityRule = basicGravityZone2.GravityRule;
					if (gravityRule > GravityZoneRule.Closest && gravityRule == GravityZoneRule.Additive)
					{
						this.<ProcessGravityZones>g___ProcessGravityInfo|61_0(in basicGravityZone2, ref CS$<>8__locals1);
					}
				}
			}
			if (num2 != this.m_highestAuthorityLevel)
			{
				this.m_highestAuthorityLevel = num2;
				return this.ProcessGravityZones(in position);
			}
			if (basicGravityZone2.IsNotNull() && basicGravityZone2.GravityRule == GravityZoneRule.Newest)
			{
				this.<ProcessGravityZones>g___ProcessGravityInfo|61_0(in basicGravityZone2, ref CS$<>8__locals1);
			}
			if (basicGravityZone.IsNotNull() && basicGravityZone.GravityRule == GravityZoneRule.Closest)
			{
				this.<ProcessGravityZones>g___ProcessGravityInfo|61_0(in basicGravityZone, ref CS$<>8__locals1);
			}
			return new ValueTuple<Vector3, Vector3, float, bool>(CS$<>8__locals1.cumulativeVelocity, CS$<>8__locals1.cumulativeGravityDirection, (CS$<>8__locals1.rotationCount > 0) ? (CS$<>8__locals1.totalRotationSpeed / (float)CS$<>8__locals1.rotationCount) : 0f, CS$<>8__locals1.cumulativeGravityDirection != Vector3.zero);
		}

		public virtual void CallBack()
		{
			ValueTuple<Vector3, Vector3, float, bool> valueTuple;
			if (this.m_gravityZones.Count > 0)
			{
				Vector3 worldPoint = this.GetWorldPoint();
				valueTuple = this.ProcessGravityZones(in worldPoint);
				this.GravityDown = valueTuple.Item1.normalized;
				this.GravityUp = -this.GravityDown;
			}
			else
			{
				GravityInfo defaultGravityInfo = MonkeGravityManager.DefaultGravityInfo;
				valueTuple.Item1 = defaultGravityInfo.gravityUpDirection * defaultGravityInfo.gravityStrength;
				valueTuple.Item2 = defaultGravityInfo.rotationDirection;
				valueTuple.Item3 = defaultGravityInfo.rotationSpeed;
				valueTuple.Item4 = defaultGravityInfo.rotate;
				this.GravityUp = defaultGravityInfo.gravityUpDirection;
				this.GravityDown = -this.GravityUp;
			}
			this.ApplyGravityForce(in valueTuple.Item1, ForceMode.Acceleration);
			if ((valueTuple.Item4 || this.m_needsRotationRecovery) && this.m_useRotation && valueTuple.Item2 != Vector3.zero)
			{
				this.ApplyGravityUpRotation(in valueTuple.Item2, valueTuple.Item3 * Time.fixedDeltaTime);
			}
		}

		public Vector3 GetGravityAcceleration()
		{
			Vector3 vector;
			Vector3 vector2;
			if (this.m_gravityZones.Count > 0)
			{
				vector = this.GetWorldPoint();
				vector2 = this.ProcessGravityZones(in vector).Item1;
			}
			else
			{
				GravityInfo defaultGravityInfo = MonkeGravityManager.DefaultGravityInfo;
				vector2 = defaultGravityInfo.gravityUpDirection * defaultGravityInfo.gravityStrength;
			}
			vector2 *= this.GravityMultiplier;
			if (!this.m_overrideForceMode)
			{
				return vector2;
			}
			float num = (this.m_targetRigidBody ? Mathf.Max(this.m_targetRigidBody.mass, 0.0001f) : 1f);
			switch (this.m_forceModeOverride)
			{
			case ForceMode.Force:
				vector = vector2 / num;
				break;
			case ForceMode.Impulse:
				vector = vector2 / (num * Time.fixedDeltaTime);
				break;
			case ForceMode.VelocityChange:
				vector = vector2 / Time.fixedDeltaTime;
				break;
			default:
				vector = vector2;
				break;
			}
			return vector;
		}

		public virtual Vector3 GetWorldPoint()
		{
			return this.m_targetTransform.position;
		}

		public virtual void OnEnteredGravityZone(BasicGravityZone zone)
		{
			if (!this.m_gravityZones.Contains(zone))
			{
				this.m_gravityZones.Add(zone);
			}
			if (this.m_targetRigidBody.useGravity)
			{
				this.m_targetRigidBody.useGravity = false;
			}
			int authorityLevel = zone.AuthorityLevel;
			if (authorityLevel > this.m_highestAuthorityLevel)
			{
				this.m_highestAuthorityLevel = authorityLevel;
			}
		}

		public virtual void OnLeftGravityZone(BasicGravityZone zone)
		{
			this.m_gravityZones.Remove(zone);
			if (this.m_gravityZones.Count < 1)
			{
				this.m_targetRigidBody.useGravity = this.m_globalGravityIntent;
				this.m_needsRotationRecovery = true;
				this.m_highestAuthorityLevel = int.MinValue;
				return;
			}
			int num = int.MinValue;
			foreach (BasicGravityZone basicGravityZone in this.m_gravityZones)
			{
				if (basicGravityZone.AuthorityLevel > num)
				{
					num = basicGravityZone.AuthorityLevel;
				}
			}
			this.m_highestAuthorityLevel = num;
		}

		public void ClearAllGravityZones()
		{
			if (this.m_gravityZones.Count < 1)
			{
				return;
			}
			for (int i = this.m_gravityZones.Count - 1; i > -1; i--)
			{
				BasicGravityZone basicGravityZone = this.m_gravityZones[i];
				basicGravityZone.RemoveTarget(this);
				this.OnLeftGravityZone(basicGravityZone);
			}
		}

		public virtual void ApplyGravityForce(in Vector3 force, ForceMode forceType = ForceMode.Acceleration)
		{
			if (this.m_targetRigidBody.isKinematic)
			{
				return;
			}
			this.m_targetRigidBody.AddForce(force * this.GravityMultiplier, this.m_overrideForceMode ? this.m_forceModeOverride : forceType);
		}

		public void ClearRotationRecovery()
		{
			this.m_needsRotationRecovery = false;
		}

		public virtual void ApplyGravityUpRotation(in Vector3 upDir, float speed)
		{
			Vector3 up = this.m_targetTransform.up;
			Vector3 vector2;
			if (!this.m_instantRotation)
			{
				Vector3 vector = upDir;
				if (vector == up * -1f)
				{
					switch (this.m_preferredRotationDirection)
					{
					case RotationDirection.Forward:
						vector = this.m_targetTransform.forward;
						break;
					case RotationDirection.Backward:
						vector = this.m_targetTransform.forward * -1f;
						break;
					case RotationDirection.Left:
						vector = this.m_targetTransform.right * -1f;
						break;
					case RotationDirection.Right:
						vector = this.m_targetTransform.right;
						break;
					}
				}
				vector2 = Vector3.RotateTowards(up, vector, speed, 0f);
			}
			else
			{
				vector2 = upDir;
			}
			Quaternion quaternion = Quaternion.FromToRotation(up, vector2);
			this.m_targetRigidBody.MoveRotation(quaternion * this.m_targetTransform.rotation);
			if (quaternion == Quaternion.identity)
			{
				this.m_needsRotationRecovery = false;
			}
		}

		public void CopyProperties(MonkeGravityControllerSettings settings, BasicGravityZone alwaysInZone)
		{
			this.m_useRotation = settings.useRotation;
			this.m_instantRotation = settings.instantRotation;
			this.m_overrideForceMode = settings.overrideForceMode;
			this.m_forceModeOverride = settings.forceModeOverride;
			RotationDirection rotationDirection;
			switch (settings.preferredRotationDirection)
			{
			case MonkeGravityControllerSettings.RotationDirection.None:
				rotationDirection = RotationDirection.None;
				break;
			case MonkeGravityControllerSettings.RotationDirection.Forward:
				rotationDirection = RotationDirection.Forward;
				break;
			case MonkeGravityControllerSettings.RotationDirection.Backward:
				rotationDirection = RotationDirection.Backward;
				break;
			case MonkeGravityControllerSettings.RotationDirection.Left:
				rotationDirection = RotationDirection.Left;
				break;
			case MonkeGravityControllerSettings.RotationDirection.Right:
				rotationDirection = RotationDirection.Right;
				break;
			default:
				throw new NotImplementedException();
			}
			this.m_preferredRotationDirection = rotationDirection;
			if (this.m_register)
			{
				MonkeGravityManager.RemoveMonkeGravityController(this);
				this.m_register = false;
			}
			if (settings.activatorCollider != null)
			{
				this.m_activatorCollider = settings.activatorCollider;
			}
			if (settings.targetRigidbody != null)
			{
				this.m_targetRigidBody = settings.targetRigidbody;
			}
			if (settings.targetTransform != null)
			{
				this.m_targetTransform = settings.targetTransform;
			}
			this.m_alwaysInZone = alwaysInZone;
			if (this.m_targetRigidBody.IsNull())
			{
				this.m_targetRigidBody = base.GetComponent<Rigidbody>();
			}
			if (this.m_targetTransform.IsNull())
			{
				this.m_targetTransform = base.transform;
			}
			if (this.m_activatorCollider.IsNull())
			{
				this.m_activatorCollider = base.GetComponent<Collider>();
			}
			if (this.m_activatorCollider.IsNull() && this.m_alwaysInZone == null)
			{
				return;
			}
			if (this.m_targetRigidBody.IsNull())
			{
				return;
			}
			this.m_register = true;
			this.m_globalGravityIntent = this.m_targetRigidBody.useGravity;
			if (base.isActiveAndEnabled)
			{
				MonkeGravityManager.AddMonkeGravityController(this);
				if (this.m_alwaysInZone != null)
				{
					this.m_alwaysInZone.AddTarget(this);
				}
			}
		}

		public void AssignReferencesIfMissing(Rigidbody rb, Collider col, Transform tr)
		{
			if (this.m_register)
			{
				return;
			}
			this.m_targetRigidBody = rb;
			this.m_activatorCollider = col;
			this.m_targetTransform = tr;
			this.m_globalGravityIntent = rb.useGravity;
			this.m_register = true;
		}

		[CompilerGenerated]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private void <ProcessGravityZones>g___ProcessGravityInfo|61_0(in BasicGravityZone gZone, ref MonkeGravityController.<>c__DisplayClass61_0 A_2)
		{
			GravityInfo gravityInfo;
			if (!gZone.GetGravityInfo(this, out gravityInfo))
			{
				return;
			}
			A_2.cumulativeVelocity += gravityInfo.gravityUpDirection * gravityInfo.gravityStrength;
			if (gravityInfo.rotate && gravityInfo.rotationSpeed > 0f)
			{
				int num = A_2.rotationCount + 1;
				A_2.rotationCount = num;
				A_2.totalRotationSpeed += gravityInfo.rotationSpeed;
				A_2.cumulativeGravityDirection += gravityInfo.rotationDirection * Mathf.Max(0.01f, Mathf.Abs(gravityInfo.gravityStrength));
			}
		}

		[SerializeField]
		private Collider m_activatorCollider;

		[SerializeField]
		protected Rigidbody m_targetRigidBody;

		[SerializeField]
		protected Transform m_targetTransform;

		[SerializeField]
		private bool m_instantRotation;

		[SerializeField]
		private bool m_useRotation;

		[SerializeField]
		private bool m_overrideForceMode;

		[SerializeField]
		private ForceMode m_forceModeOverride;

		[SerializeField]
		private BasicGravityZone m_alwaysInZone;

		[Tooltip("The direction we wish to rotate if the target is 180 degrees off.")]
		[SerializeField]
		protected RotationDirection m_preferredRotationDirection = RotationDirection.Right;

		private bool m_register;

		private readonly List<BasicGravityZone> m_gravityZones = new List<BasicGravityZone>(3);

		private bool m_needsRotationRecovery;

		protected bool m_globalGravityIntent;

		private int m_highestAuthorityLevel = int.MinValue;
	}
}
