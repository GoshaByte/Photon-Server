using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using GorillaExtensions;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.VirtualStumpCustomMaps
{
	public class CustomMapDonationBooth : MonoBehaviour
	{
		private void Awake()
		{
			this.CacheDefaultLabel(this.smallButton);
			this.CacheDefaultLabel(this.mediumButton);
			this.CacheDefaultLabel(this.largeButton);
		}

		private void CacheDefaultLabel(GorillaPressableButton button)
		{
			if (button.IsNotNull() && button.myTmpText.IsNotNull())
			{
				this.defaultButtonLabels[button] = button.myTmpText.text;
			}
		}

		private void OnEnable()
		{
			this.donationInFlight = false;
			if (this.offersState == CustomMapDonationBooth.OffersState.Loaded && this.cachedOffersModId == CustomMapLoader.LoadedMapModId)
			{
				this.ApplyOfferAvailability();
				return;
			}
			if (this.offersState != CustomMapDonationBooth.OffersState.Loading)
			{
				this.LoadOffers();
			}
		}

		private void OnDisable()
		{
			if (this.retryCoroutine != null)
			{
				base.StopCoroutine(this.retryCoroutine);
				this.retryCoroutine = null;
			}
			if (this.offersState == CustomMapDonationBooth.OffersState.Failed)
			{
				this.storefrontAttempts = 0;
			}
		}

		public void InitializeForCustomMap(bool useCustomMesh)
		{
			if (this.shell.IsNotNull())
			{
				this.shell.SetActive(!useCustomMesh);
			}
		}

		public void DonateSmall()
		{
			this.StartDonation(CustomMapDonationBooth.DonationSize.Small);
		}

		public void DonateMedium()
		{
			this.StartDonation(CustomMapDonationBooth.DonationSize.Medium);
		}

		public void DonateLarge()
		{
			this.StartDonation(CustomMapDonationBooth.DonationSize.Large);
		}

		private string GetOfferName(CustomMapDonationBooth.DonationSize size, long modId)
		{
			string text;
			if (size != CustomMapDonationBooth.DonationSize.Small)
			{
				if (size != CustomMapDonationBooth.DonationSize.Medium)
				{
					text = this.largeOfferSuffix;
				}
				else
				{
					text = this.mediumOfferSuffix;
				}
			}
			else
			{
				text = this.smallOfferSuffix;
			}
			string text2 = text;
			return string.Format("mod.{0}.{1}", modId, text2);
		}

		private GorillaPressableButton GetButton(CustomMapDonationBooth.DonationSize size)
		{
			GorillaPressableButton gorillaPressableButton;
			if (size != CustomMapDonationBooth.DonationSize.Small)
			{
				if (size != CustomMapDonationBooth.DonationSize.Medium)
				{
					gorillaPressableButton = this.largeButton;
				}
				else
				{
					gorillaPressableButton = this.mediumButton;
				}
			}
			else
			{
				gorillaPressableButton = this.smallButton;
			}
			return gorillaPressableButton;
		}

		private bool TryGetAvailableOffer(CustomMapDonationBooth.DonationSize size, out string offerName, out CustomMapDonationBooth.DonationOffer offer)
		{
			offerName = this.GetOfferName(size, this.cachedOffersModId);
			offer = null;
			return this.offersState == CustomMapDonationBooth.OffersState.Loaded && this.cachedOffers != null && this.cachedOffers.TryGetValue(offerName, out offer) && offer.PurchaseAllowed;
		}

		private void SetButtonInteractable(GorillaPressableButton button, bool interactable)
		{
			if (button.IsNull())
			{
				return;
			}
			button.enabled = interactable;
			if (interactable)
			{
				button.SetUnpressedMaterial();
				return;
			}
			if (this.disabledButtonMaterial.IsNotNull())
			{
				button.SetRendererMaterial(this.disabledButtonMaterial);
			}
		}

		private void SetAllButtonsInteractable(bool interactable)
		{
			this.SetButtonInteractable(this.smallButton, interactable);
			this.SetButtonInteractable(this.mediumButton, interactable);
			this.SetButtonInteractable(this.largeButton, interactable);
		}

		private void SetButtonLabel(GorillaPressableButton button, CustomMapDonationBooth.DonationOffer offer)
		{
			if (button.IsNull() || button.myTmpText.IsNull())
			{
				return;
			}
			int num = 0;
			if (offer != null)
			{
				foreach (CustomMapDonationBooth.DonationOfferDebit donationOfferDebit in offer.Debits)
				{
					if (CustomMapDonationBooth.IsGeodeCurrency(donationOfferDebit.InGameId))
					{
						num += donationOfferDebit.Amount;
					}
				}
			}
			if (num > 0)
			{
				button.myTmpText.text = string.Format("{0} {1}", num, "❸");
				return;
			}
			string text;
			if (this.defaultButtonLabels.TryGetValue(button, out text))
			{
				button.myTmpText.text = text;
			}
		}

		private void ResetAllButtonLabels()
		{
			this.SetButtonLabel(this.smallButton, null);
			this.SetButtonLabel(this.mediumButton, null);
			this.SetButtonLabel(this.largeButton, null);
		}

		private void ApplyOfferAvailability()
		{
			int num = 0;
			foreach (object obj in Enum.GetValues(typeof(CustomMapDonationBooth.DonationSize)))
			{
				CustomMapDonationBooth.DonationSize donationSize = (CustomMapDonationBooth.DonationSize)obj;
				string text;
				CustomMapDonationBooth.DonationOffer donationOffer;
				bool flag = this.TryGetAvailableOffer(donationSize, out text, out donationOffer);
				this.SetButtonInteractable(this.GetButton(donationSize), flag);
				this.SetButtonLabel(this.GetButton(donationSize), flag ? donationOffer : null);
				if (flag)
				{
					num++;
				}
				else
				{
					Debug.LogWarning(string.Concat(new string[]
					{
						"[CustomMapDonationBooth] Donation offer \"",
						text,
						"\" is ",
						(donationOffer == null) ? "missing" : "not purchasable",
						", disabling its button"
					}));
				}
			}
			if (num < Enum.GetValues(typeof(CustomMapDonationBooth.DonationSize)).Length && !this.storefrontSummary.IsNullOrEmpty())
			{
				Debug.LogWarning("[CustomMapDonationBooth] " + this.storefrontSummary);
			}
		}

		private void LoadOffers()
		{
			this.SetAllButtonsInteractable(false);
			this.ResetAllButtonLabels();
			long modId = CustomMapLoader.LoadedMapModId;
			if (modId <= 0L)
			{
				this.offersState = CustomMapDonationBooth.OffersState.Loaded;
				this.cachedOffers = null;
				this.cachedOffersModId = modId;
				return;
			}
			this.offersState = CustomMapDonationBooth.OffersState.Loading;
			this.storefrontAttempts++;
			if (!MothershipClientApiUnity.GetStorefront(new string[0], delegate(MothershipGetStorefrontResponse Response)
			{
				if (this.IsNull())
				{
					return;
				}
				this.cachedOffers = new Dictionary<string, CustomMapDonationBooth.DonationOffer>(StringComparer.OrdinalIgnoreCase);
				this.cachedOffersModId = modId;
				string text = string.Format("mod.{0}.", modId);
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append(string.Concat(new string[]
				{
					"Storefront from ",
					MothershipClientApiUnity.MothershipBaseUrl,
					" (title: ",
					MothershipClientApiUnity.TitleId,
					", environment: ",
					MothershipClientApiUnity.EnvironmentId,
					", deployment: ",
					MothershipClientApiUnity.DeploymentId,
					"). Booth only reads the \"vstump\" display and offers named \"",
					text,
					"*\"."
				}));
				foreach (KeyValuePair<string, MothershipBoundOfferDisplay> keyValuePair in Response.Results)
				{
					stringBuilder.Append(string.Concat(new string[]
					{
						"\n  display \"",
						keyValuePair.Key,
						"\" (offer_display_id: ",
						keyValuePair.Value.offer_display_id,
						")"
					}));
					foreach (MothershipNormalizedOffer mothershipNormalizedOffer in keyValuePair.Value.offers)
					{
						stringBuilder.Append(string.Concat(new string[]
						{
							"\n    name: ",
							mothershipNormalizedOffer.OfferName,
							", id: ",
							mothershipNormalizedOffer.OfferId,
							", ",
							string.Format("purchasable: {0}, index: {1}", mothershipNormalizedOffer.PurchaseAllowed, mothershipNormalizedOffer.DisplayIndex)
						}));
					}
				}
				this.storefrontSummary = stringBuilder.ToString();
				foreach (KeyValuePair<string, MothershipBoundOfferDisplay> keyValuePair2 in Response.Results)
				{
					if (keyValuePair2.Key.Equals("vstump", StringComparison.OrdinalIgnoreCase))
					{
						foreach (MothershipNormalizedOffer mothershipNormalizedOffer2 in keyValuePair2.Value.offers)
						{
							bool flag = !mothershipNormalizedOffer2.OfferName.IsNullOrEmpty() && mothershipNormalizedOffer2.OfferName.StartsWith(text, StringComparison.OrdinalIgnoreCase);
							bool flag2 = !mothershipNormalizedOffer2.OfferId.IsNullOrEmpty() && mothershipNormalizedOffer2.OfferId.StartsWith(text, StringComparison.OrdinalIgnoreCase);
							if (flag || flag2)
							{
								CustomMapDonationBooth.DonationOffer donationOffer = new CustomMapDonationBooth.DonationOffer
								{
									OfferId = mothershipNormalizedOffer2.OfferId,
									DisplayId = keyValuePair2.Value.offer_display_id,
									DisplayIndex = mothershipNormalizedOffer2.DisplayIndex,
									PurchaseAllowed = mothershipNormalizedOffer2.PurchaseAllowed,
									DisplayName = mothershipNormalizedOffer2.DisplayName
								};
								foreach (KeyValuePair<string, MothershipEntitlementDeltaSummary> keyValuePair3 in mothershipNormalizedOffer2.PersonalDebits)
								{
									donationOffer.Debits.Add(new CustomMapDonationBooth.DonationOfferDebit
									{
										Name = keyValuePair3.Value.name,
										InGameId = keyValuePair3.Value.in_game_id,
										DisplayName = keyValuePair3.Value.display_name,
										Amount = Mathf.Abs(keyValuePair3.Value.change)
									});
								}
								if (flag)
								{
									this.cachedOffers[mothershipNormalizedOffer2.OfferName] = donationOffer;
								}
								if (flag2)
								{
									this.cachedOffers[mothershipNormalizedOffer2.OfferId] = donationOffer;
								}
							}
						}
					}
				}
				this.offersState = CustomMapDonationBooth.OffersState.Loaded;
				this.storefrontAttempts = 0;
				if (this.isActiveAndEnabled)
				{
					this.ApplyOfferAvailability();
				}
			}, delegate(MothershipError Error, int StatusCode)
			{
				if (this.IsNull())
				{
					return;
				}
				Debug.LogError(string.Concat(new string[]
				{
					"[CustomMapDonationBooth] Failed to fetch storefront: ",
					Error.Name,
					": ",
					Error.Message,
					" ",
					string.Format("{0} Http Status: {1} Trace ID: {2} ", Error.MothershipErrorCode, StatusCode, Error.TraceId),
					"Session ID: ",
					MothershipClientApiUnity.SessionId
				}));
				this.OnLoadOffersFailed();
			}))
			{
				this.OnLoadOffersFailed();
			}
		}

		private void OnLoadOffersFailed()
		{
			this.offersState = CustomMapDonationBooth.OffersState.Failed;
			this.SetAllButtonsInteractable(false);
			this.ResetAllButtonLabels();
			if (this.storefrontAttempts < this.maxStorefrontAttempts && base.isActiveAndEnabled)
			{
				this.retryCoroutine = base.StartCoroutine(this.RetryLoadOffers());
			}
		}

		private IEnumerator RetryLoadOffers()
		{
			yield return new WaitForSeconds(this.storefrontRetrySeconds);
			this.retryCoroutine = null;
			this.LoadOffers();
			yield break;
		}

		private void StartDonation(CustomMapDonationBooth.DonationSize size)
		{
			string text;
			CustomMapDonationBooth.DonationOffer donationOffer;
			if (this.donationInFlight || !this.TryGetAvailableOffer(size, out text, out donationOffer))
			{
				return;
			}
			if (ConsentScreen.IsBusy)
			{
				return;
			}
			this.donationInFlight = true;
			this.FetchBalanceAndConfirm(text, donationOffer);
		}

		private void FetchBalanceAndConfirm(string offerName, CustomMapDonationBooth.DonationOffer offer)
		{
			if (!MothershipClientApiUnity.GetUserInventory(delegate(MothershipGetInventoryResponse Result)
			{
				if (this.IsNull())
				{
					return;
				}
				List<ConsentScreen.ConsentCost> list = new List<ConsentScreen.ConsentCost>(offer.Debits.Count);
				foreach (CustomMapDonationBooth.DonationOfferDebit donationOfferDebit in offer.Debits)
				{
					int num = 0;
					bool flag = false;
					foreach (KeyValuePair<string, MothershipPlayerInventorySummary> keyValuePair in Result.Results)
					{
						foreach (MothershipInventoryItemSummary mothershipInventoryItemSummary in keyValuePair.Value.entitlements)
						{
							if ((!donationOfferDebit.InGameId.IsNullOrEmpty()) ? donationOfferDebit.InGameId.Equals(mothershipInventoryItemSummary.in_game_id, StringComparison.OrdinalIgnoreCase) : (donationOfferDebit.Name == mothershipInventoryItemSummary.name))
							{
								num += mothershipInventoryItemSummary.quantity;
								flag = true;
							}
						}
					}
					list.Add(new ConsentScreen.ConsentCost
					{
						DisplayName = donationOfferDebit.DisplayName,
						Amount = donationOfferDebit.Amount,
						CurrentBalance = num,
						HasBalance = flag
					});
				}
				this.RequestConsent(offerName, offer, list);
			}, delegate(MothershipError Error, int StatusCode)
			{
				if (this.IsNull())
				{
					return;
				}
				Debug.LogError(string.Concat(new string[]
				{
					"[CustomMapDonationBooth] Failed to fetch inventory: ",
					Error.Name,
					": ",
					Error.Message,
					" ",
					string.Format("{0} Http Status: {1} Trace ID: {2} ", Error.MothershipErrorCode, StatusCode, Error.TraceId),
					"Session ID: ",
					MothershipClientApiUnity.SessionId
				}));
				this.FinishDonation();
			}))
			{
				this.FinishDonation();
			}
		}

		private void RequestConsent(string offerName, CustomMapDonationBooth.DonationOffer offer, List<ConsentScreen.ConsentCost> consentCosts)
		{
			if (ConsentScreen.IsBusy)
			{
				this.FinishDonation();
				return;
			}
			ConsentScreen.StartConsentFlow(offer.DisplayName.IsNullOrEmpty() ? "Donation" : offer.DisplayName, consentCosts, delegate(bool Consented, Action<string> AsyncWorkComplete)
			{
				if (!Consented)
				{
					AsyncWorkComplete("");
					this.FinishDonation();
					return;
				}
				if (!MothershipClientApiUnity.PurchaseOffer(offer.DisplayId, offer.OfferId, offer.DisplayIndex, delegate(MothershipPurchaseOfferResponse Response)
				{
					GeodeAtm.InvalidateGeodeBalance();
					AsyncWorkComplete("Thank you for your donation!");
					CustomMapDonationBooth.PostDonationTelemetry(offerName, offer, consentCosts, Response);
					if (this.IsNull())
					{
						return;
					}
					this.FinishDonation();
					UnityEvent unityEvent = this.onDonationComplete;
					if (unityEvent == null)
					{
						return;
					}
					unityEvent.Invoke();
				}, delegate(MothershipError Error, int StatusCode)
				{
					Debug.LogError(string.Concat(new string[]
					{
						"[CustomMapDonationBooth] Donation failed: ",
						Error.Name,
						": ",
						Error.Message,
						" ",
						string.Format("{0} Http Status: {1} Offer: {2} ", Error.MothershipErrorCode, StatusCode, offerName),
						"Trace ID: ",
						Error.TraceId,
						" Session ID: ",
						MothershipClientApiUnity.SessionId
					}));
					AsyncWorkComplete("Donation Failed: " + Error.MothershipErrorCode + ": " + Error.Message);
					if (this.IsNull())
					{
						return;
					}
					this.FinishDonation();
				}))
				{
					AsyncWorkComplete("Donation Failed");
					this.FinishDonation();
				}
			});
		}

		private static bool IsGeodeCurrency(string id)
		{
			return !id.IsNullOrEmpty() && id.Equals("geodes", StringComparison.OrdinalIgnoreCase);
		}

		private static void PostDonationTelemetry(string offerName, CustomMapDonationBooth.DonationOffer offer, List<ConsentScreen.ConsentCost> consentCosts, MothershipPurchaseOfferResponse response)
		{
			try
			{
				int num = 0;
				int num2 = -1;
				for (int i = 0; i < offer.Debits.Count; i++)
				{
					if (CustomMapDonationBooth.IsGeodeCurrency(offer.Debits[i].InGameId))
					{
						num += offer.Debits[i].Amount;
						if (num2 < 0 && i < consentCosts.Count && consentCosts[i].HasBalance)
						{
							num2 = consentCosts[i].CurrentBalance;
						}
					}
				}
				if (num > 0)
				{
					int num3 = -1;
					foreach (KeyValuePair<string, MothershipEntitlementUpdate> keyValuePair in response.Changes)
					{
						if (CustomMapDonationBooth.IsGeodeCurrency(keyValuePair.Value.in_game_id))
						{
							num3 = ((num3 < 0) ? keyValuePair.Value.quantity : (num3 + keyValuePair.Value.quantity));
						}
					}
					GorillaTelemetry.PostGeodeSpendEvent(offerName, "", num, num2, num3);
				}
			}
			catch (Exception ex)
			{
				Debug.LogError(string.Format("[CustomMapDonationBooth] geode_spend failed to post: {0}", ex));
			}
		}

		private void FinishDonation()
		{
			this.donationInFlight = false;
		}

		private const string VStumpOfferDisplayKey = "vstump";

		private const string GeodeCurrencyId = "geodes";

		private const string GeodeGlyph = "❸";

		[Tooltip("The booth's default art. Hidden when the mapper's placeholder has \"Use Custom Mesh\" set, so they can build their own decorations around the buttons.")]
		[SerializeField]
		private GameObject shell;

		[SerializeField]
		private string smallOfferSuffix = "c_don_small";

		[SerializeField]
		private string mediumOfferSuffix = "c_don_medium";

		[SerializeField]
		private string largeOfferSuffix = "c_don_large";

		[SerializeField]
		private GorillaPressableButton smallButton;

		[SerializeField]
		private GorillaPressableButton mediumButton;

		[SerializeField]
		private GorillaPressableButton largeButton;

		[Tooltip("Applied to buttons whose donation offer is unavailable. Leave empty to keep the button's current material.")]
		[SerializeField]
		private Material disabledButtonMaterial;

		[Tooltip("If fetching the storefront fails, wait this long before trying again.")]
		[SerializeField]
		private float storefrontRetrySeconds = 30f;

		[SerializeField]
		private int maxStorefrontAttempts = 3;

		[SerializeField]
		private UnityEvent onDonationComplete;

		private Dictionary<string, CustomMapDonationBooth.DonationOffer> cachedOffers;

		private long cachedOffersModId = -1L;

		private string storefrontSummary;

		private CustomMapDonationBooth.OffersState offersState;

		private int storefrontAttempts;

		private Coroutine retryCoroutine;

		private bool donationInFlight;

		private readonly Dictionary<GorillaPressableButton, string> defaultButtonLabels = new Dictionary<GorillaPressableButton, string>();

		private enum DonationSize
		{
			Small,
			Medium,
			Large
		}

		private enum OffersState
		{
			NotLoaded,
			Loading,
			Loaded,
			Failed
		}

		private class DonationOffer
		{
			public string OfferId;

			public string DisplayId;

			public int DisplayIndex;

			public bool PurchaseAllowed;

			public string DisplayName;

			public List<CustomMapDonationBooth.DonationOfferDebit> Debits = new List<CustomMapDonationBooth.DonationOfferDebit>();
		}

		private struct DonationOfferDebit
		{
			public string Name;

			public string InGameId;

			public string DisplayName;

			public int Amount;
		}
	}
}
