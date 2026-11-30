using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CosmeticRoom;
using Cosmetics;
using ExitGames.Client.Photon;
using GorillaExtensions;
using GorillaLocomotion;
using GorillaNetworking.Store;
using GorillaTag;
using GorillaTag.Cosmetics;
using GorillaTag.CosmeticSystem;
using GorillaTagScripts;
using GorillaTagScripts.Subscription;
using GorillaTagScripts.VirtualStumpCustomMaps;
using Photon.Pun;
using Photon.Realtime;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.CloudScriptModels;
using Steamworks;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Serialization;

namespace GorillaNetworking
{
	public class CosmeticsController : MonoBehaviour, IGorillaSliceableSimple, IBuildValidation
	{
		public static AllCosmeticsArraySO LoadedAllCosmeticsSO
		{
			get
			{
				if (!CosmeticsController.hasInstance || !CosmeticsController.instance.v2_allCosmeticsInfoAssetRef_isLoaded)
				{
					return null;
				}
				return CosmeticsController.instance.v2_allCosmeticsInfoAssetRef.Asset as AllCosmeticsArraySO;
			}
		}

		public CosmeticInfoV2[] v2_allCosmetics { get; private set; }

		public bool v2_allCosmeticsInfoAssetRef_isLoaded { get; private set; }

		public bool v2_isCosmeticPlayFabCatalogDataLoaded { get; private set; }

		private void V2Awake()
		{
			this._allCosmetics = null;
			base.StartCoroutine(this.V2_allCosmeticsInfoAssetRefSO_LoadCoroutine());
		}

		private IEnumerator V2_allCosmeticsInfoAssetRefSO_LoadCoroutine()
		{
			while (!PlayFabAuthenticator.instance)
			{
				yield return new WaitForSecondsRealtime(1f);
			}
			float[] retryWaitTimes = new float[]
			{
				1f, 2f, 4f, 4f, 10f, 10f, 10f, 10f, 10f, 10f,
				10f, 10f, 10f, 10f, 30f
			};
			int retryCount = 0;
			AsyncOperationHandle<AllCosmeticsArraySO> newSysAllCosmeticsAsyncOp;
			for (;;)
			{
				Debug.Log(string.Format("Attempting to load runtime key \"{0}\" ", this.v2_allCosmeticsInfoAssetRef.RuntimeKey) + string.Format("(Attempt: {0})", retryCount + 1));
				newSysAllCosmeticsAsyncOp = this.v2_allCosmeticsInfoAssetRef.LoadAssetAsync();
				yield return newSysAllCosmeticsAsyncOp;
				if (ApplicationQuittingState.IsQuitting)
				{
					break;
				}
				if (!newSysAllCosmeticsAsyncOp.IsValid())
				{
					Debug.LogError("`newSysAllCosmeticsAsyncOp` (should never happen) became invalid some how.");
				}
				if (newSysAllCosmeticsAsyncOp.Status == AsyncOperationStatus.Succeeded)
				{
					goto Block_4;
				}
				Debug.LogError(string.Format("Failed to load \"{0}\". ", this.v2_allCosmeticsInfoAssetRef.RuntimeKey) + "Error: " + newSysAllCosmeticsAsyncOp.OperationException.Message);
				float num = retryWaitTimes[Mathf.Min(retryCount, retryWaitTimes.Length - 1)];
				yield return new WaitForSecondsRealtime(num);
				int num2 = retryCount;
				retryCount = num2 + 1;
				newSysAllCosmeticsAsyncOp = default(AsyncOperationHandle<AllCosmeticsArraySO>);
			}
			yield break;
			Block_4:
			this.V2_allCosmeticsInfoAssetRef_LoadSucceeded(newSysAllCosmeticsAsyncOp.Result);
			yield break;
		}

		private void V2_allCosmeticsInfoAssetRef_LoadSucceeded(AllCosmeticsArraySO allCosmeticsSO)
		{
			if (allCosmeticsSO.objectPools != null)
			{
				ObjectPools.AddPools(allCosmeticsSO.objectPools.pools);
			}
			else
			{
				Debug.LogError("AllCosmeticsArraySO has no objectPools, so cosmetic projectiles and effects have no pools.");
			}
			this.v2_allCosmetics = new CosmeticInfoV2[allCosmeticsSO.sturdyAssetRefs.Length];
			for (int i = 0; i < allCosmeticsSO.sturdyAssetRefs.Length; i++)
			{
				this.v2_allCosmetics[i] = allCosmeticsSO.sturdyAssetRefs[i].obj.info;
			}
			this._allCosmetics = new List<CosmeticsController.CosmeticItem>(allCosmeticsSO.sturdyAssetRefs.Length);
			for (int j = 0; j < this.v2_allCosmetics.Length; j++)
			{
				CosmeticInfoV2 cosmeticInfoV = this.v2_allCosmetics[j];
				string playFabID = cosmeticInfoV.playFabID;
				this._allCosmeticsDictV2[playFabID] = cosmeticInfoV;
				CosmeticsController.CosmeticItem cosmeticItem = default(CosmeticsController.CosmeticItem);
				cosmeticItem.itemName = playFabID;
				cosmeticItem.itemCategory = cosmeticInfoV.category;
				cosmeticItem.isHoldable = cosmeticInfoV.hasHoldableParts;
				cosmeticItem.displayName = playFabID;
				cosmeticItem.itemPicture = cosmeticInfoV.icon;
				cosmeticItem.overrideDisplayName = cosmeticInfoV.displayName;
				cosmeticItem.bothHandsHoldable = cosmeticInfoV.usesBothHandSlots;
				cosmeticItem.isNullItem = false;
				cosmeticItem.collectionParentLinks = cosmeticInfoV.collectionParentLinks;
				CosmeticCollectionSlotDefinition[] collectionSlots = cosmeticInfoV.collectionSlots;
				cosmeticItem.collectionSlotCount = ((collectionSlots != null) ? collectionSlots.Length : 0);
				cosmeticItem.collectionIsCycling = cosmeticInfoV.collectionIsCycling;
				cosmeticItem.collectionUsesIndexTargeting = cosmeticInfoV.collectionUsesIndexTargeting;
				cosmeticItem.appliedCosmeticPlayFabID = cosmeticInfoV.appliedCosmeticPlayFabID ?? string.Empty;
				CosmeticsController.CosmeticItem cosmeticItem2 = cosmeticItem;
				this._allCosmetics.Add(cosmeticItem2);
			}
			this.collectablesByParentID = new Dictionary<string, List<CosmeticsController.CosmeticItem>>();
			for (int k = 0; k < this._allCosmetics.Count; k++)
			{
				CosmeticCollectionParentLink[] collectionParentLinks = this._allCosmetics[k].collectionParentLinks;
				if (collectionParentLinks != null)
				{
					for (int l = 0; l < collectionParentLinks.Length; l++)
					{
						string parentPlayFabID = collectionParentLinks[l].parentPlayFabID;
						if (!string.IsNullOrEmpty(parentPlayFabID))
						{
							List<CosmeticsController.CosmeticItem> list;
							if (!this.collectablesByParentID.TryGetValue(parentPlayFabID, out list))
							{
								list = new List<CosmeticsController.CosmeticItem>();
								this.collectablesByParentID[parentPlayFabID] = list;
							}
							list.Add(this._allCosmetics[k]);
						}
					}
				}
			}
			this.v2_allCosmeticsInfoAssetRef_isLoaded = true;
			Action v2_allCosmeticsInfoAssetRef_OnPostLoad = this.V2_allCosmeticsInfoAssetRef_OnPostLoad;
			if (v2_allCosmeticsInfoAssetRef_OnPostLoad == null)
			{
				return;
			}
			v2_allCosmeticsInfoAssetRef_OnPostLoad();
		}

		public bool TryGetCosmeticInfoV2(string playFabId, out CosmeticInfoV2 cosmeticInfo)
		{
			return this._allCosmeticsDictV2.TryGetValue(playFabId, out cosmeticInfo);
		}

		private void V2_ConformCosmeticItemV1DisplayName(ref CosmeticsController.CosmeticItem cosmetic)
		{
			if (cosmetic.itemName == cosmetic.displayName)
			{
				return;
			}
			cosmetic.overrideDisplayName = cosmetic.displayName;
			cosmetic.displayName = cosmetic.itemName;
		}

		internal void InitializeCosmeticStands()
		{
			foreach (CosmeticStand cosmeticStand in this.cosmeticStands)
			{
				if (cosmeticStand != null)
				{
					cosmeticStand.InitializeCosmetic();
				}
			}
		}

		public static bool hasInstance { get; private set; }

		public string PurchaseLocation
		{
			get
			{
				return this.purchaseLocation;
			}
			set
			{
				this.purchaseLocation = value;
			}
		}

		private string ConsumePurchaseLocation()
		{
			if (this.purchaseLocation.IsNullOrEmpty())
			{
				return GorillaTagger.Instance.offlineVRRig.zoneEntity.currentZone.ToString();
			}
			string text = this.purchaseLocation;
			this.purchaseLocation = null;
			return text;
		}

		public List<CosmeticsController.CosmeticItem> allCosmetics
		{
			get
			{
				return this._allCosmetics;
			}
			set
			{
				this._allCosmetics = value;
			}
		}

		public bool allCosmeticsDict_isInitialized { get; private set; }

		public Dictionary<string, CosmeticsController.CosmeticItem> allCosmeticsDict
		{
			get
			{
				return this._allCosmeticsDict;
			}
		}

		public bool allCosmeticsItemIDsfromDisplayNamesDict_isInitialized { get; private set; }

		public Dictionary<string, string> allCosmeticsItemIDsfromDisplayNamesDict
		{
			get
			{
				return this._allCosmeticsItemIDsfromDisplayNamesDict;
			}
		}

		public CosmeticsController.CosmeticItem FindCosmeticByAnyName(string cosmeticName)
		{
			if (string.IsNullOrEmpty(cosmeticName))
			{
				return this.nullItem;
			}
			if (!this.allCosmeticsDict_isInitialized || !this.allCosmeticsItemIDsfromDisplayNamesDict_isInitialized)
			{
				return this.allCosmetics.Find((CosmeticsController.CosmeticItem x) => cosmeticName == x.displayName || cosmeticName == x.overrideDisplayName || cosmeticName == x.itemName);
			}
			CosmeticsController.CosmeticItem cosmeticItem;
			if (this._allCosmeticsDict.TryGetValue(cosmeticName, out cosmeticItem))
			{
				return cosmeticItem;
			}
			string text;
			CosmeticsController.CosmeticItem cosmeticItem2;
			if (this._allCosmeticsItemIDsfromDisplayNamesDict.TryGetValue(cosmeticName, out text) && this._allCosmeticsDict.TryGetValue(text, out cosmeticItem2))
			{
				return cosmeticItem2;
			}
			return default(CosmeticsController.CosmeticItem);
		}

		public CosmeticAnchorAntiIntersectOffsets defaultClipOffsets
		{
			get
			{
				return CosmeticAnchorAntiIntersectOffsets.Identity;
			}
		}

		public bool isHidingCosmeticsFromRemotePlayers { get; private set; }

		public void AddWardrobeInstance(WardrobeInstance instance)
		{
			this.wardrobes.Add(instance);
			this.UpdateWardrobeModelsAndButtons();
		}

		public void RemoveWardrobeInstance(WardrobeInstance instance)
		{
			this.wardrobes.Remove(instance);
		}

		public bool IsOwnedByPlayFabID(string playFabID)
		{
			return this.unlockedCosmetics.FindIndex((CosmeticsController.CosmeticItem x) => x.itemName == playFabID) >= 0;
		}

		public int GetOwnedCollectableCount(string parentPlayFabID)
		{
			int num = 0;
			for (int i = 0; i < this.unlockedCosmetics.Count; i++)
			{
				if (this.unlockedCosmetics[i].IsCollectableOf(parentPlayFabID))
				{
					num++;
				}
			}
			return num;
		}

		private int GetRemainingCollectableSlots(string parentPlayFabID)
		{
			CosmeticsController.CosmeticItem cosmeticItem;
			if (!this.allCosmeticsDict.TryGetValue(parentPlayFabID, out cosmeticItem))
			{
				return 0;
			}
			List<CosmeticsController.CosmeticItem> list;
			int num = (cosmeticItem.collectionIsCycling ? (this.collectablesByParentID.TryGetValue(parentPlayFabID, out list) ? list.Count : 0) : cosmeticItem.collectionSlotCount) - this.GetOwnedCollectableCount(parentPlayFabID);
			if (num <= 0)
			{
				return 0;
			}
			return num;
		}

		public bool CanPurchaseCollectable(string collectablePlayFabID)
		{
			CosmeticsController.CosmeticItem cosmeticItem;
			if (!this.allCosmeticsDict.TryGetValue(collectablePlayFabID, out cosmeticItem))
			{
				return false;
			}
			if (!cosmeticItem.IsCollectable)
			{
				return true;
			}
			CosmeticCollectionParentLink[] collectionParentLinks = cosmeticItem.collectionParentLinks;
			for (int i = 0; i < collectionParentLinks.Length; i++)
			{
				string parentPlayFabID = collectionParentLinks[i].parentPlayFabID;
				if (!string.IsNullOrEmpty(parentPlayFabID) && this.IsOwnedByPlayFabID(parentPlayFabID) && this.GetRemainingCollectableSlots(parentPlayFabID) > 0)
				{
					return true;
				}
			}
			return false;
		}

		public void BuildCanonicalCollectableOrder(string parentPlayFabID, List<CosmeticsController.CosmeticItem> result)
		{
			result.Clear();
			List<CosmeticsController.CosmeticItem> list;
			if (string.IsNullOrEmpty(parentPlayFabID) || !this.collectablesByParentID.TryGetValue(parentPlayFabID, out list))
			{
				return;
			}
			result.AddRange(list);
			CosmeticInfoV2 cosmeticInfoV;
			bool seriesOrder = this.TryGetCosmeticInfoV2(parentPlayFabID, out cosmeticInfoV) && cosmeticInfoV.collectionIsCycling && cosmeticInfoV.collectionUsesSeriesOrder;
			result.Sort(delegate(CosmeticsController.CosmeticItem a, CosmeticsController.CosmeticItem b)
			{
				if (seriesOrder)
				{
					int num = a.GetSeriesIndexForParent(parentPlayFabID);
					int num2 = b.GetSeriesIndexForParent(parentPlayFabID);
					if (num < 0)
					{
						num = int.MaxValue;
					}
					if (num2 < 0)
					{
						num2 = int.MaxValue;
					}
					if (num != num2)
					{
						return num.CompareTo(num2);
					}
				}
				return string.CompareOrdinal(a.itemName, b.itemName);
			});
		}

		public int GetCanonicalCollectableIndex(string parentPlayFabID, string itemName)
		{
			this.BuildCanonicalCollectableOrder(parentPlayFabID, CosmeticsController.scratchCanonicalIndexList);
			for (int i = 0; i < CosmeticsController.scratchCanonicalIndexList.Count; i++)
			{
				if (CosmeticsController.scratchCanonicalIndexList[i].itemName == itemName)
				{
					return i;
				}
			}
			return -1;
		}

		public static void PopulateCollectionDisplayOnRoot(GameObject rootObj, CosmeticsController.CosmeticItem parentItem, VRRig rig)
		{
			if (rootObj == null || parentItem.collectionSlotCount <= 0 || !CosmeticsController.hasInstance)
			{
				return;
			}
			CosmeticInfoV2 cosmeticInfoV;
			if (!CosmeticsController.instance.TryGetCosmeticInfoV2(parentItem.itemName, out cosmeticInfoV))
			{
				return;
			}
			if (cosmeticInfoV.collectionSlots == null || cosmeticInfoV.collectionSlots.Length == 0)
			{
				return;
			}
			CosmeticCollectionDisplay cosmeticCollectionDisplay;
			if (!rootObj.TryGetComponent<CosmeticCollectionDisplay>(out cosmeticCollectionDisplay))
			{
				cosmeticCollectionDisplay = rootObj.AddComponent<CosmeticCollectionDisplay>();
			}
			List<CosmeticsController.CosmeticItem> list = new List<CosmeticsController.CosmeticItem>();
			bool flag = false;
			if (rig.isLocal)
			{
				CosmeticsController.instance.BuildCanonicalCollectableOrder(parentItem.itemName, CosmeticsController.scratchCanonicalCollectables);
				CosmeticsController.CosmeticItem cosmeticItem = CosmeticsController.instance.tryOnCollectableItem;
				flag = !cosmeticItem.isNullItem && cosmeticItem.IsCollectableOf(parentItem.itemName) && VRRig.LocalRig != null && VRRig.LocalRig.inTryOnRoom;
				for (int i = 0; i < CosmeticsController.scratchCanonicalCollectables.Count; i++)
				{
					CosmeticsController.CosmeticItem cosmeticItem2 = CosmeticsController.scratchCanonicalCollectables[i];
					bool flag2 = CosmeticsController.instance.IsOwnedByPlayFabID(cosmeticItem2.itemName);
					bool flag3 = flag && cosmeticItem2.itemName == cosmeticItem.itemName;
					if (flag2 || flag3)
					{
						list.Add(cosmeticItem2);
					}
				}
				if (cosmeticCollectionDisplay.ContentMatches(list))
				{
					CosmeticCollectionDisplay.Register(rig, parentItem.itemName, cosmeticCollectionDisplay, rig.isLocal);
					return;
				}
			}
			else
			{
				CosmeticsController.instance.BuildCanonicalCollectableOrder(parentItem.itemName, list);
				if (cosmeticCollectionDisplay.ContentMatches(list))
				{
					CosmeticCollectionDisplay.Register(rig, parentItem.itemName, cosmeticCollectionDisplay, rig.isLocal);
					CosmeticsController.CollectionState collectionState;
					if (rig.remoteCycleStates.TryGetValue(parentItem.itemName, out collectionState))
					{
						cosmeticCollectionDisplay.SetVisibleMask(collectionState.visibleMask);
						cosmeticCollectionDisplay.SetActiveIndex(collectionState.activeIndex);
					}
					return;
				}
			}
			cosmeticCollectionDisplay.Populate(list, cosmeticInfoV, rootObj.transform);
			if (flag)
			{
				cosmeticCollectionDisplay.PersistLocalState();
			}
			CosmeticCollectionDisplay.Register(rig, parentItem.itemName, cosmeticCollectionDisplay, rig.isLocal);
			CosmeticsController.CollectionState collectionState3;
			if (rig.isLocal)
			{
				CosmeticsController.CollectionState collectionState2;
				if (CosmeticsController.instance.localCycleStates.TryGetValue(new ValueTuple<VRRig, string>(rig, parentItem.itemName), out collectionState2))
				{
					cosmeticCollectionDisplay.SetVisibleMask(collectionState2.visibleMask);
					cosmeticCollectionDisplay.SetActiveIndex(collectionState2.activeIndex);
					return;
				}
			}
			else if (rig.remoteCycleStates.TryGetValue(parentItem.itemName, out collectionState3))
			{
				cosmeticCollectionDisplay.SetVisibleMask(collectionState3.visibleMask);
				cosmeticCollectionDisplay.SetActiveIndex(collectionState3.activeIndex);
			}
		}

		public int CurrencyBalance
		{
			get
			{
				return this.currencyBalance;
			}
		}

		public CosmeticSO EarlyAccessSupporterPackCosmeticSO
		{
			get
			{
				return this.m_earlyAccessSupporterPackCosmeticSO;
			}
		}

		public void Awake()
		{
			if (CosmeticsController.instance == null)
			{
				CosmeticsController.instance = this;
				CosmeticsController.hasInstance = true;
			}
			else if (CosmeticsController.instance != this)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			using (List<CosmeticsController.CosmeticAutoGrant>.Enumerator enumerator = this.cosmeticAutoGrants.GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					CosmeticsController.CosmeticAutoGrant cag = enumerator.Current;
					if (!cag.titleDataCheck.key.IsNullOrEmpty())
					{
						if (this.CosmeticAutoGrantTitleDataChecks == null)
						{
							this.CosmeticAutoGrantTitleDataChecks = new Dictionary<string, float>();
						}
						this.CosmeticAutoGrantTitleDataCheckCount++;
						Action<string> <>9__1;
						Action<PlayFabError> <>9__2;
						PlayFabTitleDataCache.RegisterOnLoad(delegate(PlayFabTitleDataCache cache)
						{
							string key = cag.titleDataCheck.key;
							Action<string> action;
							if ((action = <>9__1) == null)
							{
								action = (<>9__1 = delegate(string data)
								{
									float num = 1f;
									float.TryParse(data, out num);
									this.CosmeticAutoGrantTitleDataChecks.AddOrUpdate(cag.titleDataCheck.key, num);
									this.CosmeticAutoGrantTitleDataCheckCount--;
								});
							}
							Action<PlayFabError> action2;
							if ((action2 = <>9__2) == null)
							{
								action2 = (<>9__2 = delegate(PlayFabError e)
								{
									Debug.LogError(string.Format("Error getting autogrant data: {0}", e));
									this.CosmeticAutoGrantTitleDataChecks.AddOrUpdate(cag.titleDataCheck.key, 1f);
									this.CosmeticAutoGrantTitleDataCheckCount--;
								});
							}
							cache.GetTitleData(key, action, action2, false);
						});
					}
				}
			}
			this.V2Awake();
			if (base.gameObject.activeSelf)
			{
				this.catalog = "DLC";
				this.currencyName = "SR";
				this.nullItem = default(CosmeticsController.CosmeticItem);
				this.nullItem.itemName = "null";
				this.nullItem.displayName = "NOTHING";
				this.nullItem.itemPicture = Resources.Load<Sprite>("CosmeticNull_Icon");
				this.nullItem.itemPictureResourceString = "";
				this.nullItem.overrideDisplayName = "NOTHING";
				this.nullItem.meshAtlasResourceString = "";
				this.nullItem.meshResourceString = "";
				this.nullItem.materialResourceString = "";
				this.nullItem.isNullItem = true;
				this.itemToBuy = this.nullItem;
				this._allCosmeticsDict[this.nullItem.itemName] = this.nullItem;
				this._allCosmeticsItemIDsfromDisplayNamesDict[this.nullItem.displayName] = this.nullItem.itemName;
				this.tryOnCollectableItem = this.nullItem;
				for (int i = 0; i < 35; i++)
				{
					this.tryOnSet.items[i] = this.nullItem;
					this.tempUnlockedSet.items[i] = this.nullItem;
					this.activeMergedSet.items[i] = this.nullItem;
				}
				if (this.cosmeticsPages == null || this.cosmeticsPages.Length < 19)
				{
					this.cosmeticsPages = new int[19];
				}
				this.cosmeticsPages[0] = 0;
				this.cosmeticsPages[1] = 0;
				this.cosmeticsPages[2] = 0;
				this.cosmeticsPages[3] = 0;
				this.cosmeticsPages[4] = 0;
				this.cosmeticsPages[5] = 0;
				this.cosmeticsPages[6] = 0;
				this.cosmeticsPages[7] = 0;
				this.cosmeticsPages[8] = 0;
				this.cosmeticsPages[9] = 0;
				this.cosmeticsPages[10] = 0;
				this.cosmeticsPages[11] = 0;
				this.cosmeticsPages[12] = 0;
				this.cosmeticsPages[13] = 0;
				this.cosmeticsPages[14] = 0;
				this.cosmeticsPages[15] = 0;
				this.cosmeticsPages[16] = 0;
				this.cosmeticsPages[17] = 0;
				this.cosmeticsPages[18] = 0;
				this.itemLists[0] = this.unlockedHats;
				this.itemLists[1] = this.unlockedFaces;
				this.itemLists[2] = this.unlockedBadges;
				this.itemLists[3] = this.unlockedPaws;
				this.itemLists[4] = this.unlockedFurs;
				this.itemLists[5] = this.unlockedShirts;
				this.itemLists[6] = this.unlockedPants;
				this.itemLists[7] = this.unlockedArms;
				this.itemLists[8] = this.unlockedBacks;
				this.itemLists[9] = this.unlockedChests;
				this.itemLists[10] = this.unlockedTagFX;
				this.itemLists[11] = this.unlockedEars;
				this.itemLists[12] = this.unlockedNoses;
				this.itemLists[13] = this.unlockedGlasses;
				this.itemLists[14] = this.unlockedEyes;
				this.itemLists[15] = this.unlockedMouths;
				this.itemLists[16] = this.unlockedHair;
				this.itemLists[17] = this.unlockedFacialHair;
				this.itemLists[18] = this.unlockedNeck;
				this.itemLists[19] = this.unlockedHoverboards;
				this.updateCosmeticsRetries = 0;
				this.maxUpdateCosmeticsRetries = 5;
				base.StartCoroutine(this.CheckCanGetDaily());
			}
			CreatorCodes.Initialize();
		}

