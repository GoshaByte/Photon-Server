using System;
using Cosmetics;
using UnityEngine;

namespace GorillaNetworking.Store
{
	public class EndCapSpawnPoint : MonoBehaviour
	{
		private bool HasTitleDataGate
		{
			get
			{
				return this.titleDataActivation != null;
			}
		}

		public bool IsEndCapActive
		{
			get
			{
				return !this.HasTitleDataGate || this.titleDataActivation.IsActive;
			}
		}

		public Transform StandParent
		{
			get
			{
				if (!(this.standParent != null))
				{
					return base.transform;
				}
				return this.standParent;
			}
		}

		public bool HidesPurchasePrice
		{
			get
			{
				return this.hidePurchasePrice;
			}
		}

		public CreatorCodeTerminal CreatorCodeTerminal
		{
			get
			{
				return this.creatorCodeTerminal;
			}
		}

		public bool UsesCreatorCodeTerminal
		{
			get
			{
				return this.useCreatorCodeTerminal;
			}
		}

		private void OnEnable()
		{
			if (!this.HasTitleDataGate)
			{
				this.SetCreatorCodeTerminalActive(true);
				return;
			}
			this.titleDataActivation.OnActivationStateChanged += this.OnTitleDataActivationChanged;
			this.ApplyActiveState(this.titleDataActivation.IsActive);
		}

		private void Start()
		{
			if (this.HasTitleDataGate)
			{
				this.UpdateTryOnBundles(this.titleDataActivation.IsActive);
			}
		}

		private void OnDisable()
		{
			if (!this.HasTitleDataGate)
			{
				return;
			}
			this.titleDataActivation.OnActivationStateChanged -= this.OnTitleDataActivationChanged;
		}

		private void OnTitleDataActivationChanged(bool isActive)
		{
			this.ApplyActiveState(isActive);
		}

		private void ApplyActiveState(bool isActive)
		{
			this.SetObjectsActive(isActive);
			this.SetPurchaseButtonsLocked(!isActive);
			this.SetButtonsEnabled(isActive);
			this.SetCreatorCodeTerminalActive(isActive);
			this.UpdateTryOnBundles(isActive);
			this.ApplyTextSwaps(isActive);
		}

		private void UpdateTryOnBundles(bool isActive)
		{
			if (BundleManager.instance == null)
			{
				return;
			}
			BundleStand[] componentsInChildren = base.GetComponentsInChildren<BundleStand>(true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				BundleManager.instance.SetTimedTryOnBundle(componentsInChildren[i]._bundleDataReference, this, isActive, this.addBundlesToTryOnStand);
			}
		}

		private void SetCreatorCodeTerminalActive(bool isActive)
		{
			if (this.creatorCodeTerminal == null)
			{
				return;
			}
			this.creatorCodeTerminal.gameObject.SetActive(isActive && this.useCreatorCodeTerminal);
		}

		private void SetObjectsActive(bool isActive)
		{
			if (this.objectsToDisableWhenInactive == null)
			{
				return;
			}
			for (int i = 0; i < this.objectsToDisableWhenInactive.Length; i++)
			{
				if (this.objectsToDisableWhenInactive[i] != null)
				{
					this.objectsToDisableWhenInactive[i].SetActive(isActive);
				}
			}
		}

		private void SetPurchaseButtonsLocked(bool locked)
		{
			if (this.purchaseButtonsToLockWhenInactive != null)
			{
				for (int i = 0; i < this.purchaseButtonsToLockWhenInactive.Length; i++)
				{
					if (this.purchaseButtonsToLockWhenInactive[i] != null)
					{
						this.purchaseButtonsToLockWhenInactive[i].SetPurchaseLocked(locked);
					}
				}
			}
			if (this.includeChildPurchaseButtons)
			{
				BundlePurchaseButton[] componentsInChildren = base.GetComponentsInChildren<BundlePurchaseButton>(true);
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					componentsInChildren[j].SetPurchaseLocked(locked);
				}
			}
		}

		private void SetButtonsEnabled(bool isEnabled)
		{
			if (this.buttonsToDisableWhenInactive == null)
			{
				return;
			}
			for (int i = 0; i < this.buttonsToDisableWhenInactive.Length; i++)
			{
				GorillaPressableButton gorillaPressableButton = this.buttonsToDisableWhenInactive[i];
				if (!(gorillaPressableButton == null))
				{
					gorillaPressableButton.enabled = isEnabled;
					Collider collider;
					if (gorillaPressableButton.TryGetComponent<Collider>(out collider))
					{
						collider.enabled = isEnabled;
					}
				}
			}
		}

		private void ApplyTextSwaps(bool isActive)
		{
		}

		[Tooltip("Where BundleManager spawns this end cap's bundle stand. Defaults to this transform. On timed end caps, point this at an object under objectsToDisableWhenInactive (e.g. EndCap/Cosmetics) so the stand is hidden with it.")]
		[SerializeField]
		private Transform standParent;

		[Tooltip("Show \"GET NOW!\" instead of the IAP price on this end cap's purchase buttons, and hide the fan club (VIM) price label.")]
		[SerializeField]
		private bool hidePurchasePrice;

		[Tooltip("Optional. When set, this end cap is only live while the TitleDataActivation's title data window is active. Use a TitleDataActivation with no children of its own, since it toggles all of its children.")]
		[SerializeField]
		private TitleDataActivation titleDataActivation;

		[Tooltip("Objects turned off while outside the active date range (i.e. the cosmetic stands).")]
		[SerializeField]
		private GameObject[] objectsToDisableWhenInactive;

		[Tooltip("Bundle purchase buttons locked while outside the active date range.")]
		[SerializeField]
		private BundlePurchaseButton[] purchaseButtonsToLockWhenInactive;

		[Tooltip("Also lock any BundlePurchaseButtons parented under this end cap (e.g. on spawned bundle stands).")]
		[SerializeField]
		private bool includeChildPurchaseButtons = true;

		[Tooltip("Other pressable buttons disabled while outside the active date range.")]
		[SerializeField]
		private GorillaPressableButton[] buttonsToDisableWhenInactive;

		[Tooltip("While inside the active date range, put this end cap's bundles in a free slot on the try on stand. Bundles only sold on timed end caps are always hidden from the try on stand while outside it.")]
		[SerializeField]
		private bool addBundlesToTryOnStand = true;

		[Tooltip("Creator code terminal for this end cap. Auto-filled from children (including inactive) when empty.")]
		[SerializeField]
		private CreatorCodeTerminal creatorCodeTerminal;

		[Tooltip("When off, the creator code terminal is kept disabled, bundle stands here purchase without a creator code, and the missing Creator Code Provider warnings are suppressed for them.")]
		[SerializeField]
		private bool useCreatorCodeTerminal = true;
	}
}
