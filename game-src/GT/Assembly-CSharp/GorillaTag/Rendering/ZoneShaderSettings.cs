using System;
using GorillaExtensions;
using GT_CustomMapSupportRuntime;
using UnityEngine;

namespace GorillaTag.Rendering
{
	public class ZoneShaderSettings : MonoBehaviour, ITickSystemPost
	{
		[DebugReadout]
		public static ZoneShaderSettings defaultsInstance { get; private set; }

		public static bool hasDefaultsInstance { get; private set; }

		[DebugReadout]
		public static ZoneShaderSettings activeInstance { get; private set; }

		public static bool hasActiveInstance { get; private set; }

		public bool isActiveInstance
		{
			get
			{
				return ZoneShaderSettings.activeInstance == this;
			}
		}

		[DebugReadout]
		private float GroundFogDepthFadeSq
		{
			get
			{
				return 1f / Mathf.Max(1E-05f, this._groundFogDepthFadeSize * this._groundFogDepthFadeSize);
			}
		}

		[DebugReadout]
		private float GroundFogHeightFade
		{
			get
			{
				return 1f / Mathf.Max(1E-05f, this._groundFogHeightFadeSize);
			}
		}

		private static void SetGlobalKeyword(string keyword, bool enabled)
		{
			if (enabled)
			{
				Shader.EnableKeyword(keyword);
				return;
			}
			Shader.DisableKeyword(keyword);
		}

		public void SetZoneLiquidTypeKeywordEnum(ZoneShaderSettings.EZoneLiquidType liquidType)
		{
			ZoneShaderSettings.SetGlobalKeyword("_GLOBAL_ZONE_LIQUID_TYPE__NONE", liquidType == ZoneShaderSettings.EZoneLiquidType.None);
			ZoneShaderSettings.SetGlobalKeyword("_GLOBAL_ZONE_LIQUID_TYPE__WATER", liquidType == ZoneShaderSettings.EZoneLiquidType.Water);
			ZoneShaderSettings.SetGlobalKeyword("_GLOBAL_ZONE_LIQUID_TYPE__LAVA", liquidType == ZoneShaderSettings.EZoneLiquidType.Lava);
		}

		public void SetZoneLiquidShapeKeywordEnum(ZoneShaderSettings.ELiquidShape shape)
		{
			ZoneShaderSettings.SetGlobalKeyword("_ZONE_LIQUID_SHAPE__PLANE", shape == ZoneShaderSettings.ELiquidShape.Plane);
			ZoneShaderSettings.SetGlobalKeyword("_ZONE_LIQUID_SHAPE__CYLINDER", shape == ZoneShaderSettings.ELiquidShape.Cylinder);
		}

		private static void UpdateZoneLiquidCustomKeyword()
		{
			ZoneShaderSettings.SetGlobalKeyword("_ZONE_LIQUID_CUSTOM", ZoneShaderSettings.liquidType_previousValue == ZoneShaderSettings.EZoneLiquidType.Lava || ZoneShaderSettings.liquidShape_previousValue == ZoneShaderSettings.ELiquidShape.Cylinder);
		}

		public static int shaderParam_ZoneLiquidPosRadiusSq { get; } = Shader.PropertyToID("_ZoneLiquidPosRadiusSq");

		public static float GetWaterY()
		{
			if (!ZoneShaderSettings.hasActiveInstance || !(ZoneShaderSettings.activeInstance.resolvedWaterPlane != null))
			{
				return float.NegativeInfinity;
			}
			return ZoneShaderSettings.activeInstance.resolvedWaterPlane.position.y;
		}

		protected void Awake()
		{
			this.CacheTransformFlags();
			if (!this.CheckDefaultsInstance())
			{
				return;
			}
			if (this._activateOnAwake || ZoneShaderSettings.activeInstance == this)
			{
				this.BecomeActiveInstance(ZoneShaderSettings.activeInstance == this);
			}
		}

		protected void OnEnable()
		{
			if (ZoneShaderSettings.activeInstance == this && this.hasDynamicWaterSurfacePlane)
			{
				TickSystem<object>.AddPostTickCallback(this);
			}
		}

		protected void OnDisable()
		{
			TickSystem<object>.RemovePostTickCallback(this);
		}

		protected void OnDestroy()
		{
			if (ZoneShaderSettings.defaultsInstance == this)
			{
				ZoneShaderSettings.hasDefaultsInstance = false;
			}
			if (ZoneShaderSettings.activeInstance == this)
			{
				ZoneShaderSettings.hasActiveInstance = false;
			}
			TickSystem<object>.RemovePostTickCallback(this);
		}

		private void CacheTransformFlags()
		{
			this.hasMainWaterSurfacePlane = this.UsesOwnValue(this.mainWaterSurfacePlane_overrideMode) && this.mainWaterSurfacePlane != null;
			this.hasLiquidBottomTransform = this.UsesOwnValue(this.liquidBottomTransform_overrideMode) && this.liquidBottomTransform != null;
		}

		private bool UsesOwnValue(ZoneShaderSettings.EOverrideMode mode)
		{
			return this.isDefaultValues || mode == ZoneShaderSettings.EOverrideMode.ApplyNewValue;
		}