		private void ApplyCosmeticAutoGrant(string itemId, List<ItemInstance> inventory)
		{
			if (GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null)
			{
				GorillaTagger.Instance.offlineVRRig.AddCosmetic(itemId, 0);
			}
			if (inventory != null && inventory.Exists((ItemInstance item) => item.ItemId == itemId))
			{
				return;
			}
			if (GorillaServer.Instance == null || !this.cosmeticAutoGrantClaimsRequested.Add(itemId))
			{
				return;
			}
			GorillaServer.Instance.ClaimItem(itemId, delegate(GorillaServer.ClaimItemResponse response)
			{
				if (!response.granted)
				{
					Debug.LogError("CosmeticAutoGrant: server refused ClaimItem for " + itemId);
					return;
				}
				this.UpdateMyCosmetics();
				this.StartCoroutine(this.CheckIfMyCosmeticsUpdated(itemId));
			}, delegate(string error)
			{
				Debug.LogError("CosmeticAutoGrant: ClaimItem failed for " + itemId + ": " + error);
				if (error != null && error.Contains("PlayFabIdNotFound"))
				{
					return;
				}
				this.cosmeticAutoGrantClaimsRequested.Remove(itemId);
			});
		}

		public bool IsGlobalCosmeticAutoGrant(string playFabID)
		{
			if (this.CosmeticAutoGrantTitleDataChecks == null || this.CosmeticAutoGrantTitleDataCheckCount > 0 || GorillaComputer.instance == null)
			{
				return false;
			}
			foreach (CosmeticsController.CosmeticAutoGrant cosmeticAutoGrant in this.cosmeticAutoGrants)
			{
				float num;
				if (!(cosmeticAutoGrant.cosmeticItem == null) && !(cosmeticAutoGrant.cosmeticItem.info.playFabID != playFabID) && !cosmeticAutoGrant.titleDataCheck.key.IsNullOrEmpty() && cosmeticAutoGrant.reqAccountDays <= 0 && !(cosmeticAutoGrant.ReqAccountCreationDate < GorillaComputer.instance.GetServerTime()) && this.CosmeticAutoGrantTitleDataChecks.TryGetValue(cosmeticAutoGrant.titleDataCheck.key, out num) && cosmeticAutoGrant.titleDataCheck.value <= num)
				{
					return true;
				}
			}
			return false;
		}

		public void Start()
		{
			PlayFabTitleDataCache.Instance.GetTitleData("BundleData", delegate(string data)
			{
				this.bundleList.FromJson(data);
			}, delegate(PlayFabError e)
			{
				Debug.LogError(string.Format("Error getting bundle data: {0}", e));
			}, false);
			this.anchorOverrides = GorillaTagger.Instance.offlineVRRig.GetComponent<VRRigAnchorOverrides>();
		}

		public void OnEnable()
		{
			GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
			if (SteamManager.Initialized && this._steamMicroTransactionAuthorizationResponse == null)
			{
				this._steamMicroTransactionAuthorizationResponse = Callback<MicroTxnAuthorizationResponse_t>.Create(new Callback<MicroTxnAuthorizationResponse_t>.DispatchDelegate(this.ProcessSteamCallback));
			}
		}

		public void OnDisable()
		{
			Callback<MicroTxnAuthorizationResponse_t> steamMicroTransactionAuthorizationResponse = this._steamMicroTransactionAuthorizationResponse;
			if (steamMicroTransactionAuthorizationResponse != null)
			{
				steamMicroTransactionAuthorizationResponse.Unregister();
			}
			GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
		}

		public void SliceUpdate()
		{
		}

		public static bool CompareCategoryToSavedCosmeticSlots(CosmeticsController.CosmeticCategory category, CosmeticsController.CosmeticSlots slot)
		{
			switch (category)
			{
			case CosmeticsController.CosmeticCategory.Hat:
				return slot == CosmeticsController.CosmeticSlots.Hat;
			case CosmeticsController.CosmeticCategory.Badge:
				return CosmeticsController.CosmeticSlots.Badge == slot;
			case CosmeticsController.CosmeticCategory.Face:
				return CosmeticsController.CosmeticSlots.Face == slot;
			case CosmeticsController.CosmeticCategory.Paw:
				return slot == CosmeticsController.CosmeticSlots.HandRight || slot == CosmeticsController.CosmeticSlots.HandLeft;
			case CosmeticsController.CosmeticCategory.Chest:
				return CosmeticsController.CosmeticSlots.Chest == slot;
			case CosmeticsController.CosmeticCategory.Fur:
				return CosmeticsController.CosmeticSlots.Fur == slot;
			case CosmeticsController.CosmeticCategory.Shirt:
				return CosmeticsController.CosmeticSlots.Shirt == slot;
			case CosmeticsController.CosmeticCategory.Back:
				return slot == CosmeticsController.CosmeticSlots.BackLeft || slot == CosmeticsController.CosmeticSlots.BackRight;
			case CosmeticsController.CosmeticCategory.Arms:
				return slot == CosmeticsController.CosmeticSlots.ArmLeft || slot == CosmeticsController.CosmeticSlots.ArmRight;
			case CosmeticsController.CosmeticCategory.Pants:
				return CosmeticsController.CosmeticSlots.Pants == slot;
			case CosmeticsController.CosmeticCategory.TagEffect:
				return CosmeticsController.CosmeticSlots.TagEffect == slot;
			case CosmeticsController.CosmeticCategory.Ears:
				return slot == CosmeticsController.CosmeticSlots.EarLeft || slot == CosmeticsController.CosmeticSlots.EarRight || slot == CosmeticsController.CosmeticSlots.EarBoth;
			case CosmeticsController.CosmeticCategory.Nose:
				return slot == CosmeticsController.CosmeticSlots.NoseLeft || slot == CosmeticsController.CosmeticSlots.NoseRight || slot == CosmeticsController.CosmeticSlots.NoseBoth;
			case CosmeticsController.CosmeticCategory.Glasses:
				return slot == CosmeticsController.CosmeticSlots.GlassesLeft || slot == CosmeticsController.CosmeticSlots.GlassesRight || slot == CosmeticsController.CosmeticSlots.GlassesBoth;
			case CosmeticsController.CosmeticCategory.Eyes:
				return slot == CosmeticsController.CosmeticSlots.EyeLeft || slot == CosmeticsController.CosmeticSlots.EyeRight || slot == CosmeticsController.CosmeticSlots.EyeBoth;
			case CosmeticsController.CosmeticCategory.Mouth:
				return CosmeticsController.CosmeticSlots.Mouth == slot;
			case CosmeticsController.CosmeticCategory.Hair:
				return CosmeticsController.CosmeticSlots.Hair == slot;
			case CosmeticsController.CosmeticCategory.FacialHair:
				return CosmeticsController.CosmeticSlots.FacialHair == slot;
			case CosmeticsController.CosmeticCategory.Neck:
				return CosmeticsController.CosmeticSlots.Neck == slot;
			case CosmeticsController.CosmeticCategory.Hoverboard:
				return CosmeticsController.CosmeticSlots.Hoverboard == slot;
			default:
				return false;
			}
		}

		public static CosmeticsController.CosmeticSlots CategoryToNonTransferrableSlot(CosmeticsController.CosmeticCategory category)
		{
			switch (category)
			{
			case CosmeticsController.CosmeticCategory.Hat:
				return CosmeticsController.CosmeticSlots.Hat;
			case CosmeticsController.CosmeticCategory.Badge:
				return CosmeticsController.CosmeticSlots.Badge;
			case CosmeticsController.CosmeticCategory.Face:
				return CosmeticsController.CosmeticSlots.Face;
			case CosmeticsController.CosmeticCategory.Paw:
				return CosmeticsController.CosmeticSlots.HandRight;
			case CosmeticsController.CosmeticCategory.Chest:
				return CosmeticsController.CosmeticSlots.Chest;
			case CosmeticsController.CosmeticCategory.Fur:
				return CosmeticsController.CosmeticSlots.Fur;
			case CosmeticsController.CosmeticCategory.Shirt:
				return CosmeticsController.CosmeticSlots.Shirt;
			case CosmeticsController.CosmeticCategory.Back:
				return CosmeticsController.CosmeticSlots.Back;
			case CosmeticsController.CosmeticCategory.Arms:
				return CosmeticsController.CosmeticSlots.Arms;
			case CosmeticsController.CosmeticCategory.Pants:
				return CosmeticsController.CosmeticSlots.Pants;
			case CosmeticsController.CosmeticCategory.TagEffect:
				return CosmeticsController.CosmeticSlots.TagEffect;
			case CosmeticsController.CosmeticCategory.Ears:
				return CosmeticsController.CosmeticSlots.EarBoth;
			case CosmeticsController.CosmeticCategory.Nose:
				return CosmeticsController.CosmeticSlots.NoseBoth;
			case CosmeticsController.CosmeticCategory.Glasses:
				return CosmeticsController.CosmeticSlots.GlassesBoth;
			case CosmeticsController.CosmeticCategory.Eyes:
				return CosmeticsController.CosmeticSlots.EyeBoth;
			case CosmeticsController.CosmeticCategory.Mouth:
				return CosmeticsController.CosmeticSlots.Mouth;
			case CosmeticsController.CosmeticCategory.Hair:
				return CosmeticsController.CosmeticSlots.Hair;
			case CosmeticsController.CosmeticCategory.FacialHair:
				return CosmeticsController.CosmeticSlots.FacialHair;
			case CosmeticsController.CosmeticCategory.Neck:
				return CosmeticsController.CosmeticSlots.Neck;
			case CosmeticsController.CosmeticCategory.Hoverboard:
				return CosmeticsController.CosmeticSlots.Hoverboard;
			default:
				return CosmeticsController.CosmeticSlots.Count;
			}
		}

		private CosmeticsController.CosmeticSlots DropPositionToCosmeticSlot(BodyDockPositions.DropPositions pos)
		{
			switch (pos)
			{
			case BodyDockPositions.DropPositions.LeftArm:
				return CosmeticsController.CosmeticSlots.ArmLeft;
			case BodyDockPositions.DropPositions.RightArm:
				return CosmeticsController.CosmeticSlots.ArmRight;
			case BodyDockPositions.DropPositions.LeftArm | BodyDockPositions.DropPositions.RightArm:
				break;
			case BodyDockPositions.DropPositions.Chest:
				return CosmeticsController.CosmeticSlots.Chest;
			default:
				if (pos == BodyDockPositions.DropPositions.LeftBack)
				{
					return CosmeticsController.CosmeticSlots.BackLeft;
				}
				if (pos == BodyDockPositions.DropPositions.RightBack)
				{
					return CosmeticsController.CosmeticSlots.BackRight;
				}
				break;
			}
			return CosmeticsController.CosmeticSlots.Count;
		}

		private static BodyDockPositions.DropPositions CosmeticSlotToDropPosition(CosmeticsController.CosmeticSlots slot)
		{
			switch (slot)
			{
			case CosmeticsController.CosmeticSlots.ArmLeft:
				return BodyDockPositions.DropPositions.LeftArm;
			case CosmeticsController.CosmeticSlots.ArmRight:
				return BodyDockPositions.DropPositions.RightArm;
			case CosmeticsController.CosmeticSlots.BackLeft:
				return BodyDockPositions.DropPositions.LeftBack;
			case CosmeticsController.CosmeticSlots.BackRight:
				return BodyDockPositions.DropPositions.RightBack;
			case CosmeticsController.CosmeticSlots.Chest:
				return BodyDockPositions.DropPositions.Chest;
			}
			return BodyDockPositions.DropPositions.None;
		}

		public void AddItemCheckout(ItemCheckout newItemCheckout)
		{
			if (this.itemCheckouts.Contains(newItemCheckout))
			{
				return;
			}
			this.itemCheckouts.Add(newItemCheckout);
			this.UpdateShoppingCart();
			this.FormattedPurchaseText(this.finalLine, this.leftCheckoutPurchaseButtonString, this.rightCheckoutPurchaseButtonString, this.leftCheckoutPurchaseButtonOn, this.rightCheckoutPurchaseButtonOn);
			if (!this.itemToBuy.isNullItem)
			{
				this.RefreshItemToBuyPreview();
			}
		}

		public void RemoveItemCheckout(ItemCheckout checkoutToRemove)
		{
			this.itemCheckouts.RemoveIfContains(checkoutToRemove);
		}

		public void AddFittingRoom(FittingRoom newFittingRoom)
		{
			if (this.fittingRooms.Contains(newFittingRoom))
			{
				return;
			}
			this.fittingRooms.Add(newFittingRoom);
			this.UpdateShoppingCart();
		}

		public void RemoveFittingRoom(FittingRoom fittingRoomToRemove)
		{
			this.fittingRooms.RemoveIfContains(fittingRoomToRemove);
		}

		private void SaveItemPreference(CosmeticsController.CosmeticSlots slot, int slotIdx, CosmeticsController.CosmeticItem newItem)
		{
			PlayerPrefs.SetString(CosmeticsController.CosmeticSet.SlotPlayerPreferenceName(slot), newItem.itemName);
			PlayerPrefs.Save();
		}

		public void SaveCurrentItemPreferences()
		{
			for (int i = 0; i < 35; i++)
			{
				CosmeticsController.CosmeticSlots cosmeticSlots = (CosmeticsController.CosmeticSlots)i;
				CosmeticsController.CosmeticItem cosmeticItem = this.currentWornSet.items[i];
				if (cosmeticItem.itemName == "Slingshot")
				{
					cosmeticItem = this.nullItem;
				}
				this.SaveItemPreference(cosmeticSlots, i, cosmeticItem);
			}
		}

		private void ApplyCosmeticToSet(CosmeticsController.CosmeticSet set, CosmeticsController.CosmeticItem newItem, int slotIdx, CosmeticsController.CosmeticSlots slot, bool applyToPlayerPrefs, List<CosmeticsController.CosmeticSlots> appliedSlots)
		{
			if (((set != null) ? set.items : null) == null || slotIdx < 0 || slotIdx >= set.items.Length)
			{
				string text = string.Format("[{0}] slotIdx {1} ({2}) out of range for set of ", "ApplyCosmeticToSet", slotIdx, slot);
				string text2 = "{0} items. item='{1}' category={2}";
				int? num;
				if (set == null)
				{
					num = null;
				}
				else
				{
					CosmeticsController.CosmeticItem[] items = set.items;
					num = ((items != null) ? new int?(items.Length) : null);
				}
				Debug.LogError(text + string.Format(text2, num ?? (-1), newItem.itemName, newItem.itemCategory));
				return;
			}
			CosmeticsController.CosmeticItem cosmeticItem = ((set.items[slotIdx].itemName == newItem.itemName) ? this.nullItem : newItem);
			set.items[slotIdx] = cosmeticItem;
			if (applyToPlayerPrefs)
			{
				this.SaveItemPreference(slot, slotIdx, cosmeticItem);
			}
			appliedSlots.Add(slot);
		}

		public static void ClearTryOnCollectable()
		{
			if (!CosmeticsController.hasInstance)
			{
				return;
			}
			CosmeticsController.instance.tryOnCollectableItem = CosmeticsController.instance.nullItem;
		}

		private void PrivApplyCosmeticItemToSet(CosmeticsController.CosmeticSet set, CosmeticsController.CosmeticItem newItem, bool isLeftHand, bool applyToPlayerPrefs, List<CosmeticsController.CosmeticSlots> appliedSlots)
		{
			if (newItem.isNullItem)
			{
				return;
			}
			if (newItem.itemCategory == CosmeticsController.CosmeticCategory.Collectable)
			{
				if (set == this.tryOnSet)
				{
					this.tryOnCollectableItem = newItem;
				}
				return;
			}
			if (set == this.tryOnSet)
			{
				CosmeticsController.ClearTryOnCollectable();
			}
			VRRig.LocalRig.cosmeticsObjectRegistry.Cosmetic(newItem.itemName);
			if (CosmeticsController.CosmeticSet.IsHoldable(newItem))
			{
				BodyDockPositions.DockingResult dockingResult = GorillaTagger.Instance.offlineVRRig.GetComponent<BodyDockPositions>().ToggleWithHandedness(newItem.displayName, isLeftHand, newItem.bothHandsHoldable);
				foreach (BodyDockPositions.DropPositions dropPositions in dockingResult.positionsDisabled)
				{
					CosmeticsController.CosmeticSlots cosmeticSlots = this.DropPositionToCosmeticSlot(dropPositions);
					if (cosmeticSlots != CosmeticsController.CosmeticSlots.Count)
					{
						int num = (int)cosmeticSlots;
						set.items[num] = this.nullItem;
						if (applyToPlayerPrefs)
						{
							this.SaveItemPreference(cosmeticSlots, num, this.nullItem);
						}
					}
				}
				using (List<BodyDockPositions.DropPositions>.Enumerator enumerator = dockingResult.dockedPosition.GetEnumerator())
				{
					while (enumerator.MoveNext())
					{
						BodyDockPositions.DropPositions dropPositions2 = enumerator.Current;
						if (dropPositions2 != BodyDockPositions.DropPositions.None)
						{
							CosmeticsController.CosmeticSlots cosmeticSlots2 = this.DropPositionToCosmeticSlot(dropPositions2);
							if (cosmeticSlots2 != CosmeticsController.CosmeticSlots.Count)
							{
								int num2 = (int)cosmeticSlots2;
								set.items[num2] = newItem;
								if (applyToPlayerPrefs)
								{
									this.SaveItemPreference(cosmeticSlots2, num2, newItem);
								}
								appliedSlots.Add(cosmeticSlots2);
							}
						}
					}
					return;
				}
			}
			if (newItem.itemCategory == CosmeticsController.CosmeticCategory.Paw)
			{
				CosmeticsController.CosmeticSlots cosmeticSlots3 = (isLeftHand ? CosmeticsController.CosmeticSlots.HandLeft : CosmeticsController.CosmeticSlots.HandRight);
				int num3 = (int)cosmeticSlots3;
				this.ApplyCosmeticToSet(set, newItem, num3, cosmeticSlots3, applyToPlayerPrefs, appliedSlots);
				CosmeticsController.CosmeticSlots cosmeticSlots4 = CosmeticsController.CosmeticSet.OppositeSlot(cosmeticSlots3);
				int num4 = (int)cosmeticSlots4;
				if (newItem.bothHandsHoldable)
				{
					this.ApplyCosmeticToSet(set, this.nullItem, num4, cosmeticSlots4, applyToPlayerPrefs, appliedSlots);
					return;
				}
				if (set.items[num4].itemName == newItem.itemName)
				{
					this.ApplyCosmeticToSet(set, this.nullItem, num4, cosmeticSlots4, applyToPlayerPrefs, appliedSlots);
				}
				if (set.items[num4].bothHandsHoldable)
				{
					this.ApplyCosmeticToSet(set, this.nullItem, num4, cosmeticSlots4, applyToPlayerPrefs, appliedSlots);
					return;
				}
			}
			else
			{
				CosmeticsController.CosmeticSlots cosmeticSlots5 = CosmeticsController.CategoryToNonTransferrableSlot(newItem.itemCategory);
				if (cosmeticSlots5 == CosmeticsController.CosmeticSlots.Count)
				{
					return;
				}
				int num5 = (int)cosmeticSlots5;
				this.ApplyCosmeticToSet(set, newItem, num5, cosmeticSlots5, applyToPlayerPrefs, appliedSlots);
			}
		}

		public void ApplyCosmeticItemToSet(CosmeticsController.CosmeticSet set, CosmeticsController.CosmeticItem newItem, bool isLeftHand, bool applyToPlayerPrefs)
		{
			this.ApplyCosmeticItemToSet(set, newItem, isLeftHand, applyToPlayerPrefs, CosmeticsController._g_default_outAppliedSlotsList_for_applyCosmeticItemToSet);
		}

		public void ApplyCosmeticItemToSet(CosmeticsController.CosmeticSet set, CosmeticsController.CosmeticItem newItem, bool isLeftHand, bool applyToPlayerPrefs, List<CosmeticsController.CosmeticSlots> outAppliedSlotsList)
		{
			outAppliedSlotsList.Clear();
			if (newItem.itemCategory == CosmeticsController.CosmeticCategory.Set)
			{
				bool flag = false;
				Dictionary<CosmeticsController.CosmeticItem, bool> dictionary = new Dictionary<CosmeticsController.CosmeticItem, bool>();
				foreach (string text in newItem.bundledItems)
				{
					CosmeticsController.CosmeticItem itemFromDict = this.GetItemFromDict(text);
					if (this.AnyMatch(set, itemFromDict))
					{
						flag = true;
						dictionary.Add(itemFromDict, true);
					}
					else
					{
						dictionary.Add(itemFromDict, false);
					}
				}
				using (Dictionary<CosmeticsController.CosmeticItem, bool>.Enumerator enumerator = dictionary.GetEnumerator())
				{
					while (enumerator.MoveNext())
					{
						KeyValuePair<CosmeticsController.CosmeticItem, bool> keyValuePair = enumerator.Current;
						if (flag)
						{
							if (keyValuePair.Value)
							{
								this.PrivApplyCosmeticItemToSet(set, keyValuePair.Key, isLeftHand, applyToPlayerPrefs, outAppliedSlotsList);
							}
						}
						else
						{
							this.PrivApplyCosmeticItemToSet(set, keyValuePair.Key, isLeftHand, applyToPlayerPrefs, outAppliedSlotsList);
						}
					}
					return;
				}
			}
			this.PrivApplyCosmeticItemToSet(set, newItem, isLeftHand, applyToPlayerPrefs, outAppliedSlotsList);
		}

