using System;
using System.Collections;
using System.Collections.Generic;
using GorillaLocomotion;
using GT_CustomMapSupportRuntime;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace GorillaTag.Gravity
{
	public class BasicGravityZone : MonoBehaviour, ICallbackUnique, ICallBack
	{
		public GravityZoneRule GravityRule
		{
			get
			{
				return this.m_gravityRule;
			}
		}

		public int AuthorityLevel
		{
			get
			{
				return this.m_authorityLevel;
			}
		}

		protected float RotationSpeed
		{
			get
			{
				return this.m_rotationSpeed;
			}
		}

		private IReadOnlyList<MonkeGravityController> GravityTargets
		{
			get
			{
				return this.m_gravityTargets.GetReadonlyList();
			}
		}

		bool ICallbackUnique.Registered { get; set; }

		protected virtual void Awake()
		{
			this.CalculateDependentVars();
		}

		private void CalculateDependentVars()
		{
			this.m_gravityDirection = base.gameObject.transform.up;
			this.invertRotationDirection = (this.gravityStrength > 0f && !this.invertRotationDirection) || (this.gravityStrength <= 0f && this.invertRotationDirection);
			this.m_rotationSpeed = (this.m_useRotationSpeedOverride ? this.m_rotationSpeedOverride : MonkeGravityManager.DefaultGravityInfo.rotationSpeed);
		}

		protected virtual void OnEnable()
		{
			this.m_gravityTargets.ItemProcessor = new InAction<MonkeGravityController>(this.ProcessGravityTargets);
		}

		protected virtual void OnDisable()
		{
			foreach (KeyValuePair<MonkeGravityController, Coroutine> keyValuePair in this.m_pendingTransitions)
			{
				if (keyValuePair.Value != null)
				{
					base.StopCoroutine(keyValuePair.Value);
				}
			}
			this.m_pendingTransitions.Clear();
			this.m_gravityTargets.ItemProcessor = new InAction<MonkeGravityController>(this.ProcessRemoveTargets);
			this.m_gravityTargets.ProcessList();
			this.m_gravityTargets.Clear();
			this.m_targetGravityInfos.Clear();
			MonkeGravityManager.RemoveGravityCallback(this);
		}

		public virtual void CallBack()
		{
			this.m_gravityTargets.ProcessList();
		}

		private void ProcessRemoveTargets(in MonkeGravityController target)
		{
			target.OnLeftGravityZone(this);
		}

		private void ProcessGravityTargets(in MonkeGravityController targetController)
		{
			if (!this.PassesScaleFilter(targetController))
			{
				this.OnTargetFilteredOut(targetController);
			}
			GravityInfo gravityInfo = default(GravityInfo);
			Vector3 worldPoint = targetController.GetWorldPoint();
			Vector3 gravityVectorAtPoint = this.GetGravityVectorAtPoint(in worldPoint, in targetController);
			Vector3 normalized = gravityVectorAtPoint.normalized;
			gravityInfo.gravityUpDirection = normalized;
			gravityInfo.rotationDirection = this.GetRotationDirection(in normalized);
			gravityInfo.gravityStrength = this.GetGravityStrength(in gravityVectorAtPoint);
			gravityInfo.rotationSpeed = this.GetRotationSpeed(in gravityVectorAtPoint);
			gravityInfo.rotate = this.GetRotationIntent(in gravityVectorAtPoint);
			this.m_targetGravityInfos[targetController] = gravityInfo;
		}

		protected virtual Vector3 GetGravityVectorAtPoint(in Vector3 worldPosition, in MonkeGravityController controller)
		{
			return this.m_gravityDirection;
		}

		protected virtual float GetGravityStrength(in Vector3 offsetFromGravity)
		{
			return this.gravityStrength;
		}

		protected virtual bool GetRotationIntent(in Vector3 offsetFromGravity)
		{
			return this.rotateTarget;
		}

		protected virtual Vector3 GetRotationDirection(in Vector3 gravityDirection)
		{
			if (this.invertRotationDirection)
			{
				return -gravityDirection;
			}
			return gravityDirection;
		}

		protected virtual float GetRotationSpeed(in Vector3 offsetFromGravity)
		{
			return this.m_rotationSpeed;
		}

		public bool GetGravityInfo(MonkeGravityController target, out GravityInfo info)
		{
			return this.m_targetGravityInfos.TryGetValue(target, out info);
		}

		public void AddTargetLocalPlayer()
		{
			this.AddTarget(GTPlayerTransform.Instance);
		}

		public void RemoveTargetLocalPlayer()
		{
			this.RemoveTarget(GTPlayerTransform.Instance);
		}

		public void RemoveTarget(MonkeGravityController target)
		{
			this.CancelPending(target);
			this.RemoveTargetImmediate(target);
		}

		public void AddTarget(MonkeGravityController target)
		{
			this.CancelPending(target);
			this.AddTargetImmediate(target);
		}

		public void RemoveTarget(MonkeGravityController target, float delay)
		{
			if (delay <= 0f || !base.isActiveAndEnabled)
			{
				this.RemoveTarget(target);
				return;
			}
			this.CancelPending(target);
			if (this.m_gravityTargets.Contains(in target))
			{
				this.m_pendingTransitions[target] = base.StartCoroutine(this.DelayedTransition(target, delay, false));
			}
		}

		public void AddTarget(MonkeGravityController target, float delay)
		{
			if (delay <= 0f || !base.isActiveAndEnabled)
			{
				this.AddTarget(target);
				return;
			}
			this.CancelPending(target);
			if (!this.m_gravityTargets.Contains(in target))
			{
				this.m_pendingTransitions[target] = base.StartCoroutine(this.DelayedTransition(target, delay, true));
			}
		}

		private void CancelPending(MonkeGravityController target)
		{
			Coroutine coroutine;
			if (this.m_pendingTransitions.TryGetValue(target, out coroutine))
			{
				if (coroutine != null)
				{
					base.StopCoroutine(coroutine);
				}
				this.m_pendingTransitions.Remove(target);
			}
		}

		private IEnumerator DelayedTransition(MonkeGravityController target, float delay, bool add)
		{
			yield return new WaitForSeconds(delay);
			this.m_pendingTransitions.Remove(target);
			if (add)
			{
				this.AddTargetImmediate(target);
			}
			else
			{
				this.RemoveTargetImmediate(target);
			}
			yield break;
		}

		private void RemoveTargetImmediate(MonkeGravityController target)
		{
			if (!target.Register || !this.m_gravityTargets.Remove(in target))
			{
				return;
			}
			this.m_targetGravityInfos.Remove(target);
			target.OnLeftGravityZone(this);
			this.OnTargetExited(target);
			if (target == GTPlayerTransform.Instance)
			{
				UnityEvent unityEvent = this.onLocalPlayerExited;
				if (unityEvent != null)
				{
					unityEvent.Invoke();
				}
			}
			if (this.m_gravityTargets.Count < 1)
			{
				MonkeGravityManager.RemoveGravityCallback(this);
			}
		}

		private void AddTargetImmediate(MonkeGravityController target)
		{
			if (!target.Register || this.m_gravityTargets.Contains(in target))
			{
				return;
			}
			this.m_gravityTargets.Add(in target);
			target.OnEnteredGravityZone(this);
			if (target == GTPlayerTransform.Instance)
			{
				UnityEvent unityEvent = this.onLocalPlayerEntered;
				if (unityEvent != null)
				{
					unityEvent.Invoke();
				}
			}
			MonkeGravityManager.AddGravityCallback(this);
		}

		protected virtual void OnTargetExited(MonkeGravityController target)
		{
		}

		protected virtual void OnTargetFilteredOut(MonkeGravityController target)
		{
		}

		private bool PassesScaleFilter(MonkeGravityController target)
		{
			if (this.scaleFilter == GravityZoneScaleFilter.Anyone)
			{
				return true;
			}
			bool flag = target.Scale < 1f;
			if (this.scaleFilter != GravityZoneScaleFilter.SmallOnly)
			{
				return !flag;
			}
			return flag;
		}

		private void OnTriggerEnter(Collider other)
		{
			ValueTuple<bool, MonkeGravityController> monkeGravityController = MonkeGravityManager.GetMonkeGravityController(other);
			if (!monkeGravityController.Item1)
			{
				return;
			}
			this.AddTarget(monkeGravityController.Item2);
		}

		private void OnTriggerExit(Collider other)
		{
			ValueTuple<bool, MonkeGravityController> monkeGravityController = MonkeGravityManager.GetMonkeGravityController(other);
			if (!monkeGravityController.Item1)
			{
				return;
			}
			this.RemoveTarget(monkeGravityController.Item2);
		}

		public void CopyProperties(BasicGravityZoneSettings settings)
		{
			this.gravityStrength = settings.gravityStrength;
			GravityZoneScaleFilter gravityZoneScaleFilter;
			switch (settings.scaleFilter)
			{
			case BasicGravityZoneSettings.GravityZoneScaleFilter.Anyone:
				gravityZoneScaleFilter = GravityZoneScaleFilter.Anyone;
				break;
			case BasicGravityZoneSettings.GravityZoneScaleFilter.SmallOnly:
				gravityZoneScaleFilter = GravityZoneScaleFilter.SmallOnly;
				break;
			case BasicGravityZoneSettings.GravityZoneScaleFilter.NotSmall:
				gravityZoneScaleFilter = GravityZoneScaleFilter.NotSmall;
				break;
			default:
				throw new NotImplementedException();
			}
			this.scaleFilter = gravityZoneScaleFilter;
			GravityZoneRule gravityZoneRule;
			switch (settings.gravityRule)
			{
			case BasicGravityZoneSettings.GravityZoneRule.Newest:
				gravityZoneRule = GravityZoneRule.Newest;
				break;
			case BasicGravityZoneSettings.GravityZoneRule.Closest:
				gravityZoneRule = GravityZoneRule.Closest;
				break;
			case BasicGravityZoneSettings.GravityZoneRule.Additive:
				gravityZoneRule = GravityZoneRule.Additive;
				break;
			default:
				throw new NotImplementedException();
			}
			this.m_gravityRule = gravityZoneRule;
			this.m_authorityLevel = settings.authorityLevel;
			this.invertRotationDirection = settings.invertRotationDirection;
			this.rotateTarget = settings.rotateTarget;
			this.m_useRotationSpeedOverride = settings.useRotationSpeedOverride;
			this.m_rotationSpeedOverride = settings.rotationSpeedOverride;
			this.CalculateDependentVars();
		}

		[Header("Gravity Settings")]
		[Tooltip("negative number pulls, positive number expels")]
		public float gravityStrength = -9.81f;

		[Tooltip("Filter which players are affected based on scale. Small = scale < 1")]
		[SerializeField]
		private GravityZoneScaleFilter scaleFilter;

		[Tooltip("- Newest: Only in effect when this is the newest zone entered by the physics object. \n\n- Closest: if this gravity zone is the closest, then it will have effect. \n\n- Additive:  always in effect when a physics object is inside.")]
		[SerializeField]
		private GravityZoneRule m_gravityRule = GravityZoneRule.Closest;

		[Tooltip("The gravity zone with the highest authority will cause gravity zones with a lower authority level to be ignored. Gravity zones with the same authority level will follow the Gravity Rule setting.")]
		[SerializeField]
		private int m_authorityLevel;

		[Header("Rotation Settings")]
		[Tooltip("If enabled, rotates the target away from gravity direction to be upside down")]
		[SerializeField]
		protected bool invertRotationDirection;

		[SerializeField]
		protected bool rotateTarget = true;

		[SerializeField]
		private bool m_useRotationSpeedOverride;

		[SerializeField]
		[FormerlySerializedAs("rotationSpeed")]
		private float m_rotationSpeedOverride = 10f;

		[NonSerialized]
		private float m_rotationSpeed;

		[Header("Events")]
		public UnityEvent onLocalPlayerEntered;

		public UnityEvent onLocalPlayerExited;

		protected Vector3 m_gravityDirection;

		protected ListProcessor<MonkeGravityController> m_gravityTargets = new ListProcessor<MonkeGravityController>(5, null);

		private Dictionary<MonkeGravityController, GravityInfo> m_targetGravityInfos = new Dictionary<MonkeGravityController, GravityInfo>(5);

		private readonly Dictionary<MonkeGravityController, Coroutine> m_pendingTransitions = new Dictionary<MonkeGravityController, Coroutine>(5);
	}
}
