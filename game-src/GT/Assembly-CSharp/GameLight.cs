using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Game Entity/Game Light")]
public class GameLight : MonoBehaviour
{
	public bool IsRegistered
	{
		get
		{
			return this.lightId != -1;
		}
	}

	public float InitialIntensity { get; private set; }

	public void Awake()
	{
		this.intensityMult = 1;
		this.lightId = -1;
		this.light.range = Mathf.Max(this.light.range, 0.01f);
		if (!this.applyRange)
		{
			this.range = 0.005f;
		}
	}

	protected void OnEnable()
	{
		if (this.initialized)
		{
			this.lightId = GameLightingManager.instance.AddGameLight(this, false);
		}
	}

	protected void Start()
	{
		this.lightId = GameLightingManager.instance.AddGameLight(this, false);
		this.initialized = true;
	}

	protected void OnDisable()
	{
		if (this.initialized)
		{
			GameLightingManager.instance.RemoveGameLight(this, false);
		}
	}

	public void UpdateCachedLightColorAndIntensity()
	{
		this.cachedColorAndIntensity = (float)this.intensityMult * this.light.intensity * (this.negativeLight ? (-1f) : 1f) * this.light.color;
		if (this.applyRange && this.light.range > 0f)
		{
			this.range = 0.005f / this.light.range;
		}
	}

	public const float DEFAULT_RANGE = 0.005f;

	public Light light;

	public bool negativeLight;

	public bool isHighPriorityPlayerLight;

	public bool applyRange;

	public Vector3 cachedPosition;

	public Vector4 cachedColorAndIntensity;

	public float range = 0.005f;

	public int lightId = -1;

	public int intensityMult = 1;

	private bool initialized;
}
