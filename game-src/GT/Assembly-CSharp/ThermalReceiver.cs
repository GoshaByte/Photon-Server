using System;
using System.Collections.Generic;
using GorillaTag;
using GorillaTag.Cosmetics;
using GorillaTag.CosmeticSystem;
using UnityEngine;
using UnityEngine.Events;

public class ThermalReceiver : MonoBehaviour, IDynamicFloat, IResettableItem, ISpawnable
{
	public float Farenheit
	{
		get
		{
			return this.celsius * 1.8f + 32f;
		}
	}

	public float floatValue
	{
		get
		{
			return this.celsius;
		}
	}

	protected void Awake()
	{
		if (this.celsius == 0f)
		{
			this.celsius = 20f;
		}
		this.defaultCelsius = this.celsius;
		this.wasAboveThreshold = false;
	}

	protected void OnEnable()
	{
		if (this.cachedTransform == null)
		{
			this.cachedTransform = base.transform;
		}
		this.ResolveOwnerRig();
		this.ApplyCooldownWhileDisabled();
		this.RestoreThresholdState();
		ThermalManager.Register(this);
	}

	protected void OnDisable()
	{
		this.wasAboveWhenDisabled = this.wasAboveThreshold;
		this.wasAboveThreshold = false;
		this.disabledTime = Time.time;
		ThermalManager.Unregister(this);
	}

	private void ApplyCooldownWhileDisabled()
	{
		if (this.disabledTime < 0f)
		{
			return;
		}
		float num = Time.time - this.disabledTime;
		this.disabledTime = -1f;
		if (num <= 0f)
		{
			return;
		}
		float num2 = 20f;
		this.celsius = num2 + (this.celsius - num2) * Mathf.Exp(-this.conductivity * num);
	}

	private void RestoreThresholdState()
	{
		if (this.wasAboveWhenDisabled && this.celsius < this.temperatureThreshold)
		{
			this.wasAboveThreshold = true;
		}
		this.wasAboveWhenDisabled = false;
	}

	public void ResetToDefaultState()
	{
		this.celsius = this.defaultCelsius;
		this.wasAboveThreshold = false;
		this.disabledTime = -1f;
		this.wasAboveWhenDisabled = false;
	}

	private void ResolveOwnerRig()
	{
		if (!this.ignoreOwnBodyHeat)
		{
			this.ownerRig = null;
			return;
		}
		this.ownerRig = ((this.spawnedRig != null) ? this.spawnedRig : base.GetComponentInParent<VRRig>(true));
	}

	public bool IsSpawned { get; set; }

	public ECosmeticSelectSide CosmeticSelectedSide { get; set; }

	public void OnSpawn(VRRig rig)
	{
		this.spawnedRig = rig;
		this.ResolveOwnerRig();
	}

	public void OnDespawn()
	{
		this.spawnedRig = null;
		this.ResolveOwnerRig();
	}

	public float radius = 0.2f;

	[Tooltip("How fast the temperature should change overtime. 1.0 would be instantly.")]
	public float conductivity = 0.3f;

	public ContinuousPropertyArray continuousProperties;

	[Tooltip("Optional: Fire events if temperature goes below or above this threshold - Celsius")]
	public float temperatureThreshold;

	[Tooltip("Exclude these thermal sources from impacting this receiver")]
	public List<ThermalSourceVolume> exclusionSources = new List<ThermalSourceVolume>();

	[Tooltip("Ignore the body heat of the gorilla this receiver is attached to (e.g. worn glasses shouldn't fog from their own wearer being tagged). Other gorillas' body heat still applies.")]
	public bool ignoreOwnBodyHeat;

	[Space]
	public UnityEvent OnAboveThreshold;

	public UnityEvent OnBelowThreshold;

	[DebugOption]
	public float celsius;

	public bool wasAboveThreshold;

	private float defaultCelsius;

	[NonSerialized]
	internal int managerIndex = -1;

	[NonSerialized]
	internal Transform cachedTransform;

	[NonSerialized]
	private float disabledTime = -1f;

	[NonSerialized]
	private bool wasAboveWhenDisabled;

	[NonSerialized]
	internal VRRig ownerRig;

	[NonSerialized]
	private VRRig spawnedRig;
}
