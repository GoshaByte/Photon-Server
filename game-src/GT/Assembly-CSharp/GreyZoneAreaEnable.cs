using System;
using UnityEngine;

public class GreyZoneAreaEnable : MonoBehaviour
{
	private void OnEnable()
	{
		GreyZoneManager instance = GreyZoneManager.Instance;
		if (instance == null)
		{
			return;
		}
		instance.RegisterArea(this);
	}

	private void OnDisable()
	{
		GreyZoneManager.Instance.UnRegisterArea(this);
	}
}
