using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Seasonal/Wings Wearable")]
public class WingsWearable : MonoBehaviour, IGorillaSliceableSimple
{
	private void Awake()
	{
		if (this.animator == null)
		{
			GTDev.LogError<string>("WingsWearable on " + base.gameObject.name + " missing animator", null);
			return;
		}
		this.xform = this.animator.transform;
	}

	public void OnEnable()
	{
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
		this.oldPos = this.xform.localPosition;
		this.lastSliceTime = Time.unscaledTime;
	}

	public void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	public void SliceUpdate()
	{
		Vector3 position = this.xform.position;
		float unscaledTime = Time.unscaledTime;
		float num = Mathf.Max(unscaledTime - this.lastSliceTime, Mathf.Epsilon);
		float num2 = (position - this.oldPos).magnitude / num;
		float num3 = this.flapSpeedCurve.Evaluate(Mathf.Abs(num2));
		this.animator.SetFloat(this.flapSpeedParamID, num3);
		this.oldPos = position;
		this.lastSliceTime = unscaledTime;
	}

	[Tooltip("This animator must have a parameter called 'FlapSpeed'")]
	public Animator animator;

	[Tooltip("X axis is move speed, Y axis is flap speed")]
	public AnimationCurve flapSpeedCurve;

	private Transform xform;

	private Vector3 oldPos;

	private float lastSliceTime;

	private readonly int flapSpeedParamID = Animator.StringToHash("FlapSpeed");
}
