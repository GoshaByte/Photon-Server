using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GorillaNetworking;
using PlayFab;
using PlayFab.ClientModels;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.SmartFormat.PersistentVariables;

namespace GorillaTagScripts.GhostReactor
{
	public class GRKiosk : MonoBehaviour
	{
		private async void Start()
		{
			if (string.IsNullOrEmpty(this.CosmeticNameForPurchase))
			{
				Debug.LogError("No cosmetic set for GRKiosk.");
				Object.Destroy(this);
			}
			else
			{
				while (!Application.isPlaying || CosmeticsController.instance == null || CosmeticsController.instance.allCosmetics == null)
				{
					await Task.Yield();
				}
				if (this._purchaseTextLoc != null)
				{
					this._purchaseTextLocStr = this._purchaseTextLoc.StringReference;
					this._itemNameVar = this._purchaseTextLocStr["item-name"] as StringVariable;
					this._itemCostVar = this._purchaseTextLocStr["item-cost"] as IntVariable;
					this._currencyBalanceVar = this._purchaseTextLocStr["currency-balance"] as IntVariable;
				}
				else
				{
					this._purchaseTextLocStr = new LocalizedString();
					this._itemNameVar = new StringVariable();
					this._itemCostVar = new IntVariable();
					this._currencyBalanceVar = new IntVariable();
				}
				if (this._purchaseParticles != null)
				{
					this._purchaseParticles.Stop();
				}
				CosmeticsController instance = CosmeticsController.instance;
				instance.OnGetCurrency = (Action)Delegate.Combine(instance.OnGetCurrency, new Action(this.OnGetCurrency));
				this.LeftPurchaseButton.onPressed += this.OnLeftPurchaseButtonPressed;
				this.RightPurchaseButton.onPressed += this.OnRightPurchaseButtonPressed;
				this._cosmeticForPurchase = CosmeticsController.instance.FindCosmeticByAnyName(this.CosmeticNameForPurchase);
				this._purchaseState = (this.PlayerOwnsItem() ? GRKiosk.PurchaseState.AlreadyOwned : GRKiosk.PurchaseState.AvailableForPurchase);
				this.ProcessPurchaseItemState(null, null);
			}
		}

		private void ProcessPurchaseItemState(GRKiosk.ButtonSide? button, HashSet<GRKiosk.PurchaseState> recentStates = null)
		{
			if (recentStates == null)
			{
				recentStates = new HashSet<GRKiosk.PurchaseState>();
			}
			recentStates.Add(this._purchaseState);
			switch (this._purchaseState)
			{
			case GRKiosk.PurchaseState.Initialize:
				throw new Exception("ProcessPurchaseItemState called in non-initialized GRKiosk!");
			case GRKiosk.PurchaseState.AlreadyOwned:
				this.ResetButtons();
				break;
			case GRKiosk.PurchaseState.AvailableForPurchase:
				this.SetAvailableForPurchaseDisplays(button);
				break;
			case GRKiosk.PurchaseState.CheckoutPressed:
				this.SetCheckoutConfirmationDisplays(button);
				break;
			case GRKiosk.PurchaseState.CheckoutConfirmation:
				this.ConfirmCheckout(button);
				break;
			}
			if (!recentStates.Contains(this._purchaseState))
			{
				this.ProcessPurchaseItemState(null, recentStates);
			}
			this.FormattedPurchaseText();
		}

		private bool PlayerOwnsItem()
		{
			return CosmeticsController.instance.unlockedCosmetics.Any<CosmeticsController.CosmeticItem>(new Func<CosmeticsController.CosmeticItem, bool>(this.MatchesCosmeticForPurchase));
		}

		private void OnGetCurrency()
		{
			this.ProcessPurchaseItemState(null, null);
		}

		private void ResetButtons()
		{
			this.LeftPurchaseButton.myTmpText.text = "-";
			this.RightPurchaseButton.myTmpText.text = "-";
			this.LeftPurchaseButton.buttonRenderer.material = this.LeftPurchaseButton.pressedMaterial;
			this.RightPurchaseButton.buttonRenderer.material = this.RightPurchaseButton.pressedMaterial;
		}

