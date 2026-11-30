using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;

[AddComponentMenu("GorillaTag/Game Entity/Game Lighting Manager")]
public class GameLightingManager : MonoBehaviourTick, IGorillaSliceableSimple
{
	public bool IsDynamicLightingEnabled
	{
		get
		{
			return this.customVertexLightingEnabled;
		}
	}

	private static uint PackHalf2(float a, float b)
	{
		return (uint)((int)Mathf.FloatToHalf(a) | ((int)Mathf.FloatToHalf(b) << 16));
	}

	private void Awake()
	{
		this.InitData();
		base.StartCoroutine(this.Preheat());
	}

	public void InitData()
	{
		GameLightingManager.instance = this;
		this.gameLights = new List<GameLight>(512);
		this.sortKeys = new float[512];
		this.sortValues = new GameLight[512];
		this.lightData = new NativeArray<GameLightingManager.LightDataPacked>(100, Allocator.Persistent, NativeArrayOptions.ClearMemory);
		this.lightDataLegacy = new NativeArray<GameLightingManager.LightDataLegacy>(100, Allocator.Persistent, NativeArrayOptions.ClearMemory);
		int num = 4096;
		this.gridCounts = new uint[num];
		this.gridIndices = new uint[num * 10];
		this.gridDistancesSqr = new float[num * 10];
		if (SystemInfo.supportsComputeShaders)
		{
			this.lightDataBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 100, UnsafeUtility.SizeOf<GameLightingManager.LightDataPacked>());
			this.lightDataBufferLegacy = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 100, UnsafeUtility.SizeOf<GameLightingManager.LightDataLegacy>());
			this.gridCountsBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, num, 4);
			this.gridIndicesBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, num * 10, 4);
			Shader.SetGlobalBuffer(GameLightingManager._shaderPropId_LightGridCounts, this.gridCountsBuffer);
			Shader.SetGlobalBuffer(GameLightingManager._shaderPropId_LightGridIndices, this.gridIndicesBuffer);
			Shader.SetGlobalInteger(GameLightingManager._shaderPropId_LightGrid_CellCapacity, 10);
		}
		else
		{
			Debug.LogWarning("GameLightingManager: Compute shaders are not supported on this platform " + string.Format("(graphicsDeviceType={0}). Dynamic game lights will not be rendered.", SystemInfo.graphicsDeviceType), this);
		}
		this.nextLightUpdate = 0;
		this.ClearGameLights();
		this.SetDesaturateAndTintEnabled(false, Color.black);
		this.SetAmbientLightDynamic(Color.black);
		this.SetCustomDynamicLightingEnabled(false);
		this.SetMaxLights(50);
	}

	private IEnumerator Preheat()
	{
		yield return null;
		this.SetCustomDynamicLightingEnabled(true);
		yield return null;
		this.SetCustomDynamicLightingEnabled(false);
		yield break;
	}

	private void OnDestroy()
	{
		this.Destroy();
	}

	public void Destroy()
	{
		this.ClearGameLights();
		this.SetDesaturateAndTintEnabled(false, Color.black);
		this.SetAmbientLightDynamic(Color.black);
		this.SetCustomDynamicLightingEnabled(false);
		GraphicsBuffer graphicsBuffer = this.lightDataBuffer;
		if (graphicsBuffer != null)
		{
			graphicsBuffer.Dispose();
		}
		if (this.lightData.IsCreated)
		{
			this.lightData.Dispose();
		}
		GraphicsBuffer graphicsBuffer2 = this.lightDataBufferLegacy;
		if (graphicsBuffer2 != null)
		{
			graphicsBuffer2.Dispose();
		}
		if (this.lightDataLegacy.IsCreated)
		{
			this.lightDataLegacy.Dispose();
		}
		GraphicsBuffer graphicsBuffer3 = this.gridCountsBuffer;
		if (graphicsBuffer3 != null)
		{
			graphicsBuffer3.Dispose();
		}
		GraphicsBuffer graphicsBuffer4 = this.gridIndicesBuffer;
		if (graphicsBuffer4 == null)
		{
			return;
		}
		graphicsBuffer4.Dispose();
	}

	public new void OnEnable()
	{
		base.OnEnable();
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	public new void OnDisable()
	{
		base.OnDisable();
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	public void ZoneEnableCustomDynamicLighting(bool enable)
	{
		if (enable)
		{
			if (this.zoneDynamicLightingEnableCount == 0)
			{
				this.SetCustomDynamicLightingEnabled(true);
			}
			this.zoneDynamicLightingEnableCount++;
			return;
		}
		this.zoneDynamicLightingEnableCount--;
		if (this.zoneDynamicLightingEnableCount == 0)
		{
			this.SetCustomDynamicLightingEnabled(false);
		}
		if (this.zoneDynamicLightingEnableCount < 0)
		{
			Debug.LogErrorFormat("Zone Dynamic Lighting Ref count is {0} and should never be less that 0", new object[] { this.zoneDynamicLightingEnableCount });
			this.zoneDynamicLightingEnableCount = 0;
		}
	}

	public void SetCustomDynamicLightingEnabled(bool enable)
	{
		this.customVertexLightingEnabled = enable;
		if (this.customVertexLightingEnabled)
		{
			Shader.EnableKeyword("_ZONE_DYNAMIC_LIGHTS__CUSTOMVERTEX");
			return;
		}
		Shader.DisableKeyword("_ZONE_DYNAMIC_LIGHTS__CUSTOMVERTEX");
	}

	public void ToggleCustomDynamicLightingEnabled()
	{
		this.SetCustomDynamicLightingEnabled(!this.customVertexLightingEnabled);
	}

	public void SetAmbientLightDynamic(Color color)
	{
		Shader.SetGlobalColor(GameLightingManager._shaderPropId_GameLight_Ambient_Color, color);
	}

	public void SetMaxLights(int maxLights)
	{
		maxLights = Mathf.Min(maxLights, 100);
		this.maxUseTestLights = maxLights;
		Shader.SetGlobalInteger(GameLightingManager._shaderPropId_GameLight_UseMaxLights, maxLights);
	}

	public void SetDesaturateAndTintEnabled(bool enable, Color tint)
	{
		Shader.SetGlobalColor(GameLightingManager._shaderPropId_DesaturateAndTint_TintColor, tint);
		Shader.SetGlobalFloat(GameLightingManager._shaderPropId_DesaturateAndTint_TintAmount, enable ? 1f : 0f);
		this.desaturateAndTintEnabled = enable;
	}

	public void SliceUpdate()
	{
		if (this.skipNextSlice)
		{
			this.skipNextSlice = false;
			return;
		}
		this.immediateSort = false;
		this.SortLights();
	}

	public void SortLights()
	{
		int count = this.gameLights.Count;
		if (count <= this.maxUseTestLights)
		{
			if (this.customVertexLightingEnabled)
			{
				int num = this.PartitionGlobalLightsToFront(count);
				this.BuildAndUploadLightGrid(num, count);
			}
			return;
		}
		if (this.mainCameraTransform == null)
		{
			this.mainCameraTransform = Camera.main.transform;
		}
		Vector3 position = this.mainCameraTransform.position;
		if (this.sortKeys == null || this.sortKeys.Length < count)
		{
			int num2 = Mathf.Max(count, (this.sortKeys != null) ? (this.sortKeys.Length * 2) : 64);
			this.sortKeys = new float[num2];
			this.sortValues = new GameLight[num2];
		}
		int num3 = 0;
		for (int i = 0; i < count; i++)
		{
			GameLight gameLight = this.gameLights[i];
			if (gameLight == null || gameLight.light == null)
			{
				this.sortKeys[i] = float.MaxValue;
			}
			else if (GameLightingManager.IsGlobalLight(gameLight))
			{
				this.sortKeys[i] = float.MinValue;
				num3++;
			}
			else
			{
				float num4 = Mathf.Clamp(gameLight.cachedColorAndIntensity.x + gameLight.cachedColorAndIntensity.y + gameLight.cachedColorAndIntensity.z, 0.01f, 6f);
				Vector3 vector = position - gameLight.cachedPosition;
				this.sortKeys[i] = (vector.x * vector.x + vector.y * vector.y + vector.z * vector.z) / num4;
			}
			this.sortValues[i] = gameLight;
		}
		Array.Sort<float, GameLight>(this.sortKeys, this.sortValues, 0, count);
		for (int j = 0; j < count; j++)
		{
			this.gameLights[j] = this.sortValues[j];
		}
		if (this.customVertexLightingEnabled)
		{
			int num5 = Mathf.Min(count, this.maxUseTestLights);
			this.BuildAndUploadLightGrid(Mathf.Min(num3, num5), num5);
		}
	}

	private static float ComputeInfluenceRadiusSqr(GameLight gl)
	{
		float num = ((gl.applyRange && gl.light.range > 0f) ? (0.005f / gl.light.range) : 0.005f);
		return 1f / num;
	}

	private static bool IsGlobalLight(GameLight gl)
	{
		return GameLightingManager.ComputeInfluenceRadiusSqr(gl) >= 400f;
	}

	private int PartitionGlobalLightsToFront(int count)
	{
		int num = 0;
		for (int i = 0; i < count; i++)
		{
			GameLight gameLight = this.gameLights[i];
			if (gameLight != null && gameLight.light != null && GameLightingManager.IsGlobalLight(gameLight))
			{
				if (i != num)
				{
					this.gameLights[i] = this.gameLights[num];
					this.gameLights[num] = gameLight;
				}
				num++;
			}
		}
		return num;
	}

	public override void Tick()
	{
		this.RefreshLightData();
	}

	private void RefreshLightData()
	{
		if (this.lightDataBuffer == null)
		{
			return;
		}
		if (this.customVertexLightingEnabled)
		{
			int num = 10;
			if (this.immediateSort)
			{
				this.immediateSort = false;
				this.skipNextSlice = true;
				this.CacheAllLightData();
				this.SortLights();
				num = this.maxUseTestLights;
			}
			else
			{
				int num2 = 5;
				this.CacheLightDataForNonCloseLights(num2);
			}
			this.PullLightData(num);
			int num3 = Mathf.Min(this.gameLights.Count, this.maxUseTestLights);
			if (num3 > 0)
			{
				bool flag = CustomMapLoader.IsMapLoaded();
				this.lightDataBuffer.SetData<GameLightingManager.LightDataPacked>(this.lightData, 0, 0, num3);
				if (flag)
				{
					this.lightDataBufferLegacy.SetData<GameLightingManager.LightDataLegacy>(this.lightDataLegacy);
				}
				Shader.SetGlobalBuffer(GameLightingManager._shaderPropId_GameLight_LightsPacked, this.lightDataBuffer);
				if (flag)
				{
					Shader.SetGlobalBuffer(GameLightingManager._shaderPropId_GameLight_Lights, this.lightDataBufferLegacy);
				}
				Shader.SetGlobalInteger(GameLightingManager._shaderPropId_GameLight_UseMaxLights, num3);
			}
		}
	}

	public void CacheAllLightData()
	{
		for (int i = 0; i < this.gameLights.Count; i++)
		{
			GameLight gameLight = this.gameLights[i];
			if (gameLight != null && gameLight.light != null)
			{
				gameLight.cachedPosition = gameLight.transform.position;
				gameLight.cachedColorAndIntensity = (float)gameLight.intensityMult * gameLight.light.intensity * (gameLight.negativeLight ? (-1f) : 1f) * gameLight.light.color;
			}
		}
	}

	private void BuildAndUploadLightGrid(int globalCount, int activeCount)
	{
		if (this.gridCountsBuffer == null)
		{
			return;
		}
		this.activeGlobalLightCount = Mathf.Clamp(globalCount, 0, Mathf.Max(activeCount, 0));
		int num = this.activeGlobalLightCount;
		Vector3 vector = Vector3.zero;
		Vector3 vector2 = Vector3.zero;
		bool flag = false;
		float num2 = 0f;
		for (int i = num; i < activeCount; i++)
		{
			GameLight gameLight = this.gameLights[i];
			if (!(gameLight == null) && !(gameLight.light == null))
			{
				Vector3 cachedPosition = gameLight.cachedPosition;
				if (!flag)
				{
					vector = cachedPosition;
					vector2 = cachedPosition;
					flag = true;
				}
				else
				{
					vector = Vector3.Min(vector, cachedPosition);
					vector2 = Vector3.Max(vector2, cachedPosition);
				}
				float num3 = GameLightingManager.ComputeInfluenceRadiusSqr(gameLight);
				if (num3 > num2)
				{
					num2 = num3;
				}
			}
		}
		float num4 = Mathf.Sqrt(num2);
		Vector3 vector3 = new Vector3(num4, num4, num4);
		vector -= vector3;
		vector2 += vector3;
		Vector3 vector4 = vector2 - vector;
		float num5 = Mathf.Max(vector4.x, Mathf.Max(vector4.y, vector4.z));
		float num6 = Mathf.Max(num4, num5 / 16f);
		num6 = Mathf.Max(num6, 0.0001f);
		float num7 = 1f / num6;
		int num8 = (flag ? Mathf.Clamp(Mathf.CeilToInt(vector4.x * num7), 1, 16) : 4);
		int num9 = (flag ? Mathf.Clamp(Mathf.CeilToInt(vector4.y * num7), 1, 16) : 4);
		int num10 = (flag ? Mathf.Clamp(Mathf.CeilToInt(vector4.z * num7), 1, 16) : 4);
		int num11 = num8 * num9 * num10;
		Array.Clear(this.gridCounts, 0, num11);
		if (flag)
		{
			for (int j = num; j < activeCount; j++)
			{
				GameLight gameLight2 = this.gameLights[j];
				if (!(gameLight2 == null) && !(gameLight2.light == null))
				{
					Vector3 cachedPosition2 = gameLight2.cachedPosition;
					float num12 = Mathf.Sqrt(GameLightingManager.ComputeInfluenceRadiusSqr(gameLight2));
					int num13 = Mathf.Clamp(Mathf.FloorToInt((cachedPosition2.x - num12 - vector.x) * num7), 0, num8 - 1);
					int num14 = Mathf.Clamp(Mathf.FloorToInt((cachedPosition2.x + num12 - vector.x) * num7), 0, num8 - 1);
					int num15 = Mathf.Clamp(Mathf.FloorToInt((cachedPosition2.y - num12 - vector.y) * num7), 0, num9 - 1);
					int num16 = Mathf.Clamp(Mathf.FloorToInt((cachedPosition2.y + num12 - vector.y) * num7), 0, num9 - 1);
					int num17 = Mathf.Clamp(Mathf.FloorToInt((cachedPosition2.z - num12 - vector.z) * num7), 0, num10 - 1);
					int num18 = Mathf.Clamp(Mathf.FloorToInt((cachedPosition2.z + num12 - vector.z) * num7), 0, num10 - 1);
					for (int k = num17; k <= num18; k++)
					{
						for (int l = num15; l <= num16; l++)
						{
							for (int m = num13; m <= num14; m++)
							{
								int num19 = m + num8 * (l + num9 * k);
								int num20 = num19 * 10;
								Vector3 vector5 = new Vector3(vector.x + ((float)m + 0.5f) * num6, vector.y + ((float)l + 0.5f) * num6, vector.z + ((float)k + 0.5f) * num6);
								float sqrMagnitude = (cachedPosition2 - vector5).sqrMagnitude;
								uint num21 = this.gridCounts[num19];
								if (num21 < 10U)
								{
									this.gridIndices[num20 + (int)num21] = (uint)j;
									this.gridDistancesSqr[num20 + (int)num21] = sqrMagnitude;
									this.gridCounts[num19] = num21 + 1U;
								}
								else
								{
									int num22 = -1;
									float num23 = sqrMagnitude;
									for (int n = 0; n < 10; n++)
									{
										if (this.gridDistancesSqr[num20 + n] > num23)
										{
											num23 = this.gridDistancesSqr[num20 + n];
											num22 = n;
										}
									}
									if (num22 >= 0)
									{
										this.gridIndices[num20 + num22] = (uint)j;
										this.gridDistancesSqr[num20 + num22] = sqrMagnitude;
									}
								}
							}
						}
					}
				}
			}
		}
		this.gridCountsBuffer.SetData(this.gridCounts, 0, 0, num11);
		this.gridIndicesBuffer.SetData(this.gridIndices, 0, 0, num11 * 10);
		Shader.SetGlobalVector(GameLightingManager._shaderPropId_LightGrid_Origin, new Vector4(vector.x, vector.y, vector.z, 0f));
		Shader.SetGlobalFloat(GameLightingManager._shaderPropId_LightGrid_InvCellSize, num7);
		Shader.SetGlobalVector(GameLightingManager._shaderPropId_LightGrid_Dims, new Vector4((float)num8, (float)num9, (float)num10, 0f));
		Shader.SetGlobalInteger(GameLightingManager._shaderPropId_GameLight_GlobalLightCount, this.activeGlobalLightCount);
	}

	public void CacheLightDataForNonCloseLights(int numLightsToUpdateCache)
	{
		int num = this.gameLights.Count - this.maxUseTestLights;
		if (num <= 0)
		{
			return;
		}
		for (int i = 0; i < numLightsToUpdateCache; i++)
		{
			this.nextLightCacheUpdate = (this.nextLightCacheUpdate + 1) % num;
			GameLight gameLight = this.gameLights[this.maxUseTestLights + this.nextLightCacheUpdate];
			if (gameLight != null && gameLight.light != null)
			{
				gameLight.cachedPosition = gameLight.transform.position;
				gameLight.cachedColorAndIntensity = (float)gameLight.intensityMult * gameLight.light.intensity * (gameLight.negativeLight ? (-1f) : 1f) * gameLight.light.color;
			}
		}
	}

	public void PullLightData(int numLightsToPull)
	{
		for (int i = 0; i < this.maxUseTestLights; i++)
		{
			if (i < this.gameLights.Count && this.gameLights[i] != null && this.gameLights[i].isHighPriorityPlayerLight)
			{
				this.GetFromLight(i, i);
			}
		}
		for (int j = 0; j < numLightsToPull; j++)
		{
			this.nextLightUpdate = (this.nextLightUpdate + 1) % this.maxUseTestLights;
			if (this.nextLightUpdate < this.gameLights.Count)
			{
				this.GetFromLight(this.nextLightUpdate, this.nextLightUpdate);
				if (this.gameLights[this.nextLightUpdate] != null && this.gameLights[this.nextLightUpdate].isHighPriorityPlayerLight)
				{
				}
			}
			else
			{
				this.ResetLight(this.nextLightUpdate);
			}
		}
	}

	public int AddGameLight(GameLight light, bool ignoreUnityLightDisable = false)
	{
		if (light == null || !light.gameObject.activeInHierarchy || light.light == null || !light.light.enabled)
		{
			return -1;
		}
		if (light.IsRegistered)
		{
			return -1;
		}
		if (!ignoreUnityLightDisable)
		{
			light.light.enabled = false;
		}
		this.gameLights.Add(light);
		this.immediateSort = true;
		return this.gameLights.Count - 1;
	}

	public void RemoveGameLight(GameLight light, bool ignoreUnityLightDisable = false)
	{
		if (!ignoreUnityLightDisable && light != null && light.light != null)
		{
			light.light.enabled = true;
		}
		if (light != null)
		{
			light.lightId = -1;
		}
		int num = this.gameLights.IndexOf(light);
		if (num >= 0)
		{
			this.gameLights.RemoveAt(num);
			if (CustomMapLoader.IsMapLoaded())
			{
				int count = this.gameLights.Count;
				if (count < 100)
				{
					this.lightDataLegacy[count] = default(GameLightingManager.LightDataLegacy);
				}
			}
		}
	}

	public void ClearGameLights()
	{
		if (this.gameLights != null)
		{
			this.gameLights.Clear();
		}
		if (this.lightDataBuffer == null)
		{
			return;
		}
		for (int i = 0; i < 100; i++)
		{
			this.ResetLight(i);
		}
		this.lightDataBuffer.SetData<GameLightingManager.LightDataPacked>(this.lightData);
		Shader.SetGlobalBuffer(GameLightingManager._shaderPropId_GameLight_LightsPacked, this.lightDataBuffer);
		if (CustomMapLoader.IsMapLoaded())
		{
			this.lightDataBufferLegacy.SetData<GameLightingManager.LightDataLegacy>(this.lightDataLegacy);
			Shader.SetGlobalBuffer(GameLightingManager._shaderPropId_GameLight_Lights, this.lightDataBufferLegacy);
		}
	}

	public void GetFromLight(int lightIndex, int gameLightIndex)
	{
		if (this.lightDataBuffer == null)
		{
			return;
		}
		GameLight gameLight = null;
		if (gameLightIndex >= 0 && gameLightIndex < this.gameLights.Count)
		{
			gameLight = this.gameLights[gameLightIndex];
		}
		if (gameLight == null || gameLight.light == null)
		{
			return;
		}
		gameLight.cachedPosition = gameLight.transform.position;
		gameLight.cachedColorAndIntensity = (float)gameLight.intensityMult * gameLight.light.intensity * (gameLight.negativeLight ? (-1f) : 1f) * gameLight.light.color;
		if (gameLight.applyRange && gameLight.light.range > 0f)
		{
			gameLight.range = 0.005f / gameLight.light.range;
		}
		Vector3 cachedPosition = gameLight.cachedPosition;
		Vector4 cachedColorAndIntensity = gameLight.cachedColorAndIntensity;
		this.lightData[lightIndex] = new GameLightingManager.LightDataPacked
		{
			posXY = GameLightingManager.PackHalf2(cachedPosition.x, cachedPosition.y),
			posZW = GameLightingManager.PackHalf2(cachedPosition.z, 1f),
			colorRG = GameLightingManager.PackHalf2(cachedColorAndIntensity.x, cachedColorAndIntensity.y),
			colorBA = GameLightingManager.PackHalf2(cachedColorAndIntensity.z, cachedColorAndIntensity.w),
			range = gameLight.range
		};
		this.lightDataLegacy[lightIndex] = new GameLightingManager.LightDataLegacy
		{
			position = new float4(cachedPosition.x, cachedPosition.y, cachedPosition.z, 1f),
			color = new float4(cachedColorAndIntensity.x, cachedColorAndIntensity.y, cachedColorAndIntensity.z, cachedColorAndIntensity.w),
			direction = float4.zero
		};
	}

	private void ResetLight(int lightIndex)
	{
		this.lightData[lightIndex] = default(GameLightingManager.LightDataPacked);
		this.lightDataLegacy[lightIndex] = default(GameLightingManager.LightDataLegacy);
	}

	public Light GR_NearsightedDimLight
	{
		get
		{
			return this._GR_NearsightedDimLight;
		}
	}

	[OnEnterPlay_SetNull]
	public static volatile GameLightingManager instance;

	public const int MAX_VERTEX_LIGHTS = 100;

	public const int USE_MAX_VERTEX_LIGHTS = 50;

	public const int MAX_UPDATE_LIGHTS_PER_FRAME = 10;

	public Transform testLightsCenter;

	[ColorUsage(true, true)]
	public Color testAmbience = Color.black;

	[ColorUsage(true, true)]
	public Color testLightColor = Color.white;

	public float testLightBrightness = 10f;

	public float testLightRadius = 2f;

	public int maxUseTestLights = 1;

	[SerializeField]
	private List<GameLight> gameLights;

	private bool customVertexLightingEnabled;

	private bool desaturateAndTintEnabled;

	private Transform mainCameraTransform;

	private int zoneDynamicLightingEnableCount;

	private float[] sortKeys;

	private GameLight[] sortValues;

	private NativeArray<GameLightingManager.LightDataPacked> lightData;

	private NativeArray<GameLightingManager.LightDataLegacy> lightDataLegacy;

	private GraphicsBuffer lightDataBuffer;

	private GraphicsBuffer lightDataBufferLegacy;

	private const int GRID_CELL_CAPACITY = 10;

	private const int GRID_MAX_DIM = 16;

	private const int GRID_MIN_DIM = 4;

	private const float GLOBAL_LIGHT_RADIUS_THRESHOLD = 20f;

	private const float GLOBAL_LIGHT_RADIUS_THRESHOLD_SQR = 400f;

	private GraphicsBuffer gridCountsBuffer;

	private GraphicsBuffer gridIndicesBuffer;

	private uint[] gridCounts;

	private uint[] gridIndices;

	private float[] gridDistancesSqr;

	private int activeGlobalLightCount;

	private bool skipNextSlice;

	private bool immediateSort;

	private int nextLightUpdate;

	private int nextLightCacheUpdate;

	[SerializeField]
	private Light _GR_NearsightedDimLight;

	private static readonly int _shaderPropId_GameLight_UseMaxLights = Shader.PropertyToID("_GT_GameLight_UseMaxLights");

	private static readonly int _shaderPropId_GameLight_GlobalLightCount = Shader.PropertyToID("_GT_GameLight_GlobalLightCount");

	private static readonly int _shaderPropId_LightGridCounts = Shader.PropertyToID("_GT_LightGridCounts");

	private static readonly int _shaderPropId_LightGridIndices = Shader.PropertyToID("_GT_LightGridIndices");

	private static readonly int _shaderPropId_LightGrid_Origin = Shader.PropertyToID("_GT_LightGrid_Origin");

	private static readonly int _shaderPropId_LightGrid_InvCellSize = Shader.PropertyToID("_GT_LightGrid_InvCellSize");

	private static readonly int _shaderPropId_LightGrid_Dims = Shader.PropertyToID("_GT_LightGrid_Dims");

	private static readonly int _shaderPropId_LightGrid_CellCapacity = Shader.PropertyToID("_GT_LightGrid_CellCapacity");

	private static readonly int _shaderPropId_DesaturateAndTint_TintColor = Shader.PropertyToID("_GT_DesaturateAndTint_TintColor");

	private static readonly int _shaderPropId_DesaturateAndTint_TintAmount = Shader.PropertyToID("_GT_DesaturateAndTint_TintAmount");

	private static readonly int _shaderPropId_GameLight_Ambient_Color = Shader.PropertyToID("_GT_GameLight_Ambient_Color");

	private static readonly int _shaderPropId_GameLight_Lights = Shader.PropertyToID("_GT_GameLight_Lights");

	private static readonly int _shaderPropId_GameLight_LightsPacked = Shader.PropertyToID("_GT_GameLight_LightsPacked");

	private struct LightInput
	{
		public Color color;

		public float intensity;

		public float intensityMult;
	}

	private struct LightDataPacked
	{
		public uint posXY;

		public uint posZW;

		public uint colorRG;

		public uint colorBA;

		public float range;
	}

	private struct LightDataLegacy
	{
		public float4 position;

		public float4 color;

		public float4 direction;
	}
}
