using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;

public class LightArray : MonoBehaviour
{
	private void ToggleDynamicLighting()
	{
		GameLightingManager.instance.ToggleCustomDynamicLightingEnabled();
	}

	public void SetCascadeTime(int ct)
	{
		this.cascadeTime = ct;
	}

	public void SetSubArraysCascadeTime(int ct)
	{
		for (int i = 0; i < this.subArrays.Length; i++)
		{
			this.subArrays[i].cascadeTime = ct;
		}
	}

	public void SetPreset(int i)
	{
		if (this.presets == null)
		{
			return;
		}
		LightArrayPresets.LightArrayPreset preset = this.presets.GetPreset(i);
		if (preset == null)
		{
			return;
		}
		this.SetColorAndIntensity(preset.color, preset.intensity);
	}

	public void SetPreset(string n)
	{
		if (this.presets == null)
		{
			return;
		}
		LightArrayPresets.LightArrayPreset preset = this.presets.GetPreset(n);
		if (preset == null)
		{
			return;
		}
		this.SetColorAndIntensity(preset.color, preset.intensity);
	}

	public void SetColorAndIntensity(string RRGGBBF)
	{
		this.SetColorAndIntensity(this.GetColor(RRGGBBF), float.Parse(RRGGBBF.Substring(6).ToString()));
	}

	private async void SetColorAndIntensity(Color c, float intensity)
	{
		if (this.cascadeTime < 0)
		{
			for (int i = this.subArrays.Length - 1; i >= 0; i--)
			{
				this.subArrays[i].SetColorAndIntensity(c, intensity);
				await Task.Delay(Mathf.Abs(this.cascadeTime));
			}
		}
		else
		{
			for (int i = 0; i < this.subArrays.Length; i++)
			{
				this.subArrays[i].SetColorAndIntensity(c, intensity);
				await Task.Delay(Mathf.Abs(this.cascadeTime));
			}
		}
		if (this.cascadeTime < 0)
		{
			for (int i = this.lights.Length - 1; i >= 0; i--)
			{
				await this.SetLightColorAndIntensity(c, intensity, i);
			}
		}
		else
		{
			for (int i = 0; i < this.lights.Length; i++)
			{
				await this.SetLightColorAndIntensity(c, intensity, i);
			}
		}
	}

	public void SetColor(string RRGGBB)
	{
		this.SetColor(this.GetColor(RRGGBB));
	}

	private async void SetColor(Color c)
	{
		if (this.cascadeTime < 0)
		{
			for (int i = this.subArrays.Length - 1; i >= 0; i--)
			{
				this.subArrays[i].SetColor(c);
				await Task.Delay(Mathf.Abs(this.cascadeTime));
			}
		}
		else
		{
			for (int i = 0; i < this.subArrays.Length; i++)
			{
				this.subArrays[i].SetColor(c);
				await Task.Delay(Mathf.Abs(this.cascadeTime));
			}
		}
		if (this.cascadeTime < 0)
		{
			for (int i = this.lights.Length - 1; i >= 0; i--)
			{
				await this.SetLightColor(c, i);
			}
		}
		else
		{
			for (int i = 0; i < this.lights.Length; i++)
			{
				await this.SetLightColor(c, i);
			}
		}
	}

	public async void SetIntensity(float intensity)
	{
		if (this.cascadeTime < 0)
		{
			for (int i = this.subArrays.Length - 1; i >= 0; i--)
			{
				this.subArrays[i].SetIntensity(intensity);
				await Task.Delay(Mathf.Abs(this.cascadeTime));
			}
		}
		else
		{
			for (int i = 0; i < this.subArrays.Length; i++)
			{
				this.subArrays[i].SetIntensity(intensity);
				await Task.Delay(Mathf.Abs(this.cascadeTime));
			}
		}
		if (this.cascadeTime < 0)
		{
			for (int i = this.lights.Length - 1; i >= 0; i--)
			{
				await this.SetLightIntensity(intensity, i);
			}
		}
		else
		{
			for (int i = 0; i < this.lights.Length; i++)
			{
				await this.SetLightIntensity(intensity, i);
			}
		}
	}

	private async Task SetLightColorAndIntensity(Color c, float intensity, int i)
	{
		this.lights[i].light.color = c;
		this.lights[i].light.intensity = intensity;
		this.lights[i].UpdateCachedLightColorAndIntensity();
		if (this.cascadeTime != 0)
		{
			await Task.Delay(Mathf.Abs(this.cascadeTime));
		}
	}

	private async Task SetLightColor(Color c, int i)
	{
		this.lights[i].light.color = c;
		this.lights[i].UpdateCachedLightColorAndIntensity();
		if (this.cascadeTime != 0)
		{
			await Task.Delay(Mathf.Abs(this.cascadeTime));
		}
	}

	private async Task SetLightIntensity(float intensity, int i)
	{
		this.lights[i].light.intensity = intensity;
		this.lights[i].UpdateCachedLightColorAndIntensity();
		if (this.cascadeTime != 0)
		{
			await Task.Delay(Mathf.Abs(this.cascadeTime));
		}
	}

	private Color GetColor(string RRGGBB)
	{
		return new Color((float)int.Parse(RRGGBB.Substring(0, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(RRGGBB.Substring(2, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(RRGGBB.Substring(4, 2), NumberStyles.HexNumber) / 255f);
	}

	private void LateUpdate()
	{
		bool flag = false;
		bool flag2 = false;
		if (this.preLightHue != this.setLightHue)
		{
			flag = true;
			this.preLightHue = this.setLightHue;
		}
		if (this.preLightSat != this.setLightSat)
		{
			flag = true;
			this.preLightSat = this.setLightSat;
		}
		if (this.preLightVal != this.setLightVal)
		{
			flag = true;
			this.preLightVal = this.setLightVal;
		}
		if (this.preLightIntensity != this.setLightIntensity)
		{
			flag2 = true;
			this.preLightIntensity = this.setLightIntensity;
		}
		if (flag && flag2)
		{
			this.SetColorAndIntensity(Color.HSVToRGB(this.setLightHue, this.setLightSat, this.setLightVal), this.setLightIntensity);
			return;
		}
		if (flag)
		{
			this.SetColor(Color.HSVToRGB(this.setLightHue, this.setLightSat, this.setLightVal));
			return;
		}
		if (flag2)
		{
			this.SetIntensity(this.setLightIntensity);
		}
	}

	[SerializeField]
	private LightArrayPresets presets;

	[SerializeField]
	private GameLight[] lights;

	[SerializeField]
	private LightArray[] subArrays;

	[SerializeField]
	private int cascadeTime;

	[SerializeField]
	private float setLightHue = -1f;

	[NonSerialized]
	private float preLightHue = -1f;

	[SerializeField]
	private float setLightSat = -1f;

	[NonSerialized]
	private float preLightSat = -1f;

	[SerializeField]
	private float setLightVal = -1f;

	[NonSerialized]
	private float preLightVal = -1f;

	[SerializeField]
	private float setLightIntensity = -1f;

	[NonSerialized]
	private float preLightIntensity = -1f;
}
