using System;
using Cosmetics;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GorillaNetworking.Store
{
	public class BundleStand : MonoBehaviour, IBuildValidation
	{
		public string playfabBundleID
		{
			get
			{
				return this._bundleDataReference.playfabBundleID;
			}
		}

		public GtfcPriceLabel GtfcPriceLabel { get; private set; }

		public GameObject[] GtfcObjects { get; private set; }

		private bool RequiresCreatorCodeProvider()
		{
			EndCapSpawnPoint componentInParent = base.GetComponentInParent<EndCapSpawnPoint>(true);
			return componentInParent == null || componentInParent.UsesCreatorCodeTerminal;
		}

		bool IBuildValidation.BuildValidationCheck()
		{
			if (!this.RequiresCreatorCodeProvider())
			{
				return true;
			}
			ICreatorCodeProvider creatorCodeProvider;
			if (this.creatorCodeProvider == null || !this.creatorCodeProvider.TryGetComponent<ICreatorCodeProvider>(out creatorCodeProvider))
			{
				Debug.LogError(base.name + " has no Creator Code Provider. This will break bundle purchasing.");
				return false;
			}
			return true;
		}

		public void Awake()
		{
			this._bundlePurchaseButton.playfabID = this.playfabBundleID;
			if (this._bundleIcon != null && this._bundleDataReference != null && this._bundleDataReference.bundleImage != null)
			{
				this._bundleIcon.sprite = this._bundleDataReference.bundleImage;
			}
			this._bundlePurchaseButton.codeProvider = ((this.RequiresCreatorCodeProvider() && this.creatorCodeProvider != null) ? this.creatorCodeProvider.GetComponent<ICreatorCodeProvider>() : null);
		}

		public void InitializeEventListeners()
		{
			this.AlreadyOwnEvent.AddListener(new UnityAction(this._bundlePurchaseButton.AlreadyOwn));
			this.ErrorHappenedEvent.AddListener(new UnityAction(this._bundlePurchaseButton.ErrorHappened));
		}

		public void NotifyAlreadyOwn()
		{
			this.AlreadyOwnEvent.Invoke();
		}

		public void ErrorHappened()
		{
			this.ErrorHappenedEvent.Invoke();
		}

		public bool HidesPrice
		{
			get
			{
				EndCapSpawnPoint componentInParent = base.GetComponentInParent<EndCapSpawnPoint>(true);
				return componentInParent != null && componentInParent.HidesPurchasePrice;
			}
		}

		public void UpdatePurchaseButtonText(string text)
		{
			if (this._bundlePurchaseButton != null)
			{
				this._bundlePurchaseButton.UpdatePurchaseButtonText(text);
			}
		}

		public void UpdateDescriptionText(string descriptionText)
		{
			if (this._bundleDescriptionText != null)
			{
				this._bundleDescriptionText.text = descriptionText;
			}
		}

		public BundlePurchaseButton _bundlePurchaseButton;

		public StoreBundleData _bundleDataReference;

		[SerializeField]
		private GameObject creatorCodeProvider;

		public GameObject[] EditorOnlyObjects;

		public Text _bundleDescriptionText;

		public Image _bundleIcon;

		public UnityEvent AlreadyOwnEvent;

		public UnityEvent ErrorHappenedEvent;
	}
}