		private bool TryResolve<T>(ZoneShaderSettings.EOverrideMode mode, T value, T defaultValue, out T result)
		{
			if (this.UsesOwnValue(mode))
			{
				result = value;
				return true;
			}
			if (mode == ZoneShaderSettings.EOverrideMode.ApplyDefaultValue && ZoneShaderSettings.hasDefaultsInstance)
			{
				result = defaultValue;
				return true;
			}
			result = default(T);
			return false;
		}

		bool ITickSystemPost.PostTickRunning { get; set; }

		void ITickSystemPost.PostTick()
		{
			if (ZoneShaderSettings.activeInstance == this && Application.isPlaying && !ApplicationQuittingState.IsQuitting)
			{
				this.UpdateMainPlaneShaderProperty();
			}
		}

		private void ResolveLiquidTransforms()
		{
			bool flag = ZoneShaderSettings.hasDefaultsInstance && ZoneShaderSettings.defaultsInstance != null;
			this.TryResolve<Transform>(this.mainWaterSurfacePlane_overrideMode, this.hasMainWaterSurfacePlane ? this.mainWaterSurfacePlane : null, (flag && ZoneShaderSettings.defaultsInstance.hasMainWaterSurfacePlane) ? ZoneShaderSettings.defaultsInstance.mainWaterSurfacePlane : null, out this.resolvedWaterPlane);
			this.hasDynamicWaterSurfacePlane = this.resolvedWaterPlane != null && !this.resolvedWaterPlane.gameObject.isStatic;
			this.TryResolve<Transform>(this.liquidBottomTransform_overrideMode, this.hasLiquidBottomTransform ? this.liquidBottomTransform : null, (flag && ZoneShaderSettings.defaultsInstance.hasLiquidBottomTransform) ? ZoneShaderSettings.defaultsInstance.liquidBottomTransform : null, out this.resolvedLiquidBottom);
			float num;
			if (this.TryResolve<float>(this.liquidShapeRadius_overrideMode, this.liquidShapeRadius, flag ? ZoneShaderSettings.defaultsInstance.liquidShapeRadius : this.liquidShapeRadius, out num))
			{
				ZoneShaderSettings.liquidShapeRadius_previousValue = num;
			}
		}

