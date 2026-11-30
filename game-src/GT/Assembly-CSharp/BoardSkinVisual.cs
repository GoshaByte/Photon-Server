using System;
using GorillaExtensions;
using GorillaNetworking;
using GorillaTag;
using GorillaTag.CosmeticSystem;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class BoardSkinVisual
{
	public Color Color { get; private set; }

	public string SkinDisplayName
	{
		get
		{
			return this.requestedSkinDisplayName;
		}
	}

	public BoardSkinVisual(GameObject owner, Transform visualSlot, GameObject defaultVisualPrefab)
	{
		this.owner = owner;
		this.visualSlot = visualSlot;
		if (defaultVisualPrefab == null)
		{
			return;
		}
		this.defaultVisualInstance = Object.Instantiate<GameObject>(defaultVisualPrefab, visualSlot);
		this.defaultVisualInstance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
		MeshRenderer componentInChildren = this.defaultVisualInstance.GetComponentInChildren<MeshRenderer>();
		if (componentInChildren != null)
		{
			Material[] sharedMaterials = componentInChildren.sharedMaterials;
			this.colorMaterial = new Material(sharedMaterials[1]);
			sharedMaterials[1] = this.colorMaterial;
			componentInChildren.sharedMaterials = sharedMaterials;
		}
	}

	public void SetColor(Color color)
	{
		if (this.colorMaterial != null)
		{
			this.colorMaterial.color = color;
		}
		if (color != this.Color)
		{
			this.Color = color;
			HoverboardCosmetic hoverboardCosmetic = this.activeCosmetic;
			if (hoverboardCosmetic == null)
			{
				return;
			}
			hoverboardCosmetic.ApplyColor(color);
		}
	}

	public void ApplySkin(string displayName)
	{
		if (string.IsNullOrEmpty(displayName) || displayName == "NOTHING")
		{
			displayName = null;
		}
		if (this.pendingSkin.IsValid)
		{
			bool flag = displayName == this.requestedSkinDisplayName && this.activeSkinInstance != null;
			if (this.pendingSkin.displayName == displayName && !flag)
			{
				this.TryAttachPendingSkin();
				return;
			}
			this.pendingSkin.Destroy();
		}
		if (displayName == this.requestedSkinDisplayName)
		{
			return;
		}
		this.DestroyActiveSkin();
		this.requestedSkinDisplayName = displayName;
		if (displayName == null)
		{
			return;
		}
		CosmeticsController instance = CosmeticsController.instance;
		CosmeticSO cosmeticSO = ((instance != null) ? instance.GetCosmeticSOFromDisplayName(displayName) : null);
		if (cosmeticSO.IsNull() || cosmeticSO.info.category != CosmeticsController.CosmeticCategory.Hoverboard || cosmeticSO.info.functionalParts == null || cosmeticSO.info.functionalParts.Length == 0)
		{
			return;
		}
		int requestedVersion = this.skinLoadVersion;
		GTAssetRef<GameObject> prefabAssetRef = cosmeticSO.info.functionalParts[0].prefabAssetRef;
		this.skinLoadHandle = Addressables.LoadAssetAsync<GameObject>(prefabAssetRef);
		this.skinLoadHandle.Completed += delegate(AsyncOperationHandle<GameObject> handle)
		{
			this.OnSkinPrefabLoaded(handle, requestedVersion);
		};
	}

	private void OnSkinPrefabLoaded(AsyncOperationHandle<GameObject> handle, int requestedVersion)
	{
		if (requestedVersion != this.skinLoadVersion)
		{
			return;
		}
		if (this.owner == null || !this.owner.activeInHierarchy || handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
		{
			if (handle.IsValid())
			{
				Addressables.Release<GameObject>(handle);
			}
			this.skinLoadHandle = default(AsyncOperationHandle<GameObject>);
			this.requestedSkinDisplayName = null;
			return;
		}
		this.SetDefaultVisualActive(false);
		this.activeSkinInstance = Object.Instantiate<GameObject>(handle.Result, this.visualSlot);
		this.activeSkinInstance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
		this.activeCosmetic = this.activeSkinInstance.GetComponent<HoverboardCosmetic>();
		HoverboardCosmetic hoverboardCosmetic = this.activeCosmetic;
		if (hoverboardCosmetic == null)
		{
			return;
		}
		hoverboardCosmetic.Apply(this.Color);
	}

	public bool TryTransferSkinTo(BoardSkinVisual target)
	{
		BoardSkinVisual.TransferableSkin transferableSkin;
		if (!this.TryDetachSkin(out transferableSkin))
		{
			return false;
		}
		if (transferableSkin.HasLoadedPrefab)
		{
			Object.Destroy(transferableSkin.instance);
			transferableSkin.instance = null;
			transferableSkin.cosmetic = null;
		}
		target.AttachSkin(target.WithInstance(transferableSkin));
		return true;
	}

	public bool TryTransferSkinToPending(BoardSkinVisual target)
	{
		BoardSkinVisual.TransferableSkin transferableSkin;
		if (!this.TryDetachSkin(out transferableSkin))
		{
			return false;
		}
		target.SetPendingSkin(transferableSkin);
		return true;
	}

	private bool TryDetachSkin(out BoardSkinVisual.TransferableSkin skin)
	{
		if (this.activeSkinInstance == null)
		{
			skin = default(BoardSkinVisual.TransferableSkin);
			return false;
		}
		skin = new BoardSkinVisual.TransferableSkin
		{
			displayName = this.requestedSkinDisplayName,
			instance = this.activeSkinInstance,
			cosmetic = this.activeCosmetic,
			handle = this.skinLoadHandle
		};
		this.activeSkinInstance = null;
		this.activeCosmetic = null;
		this.skinLoadHandle = default(AsyncOperationHandle<GameObject>);
		this.DestroyActiveSkin();
		return true;
	}

	private void AttachSkin(BoardSkinVisual.TransferableSkin skin)
	{
		this.DestroyActiveSkin();
		this.requestedSkinDisplayName = skin.displayName;
		this.skinLoadHandle = skin.handle;
		this.activeSkinInstance = skin.instance;
		this.activeCosmetic = skin.cosmetic;
		this.activeSkinInstance.transform.SetParent(this.visualSlot, false);
		this.activeSkinInstance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
		this.activeSkinInstance.SetActive(true);
		this.SetDefaultVisualActive(false);
		HoverboardCosmetic hoverboardCosmetic = this.activeCosmetic;
		if (hoverboardCosmetic == null)
		{
			return;
		}
		hoverboardCosmetic.Apply(this.Color);
	}

	private void SetPendingSkin(BoardSkinVisual.TransferableSkin skin)
	{
		this.pendingSkin.Destroy();
		if (skin.instance != null)
		{
			Object.Destroy(skin.instance);
		}
		skin.instance = null;
		skin.cosmetic = null;
		if (!skin.HasLoadedPrefab)
		{
			skin.Destroy();
			return;
		}
		this.pendingSkin = skin;
	}

	public bool TryAttachPendingSkin()
	{
		if (!this.pendingSkin.IsValid)
		{
			return false;
		}
		BoardSkinVisual.TransferableSkin transferableSkin = this.pendingSkin;
		this.pendingSkin = default(BoardSkinVisual.TransferableSkin);
		this.AttachSkin(this.WithInstance(transferableSkin));
		return true;
	}

	private BoardSkinVisual.TransferableSkin WithInstance(BoardSkinVisual.TransferableSkin skin)
	{
		if (skin.instance == null)
		{
			skin.instance = Object.Instantiate<GameObject>(skin.handle.Result, this.visualSlot);
			skin.cosmetic = skin.instance.GetComponent<HoverboardCosmetic>();
		}
		return skin;
	}

	public void Clear()
	{
		this.pendingSkin.Destroy();
		this.DestroyActiveSkin();
	}

	private void DestroyActiveSkin()
	{
		this.skinLoadVersion++;
		this.requestedSkinDisplayName = null;
		if (this.skinLoadHandle.IsValid())
		{
			Addressables.Release<GameObject>(this.skinLoadHandle);
			this.skinLoadHandle = default(AsyncOperationHandle<GameObject>);
		}
		if (this.activeSkinInstance != null)
		{
			Object.Destroy(this.activeSkinInstance);
			this.activeSkinInstance = null;
			this.activeCosmetic = null;
		}
		this.SetDefaultVisualActive(true);
	}

	private void SetDefaultVisualActive(bool active)
	{
		if (this.defaultVisualInstance != null)
		{
			this.defaultVisualInstance.SetActive(active);
		}
	}

	private readonly GameObject owner;

	private readonly Transform visualSlot;

	private readonly GameObject defaultVisualInstance;

	private readonly Material colorMaterial;

	private GameObject activeSkinInstance;

	private HoverboardCosmetic activeCosmetic;

	private AsyncOperationHandle<GameObject> skinLoadHandle;

	private int skinLoadVersion;

	private string requestedSkinDisplayName;

	private BoardSkinVisual.TransferableSkin pendingSkin;

	private struct TransferableSkin
	{
		public bool IsValid
		{
			get
			{
				return this.instance != null || this.HasLoadedPrefab;
			}
		}

		public bool HasLoadedPrefab
		{
			get
			{
				return this.handle.IsValid() && this.handle.Status == AsyncOperationStatus.Succeeded && this.handle.Result != null;
			}
		}

		public void Destroy()
		{
			if (this.instance != null)
			{
				Object.Destroy(this.instance);
			}
			if (this.handle.IsValid())
			{
				Addressables.Release<GameObject>(this.handle);
			}
			this = default(BoardSkinVisual.TransferableSkin);
		}

		public string displayName;

		public GameObject instance;

		public HoverboardCosmetic cosmetic;

		public AsyncOperationHandle<GameObject> handle;
	}
}
