using System;
using UnityEngine;

public class GreyZoneActivator : MonoBehaviour
{
	private void OnEnable()
	{
		if (this.activateOnEnable)
		{
			this.Activate();
		}
	}

	private void OnDisable()
	{
		if (this.deactivateOnDisable)
		{
			this.Deactivate();
		}
	}

	public void Activate()
	{
		if (this.visualOnly)
		{
			Shader.SetGlobalInt(this._GreyZoneActive, 1);
			return;
		}
		GreyZoneManager.Instance.LocalSimpleActivation(true, this.gMultiplier);
	}

	public void ActivateWithG(float g)
	{
		GreyZoneManager.Instance.LocalSimpleActivation(true, g);
	}

	public void Deactivate()
	{
		if (this.visualOnly)
		{
			Shader.SetGlobalInt(this._GreyZoneActive, 0);
			return;
		}
		GreyZoneManager.Instance.LocalSimpleActivation(false, 1f);
	}

	[SerializeField]
	private bool activateOnEnable;

	[SerializeField]
	private bool deactivateOnDisable;

	[SerializeField]
	private bool visualOnly;

	[Range(-5f, 5f)]
	[SerializeField]
	private float gMultiplier = 1f;

	private ShaderHashId _GreyZoneActive = new ShaderHashId("_GreyZoneActive");
}
