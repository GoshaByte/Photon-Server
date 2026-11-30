using System;
using System.Collections.Generic;
using GorillaExtensions;
using UnityEngine;
using UnityEngine.Pool;

[AddComponentMenu("GorillaTag/Cosmetics/Player Colored Cosmetic")]
public class PlayerColoredCosmetic : MonoBehaviour
{
	public void Awake()
	{
		for (int i = 0; i < this.coloringRules.Length; i++)
		{
			this.coloringRules[i].Init(this.dontCreateMaterialInstance, this);
		}
	}

	private void InitIfNeeded()
	{
		if (!this._didInit)
		{
			this._didInit = true;
			this._rig = base.GetComponentInParent<VRRig>();
			if (this._rig == null && GorillaTagger.Instance != null)
			{
				this._rig = GorillaTagger.Instance.offlineVRRig;
			}
			this._particleMains = new ParticleSystem.MainModule[this.particleSystems.Length];
			for (int i = 0; i < this.particleSystems.Length; i++)
			{
				this._particleMains[i] = this.particleSystems[i].main;
			}
		}
	}

	private void OnEnable()
	{
		this.InitIfNeeded();
		if (this._rig != null)
		{
			this._rig.OnColorChanged += this.UpdateColor;
			this.UpdateColor(this._rig.playerColor);
		}
	}

	private void OnDisable()
	{
		if (this._rig != null)
		{
			this._rig.OnColorChanged -= this.UpdateColor;
		}
	}

	public void UpdateColor(Color color)
	{
		this.InitIfNeeded();
		Color color2 = Color.Lerp(color, this.lerpToColor, this.lerpStrength);
		for (int i = 0; i < this.coloringRules.Length; i++)
		{
			this.coloringRules[i].Apply(color2, this.dontCreateMaterialInstance);
		}
		for (int j = 0; j < this.particleSystems.Length; j++)
		{
			this._particleMains[j].startColor = color2;
		}
	}

	private const string preErr = "ERROR!!!  ";

	private bool _didInit;

	private VRRig _rig;

	[SerializeField]
	private Color lerpToColor = Color.white;

	[SerializeField]
	[Range(0f, 1f)]
	private float lerpStrength;

	[SerializeField]
	private bool dontCreateMaterialInstance;

	[SerializeField]
	private PlayerColoredCosmetic.ColoringRule[] coloringRules;

	[SerializeField]
	private ParticleSystem[] particleSystems;

	private ParticleSystem.MainModule[] _particleMains;

	[Serializable]
	private struct ColoringRule
	{
		public void Init(bool dontCreateMaterialInstance, Component owner)
		{
			this._isValid = false;
			this._hashId = Shader.PropertyToID(this.shaderColorProperty);
			if (this.meshRenderer == null)
			{
				Debug.LogError("ERROR!!!  ColoringRule.Init: Default meshRenderer cannot be null! Path=" + owner.transform.GetPathQ(), owner);
				return;
			}
			List<Material> list;
			using (CollectionPool<List<Material>, Material>.Get(out list))
			{
				this.meshRenderer.GetSharedMaterials(list);
				if (this.materialIndex < 0 || this.materialIndex >= list.Count)
				{
					Debug.LogError("ERROR!!!  " + string.Format("ColoringRule.Init: Material index {0} is out of range! Path=", this.materialIndex) + this.meshRenderer.transform.GetPathQ(), this.meshRenderer);
				}
				else
				{
					this._defaultMaterial = list[this.materialIndex];
					if (this._defaultMaterial == null)
					{
						Debug.LogError("ERROR!!!  ColoringRule.Init: Default material cannot be null! Path=" + this.meshRenderer.transform.GetPathQ(), this.meshRenderer);
					}
					else
					{
						if (dontCreateMaterialInstance)
						{
							this._instancedMaterial = list[this.materialIndex];
						}
						else
						{
							this._instancedMaterial = new Material(list[this.materialIndex]);
							list[this.materialIndex] = this._instancedMaterial;
							this.meshRenderer.SetSharedMaterials(list);
						}
						this._isValid = true;
					}
				}
			}
		}

		public void Apply(Color color, bool dontCreateMaterialInstance)
		{
			if (!this._isValid)
			{
				return;
			}
			if (dontCreateMaterialInstance)
			{
				List<Material> list;
				using (CollectionPool<List<Material>, Material>.Get(out list))
				{
					this.meshRenderer.GetSharedMaterials(list);
					if (this.materialIndex >= 0 && this.materialIndex < list.Count && list[this.materialIndex] != null)
					{
						list[this.materialIndex].SetColor(this._hashId, color);
					}
					return;
				}
			}
			this._instancedMaterial.SetColor(this._hashId, color);
		}

		[SerializeField]
		private string shaderColorProperty;

		private int _hashId;

		[SerializeField]
		private Renderer meshRenderer;

		[SerializeField]
		private int materialIndex;

		private Material _instancedMaterial;

		private Material _defaultMaterial;

		private bool _isValid;
	}
}
