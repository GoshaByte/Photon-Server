using System;
using GorillaExtensions;
using GorillaTag.CosmeticSystem;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTag.Cosmetics
{
	[AddComponentMenu("GorillaTag/Cosmetics/Synced Switchable Cosmetic Part")]
	public class SyncedSwitchableCosmeticPart : MonoBehaviour, ISpawnable
	{
		public bool IsActivated
		{
			get
			{
				return this.isActivated;
			}
		}

		public bool IsSpawned { get; set; }

		public ECosmeticSelectSide CosmeticSelectedSide { get; set; }

		public void OnSpawn(VRRig rig)
		{
			this.ownerRig = rig;
			this.isLocal = rig != null && rig.isLocal;
			VRRig.WearablePackedStateSlots wearablePackedStateSlots = ((this.CosmeticSelectedSide == ECosmeticSelectSide.Right) ? this.assignedSlotRight : this.assignedSlotLeft);
			int num = (int)wearablePackedStateSlots;
			if (num < 0 || num >= VRRig.WearablePackedStatesBitWriteInfos.Length)
			{
				GTDev.LogError<string>(string.Format("{0}: Slot {1} has no bit layout entry, disabling. ", "SyncedSwitchableCosmeticPart", wearablePackedStateSlots) + "Path: \"" + base.transform.GetPath() + "\"", this, null);
				this.ownerRig = null;
				base.enabled = false;
				return;
			}
			this.bitInfo = VRRig.WearablePackedStatesBitWriteInfos[num];
		}

		public void OnDespawn()
		{
		}

		public void Activate()
		{
			if (!this.CanWrite())
			{
				return;
			}
			this.deactivateAtTime = float.PositiveInfinity;
			this.WriteLocalState(true);
		}

		public void ActivateForSeconds(float seconds)
		{
			if (!this.CanWrite())
			{
				return;
			}
			this.deactivateAtTime = ((seconds > 0f) ? (Time.time + seconds) : float.PositiveInfinity);
			this.WriteLocalState(true);
		}

		public void Deactivate()
		{
			if (!this.CanWrite())
			{
				return;
			}
			this.deactivateAtTime = float.PositiveInfinity;
			this.WriteLocalState(false);
		}

		protected void OnEnable()
		{
			this.deactivateAtTime = float.PositiveInfinity;
			if (this.isActivated != this.startActive)
			{
				this.ApplyState(this.startActive, false);
			}
		}

		protected void OnDisable()
		{
			if (this.isLocal && this.ownerRig != null && this.isActivated != this.startActive)
			{
				this.ownerRig.WearablePackedStates = GTBitOps.WriteBits(this.ownerRig.WearablePackedStates, this.bitInfo, 0);
			}
		}

		protected void LateUpdate()
		{
			if (!this.IsSpawned || this.ownerRig == null)
			{
				return;
			}
			if (this.isLocal)
			{
				if (this.isActivated && Time.time >= this.deactivateAtTime)
				{
					this.deactivateAtTime = float.PositiveInfinity;
					this.WriteLocalState(false);
				}
				return;
			}
			bool flag = GTBitOps.ReadBits(this.ownerRig.WearablePackedStates, this.bitInfo) != 0 != this.startActive;
			if (flag != this.isActivated)
			{
				this.ApplyState(flag, true);
			}
		}

		private bool CanWrite()
		{
			return this.isLocal && this.IsSpawned && this.ownerRig != null && base.isActiveAndEnabled;
		}

		private void WriteLocalState(bool activated)
		{
			bool flag = activated != this.startActive;
			this.ownerRig.WearablePackedStates = GTBitOps.WriteBits(this.ownerRig.WearablePackedStates, this.bitInfo, flag ? 1 : 0);
			if (activated != this.isActivated)
			{
				this.ApplyState(activated, true);
			}
		}

		private void ApplyState(bool activated, bool invokeEvents)
		{
			this.isActivated = activated;
			SyncedSwitchableCosmeticPart.SetPartsActive(this.partsToHide, !activated);
			SyncedSwitchableCosmeticPart.SetPartsActive(this.partsToShow, activated);
			if (!invokeEvents)
			{
				return;
			}
			if (activated)
			{
				UnityEvent unityEvent = this.onActivate;
				if (unityEvent == null)
				{
					return;
				}
				unityEvent.Invoke();
				return;
			}
			else
			{
				UnityEvent unityEvent2 = this.onDeactivate;
				if (unityEvent2 == null)
				{
					return;
				}
				unityEvent2.Invoke();
				return;
			}
		}

		private static void SetPartsActive(GameObject[] parts, bool active)
		{
			if (parts == null)
			{
				return;
			}
			foreach (GameObject gameObject in parts)
			{
				if (gameObject != null)
				{
					gameObject.SetActive(active);
				}
			}
		}

		private const string k_slotTooltip = "Slot of VRRig.WearablePackedStates to sync the active state through. The first bit of the slot is used. Pick a slot no other synced component on a co-wearable cosmetic uses (usually the slot matching this cosmetic's category).";

		private const string k_slotInvalidMsg = "This slot has no entry in VRRig.WearablePackedStatesBitWriteInfos.";

		[Tooltip("Slot of VRRig.WearablePackedStates to sync the active state through. The first bit of the slot is used. Pick a slot no other synced component on a co-wearable cosmetic uses (usually the slot matching this cosmetic's category).\n\nUsed when the cosmetic is equipped on the left side, or on Both sides.")]
		[SerializeField]
		private VRRig.WearablePackedStateSlots assignedSlotLeft = VRRig.WearablePackedStateSlots.Arms_Left;

		[Tooltip("Slot of VRRig.WearablePackedStates to sync the active state through. The first bit of the slot is used. Pick a slot no other synced component on a co-wearable cosmetic uses (usually the slot matching this cosmetic's category).\n\nUsed when the cosmetic is equipped on the right side.")]
		[SerializeField]
		private VRRig.WearablePackedStateSlots assignedSlotRight = VRRig.WearablePackedStateSlots.Arms_Right;

		[Tooltip("GameObjects deactivated while active (and activated while inactive). Deactivating an InteractionPoint's GameObject also disables grabbing from it.")]
		[SerializeField]
		private GameObject[] partsToHide = new GameObject[0];

		[Tooltip("GameObjects activated while active (and deactivated while inactive).")]
		[SerializeField]
		private GameObject[] partsToShow = new GameObject[0];

		[Tooltip("Whether this starts out active. The synced bit stores \"different from the starting state\", so a cleared bit (the default for every player) always means this starting state.")]
		[SerializeField]
		private bool startActive;

		[SerializeField]
		private UnityEvent onActivate;

		[SerializeField]
		private UnityEvent onDeactivate;

		private VRRig ownerRig;

		private bool isLocal;

		private GTBitOps.BitWriteInfo bitInfo;

		private bool isActivated;

		private float deactivateAtTime = float.PositiveInfinity;
	}
}
