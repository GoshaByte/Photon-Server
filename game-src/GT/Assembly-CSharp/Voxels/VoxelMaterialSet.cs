using System;
using System.Linq;
using Pooling;
using UnityEngine;

namespace Voxels
{
	[CreateAssetMenu(fileName = "VoxelMaterialSet", menuName = "GorillaTag/VoxelMaterialSet")]
	public class VoxelMaterialSet : ScriptableObject
	{
		private Texture2DArray TextureArray { get; set; }

		public Material Material
		{
			get
			{
				this.Init();
				return this._material;
			}
			set
			{
				this._material = value;
			}
		}

		private void Init()
		{
			if (this._initialized)
			{
				return;
			}
			this.TextureArray = TextureArrayUtil.CreateTextureArray(this.Materials.Select<VoxelMaterial, Texture2D>((VoxelMaterial m) => m.texture).ToArray<Texture2D>());
			if (this.TextureArray)
			{
				this.TextureArray.name = "VoxelMaterialTextureArray";
			}
			this._material = new Material(Shader.Find("Shader Graphs/TriplanarTextureArrayGraph_Unlit"));
			this._material.name = "VoxelMaterial";
			this._material.SetFloat("_Tile", this.tile);
			this._material.SetFloat("_BacklightPower", this.backlightPower);
			this._material.SetTexture("_Diffuse", this.TextureArray);
			this._initialized = true;
		}

		public int GetHardness(byte material)
		{
			if ((int)material >= this.Materials.Length)
			{
				return 1;
			}
			return this.Materials[(int)material].hardness;
		}

		public void PlayDigFX(Vector3 position, Vector3 normal, int[] amounts)
		{
			int frameCount = Time.frameCount;
			if (this._lastFrame != frameCount)
			{
				this._callCount = 0;
			}
			if (this._callCount >= 5)
			{
				return;
			}
			for (int i = 0; i < this.Materials.Length; i++)
			{
				int num = amounts[i];
				if (num > 0)
				{
					this._lastFrame = frameCount;
					this._callCount++;
					((num >= 20) ? this.Materials[i].digBigFX : this.Materials[i].digFX).Get(position, Quaternion.LookRotation(normal), null);
				}
			}
		}

		public VoxelMaterial[] Materials;

		[SerializeField]
		private float tile = 0.2f;

		[SerializeField]
		private float backlightPower = 4f;

		private bool _initialized;

		private Material _material;

		private int _lastFrame;

		private int _callCount;
	}
}
