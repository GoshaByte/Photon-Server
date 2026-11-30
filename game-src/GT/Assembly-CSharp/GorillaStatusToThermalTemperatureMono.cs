using System;
using GorillaExtensions;
using GorillaTag;
using GorillaTag.CosmeticSystem;
using UnityEngine;

public class GorillaStatusToThermalTemperatureMono : MonoBehaviour, ISpawnable
{
	public bool hasRig { get; private set; }

	public VRRig rig
	{
		get
		{
			return this.m_rig;
		}
	}

	protected void Awake()
	{
		this.hasRig = this.m_rig != null;
		if (this.m_thermalSourceVolume != null)
		{
			this.m_thermalSourceVolume.bodyHeatRig = this.m_rig;
		}
	}

	protected void OnEnable()
	{
		if (ApplicationQuittingState.IsQuitting)
		{
			return;
		}
		if (this.m_thermalSourceVolume == null)
		{
			GTDev.LogError<string>("[GorillaStatusToThermalTemperatureMono]  ERROR!!!  Disabling because thermal source is not assigned. Path=" + base.transform.GetPathQ(), this, null);
			base.enabled = false;
			return;
		}
		this.Subscribe();
	}

	protected void OnDisable()
	{
		if (ApplicationQuittingState.IsQuitting)
		{
			return;
		}
		this.Unsubscribe();
	}

	public void SetRig(VRRig newRig)
	{
		if (newRig == this.m_rig)
		{
			return;
		}
		this.Unsubscribe();
		this.m_rig = newRig;
		this.hasRig = newRig != null;
		if (this.m_thermalSourceVolume == null)
		{
			return;
		}
		this.m_thermalSourceVolume.bodyHeatRig = newRig;
		if (base.isActiveAndEnabled)
		{
			this.Subscribe();
		}
	}

	private void Subscribe()
	{
		if (!this.hasRig)
		{
			this.SetSourceTemperature(float.NaN);
			return;
		}
		this._InitRuntimeArray();
		if (!this._isSubscribed)
		{
			VRRig rig = this.m_rig;
			rig.OnMaterialIndexChanged = (Action<int, int>)Delegate.Combine(rig.OnMaterialIndexChanged, new Action<int, int>(this._OnMatChanged));
			this._isSubscribed = true;
		}
		this._OnMatChanged(-1, this.m_rig.setMatIndex);
	}

	private void Unsubscribe()
	{
		if (this._isSubscribed)
		{
			if (this.m_rig != null)
			{
				VRRig rig = this.m_rig;
				rig.OnMaterialIndexChanged = (Action<int, int>)Delegate.Remove(rig.OnMaterialIndexChanged, new Action<int, int>(this._OnMatChanged));
			}
			this._isSubscribed = false;
		}
		this.SetSourceTemperature(float.NaN);
	}

	private void _InitRuntimeArray()
	{
		if (this._runtimeMatIndexes_to_temperatures != null)
		{
			return;
		}
		Material[] materialsToChangeTo = this.m_rig.materialsToChangeTo;
		int num = ((materialsToChangeTo != null) ? materialsToChangeTo.Length : 0);
		float[] array = new float[num];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = float.NaN;
		}
		if (this.m_materialIndexesToTemperatures != null)
		{
			foreach (GorillaStatusToThermalTemperatureMono._MaterialIndexToTemperature materialIndexToTemperature in this.m_materialIndexesToTemperatures)
			{
				if (materialIndexToTemperature.matIndexes != null)
				{
					foreach (int num2 in materialIndexToTemperature.matIndexes)
					{
						if (num2 >= 0 && num2 < num)
						{
							array[num2] = materialIndexToTemperature.temperature;
						}
					}
				}
			}
		}
		this._runtimeMatIndexes_to_temperatures = array;
		if (!Application.isEditor)
		{
			this.m_materialIndexesToTemperatures = null;
		}
	}

	private void _OnMatChanged(int oldIndex, int newIndex)
	{
		float[] runtimeMatIndexes_to_temperatures = this._runtimeMatIndexes_to_temperatures;
		float num = ((runtimeMatIndexes_to_temperatures != null && newIndex < runtimeMatIndexes_to_temperatures.Length) ? runtimeMatIndexes_to_temperatures[newIndex] : float.NaN);
		this.SetSourceTemperature(num);
	}

	private void SetSourceTemperature(float celsius)
	{
		if (this.m_thermalSourceVolume == null)
		{
			return;
		}
		bool flag = !float.IsNaN(celsius);
		if (flag)
		{
			this.m_thermalSourceVolume.celsius = celsius;
		}
		this.m_thermalSourceVolume.enabled = flag;
	}

	public bool IsSpawned { get; set; }

	public ECosmeticSelectSide CosmeticSelectedSide { get; set; }

	public void OnSpawn(VRRig newRig)
	{
		this.SetRig(newRig);
	}

	public void OnDespawn()
	{
		this.SetRig(null);
	}

	private const string preLog = "[GorillaStatusToThermalTemperatureMono]  ";

	private const string preErr = "[GorillaStatusToThermalTemperatureMono]  ERROR!!!  ";

	[Tooltip("Should either be assigned here or via another script.")]
	[SerializeField]
	private VRRig m_rig;

	[SerializeField]
	private ThermalSourceVolume m_thermalSourceVolume;

	[SerializeField]
	private GorillaStatusToThermalTemperatureMono._MaterialIndexToTemperature[] m_materialIndexesToTemperatures;

	[DebugReadout]
	private float[] _runtimeMatIndexes_to_temperatures;

	private bool _isSubscribed;

	[Serializable]
	private struct _MaterialIndexToTemperature
	{
		public int[] matIndexes;

		public float temperature;
	}
}
