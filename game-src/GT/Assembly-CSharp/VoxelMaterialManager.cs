using System;
using System.Collections.Generic;
using UnityEngine;

public class VoxelMaterialManager : MonoBehaviour
{
	private void OnEnable()
	{
		this.SetLightingProfile(this.startingIndex);
	}

	private void Update()
	{
		if (this._timeOfDayIndex != BetterDayNightManager.instance.currentTimeIndex)
		{
			this.UpdateMaterial();
		}
	}

	private void UpdateMaterial()
	{
		string currentTimeOfDay = BetterDayNightManager.instance.currentTimeOfDay;
		if (string.IsNullOrEmpty(currentTimeOfDay))
		{
			return;
		}
		int num = this.lightmapNames.IndexOf(currentTimeOfDay);
		if (num < 0 || num >= this.lightingProfiles.Count)
		{
			return;
		}
		this.SetLightingProfile(num);
		this._timeOfDayIndex = BetterDayNightManager.instance.currentTimeIndex;
	}

	private void SetLightingProfile(int index)
	{
		index = Mathf.Clamp(index, 0, this.lightingProfiles.Count - 1);
		VoxelMaterialManager.LightingProfile lightingProfile = this.lightingProfiles[index];
		Shader.SetGlobalVector("_Light_Direction", lightingProfile.direction);
		Shader.SetGlobalColor("_Light_Color", lightingProfile.color);
		Shader.SetGlobalColor("_Shadow_Color", lightingProfile.color * this.shadowBrightness);
		Shader.SetGlobalColor("_Backlight_Color", lightingProfile.color * this.backlightBrightness);
		this._timeOfDayIndex = index;
	}

	public Material[] voxelMats;

	public List<string> lightmapNames;

	public List<VoxelMaterialManager.LightingProfile> lightingProfiles;

	[Range(0f, 1f)]
	[SerializeField]
	private float shadowBrightness = 0.3f;

	[Range(0f, 1f)]
	[SerializeField]
	private float backlightBrightness = 0.2f;

	[SerializeField]
	private int startingIndex = 2;

	private int _timeOfDayIndex = -1;

	[Serializable]
	public struct LightingProfile
	{
		public Color color;

		public Vector3 direction;
	}
}
