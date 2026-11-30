using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Cosmetics/Hoverboard Cosmetic")]
public class HoverboardCosmetic : MonoBehaviour
{
	public void Apply(Color boardColor)
	{
		if (this.colorRules.Length != 0)
		{
			this.ApplyColor(boardColor);
		}
	}

	public void ApplyColor(Color color)
	{
		if (this.colorRenderer == null)
		{
			this.colorRenderer = base.GetComponentInChildren<MeshRenderer>();
		}
		foreach (HoverboardCosmetic.BoardColorRule boardColorRule in this.colorRules)
		{
			boardColorRule.Apply(this.colorRenderer, color);
		}
	}

	[Tooltip("Optional: material slots on this skin's mesh that should be tinted to match the player's colour. Leave empty if no part of the skin reacts to player colour.")]
	[SerializeField]
	private HoverboardCosmetic.BoardColorRule[] colorRules = Array.Empty<HoverboardCosmetic.BoardColorRule>();

	private MeshRenderer colorRenderer;

	[Serializable]
	public struct BoardColorRule
	{
		public void Apply(MeshRenderer renderer, Color color)
		{
			if (renderer == null)
			{
				return;
			}
			if (this.materialIndex < 0 || this.materialIndex >= renderer.sharedMaterials.Length)
			{
				return;
			}
			int num = (string.IsNullOrEmpty(this.colorProperty) ? HoverboardCosmetic.BoardColorRule.defaultColorId : Shader.PropertyToID(this.colorProperty));
			MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
			renderer.GetPropertyBlock(materialPropertyBlock, this.materialIndex);
			materialPropertyBlock.SetColor(num, color);
			renderer.SetPropertyBlock(materialPropertyBlock, this.materialIndex);
		}

		[Tooltip("Material slot index on this skin's mesh renderer to tint with the player's color.")]
		public int materialIndex;

		[Tooltip("Shader color property to set. Defaults to _BaseColor if left blank.")]
		public string colorProperty;

		private static readonly int defaultColorId = Shader.PropertyToID("_BaseColor");
	}
}
