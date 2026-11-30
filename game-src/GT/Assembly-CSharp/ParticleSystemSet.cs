using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;

public class ParticleSystemSet : MonoBehaviour
{
	private void Awake()
	{
		this.localScale = base.transform.localScale;
		this.ps = base.GetComponentsInChildren<ParticleSystem>();
		List<ParticleSystem.MainModule> list = new List<ParticleSystem.MainModule>();
		List<ParticleSystem.EmissionModule> list2 = new List<ParticleSystem.EmissionModule>();
		this.skipSet = new HashSet<ParticleSystem.MainModule>();
		for (int i = 0; i < this.ps.Length; i++)
		{
			list.Add(this.ps[i].main);
			list2.Add(this.ps[i].emission);
		}
		for (int j = 0; j < this.skipForSimulationSpeed.Length; j++)
		{
			this.skipSet.Add(this.skipForSimulationSpeed[j].GetComponent<ParticleSystem>().main);
		}
		this.psMains = list.ToArray();
		this.psEmits = list2.ToArray();
		this.SetPlayBackSpeed(0f);
	}

	public void SetFadeRate(float rate)
	{
		if (rate > 0f)
		{
			this.fadeRate = rate;
		}
	}

	public void SetPlayBackSpeed(float target)
	{
		for (int i = 0; i < this.psMains.Length; i++)
		{
			if (!this.skipSet.Contains(this.psMains[i]))
			{
				this.psMains[i].simulationSpeed = target;
			}
		}
	}

	public async void FadePlayBackSpeed(float target)
	{
		this.loop = this.fadeRate > 0f;
		while (this.loop)
		{
			for (int i = 0; i < this.psMains.Length; i++)
			{
				if (!this.skipSet.Contains(this.psMains[i]))
				{
					this.psMains[i].simulationSpeed = Mathf.MoveTowards(this.psMains[i].simulationSpeed, target, Time.deltaTime * this.fadeRate);
					this.loop = this.psMains[i].simulationSpeed != target;
				}
			}
			await Task.Yield();
		}
	}

	public void SetColor(string RRGGBB)
	{
		Color color = new Color((float)int.Parse(RRGGBB.Substring(0, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(RRGGBB.Substring(2, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(RRGGBB.Substring(4, 2), NumberStyles.HexNumber) / 255f);
		float num;
		float num2;
		float num3;
		Color.RGBToHSV(color, out num, out num2, out num3);
		Color color2 = Color.HSVToRGB(num, num2, num3 / 4f);
		for (int i = 0; i < this.psMains.Length; i++)
		{
			this.psMains[i].startColor = new ParticleSystem.MinMaxGradient(color, color2);
		}
	}

	public void SetColors(string RRGGBBRRGGBB)
	{
		Color color = new Color((float)int.Parse(RRGGBBRRGGBB.Substring(0, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(RRGGBBRRGGBB.Substring(2, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(RRGGBBRRGGBB.Substring(4, 2), NumberStyles.HexNumber) / 255f);
		Color color2 = new Color((float)int.Parse(RRGGBBRRGGBB.Substring(6, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(RRGGBBRRGGBB.Substring(8, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(RRGGBBRRGGBB.Substring(10, 2), NumberStyles.HexNumber) / 255f);
		for (int i = 0; i < this.psMains.Length; i++)
		{
			this.psMains[i].startColor = new ParticleSystem.MinMaxGradient(color, color2);
		}
	}

	public void Pause()
	{
		for (int i = 0; i < this.ps.Length; i++)
		{
			this.ps[i].Pause();
		}
	}

	public void StartEmission()
	{
		for (int i = 0; i < this.ps.Length; i++)
		{
			this.psMains[i].prewarm = false;
			this.ps[i].Play();
		}
		for (int j = 0; j < this.ActiveDuringEmission.Length; j++)
		{
			this.ActiveDuringEmission[j].SetActive(true);
		}
	}

	public void StopEmission()
	{
		for (int i = 0; i < this.ps.Length; i++)
		{
			this.ps[i].Stop();
		}
		for (int j = 0; j < this.ActiveDuringEmission.Length; j++)
		{
			this.ActiveDuringEmission[j].SetActive(false);
		}
	}

	public void Clear()
	{
		for (int i = 0; i < this.ps.Length; i++)
		{
			this.ps[i].Clear();
		}
	}

	public void SetScaleXZ(float scaler)
	{
		base.transform.localScale = new Vector3(this.localScale.x * scaler, this.localScale.y, this.localScale.z * scaler);
	}

	public async void FadeScaleXZ(float scaler)
	{
		Vector3 targetScale = new Vector3(this.localScale.x * scaler, this.localScale.y, this.localScale.z * scaler);
		this.loop = this.fadeRate > 0f;
		while (this.loop)
		{
			for (int i = 0; i < this.psMains.Length; i++)
			{
				base.transform.localScale = Vector3.MoveTowards(base.transform.localScale, targetScale, Time.deltaTime * this.fadeRate);
			}
			this.loop = base.transform.localScale != targetScale;
			await Task.Yield();
		}
	}

	[SerializeField]
	private GameObject[] ActiveDuringEmission;

	private Vector3 localScale = Vector3.one;

	private ParticleSystem[] ps;

	private ParticleSystem.MainModule[] psMains;

	public GameObject[] skipForSimulationSpeed;

	private HashSet<ParticleSystem.MainModule> skipSet;

	private ParticleSystem.EmissionModule[] psEmits;

	private bool loop;

	private float fadeRate = 1f;
}
