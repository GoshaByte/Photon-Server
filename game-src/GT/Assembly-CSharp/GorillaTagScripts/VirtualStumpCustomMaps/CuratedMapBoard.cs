using System;
using System.Collections;
using System.Threading.Tasks;
using Modio;
using Modio.Mods;
using Modio.Unity;
using UnityEngine;

namespace GorillaTagScripts.VirtualStumpCustomMaps
{
	public class CuratedMapBoard : MonoBehaviour
	{
		private void Awake()
		{
			this.propertyBlock = new MaterialPropertyBlock();
			this.texturePropertyId = Shader.PropertyToID(this.texturePropertyName);
		}

		private void OnEnable()
		{
			this.hasShownRemoteImage = false;
			this.ShowFallback();
			UGCPermissionManager.SubscribeToUGCEnabled(new Action(this.OnUGCEnabled));
			UGCPermissionManager.SubscribeToUGCDisabled(new Action(this.OnUGCDisabled));
			if (!UGCPermissionManager.IsUGCDisabled)
			{
				this.StartRefreshing();
			}
		}

		private void OnDisable()
		{
			UGCPermissionManager.UnsubscribeFromUGCEnabled(new Action(this.OnUGCEnabled));
			UGCPermissionManager.UnsubscribeFromUGCDisabled(new Action(this.OnUGCDisabled));
			this.StopRefreshing();
		}

		private void OnUGCEnabled()
		{
			this.StartRefreshing();
		}

		private void OnUGCDisabled()
		{
			this.StopRefreshing();
			this.hasShownRemoteImage = false;
			this.ShowFallback();
		}

		private void StartRefreshing()
		{
			if (this.refreshCoroutine == null)
			{
				this.refreshCoroutine = base.StartCoroutine(this.RefreshLoop());
			}
		}

		private void StopRefreshing()
		{
			if (this.refreshCoroutine != null)
			{
				base.StopCoroutine(this.refreshCoroutine);
				this.refreshCoroutine = null;
			}
		}

		private IEnumerator RefreshLoop()
		{
			ModId displayModId;
			while (!ModIOManager.TryGetNewMapsModId(out displayModId))
			{
				yield return new WaitForSecondsRealtime(1f);
			}
			if (displayModId == ModId.Null)
			{
				this.refreshCoroutine = null;
				yield break;
			}
			for (;;)
			{
				Task refresh = this.Refresh(displayModId);
				while (!refresh.IsCompleted)
				{
					yield return null;
				}
				yield return new WaitForSecondsRealtime(Mathf.Max(this.refreshIntervalSeconds, 60f));
				refresh = null;
			}
			yield break;
		}

		private async Task Refresh(ModId displayModId)
		{
			Mod mod = await CuratedMapBoard.FetchDisplayMod(displayModId, this.refreshIntervalSeconds);
			if (base.isActiveAndEnabled)
			{
				if (mod == null)
				{
					if (!this.hasShownRemoteImage)
					{
						this.ShowFallback();
					}
				}
				else
				{
					int num = (int)this.doorway;
					if (mod.Gallery == null || num >= mod.Gallery.Length)
					{
						this.hasShownRemoteImage = false;
						this.ShowFallback();
					}
					else
					{
						ValueTuple<Error, Texture2D> valueTuple = await ImageCacheTexture2D.Instance.DownloadImage(mod.Gallery[num].GetUri(Mod.GalleryResolution.X1280_Y720));
						Error item = valueTuple.Item1;
						Texture2D item2 = valueTuple.Item2;
						if (base.isActiveAndEnabled)
						{
							if (item || item2 == null)
							{
								GTDev.LogWarning<string>(string.Format("[CuratedMapBoard::Refresh] Failed to download {0} board image: {1}", this.doorway, item), null);
								if (!this.hasShownRemoteImage)
								{
									this.ShowFallback();
								}
							}
							else
							{
								item2.wrapMode = TextureWrapMode.Clamp;
								this.hasShownRemoteImage = true;
								this.ShowTexture(item2);
							}
						}
					}
				}
			}
		}

		private static Task<Mod> FetchDisplayMod(ModId displayModId, float maxAgeSeconds)
		{
			if (CuratedMapBoard.sharedFetch != null && (!CuratedMapBoard.sharedFetch.IsCompleted || (CuratedMapBoard.sharedFetch.Result != null && Time.realtimeSinceStartup - CuratedMapBoard.sharedFetchTime < maxAgeSeconds)))
			{
				return CuratedMapBoard.sharedFetch;
			}
			CuratedMapBoard.sharedFetchTime = Time.realtimeSinceStartup;
			CuratedMapBoard.sharedFetch = CuratedMapBoard.FetchDisplayModInternal(displayModId);
			return CuratedMapBoard.sharedFetch;
		}

		private static async Task<Mod> FetchDisplayModInternal(ModId displayModId)
		{
			Mod mod;
			try
			{
				Error error = await ModIOManager.Initialize();
				if (error)
				{
					GTDev.LogWarning<string>(string.Format("[CuratedMapBoard::FetchDisplayMod] mod.io not available: {0}", error), null);
					mod = null;
				}
				else
				{
					ValueTuple<Error, Mod> valueTuple = await ModIOManager.GetMod(displayModId, true, null);
					error = valueTuple.Item1;
					Mod item = valueTuple.Item2;
					if (error)
					{
						GTDev.LogWarning<string>("[CuratedMapBoard::FetchDisplayMod] Failed to get display mod " + string.Format("{0}: {1}", displayModId, error), null);
						mod = null;
					}
					else
					{
						mod = item;
					}
				}
			}
			catch (Exception ex)
			{
				GTDev.LogWarning<string>("[CuratedMapBoard::FetchDisplayMod] Failed to get display mod " + string.Format("{0}: {1}", displayModId, ex.Message), null);
				mod = null;
			}
			return mod;
		}

		private void ShowFallback()
		{
			this.ShowTexture((this.fallbackTexture != null) ? this.fallbackTexture : Texture2D.blackTexture);
		}

		private void ShowTexture(Texture texture)
		{
			if (this.boardRenderer == null)
			{
				return;
			}
			this.boardRenderer.GetPropertyBlock(this.propertyBlock, this.materialIndex);
			this.propertyBlock.SetTexture(this.texturePropertyId, texture);
			this.boardRenderer.SetPropertyBlock(this.propertyBlock, this.materialIndex);
		}

		[Tooltip("Left shows the 1st image in the mod.io gallery, Right shows the 2nd")]
		[SerializeField]
		private CuratedDestinationsManager.CuratedDoorway doorway;

		[Tooltip("Renderer of the board face the image is drawn on")]
		[SerializeField]
		private Renderer boardRenderer;

		[SerializeField]
		private int materialIndex;

		[SerializeField]
		private string texturePropertyName = "_BaseMap";

		[Tooltip("Shown while loading and whenever the mod.io image can't be shown. Leave empty for a black board.")]
		[SerializeField]
		private Texture fallbackTexture;

		[SerializeField]
		private float refreshIntervalSeconds = 600f;

		[OnEnterPlay_SetNull]
		private static Task<Mod> sharedFetch;

		[OnEnterPlay_Set(0f)]
		private static float sharedFetchTime;

		private MaterialPropertyBlock propertyBlock;

		private Coroutine refreshCoroutine;

		private int texturePropertyId;

		private bool hasShownRemoteImage;
	}
}
