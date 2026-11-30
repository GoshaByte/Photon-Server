using System;
using System.Threading.Tasks;
using GorillaNetworking;
using UnityEngine;

public class TransformOrbiter : MonoBehaviour
{
	private async void Start()
	{
		base.gameObject.SetActive(false);
		if (!(this.barycenter == null))
		{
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
			Debug.Log(string.Format("TransformOrbiter :: anchor = {0}", this.anchor));
			if (base.gameObject)
			{
				base.gameObject.SetActive(true);
			}
		}
	}

	private void LateUpdate()
	{
		this.UpdatePosRot((GorillaComputer.instance.GetServerTime() - this.anchor).TotalSeconds);
	}

	private void UpdatePosRot(double t)
	{
		base.transform.position = this.GetPositionAtTime(t);
		if (this.faceBarycenter)
		{
			base.transform.rotation = Quaternion.LookRotation(this.barycenter.position - base.transform.position);
		}
	}

	private Vector3 GetPositionAtTime(double t)
	{
		double num = Math.Sin(t * this.speed);
		double num2 = Math.Cos(t * this.speed);
		double num3 = Math.Cos(t * this.speed);
		if (this.absoluteOrbitX)
		{
			num = Math.Abs(num);
		}
		if (this.absoluteOrbitY)
		{
			num2 = Math.Abs(num2);
		}
		if (this.absoluteOrbitZ)
		{
			num3 = Math.Abs(num3);
		}
		double num4 = (double)this.orbit.x * num;
		double num5 = (double)this.orbit.y * num2;
		double num6 = (double)this.orbit.z * num3;
		return this.barycenter.position + this.translation + new Vector3((float)num4, (float)num5, (float)num6);
	}

	private bool validateBarycenter()
	{
		return this.validateBarycenter(base.transform);
	}

	private bool validateBarycenter(Transform t)
	{
		if (this.barycenter == null)
		{
			Debug.LogError("The Barycenter cannot be null!");
			return false;
		}
		if (this.barycenter == t)
		{
			Debug.LogError("You cannot use the TransformOrbiter's own transform, or one nested below it, as its Barycenter!");
			return false;
		}
		for (int i = 0; i < t.childCount; i++)
		{
			if (!this.validateBarycenter(t.GetChild(i)))
			{
				return false;
			}
		}
		return true;
	}

	[SerializeField]
	private Transform barycenter;

	[SerializeField]
	private Vector3 orbit;

	[SerializeField]
	private Vector3 translation;

	[SerializeField]
	[Range(0.01f, 10f)]
	private double speed = 1.0;

	private double orbitTime;

	[SerializeField]
	private bool faceBarycenter;

	[SerializeField]
	private bool absoluteOrbitX;

	[SerializeField]
	private bool absoluteOrbitY;

	[SerializeField]
	private bool absoluteOrbitZ;

	private DateTime anchor;
}
