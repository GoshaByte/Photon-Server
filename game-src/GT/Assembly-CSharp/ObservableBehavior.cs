using System;
using UnityEngine;

public abstract class ObservableBehavior : MonoBehaviour, IGorillaSliceableSimple, IBuildValidation
{
	public ObservableBehaviorRule ObservableBehaviorRule
	{
		get
		{
			return this.observableBehaviorRule;
		}
		set
		{
			this.observableBehaviorRule = value;
			this.firstFrame = true;
		}
	}

	public float Distance
	{
		get
		{
			return this.dist;
		}
	}

	private void OnEnable()
	{
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
		this.UnityOnEnable();
	}

	private void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
		if (this.observable)
		{
			this.observable = false;
			this.OnLostObservable();
		}
		this.UnityOnDisable();
	}

	private void OnDestroy()
	{
		if (this.observable)
		{
			this.observable = false;
			this.OnLostObservable();
		}
	}

	void IGorillaSliceableSimple.SliceUpdate()
	{
		bool flag = this.observableVolume != null && this.observableVolume.LocalRigPresent;
		if (this.observableVolume == null && this.observableBehaviorRule != null)
		{
			Transform transform = Camera.main.transform;
			this.dist = Vector3.Distance(transform.position, base.transform.position);
			float num;
			if (this.observableBehaviorRule.InverseObservable)
			{
				num = Vector3.Dot((base.transform.position - transform.position).normalized, base.transform.forward);
			}
			else
			{
				num = Vector3.Dot((transform.position - base.transform.position).normalized, transform.transform.forward);
			}
			flag = this.observableBehaviorRule.ObservableDistanceRange.x <= this.dist && this.dist <= this.observableBehaviorRule.ObservableDistanceRange.y && this.observableBehaviorRule.ObservableDotRange.x <= num && num <= this.observableBehaviorRule.ObservableDotRange.y;
		}
		if ((this.firstFrame && flag) || (this.observable != flag && flag))
		{
			this.OnBecameObservable();
		}
		else if ((this.firstFrame && !flag && this.triggerLostObservableIfSpawnedUnobservable) || (this.observable != flag && !flag))
		{
			this.OnLostObservable();
		}
		this.firstFrame = false;
		this.observable = flag;
		if (this.observable)
		{
			this.ObservableSliceUpdate();
		}
	}

	protected virtual void UnityOnEnable()
	{
	}

	protected virtual void UnityOnDisable()
	{
	}

	protected abstract void OnLostObservable();

	protected abstract void OnBecameObservable();

	protected abstract void ObservableSliceUpdate();

	public bool BuildValidationCheck()
	{
		if (this.observableVolume == null && this.observableBehaviorRule == null)
		{
			Debug.LogError("observableVolume & observableBehaviorRule can't both be null!");
			return false;
		}
		if (this.observableVolume != null && this.observableBehaviorRule != null)
		{
			Debug.LogWarning("observableVolume will override the observableBehaviorRule");
		}
		return true;
	}

	public void OnDrawGizmosSelected()
	{
		if (this.observableBehaviorRule != null)
		{
			if (this.observableBehaviorRule.ObservableDistanceRange.x > 0f)
			{
				Gizmos.color = Color.red;
				Gizmos.DrawWireSphere(base.transform.position, this.observableBehaviorRule.ObservableDistanceRange.x);
			}
			Gizmos.color = Color.green;
			Gizmos.DrawWireSphere(base.transform.position, this.observableBehaviorRule.ObservableDistanceRange.y);
		}
	}

	private bool firstFrame = true;

	protected bool observable;

	[SerializeField]
	private ObservableBehaviorRule observableBehaviorRule;

	[SerializeField]
	private RigEventVolume observableVolume;

	private float dist;

	[SerializeField]
	private bool triggerLostObservableIfSpawnedUnobservable;
}