		private void SetAvailableForPurchaseDisplays(GRKiosk.ButtonSide? button)
		{
			if (this._cosmeticForPurchase.cost <= CosmeticsController.instance.currencyBalance)
			{
				string text;
				LocalisationManager.TryGetKeyForCurrentLocale("MONKE_BLOCKS_PURCHASE_BUTTON_WANT_TO_BUY_CANCEL", out text, "NO!");
				string text2;
				LocalisationManager.TryGetKeyForCurrentLocale("MONKE_BLOCKS_PURCHASE_BUTTON_WANT_TO_BUY_CONFIRM", out text2, "YES!");
				this.LeftPurchaseButton.myTmpText.text = text;
				this.RightPurchaseButton.myTmpText.text = text2;
				this.LeftPurchaseButton.buttonRenderer.material = this.LeftPurchaseButton.unpressedMaterial;
				this.RightPurchaseButton.buttonRenderer.material = this.RightPurchaseButton.unpressedMaterial;
				GRKiosk.ButtonSide? buttonSide = button;
				GRKiosk.ButtonSide buttonSide2 = GRKiosk.ButtonSide.Right;
				if ((buttonSide.GetValueOrDefault() == buttonSide2) & (buttonSide != null))
				{
					this._purchaseState = GRKiosk.PurchaseState.CheckoutPressed;
					return;
				}
			}
			else
			{
				this.LeftPurchaseButton.myTmpText.text = "-";
				this.RightPurchaseButton.myTmpText.text = "-";
				this.LeftPurchaseButton.buttonRenderer.material = this.LeftPurchaseButton.pressedMaterial;
				this.RightPurchaseButton.buttonRenderer.material = this.RightPurchaseButton.pressedMaterial;
				this._purchaseState = GRKiosk.PurchaseState.AvailableForPurchase;
			}
		}

		private void SetCheckoutConfirmationDisplays(GRKiosk.ButtonSide? button)
		{
			string text;
			LocalisationManager.TryGetKeyForCurrentLocale("MONKE_BLOCKS_PURCHASE_BUTTON_CONFIRMATION_CANCEL", out text, "LET ME THINK ABOUT IT");
			string text2;
			LocalisationManager.TryGetKeyForCurrentLocale("MONKE_BLOCKS_PURCHASE_BUTTON_CONFIRMATION_CONFIRM", out text2, "YES! I NEED IT!");
			this.LeftPurchaseButton.myTmpText.text = text2;
			this.RightPurchaseButton.myTmpText.text = text;
			this.LeftPurchaseButton.buttonRenderer.material = this.LeftPurchaseButton.unpressedMaterial;
			this.RightPurchaseButton.buttonRenderer.material = this.RightPurchaseButton.unpressedMaterial;
			this._purchaseState = GRKiosk.PurchaseState.CheckoutConfirmation;
		}

		private void ConfirmCheckout(GRKiosk.ButtonSide? button)
		{
			GRKiosk.ButtonSide? buttonSide = button;
			GRKiosk.ButtonSide buttonSide2 = GRKiosk.ButtonSide.Left;
			if ((buttonSide.GetValueOrDefault() == buttonSide2) & (buttonSide != null))
			{
				this.PurchaseItem();
				return;
			}
			buttonSide = button;
			buttonSide2 = GRKiosk.ButtonSide.Right;
			if ((buttonSide.GetValueOrDefault() == buttonSide2) & (buttonSide != null))
			{
				this._purchaseState = GRKiosk.PurchaseState.AvailableForPurchase;
			}
		}

		private void PurchaseItem()
		{
			PurchaseItemRequest purchaseItemRequest = new PurchaseItemRequest();
			purchaseItemRequest.ItemId = this._cosmeticForPurchase.itemName;
			purchaseItemRequest.Price = this._cosmeticForPurchase.cost;
			purchaseItemRequest.VirtualCurrency = "SR";
			PlayFabClientAPI.PurchaseItem(purchaseItemRequest, delegate(PurchaseItemResult result)
			{
				this._purchaseState = ((result.Items.Count > 0) ? GRKiosk.PurchaseState.AlreadyOwned : GRKiosk.PurchaseState.AvailableForPurchase);
				if (this._purchaseParticles != null)
				{
					this._purchaseParticles.Play();
				}
				GorillaTagger.Instance.offlineVRRig.AddCosmetic(this._cosmeticForPurchase.itemName, 0);
				this.ProcessPurchaseItemState(null, null);
			}, delegate(PlayFabError error)
			{
				Debug.LogError(error.ToString());
			}, null, null);
		}

