using System;
using System.Collections.Generic;
using GorillaTag;
using GorillaTag.CosmeticSystem;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GorillaNetworking
{
	public class CosmeticCollectionDisplay : MonoBehaviour
	{
		public string ParentPlayFabID { get; private set; }

		public int ActiveIndex
		{
			get
			{
				return this.activeIndex;
			}
		}

		public int Count
		{
			get
			{
				return this.spawnedAnchors.Count;
			}
		}

		public int VisibleMask
		{
			get
			{
				return this.visibleMask;
			}
		}

		public bool IsLocal
		{
			get
			{
				return this.isLocal;
			}
		}

		public static void Register(VRRig rig, string parentID, CosmeticCollectionDisplay display, bool isLocal)
		{
			display.registeredRig = rig;
			display.registeredParentID = parentID;
			display.ParentPlayFabID = parentID;
			display.isLocal = isLocal;
			CosmeticCollectionDisplay cosmeticCollectionDisplay;
			if (CosmeticCollectionDisplay.Registered.TryGetValue(new ValueTuple<VRRig, string>(rig, parentID), out cosmeticCollectionDisplay) && cosmeticCollectionDisplay != null && cosmeticCollectionDisplay != display)
			{
				Object.Destroy(cosmeticCollectionDisplay);
			}
			CosmeticCollectionDisplay.Registered[new ValueTuple<VRRig, string>(rig, parentID)] = display;
			if (!CosmeticCollectionDisplay.AllDisplays.Contains(display))
			{
				CosmeticCollectionDisplay.AllDisplays.Add(display);
			}
		}

		public static CosmeticCollectionDisplay FindForRig(VRRig rig, string parentID)
		{
			CosmeticCollectionDisplay cosmeticCollectionDisplay;
			CosmeticCollectionDisplay.Registered.TryGetValue(new ValueTuple<VRRig, string>(rig, parentID), out cosmeticCollectionDisplay);
			return cosmeticCollectionDisplay;
		}

		public static void GetAllForParent(VRRig rig, string parentID, List<CosmeticCollectionDisplay> result)
		{
			result.Clear();
			for (int i = 0; i < CosmeticCollectionDisplay.AllDisplays.Count; i++)
			{
				CosmeticCollectionDisplay cosmeticCollectionDisplay = CosmeticCollectionDisplay.AllDisplays[i];
				if (!(cosmeticCollectionDisplay == null) && cosmeticCollectionDisplay.registeredRig == rig && cosmeticCollectionDisplay.registeredParentID == parentID)
				{
					result.Add(cosmeticCollectionDisplay);
				}
			}
		}

		public static void DestroyAllForParentExcept(VRRig rig, string parentID, GameObject host)
		{
			for (int i = CosmeticCollectionDisplay.AllDisplays.Count - 1; i >= 0; i--)
			{
				CosmeticCollectionDisplay cosmeticCollectionDisplay = CosmeticCollectionDisplay.AllDisplays[i];
				if (cosmeticCollectionDisplay == null)
				{
					CosmeticCollectionDisplay.AllDisplays.RemoveAt(i);
				}
				else if (!(cosmeticCollectionDisplay.registeredRig != rig) && !(cosmeticCollectionDisplay.registeredParentID != parentID) && !(cosmeticCollectionDisplay.gameObject == host))
				{
					Object.Destroy(cosmeticCollectionDisplay);
				}
			}
		}

		public static void GetDisplaysForRig(VRRig rig, List<CosmeticCollectionDisplay> result)
		{
			result.Clear();
			foreach (KeyValuePair<ValueTuple<VRRig, string>, CosmeticCollectionDisplay> keyValuePair in CosmeticCollectionDisplay.Registered)
			{
				if (keyValuePair.Key.Item1 == rig)
				{
					result.Add(keyValuePair.Value);
				}
			}
		}

		public CosmeticsController.CosmeticItem? ActiveCollectable
		{
			get
			{
				if (this.placedCollectables.Count <= 0)
				{
					return null;
				}
				return new CosmeticsController.CosmeticItem?(this.placedCollectables[this.activeIndex]);
			}
		}

		public CosmeticsController.CosmeticItem? GetCollectableAt(int index)
		{
			if (index < 0 || index >= this.placedCollectables.Count)
			{
				return null;
			}
			return new CosmeticsController.CosmeticItem?(this.placedCollectables[index]);
		}

		public bool ContentMatches(IReadOnlyList<CosmeticsController.CosmeticItem> items)
		{
			if (this.placedCollectables.Count != items.Count)
			{
				return false;
			}
			for (int i = 0; i < this.placedCollectables.Count; i++)
			{
				if (this.placedCollectables[i].itemName != items[i].itemName)
				{
					return false;
				}
			}
			return true;
		}

		public void Populate(IReadOnlyList<CosmeticsController.CosmeticItem> ownedCollectables, CosmeticInfoV2 parentInfo, Transform rootXform)
		{
			this.ClearSpawnedAnchors();
			this.placedCollectables.Clear();
			this.canonicalIndices.Clear();
			this.isCycling = parentInfo.collectionIsCycling;
			bool collectionUsesIndexTargeting = parentInfo.collectionUsesIndexTargeting;
			if (this.isCycling)
			{
				CosmeticCollectionSlotDefinition cosmeticCollectionSlotDefinition = parentInfo.collectionSlots[0];
				Vector3 vector = cosmeticCollectionSlotDefinition.offset.scale;
				if (Mathf.Abs(vector.x) < 0.001f || Mathf.Abs(vector.y) < 0.001f || Mathf.Abs(vector.z) < 0.001f)
				{
					vector = Vector3.one;
				}
				for (int i = 0; i < ownedCollectables.Count; i++)
				{
					GameObject gameObject = new GameObject(string.Format("CollectionSlot_{0}", i));
					gameObject.transform.SetParent(rootXform, false);
					gameObject.transform.localPosition = cosmeticCollectionSlotDefinition.offset.pos;
					gameObject.transform.localRotation = cosmeticCollectionSlotDefinition.offset.rot;
					gameObject.transform.localScale = vector;
					this.spawnedAnchors.Add(gameObject);
					this.placedCollectables.Add(ownedCollectables[i]);
					this.canonicalIndices.Add(CosmeticCollectionDisplay.ResolveCanonicalIndex(parentInfo.playFabID, ownedCollectables[i].itemName));
					this.InstantiateIntoAnchor(ownedCollectables[i], gameObject.transform);
				}
			}
			else
			{
				int num = 0;
				for (int j = 0; j < parentInfo.collectionSlots.Length; j++)
				{
					CosmeticCollectionSlotDefinition cosmeticCollectionSlotDefinition2 = parentInfo.collectionSlots[j];
					CosmeticsController.CosmeticItem? cosmeticItem = null;
					if (collectionUsesIndexTargeting)
					{
						for (int k = 0; k < ownedCollectables.Count; k++)
						{
							if (ownedCollectables[k].GetTargetSlotIndexForParent(parentInfo.playFabID) == j)
							{
								cosmeticItem = new CosmeticsController.CosmeticItem?(ownedCollectables[k]);
								break;
							}
						}
					}
					else if (num < ownedCollectables.Count)
					{
						cosmeticItem = new CosmeticsController.CosmeticItem?(ownedCollectables[num++]);
					}
					if (cosmeticItem != null)
					{
						Vector3 vector2 = cosmeticCollectionSlotDefinition2.offset.scale;
						if (Mathf.Abs(vector2.x) < 0.001f || Mathf.Abs(vector2.y) < 0.001f || Mathf.Abs(vector2.z) < 0.001f)
						{
							vector2 = Vector3.one;
						}
						GameObject gameObject2 = new GameObject(string.Format("CollectionSlot_{0}", j));
						gameObject2.transform.SetParent(rootXform, false);
						gameObject2.transform.localPosition = cosmeticCollectionSlotDefinition2.offset.pos;
						gameObject2.transform.localRotation = cosmeticCollectionSlotDefinition2.offset.rot;
						gameObject2.transform.localScale = vector2;
						this.spawnedAnchors.Add(gameObject2);
						this.placedCollectables.Add(cosmeticItem.Value);
						this.canonicalIndices.Add(CosmeticCollectionDisplay.ResolveCanonicalIndex(parentInfo.playFabID, cosmeticItem.Value.itemName));
						this.InstantiateIntoAnchor(cosmeticItem.Value, gameObject2.transform);
					}
				}
			}
			this.activeIndex = 0;
			this.visibleMask = 0;
			for (int l = 0; l < this.canonicalIndices.Count; l++)
			{
				int num2 = this.canonicalIndices[l];
				if (num2 >= 0 && num2 < 32)
				{
					this.visibleMask |= 1 << num2;
				}
			}
			this.ApplyCyclingVisibility();
		}

		private static int ResolveCanonicalIndex(string parentPlayFabID, string itemName)
		{
			if (!CosmeticsController.hasInstance)
			{
				return -1;
			}
			return CosmeticsController.instance.GetCanonicalCollectableIndex(parentPlayFabID, itemName);
		}

		public void SetActiveIndex(int index)
		{
			if (this.spawnedAnchors.Count == 0)
			{
				return;
			}
			this.activeIndex = Mathf.Clamp(index, 0, this.spawnedAnchors.Count - 1);
			this.RefreshAnchorVisibility();
			this.PersistLocalState();
		}

		public void SetVisibleMask(int mask)
		{
			this.visibleMask = mask;
			this.RefreshAnchorVisibility();
			this.PersistLocalState();
		}

		public bool SetEquippedAtCanonical(int canonicalIndex, bool equipped)
		{
			if (canonicalIndex < 0 || canonicalIndex >= 32)
			{
				return false;
			}
			int num = 1 << canonicalIndex;
			int num2 = (equipped ? (this.visibleMask | num) : (this.visibleMask & ~num));
			if (num2 == this.visibleMask)
			{
				return false;
			}
			this.visibleMask = num2;
			this.RefreshAnchorVisibility();
			this.PersistLocalState();
			return true;
		}

		public bool IsEquippedAtCanonical(int canonicalIndex)
		{
			return canonicalIndex < 0 || canonicalIndex >= 32 || (this.visibleMask & (1 << canonicalIndex)) != 0;
		}

		public int ActiveCanonicalIndex
		{
			get
			{
				if (this.placedCollectables.Count == 0 || this.activeIndex < 0 || this.activeIndex >= this.canonicalIndices.Count)
				{
					return -1;
				}
				return this.canonicalIndices[this.activeIndex];
			}
		}

		public void PersistLocalState()
		{
			if (!this.isLocal || string.IsNullOrEmpty(this.registeredParentID) || !CosmeticsController.hasInstance)
			{
				return;
			}
			CosmeticsController.instance.localCycleStates[new ValueTuple<VRRig, string>(this.registeredRig, this.registeredParentID)] = new CosmeticsController.CollectionState
			{
				activeIndex = this.activeIndex,
				visibleMask = this.visibleMask
			};
		}

		public void CycleActive(int direction)
		{
			if (!this.isCycling || this.spawnedAnchors.Count == 0)
			{
				return;
			}
			this.activeIndex = (this.activeIndex + direction + this.spawnedAnchors.Count) % this.spawnedAnchors.Count;
			this.RefreshAnchorVisibility();
		}

		public void SetVisible(bool visible)
		{
			this.isVisible = visible;
			this.RefreshAnchorVisibility();
		}

		private void InstantiateIntoAnchor(CosmeticsController.CosmeticItem collectable, Transform anchor)
		{
			CosmeticInfoV2 cosmeticInfoV;
			if (!CosmeticsController.instance.TryGetCosmeticInfoV2(collectable.itemName, out cosmeticInfoV))
			{
				return;
			}
			CosmeticPart[] array = (cosmeticInfoV.hasStoreParts ? cosmeticInfoV.storeParts : cosmeticInfoV.functionalParts);
			if (array == null || array.Length == 0)
			{
				return;
			}
			GTAssetRef<GameObject> prefabAssetRef = array[0].prefabAssetRef;
			if (prefabAssetRef == null || !prefabAssetRef.RuntimeKeyIsValid())
			{
				return;
			}
			Vector3 attachScale = Vector3.one;
			CosmeticPart[] functionalParts = cosmeticInfoV.functionalParts;
			if (functionalParts != null && functionalParts.Length != 0)
			{
				CosmeticAttachInfo[] attachAnchors = functionalParts[0].attachAnchors;
				if (attachAnchors != null && attachAnchors.Length != 0)
				{
					Vector3 scale = attachAnchors[0].offset.scale;
					if (Mathf.Abs(scale.x) >= 0.001f && Mathf.Abs(scale.y) >= 0.001f && Mathf.Abs(scale.z) >= 0.001f)
					{
						attachScale = scale;
					}
				}
			}
			AsyncOperationHandle<GameObject> asyncOperationHandle = prefabAssetRef.InstantiateAsync(anchor, false);
			this.loadOps.Add(asyncOperationHandle);
			asyncOperationHandle.Completed += delegate(AsyncOperationHandle<GameObject> handle)
			{
				if (handle.Status != AsyncOperationStatus.Succeeded)
				{
					return;
				}
				if (anchor == null || handle.Result == null)
				{
					Addressables.ReleaseInstance(handle);
					return;
				}
				handle.Result.transform.localPosition = Vector3.zero;
				handle.Result.transform.localRotation = Quaternion.identity;
				handle.Result.transform.localScale = attachScale;
			};
		}

		private void ApplyCyclingVisibility()
		{
			this.RefreshAnchorVisibility();
		}

		private void RefreshAnchorVisibility()
		{
			for (int i = 0; i < this.spawnedAnchors.Count; i++)
			{
				if (!(this.spawnedAnchors[i] == null))
				{
					int num = ((i < this.canonicalIndices.Count) ? this.canonicalIndices[i] : i);
					bool flag = num < 0 || num >= 32 || (this.visibleMask & (1 << num)) != 0;
					bool flag2 = this.isVisible && flag && (!this.isCycling || i == this.activeIndex);
					this.spawnedAnchors[i].SetActive(flag2);
				}
			}
		}

		private void ClearSpawnedAnchors()
		{
			for (int i = 0; i < this.loadOps.Count; i++)
			{
				if (this.loadOps[i].IsValid())
				{
					Addressables.ReleaseInstance(this.loadOps[i]);
				}
			}
			this.loadOps.Clear();
			for (int j = 0; j < this.spawnedAnchors.Count; j++)
			{
				if (this.spawnedAnchors[j] != null)
				{
					Object.Destroy(this.spawnedAnchors[j]);
				}
			}
			this.spawnedAnchors.Clear();
			this.placedCollectables.Clear();
			this.canonicalIndices.Clear();
		}

		private void UnregisterIfOwner()
		{
			ValueTuple<VRRig, string> valueTuple = new ValueTuple<VRRig, string>(this.registeredRig, this.registeredParentID);
			CosmeticCollectionDisplay cosmeticCollectionDisplay;
			if (CosmeticCollectionDisplay.Registered.TryGetValue(valueTuple, out cosmeticCollectionDisplay) && cosmeticCollectionDisplay == this)
			{
				CosmeticCollectionDisplay.Registered.Remove(valueTuple);
			}
		}

		private void OnDisable()
		{
			this.UnregisterIfOwner();
		}

		private void OnEnable()
		{
			if (!string.IsNullOrEmpty(this.registeredParentID))
			{
				ValueTuple<VRRig, string> valueTuple = new ValueTuple<VRRig, string>(this.registeredRig, this.registeredParentID);
				CosmeticCollectionDisplay cosmeticCollectionDisplay;
				if (!CosmeticCollectionDisplay.Registered.TryGetValue(valueTuple, out cosmeticCollectionDisplay) || cosmeticCollectionDisplay == null || cosmeticCollectionDisplay == this)
				{
					CosmeticCollectionDisplay.Registered[valueTuple] = this;
				}
				CosmeticsController.CollectionState collectionState;
				if (this.isLocal && CosmeticsController.hasInstance && CosmeticsController.instance.localCycleStates.TryGetValue(new ValueTuple<VRRig, string>(this.registeredRig, this.registeredParentID), out collectionState))
				{
					this.visibleMask = collectionState.visibleMask;
					this.SetActiveIndex(collectionState.activeIndex);
				}
			}
		}

		private void OnDestroy()
		{
			this.UnregisterIfOwner();
			CosmeticCollectionDisplay.AllDisplays.Remove(this);
			this.ClearSpawnedAnchors();
		}

		private static readonly Dictionary<ValueTuple<VRRig, string>, CosmeticCollectionDisplay> Registered = new Dictionary<ValueTuple<VRRig, string>, CosmeticCollectionDisplay>();

		private static readonly List<CosmeticCollectionDisplay> AllDisplays = new List<CosmeticCollectionDisplay>();

		private bool isCycling;

		private bool isVisible = true;

		private bool isLocal;

		private int activeIndex;

		private int visibleMask;

		private VRRig registeredRig;

		private string registeredParentID;

		private readonly List<GameObject> spawnedAnchors = new List<GameObject>();

		private readonly List<AsyncOperationHandle<GameObject>> loadOps = new List<AsyncOperationHandle<GameObject>>();

		private readonly List<CosmeticsController.CosmeticItem> placedCollectables = new List<CosmeticsController.CosmeticItem>();

		private readonly List<int> canonicalIndices = new List<int>();
	}
}
