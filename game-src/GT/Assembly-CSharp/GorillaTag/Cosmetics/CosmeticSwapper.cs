using System;
using System.Collections.Generic;
using GorillaGameModes;
using GorillaNetworking;
using GorillaTag.CosmeticSystem;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTag.Cosmetics
{
	public class CosmeticSwapper : MonoBehaviour, ITickSystemTick, ISpawnable
	{
		private int CosmeticStepIndex
		{
			get
			{
				return this.newSwappedCosmetics.Count;
			}
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void StaticReset()
		{
			CosmeticSwapper.s_pendingSwapClaims.Clear();
		}

		private static void AddClaim(string itemName)
		{
			int num;
			CosmeticSwapper.s_pendingSwapClaims.TryGetValue(itemName, out num);
			CosmeticSwapper.s_pendingSwapClaims[itemName] = num + 1;
		}

		private static bool ReleaseClaim(string itemName)
		{
			int num;
			if (!CosmeticSwapper.s_pendingSwapClaims.TryGetValue(itemName, out num))
			{
				return true;
			}
			if (num <= 1)
			{
				CosmeticSwapper.s_pendingSwapClaims.Remove(itemName);
				return true;
			}
			CosmeticSwapper.s_pendingSwapClaims[itemName] = num - 1;
			return false;
		}

		private void Awake()
		{
			this.controller = CosmeticsController.instance;
		}

		private void OnEnable()
		{
			TickSystem<object>.AddTickCallback(this);
			PlayerCosmeticsSystem.UnlockTemporaryCosmeticsGlobal(this.cosmeticIDs);
		}

		private void OnDisable()
		{
			PlayerCosmeticsSystem.LockTemporaryCosmeticsGlobal(this.cosmeticIDs);
			if (!this.HasPendingRestore)
			{
				TickSystem<object>.RemoveTickCallback(this);
			}
		}

		private void OnDestroy()
		{
			TickSystem<object>.RemoveTickCallback(this);
			if (this.controller != null && this.HasPendingRestore)
			{
				this.RestoreAllPreviousCosmetics();
			}
		}

		private bool HasPendingRestore
		{
			get
			{
				return this.newSwappedCosmetics.Count > 0 && this.swapMode != CosmeticSwapper.SwapMode.Random;
			}
		}

		public void SwapInCosmetic(VRRig vrRig)
		{
			this.TriggerSwap(vrRig);
		}

		public void SwapInCosmeticIfNotSwapped(VRRig vrRig)
		{
			if (vrRig == null || this.IsExcludedGameMode())
			{
				return;
			}
			if (this.swapMode == CosmeticSwapper.SwapMode.AllAtOnce && (this.IsWearingAnySwapCosmetic(vrRig) || (!this.HasAnythingToSwapIn(vrRig) && !this.HasDormantOwnedCosmetic(vrRig))))
			{
				return;
			}
			this.TriggerSwap(vrRig);
			UnityEvent<VRRig> unityEvent = this.onSwapAccepted;
			if (unityEvent != null)
			{
				unityEvent.Invoke(vrRig);
			}
			if (this.isOwnerLocal)
			{
				UnityEvent<VRRig> unityEvent2 = this.onSwapAcceptedLocal;
				if (unityEvent2 == null)
				{
					return;
				}
				unityEvent2.Invoke(vrRig);
			}
		}

		private bool IsExcludedGameMode()
		{
			return GorillaGameManager.instance != null && this.gameModeExclusion.Contains(GorillaGameManager.instance.GameType());
		}

		private bool IsWearingAnySwapCosmetic(VRRig rig)
		{
			if (!(this.controller == null) && !(this.cycleController != null))
			{
				CosmeticsController.CosmeticSet cosmeticSet = rig.cosmeticSet;
				if (((cosmeticSet != null) ? cosmeticSet.items : null) != null)
				{
					bool flag = rig == GorillaTagger.Instance.offlineVRRig;
					CosmeticsController.CosmeticItem[] items = rig.cosmeticSet.items;
					for (int i = 0; i < items.Length; i++)
					{
						CosmeticsController.CosmeticItem cosmeticItem = items[i];
						if (!cosmeticItem.isNullItem && !(flag ? (this.controller.currentWornSet.items[i].itemName == cosmeticItem.itemName) : rig.HasCosmetic(cosmeticItem.itemName)))
						{
							foreach (string text in this.cosmeticIDs)
							{
								if (this.FindItem(text).itemName == cosmeticItem.itemName)
								{
									return true;
								}
							}
						}
					}
					return false;
				}
			}
			return false;
		}

		private bool HasAnythingToSwapIn(VRRig rig)
		{
			if (!(this.controller == null) && !(this.cycleController != null))
			{
				CosmeticsController.CosmeticSet cosmeticSet = rig.cosmeticSet;
				if (((cosmeticSet != null) ? cosmeticSet.items : null) != null)
				{
					CosmeticsController.CosmeticItem[] items = rig.cosmeticSet.items;
					foreach (string text in this.cosmeticIDs)
					{
						string itemName = this.FindItem(text).itemName;
						bool flag = false;
						for (int i = 0; i < items.Length; i++)
						{
							if (!items[i].isNullItem && items[i].itemName == itemName)
							{
								flag = true;
								break;
							}
						}
						if (!flag)
						{
							return true;
						}
					}
					return false;
				}
			}
			return true;
		}

		private bool IsSwapItem(string nameOrId)
		{
			string itemName = this.FindItem(nameOrId).itemName;
			foreach (string text in this.cosmeticIDs)
			{
				if (this.FindItem(text).itemName == itemName)
				{
					return true;
				}
			}
			return false;
		}

		private bool HasDormantOwnedCosmetic(VRRig rig)
		{
			List<CosmeticSwapForcedState> forRig = CosmeticSwapForcedState.GetForRig(rig);
			if (this.controller == null || forRig == null)
			{
				return false;
			}
			foreach (CosmeticSwapForcedState cosmeticSwapForcedState in forRig)
			{
				if (!cosmeticSwapForcedState.IsStateOn && this.IsSwapItem(cosmeticSwapForcedState.CosmeticId))
				{
					return true;
				}
			}
			return false;
		}

		private void ForceDormantOwnedCosmetics(VRRig rig)
		{
			List<CosmeticSwapForcedState> forRig = CosmeticSwapForcedState.GetForRig(rig);
			if (forRig == null)
			{
				return;
			}
			foreach (CosmeticSwapForcedState cosmeticSwapForcedState in forRig)
			{
				if (!cosmeticSwapForcedState.IsStateOn && this.IsSwapItem(cosmeticSwapForcedState.CosmeticId))
				{
					cosmeticSwapForcedState.Force(this.stepTimeout);
				}
			}
		}

		private CosmeticSwapper.SwapMode GetCurrentMode()
		{
			return this.swapMode;
		}

		private bool ShouldHoldFinalStep()
		{
			return this.holdFinalStep;
		}

		public int GetCurrentStepIndex(VRRig rig)
		{
			if (rig == null)
			{
				return 0;
			}
			return this.CosmeticStepIndex;
		}

		public int GetNumberOfSteps()
		{
			if (this.cycleController != null)
			{
				return this.cycleController.Count;
			}
			return this.cosmeticIDs.Count;
		}

		private void TriggerSwap(VRRig rig)
		{
			if (this.IsExcludedGameMode())
			{
				return;
			}
			if (rig == null || this.controller == null)
			{
				return;
			}
			if (rig != GorillaTagger.Instance.offlineVRRig)
			{
				return;
			}
			if (this.cycleController != null)
			{
				if (this.swapMode == CosmeticSwapper.SwapMode.Random)
				{
					this.cycleController.CycleRandom();
				}
				string appliedCosmeticID = this.cycleController.GetAppliedCosmeticID();
				if (string.IsNullOrEmpty(appliedCosmeticID))
				{
					return;
				}
				CosmeticSwapper.CosmeticState? cosmeticState = this.SwapInCosmeticWithReturn(appliedCosmeticID, rig, false);
				if (cosmeticState != null)
				{
					this.AddNewSwappedCosmetic(cosmeticState.Value);
				}
				return;
			}
			else
			{
				if (this.cosmeticIDs.Count == 0)
				{
					return;
				}
				if (this.swapMode == CosmeticSwapper.SwapMode.Random)
				{
					string text = this.cosmeticIDs[Random.Range(0, this.cosmeticIDs.Count)];
					CosmeticSwapper.CosmeticState? cosmeticState2 = this.SwapInCosmeticWithReturn(text, rig, false);
					if (cosmeticState2 != null)
					{
						this.AddNewSwappedCosmetic(cosmeticState2.Value);
					}
					return;
				}
				if (this.swapMode == CosmeticSwapper.SwapMode.AllAtOnce)
				{
					if (this.IsWearingAnySwapCosmetic(rig))
					{
						return;
					}
					if (this.newSwappedCosmetics.Count > 0)
					{
						if (this.AnySwappedCosmeticStillApplied())
						{
							return;
						}
						this.DiscardSwappedCosmetics();
					}
					foreach (string text2 in this.cosmeticIDs)
					{
						CosmeticSwapper.CosmeticState? cosmeticState3 = this.SwapInCosmeticWithReturn(text2, rig, false);
						if (cosmeticState3 != null)
						{
							this.AddNewSwappedCosmetic(cosmeticState3.Value);
						}
					}
					this.ForceDormantOwnedCosmetics(rig);
					return;
				}
				else
				{
					int cosmeticStepIndex = this.CosmeticStepIndex;
					if (cosmeticStepIndex >= this.cosmeticIDs.Count)
					{
						if (this.holdFinalStep && this.isAtFinalCosmeticStep)
						{
							this.MarkFinalCosmeticStep();
						}
						return;
					}
					if (cosmeticStepIndex < 0)
					{
						return;
					}
					string text3 = this.cosmeticIDs[cosmeticStepIndex];
					CosmeticSwapper.CosmeticState? cosmeticState4 = this.SwapInCosmeticWithReturn(text3, rig, true);
					if (cosmeticState4 != null)
					{
						this.AddNewSwappedCosmetic(cosmeticState4.Value);
						if (cosmeticStepIndex == this.cosmeticIDs.Count - 1)
						{
							if (this.holdFinalStep)
							{
								this.MarkFinalCosmeticStep();
							}
							if (this.OnSwappingSequenceCompleted != null)
							{
								this.OnSwappingSequenceCompleted.Invoke(rig);
								return;
							}
						}
						else
						{
							this.UnmarkFinalCosmeticStep();
						}
					}
					return;
				}
			}
		}

		private CosmeticSwapper.CosmeticState? SwapInCosmeticWithReturn(string nameOrId, VRRig rig, bool trackAlreadyWorn = false)
		{
			if (this.controller == null)
			{
				return null;
			}
			CosmeticsController.CosmeticItem cosmeticItem = this.FindItem(nameOrId);
			if (cosmeticItem.isNullItem)
			{
				Debug.LogWarning("Cosmetic not found: " + nameOrId);
				return null;
			}
			bool flag;
			CosmeticsController.CosmeticSlots cosmeticSlot = this.GetCosmeticSlot(cosmeticItem, out flag);
			if (cosmeticSlot == CosmeticsController.CosmeticSlots.Count)
			{
				Debug.LogWarning("Could not determine slot for: " + cosmeticItem.displayName);
				return null;
			}
			CosmeticsController.CosmeticItem cosmeticItem2 = this.controller.currentWornSet.items[(int)cosmeticSlot];
			if (cosmeticItem2.isNullItem || !(cosmeticItem2.itemName == cosmeticItem.itemName))
			{
				this.controller.ApplyCosmeticItemToSet(this.controller.tempUnlockedSet, cosmeticItem, flag, false);
				this.controller.UpdateWornCosmetics(true);
				return new CosmeticSwapper.CosmeticState?(new CosmeticSwapper.CosmeticState
				{
					cosmeticId = nameOrId,
					itemName = cosmeticItem.itemName,
					slot = cosmeticSlot
				});
			}
			if (!trackAlreadyWorn)
			{
				return null;
			}
			return new CosmeticSwapper.CosmeticState?(new CosmeticSwapper.CosmeticState
			{
				cosmeticId = nameOrId,
				itemName = cosmeticItem.itemName,
				slot = cosmeticSlot,
				alreadyWorn = true
			});
		}

		private bool AnySwappedCosmeticStillApplied()
		{
			foreach (CosmeticSwapper.CosmeticState cosmeticState in this.newSwappedCosmetics)
			{
				if (this.controller.tempUnlockedSet.items[(int)cosmeticState.slot].itemName == cosmeticState.itemName)
				{
					return true;
				}
			}
			return false;
		}

		private void DiscardSwappedCosmetics()
		{
			while (this.newSwappedCosmetics.Count > 0)
			{
				CosmeticSwapper.CosmeticState cosmeticState = this.newSwappedCosmetics.Pop();
				if (cosmeticState.claimed)
				{
					CosmeticSwapper.ReleaseClaim(cosmeticState.itemName);
				}
			}
			this.lastCosmeticSwapTime = float.PositiveInfinity;
			this.isAtFinalCosmeticStep = false;
		}

		public void RestoreAllPreviousCosmetics()
		{
			while (this.newSwappedCosmetics.Count > 0)
			{
				CosmeticSwapper.CosmeticState cosmeticState = this.newSwappedCosmetics.Pop();
				this.RestorePreviousCosmetic(cosmeticState);
			}
		}

		private void RestorePreviousCosmetic(CosmeticSwapper.CosmeticState state)
		{
			if (state.alreadyWorn)
			{
				return;
			}
			if (state.claimed ? (!CosmeticSwapper.ReleaseClaim(state.itemName)) : CosmeticSwapper.s_pendingSwapClaims.ContainsKey(state.itemName))
			{
				return;
			}
			if (this.controller == null)
			{
				return;
			}
			CosmeticsController.CosmeticItem cosmeticItem = this.FindItem(state.cosmeticId);
			if (cosmeticItem.isNullItem)
			{
				return;
			}
			this.controller.RemoveCosmeticItemFromSet(this.controller.tempUnlockedSet, cosmeticItem.displayName, false);
			this.controller.UpdateWornCosmetics(true);
		}

		private CosmeticsController.CosmeticItem FindItem(string nameOrId)
		{
			CosmeticsController.CosmeticItem cosmeticItem;
			if (this.controller.allCosmeticsDict.TryGetValue(nameOrId, out cosmeticItem))
			{
				return cosmeticItem;
			}
			string text;
			if (this.controller.allCosmeticsItemIDsfromDisplayNamesDict.TryGetValue(nameOrId, out text))
			{
				return this.controller.GetItemFromDict(text);
			}
			return this.controller.nullItem;
		}

		private CosmeticsController.CosmeticSlots GetCosmeticSlot(CosmeticsController.CosmeticItem item, out bool isLeftHand)
		{
			isLeftHand = false;
			if (!item.isHoldable)
			{
				return CosmeticsController.CategoryToNonTransferrableSlot(item.itemCategory);
			}
			CosmeticsController.CosmeticSet currentWornSet = this.controller.currentWornSet;
			CosmeticsController.CosmeticItem cosmeticItem = currentWornSet.items[7];
			CosmeticsController.CosmeticItem cosmeticItem2 = currentWornSet.items[8];
			if (cosmeticItem.isNullItem || (!cosmeticItem2.isNullItem && item.itemName == cosmeticItem.itemName))
			{
				isLeftHand = true;
			}
			if (!isLeftHand)
			{
				return CosmeticsController.CosmeticSlots.HandRight;
			}
			return CosmeticsController.CosmeticSlots.HandLeft;
		}

		public bool IsSpawned { get; set; }

		public ECosmeticSelectSide CosmeticSelectedSide { get; set; }

		public void OnSpawn(VRRig rig)
		{
			this.isOwnerLocal = rig != null && rig.isLocal;
		}

		public void OnDespawn()
		{
		}

		public bool TickRunning { get; set; }

		public void Tick()
		{
			if (this.newSwappedCosmetics.Count > 0)
			{
				if (this.GetCurrentMode() == CosmeticSwapper.SwapMode.StepByStep)
				{
					if (this.isAtFinalCosmeticStep && this.ShouldHoldFinalStep())
					{
						if (Time.time - this.lastCosmeticSwapTime <= this.stepTimeout)
						{
							return;
						}
						this.isAtFinalCosmeticStep = false;
					}
					if (Time.time - this.lastCosmeticSwapTime > this.stepTimeout)
					{
						this.RestoreAllPreviousCosmetics();
						this.isAtFinalCosmeticStep = false;
						this.lastCosmeticSwapTime = float.PositiveInfinity;
					}
				}
				else if (this.GetCurrentMode() == CosmeticSwapper.SwapMode.AllAtOnce && Time.time - this.lastCosmeticSwapTime > this.stepTimeout)
				{
					this.RestoreAllPreviousCosmetics();
					this.lastCosmeticSwapTime = float.PositiveInfinity;
					this.isAtFinalCosmeticStep = false;
				}
			}
			if (!this.HasPendingRestore && !base.isActiveAndEnabled)
			{
				TickSystem<object>.RemoveTickCallback(this);
			}
		}

		private void AddNewSwappedCosmetic(CosmeticSwapper.CosmeticState state)
		{
			state.claimed = this.swapMode != CosmeticSwapper.SwapMode.Random && !state.alreadyWorn;
			if (state.claimed)
			{
				CosmeticSwapper.AddClaim(state.itemName);
			}
			this.newSwappedCosmetics.Push(state);
			this.lastCosmeticSwapTime = Time.time;
		}

		private void MarkFinalCosmeticStep()
		{
			this.isAtFinalCosmeticStep = true;
			this.lastCosmeticSwapTime = Time.time;
		}

		private void UnmarkFinalCosmeticStep()
		{
			this.isAtFinalCosmeticStep = false;
		}

		[SerializeField]
		private List<string> cosmeticIDs = new List<string>();

		[SerializeField]
		private CosmeticSwapper.SwapMode swapMode = CosmeticSwapper.SwapMode.StepByStep;

		[Tooltip("Optional. When assigned, TriggerSwap sources the cosmetic ID from the cycle controller's active sub-item instead of the cosmeticIDs list. Use SwapMode.Random to call CycleRandom() automatically on each hit before reading the active sub-item.")]
		[SerializeField]
		private SubCosmeticCycleController cycleController;

		[SerializeField]
		private float stepTimeout = 10f;

		[Tooltip("Hold final step as long as the swapper is being called within the timeframe")]
		[SerializeField]
		private bool holdFinalStep = true;

		[SerializeField]
		private UnityEvent<VRRig> OnSwappingSequenceCompleted;

		[SerializeField]
		private List<GameModeType> gameModeExclusion = new List<GameModeType>();

		[Tooltip("Invoked on every client by SwapInCosmeticIfNotSwapped when the target is not already wearing any of this swapper's cosmetics. Hook one-shot hit effects (sound, particles) here so they don't replay while touching someone who is already swapped.")]
		[SerializeField]
		private UnityEvent<VRRig> onSwapAccepted;

		[Tooltip("Like onSwapAccepted, but only for the player wearing this cosmetic (the one doing the swapping). Hook the swapper's own haptics here.")]
		[SerializeField]
		private UnityEvent<VRRig> onSwapAcceptedLocal;

		private bool isOwnerLocal;

		private CosmeticsController controller;

		private Stack<CosmeticSwapper.CosmeticState> newSwappedCosmetics = new Stack<CosmeticSwapper.CosmeticState>();

		private float lastCosmeticSwapTime = float.PositiveInfinity;

		private bool isAtFinalCosmeticStep;

		private static readonly Dictionary<string, int> s_pendingSwapClaims = new Dictionary<string, int>();

		private enum SwapMode
		{
			AllAtOnce,
			StepByStep,
			Random
		}

		private struct CosmeticState
		{
			public string cosmeticId;

			public string itemName;

			public CosmeticsController.CosmeticSlots slot;

			public bool claimed;

			public bool alreadyWorn;
		}
	}
}
