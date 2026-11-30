using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Ghost Reactor/GR Elevator Button")]
public class GRElevatorButton : MonoBehaviour
{
	public float LastTouchTime
	{
		get
		{
			if (!(this.pressable != null))
			{
				return -1f;
			}
			return this.pressable.touchTime;
		}
	}

	private void Awake()
	{
		this.pressable = base.GetComponent<GorillaPressableButton>();
		if (this.disableDelayed == null)
		{
			this.disableDelayed = this.buttonLit.GetComponent<DisableGameObjectDelayed>();
		}
		if (this.tempLight)
		{
			this.disableDelayed.enabled = false;
			return;
		}
		this.disableDelayed.delayTime = this.litUpTime;
	}

	public void Pressed()
	{
		this.buttonLit.SetActive(true);
	}

	public void Depressed()
	{
		this.buttonLit.SetActive(false);
	}

	public GRElevator.ButtonType buttonType;

	public GameObject buttonLit;

	public float litUpTime;

	public DisableGameObjectDelayed disableDelayed;

	public bool tempLight;

	private GorillaPressableButton pressable;
}
