using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cosmetics;
using GorillaExtensions;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace GorillaNetworking.Store
{
	public class BundleManager : MonoBehaviour
	{
		private IEnumerable GetStoreBundles()
		{
			List<StoreBundleData> list = new List<StoreBundleData> { this.nullBundleData };
			list.AddRange(this._bundleScriptableObjects);
			foreach (StoreBundle storeBundle in this._storeBundles)
			{
				if (storeBundle.storeBundleData != null && !list.Contains(storeBundle.storeBundleData))
				{
					list.Add(storeBundle.storeBundleData);
				}
			}
			return list;
		}

		private static bool IsSpawnedStand(BundleStand stand)
		{
			Transform parent = stand.transform.parent;
			EndCapSpawnPoint endCapSpawnPoint = ((parent != null) ? parent.GetComponentInParent<EndCapSpawnPoint>(true) : null);
			return !(endCapSpawnPoint == null) && !(parent != endCapSpawnPoint.StandParent);
		}

		private void AddBundleScriptableObject(StoreBundleData bundleData)
		{
			if (bundleData != null && !this._bundleScriptableObjects.Contains(bundleData))
			{
				this._bundleScriptableObjects.Add(bundleData);
			}
		}

		public void Awake()
		{
			if (BundleManager.instance == null)
			{
				BundleManager.instance = this;
				return;
			}
			if (BundleManager.instance != this)
			{
				Object.Destroy(base.gameObject);
			}
		}

		private void Start()
		{
			this.GenerateBundleDictionaries();
			this.Initialize();
		}

		private void OnDestroy()
		{
			foreach (StoreBundle storeBundle in this._storeBundles)
			{
				storeBundle.Dispose();
			}
		}

		private void Initialize()
		{
			foreach (StoreBundle storeBundle in this._storeBundles)
			{
				storeBundle.InitializebundleStands();
			}
		}

		private void ValidateBundleData()
		{
			foreach (StoreBundle storeBundle in this._storeBundles)
			{
				storeBundle.ValidateBundleData();
			}
		}

		private void SpawnBundleStands()
		{
			foreach (StoreBundle storeBundle in this._storeBundles)
			{
				foreach (BundleStand bundleStand in storeBundle.bundleStands)
				{
					if (bundleStand != null && BundleManager.IsSpawnedStand(bundleStand))
					{
						Object.DestroyImmediate(bundleStand.gameObject);
					}
				}
			}
			this._spawnedBundleStands.Clear();
			this.storeBundlesById.Clear();
			this.storeBundlesBySKU.Clear();
			this._storeBundles.Clear();
			this._bundleScriptableObjects.Clear();
			foreach (BundleStand bundleStand2 in base.GetComponentsInChildren<BundleStand>(true))
			{
				if (BundleManager.IsSpawnedStand(bundleStand2))
				{
					Object.DestroyImmediate(bundleStand2.gameObject);
				}
			}
			for (int j = 0; j < this.BundleStands.Count; j++)
			{
				if (this.BundleStands[j].spawnLocation == null)
				{
					Debug.LogError("No spawn location set for Bundle Stand " + j.ToString());
				}
				else if (this.BundleStands[j].bundleStand == null)
				{
					Debug.LogError("No Bundle Stand set for Bundle Stand " + j.ToString());
				}
			}
			this.GenerateAllStoreBundleReferences();
			if (!this._bundleScriptableObjects.Contains(this.tryOnBundleButton1))
			{
				this.tryOnBundleButton1 = this.nullBundleData;
			}
			if (!this._bundleScriptableObjects.Contains(this.tryOnBundleButton2))
			{
				this.tryOnBundleButton2 = this.nullBundleData;
			}
			if (!this._bundleScriptableObjects.Contains(this.tryOnBundleButton3))
			{
				this.tryOnBundleButton3 = this.nullBundleData;
			}
			if (!this._bundleScriptableObjects.Contains(this.tryOnBundleButton4))
			{
				this.tryOnBundleButton4 = this.nullBundleData;
			}
			if (!this._bundleScriptableObjects.Contains(this.tryOnBundleButton5))
			{
				this.tryOnBundleButton5 = this.nullBundleData;
			}
		}

		public void ClearEverything()
		{
			foreach (StoreBundle storeBundle in this._storeBundles)
			{
				foreach (BundleStand bundleStand in storeBundle.bundleStands)
				{
					if (bundleStand != null && BundleManager.IsSpawnedStand(bundleStand))
					{
						Object.DestroyImmediate(bundleStand.gameObject);
					}
				}
				storeBundle.Dispose();
			}
			this._spawnedBundleStands.Clear();
			this.storeBundlesById.Clear();
			this.storeBundlesBySKU.Clear();
			this._storeBundles.Clear();
			this._bundleScriptableObjects.Clear();
			this.tryOnBundleButton1 = this.nullBundleData;
			this.tryOnBundleButton2 = this.nullBundleData;
			this.tryOnBundleButton3 = this.nullBundleData;
			this.tryOnBundleButton4 = this.nullBundleData;
			this.tryOnBundleButton5 = this.nullBundleData;
			foreach (BundleStand bundleStand2 in base.GetComponentsInChildren<BundleStand>(true))
			{
				if (BundleManager.IsSpawnedStand(bundleStand2))
				{
					Object.DestroyImmediate(bundleStand2.gameObject);
				}
			}
		}

		public void GenerateAllStoreBundleReferences()
		{
		}

		private void AddNewBundleStand(BundleStand bundleStand)
		{
			foreach (StoreBundle storeBundle in this._storeBundles)
			{
				if (storeBundle.playfabBundleID == bundleStand._bundleDataReference.playfabBundleID)
				{
					if (!storeBundle.bundleStands.Contains(bundleStand))
					{
						storeBundle.bundleStands.Add(bundleStand);
					}
					return;
				}
			}
			StoreBundle storeBundle2 = new StoreBundle(bundleStand._bundleDataReference);
			storeBundle2.bundleStands.Add(bundleStand);
			this._storeBundles.Add(storeBundle2);
		}

		public void GenerateBundleDictionaries()
		{
			this.storeBundlesById.Clear();
			this.storeBundlesBySKU.Clear();
			foreach (StoreBundle storeBundle in this._storeBundles)
			{
				this.storeBundlesById.Add(storeBundle.playfabBundleID, storeBundle);
				this.storeBundlesBySKU.Add(storeBundle.bundleSKU, storeBundle);
			}
		}

		public void BundlePurchaseButtonPressed(string playFabItemName, ICreatorCodeProvider ccp)
		{
			CosmeticsController.instance.PurchaseBundle(this.storeBundlesById[playFabItemName], ccp);
		}

		public void FixBundles()
		{
			this._storeBundles.Clear();
			for (int i = this._spawnedBundleStands.Count - 1; i >= 0; i--)
			{
				if (this._spawnedBundleStands[i].bundleStand == null)
				{
					this._spawnedBundleStands.RemoveAt(i);
				}
			}
			BundleStand[] componentsInChildren = base.GetComponentsInChildren<BundleStand>(true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				BundleStand bundle = componentsInChildren[j];
				if (BundleManager.IsSpawnedStand(bundle))
				{
					if (this._spawnedBundleStands.Any<SpawnedBundle>((SpawnedBundle x) => x.spawnLocationPath == bundle.transform.parent.gameObject.GetPath(3)))
					{
						SpawnedBundle spawnedBundle = this._spawnedBundleStands.First<SpawnedBundle>((SpawnedBundle x) => x.spawnLocationPath == bundle.transform.parent.gameObject.GetPath(3));
						if (spawnedBundle != null && spawnedBundle.bundleStand != bundle)
						{
							Object.DestroyImmediate(spawnedBundle.bundleStand.gameObject);
							spawnedBundle.bundleStand = bundle;
						}
					}
					else
					{
						this._spawnedBundleStands.Add(new SpawnedBundle
						{
							spawnLocationPath = bundle.transform.parent.gameObject.GetPath(3),
							bundleStand = bundle
						});
					}
				}
			}
			this.GenerateAllStoreBundleReferences();
		}

		public StoreBundleData[] GetTryOnButtons()
		{
			StoreBundleData[] array = new StoreBundleData[] { this.tryOnBundleButton1, this.tryOnBundleButton2, this.tryOnBundleButton3, this.tryOnBundleButton4, this.tryOnBundleButton5 };
			for (int i = 0; i < array.Length; i++)
			{
				if (!this.IsEmptyTryOnSlot(array[i]) && !this.IsBundleOnLiveStand(array[i]))
				{
					array[i] = this.nullBundleData;
				}
			}
			foreach (StoreBundleData storeBundleData in this._timedTryOnBundles)
			{
				if (Array.IndexOf<StoreBundleData>(array, storeBundleData) < 0)
				{
					int num = Array.FindIndex<StoreBundleData>(array, new Predicate<StoreBundleData>(this.IsEmptyTryOnSlot));
					if (num < 0)
					{
						Debug.LogWarning("BundleManager :: no free try on slot for timed bundle " + storeBundleData.playfabBundleID);
						break;
					}
					array[num] = storeBundleData;
				}
			}
			return array;
		}

		public void SetTimedTryOnBundle(StoreBundleData bundleData, EndCapSpawnPoint endCap, bool isLive, bool addToFreeSlot)
		{
			if (bundleData == null)
			{
				return;
			}
			HashSet<EndCapSpawnPoint> hashSet;
			if (!this._liveTimedEndCaps.TryGetValue(bundleData, out hashSet))
			{
				hashSet = new HashSet<EndCapSpawnPoint>();
				this._liveTimedEndCaps.Add(bundleData, hashSet);
			}
			if (isLive && addToFreeSlot)
			{
				hashSet.Add(endCap);
			}
			else
			{
				hashSet.Remove(endCap);
			}
			if (hashSet.Count > 0)
			{
				if (!this._timedTryOnBundles.Contains(bundleData))
				{
					this._timedTryOnBundles.Add(bundleData);
				}
			}
			else
			{
				this._timedTryOnBundles.Remove(bundleData);
			}
			if (this._tryOnBundlesStand != null)
			{
				this._tryOnBundlesStand.RefreshTryOnButtons();
			}
		}

		private bool IsEmptyTryOnSlot(StoreBundleData bundleData)
		{
			return bundleData == null || bundleData == this.nullBundleData || bundleData.playfabBundleID == "NULL";
		}

		private bool IsBundleOnLiveStand(StoreBundleData bundleData)
		{
			foreach (StoreBundle storeBundle in this._storeBundles)
			{
				if (!(storeBundle.storeBundleData != bundleData))
				{
					bool flag = false;
					foreach (BundleStand bundleStand in storeBundle.bundleStands)
					{
						if (!(bundleStand == null))
						{
							flag = true;
							EndCapSpawnPoint componentInParent = bundleStand.GetComponentInParent<EndCapSpawnPoint>(true);
							if (componentInParent == null || componentInParent.IsEndCapActive)
							{
								return true;
							}
						}
					}
					return !flag;
				}
			}
			return true;
		}

		public void NotifyBundleOfErrorByPlayFabID(string ItemId)
		{
			StoreBundle storeBundle;
			if (this.storeBundlesById.TryGetValue(ItemId, out storeBundle))
			{
				foreach (BundleStand bundleStand in storeBundle.bundleStands)
				{
					bundleStand.ErrorHappened();
				}
			}
		}

		public void NotifyBundleOfErrorBySKU(string ItemSKU)
		{
			StoreBundle storeBundle;
			if (this.storeBundlesBySKU.TryGetValue(ItemSKU, out storeBundle))
			{
				foreach (BundleStand bundleStand in storeBundle.bundleStands)
				{
					bundleStand.ErrorHappened();
				}
			}
		}

		public void MarkBundleOwnedByPlayFabID(string ItemId)
		{
			if (this.storeBundlesById.ContainsKey(ItemId))
			{
				this.storeBundlesById[ItemId].isOwned = true;
				foreach (BundleStand bundleStand in this.storeBundlesById[ItemId].bundleStands)
				{
					bundleStand.NotifyAlreadyOwn();
				}
			}
		}

		public void MarkBundleOwnedBySKU(string SKU)
		{
			if (this.storeBundlesBySKU.ContainsKey(SKU))
			{
				this.storeBundlesBySKU[SKU].isOwned = true;
				foreach (BundleStand bundleStand in this.storeBundlesBySKU[SKU].bundleStands)
				{
					bundleStand.NotifyAlreadyOwn();
				}
			}
		}

		public void CheckIfBundlesOwned()
		{
			foreach (StoreBundle storeBundle in this.storeBundlesById.Values)
			{
				if (storeBundle.isOwned)
				{
					foreach (BundleStand bundleStand in storeBundle.bundleStands)
					{
						bundleStand.NotifyAlreadyOwn();
					}
				}
			}
		}

		public void PressTryOnBundleButton(TryOnBundleButton pressedTryOnBundleButton, bool isLeftHand)
		{
			if (this._tryOnBundlesStand.IsNotNull())
			{
				TryOnBundlesStand tryOnBundlesStand = this._tryOnBundlesStand;
				if (tryOnBundlesStand == null)
				{
					return;
				}
				tryOnBundlesStand.PressTryOnBundleButton(pressedTryOnBundleButton, isLeftHand);
			}
		}

		public void PressPurchaseTryOnBundleButton()
		{
			TryOnBundlesStand tryOnBundlesStand = this._tryOnBundlesStand;
			if (tryOnBundlesStand == null)
			{
				return;
			}
			tryOnBundlesStand.PurchaseButtonPressed();
		}

		public void UpdateBundlePrice(string productSku, string productFormattedPrice)
		{
			if (this.storeBundlesBySKU.ContainsKey(productSku))
			{
				this.storeBundlesBySKU[productSku].TryUpdatePrice(productFormattedPrice);
			}
		}

		public void UpdateGtfcBundlePrice(string productSku, string productFormattedPrice)
		{
			BundleData bundleData;
			StoreBundle storeBundle;
			if (CosmeticsController.instance.TryGetBundleMapping(productSku, out bundleData) && bundleData.skuNameGTFC == productSku && this.storeBundlesById.TryGetValue(bundleData.playFabItemName, out storeBundle))
			{
				storeBundle.TryUpdateGtfcPrice(productFormattedPrice);
			}
		}

		public void CheckForNoPriceBundlesAndDefaultPrice()
		{
			foreach (KeyValuePair<string, StoreBundle> keyValuePair in this.storeBundlesBySKU)
			{
				string text;
				StoreBundle storeBundle;
				keyValuePair.Deconstruct(out text, out storeBundle);
				StoreBundle storeBundle2 = storeBundle;
				if (!storeBundle2.HasPrice)
				{
					storeBundle2.TryUpdatePrice(null);
				}
			}
		}

		public static volatile BundleManager instance;

		[FormerlySerializedAs("_TryOnBundlesStand")]
		public TryOnBundlesStand _tryOnBundlesStand;

		[SerializeField]
		private StoreBundleData nullBundleData;

		private List<StoreBundleData> _bundleScriptableObjects = new List<StoreBundleData>();

		[SerializeField]
		private List<StoreBundle> _storeBundles = new List<StoreBundle>();

		[FormerlySerializedAs("_SpawnedBundleStands")]
		[SerializeField]
		private List<SpawnedBundle> _spawnedBundleStands = new List<SpawnedBundle>();

		public Dictionary<string, StoreBundle> storeBundlesById = new Dictionary<string, StoreBundle>();

		public Dictionary<string, StoreBundle> storeBundlesBySKU = new Dictionary<string, StoreBundle>();

		[Header("Enable Advanced Search window in your settings to easily see all bundle prefabs")]
		[SerializeField]
		private List<BundleManager.BundleStandSpawn> BundleStands = new List<BundleManager.BundleStandSpawn>();

		[SerializeField]
		private StoreBundleData tryOnBundleButton1;

		[SerializeField]
		private StoreBundleData tryOnBundleButton2;

		[SerializeField]
		private StoreBundleData tryOnBundleButton3;

		[SerializeField]
		private StoreBundleData tryOnBundleButton4;

		[SerializeField]
		private StoreBundleData tryOnBundleButton5;

		private readonly List<StoreBundleData> _timedTryOnBundles = new List<StoreBundleData>();

		private readonly Dictionary<StoreBundleData, HashSet<EndCapSpawnPoint>> _liveTimedEndCaps = new Dictionary<StoreBundleData, HashSet<EndCapSpawnPoint>>();

		[Serializable]
		public class BundleStandSpawn
		{
			private static IEnumerable GetEndCapSpawnPoints()
			{
				EndCapSpawnPoint[] array = null;
				if (array == null)
				{
					array = Object.FindObjectsByType<EndCapSpawnPoint>(FindObjectsSortMode.None);
				}
				return array.Select<EndCapSpawnPoint, ValueDropdownItem>((EndCapSpawnPoint x) => new ValueDropdownItem(BundleManager.BundleStandSpawn.GetDropdownName(x), x));
			}

			private static string GetDropdownName(EndCapSpawnPoint spawnPoint)
			{
				Transform parent = spawnPoint.transform.parent;
				if (parent == null)
				{
					return spawnPoint.name;
				}
				if (parent.parent == null)
				{
					return parent.name + "/" + spawnPoint.name;
				}
				return string.Concat(new string[]
				{
					parent.parent.name,
					"/",
					parent.name,
					"/",
					spawnPoint.name
				});
			}

			public EndCapSpawnPoint spawnLocation;

			public BundleStand bundleStand;
		}
	}
}
