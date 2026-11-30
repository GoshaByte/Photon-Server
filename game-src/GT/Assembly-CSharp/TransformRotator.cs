using System;
using System.Threading.Tasks;
using GorillaNetworking;
using UnityEngine;

public class TransformRotator : MonoBehaviour
{
	private async void Start()
	{
		this.baseRotation = base.transform.localRotation;
		base.gameObject.SetActive(false);
		while ((base.gameObject && GorillaComputer.instance == null) || GorillaComputer.instance.GetServerTime().Year < 2000)
		{
			await Task.Yield();
		}
		this.anchor = DateTime.Parse(GorillaComputer.instance.buildDate);
		while ((GorillaComputer.instance.GetServerTime() - this.anchor).TotalDays > 14.0)
		{
			this.anchor = this.anchor.AddDays(14.0);
			await Task.Yield();
		}
		Debug.Log(string.Format("TransformRotator :: anchor = {0}", this.anchor));
		if (base.gameObject)
		{
			base.gameObject.SetActive(true);
		}
	}

	private void LateUpdate()
	{
		this.UpdateRotation((GorillaComputer.instance.GetServerTime() - this.anchor).TotalSeconds);
	}

	private void UpdateRotation(double t)
	{
		float num = this.degreesPerSecond * (float)t;
		if (this.sinAmp != 0f)
		{
			num = this.sinAmp * Mathf.Sin(num / this.sinAmp);
		}
		Quaternion quaternion = Quaternion.AngleAxis(num, this.axis);
		base.transform.localRotation = this.baseRotation * quaternion;
	}

	[SerializeField]
	private Vector3 axis = Vector3.forward;

	[SerializeField]
	private float degreesPerSecond = 90f;

	[SerializeField]
	private float sinAmp;

	private Quaternion baseRotation;

	private DateTime anchor;
}