		private void UpdateMainPlaneShaderProperty()
		{
			if (this.resolvedWaterPlane == null)
			{
				return;
			}
			Vector3 position = this.resolvedWaterPlane.position;
			Vector3 up = this.resolvedWaterPlane.up;
			Shader.SetGlobalVector(ZoneShaderSettings.shaderParam_GlobalMainWaterSurfacePlane, new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, position)));
			if (ZoneShaderSettings.liquidShape_previousValue != ZoneShaderSettings.ELiquidShape.Cylinder)
			{
				return;
			}
			if (this.resolvedLiquidBottom != null)
			{
				ZoneShaderSettings.liquidBottomPosY_previousValue = this.resolvedLiquidBottom.position.y;
			}
			Shader.SetGlobalVector(ZoneShaderSettings.shaderParam_ZoneLiquidPosRadiusSq, new Vector4(position.x, ZoneShaderSettings.liquidBottomPosY_previousValue, position.z, ZoneShaderSettings.liquidShapeRadius_previousValue * ZoneShaderSettings.liquidShapeRadius_previousValue));
		}

		private bool CheckDefaultsInstance()
		{
			if (!this.isDefaultValues)
			{
				return true;
			}
			if (ZoneShaderSettings.hasDefaultsInstance && ZoneShaderSettings.defaultsInstance != null && ZoneShaderSettings.defaultsInstance != this)
			{
				string path = ZoneShaderSettings.defaultsInstance.transform.GetPath();
				Debug.LogError(string.Concat(new string[]
				{
					"ZoneShaderSettings: Destroying conflicting defaults instance.\n- keeping: \"",
					path,
					"\"\n- destroying (this): \"",
					base.transform.GetPath(),
					"\""
				}), this);
				Object.Destroy(base.gameObject);
				return false;
			}
			ZoneShaderSettings.defaultsInstance = this;
			ZoneShaderSettings.hasDefaultsInstance = true;
			this.BecomeActiveInstance(false);
			return true;
		}

		public void BecomeActiveInstance(bool force = false)
		{
			if (ZoneShaderSettings.activeInstance == this && !force)
			{
				return;
			}
			if (ZoneShaderSettings.activeInstance.IsNotNull())
			{
				TickSystem<object>.RemovePostTickCallback(ZoneShaderSettings.activeInstance);
			}
			this.ApplyValues();
			if (this.hasDynamicWaterSurfacePlane)
			{
				TickSystem<object>.AddPostTickCallback(this);
			}
			ZoneShaderSettings.activeInstance = this;
			ZoneShaderSettings.hasActiveInstance = true;
		}

		public static void ActivateDefaultSettings()
		{
			if (ZoneShaderSettings.hasDefaultsInstance)
			{
				ZoneShaderSettings.defaultsInstance.BecomeActiveInstance(false);
			}
		}

		public void SetGroundFogValue(Color fogColor, float fogDepthFade, float fogHeight, float fogHeightFade)
		{
			this.groundFogColor_overrideMode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
			this.groundFogColor = fogColor;
			this.groundFogDepthFade_overrideMode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
			this._groundFogDepthFadeSize = fogDepthFade;
			this.groundFogHeight_overrideMode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
			this.groundFogHeight = fogHeight;
			this.groundFogHeightFade_overrideMode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
			this._groundFogHeightFadeSize = fogHeightFade;
			this.BecomeActiveInstance(true);
		}

		private void ApplyValues()
		{
			if (!ZoneShaderSettings.hasDefaultsInstance || ZoneShaderSettings.defaultsInstance == null || ApplicationQuittingState.IsQuitting)
			{
				return;
			}
			ZoneShaderSettings defaultsInstance = ZoneShaderSettings.defaultsInstance;
			this.ApplyColor(ZoneShaderSettings.groundFogColor_shaderProp, this.groundFogColor_overrideMode, this.groundFogColor, defaultsInstance.groundFogColor);
			this.ApplyFloat(ZoneShaderSettings.groundFogDepthFadeSq_shaderProp, this.groundFogDepthFade_overrideMode, this.GroundFogDepthFadeSq, defaultsInstance.GroundFogDepthFadeSq);
			this.ApplyFloat(ZoneShaderSettings.groundFogHeight_shaderProp, this.groundFogHeight_overrideMode, this.groundFogHeight, defaultsInstance.groundFogHeight);
			this.ApplyFloat(ZoneShaderSettings.groundFogHeightFade_shaderProp, this.groundFogHeightFade_overrideMode, this.GroundFogHeightFade, defaultsInstance.GroundFogHeightFade);
			ZoneShaderSettings.EZoneLiquidType ezoneLiquidType;
			if (this.TryResolve<ZoneShaderSettings.EZoneLiquidType>(this.zoneLiquidType_overrideMode, this.zoneLiquidType, defaultsInstance.zoneLiquidType, out ezoneLiquidType) && (ezoneLiquidType != ZoneShaderSettings.liquidType_previousValue || !ZoneShaderSettings.isInitialized))
			{
				this.SetZoneLiquidTypeKeywordEnum(ezoneLiquidType);
				ZoneShaderSettings.liquidType_previousValue = ezoneLiquidType;
			}
			ZoneShaderSettings.ELiquidShape eliquidShape;
			if (this.TryResolve<ZoneShaderSettings.ELiquidShape>(this.liquidShape_overrideMode, this.liquidShape, defaultsInstance.liquidShape, out eliquidShape) && (eliquidShape != ZoneShaderSettings.liquidShape_previousValue || !ZoneShaderSettings.isInitialized))
			{
				this.SetZoneLiquidShapeKeywordEnum(eliquidShape);
				ZoneShaderSettings.liquidShape_previousValue = eliquidShape;
			}
			ZoneShaderSettings.UpdateZoneLiquidCustomKeyword();
			this.ApplyFloat(ZoneShaderSettings.shaderParam_GlobalZoneLiquidUVScale, this.zoneLiquidUVScale_overrideMode, this.zoneLiquidUVScale, defaultsInstance.zoneLiquidUVScale);
			this.ApplyColor(ZoneShaderSettings.shaderParam_GlobalWaterTintColor, this.underwaterTintColor_overrideMode, this.underwaterTintColor, defaultsInstance.underwaterTintColor);
			this.ApplyColor(ZoneShaderSettings.shaderParam_GlobalUnderwaterFogColor, this.underwaterFogColor_overrideMode, this.underwaterFogColor, defaultsInstance.underwaterFogColor);
			this.ApplyVector(ZoneShaderSettings.shaderParam_GlobalUnderwaterFogParams, this.underwaterFogParams_overrideMode, this.underwaterFogParams, defaultsInstance.underwaterFogParams);
			this.ApplyVector(ZoneShaderSettings.shaderParam_GlobalUnderwaterCausticsParams, this.underwaterCausticsParams_overrideMode, this.underwaterCausticsParams, defaultsInstance.underwaterCausticsParams);
			this.ApplyTexture(ZoneShaderSettings.shaderParam_GlobalUnderwaterCausticsTex, this.underwaterCausticsTexture_overrideMode, this.underwaterCausticsTexture, defaultsInstance.underwaterCausticsTexture);
			this.ApplyVector(ZoneShaderSettings.shaderParam_GlobalUnderwaterEffectsDistanceToSurfaceFade, this.underwaterEffectsDistanceToSurfaceFade_overrideMode, this.underwaterEffectsDistanceToSurfaceFade, defaultsInstance.underwaterEffectsDistanceToSurfaceFade);
			this.ApplyTexture(ZoneShaderSettings.shaderParam_GlobalLiquidResidueTex, this.liquidResidueTex_overrideMode, this.liquidResidueTex, defaultsInstance.liquidResidueTex);
			this.ApplyFloat(ZoneShaderSettings.shaderParam_ZoneWeatherMapDissolveProgress, this.zoneWeatherMapDissolveProgress_overrideMode, this.zoneWeatherMapDissolveProgress, defaultsInstance.zoneWeatherMapDissolveProgress);
			this.ResolveLiquidTransforms();
			this.UpdateMainPlaneShaderProperty();
			ZoneShaderSettings.isInitialized = true;
		}

		private void ApplyColor(int shaderProp, ZoneShaderSettings.EOverrideMode overrideMode, Color value, Color defaultValue)
		{
			Color color;
			if (this.TryResolve<Color>(overrideMode, value, defaultValue, out color))
			{
				Shader.SetGlobalColor(shaderProp, color.linear);
			}
		}

		private void ApplyFloat(int shaderProp, ZoneShaderSettings.EOverrideMode overrideMode, float value, float defaultValue)
		{
			float num;
			if (this.TryResolve<float>(overrideMode, value, defaultValue, out num))
			{
				Shader.SetGlobalFloat(shaderProp, num);
			}
		}

		private void ApplyVector(int shaderProp, ZoneShaderSettings.EOverrideMode overrideMode, Vector4 value, Vector4 defaultValue)
		{
			Vector4 vector;
			if (this.TryResolve<Vector4>(overrideMode, value, defaultValue, out vector))
			{
				Shader.SetGlobalVector(shaderProp, vector);
			}
		}

		private void ApplyTexture(int shaderProp, ZoneShaderSettings.EOverrideMode overrideMode, Texture2D value, Texture2D defaultValue)
		{
			Texture2D texture2D;
			if (this.TryResolve<Texture2D>(overrideMode, value, defaultValue, out texture2D))
			{
				Shader.SetGlobalTexture(shaderProp, texture2D);
			}
		}

		public void CopySettings(CMSZoneShaderSettings cmsZoneShaderSettings, bool rerunAwake = false)
		{
			this._activateOnAwake = cmsZoneShaderSettings.activateOnLoad;
			if (cmsZoneShaderSettings.applyGroundFog)
			{
				this.groundFogColor_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetGroundFogColorOverrideMode();
				this.groundFogColor = cmsZoneShaderSettings.groundFogColor;
				this.groundFogHeight_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetGroundFogHeightOverrideMode();
				if (cmsZoneShaderSettings.groundFogHeightPlane.IsNotNull())
				{
					this.groundFogHeight = cmsZoneShaderSettings.groundFogHeightPlane.position.y;
				}
				else
				{
					this.groundFogHeight = cmsZoneShaderSettings.groundFogHeight;
				}
				this.groundFogHeightFade_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetGroundFogHeightFadeOverrideMode();
				this._groundFogHeightFadeSize = cmsZoneShaderSettings.groundFogHeightFadeSize;
				this.groundFogDepthFade_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetGroundFogDepthFadeOverrideMode();
				this._groundFogDepthFadeSize = cmsZoneShaderSettings.groundFogDepthFadeSize;
			}
			else
			{
				this.groundFogColor_overrideMode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
				this.groundFogColor = new Color(0f, 0f, 0f, 0f);
				this.groundFogHeight_overrideMode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
				this.groundFogHeight = -9999f;
			}
			if (cmsZoneShaderSettings.applyLiquidEffects)
			{
				this.zoneLiquidType_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetZoneLiquidTypeOverrideMode();
				this.zoneLiquidType = (ZoneShaderSettings.EZoneLiquidType)cmsZoneShaderSettings.GetZoneLiquidType();
				this.liquidShape_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetLiquidShapeOverrideMode();
				this.liquidShape = (ZoneShaderSettings.ELiquidShape)cmsZoneShaderSettings.GetZoneLiquidShape();
				this.liquidShapeRadius_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetLiquidShapeRadiusOverrideMode();
				this.liquidShapeRadius = cmsZoneShaderSettings.liquidShapeRadius;
				this.liquidBottomTransform_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetLiquidBottomTransformOverrideMode();
				this.liquidBottomTransform = cmsZoneShaderSettings.liquidBottomTransform;
				this.zoneLiquidUVScale_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetZoneLiquidUVScaleOverrideMode();
				this.zoneLiquidUVScale = cmsZoneShaderSettings.zoneLiquidUVScale;
				this.underwaterTintColor_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetUnderwaterTintColorOverrideMode();
				this.underwaterTintColor = cmsZoneShaderSettings.underwaterTintColor;
				this.underwaterFogColor_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetUnderwaterFogColorOverrideMode();
				this.underwaterFogColor = cmsZoneShaderSettings.underwaterFogColor;
				this.underwaterFogParams_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetUnderwaterFogParamsOverrideMode();
				this.underwaterFogParams = cmsZoneShaderSettings.underwaterFogParams;
				this.underwaterCausticsParams_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetUnderwaterCausticsParamsOverrideMode();
				this.underwaterCausticsParams = cmsZoneShaderSettings.underwaterCausticsParams;
				this.underwaterCausticsTexture_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetUnderwaterCausticsTextureOverrideMode();
				this.underwaterCausticsTexture = cmsZoneShaderSettings.underwaterCausticsTexture;
				this.underwaterEffectsDistanceToSurfaceFade_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetUnderwaterEffectsDistanceToSurfaceFadeOverrideMode();
				this.underwaterEffectsDistanceToSurfaceFade = cmsZoneShaderSettings.underwaterEffectsDistanceToSurfaceFade;
				this.liquidResidueTex_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetLiquidResidueTextureOverrideMode();
				this.liquidResidueTex = cmsZoneShaderSettings.liquidResidueTex;
				this.mainWaterSurfacePlane_overrideMode = (ZoneShaderSettings.EOverrideMode)cmsZoneShaderSettings.GetMainWaterSurfacePlaneOverrideMode();
				this.mainWaterSurfacePlane = cmsZoneShaderSettings.mainWaterSurfacePlane;
			}
			else
			{
				this.underwaterTintColor_overrideMode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
				this.underwaterTintColor = new Color(0f, 0f, 0f, 0f);
				this.underwaterFogColor_overrideMode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
				this.underwaterFogColor = new Color(0f, 0f, 0f, 0f);
				this.mainWaterSurfacePlane_overrideMode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
				Transform transform = base.gameObject.transform.Find("DummyWaterPlane");
				GameObject gameObject;
				if (transform != null)
				{
					gameObject = transform.gameObject;
				}
				else
				{
					gameObject = new GameObject("DummyWaterPlane");
					gameObject.transform.SetParent(base.gameObject.transform);
					gameObject.transform.rotation = Quaternion.identity;
					gameObject.transform.position = new Vector3(0f, -9999f, 0f);
				}
				this.mainWaterSurfacePlane = gameObject.transform;
			}
			this.zoneWeatherMapDissolveProgress_overrideMode = ZoneShaderSettings.EOverrideMode.LeaveUnchanged;
			if (rerunAwake)
			{
				this.Awake();
			}
		}

		public void CopySettings(ZoneShaderSettings zoneShaderSettings, bool rerunAwake = false)
		{
			this._activateOnAwake = zoneShaderSettings._activateOnAwake;
			this.groundFogColor_overrideMode = zoneShaderSettings.groundFogColor_overrideMode;
			this.groundFogColor = zoneShaderSettings.groundFogColor;
			this.groundFogHeight_overrideMode = zoneShaderSettings.groundFogHeight_overrideMode;
			this.groundFogHeight = zoneShaderSettings.groundFogHeight;
			this.groundFogHeightFade_overrideMode = zoneShaderSettings.groundFogHeightFade_overrideMode;
			this._groundFogHeightFadeSize = zoneShaderSettings._groundFogHeightFadeSize;
			this.groundFogDepthFade_overrideMode = zoneShaderSettings.groundFogDepthFade_overrideMode;
			this._groundFogDepthFadeSize = zoneShaderSettings._groundFogDepthFadeSize;
			this.zoneLiquidType_overrideMode = zoneShaderSettings.zoneLiquidType_overrideMode;
			this.zoneLiquidType = zoneShaderSettings.zoneLiquidType;
			this.liquidShape_overrideMode = zoneShaderSettings.liquidShape_overrideMode;
			this.liquidShape = zoneShaderSettings.liquidShape;
			this.liquidShapeRadius_overrideMode = zoneShaderSettings.liquidShapeRadius_overrideMode;
			this.liquidShapeRadius = zoneShaderSettings.liquidShapeRadius;
			this.liquidBottomTransform_overrideMode = zoneShaderSettings.liquidBottomTransform_overrideMode;
			this.liquidBottomTransform = zoneShaderSettings.liquidBottomTransform;
			this.zoneLiquidUVScale_overrideMode = zoneShaderSettings.zoneLiquidUVScale_overrideMode;
			this.zoneLiquidUVScale = zoneShaderSettings.zoneLiquidUVScale;
			this.underwaterTintColor_overrideMode = zoneShaderSettings.underwaterTintColor_overrideMode;
			this.underwaterTintColor = zoneShaderSettings.underwaterTintColor;
			this.underwaterFogColor_overrideMode = zoneShaderSettings.underwaterFogColor_overrideMode;
			this.underwaterFogColor = zoneShaderSettings.underwaterFogColor;
			this.underwaterFogParams_overrideMode = zoneShaderSettings.underwaterFogParams_overrideMode;
			this.underwaterFogParams = zoneShaderSettings.underwaterFogParams;
			this.underwaterCausticsParams_overrideMode = zoneShaderSettings.underwaterCausticsParams_overrideMode;
			this.underwaterCausticsParams = zoneShaderSettings.underwaterCausticsParams;
			this.underwaterCausticsTexture_overrideMode = zoneShaderSettings.underwaterCausticsTexture_overrideMode;
			this.underwaterCausticsTexture = zoneShaderSettings.underwaterCausticsTexture;
			this.underwaterEffectsDistanceToSurfaceFade_overrideMode = zoneShaderSettings.underwaterEffectsDistanceToSurfaceFade_overrideMode;
			this.underwaterEffectsDistanceToSurfaceFade = zoneShaderSettings.underwaterEffectsDistanceToSurfaceFade;
			this.liquidResidueTex_overrideMode = zoneShaderSettings.liquidResidueTex_overrideMode;
			this.liquidResidueTex = zoneShaderSettings.liquidResidueTex;
			this.mainWaterSurfacePlane_overrideMode = zoneShaderSettings.mainWaterSurfacePlane_overrideMode;
			this.mainWaterSurfacePlane = zoneShaderSettings.mainWaterSurfacePlane;
			this.zoneWeatherMapDissolveProgress_overrideMode = zoneShaderSettings.zoneWeatherMapDissolveProgress_overrideMode;
			this.zoneWeatherMapDissolveProgress = zoneShaderSettings.zoneWeatherMapDissolveProgress;
			if (rerunAwake)
			{
				this.Awake();
			}
		}

		private static void BakeDefault<T>(ref ZoneShaderSettings.EOverrideMode mode, ref T value, T defaultValue)
		{
			if (mode != ZoneShaderSettings.EOverrideMode.ApplyDefaultValue)
			{
				return;
			}
			mode = ZoneShaderSettings.EOverrideMode.ApplyNewValue;
			value = defaultValue;
		}

		public void ReplaceDefaultValues(ZoneShaderSettings defaultZoneShaderSettings, bool rerunAwake = false)
		{
			ZoneShaderSettings.BakeDefault<Color>(ref this.groundFogColor_overrideMode, ref this.groundFogColor, defaultZoneShaderSettings.groundFogColor);
			ZoneShaderSettings.BakeDefault<float>(ref this.groundFogHeight_overrideMode, ref this.groundFogHeight, defaultZoneShaderSettings.groundFogHeight);
			ZoneShaderSettings.BakeDefault<float>(ref this.groundFogHeightFade_overrideMode, ref this._groundFogHeightFadeSize, defaultZoneShaderSettings._groundFogHeightFadeSize);
			ZoneShaderSettings.BakeDefault<float>(ref this.groundFogDepthFade_overrideMode, ref this._groundFogDepthFadeSize, defaultZoneShaderSettings._groundFogDepthFadeSize);
			ZoneShaderSettings.BakeDefault<ZoneShaderSettings.EZoneLiquidType>(ref this.zoneLiquidType_overrideMode, ref this.zoneLiquidType, defaultZoneShaderSettings.zoneLiquidType);
			ZoneShaderSettings.BakeDefault<ZoneShaderSettings.ELiquidShape>(ref this.liquidShape_overrideMode, ref this.liquidShape, defaultZoneShaderSettings.liquidShape);
			ZoneShaderSettings.BakeDefault<float>(ref this.liquidShapeRadius_overrideMode, ref this.liquidShapeRadius, defaultZoneShaderSettings.liquidShapeRadius);
			ZoneShaderSettings.BakeDefault<Transform>(ref this.liquidBottomTransform_overrideMode, ref this.liquidBottomTransform, defaultZoneShaderSettings.liquidBottomTransform);
			ZoneShaderSettings.BakeDefault<float>(ref this.zoneLiquidUVScale_overrideMode, ref this.zoneLiquidUVScale, defaultZoneShaderSettings.zoneLiquidUVScale);
			ZoneShaderSettings.BakeDefault<Color>(ref this.underwaterTintColor_overrideMode, ref this.underwaterTintColor, defaultZoneShaderSettings.underwaterTintColor);
			ZoneShaderSettings.BakeDefault<Color>(ref this.underwaterFogColor_overrideMode, ref this.underwaterFogColor, defaultZoneShaderSettings.underwaterFogColor);
			ZoneShaderSettings.BakeDefault<Vector4>(ref this.underwaterFogParams_overrideMode, ref this.underwaterFogParams, defaultZoneShaderSettings.underwaterFogParams);
			ZoneShaderSettings.BakeDefault<Vector4>(ref this.underwaterCausticsParams_overrideMode, ref this.underwaterCausticsParams, defaultZoneShaderSettings.underwaterCausticsParams);
			ZoneShaderSettings.BakeDefault<Texture2D>(ref this.underwaterCausticsTexture_overrideMode, ref this.underwaterCausticsTexture, defaultZoneShaderSettings.underwaterCausticsTexture);
			ZoneShaderSettings.BakeDefault<Vector2>(ref this.underwaterEffectsDistanceToSurfaceFade_overrideMode, ref this.underwaterEffectsDistanceToSurfaceFade, defaultZoneShaderSettings.underwaterEffectsDistanceToSurfaceFade);
			ZoneShaderSettings.BakeDefault<Texture2D>(ref this.liquidResidueTex_overrideMode, ref this.liquidResidueTex, defaultZoneShaderSettings.liquidResidueTex);
			ZoneShaderSettings.BakeDefault<Transform>(ref this.mainWaterSurfacePlane_overrideMode, ref this.mainWaterSurfacePlane, defaultZoneShaderSettings.mainWaterSurfacePlane);
			if (rerunAwake)
			{
				this.Awake();
			}
		}

		public void ReplaceDefaultValues(CMSZoneShaderSettings.CMSZoneShaderProperties defaultZoneShaderProperties, bool rerunAwake = false)
		{
			ZoneShaderSettings.BakeDefault<Color>(ref this.groundFogColor_overrideMode, ref this.groundFogColor, defaultZoneShaderProperties.groundFogColor);
			ZoneShaderSettings.BakeDefault<float>(ref this.groundFogHeight_overrideMode, ref this.groundFogHeight, defaultZoneShaderProperties.groundFogHeight);
			ZoneShaderSettings.BakeDefault<float>(ref this.groundFogHeightFade_overrideMode, ref this._groundFogHeightFadeSize, defaultZoneShaderProperties.groundFogHeightFadeSize);
			ZoneShaderSettings.BakeDefault<float>(ref this.groundFogDepthFade_overrideMode, ref this._groundFogDepthFadeSize, defaultZoneShaderProperties.groundFogDepthFadeSize);
			ZoneShaderSettings.BakeDefault<ZoneShaderSettings.EZoneLiquidType>(ref this.zoneLiquidType_overrideMode, ref this.zoneLiquidType, (ZoneShaderSettings.EZoneLiquidType)defaultZoneShaderProperties.zoneLiquidType);
			ZoneShaderSettings.BakeDefault<ZoneShaderSettings.ELiquidShape>(ref this.liquidShape_overrideMode, ref this.liquidShape, (ZoneShaderSettings.ELiquidShape)defaultZoneShaderProperties.liquidShape);
			ZoneShaderSettings.BakeDefault<float>(ref this.liquidShapeRadius_overrideMode, ref this.liquidShapeRadius, defaultZoneShaderProperties.liquidShapeRadius);
			ZoneShaderSettings.BakeDefault<Transform>(ref this.liquidBottomTransform_overrideMode, ref this.liquidBottomTransform, defaultZoneShaderProperties.liquidBottomTransform);
			ZoneShaderSettings.BakeDefault<float>(ref this.zoneLiquidUVScale_overrideMode, ref this.zoneLiquidUVScale, defaultZoneShaderProperties.zoneLiquidUVScale);
			ZoneShaderSettings.BakeDefault<Color>(ref this.underwaterTintColor_overrideMode, ref this.underwaterTintColor, defaultZoneShaderProperties.underwaterTintColor);
			ZoneShaderSettings.BakeDefault<Color>(ref this.underwaterFogColor_overrideMode, ref this.underwaterFogColor, defaultZoneShaderProperties.underwaterFogColor);
			ZoneShaderSettings.BakeDefault<Vector4>(ref this.underwaterFogParams_overrideMode, ref this.underwaterFogParams, defaultZoneShaderProperties.underwaterFogParams);
			ZoneShaderSettings.BakeDefault<Vector4>(ref this.underwaterCausticsParams_overrideMode, ref this.underwaterCausticsParams, defaultZoneShaderProperties.underwaterCausticsParams);
			ZoneShaderSettings.BakeDefault<Texture2D>(ref this.underwaterCausticsTexture_overrideMode, ref this.underwaterCausticsTexture, defaultZoneShaderProperties.underwaterCausticsTexture);
			ZoneShaderSettings.BakeDefault<Vector2>(ref this.underwaterEffectsDistanceToSurfaceFade_overrideMode, ref this.underwaterEffectsDistanceToSurfaceFade, defaultZoneShaderProperties.underwaterEffectsDistanceToSurfaceFade);
			ZoneShaderSettings.BakeDefault<Texture2D>(ref this.liquidResidueTex_overrideMode, ref this.liquidResidueTex, defaultZoneShaderProperties.liquidResidueTex);
			ZoneShaderSettings.BakeDefault<Transform>(ref this.mainWaterSurfacePlane_overrideMode, ref this.mainWaterSurfacePlane, defaultZoneShaderProperties.mainWaterSurfacePlane);
			if (rerunAwake)
			{
				this.Awake();
			}
		}

		[OnEnterPlay_Set(false)]
		private static bool isInitialized;

		[Tooltip("Set this to true for cases like it is the first ZoneShaderSettings that should be activated when entering a scene.")]
		[SerializeField]
		private bool _activateOnAwake;

		[Tooltip("These values will be used as the default global values that will be fallen back to when not in a zone and that the other scripts will reference.")]
		public bool isDefaultValues;

		private static readonly int groundFogColor_shaderProp = Shader.PropertyToID("_ZoneGroundFogColor");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode groundFogColor_overrideMode;

		[SerializeField]
		private Color groundFogColor = new Color(0.7f, 0.9f, 1f, 1f);

		private static readonly int groundFogDepthFadeSq_shaderProp = Shader.PropertyToID("_ZoneGroundFogDepthFadeSq");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode groundFogDepthFade_overrideMode;

		[SerializeField]
		private float _groundFogDepthFadeSize = 20f;

		private static readonly int groundFogHeight_shaderProp = Shader.PropertyToID("_ZoneGroundFogHeight");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode groundFogHeight_overrideMode;

		[SerializeField]
		private float groundFogHeight = 7.45f;

		private static readonly int groundFogHeightFade_shaderProp = Shader.PropertyToID("_ZoneGroundFogHeightFade");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode groundFogHeightFade_overrideMode;

		[SerializeField]
		private float _groundFogHeightFadeSize = 20f;

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode zoneLiquidType_overrideMode;

		[SerializeField]
		private ZoneShaderSettings.EZoneLiquidType zoneLiquidType = ZoneShaderSettings.EZoneLiquidType.Water;

		[OnEnterPlay_Set(ZoneShaderSettings.EZoneLiquidType.None)]
		private static ZoneShaderSettings.EZoneLiquidType liquidType_previousValue = ZoneShaderSettings.EZoneLiquidType.None;

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode liquidShape_overrideMode;

		[SerializeField]
		private ZoneShaderSettings.ELiquidShape liquidShape;

		[OnEnterPlay_Set(ZoneShaderSettings.ELiquidShape.Plane)]
		private static ZoneShaderSettings.ELiquidShape liquidShape_previousValue = ZoneShaderSettings.ELiquidShape.Plane;

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode liquidShapeRadius_overrideMode;

		[Tooltip("Radius of the liquid when the shape is a cylinder.")]
		[SerializeField]
		private float liquidShapeRadius = 1f;

		[OnEnterPlay_Set(1f)]
		private static float liquidShapeRadius_previousValue = 1f;

		private bool hasLiquidBottomTransform;

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode liquidBottomTransform_overrideMode;

		[Tooltip("Only used when the liquid shape is Cylinder: this transform's Y is the bottom of the liquid cylinder. Surfaces below it are not treated as underwater.")]
		[SerializeField]
		private Transform liquidBottomTransform;

		[OnEnterPlay_Set(0f)]
		private static float liquidBottomPosY_previousValue;

		private static readonly int shaderParam_GlobalZoneLiquidUVScale = Shader.PropertyToID("_GlobalZoneLiquidUVScale");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode zoneLiquidUVScale_overrideMode;

		[Tooltip("UV scale applied to the zone liquid surface textures.")]
		[SerializeField]
		private float zoneLiquidUVScale = 1f;

		private static readonly int shaderParam_GlobalWaterTintColor = Shader.PropertyToID("_GlobalWaterTintColor");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode underwaterTintColor_overrideMode;

		[SerializeField]
		private Color underwaterTintColor = new Color(0.3f, 0.65f, 1f, 0.2f);

		private static readonly int shaderParam_GlobalUnderwaterFogColor = Shader.PropertyToID("_GlobalUnderwaterFogColor");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode underwaterFogColor_overrideMode;

		[SerializeField]
		private Color underwaterFogColor = new Color(0.12f, 0.41f, 0.77f);

		private static readonly int shaderParam_GlobalUnderwaterFogParams = Shader.PropertyToID("_GlobalUnderwaterFogParams");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode underwaterFogParams_overrideMode;

		[Tooltip("Fog params are: start, distance (end - start), unused, unused")]
		[SerializeField]
		private Vector4 underwaterFogParams = new Vector4(-5f, 40f, 0f, 0f);

		private static readonly int shaderParam_GlobalUnderwaterCausticsParams = Shader.PropertyToID("_GlobalUnderwaterCausticsParams");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode underwaterCausticsParams_overrideMode;

		[Tooltip("Caustics params are: speed1, scale, alpha, unused")]
		[SerializeField]
		private Vector4 underwaterCausticsParams = new Vector4(0.075f, 0.075f, 1f, 0f);

		private static readonly int shaderParam_GlobalUnderwaterCausticsTex = Shader.PropertyToID("_GlobalUnderwaterCausticsTex");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode underwaterCausticsTexture_overrideMode;

		[SerializeField]
		private Texture2D underwaterCausticsTexture;

		private static readonly int shaderParam_GlobalUnderwaterEffectsDistanceToSurfaceFade = Shader.PropertyToID("_GlobalUnderwaterEffectsDistanceToSurfaceFade");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode underwaterEffectsDistanceToSurfaceFade_overrideMode;

		[SerializeField]
		private Vector2 underwaterEffectsDistanceToSurfaceFade = new Vector2(0.0001f, 50f);

		private const string kEdTooltip_liquidResidueTex = "This is used for things like the charred surface effect when lava burns static geo.";

		private static readonly int shaderParam_GlobalLiquidResidueTex = Shader.PropertyToID("_GlobalLiquidResidueTex");

		[SerializeField]
		[Tooltip("This is used for things like the charred surface effect when lava burns static geo.")]
		private ZoneShaderSettings.EOverrideMode liquidResidueTex_overrideMode;

		[SerializeField]
		[Tooltip("This is used for things like the charred surface effect when lava burns static geo.")]
		private Texture2D liquidResidueTex;

		private static readonly int shaderParam_GlobalMainWaterSurfacePlane = Shader.PropertyToID("_GlobalMainWaterSurfacePlane");

		private bool hasMainWaterSurfacePlane;

		private bool hasDynamicWaterSurfacePlane;

		private Transform resolvedWaterPlane;

		private Transform resolvedLiquidBottom;

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode mainWaterSurfacePlane_overrideMode;

		[Tooltip("Transform whose position and up axis define the water surface. Surfaces below this plane get the underwater fog, tint and caustics. For a cylinder liquid, its X/Z is also the cylinder's center.")]
		[SerializeField]
		private Transform mainWaterSurfacePlane;

		private static readonly int shaderParam_ZoneWeatherMapDissolveProgress = Shader.PropertyToID("_ZoneWeatherMapDissolveProgress");

		[SerializeField]
		private ZoneShaderSettings.EOverrideMode zoneWeatherMapDissolveProgress_overrideMode;

		[Tooltip("Dissolve progress of the zone weather map (0 to 1).")]
		[Range(0f, 1f)]
		[SerializeField]
		private float zoneWeatherMapDissolveProgress = 1f;

		public enum EOverrideMode
		{
			LeaveUnchanged,
			ApplyNewValue,
			ApplyDefaultValue
		}

		public enum EZoneLiquidType
		{
			None,
			Water,
			Lava
		}

		public enum ELiquidShape
		{
			Plane,
			Cylinder
		}
	}
}