		public void RemoveCosmeticItemFromSet(CosmeticsController.CosmeticSet set, string itemName, bool applyToPlayerPrefs)
		{
			this.cachedSet.CopyItems(set);
			for (int i = 0; i < 35; i++)
			{
				if (set.items[i].displayName == itemName)
				{
					set.items[i] = this.nullItem;
					if (applyToPlayerPrefs)
					{
						this.SaveItemPreference((CosmeticsController.CosmeticSlots)i, i, this.nullItem);
					}
				}
			}
			VRRig offlineVRRig = GorillaTagger.Instance.offlineVRRig;
			BodyDockPositions component = offlineVRRig.GetComponent<BodyDockPositions>();
			set.ActivateCosmetics(this.cachedSet, offlineVRRig, component, offlineVRRig.cosmeticsObjectRegistry);
		}

		public bool IsReadyForLocalTryOn(string itemName)
		{
			CosmeticsController.CosmeticItem cosmeticItem;
			return (this.allCosmeticsDict.TryGetValue(itemName, out cosmeticItem) && cosmeticItem.itemCategory == CosmeticsController.CosmeticCategory.Hoverboard) || VRRig.LocalRig.cosmeticsObjectRegistry.Cosmetic(itemName) != null;
		}

		private async void RepressButton(FittingRoomButton pressedButton, bool isLeftHand)
		{
			float timeEntered = Time.time;
			float maxTime = 1f;
			if (pressedButton.currentCosmeticItem.itemCategory == CosmeticsController.CosmeticCategory.Set)
			{
				CosmeticsController.CosmeticItem itemSet = pressedButton.currentCosmeticItem;
				bool flag = true;
				while (flag)
				{
					if (Time.time > timeEntered + maxTime)
					{
						return;
					}
					await Awaitable.EndOfFrameAsync(default(CancellationToken));
					flag = false;
					for (int i = 0; i < itemSet.bundledItems.Length; i++)
					{
						if (!this.IsReadyForLocalTryOn(itemSet.bundledItems[i]))
						{
							flag = true;
						}
					}
				}
				itemSet = default(CosmeticsController.CosmeticItem);
			}
			else
			{
				while (!this.IsReadyForLocalTryOn(pressedButton.currentCosmeticItem.itemName))
				{
					if (Time.time > timeEntered + maxTime)
					{
						return;
					}
					await Awaitable.EndOfFrameAsync(default(CancellationToken));
				}
			}
			this.PressFittingRoomButton(pressedButton, isLeftHand);
		}

		public void PressFittingRoomButton(FittingRoomButton pressedFittingRoomButton, bool isLeftHand)
		{
			if (pressedFittingRoomButton.currentCosmeticItem.itemName == null || pressedFittingRoomButton.currentCosmeticItem.itemName == this.nullItem.itemName || pressedFittingRoomButton.currentCosmeticItem.itemName == "")
			{
				return;
			}
			if (pressedFittingRoomButton.currentCosmeticItem.itemCategory == CosmeticsController.CosmeticCategory.Set)
			{
				CosmeticsController.CosmeticItem currentCosmeticItem = pressedFittingRoomButton.currentCosmeticItem;
				bool flag = false;
				for (int i = 0; i < currentCosmeticItem.bundledItems.Length; i++)
				{
					if (!this.IsReadyForLocalTryOn(currentCosmeticItem.bundledItems[i]))
					{
						flag = true;
					}
				}
				if (flag)
				{
					this.RepressButton(pressedFittingRoomButton, isLeftHand);
					return;
				}
			}
			else if (!this.IsReadyForLocalTryOn(pressedFittingRoomButton.currentCosmeticItem.itemName))
			{
				this.RepressButton(pressedFittingRoomButton, isLeftHand);
				return;
			}
			TryOnBundlesStand tryOnBundlesStand = BundleManager.instance._tryOnBundlesStand;
			if (tryOnBundlesStand != null)
			{
				tryOnBundlesStand.ClearSelectedBundle();
			}
			this.ApplyCosmeticItemToSet(this.tryOnSet, pressedFittingRoomButton.currentCosmeticItem, isLeftHand, false);
			this.UpdateShoppingCart();
			this.UpdateWornCosmetics(true);
		}

		public CosmeticsController.EWearingCosmeticSet CheckIfCosmeticSetMatchesItemSet(CosmeticsController.CosmeticSet set, string itemName)
		{
			return this.CheckIfCosmeticSetMatchesItems(set, this.allCosmeticsDict[itemName].bundledItems);
		}

		public CosmeticsController.EWearingCosmeticSet CheckIfCosmeticSetMatchesItems(CosmeticsController.CosmeticSet set, string[] bundledItems)
		{
			CosmeticsController.EWearingCosmeticSet ewearingCosmeticSet = CosmeticsController.EWearingCosmeticSet.NotASet;
			if (bundledItems != null && bundledItems.Length != 0)
			{
				foreach (string text in bundledItems)
				{
					if (this.AnyMatch(set, this.allCosmeticsDict[text]))
					{
						if (ewearingCosmeticSet == CosmeticsController.EWearingCosmeticSet.NotASet)
						{
							ewearingCosmeticSet = CosmeticsController.EWearingCosmeticSet.Complete;
						}
						else if (ewearingCosmeticSet == CosmeticsController.EWearingCosmeticSet.NotWearing)
						{
							ewearingCosmeticSet = CosmeticsController.EWearingCosmeticSet.Partial;
						}
					}
					else if (ewearingCosmeticSet == CosmeticsController.EWearingCosmeticSet.NotASet)
					{
						ewearingCosmeticSet = CosmeticsController.EWearingCosmeticSet.NotWearing;
					}
					else if (ewearingCosmeticSet == CosmeticsController.EWearingCosmeticSet.Complete)
					{
						ewearingCosmeticSet = CosmeticsController.EWearingCosmeticSet.Partial;
					}
				}
			}
			return ewearingCosmeticSet;
		}

		public void PressCosmeticStandButton(CosmeticStand pressedStand)
		{
			this.searchIndex = this.currentCart.IndexOf(pressedStand.thisCosmeticItem);
			if (this.searchIndex != -1)
			{
				GorillaTelemetry.PostShopEvent(GorillaTagger.Instance.offlineVRRig, GTShopEventType.cart_item_remove, pressedStand.thisCosmeticItem);
				this.currentCart.RemoveAt(this.searchIndex);
				pressedStand.isOn = false;
				for (int i = 0; i < 35; i++)
				{
					if (pressedStand.thisCosmeticItem.itemName == this.tryOnSet.items[i].itemName)
					{
						this.tryOnSet.items[i] = this.nullItem;
					}
				}
			}
			else
			{
				GorillaTelemetry.PostShopEvent(GorillaTagger.Instance.offlineVRRig, GTShopEventType.cart_item_add, pressedStand.thisCosmeticItem);
				this.currentCart.Insert(0, pressedStand.thisCosmeticItem);
				pressedStand.isOn = true;
				if (this.currentCart.Count > this.numFittingRoomButtons)
				{
					foreach (CosmeticStand cosmeticStand in this.cosmeticStands)
					{
						if (!(cosmeticStand == null) && cosmeticStand.thisCosmeticItem.itemName == this.currentCart[this.numFittingRoomButtons].itemName)
						{
							cosmeticStand.isOn = false;
							cosmeticStand.UpdateColor();
							break;
						}
					}
					this.currentCart.RemoveAt(this.numFittingRoomButtons);
				}
			}
			pressedStand.UpdateColor();
			this.UpdateShoppingCart();
		}

		public void PressWardrobeItemButton(CosmeticsController.CosmeticItem cosmeticItem, bool isLeftHand, bool isTempCosm)
		{
			if (cosmeticItem.isNullItem)
			{
				return;
			}
			CosmeticsController.CosmeticItem itemFromDict = this.GetItemFromDict(cosmeticItem.itemName);
			if (isTempCosm)
			{
				this.PressTemporaryWardrobeItemButton(itemFromDict, isLeftHand);
			}
			else
			{
				this.PressWardrobeItemButton(itemFromDict, isLeftHand);
			}
			this.UpdateWornCosmetics(true);
			Action onCosmeticsUpdated = this.OnCosmeticsUpdated;
			if (onCosmeticsUpdated == null)
			{
				return;
			}
			onCosmeticsUpdated();
		}

		private void PressWardrobeItemButton(CosmeticsController.CosmeticItem item, bool isLeftHand)
		{
			List<CosmeticsController.CosmeticSlots> list = CollectionPool<List<CosmeticsController.CosmeticSlots>, CosmeticsController.CosmeticSlots>.Get();
			if (list.Capacity < 16)
			{
				list.Capacity = 16;
			}
			this.ApplyCosmeticItemToSet(this.currentWornSet, item, isLeftHand, true, list);
			foreach (CosmeticsController.CosmeticSlots cosmeticSlots in list)
			{
				this.tryOnSet.items[(int)cosmeticSlots] = this.nullItem;
			}
			CollectionPool<List<CosmeticsController.CosmeticSlots>, CosmeticsController.CosmeticSlots>.Release(list);
			this.UpdateShoppingCart();
		}

		private void PressTemporaryWardrobeItemButton(CosmeticsController.CosmeticItem item, bool isLeftHand)
		{
			this.ApplyCosmeticItemToSet(this.tempUnlockedSet, item, isLeftHand, false);
		}

		public void PressWardrobeFunctionButton(string function)
		{
			uint num = <PrivateImplementationDetails>.ComputeStringHash(function);
			if (num <= 2554875734U)
			{
				if (num <= 1274632466U)
				{
					if (num <= 306900080U)
					{
						if (num != 292255708U)
						{
							if (num == 306900080U)
							{
								if (function == "left")
								{
									this.cosmeticsPages[this.wardrobeType] = this.cosmeticsPages[this.wardrobeType] - 1;
									if (this.cosmeticsPages[this.wardrobeType] < 0)
									{
										this.cosmeticsPages[this.wardrobeType] = (this.itemLists[this.wardrobeType].Count - 1) / 3;
									}
								}
							}
						}
						else if (function == "face")
						{
							if (this.wardrobeType == 1)
							{
								return;
							}
							this.wardrobeType = 1;
						}
					}
					else if (num != 895779448U)
					{
						if (num != 1139653707U)
						{
							if (num == 1274632466U)
							{
								if (function == "neck")
								{
									if (this.wardrobeType == 18)
									{
										return;
									}
									this.wardrobeType = 18;
								}
							}
						}
						else if (function == "eyes")
						{
							if (this.wardrobeType == 14)
							{
								return;
							}
							this.wardrobeType = 14;
						}
					}
					else if (function == "badge")
					{
						if (this.wardrobeType == 2)
						{
							return;
						}
						this.wardrobeType = 2;
					}
				}
				else if (num <= 1948615132U)
				{
					if (num != 1538531746U)
					{
						if (num == 1948615132U)
						{
							if (function == "mouth")
							{
								if (this.wardrobeType == 15)
								{
									return;
								}
								this.wardrobeType = 15;
							}
						}
					}
					else if (function == "back")
					{
						if (this.wardrobeType == 7)
						{
							return;
						}
						this.wardrobeType = 7;
					}
				}
				else if (num != 2028154341U)
				{
					if (num != 2441953354U)
					{
						if (num == 2554875734U)
						{
							if (function == "chest")
							{
								if (this.wardrobeType == 8)
								{
									return;
								}
								this.wardrobeType = 8;
							}
						}
					}
					else if (function == "nose")
					{
						if (this.wardrobeType == 12)
						{
							return;
						}
						this.wardrobeType = 12;
					}
				}
				else if (function == "right")
				{
					this.cosmeticsPages[this.wardrobeType] = this.cosmeticsPages[this.wardrobeType] + 1;
					if (this.cosmeticsPages[this.wardrobeType] > (this.itemLists[this.wardrobeType].Count - 1) / 3)
					{
						this.cosmeticsPages[this.wardrobeType] = 0;
					}
				}
			}
			else if (num <= 3300536096U)
			{
				if (num <= 2953262278U)
				{
					if (num != 2633735346U)
					{
						if (num == 2953262278U)
						{
							if (function == "outfit")
							{
								if (this.wardrobeType == 5)
								{
									return;
								}
								this.wardrobeType = 5;
							}
						}
					}
					else if (function == "arms")
					{
						if (this.wardrobeType == 6)
						{
							return;
						}
						this.wardrobeType = 6;
					}
				}
				else if (num != 3034286914U)
				{
					if (num != 3081164502U)
					{
						if (num == 3300536096U)
						{
							if (function == "hand")
							{
								if (this.wardrobeType == 3)
								{
									return;
								}
								this.wardrobeType = 3;
							}
						}
					}
					else if (function == "tagEffect")
					{
						if (this.wardrobeType == 10)
						{
							return;
						}
						this.wardrobeType = 10;
					}
				}
				else if (function == "fur")
				{
					if (this.wardrobeType == 4)
					{
						return;
					}
					this.wardrobeType = 4;
				}
			}
			else if (num <= 3568727737U)
			{
				if (num != 3470052505U)
				{
					if (num != 3568683773U)
					{
						if (num == 3568727737U)
						{
							if (function == "hair")
							{
								if (this.wardrobeType == 16)
								{
									return;
								}
								this.wardrobeType = 16;
							}
						}
					}
					else if (function == "reserved")
					{
						if (this.wardrobeType == 9)
						{
							return;
						}
						this.wardrobeType = 9;
					}
				}
				else if (function == "facialHair")
				{
					if (this.wardrobeType == 17)
					{
						return;
					}
					this.wardrobeType = 17;
				}
			}
			else if (num != 3620438587U)
			{
				if (num != 4072609730U)
				{
					if (num == 4283805504U)
					{
						if (function == "ears")
						{
							if (this.wardrobeType == 11)
							{
								return;
							}
							this.wardrobeType = 11;
						}
					}
				}
				else if (function == "hat")
				{
					if (this.wardrobeType == 0)
					{
						return;
					}
					this.wardrobeType = 0;
				}
			}
			else if (function == "glasses")
			{
				if (this.wardrobeType == 13)
				{
					return;
				}
				this.wardrobeType = 13;
			}
			this.UpdateWardrobeModelsAndButtons();
			Action onCosmeticsUpdated = this.OnCosmeticsUpdated;
			if (onCosmeticsUpdated == null)
			{
				return;
			}
			onCosmeticsUpdated();
		}

		public void ClearCheckout(bool sendEvent)
		{
			if (sendEvent)
			{
				GorillaTelemetry.PostShopEvent(GorillaTagger.Instance.offlineVRRig, GTShopEventType.checkout_cancel, this.currentCart);
			}
			this.itemToBuy = this.nullItem;
			this.RefreshItemToBuyPreview();
			this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.Start;
			this.ProcessPurchaseItemState(null, false);
		}

		public bool RemoveItemFromCart(CosmeticsController.CosmeticItem cosmeticItem)
		{
			this.searchIndex = this.currentCart.IndexOf(cosmeticItem);
			if (this.searchIndex != -1)
			{
				this.currentCart.RemoveAt(this.searchIndex);
				for (int i = 0; i < 35; i++)
				{
					if (cosmeticItem.itemName == this.tryOnSet.items[i].itemName)
					{
						this.tryOnSet.items[i] = this.nullItem;
					}
				}
				return true;
			}
			return false;
		}

		public void ClearCheckoutAndCart(bool sendEvent)
		{
			this.currentCart.Clear();
			this.tryOnSet.ClearSet(this.nullItem);
			CosmeticsController.ClearTryOnCollectable();
			this.ClearCheckout(sendEvent);
		}

		public void PressCheckoutCartButton(CheckoutCartButton pressedCheckoutCartButton, bool isLeftHand)
		{
			if (this.currentPurchaseItemStage != CosmeticsController.PurchaseItemStages.Buying)
			{
				this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.CheckoutButtonPressed;
				this.tryOnSet.ClearSet(this.nullItem);
				CosmeticsController.ClearTryOnCollectable();
				if (this.itemToBuy.displayName == pressedCheckoutCartButton.currentCosmeticItem.displayName)
				{
					this.itemToBuy = this.nullItem;
					this.RefreshItemToBuyPreview();
				}
				else
				{
					this.itemToBuy = pressedCheckoutCartButton.currentCosmeticItem;
					this.checkoutCartButtonPressedWithLeft = isLeftHand;
					this.RefreshItemToBuyPreview();
				}
				this.ProcessPurchaseItemState(null, isLeftHand);
				this.UpdateShoppingCart();
			}
		}

		private void RefreshItemToBuyPreview()
		{
			if (this.itemToBuy.bundledItems != null && this.itemToBuy.bundledItems.Length != 0)
			{
				List<string> list = new List<string>();
				foreach (string text in this.itemToBuy.bundledItems)
				{
					this.tempItem = this.GetItemFromDict(text);
					list.Add(this.tempItem.displayName);
				}
				this.iterator = 0;
				while (this.iterator < this.itemCheckouts.Count)
				{
					if (!this.itemCheckouts[this.iterator].IsNull())
					{
						this.itemCheckouts[this.iterator].checkoutHeadModel.SetCosmeticActiveArray(list.ToArray(), new bool[list.Count]);
					}
					this.iterator++;
				}
			}
			else
			{
				this.iterator = 0;
				while (this.iterator < this.itemCheckouts.Count)
				{
					if (!this.itemCheckouts[this.iterator].IsNull())
					{
						this.itemCheckouts[this.iterator].checkoutHeadModel.SetCosmeticActive(this.itemToBuy.displayName, false);
					}
					this.iterator++;
				}
			}
			this.ApplyCosmeticItemToSet(this.tryOnSet, this.itemToBuy, this.checkoutCartButtonPressedWithLeft, false);
			this.UpdateWornCosmetics(true);
		}

		public void PressPurchaseItemButton(PurchaseItemButton pressedPurchaseItemButton, bool isLeftHand)
		{
			this.ProcessPurchaseItemState(pressedPurchaseItemButton.buttonSide, isLeftHand);
		}

		public async void PurchaseBundle(StoreBundle bundleToPurchase, ICreatorCodeProvider ccp)
		{
			if (bundleToPurchase.playfabBundleID != "NULL")
			{
				string text = string.Empty;
				NexusGroupId[] array = null;
				if (ccp != null)
				{
					ccp.GetCreatorCode(out text, out array);
				}
				ATM_Manager.instance.SwitchToStage(ATM_Manager.ATMStages.Begin);
				this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.Start;
				this.ProcessPurchaseItemState("left", false);
				this.buyingBundle = true;
				if (bundleToPurchase.nexusCreatorCode != null)
				{
					text = bundleToPurchase.nexusCreatorCode.Code;
					array = new NexusGroupId[] { bundleToPurchase.nexusCreatorCode.GroupId };
				}
				BundleData bundleData2;
				BundleData bundleData = ((SubscriptionManager.IsLocalSubscribed() && this.bundleList.TryGetBundle(bundleToPurchase.playfabBundleID, out bundleData2)) ? bundleData2 : default(BundleData));
				string text2 = (bundleData.playFabItemNameGTFC.IsNullOrEmpty() ? bundleToPurchase.playfabBundleID : bundleData.playFabItemNameGTFC);
				if (bundleData.skuNameGTFC.IsNullOrEmpty())
				{
					string bundleSKU = bundleToPurchase.bundleSKU;
				}
				if (text.IsNullOrEmpty())
				{
					this.itemToPurchase = text2;
					this.SteamPurchase();
				}
				else
				{
					this.itemToPurchase = text2;
					NexusManager.MemberCode memberCode = await CreatorCodes.CheckValidationCoroutineJIT(((ccp != null) ? ccp.TerminalId : null) ?? string.Empty, text, array);
					if (memberCode != null)
					{
						if (this.buyingBundle)
						{
							this.SetValidatedCreatorCode(memberCode.memberCode, memberCode.groupId.Code, ((ccp != null) ? ccp.TerminalId : null) ?? string.Empty);
							this.SteamPurchase();
						}
					}
					else
					{
						this.OnCreatorCodeFailure();
					}
				}
			}
		}

		private void OnCreatorCodeFailure()
		{
			this.buyingBundle = false;
		}

		public void PressEarlyAccessButton()
		{
			this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.Start;
			this.ProcessPurchaseItemState("left", false);
			this.buyingBundle = true;
			this.itemToPurchase = this.BundlePlayfabItemName;
			ATM_Manager.instance.shinyRocksCost = (float)this.BundleShinyRocks;
			this.SteamPurchase();
		}

		public void ProcessPurchaseItemState(string buttonSide, bool isLeftHand)
		{
			switch (this.currentPurchaseItemStage)
			{
			case CosmeticsController.PurchaseItemStages.Start:
				this.itemToBuy = this.nullItem;
				this.FormattedPurchaseText("SELECT AN ITEM FROM YOUR CART TO PURCHASE!", null, null, false, false);
				this.UpdateShoppingCart();
				return;
			case CosmeticsController.PurchaseItemStages.CheckoutButtonPressed:
				GorillaTelemetry.PostShopEvent(GorillaTagger.Instance.offlineVRRig, GTShopEventType.checkout_start, this.currentCart);
				this.searchIndex = this.unlockedCosmetics.FindIndex((CosmeticsController.CosmeticItem x) => this.itemToBuy.itemName == x.itemName);
				if (this.searchIndex > -1)
				{
					this.FormattedPurchaseText("YOU ALREADY OWN THIS ITEM!", "-", "-", true, true);
					this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.ItemOwned;
					return;
				}
				if (this.itemToBuy.cost <= this.currencyBalance)
				{
					this.FormattedPurchaseText("DO YOU WANT TO BUY THIS ITEM?", "NO!", "YES!", false, false);
					this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.ItemSelected;
					return;
				}
				this.FormattedPurchaseText("INSUFFICIENT SHINY ROCKS FOR THIS ITEM!", "-", "-", true, true);
				this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.Start;
				return;
			case CosmeticsController.PurchaseItemStages.ItemSelected:
				if (buttonSide == "right")
				{
					GorillaTelemetry.PostShopEvent(GorillaTagger.Instance.offlineVRRig, GTShopEventType.item_select, this.itemToBuy);
					this.FormattedPurchaseText("ARE YOU REALLY SURE?", "YES! I NEED IT!", "LET ME THINK ABOUT IT", false, false);
					this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.FinalPurchaseAcknowledgement;
					return;
				}
				this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.CheckoutButtonPressed;
				this.ProcessPurchaseItemState(null, isLeftHand);
				return;
			case CosmeticsController.PurchaseItemStages.ItemOwned:
			case CosmeticsController.PurchaseItemStages.Buying:
				break;
			case CosmeticsController.PurchaseItemStages.FinalPurchaseAcknowledgement:
				if (buttonSide == "left")
				{
					this.FormattedPurchaseText("PURCHASING ITEM...", "-", "-", true, true);
					this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.Buying;
					this.isLastHandTouchedLeft = isLeftHand;
					this.PurchaseItem();
					return;
				}
				this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.CheckoutButtonPressed;
				this.ProcessPurchaseItemState(null, isLeftHand);
				return;
			case CosmeticsController.PurchaseItemStages.Success:
			{
				this.FormattedPurchaseText("SUCCESS! ENJOY YOUR NEW ITEM!", "-", "-", true, true);
				GorillaTagger.Instance.offlineVRRig.AddCosmetic(this.itemToBuy.itemName, 0);
				CosmeticsController.CosmeticItem itemFromDict = this.GetItemFromDict(this.itemToBuy.itemName);
				if (itemFromDict.bundledItems != null)
				{
					foreach (string text in itemFromDict.bundledItems)
					{
						GorillaTagger.Instance.offlineVRRig.AddCosmetic(text, 0);
					}
				}
				this.tryOnSet.ClearSet(this.nullItem);
				CosmeticsController.ClearTryOnCollectable();
				this.UpdateShoppingCart();
				this.ApplyCosmeticItemToSet(this.currentWornSet, itemFromDict, isLeftHand, true);
				this.UpdateShoppingCart();
				this.UpdateWornCosmetics();
				this.UpdateWardrobeModelsAndButtons();
				Action onCosmeticsUpdated = this.OnCosmeticsUpdated;
				if (onCosmeticsUpdated == null)
				{
					return;
				}
				onCosmeticsUpdated();
				break;
			}
			case CosmeticsController.PurchaseItemStages.Failure:
				this.FormattedPurchaseText("ERROR IN PURCHASING ITEM! NO MONEY WAS SPENT. SELECT ANOTHER ITEM.", "-", "-", true, true);
				return;
			default:
				return;
			}
		}

