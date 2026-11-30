using System;
using System.Collections.Generic;
using GorillaTagScripts;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace GorillaNetworking.Store
{
	[Serializable]
	public class StoreBundle : IDisposable
	{
		public string playfabBundleID
		{
			get
			{
				return this._storeBundleDataReference.playfabBundleID;
			}
		}

		public string bundleSKU
		{
			get
			{
				return this._storeBundleDataReference.bundleSKU;
			}
		}

		public Sprite bundleImage
		{
			get
			{
				return this._storeBundleDataReference.bundleImage;
			}
		}

		public NexusCreatorCode nexusCreatorCode
		{
			get
			{
				return this._storeBundleDataReference.creatorCode;
			}
		}

		public string price
		{
			get
			{
				return this._price;
			}
		}

		public string gtfcPrice
		{
			get
			{
				return this._gtfcPrice;
			}
		}

		public bool HasGTFCPrice
		{
			get
			{
				return !string.IsNullOrEmpty(this.gtfcPrice);
			}
		}

		public bool HasPrice
		{
			get
			{
				return !string.IsNullOrEmpty(this.price) && this.price != StoreBundle.defaultPrice;
			}
		}

		public string EffectivePrice
		{
			get
			{
				if (!this.HasGTFCPrice || !SubscriptionManager.IsLocalSubscribed())
				{
					return this._price;
				}
				return this._gtfcPrice;
			}
		}

		public string bundleName
		{
			get
			{
				if (this._bundleName.IsNullOrEmpty())
				{
					int num = CosmeticsController.instance.allCosmetics.FindIndex((CosmeticsController.CosmeticItem x) => this.playfabBundleID == x.itemName);
					if (num > -1)
					{
						if (!CosmeticsController.instance.allCosmetics[num].overrideDisplayName.IsNullOrEmpty())
						{
							this._bundleName = CosmeticsController.instance.allCosmetics[num].overrideDisplayName;
						}
						else
						{
							this._bundleName = CosmeticsController.instance.allCosmetics[num].displayName;
						}
					}
					else
					{
						this._bundleName = "NULL_BUNDLE_NAME";
					}
				}
				return this._bundleName;
			}
		}

		public string bundleDescriptionText
		{
			get
			{
				return this._storeBundleDataReference.bundleDescriptionText;
			}
		}

		public StoreBundleData storeBundleData
		{
			get
			{
				return this._storeBundleDataReference;
			}
		}

		public StoreBundle()
		{
			this.isOwned = false;
			this.bundleStands = new List<BundleStand>();
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Combine(SubscriptionManager.OnLocalSubscriptionData, new Action(this.UpdatePurchaseButtonText));
		}

		public StoreBundle(StoreBundleData data)
		{
			this.isOwned = false;
			this.bundleStands = new List<BundleStand>();
			this._storeBundleDataReference = data;
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Combine(SubscriptionManager.OnLocalSubscriptionData, new Action(this.UpdatePurchaseButtonText));
		}

		public void Dispose()
		{
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Remove(SubscriptionManager.OnLocalSubscriptionData, new Action(this.UpdatePurchaseButtonText));
		}

		public void InitializebundleStands()
		{
			foreach (BundleStand bundleStand in this.bundleStands)
			{
				bundleStand.UpdateDescriptionText(this.bundleDescriptionText);
				bundleStand.InitializeEventListeners();
			}
		}

		public void TryUpdatePrice(uint bundlePrice)
		{
			this.TryUpdatePrice((bundlePrice / 100m).ToString());
		}

		public void TryUpdatePrice(string bundlePrice = null)
		{
			if (!string.IsNullOrEmpty(bundlePrice))
			{
				this._price = StoreBundle.WithCurrencySymbol(bundlePrice);
			}
			this.UpdatePurchaseButtonText();
		}

		public void TryUpdateGtfcPrice(uint bundlePrice)
		{
			this.TryUpdateGtfcPrice((bundlePrice / 100m).ToString());
		}

		public void TryUpdateGtfcPrice(string bundlePrice = null)
		{
			if (!string.IsNullOrEmpty(bundlePrice))
			{
				this._gtfcPrice = StoreBundle.WithCurrencySymbol(bundlePrice);
			}
			this.ToggleGTFCPriceObjects();
			this.UpdatePurchaseButtonText();
		}

		private static string WithCurrencySymbol(string bundlePrice)
		{
			decimal num;
			if (!decimal.TryParse(bundlePrice, out num))
			{
				return bundlePrice;
			}
			return StoreBundle.defaultCurrencySymbol + bundlePrice;
		}

		private void ToggleGTFCPriceObjects()
		{
			bool hasGTFCPrice = this.HasGTFCPrice;
			foreach (BundleStand bundleStand in this.bundleStands)
			{
				if (!(bundleStand == null) && bundleStand.GtfcObjects != null)
				{
					bool flag = hasGTFCPrice && !bundleStand.HidesPrice;
					foreach (GameObject gameObject in bundleStand.GtfcObjects)
					{
						if (gameObject)
						{
							gameObject.SetActive(flag);
						}
					}
				}
			}
		}

		public void UpdatePurchaseButtonText()
		{
			string text;
			string text2;
			if (this.HasGTFCPrice)
			{
				if (SubscriptionManager.IsLocalSubscribed())
				{
					text = string.Format(this.purchaseButtonStringFormat, this.bundleName, this.gtfcPrice);
					text2 = "REG: " + this.price;
				}
				else
				{
					text = string.Format(this.purchaseButtonStringFormat, this.bundleName, this.price);
					text2 = "VIM: " + this.gtfcPrice;
				}
			}
			else
			{
				text = string.Format(this.purchaseButtonStringFormat, this.bundleName, this.EffectivePrice);
				text2 = null;
			}
			foreach (BundleStand bundleStand in this.bundleStands)
			{
				if (!(bundleStand == null))
				{
					if (bundleStand.HidesPrice)
					{
						bundleStand.UpdatePurchaseButtonText(string.Format(this.purchaseButtonStringFormat, this.bundleName, StoreBundle.hiddenPriceText));
					}
					else
					{
						bundleStand.UpdatePurchaseButtonText(text);
						if (bundleStand.GtfcPriceLabel && this.HasGTFCPrice)
						{
							bundleStand.GtfcPriceLabel.SetText(text2);
						}
					}
				}
			}
		}

		public void ValidateBundleData()
		{
			if (this._storeBundleDataReference == null)
			{
				Debug.LogError("StoreBundleData is null");
				foreach (BundleStand bundleStand in this.bundleStands)
				{
					if (bundleStand == null)
					{
						Debug.LogError("BundleStand is null");
					}
					else if (bundleStand._bundleDataReference != null)
					{
						this._storeBundleDataReference = bundleStand._bundleDataReference;
						Debug.LogError("BundleStand StoreBundleData is not equal to StoreBundle StoreBundleData");
					}
				}
			}
			if (this._storeBundleDataReference == null)
			{
				Debug.LogError("StoreBundleData is null");
				return;
			}
			if (this._storeBundleDataReference.playfabBundleID.IsNullOrEmpty())
			{
				Debug.LogError("playfabBundleID is null");
			}
			if (this._storeBundleDataReference.bundleSKU.IsNullOrEmpty())
			{
				Debug.LogError("bundleSKU is null");
			}
			if (this._storeBundleDataReference.bundleImage == null)
			{
				Debug.LogError("bundleImage is null");
			}
			if (this._storeBundleDataReference.bundleDescriptionText.IsNullOrEmpty())
			{
				Debug.LogError("bundleDescriptionText is null");
			}
		}

		private static readonly string defaultPrice = "$--.--";

		private static readonly string defaultCurrencySymbol = "$";

		private static readonly string hiddenPriceText = "GET NOW!";

		[NonSerialized]
		public string purchaseButtonStringFormat = "THE {0}\n{1}";

		[SerializeField]
		public List<BundleStand> bundleStands;

		public bool isOwned;

		private string _price = StoreBundle.defaultPrice;

		private string _gtfcPrice;

		private string _bundleName = "";

		public string purchaseButtonText = "";

		[FormerlySerializedAs("storeBundleDataReference")]
		[SerializeField]
		[ReadOnly]
		private StoreBundleData _storeBundleDataReference;
	}
}