		private bool MatchesCosmeticForPurchase(CosmeticsController.CosmeticItem item)
		{
			return this.CosmeticNameForPurchase == item.displayName || this.CosmeticNameForPurchase == item.overrideDisplayName || this.CosmeticNameForPurchase == item.itemName;
		}

		private void OnLeftPurchaseButtonPressed(GorillaPressableButton button, bool isLeftHand)
		{
			this.ProcessPurchaseItemState(new GRKiosk.ButtonSide?(GRKiosk.ButtonSide.Left), null);
		}

		private void OnRightPurchaseButtonPressed(GorillaPressableButton button, bool isLeftHand)
		{
			this.ProcessPurchaseItemState(new GRKiosk.ButtonSide?(GRKiosk.ButtonSide.Right), null);
		}

		private void FormattedPurchaseText()
		{
			if (this._itemNameVar == null || this._itemCostVar == null || this._currencyBalanceVar == null)
			{
				Debug.LogError("[LOCALIZATION::GRKIOSK] One of the dynamic variables is NULL and cannot update the [PurchaseText] screen");
				return;
			}
			this._itemNameVar.Value = this._cosmeticForPurchase.displayName.ToUpper();
			this._itemCostVar.Value = this._cosmeticForPurchase.cost;
			this._currencyBalanceVar.Value = CosmeticsController.instance.currencyBalance;
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("ITEM: ").Append(this._cosmeticForPurchase.overrideDisplayName.ToUpper());
			stringBuilder.Append("\nITEM COST: ").Append(this._cosmeticForPurchase.cost);
			stringBuilder.Append("\nYOU HAVE: ").Append(CosmeticsController.instance.currencyBalance);
			StringBuilder stringBuilder2 = stringBuilder.Append("\n");
			string text;
			switch (this._purchaseState)
			{
			case GRKiosk.PurchaseState.AlreadyOwned:
				text = "YOU ALREADY OWN THIS!";
				break;
			case GRKiosk.PurchaseState.AvailableForPurchase:
				text = "PURCHASE?";
				break;
			case GRKiosk.PurchaseState.CheckoutPressed:
				text = "CONFIRM PURCHASE?";
				break;
			case GRKiosk.PurchaseState.CheckoutConfirmation:
				text = "CONFIRMING PURCHASE...";
				break;
			default:
				text = "ERROR";
				break;
			}
			stringBuilder2.Append(text);
			this.PurchaseText.text = stringBuilder.ToString();
		}

		[SerializeField]
		public string CosmeticNameForPurchase;

		[SerializeField]
		public GorillaPressableButton LeftPurchaseButton;

		[SerializeField]
		public GorillaPressableButton RightPurchaseButton;

		[SerializeField]
		public TMP_Text PurchaseText;

		private CosmeticsController.CosmeticItem _cosmeticForPurchase;

		[SerializeField]
		private AudioSource _audioSource;

		[SerializeField]
		private AudioClip _purchaseAudioClip;

		[SerializeField]
		private ParticleSystem _purchaseParticles;

		[SerializeField]
		private LocalizedText _purchaseTextLoc;

		private LocalizedString _purchaseTextLocStr;

		private StringVariable _itemNameVar;

		private IntVariable _itemCostVar;

		private IntVariable _currencyBalanceVar;

		private GRKiosk.PurchaseState _purchaseState;

		private enum PurchaseState
		{
			Initialize,
			AlreadyOwned,
			AvailableForPurchase,
			CheckoutPressed,
			CheckoutConfirmation
		}

		private enum ButtonSide
		{
			Left,
			Right
		}
	}
}