		public void FormattedPurchaseText(string finalLineVar, string leftPurchaseButtonText = null, string rightPurchaseButtonText = null, bool leftButtonOn = false, bool rightButtonOn = false)
		{
			this.finalLine = finalLineVar;
			if (leftPurchaseButtonText != null)
			{
				this.leftCheckoutPurchaseButtonString = leftPurchaseButtonText;
				this.leftCheckoutPurchaseButtonOn = leftButtonOn;
			}
			if (rightPurchaseButtonText != null)
			{
				this.rightCheckoutPurchaseButtonString = rightPurchaseButtonText;
				this.rightCheckoutPurchaseButtonOn = rightButtonOn;
			}
			string text = string.Concat(new string[]
			{
				"SELECTION: ",
				this.GetItemDisplayName(this.itemToBuy),
				"\nITEM COST: ",
				this.itemToBuy.cost.ToString(),
				"\nYOU HAVE: ",
				this.currencyBalance.ToString(),
				"\n\n",
				this.finalLine
			});
			this.iterator = 0;
			while (this.iterator < this.itemCheckouts.Count)
			{
				if (!this.itemCheckouts[this.iterator].IsNull())
				{
					this.itemCheckouts[this.iterator].UpdatePurchaseText(text, leftPurchaseButtonText, rightPurchaseButtonText, leftButtonOn, rightButtonOn);
				}
				this.iterator++;
			}
		}

		public void PurchaseItem()
		{
			PlayFabClientAPI.PurchaseItem(new PurchaseItemRequest
			{
				ItemId = this.itemToBuy.itemName,
				Price = this.itemToBuy.cost,
				VirtualCurrency = this.currencyName,
				CatalogVersion = this.catalog
			}, delegate(PurchaseItemResult result)
			{
				if (result.Items.Count > 0)
				{
					foreach (ItemInstance itemInstance in result.Items)
					{
						CosmeticsController.CosmeticItem itemFromDict = this.GetItemFromDict(this.itemToBuy.itemName);
						if (itemFromDict.itemCategory == CosmeticsController.CosmeticCategory.Set)
						{
							this.UnlockItem(itemInstance.ItemId, false);
							foreach (string text in itemFromDict.bundledItems)
							{
								this.UnlockItem(text, false);
							}
						}
						else
						{
							this.UnlockItem(itemInstance.ItemId, false);
						}
					}
					this.UpdateMyCosmetics();
					if (NetworkSystem.Instance.InRoom)
					{
						base.StartCoroutine(this.CheckIfMyCosmeticsUpdated(this.itemToBuy.itemName));
					}
					this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.Success;
					this.currencyBalance -= this.itemToBuy.cost;
					this.UpdateShoppingCart();
					this.ProcessPurchaseItemState(null, this.isLastHandTouchedLeft);
					return;
				}
				this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.Failure;
				this.ProcessPurchaseItemState(null, false);
			}, delegate(PlayFabError error)
			{
				this.currentPurchaseItemStage = CosmeticsController.PurchaseItemStages.Failure;
				this.ProcessPurchaseItemState(null, false);
			}, null, null);
		}

