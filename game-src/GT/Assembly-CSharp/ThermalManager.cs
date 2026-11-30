using System;
using System.Collections.Generic;
using GorillaTag.Cosmetics;
using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(-100)]
public class ThermalManager : MonoBehaviour, IGorillaSliceableSimple
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		ThermalManager.sources.Clear();
		ThermalManager.receivers.Clear();
		ThermalManager.instance = null;
	}

	public void OnEnable()
	{
		if (ThermalManager.instance != null && ThermalManager.instance != this)
		{
			Debug.LogError("ThermalManager already exists!");
			return;
		}
		ThermalManager.instance = this;
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
		this.lastTime = Time.time;
	}

	public void OnDisable()
	{
		if (ThermalManager.instance != this)
		{
			return;
		}
		ThermalManager.instance = null;
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
	}

	public void SliceUpdate()
	{
		float time = Time.time;
		float num = time - this.lastTime;
		this.lastTime = time;
		int num2 = ThermalManager.CacheSources();
		for (int i = ThermalManager.receivers.Count - 1; i >= 0; i--)
		{
			if (i < ThermalManager.receivers.Count)
			{
				ThermalReceiver thermalReceiver = ThermalManager.receivers[i];
				Transform cachedTransform = thermalReceiver.cachedTransform;
				Vector3 position = cachedTransform.position;
				float num3 = thermalReceiver.radius * Mathf.Abs(cachedTransform.lossyScale.x);
				bool flag = thermalReceiver.exclusionSources.Count > 0;
				VRRig vrrig = (thermalReceiver.ignoreOwnBodyHeat ? thermalReceiver.ownerRig : null);
				bool flag2 = vrrig != null;
				float num4 = 20f;
				for (int j = 0; j < num2; j++)
				{
					ref ThermalManager.SourceData ptr = ref ThermalManager._sourceData[j];
					float num5 = ptr.reach + num3;
					float sqrMagnitude = (ptr.position - position).sqrMagnitude;
					if (sqrMagnitude <= num5 * num5 && (!ptr.hasExclusions || !ptr.source.exclusionReceivers.Contains(thermalReceiver)) && (!flag || !thermalReceiver.exclusionSources.Contains(ptr.source)) && (!flag2 || ptr.bodyHeatRig != vrrig))
					{
						float num6 = Mathf.Sqrt(sqrMagnitude) - num3;
						float num7 = ((ptr.outer > ptr.inner) ? (1f - Mathf.InverseLerp(ptr.inner, ptr.outer, num6)) : ((num6 <= ptr.inner) ? 1f : 0f));
						num4 += ptr.celsiusDelta * num7;
					}
				}
				float num8 = 1f - Mathf.Exp(-thermalReceiver.conductivity * num);
				thermalReceiver.celsius = Mathf.Lerp(thermalReceiver.celsius, num4, num8);
				ContinuousPropertyArray continuousProperties = thermalReceiver.continuousProperties;
				if (continuousProperties != null)
				{
					continuousProperties.ApplyAll(thermalReceiver.celsius);
				}
				if (!thermalReceiver.wasAboveThreshold && thermalReceiver.celsius > thermalReceiver.temperatureThreshold)
				{
					thermalReceiver.wasAboveThreshold = true;
					UnityEvent onAboveThreshold = thermalReceiver.OnAboveThreshold;
					if (onAboveThreshold != null)
					{
						onAboveThreshold.Invoke();
					}
				}
				else if (thermalReceiver.wasAboveThreshold && thermalReceiver.celsius < thermalReceiver.temperatureThreshold)
				{
					thermalReceiver.wasAboveThreshold = false;
					UnityEvent onBelowThreshold = thermalReceiver.OnBelowThreshold;
					if (onBelowThreshold != null)
					{
						onBelowThreshold.Invoke();
					}
				}
			}
		}
	}

	private static int CacheSources()
	{
		int count = ThermalManager.sources.Count;
		if (ThermalManager._sourceData.Length < count)
		{
			Array.Resize<ThermalManager.SourceData>(ref ThermalManager._sourceData, Mathf.NextPowerOfTwo(count));
		}
		int num = 0;
		for (int i = 0; i < count; i++)
		{
			ThermalSourceVolume thermalSourceVolume = ThermalManager.sources[i];
			float num2 = thermalSourceVolume.celsius - 20f;
			if (num2 > 0f)
			{
				Transform cachedTransform = thermalSourceVolume.cachedTransform;
				float num3 = Mathf.Abs(cachedTransform.lossyScale.x);
				float num4 = thermalSourceVolume.innerRadius * num3;
				float num5 = thermalSourceVolume.outerRadius * num3;
				ThermalManager.SourceData[] sourceData = ThermalManager._sourceData;
				int num6 = num++;
				sourceData[num6].source = thermalSourceVolume;
				sourceData[num6].position = cachedTransform.position;
				sourceData[num6].inner = num4;
				sourceData[num6].outer = num5;
				sourceData[num6].reach = ((num5 > num4) ? num5 : num4);
				sourceData[num6].celsiusDelta = num2;
				sourceData[num6].hasExclusions = thermalSourceVolume.exclusionReceivers.Count > 0;
				sourceData[num6].bodyHeatRig = thermalSourceVolume.bodyHeatRig;
			}
		}
		return num;
	}

	public static void Register(ThermalSourceVolume source)
	{
		if (source.managerIndex >= 0)
		{
			return;
		}
		source.managerIndex = ThermalManager.sources.Count;
		ThermalManager.sources.Add(source);
	}

	public static void Unregister(ThermalSourceVolume source)
	{
		int managerIndex = source.managerIndex;
		if (managerIndex < 0)
		{
			return;
		}
		int num = ThermalManager.sources.Count - 1;
		ThermalSourceVolume thermalSourceVolume = ThermalManager.sources[num];
		ThermalManager.sources[managerIndex] = thermalSourceVolume;
		thermalSourceVolume.managerIndex = managerIndex;
		ThermalManager.sources.RemoveAt(num);
		source.managerIndex = -1;
	}

	public static void Register(ThermalReceiver receiver)
	{
		if (receiver.managerIndex >= 0)
		{
			return;
		}
		receiver.managerIndex = ThermalManager.receivers.Count;
		ThermalManager.receivers.Add(receiver);
	}

	public static void Unregister(ThermalReceiver receiver)
	{
		int managerIndex = receiver.managerIndex;
		if (managerIndex < 0)
		{
			return;
		}
		int num = ThermalManager.receivers.Count - 1;
		ThermalReceiver thermalReceiver = ThermalManager.receivers[num];
		ThermalManager.receivers[managerIndex] = thermalReceiver;
		thermalReceiver.managerIndex = managerIndex;
		ThermalManager.receivers.RemoveAt(num);
		receiver.managerIndex = -1;
	}

	public static readonly List<ThermalSourceVolume> sources = new List<ThermalSourceVolume>(256);

	public static readonly List<ThermalReceiver> receivers = new List<ThermalReceiver>(256);

	internal const float k_roomTemperature = 20f;

	[NonSerialized]
	private static ThermalManager instance;

	private float lastTime;

	private static ThermalManager.SourceData[] _sourceData = new ThermalManager.SourceData[256];

	private struct SourceData
	{
		public ThermalSourceVolume source;

		public Vector3 position;

		public float inner;

		public float outer;

		public float reach;

		public float celsiusDelta;

		public bool hasExclusions;

		public VRRig bodyHeatRig;
	}
}
