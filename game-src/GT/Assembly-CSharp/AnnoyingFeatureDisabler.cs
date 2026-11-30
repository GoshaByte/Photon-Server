using System;
using UnityEngine;

public class AnnoyingFeatureDisabler : MonoBehaviour
{
	public static event Action<bool> OnRequestDisable;

	private void OnEnable()
	{
		if (this.RequestDisableOnEnable)
		{
			this.RequestDisable(true);
		}
	}

	private void OnDisable()
	{
		if (this.CancelRequestDisableOnDisable)
		{
			this.RequestDisable(false);
		}
	}

	public void RequestDisable(bool v)
	{
		Action<bool> onRequestDisable = AnnoyingFeatureDisabler.OnRequestDisable;
		if (onRequestDisable == null)
		{
			return;
		}
		onRequestDisable(v);
	}

	[SerializeField]
	private bool RequestDisableOnEnable = true;

	[SerializeField]
	private bool CancelRequestDisableOnDisable = true;
}
