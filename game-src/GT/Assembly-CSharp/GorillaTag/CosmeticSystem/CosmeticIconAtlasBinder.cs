using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.U2D;

namespace GorillaTag.CosmeticSystem
{
	public static class CosmeticIconAtlasBinder
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void Register()
		{
			CosmeticIconAtlasBinder.s_loadHandle = default(AsyncOperationHandle<SpriteAtlas>);
			SpriteAtlasManager.atlasRequested -= CosmeticIconAtlasBinder.OnAtlasRequested;
			SpriteAtlasManager.atlasRequested += CosmeticIconAtlasBinder.OnAtlasRequested;
		}

		private static void OnAtlasRequested(string tag, Action<SpriteAtlas> bindAtlas)
		{
			if (tag != "SpriteAtlas")
			{
				return;
			}
			if (!CosmeticIconAtlasBinder.s_loadHandle.IsValid())
			{
				CosmeticIconAtlasBinder.s_loadHandle = Addressables.LoadAssetAsync<SpriteAtlas>("Assets/GorillaTag/Seasonal/SpriteAtlas.spriteatlas");
			}
			CosmeticIconAtlasBinder.s_loadHandle.Completed += delegate(AsyncOperationHandle<SpriteAtlas> handle)
			{
				if (handle.Status == AsyncOperationStatus.Succeeded)
				{
					bindAtlas(handle.Result);
					return;
				}
				Debug.LogError("CosmeticIconAtlasBinder: failed to load sprite atlas \"Assets/GorillaTag/Seasonal/SpriteAtlas.spriteatlas\", so " + string.Format("cosmetic icons will be blank. {0}", handle.OperationException));
			};
		}

		private const string k_atlasName = "SpriteAtlas";

		private const string k_atlasAddress = "Assets/GorillaTag/Seasonal/SpriteAtlas.spriteatlas";

		private static AsyncOperationHandle<SpriteAtlas> s_loadHandle;
	}
}