		public void UnlockItem(string itemIdToUnlock, bool relock = false)
		{
			int num = this.allCosmetics.FindIndex((CosmeticsController.CosmeticItem x) => itemIdToUnlock == x.itemName);
			if (num > -1)
			{
				this.ModifyUnlockList(this.unlockedCosmetics, num, relock);
				if (relock)
				{
					this.concatStringCosmeticsAllowed = this.concatStringCosmeticsAllowed.Replace(this.allCosmetics[num].itemName, string.Empty);
				}
				else
				{
					this.concatStringCosmeticsAllowed += this.allCosmetics[num].itemName;
				}
				switch (this.allCosmetics[num].itemCategory)
				{
				case CosmeticsController.CosmeticCategory.Hat:
					this.ModifyUnlockList(this.unlockedHats, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Badge:
					this.ModifyUnlockList(this.unlockedBadges, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Face:
					this.ModifyUnlockList(this.unlockedFaces, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Paw:
					if (!this.allCosmetics[num].isThrowable)
					{
						this.ModifyUnlockList(this.unlockedPaws, num, relock);
						return;
					}
					this.ModifyUnlockList(this.unlockedThrowables, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Chest:
					this.ModifyUnlockList(this.unlockedChests, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Fur:
					this.ModifyUnlockList(this.unlockedFurs, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Shirt:
					this.ModifyUnlockList(this.unlockedShirts, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Back:
					this.ModifyUnlockList(this.unlockedBacks, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Arms:
					this.ModifyUnlockList(this.unlockedArms, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Pants:
					this.ModifyUnlockList(this.unlockedPants, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.TagEffect:
					this.ModifyUnlockList(this.unlockedTagFX, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Ears:
					this.ModifyUnlockList(this.unlockedEars, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Nose:
					this.ModifyUnlockList(this.unlockedNoses, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Glasses:
					this.ModifyUnlockList(this.unlockedGlasses, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Eyes:
					this.ModifyUnlockList(this.unlockedEyes, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Mouth:
					this.ModifyUnlockList(this.unlockedMouths, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Hair:
					this.ModifyUnlockList(this.unlockedHair, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.FacialHair:
					this.ModifyUnlockList(this.unlockedFacialHair, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Neck:
					this.ModifyUnlockList(this.unlockedNeck, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Hoverboard:
					this.ModifyUnlockList(this.unlockedHoverboards, num, relock);
					return;
				case CosmeticsController.CosmeticCategory.Glider:
				case CosmeticsController.CosmeticCategory.Tattoo:
				case CosmeticsController.CosmeticCategory.Count:
				case CosmeticsController.CosmeticCategory.Collectable:
					break;
				case CosmeticsController.CosmeticCategory.Set:
					foreach (string text in this.allCosmetics[num].bundledItems)
					{
						this.UnlockItem(text, false);
					}
					break;
				default:
					return;
				}
			}
		}

		public void RefreshWardrobesAfterUnlockChange()
		{
			if (this.itemLists[0] != null)
			{
				this.UpdateWardrobeModelsAndButtons();
			}
			Action onCosmeticsUpdated = this.OnCosmeticsUpdated;
			if (onCosmeticsUpdated == null)
			{
				return;
			}
			onCosmeticsUpdated();
		}

		private void ModifyUnlockList(List<CosmeticsController.CosmeticItem> list, int index, bool relock)
		{
			if (!relock && !list.Contains(this.allCosmetics[index]))
			{
				list.Add(this.allCosmetics[index]);
				return;
			}
			if (relock && list.Contains(this.allCosmetics[index]))
			{
				list.Remove(this.allCosmetics[index]);
			}
		}

		private IEnumerator CheckIfMyCosmeticsUpdated(string itemToBuyID)
		{
			Debug.Log("Cosmetic updated check!");
			yield return new WaitForSecondsRealtime(1f);
			this.foundCosmetic = false;
			this.attempts = 0;
			while (!this.foundCosmetic && this.attempts < 10 && NetworkSystem.Instance.InRoom)
			{
				PlayFabClientAPI.GetSharedGroupData(new global::PlayFab.ClientModels.GetSharedGroupDataRequest
				{
					Keys = new List<string> { "Inventory" },
					SharedGroupId = NetworkSystem.Instance.LocalPlayer.UserId + "Inventory"
				}, delegate(GetSharedGroupDataResult result)
				{
					this.attempts++;
					foreach (KeyValuePair<string, global::PlayFab.ClientModels.SharedGroupDataRecord> keyValuePair in result.Data)
					{
						if (keyValuePair.Value.Value.Contains(itemToBuyID))
						{
							PhotonNetwork.RaiseEvent(199, null, new RaiseEventOptions
							{
								Receivers = ReceiverGroup.Others
							}, SendOptions.SendReliable);
							this.foundCosmetic = true;
						}
					}
					if (this.foundCosmetic)
					{
						this.UpdateWornCosmetics(true);
					}
				}, delegate(PlayFabError error)
				{
					this.attempts++;
					this.ReauthOrBan(error);
				}, null, null);
				yield return new WaitForSecondsRealtime(1f);
			}
			Debug.Log("done!");
			yield break;
		}

		public void UpdateWardrobeModelsAndButtons()
		{
			foreach (WardrobeInstance wardrobeInstance in this.wardrobes)
			{
				wardrobeInstance.wardrobeItemButtons[0].currentCosmeticItem = ((this.cosmeticsPages[this.wardrobeType] * 3 < this.itemLists[this.wardrobeType].Count) ? this.itemLists[this.wardrobeType][this.cosmeticsPages[this.wardrobeType] * 3] : this.nullItem);
				wardrobeInstance.wardrobeItemButtons[1].currentCosmeticItem = ((this.cosmeticsPages[this.wardrobeType] * 3 + 1 < this.itemLists[this.wardrobeType].Count) ? this.itemLists[this.wardrobeType][this.cosmeticsPages[this.wardrobeType] * 3 + 1] : this.nullItem);
				wardrobeInstance.wardrobeItemButtons[2].currentCosmeticItem = ((this.cosmeticsPages[this.wardrobeType] * 3 + 2 < this.itemLists[this.wardrobeType].Count) ? this.itemLists[this.wardrobeType][this.cosmeticsPages[this.wardrobeType] * 3 + 2] : this.nullItem);
				this.iterator = 0;
				while (this.iterator < wardrobeInstance.wardrobeItemButtons.Length)
				{
					CosmeticsController.CosmeticItem currentCosmeticItem = wardrobeInstance.wardrobeItemButtons[this.iterator].currentCosmeticItem;
					wardrobeInstance.wardrobeItemButtons[this.iterator].isOn = !currentCosmeticItem.isNullItem && this.AnyMatch(this.currentWornSet, currentCosmeticItem);
					wardrobeInstance.wardrobeItemButtons[this.iterator].UpdateColor();
					this.iterator++;
				}
				wardrobeInstance.wardrobeItemButtons[0].controlledModel.SetCosmeticActive(wardrobeInstance.wardrobeItemButtons[0].currentCosmeticItem.displayName, false);
				wardrobeInstance.wardrobeItemButtons[1].controlledModel.SetCosmeticActive(wardrobeInstance.wardrobeItemButtons[1].currentCosmeticItem.displayName, false);
				wardrobeInstance.wardrobeItemButtons[2].controlledModel.SetCosmeticActive(wardrobeInstance.wardrobeItemButtons[2].currentCosmeticItem.displayName, false);
				wardrobeInstance.selfDoll.SetCosmeticActiveArray(this.currentWornSet.ToDisplayNameArray(), this.currentWornSet.ToOnRightSideArray());
			}
		}

		public int GetCategorySize(CosmeticsController.CosmeticCategory category)
		{
			int indexForCategory = this.GetIndexForCategory(category);
			if (indexForCategory != -1)
			{
				return this.itemLists[indexForCategory].Count;
			}
			return 0;
		}

		public CosmeticsController.CosmeticItem GetCosmetic(int category, int cosmeticIndex)
		{
			if (cosmeticIndex >= this.itemLists[category].Count || cosmeticIndex < 0)
			{
				return this.nullItem;
			}
			return this.itemLists[category][cosmeticIndex];
		}

		public CosmeticsController.CosmeticItem GetCosmetic(CosmeticsController.CosmeticCategory category, int cosmeticIndex)
		{
			return this.GetCosmetic(this.GetIndexForCategory(category), cosmeticIndex);
		}

		private int GetIndexForCategory(CosmeticsController.CosmeticCategory category)
		{
			switch (category)
			{
			case CosmeticsController.CosmeticCategory.Hat:
				return 0;
			case CosmeticsController.CosmeticCategory.Badge:
				return 2;
			case CosmeticsController.CosmeticCategory.Face:
				return 1;
			case CosmeticsController.CosmeticCategory.Paw:
				return 3;
			case CosmeticsController.CosmeticCategory.Chest:
				return 9;
			case CosmeticsController.CosmeticCategory.Fur:
				return 4;
			case CosmeticsController.CosmeticCategory.Shirt:
				return 5;
			case CosmeticsController.CosmeticCategory.Back:
				return 8;
			case CosmeticsController.CosmeticCategory.Arms:
				return 7;
			case CosmeticsController.CosmeticCategory.Pants:
				return 6;
			case CosmeticsController.CosmeticCategory.TagEffect:
				return 10;
			case CosmeticsController.CosmeticCategory.Ears:
				return 11;
			case CosmeticsController.CosmeticCategory.Nose:
				return 12;
			case CosmeticsController.CosmeticCategory.Glasses:
				return 13;
			case CosmeticsController.CosmeticCategory.Eyes:
				return 14;
			case CosmeticsController.CosmeticCategory.Mouth:
				return 15;
			case CosmeticsController.CosmeticCategory.Hair:
				return 16;
			case CosmeticsController.CosmeticCategory.FacialHair:
				return 17;
			case CosmeticsController.CosmeticCategory.Neck:
				return 18;
			case CosmeticsController.CosmeticCategory.Hoverboard:
				return 19;
			default:
				return 0;
			}
		}

		public bool IsCosmeticEquipped(CosmeticsController.CosmeticItem cosmetic)
		{
			return this.AnyMatch(this.currentWornSet, cosmetic);
		}

		public bool IsCosmeticEquipped(CosmeticsController.CosmeticItem cosmetic, bool tempSet)
		{
			if (!tempSet)
			{
				return this.IsCosmeticEquipped(cosmetic);
			}
			return this.IsTemporaryCosmeticEquipped(cosmetic);
		}

		public bool IsTemporaryCosmeticEquipped(CosmeticsController.CosmeticItem cosmetic)
		{
			return this.AnyMatch(this.tempUnlockedSet, cosmetic);
		}

		public CosmeticsController.CosmeticItem GetSlotItem(CosmeticsController.CosmeticSlots slot, bool checkOpposite = true, bool tempSet = false)
		{
			int num = (int)slot;
			if (checkOpposite)
			{
				num = (int)CosmeticsController.CosmeticSet.OppositeSlot(slot);
			}
			if (!tempSet)
			{
				return this.currentWornSet.items[num];
			}
			return this.tempUnlockedSet.items[num];
		}

		public string[] GetCurrentlyWornCosmetics(bool tempSet = false)
		{
			if (!tempSet)
			{
				return this.currentWornSet.ToDisplayNameArray();
			}
			return this.tempUnlockedSet.ToDisplayNameArray();
		}

		public bool[] GetCurrentRightEquippedSided(bool tempSet = false)
		{
			if (!tempSet)
			{
				return this.currentWornSet.ToOnRightSideArray();
			}
			return this.tempUnlockedSet.ToOnRightSideArray();
		}

		public void UpdateShoppingCart()
		{
			this.iterator = 0;
			while (this.iterator < this.itemCheckouts.Count)
			{
				if (!this.itemCheckouts[this.iterator].IsNull())
				{
					this.itemCheckouts[this.iterator].UpdateFromCart(this.currentCart, this.itemToBuy);
				}
				this.iterator++;
			}
			this.iterator = 0;
			while (this.iterator < this.fittingRooms.Count)
			{
				if (!this.fittingRooms[this.iterator].IsNull())
				{
					this.fittingRooms[this.iterator].UpdateFromCart(this.currentCart, this.tryOnSet);
				}
				this.iterator++;
			}
			this.UpdateWardrobeModelsAndButtons();
		}

		public void UpdateWornCosmetics()
		{
			this.UpdateWornCosmetics(false, false);
		}

		public void UpdateWornCosmetics(bool sync)
		{
			this.UpdateWornCosmetics(sync, false);
		}

		public void UpdateWornCosmetics(bool sync, bool playfx)
		{
			VRRig localRig = VRRig.LocalRig;
			this.activeMergedSet.MergeInSets(this.currentWornSet, this.tempUnlockedSet, (string id) => PlayerCosmeticsSystem.LocalPlayerInTemporaryCosmeticSpace() || PlayerCosmeticsSystem.IsTemporaryCosmeticAllowed(localRig, id));
			GorillaTagger.Instance.offlineVRRig.LocalUpdateCosmeticsWithTryon(this.activeMergedSet, this.tryOnSet, playfx);
			if (sync && GorillaTagger.Instance.myVRRig != null)
			{
				if (this.isHidingCosmeticsFromRemotePlayers)
				{
					GorillaTagger.Instance.myVRRig.SendRPC("RPC_HideAllCosmetics", RpcTarget.All, Array.Empty<object>());
					return;
				}
				int[] array = this.activeMergedSet.ToPackedIDArray();
				int[] array2 = this.tryOnSet.ToPackedIDArray();
				GorillaTagger.Instance.myVRRig.SendRPC("RPC_UpdateCosmeticsWithTryonPacked", RpcTarget.Others, new object[] { array, array2, playfx });
				CosmeticCollectionDisplay.GetDisplaysForRig(GorillaTagger.Instance.offlineVRRig, CosmeticsController.scratchDisplayList);
				if (CosmeticsController.scratchDisplayList.Count > 0)
				{
					int num = CosmeticsController.scratchDisplayList.Count * 3;
					if (CosmeticsController.cycleStatesArray.Length != num)
					{
						CosmeticsController.cycleStatesArray = new int[num];
					}
					for (int i = 0; i < CosmeticsController.scratchDisplayList.Count; i++)
					{
						CosmeticCollectionDisplay cosmeticCollectionDisplay = CosmeticsController.scratchDisplayList[i];
						string parentPlayFabID = cosmeticCollectionDisplay.ParentPlayFabID;
						CosmeticsController.cycleStatesArray[i * 3] = (int)(parentPlayFabID[0] - 'A' + '\u001a' * (parentPlayFabID[1] - 'A' + '\u001a' * (parentPlayFabID[2] - 'A' + '\u001a' * (parentPlayFabID[3] - 'A' + '\u001a' * (parentPlayFabID[4] - 'A')))));
						CosmeticsController.CosmeticItem? activeCollectable = cosmeticCollectionDisplay.ActiveCollectable;
						CosmeticsController.cycleStatesArray[i * 3 + 1] = ((activeCollectable != null) ? this.GetCanonicalCollectableIndex(parentPlayFabID, activeCollectable.Value.itemName) : cosmeticCollectionDisplay.ActiveIndex);
						CosmeticsController.cycleStatesArray[i * 3 + 2] = cosmeticCollectionDisplay.VisibleMask;
					}
					GorillaTagger.Instance.myVRRig.SendRPC("RPC_UpdateCosmeticsWithCollectablesPacked", RpcTarget.Others, new object[] { CosmeticsController.cycleStatesArray });
				}
			}
		}

		public CosmeticsController.CosmeticItem GetItemFromDict(string itemID)
		{
			if (!this.allCosmeticsDict.TryGetValue(itemID, out this.cosmeticItemVar))
			{
				return this.nullItem;
			}
			return this.cosmeticItemVar;
		}

		public string GetItemNameFromDisplayName(string displayName)
		{
			if (displayName == "" || displayName == null)
			{
				return "null";
			}
			if (!this.allCosmeticsItemIDsfromDisplayNamesDict.TryGetValue(displayName, out this.returnString))
			{
				return "null";
			}
			return this.returnString;
		}

		public CosmeticSO GetCosmeticSOFromDisplayName(string displayName)
		{
			string itemNameFromDisplayName = this.GetItemNameFromDisplayName(displayName);
			if (itemNameFromDisplayName.Equals("null"))
			{
				return null;
			}
			AllCosmeticsArraySO allCosmeticsArraySO = this.v2_allCosmeticsInfoAssetRef.Asset as AllCosmeticsArraySO;
			if (allCosmeticsArraySO == null)
			{
				GTDev.LogWarning<string>("null AllCosmeticsArraySO", null);
				return null;
			}
			CosmeticSO cosmeticSO = allCosmeticsArraySO.SearchForCosmeticSO(itemNameFromDisplayName);
			if (cosmeticSO != null)
			{
				return cosmeticSO;
			}
			GTDev.Log<string>("Could not find cosmetic info for " + itemNameFromDisplayName, null);
			return null;
		}

		public CosmeticAnchorAntiIntersectOffsets GetClipOffsetsFromDisplayName(string displayName)
		{
			string itemNameFromDisplayName = this.GetItemNameFromDisplayName(displayName);
			if (itemNameFromDisplayName.Equals("null"))
			{
				return this.defaultClipOffsets;
			}
			AllCosmeticsArraySO allCosmeticsArraySO = this.v2_allCosmeticsInfoAssetRef.Asset as AllCosmeticsArraySO;
			if (allCosmeticsArraySO == null)
			{
				GTDev.LogWarning<string>("null AllCosmeticsArraySO", null);
				return this.defaultClipOffsets;
			}
			CosmeticSO cosmeticSO = allCosmeticsArraySO.SearchForCosmeticSO(itemNameFromDisplayName);
			if (cosmeticSO != null)
			{
				return cosmeticSO.info.anchorAntiIntersectOffsets;
			}
			GTDev.Log<string>("Could not find cosmetic info for " + itemNameFromDisplayName, null);
			return this.defaultClipOffsets;
		}

		public bool AnyMatch(CosmeticsController.CosmeticSet set, CosmeticsController.CosmeticItem item)
		{
			if (item.itemCategory != CosmeticsController.CosmeticCategory.Set)
			{
				return set.IsActive(item.displayName);
			}
			if (item.itemCategory == CosmeticsController.CosmeticCategory.Set && item.bundledItems != null)
			{
				for (int i = 0; i < item.bundledItems.Length; i++)
				{
					if (this.AnyMatch(set, this.GetItemFromDict(item.bundledItems[i])))
					{
						return true;
					}
				}
			}
			return false;
		}

		public void Initialize()
		{
			if (!base.gameObject.activeSelf)
			{
				return;
			}
			if (!this.v2_allCosmeticsInfoAssetRef_isLoaded)
			{
				this.V2_allCosmeticsInfoAssetRef_OnPostLoad = (Action)Delegate.Remove(this.V2_allCosmeticsInfoAssetRef_OnPostLoad, new Action(this.Initialize));
				this.V2_allCosmeticsInfoAssetRef_OnPostLoad = (Action)Delegate.Combine(this.V2_allCosmeticsInfoAssetRef_OnPostLoad, new Action(this.Initialize));
				return;
			}
			if (SubscriptionManager.LocalSubscriptionDataResolved)
			{
				this.GetCosmeticsPlayFabCatalogData();
				return;
			}
			SubscriptionManager.OnLocalSubscriptionDataResolved = (Action)Delegate.Remove(SubscriptionManager.OnLocalSubscriptionDataResolved, new Action(this.Initialize));
			SubscriptionManager.OnLocalSubscriptionDataResolved = (Action)Delegate.Combine(SubscriptionManager.OnLocalSubscriptionDataResolved, new Action(this.Initialize));
		}

		public void GetLastDailyLogin()
		{
			PlayFabClientAPI.GetUserReadOnlyData(new global::PlayFab.ClientModels.GetUserDataRequest(), delegate(GetUserDataResult result)
			{
				if (result.Data.TryGetValue("DailyLogin", out this.userDataRecord))
				{
					this.lastDailyLogin = this.userDataRecord.Value;
					return;
				}
				this.lastDailyLogin = "NONE";
				base.StartCoroutine(this.GetMyDaily());
			}, delegate(PlayFabError error)
			{
				Debug.Log("Got error getting read-only user data:");
				Debug.Log(error.GenerateErrorReport());
				this.lastDailyLogin = "FAILED";
				if (error.Error == PlayFabErrorCode.NotAuthenticated)
				{
					PlayFabAuthenticator.instance.AuthenticateWithPlayFab();
					return;
				}
				if (error.Error == PlayFabErrorCode.AccountBanned)
				{
					Application.Quit();
					NetworkSystem.Instance.ReturnToSinglePlayer();
					Object.DestroyImmediate(PhotonNetworkController.Instance);
					Object.DestroyImmediate(GTPlayer.Instance);
					GameObject[] array = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
					for (int i = 0; i < array.Length; i++)
					{
						Object.Destroy(array[i]);
					}
				}
			}, null, null);
		}

		private IEnumerator CheckCanGetDaily()
		{
			while (!KIDManager.InitialisationComplete)
			{
				yield return new WaitForSecondsRealtime(1f);
			}
			while (!PlayFabClientAPI.IsClientLoggedIn())
			{
				yield return new WaitForSecondsRealtime(1f);
			}
			for (;;)
			{
				if (GorillaComputer.instance != null && GorillaComputer.instance.startupMillis != 0L)
				{
					this.currentTime = new DateTime((GorillaComputer.instance.startupMillis + (long)(Time.realtimeSinceStartup * 1000f)) * 10000L);
					this.secondsUntilTomorrow = (int)(this.currentTime.AddDays(1.0).Date - this.currentTime).TotalSeconds;
					if (string.IsNullOrEmpty(this.lastDailyLogin))
					{
						this.GetLastDailyLogin();
					}
					else
					{
						string text = this.currentTime.ToString("o").Substring(0, 10);
						if (text == this.lastDailyLogin)
						{
							this.checkedDaily = true;
							this.gotMyDaily = true;
						}
						else if (text != this.lastDailyLogin)
						{
							this.checkedDaily = true;
							this.gotMyDaily = false;
							base.StartCoroutine(this.GetMyDaily());
						}
						else if (this.lastDailyLogin == "FAILED")
						{
							this.GetLastDailyLogin();
						}
					}
					this.secondsToWaitToCheckDaily = (this.checkedDaily ? 60f : 10f);
					this.UpdateCurrencyBoards();
					yield return new WaitForSecondsRealtime(this.secondsToWaitToCheckDaily);
				}
				else
				{
					yield return new WaitForSecondsRealtime(1f);
				}
			}
			yield break;
		}

		private IEnumerator GetMyDaily()
		{
			yield return new WaitForSecondsRealtime(10f);
			GorillaServer.Instance.TryDistributeCurrency(delegate(ExecuteFunctionResult result)
			{
				this.GetCurrencyBalance();
				this.GetLastDailyLogin();
			}, delegate(PlayFabError error)
			{
				if (error.Error == PlayFabErrorCode.NotAuthenticated)
				{
					PlayFabAuthenticator.instance.AuthenticateWithPlayFab();
					return;
				}
				if (error.Error == PlayFabErrorCode.AccountBanned)
				{
					Application.Quit();
					NetworkSystem.Instance.ReturnToSinglePlayer();
					Object.DestroyImmediate(PhotonNetworkController.Instance);
					Object.DestroyImmediate(GTPlayer.Instance);
					GameObject[] array = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
					for (int i = 0; i < array.Length; i++)
					{
						Object.Destroy(array[i]);
					}
				}
			});
			yield break;
		}

		public void GetCosmeticsPlayFabCatalogData()
		{
			if (!this.v2_allCosmeticsInfoAssetRef_isLoaded)
			{
				throw new Exception("Method `GetCosmeticsPlayFabCatalogData` was called before `v2_allCosmeticsInfoAssetRef` was loaded. Listen to callback `V2_allCosmeticsInfoAssetRef_OnPostLoad` or check `v2_allCosmeticsInfoAssetRef_isLoaded` before trying to get PlayFab catalog data.");
			}
			if (!SubscriptionManager.LocalSubscriptionDataResolved)
			{
				throw new Exception("Method `GetCosmeticsPlayFabCatalogData` was called before local subscription data was resolved. Listen to callback `OnLocalSubscriptionDataResolved` or check `LocalSubscriptionDataResolved` before trying to get PlayFab catalog data.");
			}
			if (this.catalogRequestInFlight)
			{
				this.catalogRequestRerunQueued = true;
				return;
			}
			this.catalogRequestInFlight = true;
			this.tryGetCatalogTwice = false;
			this.GetCosmeticsPlayFabCatalogDataInternal();
		}

		internal bool TryGetBundleMapping(string idOrSku, out BundleData bundleMapping)
		{
			return this.bundleList.TryGetBundle(idOrSku, out bundleMapping);
		}

		private void ReconcileBundleRewardsIfNeeded(List<ItemInstance> inventory)
		{
			if (inventory != null && this.bundleList.IsLoaded)
			{
				bool flag = false;
				foreach (ItemInstance itemInstance in inventory)
				{
					BundleData bundleData;
					if (this.bundleList.TryGetBundle(itemInstance.ItemId, out bundleData) && bundleData.playFabItemNameGTFC == itemInstance.ItemId)
					{
						if (itemInstance.CustomData == null || !itemInstance.CustomData.ContainsKey("gtfcBundleGranted"))
						{
							flag = true;
							break;
						}
					}
					else if (this.bundleList.HasMothershipRewards(itemInstance.ItemId) && (itemInstance.CustomData == null || !itemInstance.CustomData.ContainsKey("mshipRewardsGranted")))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					return;
				}
			}
			if (GorillaServer.Instance == null)
			{
				Debug.LogWarning("ReconcileBundleRewards skipped: GorillaServer.Instance is null");
				return;
			}
			GorillaServer.Instance.ReconcileBundleRewards(delegate(GorillaServer.ReconcileBundleRewardsResponse response)
			{
				if (response.grantedBundles.Count > 0)
				{
					Debug.Log("ReconcileBundleRewards granted: " + string.Join(", ", response.grantedBundles));
					this.GetCosmeticsPlayFabCatalogData();
					this.UpdateMyCosmetics();
					base.StartCoroutine(this.CheckIfMyCosmeticsUpdated(response.grantedBundles[0]));
					if (GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null)
					{
						GorillaTagger.Instance.offlineVRRig.GetCosmeticsPlayFabCatalogData(delegate
						{
							this.UpdateWornCosmetics(true);
						});
					}
				}
			}, delegate(string error)
			{
				Debug.LogWarning("ReconcileBundleRewards failed: " + error);
			});
		}

		private void GetCosmeticsPlayFabCatalogDataInternal()
		{
			PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(), delegate(GetUserInventoryResult result)
			{
				CosmeticsController.<>c__DisplayClass266_0 CS$<>8__locals1 = new CosmeticsController.<>c__DisplayClass266_0();
				CS$<>8__locals1.<>4__this = this;
				CS$<>8__locals1.result = result;
				this.ReconcileBundleRewardsIfNeeded(CS$<>8__locals1.result.Inventory);
				PlayFabClientAPI.GetCatalogItems(new GetCatalogItemsRequest
				{
					CatalogVersion = this.catalog
				}, delegate(GetCatalogItemsResult result2)
				{
					CosmeticsController.<>c__DisplayClass266_0.<<GetCosmeticsPlayFabCatalogDataInternal>b__2>d <<GetCosmeticsPlayFabCatalogDataInternal>b__2>d;
					<<GetCosmeticsPlayFabCatalogDataInternal>b__2>d.<>t__builder = AsyncVoidMethodBuilder.Create();
					<<GetCosmeticsPlayFabCatalogDataInternal>b__2>d.<>4__this = CS$<>8__locals1;
					<<GetCosmeticsPlayFabCatalogDataInternal>b__2>d.result2 = result2;
					<<GetCosmeticsPlayFabCatalogDataInternal>b__2>d.<>1__state = -1;
					<<GetCosmeticsPlayFabCatalogDataInternal>b__2>d.<>t__builder.Start<CosmeticsController.<>c__DisplayClass266_0.<<GetCosmeticsPlayFabCatalogDataInternal>b__2>d>(ref <<GetCosmeticsPlayFabCatalogDataInternal>b__2>d);
				}, delegate(PlayFabError error)
				{
					this.PlayfabErrorHandling(error);
				}, null, null);
			}, delegate(PlayFabError error)
			{
				this.PlayfabErrorHandling(error);
			}, null, null);
		}

		private void PlayfabErrorHandling(PlayFabError error)
		{
			if (error.Error == PlayFabErrorCode.NotAuthenticated)
			{
				PlayFabAuthenticator.instance.AuthenticateWithPlayFab();
			}
			else if (error.Error == PlayFabErrorCode.AccountBanned)
			{
				Application.Quit();
				NetworkSystem.Instance.ReturnToSinglePlayer();
				Object.DestroyImmediate(PhotonNetworkController.Instance);
				Object.DestroyImmediate(GTPlayer.Instance);
				GameObject[] array = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
				for (int i = 0; i < array.Length; i++)
				{
					Object.Destroy(array[i]);
				}
			}
			if (!this.tryGetCatalogTwice)
			{
				this.tryGetCatalogTwice = true;
				this.GetCosmeticsPlayFabCatalogDataInternal();
				return;
			}
			this.CompleteGetCosmeticsPlayFabCatalogData();
		}

		private void CompleteGetCosmeticsPlayFabCatalogData()
		{
			this.catalogRequestInFlight = false;
			if (this.catalogRequestRerunQueued)
			{
				this.catalogRequestRerunQueued = false;
				this.GetCosmeticsPlayFabCatalogData();
			}
		}

		public void SteamPurchase()
		{
			if (string.IsNullOrEmpty(this.itemToPurchase))
			{
				Debug.Log("Unable to start steam purchase process. itemToPurchase is not set.");
				return;
			}
			Debug.Log(string.Format("attempting to purchase item through steam. Is this a bundle purchase: {0}", this.buyingBundle));
			PlayFabClientAPI.StartPurchase(this.GetStartPurchaseRequest(), new Action<StartPurchaseResult>(this.ProcessStartPurchaseResponse), new Action<PlayFabError>(this.ProcessSteamPurchaseError), null, null);
		}

		private StartPurchaseRequest GetStartPurchaseRequest()
		{
			return new StartPurchaseRequest
			{
				CatalogVersion = this.catalog,
				Items = new List<ItemPurchaseRequest>
				{
					new ItemPurchaseRequest
					{
						ItemId = this.itemToPurchase,
						Quantity = 1U,
						Annotation = "Purchased via in-game store"
					}
				}
			};
		}

		private void ProcessStartPurchaseResponse(StartPurchaseResult result)
		{
			Debug.Log("successfully started purchase. attempted to pay for purchase through steam");
			this.currentPurchaseID = result.OrderId;
			PlayFabClientAPI.PayForPurchase(CosmeticsController.GetPayForPurchaseRequest(this.currentPurchaseID), new Action<PayForPurchaseResult>(CosmeticsController.ProcessPayForPurchaseResult), new Action<PlayFabError>(this.ProcessSteamPurchaseError), null, null);
		}

		private static PayForPurchaseRequest GetPayForPurchaseRequest(string orderId)
		{
			return new PayForPurchaseRequest
			{
				OrderId = orderId,
				ProviderName = "Steam",
				Currency = "RM"
			};
		}

		private static void ProcessPayForPurchaseResult(PayForPurchaseResult result)
		{
			Debug.Log("succeeded on sending request for paying with steam! waiting for response");
		}

		private void ProcessSteamCallback(MicroTxnAuthorizationResponse_t callBackResponse)
		{
			if (SubscriptionKiosk.ProcessingSubscriptionPurchase || GeodeAtm.ProcessingGeodePurchase)
			{
				return;
			}
			Debug.Log("Steam has called back that the user has finished the payment interaction");
			if (callBackResponse.m_bAuthorized == 0)
			{
				Debug.Log("Steam has indicated that the payment was not authorised.");
			}
			if (this.buyingBundle)
			{
				PlayFabClientAPI.ConfirmPurchase(this.GetConfirmBundlePurchaseRequest(), delegate(ConfirmPurchaseResult _)
				{
					this.ProcessConfirmPurchaseSuccess();
				}, new Action<PlayFabError>(this.ProcessConfirmPurchaseError), null, null);
				return;
			}
			PlayFabClientAPI.ConfirmPurchase(this.GetConfirmATMPurchaseRequest(), delegate(ConfirmPurchaseResult _)
			{
				this.ProcessConfirmPurchaseSuccess();
			}, new Action<PlayFabError>(this.ProcessConfirmPurchaseError), null, null);
		}

		private ConfirmPurchaseRequest GetConfirmBundlePurchaseRequest()
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>
			{
				{
					"PlayerName",
					GorillaComputer.instance.savedName
				},
				{
					"Location",
					this.ConsumePurchaseLocation()
				}
			};
			if (this.validatedCreatorCode != null)
			{
				dictionary.Add("NexusCreatorId", this.validatedCreatorCode.memberCode);
				dictionary.Add("NexusGroupId", this.validatedCreatorCode.groupId);
			}
			return new ConfirmPurchaseRequest
			{
				OrderId = this.currentPurchaseID,
				CustomTags = dictionary
			};
		}

		private ConfirmPurchaseRequest GetConfirmATMPurchaseRequest()
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>
			{
				{
					"PlayerName",
					GorillaComputer.instance.savedName
				},
				{
					"Location",
					this.ConsumePurchaseLocation()
				}
			};
			if (this.validatedCreatorCode != null)
			{
				dictionary.Add("NexusCreatorId", this.validatedCreatorCode.memberCode);
				dictionary.Add("NexusGroupId", this.validatedCreatorCode.groupId);
			}
			return new ConfirmPurchaseRequest
			{
				OrderId = this.currentPurchaseID,
				CustomTags = dictionary
			};
		}

		private void ProcessConfirmPurchaseSuccess()
		{
			if (this.buyingBundle)
			{
				if (this.validatedCreatorCode != null && CosmeticsController.PushTerminalMessage != null)
				{
					CosmeticsController.PushTerminalMessage(this.validatedCreatorCode.terminalId, "THIS PURCHASE SUPPORTED\n" + CreatorCodes.supportedMember.name + "!");
				}
				this.buyingBundle = false;
				this.UpdateMyCosmetics();
				base.StartCoroutine(this.CheckIfMyCosmeticsUpdated(this.BundlePlayfabItemName));
			}
			else
			{
				ATM_Manager.instance.SwitchToStage(ATM_Manager.ATMStages.Success);
			}
			this.GetCurrencyBalance();
			this.UpdateCurrencyBoards();
			this.GetCosmeticsPlayFabCatalogData();
			GorillaTagger.Instance.offlineVRRig.GetCosmeticsPlayFabCatalogData(null);
		}

		private void ProcessConfirmPurchaseError(PlayFabError error)
		{
			this.ProcessSteamPurchaseError(error);
			ATM_Manager.instance.SwitchToStage(ATM_Manager.ATMStages.Failure);
			this.UpdateCurrencyBoards();
		}

		private void ProcessSteamPurchaseError(PlayFabError error)
		{
			PlayFabErrorCode error2 = error.Error;
			if (error2 <= PlayFabErrorCode.PurchaseInitializationFailure)
			{
				if (error2 <= PlayFabErrorCode.FailedByPaymentProvider)
				{
					if (error2 == PlayFabErrorCode.AccountBanned)
					{
						PhotonNetwork.Disconnect();
						Object.DestroyImmediate(PhotonNetworkController.Instance);
						Object.DestroyImmediate(GTPlayer.Instance);
						GameObject[] array = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
						for (int i = 0; i < array.Length; i++)
						{
							Object.Destroy(array[i]);
						}
						Application.Quit();
						goto IL_01A2;
					}
					if (error2 != PlayFabErrorCode.FailedByPaymentProvider)
					{
						goto IL_0192;
					}
					Debug.Log(string.Format("Attempted to pay for order, but has been Failed by Steam with error: {0}", error));
					goto IL_01A2;
				}
				else
				{
					if (error2 == PlayFabErrorCode.InsufficientFunds)
					{
						Debug.Log(string.Format("Attempting to do purchase through steam, steam has returned insufficient funds: {0}", error));
						goto IL_01A2;
					}
					if (error2 == PlayFabErrorCode.InvalidPaymentProvider)
					{
						Debug.Log(string.Format("Attempted to connect to steam as payment provider, but received error: {0}", error));
						goto IL_01A2;
					}
					if (error2 != PlayFabErrorCode.PurchaseInitializationFailure)
					{
						goto IL_0192;
					}
				}
			}
			else if (error2 <= PlayFabErrorCode.InvalidPurchaseTransactionStatus)
			{
				if (error2 == PlayFabErrorCode.NotAuthenticated)
				{
					PlayFabAuthenticator.instance.AuthenticateWithPlayFab();
					goto IL_01A2;
				}
				if (error2 == PlayFabErrorCode.PurchaseDoesNotExist)
				{
					Debug.Log(string.Format("Attempting to confirm purchase for order {0} but received error: {1}", this.currentPurchaseID, error));
					goto IL_01A2;
				}
				if (error2 != PlayFabErrorCode.InvalidPurchaseTransactionStatus)
				{
					goto IL_0192;
				}
			}
			else
			{
				if (error2 == PlayFabErrorCode.InternalServerError)
				{
					Debug.Log(string.Format("PlayFab threw an internal server error: {0}", error));
					goto IL_01A2;
				}
				if (error2 == PlayFabErrorCode.StoreNotFound)
				{
					Debug.Log(string.Format("Attempted to load {0} from {1} but received an error: {2}", this.itemToPurchase, this.catalog, error));
					goto IL_01A2;
				}
				if (error2 != PlayFabErrorCode.DuplicatePurchaseTransactionId)
				{
					goto IL_0192;
				}
			}
			Debug.Log(string.Format("Attempted to pay for order {0}, however received an error: {1}", this.currentPurchaseID, error));
			goto IL_01A2;
			IL_0192:
			Debug.Log(string.Format("Steam purchase flow returned error: {0}", error));
			IL_01A2:
			ATM_Manager.instance.SwitchToStage(ATM_Manager.ATMStages.Failure);
		}

		public void UpdateCurrencyBoards()
		{
			this.FormattedPurchaseText(this.finalLine, null, null, false, false);
			this.iterator = 0;
			while (this.iterator < this.currencyBoards.Count)
			{
				if (this.currencyBoards[this.iterator].IsNotNull())
				{
					this.currencyBoards[this.iterator].UpdateCurrencyBoard(this.checkedDaily, this.gotMyDaily, this.currencyBalance, this.secondsUntilTomorrow);
				}
				this.iterator++;
			}
		}

		public void AddCurrencyBoard(CurrencyBoard newCurrencyBoard)
		{
			if (this.currencyBoards.Contains(newCurrencyBoard))
			{
				return;
			}
			this.currencyBoards.Add(newCurrencyBoard);
			newCurrencyBoard.UpdateCurrencyBoard(this.checkedDaily, this.gotMyDaily, this.currencyBalance, this.secondsUntilTomorrow);
		}

		public void RemoveCurrencyBoard(CurrencyBoard currencyBoardToRemove)
		{
			this.currencyBoards.Remove(currencyBoardToRemove);
		}

		public void GetCurrencyBalance()
		{
			PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(), delegate(GetUserInventoryResult result)
			{
				this.currencyBalance = result.VirtualCurrency[this.currencyName];
				this.UpdateCurrencyBoards();
				Action onGetCurrency = this.OnGetCurrency;
				if (onGetCurrency == null)
				{
					return;
				}
				onGetCurrency();
			}, delegate(PlayFabError error)
			{
				if (error.Error == PlayFabErrorCode.NotAuthenticated)
				{
					PlayFabAuthenticator.instance.AuthenticateWithPlayFab();
					return;
				}
				if (error.Error == PlayFabErrorCode.AccountBanned)
				{
					Application.Quit();
					NetworkSystem.Instance.ReturnToSinglePlayer();
					Object.DestroyImmediate(PhotonNetworkController.Instance);
					Object.DestroyImmediate(GTPlayer.Instance);
					GameObject[] array = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
					for (int i = 0; i < array.Length; i++)
					{
						Object.Destroy(array[i]);
					}
				}
			}, null, null);
		}

		public string GetItemDisplayName(CosmeticsController.CosmeticItem item)
		{
			if (item.overrideDisplayName != null && item.overrideDisplayName != "")
			{
				return item.overrideDisplayName;
			}
			return item.displayName;
		}

		public void UpdateMyCosmetics()
		{
			if (GorillaServer.Instance == null)
			{
				return;
			}
			GorillaServer.Instance.UpdateUserCosmetics();
		}

		private void AlreadyOwnAllBundleButtons()
		{
			EarlyAccessButton[] array = this.earlyAccessButtons;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].AlreadyOwn();
			}
		}

		public void CheckCosmeticsSharedGroup()
		{
			this.updateCosmeticsRetries++;
			if (this.updateCosmeticsRetries < this.maxUpdateCosmeticsRetries)
			{
				base.StartCoroutine(this.WaitForNextCosmeticsAttempt());
			}
		}

		private IEnumerator WaitForNextCosmeticsAttempt()
		{
			int num = (int)Mathf.Pow(3f, (float)(this.updateCosmeticsRetries + 1));
			yield return new WaitForSecondsRealtime((float)num);
			this.ConfirmIndividualCosmeticsSharedGroup(this.latestInventory);
			yield break;
		}

		private void ConfirmIndividualCosmeticsSharedGroup(GetUserInventoryResult inventory)
		{
			this.latestInventory = inventory;
			if (PhotonNetwork.LocalPlayer.UserId == null)
			{
				base.StartCoroutine(this.WaitForNextCosmeticsAttempt());
				return;
			}
			PlayFabClientAPI.GetSharedGroupData(new global::PlayFab.ClientModels.GetSharedGroupDataRequest
			{
				Keys = new List<string> { "Inventory" },
				SharedGroupId = PhotonNetwork.LocalPlayer.UserId + "Inventory"
			}, delegate(GetSharedGroupDataResult result)
			{
				bool flag = true;
				foreach (KeyValuePair<string, global::PlayFab.ClientModels.SharedGroupDataRecord> keyValuePair in result.Data)
				{
					foreach (ItemInstance itemInstance in inventory.Inventory)
					{
						if (itemInstance.CatalogVersion == CosmeticsController.instance.catalog && !keyValuePair.Value.Value.Contains(itemInstance.ItemId))
						{
							flag = false;
							break;
						}
					}
				}
				if (!flag || result.Data.Count == 0)
				{
					this.UpdateMyCosmetics();
					return;
				}
				this.updateCosmeticsRetries = 0;
			}, delegate(PlayFabError error)
			{
				this.ReauthOrBan(error);
				this.CheckCosmeticsSharedGroup();
			}, null, null);
		}

		public void ReauthOrBan(PlayFabError error)
		{
			if (error.Error == PlayFabErrorCode.NotAuthenticated)
			{
				PlayFabAuthenticator.instance.AuthenticateWithPlayFab();
				return;
			}
			if (error.Error == PlayFabErrorCode.AccountBanned)
			{
				Application.Quit();
				PhotonNetwork.Disconnect();
				Object.DestroyImmediate(PhotonNetworkController.Instance);
				Object.DestroyImmediate(GTPlayer.Instance);
				GameObject[] array = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
				for (int i = 0; i < array.Length; i++)
				{
					Object.Destroy(array[i]);
				}
			}
		}

		public void ProcessExternalUnlock(string itemID, bool autoEquip, bool isLeftHand)
		{
			this.UnlockItem(itemID, false);
			GorillaTagger.Instance.offlineVRRig.AddCosmetic(itemID, 0);
			CosmeticsController.CosmeticItem itemFromDict = this.GetItemFromDict(itemID);
			if (itemFromDict.bundledItems != null)
			{
				foreach (string text in itemFromDict.bundledItems)
				{
					GorillaTagger.Instance.offlineVRRig.AddCosmetic(text, 0);
				}
			}
			this.UpdateMyCosmetics();
			if (autoEquip)
			{
				GorillaTelemetry.PostShopEvent(GorillaTagger.Instance.offlineVRRig, GTShopEventType.external_item_claim, itemFromDict);
				List<CosmeticsController.CosmeticSlots> list = CollectionPool<List<CosmeticsController.CosmeticSlots>, CosmeticsController.CosmeticSlots>.Get();
				if (list.Capacity < 16)
				{
					list.Capacity = 16;
				}
				this.ApplyCosmeticItemToSet(this.currentWornSet, itemFromDict, isLeftHand, true, list);
				foreach (CosmeticsController.CosmeticSlots cosmeticSlots in list)
				{
					this.tryOnSet.items[(int)cosmeticSlots] = this.nullItem;
				}
				CollectionPool<List<CosmeticsController.CosmeticSlots>, CosmeticsController.CosmeticSlots>.Release(list);
				this.UpdateShoppingCart();
				this.UpdateWornCosmetics(true);
			}
			this.RefreshWardrobesAfterUnlockChange();
		}

		public void AddTempUnlockToWardrobe(string cosmeticID)
		{
			int num = this.allCosmetics.FindIndex((CosmeticsController.CosmeticItem x) => cosmeticID == x.itemName);
			if (num < 0)
			{
				return;
			}
			switch (this.allCosmetics[num].itemCategory)
			{
			case CosmeticsController.CosmeticCategory.Hat:
				this.ModifyUnlockList(this.unlockedHats, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Badge:
				this.ModifyUnlockList(this.unlockedBadges, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Face:
				this.ModifyUnlockList(this.unlockedFaces, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Paw:
				if (!this.allCosmetics[num].isThrowable)
				{
					this.ModifyUnlockList(this.unlockedPaws, num, false);
					return;
				}
				this.ModifyUnlockList(this.unlockedThrowables, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Chest:
				this.ModifyUnlockList(this.unlockedChests, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Fur:
				this.ModifyUnlockList(this.unlockedFurs, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Shirt:
				this.ModifyUnlockList(this.unlockedShirts, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Back:
				this.ModifyUnlockList(this.unlockedBacks, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Arms:
				this.ModifyUnlockList(this.unlockedArms, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Pants:
				this.ModifyUnlockList(this.unlockedPants, num, false);
				return;
			case CosmeticsController.CosmeticCategory.TagEffect:
				this.ModifyUnlockList(this.unlockedTagFX, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Ears:
				this.ModifyUnlockList(this.unlockedEars, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Nose:
				this.ModifyUnlockList(this.unlockedNoses, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Glasses:
				this.ModifyUnlockList(this.unlockedGlasses, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Eyes:
				this.ModifyUnlockList(this.unlockedEyes, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Mouth:
				this.ModifyUnlockList(this.unlockedMouths, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Hair:
				this.ModifyUnlockList(this.unlockedHair, num, false);
				return;
			case CosmeticsController.CosmeticCategory.FacialHair:
				this.ModifyUnlockList(this.unlockedFacialHair, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Neck:
				this.ModifyUnlockList(this.unlockedNeck, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Hoverboard:
				this.ModifyUnlockList(this.unlockedHoverboards, num, false);
				return;
			case CosmeticsController.CosmeticCategory.Glider:
			case CosmeticsController.CosmeticCategory.Tattoo:
			case CosmeticsController.CosmeticCategory.Count:
				break;
			case CosmeticsController.CosmeticCategory.Set:
				foreach (string text in this.allCosmetics[num].bundledItems)
				{
					this.AddTempUnlockToWardrobe(text);
				}
				break;
			default:
				return;
			}
		}

		public void RemoveTempUnlockFromWardrobe(string cosmeticID)
		{
			int num = this.allCosmetics.FindIndex((CosmeticsController.CosmeticItem x) => cosmeticID == x.itemName);
			if (num < 0)
			{
				return;
			}
			switch (this.allCosmetics[num].itemCategory)
			{
			case CosmeticsController.CosmeticCategory.Hat:
				this.ModifyUnlockList(this.unlockedHats, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Badge:
				this.ModifyUnlockList(this.unlockedBadges, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Face:
				this.ModifyUnlockList(this.unlockedFaces, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Paw:
				if (!this.allCosmetics[num].isThrowable)
				{
					this.ModifyUnlockList(this.unlockedPaws, num, true);
					return;
				}
				this.ModifyUnlockList(this.unlockedThrowables, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Chest:
				this.ModifyUnlockList(this.unlockedChests, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Fur:
				this.ModifyUnlockList(this.unlockedFurs, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Shirt:
				this.ModifyUnlockList(this.unlockedShirts, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Back:
				this.ModifyUnlockList(this.unlockedBacks, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Arms:
				this.ModifyUnlockList(this.unlockedArms, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Pants:
				this.ModifyUnlockList(this.unlockedPants, num, true);
				return;
			case CosmeticsController.CosmeticCategory.TagEffect:
				this.ModifyUnlockList(this.unlockedTagFX, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Ears:
				this.ModifyUnlockList(this.unlockedEars, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Nose:
				this.ModifyUnlockList(this.unlockedNoses, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Glasses:
				this.ModifyUnlockList(this.unlockedGlasses, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Eyes:
				this.ModifyUnlockList(this.unlockedEyes, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Mouth:
				this.ModifyUnlockList(this.unlockedMouths, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Hair:
				this.ModifyUnlockList(this.unlockedHair, num, true);
				return;
			case CosmeticsController.CosmeticCategory.FacialHair:
				this.ModifyUnlockList(this.unlockedFacialHair, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Neck:
				this.ModifyUnlockList(this.unlockedNeck, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Hoverboard:
				this.ModifyUnlockList(this.unlockedHoverboards, num, true);
				return;
			case CosmeticsController.CosmeticCategory.Glider:
			case CosmeticsController.CosmeticCategory.Tattoo:
			case CosmeticsController.CosmeticCategory.Count:
				break;
			case CosmeticsController.CosmeticCategory.Set:
				foreach (string text in this.allCosmetics[num].bundledItems)
				{
					this.RemoveTempUnlockFromWardrobe(text);
				}
				break;
			default:
				return;
			}
		}

		public bool BuildValidationCheck()
		{
			if (this.m_earlyAccessSupporterPackCosmeticSO == null)
			{
				Debug.LogError("m_earlyAccessSupporterPackCosmeticSO is empty, everything will break!");
				return false;
			}
			return true;
		}

		public void SetHideCosmeticsFromRemotePlayers(bool hideCosmetics)
		{
			if (hideCosmetics == this.isHidingCosmeticsFromRemotePlayers)
			{
				return;
			}
			this.isHidingCosmeticsFromRemotePlayers = hideCosmetics;
			GorillaTagger.Instance.offlineVRRig.reliableState.SetIsDirty();
			this.UpdateWornCosmetics(true);
		}

		public bool ValidatePackedItems(int[] packed)
		{
			if (packed == null)
			{
				return false;
			}
			if (packed.Length == 0)
			{
				return true;
			}
			if (packed.Length < 2)
			{
				return false;
			}
			ulong num = CosmeticsController.CosmeticSet.ReadPackedUsageBits(packed);
			int num2 = 35;
			int num3 = 0;
			for (int i = 0; i < 64; i++)
			{
				if (CosmeticsController.CosmeticSet.IsSlotUsed(num, i))
				{
					if (i >= num2)
					{
						return false;
					}
					num3++;
				}
			}
			return packed.Length == num3 + 2;
		}

		public static int[] PackCollectableItems(List<CosmeticsController.CosmeticItem> items)
		{
			if (items == null || items.Count == 0)
			{
				return Array.Empty<int>();
			}
			int[] array = new int[items.Count];
			for (int i = 0; i < items.Count; i++)
			{
				string itemName = items[i].itemName;
				array[i] = (int)(itemName[0] - 'A' + '\u001a' * (itemName[1] - 'A' + '\u001a' * (itemName[2] - 'A' + '\u001a' * (itemName[3] - 'A' + '\u001a' * (itemName[4] - 'A')))));
			}
			return array;
		}

		public CosmeticsController.CosmeticItem[] UnpackCollectableItems(int[] packed)
		{
			if (packed == null || packed.Length == 0)
			{
				return Array.Empty<CosmeticsController.CosmeticItem>();
			}
			char[] array = new char[] { '\0', '\0', '\0', '\0', '\0', '.' };
			CosmeticsController.CosmeticItem[] array2 = new CosmeticsController.CosmeticItem[packed.Length];
			for (int i = 0; i < packed.Length; i++)
			{
				int num = packed[i];
				array[0] = (char)(65 + num % 26);
				array[1] = (char)(65 + num / 26 % 26);
				array[2] = (char)(65 + num / 676 % 26);
				array[3] = (char)(65 + num / 17576 % 26);
				array[4] = (char)(65 + num / 456976 % 26);
				array2[i] = this.GetItemFromDict(new string(array));
			}
			return array2;
		}

		public void SetValidatedCreatorCode(string memberCode, string groupCode, string terminalId)
		{
			this.validatedCreatorCode = new CosmeticsController.ValidatedCreatorCode();
			this.validatedCreatorCode.memberCode = memberCode;
			this.validatedCreatorCode.groupId = groupCode;
			this.validatedCreatorCode.terminalId = terminalId;
		}

		public static int SelectedOutfit
		{
			get
			{
				return CosmeticsController.selectedOutfit;
			}
		}

		public static bool CanScrollOutfits()
		{
			return CosmeticsController.loadedSavedOutfits && !CosmeticsController.saveOutfitInProgress;
		}

		public void PressWardrobeScrollOutfit(bool forward)
		{
			int num = CosmeticsController.selectedOutfit;
			if (forward)
			{
				num = (num + 1) % CosmeticsController.maxOutfits;
			}
			else
			{
				num--;
				if (num < 0)
				{
					num = CosmeticsController.maxOutfits - 1;
				}
			}
			this.LoadSavedOutfit(num);
		}

		public void LoadSavedOutfit(int newOutfitIndex)
		{
			if (!CosmeticsController.CanScrollOutfits() || newOutfitIndex == CosmeticsController.selectedOutfit || newOutfitIndex < 0 || newOutfitIndex >= CosmeticsController.maxOutfits)
			{
				return;
			}
			this.savedOutfits[CosmeticsController.selectedOutfit].CopyItems(this.currentWornSet);
			this.savedColors[CosmeticsController.selectedOutfit] = new Vector3(VRRig.LocalRig.playerColor.r, VRRig.LocalRig.playerColor.g, VRRig.LocalRig.playerColor.b);
			this.SaveOutfitsToMothership();
			CosmeticsController.selectedOutfit = newOutfitIndex;
			PlayerPrefs.SetInt(this.outfitSystemConfig.selectedOutfitPref, CosmeticsController.selectedOutfit);
			PlayerPrefs.Save();
			CosmeticsController.CosmeticSet cosmeticSet = this.savedOutfits[CosmeticsController.selectedOutfit];
			bool flag = true;
			for (int i = 0; i < 35; i++)
			{
				CosmeticsController.CosmeticSlots cosmeticSlots = (CosmeticsController.CosmeticSlots)i;
				if ((cosmeticSlots != CosmeticsController.CosmeticSlots.ArmLeft && cosmeticSlots != CosmeticsController.CosmeticSlots.ArmRight) || flag)
				{
					this.ApplyNewItem(cosmeticSet, i);
				}
			}
			this.UpdateMonkeColor(this.savedColors[CosmeticsController.selectedOutfit], true);
			this.SaveCurrentItemPreferences();
			this.UpdateShoppingCart();
			this.UpdateWornCosmetics(true, true);
			this.UpdateWardrobeModelsAndButtons();
			Action onCosmeticsUpdated = this.OnCosmeticsUpdated;
			if (onCosmeticsUpdated == null)
			{
				return;
			}
			onCosmeticsUpdated();
		}

		private void ApplyNewItem(CosmeticsController.CosmeticSet outfit, int i)
		{
			this.currentWornSet.items[i] = outfit.items[i];
			if (!outfit.items[i].isNullItem)
			{
				this.tryOnSet.items[i] = this.nullItem;
			}
		}

		private async void LoadSavedOutfits()
		{
			try
			{
				while (!SubscriptionManager.LocalSubscriptionDataResolved)
				{
					await Task.Yield();
				}
				CosmeticsController.maxOutfits = (SubscriptionManager.IsLocalSubscribed() ? this.outfitSystemConfig.subscriberMaxOutfits : this.outfitSystemConfig.nonSubscriberMaxOutfits);
				if (!CosmeticsController.loadedSavedOutfits && !CosmeticsController.loadOutfitsInProgress)
				{
					CosmeticsController.loadOutfitsInProgress = true;
					this.savedOutfits = new CosmeticsController.CosmeticSet[CosmeticsController.maxOutfits];
					this.savedColors = new Vector3[CosmeticsController.maxOutfits];
					if (!MothershipClientApiUnity.GetUserDataValue(this.outfitSystemConfig.mothershipKey, new Action<MothershipUserData>(this.GetSavedOutfitsSuccess), new Action<MothershipError, int>(this.GetSavedOutfitsFail), ""))
					{
						GTDev.LogError<string>("CosmeticsController LoadSavedOutfits GetUserDataValue failed", null);
						this.ClearOutfits();
						CosmeticsController.loadOutfitsInProgress = false;
						CosmeticsController.loadedSavedOutfits = true;
						Action onOutfitsUpdated = this.OnOutfitsUpdated;
						if (onOutfitsUpdated != null)
						{
							onOutfitsUpdated();
						}
					}
				}
			}
			catch (Exception ex)
			{
				Debug.LogException(ex);
			}
		}

		private void GetSavedOutfitsSuccess(MothershipUserData response)
		{
			if (response != null && response.value != null && response.value.Length > 0)
			{
				try
				{
					byte[] array = Convert.FromBase64String(response.value);
					this.outfitStringMothership = Encoding.UTF8.GetString(array);
					this.StringToOutfits(this.outfitStringMothership);
					goto IL_006E;
				}
				catch (Exception ex)
				{
					GTDev.LogError<string>("CosmeticsController GetSavedOutfitsSuccess error decoding " + ex.Message, null);
					this.ClearOutfits();
					goto IL_006E;
				}
			}
			this.ClearOutfits();
			IL_006E:
			this.GetSavedOutfitsComplete();
		}

		private void GetSavedOutfitsFail(MothershipError error, int status)
		{
			GTDev.LogError<string>(string.Format("CosmeticsController GetSavedOutfitsFail {0} {1}", status, error.Message), null);
			this.ClearOutfits();
			this.GetSavedOutfitsComplete();
		}

		private void GetSavedOutfitsComplete()
		{
			int num = PlayerPrefs.GetInt(this.outfitSystemConfig.selectedOutfitPref, 0);
			if (num < 0 || num >= CosmeticsController.maxOutfits)
			{
				num = 0;
			}
			else
			{
				CosmeticsController.CosmeticSet cosmeticSet = new CosmeticsController.CosmeticSet();
				cosmeticSet.LoadFromPlayerPreferences(this);
				if (cosmeticSet.HasAnyItems())
				{
					this.savedOutfits[num].CopyItems(cosmeticSet);
				}
				float @float = PlayerPrefs.GetFloat("redValue", 0f);
				float float2 = PlayerPrefs.GetFloat("greenValue", 0f);
				float float3 = PlayerPrefs.GetFloat("blueValue", 0f);
				if (@float > 0f || float2 > 0f || float3 > 0f)
				{
					this.savedColors[num] = new Vector3(@float, float2, float3);
				}
			}
			CosmeticsController.selectedOutfit = num;
			this.currentWornSet.CopyItems(this.savedOutfits[CosmeticsController.selectedOutfit]);
			this.UpdateMonkeColor(this.savedColors[CosmeticsController.selectedOutfit], true);
			CosmeticsController.loadedSavedOutfits = true;
			CosmeticsController.loadOutfitsInProgress = false;
			Action onOutfitsUpdated = this.OnOutfitsUpdated;
			if (onOutfitsUpdated == null)
			{
				return;
			}
			onOutfitsUpdated();
		}

		private void UpdateMonkeColor(Vector3 col, bool saveToPrefs)
		{
			float num = Mathf.Clamp(col.x, 0f, 1f);
			float num2 = Mathf.Clamp(col.y, 0f, 1f);
			float num3 = Mathf.Clamp(col.z, 0f, 1f);
			GorillaTagger.Instance.UpdateColor(num, num2, num3);
			GorillaComputer.instance.UpdateColor(num, num2, num3);
			if (CosmeticsController.OnPlayerColorSet != null)
			{
				CosmeticsController.OnPlayerColorSet(num, num2, num3);
			}
			if (NetworkSystem.Instance.InRoom)
			{
				GorillaTagger.Instance.myVRRig.SendRPC("RPC_InitializeNoobMaterial", RpcTarget.All, new object[] { num, num2, num3 });
			}
			if (saveToPrefs)
			{
				PlayerPrefs.SetFloat("redValue", num);
				PlayerPrefs.SetFloat("greenValue", num2);
				PlayerPrefs.SetFloat("blueValue", num3);
				PlayerPrefs.Save();
			}
		}

		private void SaveOutfitsToMothership()
		{
			if (!CosmeticsController.loadedSavedOutfits || CosmeticsController.saveOutfitInProgress)
			{
				return;
			}
			string mothershipKey = this.outfitSystemConfig.mothershipKey;
			this.outfitStringPendingSave = this.OutfitsToString();
			if (this.outfitStringPendingSave.Equals(this.outfitStringMothership))
			{
				return;
			}
			CosmeticsController.saveOutfitInProgress = true;
			if (!MothershipClientApiUnity.SetUserDataValue(mothershipKey, this.outfitStringPendingSave, new Action<SetUserDataResponse>(this.SaveOutfitsToMothershipSuccess), new Action<MothershipError, int>(this.SaveOutfitsToMothershipFail), ""))
			{
				GTDev.LogError<string>("CosmeticsController SaveOutfitToMothership SetUserDataValue failed", null);
				CosmeticsController.saveOutfitInProgress = false;
			}
		}

		private void SaveOutfitsToMothershipSuccess(SetUserDataResponse response)
		{
			this.outfitStringMothership = this.outfitStringPendingSave;
			CosmeticsController.saveOutfitInProgress = false;
			Action onOutfitsUpdated = this.OnOutfitsUpdated;
			if (onOutfitsUpdated != null)
			{
				onOutfitsUpdated();
			}
			response.Dispose();
		}

		private void SaveOutfitsToMothershipFail(MothershipError error, int status)
		{
			GTDev.LogError<string>(string.Format("CosmeticsController SaveOutfitsToMothershipFail {0} ", status) + error.Message, null);
			CosmeticsController.saveOutfitInProgress = false;
		}

		private string OutfitsToString()
		{
			if (!CosmeticsController.loadedSavedOutfits)
			{
				return string.Empty;
			}
			CosmeticsController.outfitDataTemp = new CosmeticsController.OutfitData();
			this.sb.Clear();
			for (int i = 0; i < this.savedOutfits.Length; i++)
			{
				CosmeticsController.outfitDataTemp.Clear();
				CosmeticsController.CosmeticSet cosmeticSet = this.savedOutfits[i];
				for (int j = 0; j < cosmeticSet.items.Length; j++)
				{
					CosmeticsController.CosmeticItem cosmeticItem = cosmeticSet.items[j];
					string text = ((cosmeticItem.isNullItem || string.IsNullOrEmpty(cosmeticItem.displayName)) ? "null" : cosmeticItem.displayName);
					CosmeticsController.outfitDataTemp.itemIDs.Add(text);
				}
				if (VRRig.LocalRig != null)
				{
					CosmeticsController.outfitDataTemp.color = this.savedColors[i];
				}
				this.sb.Append(JsonUtility.ToJson(CosmeticsController.outfitDataTemp));
				if (i < this.savedOutfits.Length - 1)
				{
					this.sb.Append(this.outfitSystemConfig.outfitSeparator);
				}
			}
			return this.sb.ToString();
		}

		private void ClearOutfits()
		{
			for (int i = 0; i < this.savedOutfits.Length; i++)
			{
				this.savedOutfits[i] = new CosmeticsController.CosmeticSet();
				this.savedOutfits[i].ClearSet(this.nullItem);
				this.savedColors[i] = CosmeticsController.defaultColor;
			}
		}

		private void StringToOutfits(string response)
		{
			if (response.IsNullOrEmpty())
			{
				this.ClearOutfits();
				return;
			}
			try
			{
				string[] array = response.Split(this.outfitSystemConfig.outfitSeparator, StringSplitOptions.None);
				for (int i = 0; i < CosmeticsController.maxOutfits; i++)
				{
					this.savedOutfits[i] = new CosmeticsController.CosmeticSet();
					if (i >= array.Length)
					{
						this.savedOutfits[i].ClearSet(this.nullItem);
						this.savedColors[i] = CosmeticsController.defaultColor;
					}
					else
					{
						string text = array[i];
						if (text.IsNullOrEmpty())
						{
							this.savedOutfits[i].ClearSet(this.nullItem);
							this.savedColors[i] = CosmeticsController.defaultColor;
						}
						else
						{
							Vector3 vector;
							this.savedOutfits[i].ParseSetFromString(this, text, out vector);
							this.savedColors[i] = vector;
						}
					}
				}
			}
			catch (Exception ex)
			{
				GTDev.LogError<string>("CosmeticsController StringToOutfit Error parsing " + ex.Message, null);
				this.ClearOutfits();
			}
		}

		[FormerlySerializedAs("v2AllCosmeticsInfoAssetRef")]
		[FormerlySerializedAs("newSysAllCosmeticsAssetRef")]
		[SerializeField]
		public GTAssetRef<AllCosmeticsArraySO> v2_allCosmeticsInfoAssetRef;

		private readonly Dictionary<string, CosmeticInfoV2> _allCosmeticsDictV2 = new Dictionary<string, CosmeticInfoV2>();

		public Action V2_allCosmeticsInfoAssetRef_OnPostLoad;

		public const int maximumTransferrableItems = 5;

		[OnEnterPlay_SetNull]
		public static volatile CosmeticsController instance;

		public static Action<string, string> PushTerminalMessage;

		public Action V2_OnGetCosmeticsPlayFabCatalogData_PostSuccess;

		public Action OnGetCurrency;

		private string purchaseLocation;

		[FormerlySerializedAs("allCosmetics")]
		[SerializeField]
		private List<CosmeticsController.CosmeticItem> _allCosmetics;

		[SerializeField]
		private List<CosmeticsController.CosmeticAutoGrant> cosmeticAutoGrants = new List<CosmeticsController.CosmeticAutoGrant>();

		public Dictionary<string, CosmeticsController.CosmeticItem> _allCosmeticsDict = new Dictionary<string, CosmeticsController.CosmeticItem>(2048);

		public Dictionary<string, string> _allCosmeticsItemIDsfromDisplayNamesDict = new Dictionary<string, string>(2048);

		public CosmeticsController.CosmeticItem nullItem;

		public string catalog;

		private string[] tempStringArray;

		private CosmeticsController.CosmeticItem tempItem;

		private VRRigAnchorOverrides anchorOverrides;

		public List<CatalogItem> catalogItems;

		public bool tryGetCatalogTwice;

		private bool catalogRequestInFlight;

		private bool catalogRequestRerunQueued;

		public CustomMapCosmeticsData customMapCosmeticsData;

		[NonSerialized]
		public CosmeticsController.CosmeticSet tryOnSet = new CosmeticsController.CosmeticSet();

		public int numFittingRoomButtons = 12;

		public List<FittingRoom> fittingRooms = new List<FittingRoom>();

		public CosmeticStand[] cosmeticStands;

		public List<CosmeticsController.CosmeticItem> currentCart = new List<CosmeticsController.CosmeticItem>();

		public CosmeticsController.PurchaseItemStages currentPurchaseItemStage;

		public List<ItemCheckout> itemCheckouts = new List<ItemCheckout>();

		public CosmeticsController.CosmeticItem itemToBuy;

		private bool foundCosmetic;

		private int attempts;

		private string finalLine;

		private string leftCheckoutPurchaseButtonString;

		private string rightCheckoutPurchaseButtonString;

		private bool leftCheckoutPurchaseButtonOn;

		private bool rightCheckoutPurchaseButtonOn;

		private bool isLastHandTouchedLeft;

		private CosmeticsController.CosmeticSet cachedSet = new CosmeticsController.CosmeticSet();

		public readonly List<WardrobeInstance> wardrobes = new List<WardrobeInstance>();

		public List<CosmeticsController.CosmeticItem> unlockedCosmetics = new List<CosmeticsController.CosmeticItem>(2048);

		public List<CosmeticsController.CosmeticItem> unlockedHats = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedFaces = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedBadges = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedPaws = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedChests = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedFurs = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedShirts = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedPants = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedBacks = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedArms = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedTagFX = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedThrowables = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedEars = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedNoses = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedGlasses = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedEyes = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedMouths = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedHair = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedFacialHair = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedNeck = new List<CosmeticsController.CosmeticItem>(512);

		public List<CosmeticsController.CosmeticItem> unlockedHoverboards = new List<CosmeticsController.CosmeticItem>(512);

		public int[] cosmeticsPages = new int[19];

		private List<CosmeticsController.CosmeticItem>[] itemLists = new List<CosmeticsController.CosmeticItem>[20];

		private int wardrobeType;

		[NonSerialized]
		public CosmeticsController.CosmeticSet currentWornSet = new CosmeticsController.CosmeticSet();

		[NonSerialized]
		public CosmeticsController.CosmeticSet tempUnlockedSet = new CosmeticsController.CosmeticSet();

		[NonSerialized]
		public CosmeticsController.CosmeticSet activeMergedSet = new CosmeticsController.CosmeticSet();

		[NonSerialized]
		public CosmeticsController.CosmeticItem tryOnCollectableItem;

		public string concatStringCosmeticsAllowed = "";

		public Action OnCosmeticsUpdated;

		[NonSerialized]
		public Dictionary<string, List<CosmeticsController.CosmeticItem>> collectablesByParentID = new Dictionary<string, List<CosmeticsController.CosmeticItem>>();

		[TupleElementNames(new string[] { "rig", "parentID" })]
		[NonSerialized]
		public Dictionary<ValueTuple<VRRig, string>, CosmeticsController.CollectionState> localCycleStates = new Dictionary<ValueTuple<VRRig, string>, CosmeticsController.CollectionState>();

		private static readonly List<CosmeticCollectionDisplay> scratchDisplayList = new List<CosmeticCollectionDisplay>();

		private static int[] cycleStatesArray = Array.Empty<int>();

		private static readonly List<CosmeticsController.CosmeticItem> scratchCanonicalCollectables = new List<CosmeticsController.CosmeticItem>();

		private static readonly List<CosmeticsController.CosmeticItem> scratchCanonicalIndexList = new List<CosmeticsController.CosmeticItem>();

		public int currencyBalance;

		public string currencyName;

		public List<CurrencyBoard> currencyBoards;

		public string itemToPurchase;

		public bool buyingBundle;

		public bool confirmedDidntPlayInBeta;

		public bool playedInBeta;

		public bool gotMyDaily;

		public bool checkedDaily;

		public string currentPurchaseID;

		public bool hasPrice;

		private int searchIndex;

		private int iterator;

		private CosmeticsController.CosmeticItem cosmeticItemVar;

		[SerializeField]
		private CosmeticSO m_earlyAccessSupporterPackCosmeticSO;

		public EarlyAccessButton[] earlyAccessButtons;

		private BundleList bundleList = new BundleList();

		private const string mothershipRewardsGrantedKey = "mshipRewardsGranted";

		private const string gtfcBundleGrantedKey = "gtfcBundleGranted";

		public string BundleSkuName = "2024_i_lava_you_pack";

		public string BundlePlayfabItemName = "LSABG.";

		public int BundleShinyRocks = 10000;

		public DateTime currentTime;

		public string lastDailyLogin;

		public UserDataRecord userDataRecord;

		public int secondsUntilTomorrow;

		public float secondsToWaitToCheckDaily = 10f;

		private int updateCosmeticsRetries;

		private int maxUpdateCosmeticsRetries;

		private GetUserInventoryResult latestInventory;

		private string returnString;

		private bool checkoutCartButtonPressedWithLeft;

		private CosmeticsController.ValidatedCreatorCode validatedCreatorCode;

		private Dictionary<string, float> CosmeticAutoGrantTitleDataChecks;

		private int CosmeticAutoGrantTitleDataCheckCount;

		private readonly HashSet<string> cosmeticAutoGrantClaimsRequested = new HashSet<string>();

		private Callback<MicroTxnAuthorizationResponse_t> _steamMicroTransactionAuthorizationResponse;

		private static readonly List<CosmeticsController.CosmeticSlots> _g_default_outAppliedSlotsList_for_applyCosmeticItemToSet = new List<CosmeticsController.CosmeticSlots>(35);

		[SerializeField]
		private CosmeticOutfitSystemConfig outfitSystemConfig;

		private CosmeticsController.CosmeticSet[] savedOutfits;

		private Vector3[] savedColors;

		private static CosmeticsController.OutfitData outfitDataTemp;

		private string outfitStringMothership = string.Empty;

		private string outfitStringPendingSave = string.Empty;

		private static bool saveOutfitInProgress = false;

		private static bool loadOutfitsInProgress = false;

		private static bool loadedSavedOutfits = false;

		private static int selectedOutfit = 0;

		private static int maxOutfits = -1;

		private static readonly Vector3 defaultColor = new Vector3(0f, 0f, 0f);

		public Action OnOutfitsUpdated;

		public static Action<float, float, float> OnPlayerColorSet;

		private StringBuilder sb = new StringBuilder(256);

		public enum PurchaseItemStages
		{
			Start,
			CheckoutButtonPressed,
			ItemSelected,
			ItemOwned,
			FinalPurchaseAcknowledgement,
			Buying,
			Success,
			Failure
		}

		public enum CosmeticCategory
		{
			None,
			Hat,
			Badge,
			Face,
			Paw,
			Chest,
			Fur,
			Shirt,
			Back,
			Arms,
			Pants,
			TagEffect,
			Ears,
			Nose,
			Glasses,
			Eyes,
			Mouth,
			Hair,
			FacialHair,
			Neck,
			Hoverboard,
			Glider,
			Tattoo,
			Count,
			Set,
			Collectable
		}

		public enum CosmeticSlots
		{
			Hat,
			Badge,
			Face,
			ArmLeft,
			ArmRight,
			BackLeft,
			BackRight,
			HandLeft,
			HandRight,
			Chest,
			Fur,
			Shirt,
			Pants,
			Back,
			Arms,
			TagEffect,
			EarLeft,
			EarRight,
			EarBoth,
			NoseLeft,
			NoseRight,
			NoseBoth,
			GlassesLeft,
			GlassesRight,
			GlassesBoth,
			EyeLeft,
			EyeRight,
			EyeBoth,
			Mouth,
			Hair,
			FacialHair,
			Neck,
			Hoverboard,
			Glider,
			Tattoo,
			Count
		}

		[Serializable]
		public class CosmeticSet : ISerializationCallbackReceiver
		{
			public event CosmeticsController.CosmeticSet.OnSetActivatedHandler onSetActivatedEvent;

			protected void OnSetActivated(CosmeticsController.CosmeticSet prevSet, CosmeticsController.CosmeticSet currentSet, NetPlayer netPlayer)
			{
				if (this.onSetActivatedEvent != null)
				{
					this.onSetActivatedEvent(prevSet, currentSet, netPlayer);
				}
			}

			public static CosmeticsController.CosmeticSet EmptySet
			{
				get
				{
					if (CosmeticsController.CosmeticSet._emptySet == null)
					{
						string[] array = new string[35];
						for (int i = 0; i < array.Length; i++)
						{
							array[i] = "NOTHING";
						}
						CosmeticsController.CosmeticSet._emptySet = new CosmeticsController.CosmeticSet(array, CosmeticsController.instance);
					}
					return CosmeticsController.CosmeticSet._emptySet;
				}
			}

			public CosmeticSet()
			{
				this.items = new CosmeticsController.CosmeticItem[35];
			}

			public CosmeticSet(string[] itemNames, CosmeticsController controller)
			{
				this.items = new CosmeticsController.CosmeticItem[35];
				for (int i = 0; i < itemNames.Length; i++)
				{
					string text = itemNames[i];
					string itemNameFromDisplayName = controller.GetItemNameFromDisplayName(text);
					this.items[i] = controller.GetItemFromDict(itemNameFromDisplayName);
				}
			}

			public static ulong ReadPackedUsageBits(int[] packed)
			{
				if (packed.Length < 2)
				{
					return 0UL;
				}
				return (ulong)packed[0] | ((ulong)packed[1] << 32);
			}

			private static void WritePackedUsageBits(int[] packed, ulong usageBits)
			{
				packed[0] = (int)((uint)usageBits);
				packed[1] = (int)((uint)(usageBits >> 32));
			}

			public static bool IsSlotUsed(ulong usageBits, int slotIndex)
			{
				return (usageBits & (1UL << slotIndex)) > 0UL;
			}

			public CosmeticSet(int[] itemNamesPacked, CosmeticsController controller)
			{
				this.items = new CosmeticsController.CosmeticItem[35];
				ulong num = CosmeticsController.CosmeticSet.ReadPackedUsageBits(itemNamesPacked);
				int num2 = 2;
				for (int i = 0; i < this.items.Length; i++)
				{
					if (CosmeticsController.CosmeticSet.IsSlotUsed(num, i))
					{
						int num3 = itemNamesPacked[num2];
						if (num3 == -55)
						{
							this.items[i] = controller.GetItemFromDict("Slingshot");
						}
						else
						{
							CosmeticsController.CosmeticSet.nameScratchSpace[0] = (char)(65 + num3 % 26);
							CosmeticsController.CosmeticSet.nameScratchSpace[1] = (char)(65 + num3 / 26 % 26);
							CosmeticsController.CosmeticSet.nameScratchSpace[2] = (char)(65 + num3 / 676 % 26);
							CosmeticsController.CosmeticSet.nameScratchSpace[3] = (char)(65 + num3 / 17576 % 26);
							CosmeticsController.CosmeticSet.nameScratchSpace[4] = (char)(65 + num3 / 456976 % 26);
							CosmeticsController.CosmeticSet.nameScratchSpace[5] = '.';
							this.items[i] = controller.GetItemFromDict(new string(CosmeticsController.CosmeticSet.nameScratchSpace));
						}
						num2++;
					}
					else
					{
						this.items[i] = controller.GetItemFromDict("null");
					}
				}
			}

			void ISerializationCallbackReceiver.OnBeforeSerialize()
			{
			}

			void ISerializationCallbackReceiver.OnAfterDeserialize()
			{
				int num = 35;
				if (this.items == null)
				{
					this.items = new CosmeticsController.CosmeticItem[num];
					return;
				}
				if (this.items.Length < num)
				{
					Array.Resize<CosmeticsController.CosmeticItem>(ref this.items, num);
				}
			}

			public void CopyItems(CosmeticsController.CosmeticSet other)
			{
				for (int i = 0; i < this.items.Length; i++)
				{
					this.items[i] = other.items[i];
				}
			}

			public void CopyItemsIntoEmpty(CosmeticsController.CosmeticSet other)
			{
				for (int i = 0; i < this.items.Length; i++)
				{
					if (this.items[i].isNullItem)
					{
						this.items[i] = other.items[i];
					}
				}
			}

			public void MergeSets(CosmeticsController.CosmeticSet tryOn, CosmeticsController.CosmeticSet current)
			{
				for (int i = 0; i < 35; i++)
				{
					if (tryOn == null)
					{
						this.items[i] = current.items[i];
					}
					else
					{
						this.items[i] = (tryOn.items[i].isNullItem ? current.items[i] : tryOn.items[i]);
					}
				}
			}

			public void MergeInSets(CosmeticsController.CosmeticSet playerPref, CosmeticsController.CosmeticSet tempOverrideSet, Predicate<string> predicate)
			{
				int num = 35;
				for (int i = 0; i < num; i++)
				{
					CosmeticsController.CosmeticItem[] array = tempOverrideSet.items;
					bool flag = predicate(tempOverrideSet.items[i].itemName);
					this.items[i] = (flag ? tempOverrideSet.items[i] : playerPref.items[i]);
				}
			}

			public void ClearSet(CosmeticsController.CosmeticItem nullItem)
			{
				for (int i = 0; i < 35; i++)
				{
					this.items[i] = nullItem;
				}
			}

			public bool IsActive(string name)
			{
				int num = 35;
				for (int i = 0; i < num; i++)
				{
					if (this.items[i].displayName == name)
					{
						return true;
					}
				}
				return false;
			}

			public bool HasItemOfCategory(CosmeticsController.CosmeticCategory category)
			{
				int num = 35;
				for (int i = 0; i < num; i++)
				{
					if (!this.items[i].isNullItem && this.items[i].itemCategory == category)
					{
						return true;
					}
				}
				return false;
			}

			public bool HasItem(string name)
			{
				int num = 35;
				for (int i = 0; i < num; i++)
				{
					if (!this.items[i].isNullItem && this.items[i].displayName == name)
					{
						return true;
					}
				}
				return false;
			}

			public bool HasAnyItems()
			{
				if (this.items == null || this.items.Length < 1)
				{
					return false;
				}
				for (int i = 0; i < this.items.Length; i++)
				{
					if (!this.items[i].isNullItem)
					{
						return true;
					}
				}
				return false;
			}

			public static bool IsSlotLeftHanded(CosmeticsController.CosmeticSlots slot)
			{
				return slot == CosmeticsController.CosmeticSlots.ArmLeft || slot == CosmeticsController.CosmeticSlots.BackLeft || slot == CosmeticsController.CosmeticSlots.HandLeft || slot == CosmeticsController.CosmeticSlots.EarLeft || slot == CosmeticsController.CosmeticSlots.NoseLeft || slot == CosmeticsController.CosmeticSlots.GlassesLeft || slot == CosmeticsController.CosmeticSlots.EyeLeft;
			}

			public static bool IsSlotRightHanded(CosmeticsController.CosmeticSlots slot)
			{
				return slot == CosmeticsController.CosmeticSlots.ArmRight || slot == CosmeticsController.CosmeticSlots.BackRight || slot == CosmeticsController.CosmeticSlots.HandRight || slot == CosmeticsController.CosmeticSlots.EarRight || slot == CosmeticsController.CosmeticSlots.NoseRight || slot == CosmeticsController.CosmeticSlots.GlassesRight || slot == CosmeticsController.CosmeticSlots.EyeRight;
			}

			public static bool IsHoldable(CosmeticsController.CosmeticItem item)
			{
				return item.isHoldable;
			}

			public static CosmeticsController.CosmeticSlots OppositeSlot(CosmeticsController.CosmeticSlots slot)
			{
				switch (slot)
				{
				case CosmeticsController.CosmeticSlots.Hat:
					return CosmeticsController.CosmeticSlots.Hat;
				case CosmeticsController.CosmeticSlots.Badge:
					return CosmeticsController.CosmeticSlots.Badge;
				case CosmeticsController.CosmeticSlots.Face:
					return CosmeticsController.CosmeticSlots.Face;
				case CosmeticsController.CosmeticSlots.ArmLeft:
					return CosmeticsController.CosmeticSlots.ArmRight;
				case CosmeticsController.CosmeticSlots.ArmRight:
					return CosmeticsController.CosmeticSlots.ArmLeft;
				case CosmeticsController.CosmeticSlots.BackLeft:
					return CosmeticsController.CosmeticSlots.BackRight;
				case CosmeticsController.CosmeticSlots.BackRight:
					return CosmeticsController.CosmeticSlots.BackLeft;
				case CosmeticsController.CosmeticSlots.HandLeft:
					return CosmeticsController.CosmeticSlots.HandRight;
				case CosmeticsController.CosmeticSlots.HandRight:
					return CosmeticsController.CosmeticSlots.HandLeft;
				case CosmeticsController.CosmeticSlots.Chest:
					return CosmeticsController.CosmeticSlots.Chest;
				case CosmeticsController.CosmeticSlots.Fur:
					return CosmeticsController.CosmeticSlots.Fur;
				case CosmeticsController.CosmeticSlots.Shirt:
					return CosmeticsController.CosmeticSlots.Shirt;
				case CosmeticsController.CosmeticSlots.Pants:
					return CosmeticsController.CosmeticSlots.Pants;
				case CosmeticsController.CosmeticSlots.Back:
					return CosmeticsController.CosmeticSlots.Back;
				case CosmeticsController.CosmeticSlots.Arms:
					return CosmeticsController.CosmeticSlots.Arms;
				case CosmeticsController.CosmeticSlots.TagEffect:
					return CosmeticsController.CosmeticSlots.TagEffect;
				case CosmeticsController.CosmeticSlots.EarLeft:
					return CosmeticsController.CosmeticSlots.EarRight;
				case CosmeticsController.CosmeticSlots.EarRight:
					return CosmeticsController.CosmeticSlots.EarLeft;
				case CosmeticsController.CosmeticSlots.EarBoth:
					return CosmeticsController.CosmeticSlots.EarBoth;
				case CosmeticsController.CosmeticSlots.NoseLeft:
					return CosmeticsController.CosmeticSlots.NoseRight;
				case CosmeticsController.CosmeticSlots.NoseRight:
					return CosmeticsController.CosmeticSlots.NoseLeft;
				case CosmeticsController.CosmeticSlots.NoseBoth:
					return CosmeticsController.CosmeticSlots.NoseBoth;
				case CosmeticsController.CosmeticSlots.GlassesLeft:
					return CosmeticsController.CosmeticSlots.GlassesRight;
				case CosmeticsController.CosmeticSlots.GlassesRight:
					return CosmeticsController.CosmeticSlots.GlassesLeft;
				case CosmeticsController.CosmeticSlots.GlassesBoth:
					return CosmeticsController.CosmeticSlots.GlassesBoth;
				case CosmeticsController.CosmeticSlots.EyeLeft:
					return CosmeticsController.CosmeticSlots.EyeRight;
				case CosmeticsController.CosmeticSlots.EyeRight:
					return CosmeticsController.CosmeticSlots.EyeLeft;
				case CosmeticsController.CosmeticSlots.EyeBoth:
					return CosmeticsController.CosmeticSlots.EyeBoth;
				case CosmeticsController.CosmeticSlots.Mouth:
					return CosmeticsController.CosmeticSlots.Mouth;
				case CosmeticsController.CosmeticSlots.Hair:
					return CosmeticsController.CosmeticSlots.Hair;
				case CosmeticsController.CosmeticSlots.FacialHair:
					return CosmeticsController.CosmeticSlots.FacialHair;
				case CosmeticsController.CosmeticSlots.Neck:
					return CosmeticsController.CosmeticSlots.Neck;
				case CosmeticsController.CosmeticSlots.Hoverboard:
					return CosmeticsController.CosmeticSlots.Hoverboard;
				default:
					return CosmeticsController.CosmeticSlots.Count;
				}
			}

			public static string SlotPlayerPreferenceName(CosmeticsController.CosmeticSlots slot)
			{
				return "slot_" + slot.ToString();
			}

			private void ActivateCosmetic(CosmeticsController.CosmeticSet prevSet, VRRig rig, int slotIndex, CosmeticItemRegistry cosmeticsObjectRegistry, BodyDockPositions bDock)
			{
				CosmeticsController.CosmeticItem cosmeticItem = prevSet.items[slotIndex];
				string itemNameFromDisplayName = CosmeticsController.instance.GetItemNameFromDisplayName(cosmeticItem.displayName);
				CosmeticsController.CosmeticItem cosmeticItem2 = this.items[slotIndex];
				string itemNameFromDisplayName2 = CosmeticsController.instance.GetItemNameFromDisplayName(cosmeticItem2.displayName);
				BodyDockPositions.DropPositions dropPositions = CosmeticsController.CosmeticSlotToDropPosition((CosmeticsController.CosmeticSlots)slotIndex);
				if (cosmeticItem2.itemCategory != CosmeticsController.CosmeticCategory.None && !CosmeticsController.CompareCategoryToSavedCosmeticSlots(cosmeticItem2.itemCategory, (CosmeticsController.CosmeticSlots)slotIndex))
				{
					return;
				}
				if (cosmeticItem2.isHoldable && dropPositions == BodyDockPositions.DropPositions.None)
				{
					return;
				}
				CosmeticItemInstance cosmeticItemInstance = null;
				CosmeticItemInstance cosmeticItemInstance2 = null;
				try
				{
					if (itemNameFromDisplayName == itemNameFromDisplayName2)
					{
						if (!cosmeticItem2.isNullItem)
						{
							cosmeticItemInstance = cosmeticsObjectRegistry.Cosmetic(cosmeticItem2.displayName);
							if (cosmeticItemInstance != null)
							{
								if (!rig.IsItemAllowed(itemNameFromDisplayName2))
								{
									cosmeticItemInstance.DisableItem((CosmeticsController.CosmeticSlots)slotIndex);
								}
								else
								{
									if (cosmeticItem2.isHoldable)
									{
										bDock.TransferrableItemEnableAtPosition(cosmeticItem2.displayName, dropPositions);
									}
									cosmeticItemInstance.EnableItem((CosmeticsController.CosmeticSlots)slotIndex, rig);
									CosmeticsController.CosmeticSet.PopulateCollectionDisplay(cosmeticItemInstance, cosmeticItem2, rig);
								}
							}
						}
					}
					else
					{
						if (!cosmeticItem.isNullItem)
						{
							if (cosmeticItem.isHoldable)
							{
								bDock.TransferrableItemDisableAtPosition(dropPositions);
							}
							if (cosmeticsObjectRegistry.TryGetLoaded(cosmeticItem.displayName, out cosmeticItemInstance2))
							{
								cosmeticItemInstance2.DisableItem((CosmeticsController.CosmeticSlots)slotIndex);
							}
						}
						if (!cosmeticItem2.isNullItem)
						{
							if (cosmeticItem2.isHoldable)
							{
								bDock.TransferrableItemEnableAtPosition(cosmeticItem2.displayName, dropPositions);
							}
							cosmeticItemInstance = cosmeticsObjectRegistry.Cosmetic(cosmeticItem2.displayName);
							if (rig.IsItemAllowed(itemNameFromDisplayName2) && cosmeticItemInstance != null)
							{
								cosmeticItemInstance.EnableItem((CosmeticsController.CosmeticSlots)slotIndex, rig);
								if (rig.isLocal && (slotIndex == 0 || slotIndex == 2))
								{
									PlayerPrefFlags.TouchIf(PlayerPrefFlags.Flag.SHOW_1P_COSMETICS, false);
								}
								CosmeticsController.CosmeticSet.PopulateCollectionDisplay(cosmeticItemInstance, cosmeticItem2, rig);
							}
						}
					}
				}
				catch (Exception ex)
				{
					Debug.LogException(ex);
					try
					{
						if (cosmeticItemInstance2 != null && !cosmeticItem.isHoldable)
						{
							cosmeticItemInstance2.DisableItem((CosmeticsController.CosmeticSlots)slotIndex);
						}
						if (cosmeticItemInstance != null && !cosmeticItem2.isHoldable)
						{
							cosmeticItemInstance.DisableItem((CosmeticsController.CosmeticSlots)slotIndex);
						}
					}
					catch
					{
					}
				}
			}

			public void ActivateCosmetics(CosmeticsController.CosmeticSet prevSet, VRRig rig, BodyDockPositions bDock, CosmeticItemRegistry cosmeticsObjectRegistry)
			{
				int num = 35;
				for (int i = 0; i < num; i++)
				{
					this.ActivateCosmetic(prevSet, rig, i, cosmeticsObjectRegistry, bDock);
				}
				this.OnSetActivated(prevSet, this, rig.creator);
			}

			private static void PopulateCollectionDisplay(CosmeticItemInstance instance, CosmeticsController.CosmeticItem parentItem, VRRig rig)
			{
				if (parentItem.collectionSlotCount <= 0 || !CosmeticsController.hasInstance)
				{
					return;
				}
				GameObject gameObject = CosmeticsController.CosmeticSet.FindFirstPickupableVariantRoot(instance.objects) ?? CosmeticsController.CosmeticSet.FindFirstPickupableVariantRoot(instance.holdableObjects);
				if (gameObject == null)
				{
					CosmeticCollectionDisplay.GetAllForParent(rig, parentItem.itemName, CosmeticsController.scratchDisplayList);
					for (int i = 0; i < CosmeticsController.scratchDisplayList.Count; i++)
					{
						CosmeticCollectionDisplay cosmeticCollectionDisplay = CosmeticsController.scratchDisplayList[i];
						if (cosmeticCollectionDisplay != null && cosmeticCollectionDisplay.gameObject != null && cosmeticCollectionDisplay.GetComponent<PickupableVariant>() != null)
						{
							gameObject = cosmeticCollectionDisplay.gameObject;
							break;
						}
					}
				}
				if (gameObject == null)
				{
					gameObject = CosmeticsController.CosmeticSet.FindFirstNonNull(instance.objects) ?? CosmeticsController.CosmeticSet.FindFirstNonNull(instance.holdableObjects);
				}
				if (gameObject != null)
				{
					CosmeticCollectionDisplay.DestroyAllForParentExcept(rig, parentItem.itemName, gameObject);
					CosmeticsController.CosmeticSet.RemoveStaleDisplaysForParent(rig, parentItem.itemName, gameObject);
					CosmeticsController.PopulateCollectionDisplayOnRoot(gameObject, parentItem, rig);
				}
			}

			private static void RemoveStaleDisplaysForParent(VRRig rig, string parentPlayFabID, GameObject host)
			{
				if (rig == null || string.IsNullOrEmpty(parentPlayFabID))
				{
					return;
				}
				foreach (CosmeticCollectionDisplay cosmeticCollectionDisplay in rig.GetComponentsInChildren<CosmeticCollectionDisplay>(true))
				{
					if (!(cosmeticCollectionDisplay == null) && !(cosmeticCollectionDisplay.gameObject == host) && !(cosmeticCollectionDisplay.ParentPlayFabID != parentPlayFabID))
					{
						Object.Destroy(cosmeticCollectionDisplay);
					}
				}
			}

			private static GameObject FindFirstPickupableVariantRoot(IList<GameObject> roots)
			{
				if (roots == null)
				{
					return null;
				}
				for (int i = 0; i < roots.Count; i++)
				{
					GameObject gameObject = roots[i];
					if (!(gameObject == null))
					{
						PickupableVariant componentInChildren = gameObject.GetComponentInChildren<PickupableVariant>(true);
						if (componentInChildren != null)
						{
							return componentInChildren.gameObject;
						}
					}
				}
				return null;
			}

			private static GameObject FindFirstNonNull(IList<GameObject> roots)
			{
				if (roots == null)
				{
					return null;
				}
				for (int i = 0; i < roots.Count; i++)
				{
					if (roots[i] != null)
					{
						return roots[i];
					}
				}
				return null;
			}

			public void DeactivateAllCosmetcs(BodyDockPositions bDock, CosmeticsController.CosmeticItem nullItem, CosmeticItemRegistry cosmeticObjectRegistry)
			{
				bDock.DisableAllTransferableItems();
				int num = 35;
				for (int i = 0; i < num; i++)
				{
					CosmeticsController.CosmeticItem cosmeticItem = this.items[i];
					if (!cosmeticItem.isNullItem)
					{
						CosmeticsController.CosmeticSlots cosmeticSlots = (CosmeticsController.CosmeticSlots)i;
						CosmeticItemInstance cosmeticItemInstance;
						if (cosmeticObjectRegistry.TryGetLoaded(cosmeticItem.displayName, out cosmeticItemInstance))
						{
							cosmeticItemInstance.DisableItem(cosmeticSlots);
						}
						this.items[i] = nullItem;
					}
				}
			}

			public void LoadFromPlayerPreferences(CosmeticsController controller)
			{
				int num = 35;
				for (int i = 0; i < num; i++)
				{
					CosmeticsController.CosmeticSlots cosmeticSlots = (CosmeticsController.CosmeticSlots)i;
					string @string = PlayerPrefs.GetString(CosmeticsController.CosmeticSet.SlotPlayerPreferenceName(cosmeticSlots), "NOTHING");
					if (@string == "null" || @string == "NOTHING")
					{
						this.items[i] = controller.nullItem;
					}
					else
					{
						CosmeticsController.CosmeticItem item = controller.GetItemFromDict(@string);
						if (item.isNullItem)
						{
							Debug.Log("LoadFromPlayerPreferences: Could not find item stored in player prefs: \"" + @string + "\"");
							this.items[i] = controller.nullItem;
						}
						else if (item.itemName == "Slingshot")
						{
							this.items[i] = controller.nullItem;
							PlayerPrefs.SetString(CosmeticsController.CosmeticSet.SlotPlayerPreferenceName(cosmeticSlots), "NOTHING");
						}
						else if (!CosmeticsController.CompareCategoryToSavedCosmeticSlots(item.itemCategory, cosmeticSlots))
						{
							this.items[i] = controller.nullItem;
						}
						else if (controller.unlockedCosmetics.FindIndex((CosmeticsController.CosmeticItem x) => item.itemName == x.itemName) >= 0)
						{
							this.items[i] = item;
						}
						else
						{
							this.items[i] = controller.nullItem;
						}
					}
				}
			}

			public void ParseSetFromString(CosmeticsController controller, string setString, out Vector3 color)
			{
				color = CosmeticsController.defaultColor;
				if (setString.IsNullOrEmpty())
				{
					this.ClearSet(controller.nullItem);
					GTDev.LogError<string>("CosmeticsController ParseSetFromString: null string", null);
					return;
				}
				int num = 35;
				CosmeticsController.OutfitData outfitData = new CosmeticsController.OutfitData();
				try
				{
					outfitData = JsonUtility.FromJson<CosmeticsController.OutfitData>(setString);
					color = outfitData.color;
				}
				catch (Exception)
				{
					char c = ',';
					if (controller.outfitSystemConfig != null)
					{
						c = controller.outfitSystemConfig.itemSeparator;
					}
					string[] array = setString.Split(c, num, StringSplitOptions.None);
					if (array == null || array.Length > num)
					{
						this.ClearSet(controller.nullItem);
						GTDev.LogError<string>(string.Format("CosmeticsController ParseSetFromString: wrong number of slots {0} {1}", array.Length, setString), null);
						return;
					}
					outfitData.Clear();
					outfitData.itemIDs = new List<string>(array);
				}
				try
				{
					for (int i = 0; i < num; i++)
					{
						CosmeticsController.CosmeticSlots cosmeticSlots = (CosmeticsController.CosmeticSlots)i;
						string text = ((i < outfitData.itemIDs.Count) ? outfitData.itemIDs[i] : "null");
						if (text.IsNullOrEmpty() || text == "null" || text == "NOTHING")
						{
							this.items[i] = controller.nullItem;
						}
						else
						{
							CosmeticsController.CosmeticItem item = controller.GetItemFromDict(text);
							if (item.isNullItem)
							{
								GTDev.Log<string>("CosmeticsController ParseSetFromString: Could not find item stored in player prefs: \"" + text + "\"", null);
								this.items[i] = controller.nullItem;
							}
							else if (!CosmeticsController.CompareCategoryToSavedCosmeticSlots(item.itemCategory, cosmeticSlots))
							{
								this.items[i] = controller.nullItem;
							}
							else if (controller.unlockedCosmetics.FindIndex((CosmeticsController.CosmeticItem x) => item.itemName == x.itemName) >= 0)
							{
								this.items[i] = item;
							}
							else
							{
								this.items[i] = controller.nullItem;
							}
						}
					}
				}
				catch (Exception ex)
				{
					this.ClearSet(controller.nullItem);
					GTDev.LogError<string>("CosmeticsController: Issue parsing saved outfit string: " + ex.Message, null);
				}
			}

			public string[] ToDisplayNameArray()
			{
				int num = 35;
				for (int i = 0; i < num; i++)
				{
					this.returnArray[i] = (string.IsNullOrEmpty(this.items[i].displayName) ? "null" : this.items[i].displayName);
				}
				return this.returnArray;
			}

			public int[] ToPackedIDArray()
			{
				ulong num = 0UL;
				int num2 = 0;
				int num3 = 35;
				int num4 = 0;
				while (num4 < num3 && num4 < 64)
				{
					if (!this.items[num4].isNullItem && (this.items[num4].itemName.Length == 6 || this.items[num4].itemName == "Slingshot"))
					{
						num |= 1UL << num4;
						num2++;
					}
					num4++;
				}
				if (num == 0UL)
				{
					return CosmeticsController.CosmeticSet.intArrays[0];
				}
				int[] array = CosmeticsController.CosmeticSet.intArrays[num2 + 2];
				CosmeticsController.CosmeticSet.WritePackedUsageBits(array, num);
				int num5 = 2;
				int num6 = 0;
				while (num6 < num3 && num6 < 64)
				{
					if (CosmeticsController.CosmeticSet.IsSlotUsed(num, num6))
					{
						string itemName = this.items[num6].itemName;
						if (itemName == "Slingshot")
						{
							array[num5] = -55;
						}
						else
						{
							array[num5] = (int)(itemName[0] - 'A' + '\u001a' * (itemName[1] - 'A' + '\u001a' * (itemName[2] - 'A' + '\u001a' * (itemName[3] - 'A' + '\u001a' * (itemName[4] - 'A')))));
						}
						num5++;
					}
					num6++;
				}
				return array;
			}

			public string[] HoldableDisplayNames(bool leftHoldables)
			{
				int num = 35;
				int num2 = 0;
				for (int i = 0; i < num; i++)
				{
					if (this.items[i].isHoldable && this.items[i].isHoldable && this.items[i].itemCategory != CosmeticsController.CosmeticCategory.Chest)
					{
						if (leftHoldables && BodyDockPositions.IsPositionLeft(CosmeticsController.CosmeticSlotToDropPosition((CosmeticsController.CosmeticSlots)i)))
						{
							num2++;
						}
						else if (!leftHoldables && !BodyDockPositions.IsPositionLeft(CosmeticsController.CosmeticSlotToDropPosition((CosmeticsController.CosmeticSlots)i)))
						{
							num2++;
						}
					}
				}
				if (num2 == 0)
				{
					return null;
				}
				int num3 = 0;
				string[] array = new string[num2];
				for (int j = 0; j < num; j++)
				{
					if (this.items[j].isHoldable)
					{
						if (leftHoldables && BodyDockPositions.IsPositionLeft(CosmeticsController.CosmeticSlotToDropPosition((CosmeticsController.CosmeticSlots)j)))
						{
							array[num3] = this.items[j].displayName;
							num3++;
						}
						else if (!leftHoldables && !BodyDockPositions.IsPositionLeft(CosmeticsController.CosmeticSlotToDropPosition((CosmeticsController.CosmeticSlots)j)))
						{
							array[num3] = this.items[j].displayName;
							num3++;
						}
					}
				}
				return array;
			}

			public bool[] ToOnRightSideArray()
			{
				int num = 35;
				bool[] array = new bool[num];
				for (int i = 0; i < num; i++)
				{
					if (this.items[i].isHoldable && this.items[i].itemCategory != CosmeticsController.CosmeticCategory.Chest)
					{
						array[i] = !BodyDockPositions.IsPositionLeft(CosmeticsController.CosmeticSlotToDropPosition((CosmeticsController.CosmeticSlots)i));
					}
					else
					{
						array[i] = false;
					}
				}
				return array;
			}

			public const int k_fakePackedSlingshotID = -55;

			public CosmeticsController.CosmeticItem[] items;

			public string[] returnArray = new string[35];

			private static int[][] intArrays = new int[][]
			{
				new int[0],
				new int[1],
				new int[2],
				new int[3],
				new int[4],
				new int[5],
				new int[6],
				new int[7],
				new int[8],
				new int[9],
				new int[10],
				new int[11],
				new int[12],
				new int[13],
				new int[14],
				new int[15],
				new int[16],
				new int[17],
				new int[18],
				new int[19],
				new int[20],
				new int[21],
				new int[22],
				new int[23],
				new int[24],
				new int[25],
				new int[26],
				new int[27],
				new int[28],
				new int[29],
				new int[30],
				new int[31],
				new int[32],
				new int[33],
				new int[34],
				new int[35],
				new int[36],
				new int[37],
				new int[38],
				new int[39]
			};

			private static CosmeticsController.CosmeticSet _emptySet;

			private static char[] nameScratchSpace = new char[6];

			public const int k_packedHeaderLength = 2;

			public const int k_maxPackableSlots = 64;

			public delegate void OnSetActivatedHandler(CosmeticsController.CosmeticSet prevSet, CosmeticsController.CosmeticSet currentSet, NetPlayer netPlayer);
		}

		[Serializable]
		public struct CollectionState
		{
			public int activeIndex;

			public int visibleMask;
		}

		[Serializable]
		public struct CosmeticItem
		{
			public bool IsCollectable
			{
				get
				{
					CosmeticCollectionParentLink[] array = this.collectionParentLinks;
					return array != null && array.Length > 0;
				}
			}

			public bool IsCollectableOf(string parentPlayFabID)
			{
				if (this.collectionParentLinks == null)
				{
					return false;
				}
				for (int i = 0; i < this.collectionParentLinks.Length; i++)
				{
					if (this.collectionParentLinks[i].parentPlayFabID == parentPlayFabID)
					{
						return true;
					}
				}
				return false;
			}

			public int GetTargetSlotIndexForParent(string parentPlayFabID)
			{
				if (this.collectionParentLinks != null)
				{
					for (int i = 0; i < this.collectionParentLinks.Length; i++)
					{
						if (this.collectionParentLinks[i].parentPlayFabID == parentPlayFabID)
						{
							return this.collectionParentLinks[i].targetSlotIndex;
						}
					}
				}
				return -1;
			}

			public int GetSeriesIndexForParent(string parentPlayFabID)
			{
				if (this.collectionParentLinks != null)
				{
					for (int i = 0; i < this.collectionParentLinks.Length; i++)
					{
						if (this.collectionParentLinks[i].parentPlayFabID == parentPlayFabID)
						{
							return this.collectionParentLinks[i].seriesIndex;
						}
					}
				}
				return -1;
			}

			[Tooltip("Should match the spreadsheet item name.")]
			public string itemName;

			[Tooltip("Determines what wardrobe section the item will show up in.")]
			public CosmeticsController.CosmeticCategory itemCategory;

			[Tooltip("If this is a holdable item.")]
			public bool isHoldable;

			[Tooltip("If this is a throwable item and hidden on the wardrobe.")]
			public bool isThrowable;

			[Tooltip("Icon shown in the store menus & hunt watch.")]
			public Sprite itemPicture;

			public string displayName;

			public string itemPictureResourceString;

			[Tooltip("The name shown on the store checkout screen.")]
			public string overrideDisplayName;

			[DebugReadout]
			[NonSerialized]
			public int cost;

			[DebugReadout]
			[NonSerialized]
			public string[] bundledItems;

			[DebugReadout]
			[NonSerialized]
			public bool canTryOn;

			[Tooltip("Set to true if the item takes up both left and right wearable hand slots at the same time. Used for things like mittens/gloves.")]
			public bool bothHandsHoldable;

			public bool bLoadsFromResources;

			public bool bUsesMeshAtlas;

			public Vector3 rotationOffset;

			public Vector3 positionOffset;

			public string meshAtlasResourceString;

			public string meshResourceString;

			public string materialResourceString;

			[HideInInspector]
			public bool isNullItem;

			[NonSerialized]
			public CosmeticCollectionParentLink[] collectionParentLinks;

			[NonSerialized]
			public int collectionSlotCount;

			[NonSerialized]
			public bool collectionIsCycling;

			[NonSerialized]
			public bool collectionUsesIndexTargeting;

			[NonSerialized]
			public string appliedCosmeticPlayFabID;
		}

		[Serializable]
		public struct CosmeticAutoGrant
		{
			public DateTime ReqAccountCreationDate
			{
				get
				{
					if (this.reqAccountCreationDateTime != null)
					{
						return this.reqAccountCreationDateTime.Value;
					}
					DateTime dateTime;
					if (DateTime.TryParse(this.reqAccountCreationDate, out dateTime))
					{
						this.reqAccountCreationDateTime = new DateTime?(dateTime);
						return this.reqAccountCreationDateTime.Value;
					}
					return GorillaComputer.instance.GetServerTime();
				}
			}

			public CosmeticSO cosmeticItem;

			[SerializeField]
			private string reqAccountCreationDate;

			private DateTime? reqAccountCreationDateTime;

			public int reqAccountDays;

			public CosmeticsController.CosmeticAutoGrantTitleDataCheck titleDataCheck;
		}

		[Serializable]
		public struct CosmeticAutoGrantTitleDataCheck
		{
			public string key;

			public float value;
		}

		[Serializable]
		public class IAPRequestBody
		{
			public string sku;

			public long grantTime;

			public string mothershipId;

			public string mothershipToken;

			public string mothershipEnvId;

			public string mothershipDeploymentId;

			public Dictionary<string, string> customTags;
		}

		private class ValidatedCreatorCode
		{
			public string terminalId { get; set; }

			public string memberCode { get; set; }

			public string groupId { get; set; }
		}

		public enum EWearingCosmeticSet
		{
			NotASet,
			NotWearing,
			Partial,
			Complete
		}

		public class OutfitData
		{
			public OutfitData()
			{
				this.version = 1;
				this.itemIDs = new List<string>(35);
				this.color = CosmeticsController.defaultColor;
			}

			public void Clear()
			{
				this.itemIDs.Clear();
				this.color = CosmeticsController.defaultColor;
			}

			public const int OUTFIT_DATA_VERSION = 1;

			public int version;

			public List<string> itemIDs;

			public Vector3 color;
		}
	}
}
