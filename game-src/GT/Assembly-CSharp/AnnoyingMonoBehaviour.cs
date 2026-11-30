using System;
using UnityEngine;

public abstract class AnnoyingMonoBehaviour : MonoBehaviour, IAnnoyingFeature
{
	public static event Action<IAnnoyingFeature, bool> AlertActive;

	internal void OnEnable()
	{
		Action<IAnnoyingFeature, bool> alertActive = AnnoyingMonoBehaviour.AlertActive;
		if (alertActive == null)
		{
			return;
		}
		alertActive(this, true);
	}

	internal void OnDisable()
	{
		Action<IAnnoyingFeature, bool> alertActive = AnnoyingMonoBehaviour.AlertActive;
		if (alertActive == null)
		{
			return;
		}
		alertActive(this, false);
	}

	public abstract void Allowed(bool v);
}
