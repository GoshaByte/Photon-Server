using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Voxels
{
	public class TextureArrayUtil : MonoBehaviour
	{
		private bool UnreadableTextureFound
		{
			get
			{
				return !this.TexturesReadable;
			}
		}

		private bool TexturesReadable
		{
			get
			{
				foreach (TextureEntry textureEntry in this.textureEntries)
				{
					if (textureEntry.Diffuse == null || textureEntry.Normal == null)
					{
						return false;
					}
					if (!textureEntry.Diffuse.isReadable || !textureEntry.Normal.isReadable)
					{
						return false;
					}
				}
				return true;
			}
		}

		public static Texture2DArray CreateTextureArray(Texture2D[] textures)
		{
			if (textures == null || textures.Length == 0)
			{
				return null;
			}
			int width = textures[0].width;
			int height = textures[0].height;
			bool flag = textures[0].mipmapCount > 1;
			int num = textures.Length;
			Texture2DArray texture2DArray = new Texture2DArray(width, height, num, textures[0].format, flag);
			for (int i = 0; i < num; i++)
			{
				TextureArrayUtil.CopyToArraySlice(textures[i], texture2DArray, i);
			}
			texture2DArray.Apply(false, true);
			return texture2DArray;
		}

		private static void CopyToArraySlice(Texture2D src, Texture2DArray dst, int slice)
		{
			if (SystemInfo.IsFormatSupported(src.graphicsFormat, GraphicsFormatUsage.Sample))
			{
				Graphics.CopyTexture(src, 0, dst, slice);
				return;
			}
			if (src.isReadable)
			{
				int num = Mathf.Min(src.mipmapCount, dst.mipmapCount);
				for (int i = 0; i < num; i++)
				{
					dst.SetPixelData<byte>(src.GetPixelData<byte>(i), i, slice, 0);
				}
				return;
			}
			Debug.LogError(string.Format("Cannot copy texture \"{0}\" into texture array: format {1} is not supported by the GPU and the texture is not readable.", src.name, src.format));
		}

		public TextureEntry[] textureEntries;

		public Texture2DArray diffuseArray;

		public Texture2DArray normalArray;

		public Material material;

		public bool linearNormalMaps = true;

		public string diffuseName = "_Diffuse";

		public string normalName = "_Normal";
	}
}
