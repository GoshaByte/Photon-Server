using System;
using GorillaTag.Cosmetics;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Cosmetics/Simple Speed Tracker")]
public class SimpleSpeedTracker : MonoBehaviour, IGorillaSliceableSimple
{
	private bool HasAxisFilter
	{
		get
		{
			return this.trackAxis > SimpleSpeedTracker.AxisFilter.None;
		}
	}

	public void OnEnable()
	{
		if (this.target == null)
		{
			this.target = base.transform;
		}
		this.lastPos = this.target.position;
		this.lastSliceTime = Time.time;
		this.lastVelocity = Vector3.zero;
		this.lastRawSpeed = 0f;
		this.lastSpeed = 0f;
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	public void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	public void SliceUpdate()
	{
		float num = Mathf.Max(1E-06f, Time.time - this.lastSliceTime);
		Vector3 position = this.target.position;
		Vector3 vector = (position - this.lastPos) / num;
		if (this.scaleAware)
		{
			float num2 = Mathf.Abs(base.transform.lossyScale.x);
			if (num2 > 1E-06f)
			{
				vector /= num2;
			}
		}
		float num3;
		switch (this.trackAxis)
		{
		case SimpleSpeedTracker.AxisFilter.X:
			num3 = Vector3.Dot(vector, this.ResolveAxisRight());
			break;
		case SimpleSpeedTracker.AxisFilter.Y:
			num3 = Vector3.Dot(vector, this.ResolveAxisUp());
			break;
		case SimpleSpeedTracker.AxisFilter.Z:
			num3 = Vector3.Dot(vector, this.ResolveAxisForward());
			break;
		default:
			num3 = vector.magnitude;
			break;
		}
		this.lastSpeed = (this.useRawSpeed ? num3 : Mathf.Lerp(this.lastSpeed, num3, 1f - Mathf.Exp(-this.responsiveness * num)));
		float num4 = Mathf.Abs(this.lastSpeed);
		float num5 = this.postprocessCurve.Evaluate(num4);
		this.continuousProperties.ApplyAll(num5);
		float num6 = (this.useRawSpeed ? num3 : this.lastSpeed);
		UnityEvent<float> unityEvent = this.onSpeedUpdated;
		if (unityEvent != null)
		{
			unityEvent.Invoke(num6);
		}
		this.debugCurrentSpeed = num6;
		bool flag = Mathf.Abs(num6) >= this.eventThreshold;
		if (flag && !this.wasAboveThreshold)
		{
			UnityEvent unityEvent2 = this.onSpeedAboveThreshold;
			if (unityEvent2 != null)
			{
				unityEvent2.Invoke();
			}
		}
		else if (!flag && this.wasAboveThreshold)
		{
			UnityEvent unityEvent3 = this.onSpeedBelowThreshold;
			if (unityEvent3 != null)
			{
				unityEvent3.Invoke();
			}
		}
		this.wasAboveThreshold = flag;
		if (this.HasAxisFilter)
		{
			bool flag2 = num6 >= this.positiveThreshold;
			if (flag2 && !this.wasMovingPositive)
			{
				UnityEvent unityEvent4 = this.onAbovePositiveThreshold;
				if (unityEvent4 != null)
				{
					unityEvent4.Invoke();
				}
			}
			else if (!flag2 && this.wasMovingPositive)
			{
				UnityEvent unityEvent5 = this.onBelowPositiveThreshold;
				if (unityEvent5 != null)
				{
					unityEvent5.Invoke();
				}
			}
			this.wasMovingPositive = flag2;
			bool flag3 = num6 <= this.negativeThreshold;
			if (flag3 && !this.wasMovingNegative)
			{
				UnityEvent unityEvent6 = this.onAboveNegativeThreshold;
				if (unityEvent6 != null)
				{
					unityEvent6.Invoke();
				}
			}
			else if (!flag3 && this.wasMovingNegative)
			{
				UnityEvent unityEvent7 = this.onBelowNegativeThreshold;
				if (unityEvent7 != null)
				{
					unityEvent7.Invoke();
				}
			}
			this.wasMovingNegative = flag3;
		}
		this.lastVelocity = vector;
		this.lastRawSpeed = num3;
		this.lastPos = position;
		this.lastSliceTime = Time.time;
	}

	public float GetPostProcessSpeed()
	{
		return this.postprocessCurve.Evaluate(Mathf.Abs(this.lastSpeed));
	}

	public float GetRawSpeed()
	{
		return this.lastRawSpeed;
	}

	public Vector3 GetWorldVelocity()
	{
		return this.lastVelocity;
	}

	public Vector3 GetLocalVelocity()
	{
		if (this.useWorldAxes)
		{
			return this.lastVelocity;
		}
		if (this.target != null)
		{
			return this.target.InverseTransformDirection(this.lastVelocity);
		}
		return base.transform.InverseTransformDirection(this.lastVelocity);
	}

	public float GetSignedSpeedAlongForward(Transform reference)
	{
		if (reference == null)
		{
			return 0f;
		}
		return Vector3.Dot(this.lastVelocity, reference.forward);
	}

	public float GetSignedSpeedX()
	{
		return Vector3.Dot(this.lastVelocity, this.ResolveAxisRight());
	}

	public float GetSignedSpeedY()
	{
		return Vector3.Dot(this.lastVelocity, this.ResolveAxisUp());
	}

	public float GetSignedSpeedZ()
	{
		return Vector3.Dot(this.lastVelocity, this.ResolveAxisForward());
	}

	public Vector3 GetVelocityInAxisSpace()
	{
		Vector3 vector = this.ResolveAxisRight();
		Vector3 vector2 = this.ResolveAxisUp();
		Vector3 vector3 = this.ResolveAxisForward();
		return new Vector3(Vector3.Dot(this.lastVelocity, vector), Vector3.Dot(this.lastVelocity, vector2), Vector3.Dot(this.lastVelocity, vector3));
	}

	private Vector3 ResolveAxisRight()
	{
		if (this.useWorldAxes)
		{
			if (this.worldSpace != null)
			{
				return this.worldSpace.right;
			}
			return Vector3.right;
		}
		else
		{
			if (!(this.target != null))
			{
				return base.transform.right;
			}
			return this.target.right;
		}
	}

	private Vector3 ResolveAxisUp()
	{
		if (this.useWorldAxes)
		{
			if (this.worldSpace != null)
			{
				return this.worldSpace.up;
			}
			return Vector3.up;
		}
		else
		{
			if (!(this.target != null))
			{
				return base.transform.up;
			}
			return this.target.up;
		}
	}

	private Vector3 ResolveAxisForward()
	{
		if (this.useWorldAxes)
		{
			if (this.worldSpace != null)
			{
				return this.worldSpace.forward;
			}
			return Vector3.forward;
		}
		else
		{
			if (!(this.target != null))
			{
				return base.transform.forward;
			}
			return this.target.forward;
		}
	}

	[Header("Settings")]
	[Tooltip("Transform whose movement speed is tracked. If left empty, uses this object’s transform.")]
	[SerializeField]
	private Transform target;

	[Tooltip("If enabled, measured velocity is divided by this object's lossyScale, so speed is reported in scaled units.\nE.g. a player shrunk to half size moving at 1 m/s reads as 2 m/s, so thresholds and curves behave the same at any player scale.")]
	[SerializeField]
	private bool scaleAware;

	[Tooltip("If enabled, speed and direction calculations use world (global) space, otherwise local space.\nUse Local Space when you want speed relative to the object’s facing direction (e.g., how fast a sword swings forward)")]
	[SerializeField]
	private bool useWorldAxes;

	[Tooltip("Optional transform defining a custom world reference.\nIf set, that transform’s Right/Up/Forward axes are treated as world axes.\nIf left empty, Unity’s global world axes are used.")]
	[SerializeField]
	private Transform worldSpace;

	[Tooltip("If true, uses raw instantaneous speed without smoothing.\nIf false, smooths speed using the Responsiveness setting below.")]
	[SerializeField]
	private bool useRawSpeed;

	[SerializeField]
	private float responsiveness = 10f;

	[SerializeField]
	private AnimationCurve postprocessCurve = AnimationCurve.Linear(0f, 0f, 10f, 10f);

	[Header("Axis Filter")]
	[Tooltip("Optionally restrict speed tracking to a single axis.\nWhen set, speed is signed: positive = moving along the axis, negative = moving against it.\nAxes are resolved using the Space settings above (Local vs World).")]
	[SerializeField]
	private SimpleSpeedTracker.AxisFilter trackAxis;

	[Header("Property Output")]
	[SerializeField]
	private ContinuousPropertyArray continuousProperties;

	[Header("Events")]
	[Tooltip("Speed threshold used to trigger the Above/Below events.\nWhen an axis filter is set, this compares against absolute speed on that axis.")]
	[SerializeField]
	private float eventThreshold = 1f;

	public UnityEvent<float> onSpeedUpdated;

	public UnityEvent onSpeedAboveThreshold;

	public UnityEvent onSpeedBelowThreshold;

	[Tooltip("Signed speed along the positive axis direction required to fire onAbovePositiveThreshold / onBelowPositiveThreshold.")]
	[SerializeField]
	private float positiveThreshold = 2f;

	public UnityEvent onAbovePositiveThreshold;

	public UnityEvent onBelowPositiveThreshold;

	[Tooltip("Signed speed threshold for the negative axis direction. Enter as a negative number.\nFires onAboveNegativeThreshold / onBelowNegativeThreshold when signed speed crosses this value.")]
	[SerializeField]
	private float negativeThreshold = -2f;

	public UnityEvent onAboveNegativeThreshold;

	public UnityEvent onBelowNegativeThreshold;

	[Header("Debug")]
	[Tooltip("Current displayed speed value (raw or smoothed). Signed when Axis Filter is set.")]
	public float debugCurrentSpeed;

	private float lastSpeed;

	private float lastRawSpeed;

	private Vector3 lastVelocity;

	private Vector3 lastPos;

	private float lastSliceTime;

	private bool wasAboveThreshold;

	private bool wasMovingPositive;

	private bool wasMovingNegative;

	private enum AxisFilter
	{
		None,
		X,
		Y,
		Z
	}
}
