using System;
using System.Collections.Generic;
using Oculus.Platform;
using Oculus.Platform.Models;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Cosmetics/Geode Atm")]
public class GeodeAtm : MonoBehaviour
{
	private string GetMetaSku(GeodeAtm.GeodePurchaseSize size)
	{
		string text = "";
		switch (size)
		{
		default:
			return text;
		}
	}

	public static void InvalidateGeodeBalance()
	{
		GeodeAtm.fetchedGeodes = false;
	}

	private static string GetLocalizedText(string key, string fallback)
	{
		string text;
		if (!LocalisationManager.TryGetKeyForCurrentLocale(key, out text, fallback))
		{
			Debug.LogError("[LOCALIZATION::GEODE_ATM] Failed to get key for Geode ATM localization [" + key + "]");
		}
		return text;
	}

	private void UpdateStatusText(string text)
	{
		string text2;
		if (GeodeAtm.fetchedGeodes)
		{
			text2 = GeodeAtm.GetLocalizedText("GEODE_ATM_BALANCE", "Current Geodes Balance: {balance}").Replace("{balance}", GeodeAtm.geodes.ToString());
		}
		else
		{
			text2 = GeodeAtm.GetLocalizedText("GEODE_ATM_BALANCE_LOADING", "Loading Geodes Balance...");
		}
		text2 = text2 + "\n" + text;
		foreach (TextMeshPro textMeshPro in this.StatusTexts)
		{
			textMeshPro.text = text2;
		}
	}

	private void ProcessSteamCallback(MicroTxnAuthorizationResponse_t callBackResponse)
	{
		if (callBackResponse.m_bAuthorized == 0)
		{
			Debug.Log("The user did not authorize the steam geodes purchase.");
			this.UpdateStatusText(GeodeAtm.GetLocalizedText("GEODE_ATM_PURCHASE_CANCELLED", "The purchase could not continue because it was cancelled. Please try again."));
			this.purchaseInFlight = false;
			GeodeAtm.fetchedGeodes = false;
			return;
		}
		if (this.steamOrderId.IsNullOrEmpty())
		{
			this.steamOrderId = callBackResponse.m_ulOrderID.ToString();
		}
		MothershipClientApiUnity.FinalizeSteamPurchase(callBackResponse.m_ulOrderID.ToString(), delegate(FinalizeSteamPurchaseResponse Response)
		{
			GeodeAtm.ProcessingGeodePurchase = false;
			GeodeAtm.fetchedGeodes = false;
			this.purchaseInFlight = false;
			this.RefreshGeodeBalance();
			if (this.OnGeodePurchaseComplete != null)
			{
				this.OnGeodePurchaseComplete.Invoke();
			}
		}, delegate(MothershipError Error, int Status)
		{
			GeodeAtm.ProcessingGeodePurchase = false;
			GeodeAtm.fetchedGeodes = false;
			this.purchaseInFlight = false;
			Debug.LogError("Geodes ATM could not finalzie STEAM iap. Trace ID: " + Error.TraceId + ", Error Code: " + Error.MothershipErrorCode);
			this.UpdateStatusText(GeodeAtm.GetLocalizedText("GEODE_ATM_PURCHASE_FINALIZE_ERROR", "An unexpected error occurred while finalizing this purchase. Trace ID: {traceId}, Error Code: {errorCode}, Session ID: {sessionId} Refreshing current Geodes Balance...").Replace("{traceId}", Error.TraceId ?? "").Replace("{errorCode}", Error.MothershipErrorCode ?? "")
				.Replace("{sessionId}", MothershipClientApiUnity.SessionId ?? ""));
			this.RefreshGeodeBalance();
		});
	}

	private void OnMetaPurchaseComplete(Message<Purchase> msg)
	{
		this.purchaseInFlight = false;
		if (msg.IsError)
		{
			Error error = msg.GetError();
			Debug.Log(string.Format("Meta Geodes Failure: Error Code: {0}, HTTP Code: {1}, Message: {2}", (error != null) ? new int?(error.Code) : null, (error != null) ? new int?(error.HttpCode) : null, (error != null) ? error.Message : null));
			GeodeAtm.fetchedGeodes = false;
			this.UpdateStatusText(GeodeAtm.GetLocalizedText("GEODE_ATM_PURCHASE_META_ERROR", "This purchase could not continue because something went wrong processing the transaction with Meta. Was the transaction cancelled? Please try again."));
			this.RefreshGeodeBalance();
			return;
		}
		MothershipClientApiUnity.RefreshMetaIAP(delegate(MothershipRefreshIAPResponse Result)
		{
			GeodeAtm.fetchedGeodes = false;
			this.RefreshGeodeBalance();
			if (this.OnGeodePurchaseComplete != null)
			{
				this.OnGeodePurchaseComplete.Invoke();
			}
		}, delegate(MothershipError Error, int StatusCode)
		{
			GeodeAtm.fetchedGeodes = false;
			this.RefreshGeodeBalance();
			Debug.Log(string.Concat(new string[]
			{
				"Something went wrong refreshing meta iap with Mothership ",
				Error.Message,
				" ",
				Error.MothershipErrorCode,
				" Trace ID: ",
				Error.TraceId,
				" Session ID: ",
				MothershipClientApiUnity.SessionId
			}));
		});
	}

	private void StartPurchase(GeodeAtm.GeodePurchaseSize size)
	{
		if (SteamManager.Initialized && this._steamMicroTransactionAuthorizationResponse == null)
		{
			this._steamMicroTransactionAuthorizationResponse = Callback<MicroTxnAuthorizationResponse_t>.Create(new Callback<MicroTxnAuthorizationResponse_t>.DispatchDelegate(this.ProcessSteamCallback));
		}
		Debug.Log("Starting Steam Geodes Purchase");
		this.UpdateStatusText(GeodeAtm.GetLocalizedText("GEODE_ATM_PURCHASE_IN_PROGRESS", "Geodes Purchase in Progress"));
		GeodeAtm.ProcessingGeodePurchase = true;
		string text = "";
		int num = -1;
		string mothershipGeodeOfferDisplayIdLive = this.MothershipGeodeOfferDisplayIdLive;
		switch (size)
		{
		case GeodeAtm.GeodePurchaseSize.SMALL:
			text = this.MothershipSteamSmallGeodeOfferIdLive;
			num = this.MothershipSmallSteamGeodeOfferDisplayIndexLive;
			break;
		case GeodeAtm.GeodePurchaseSize.MEDIUM:
			text = this.MothershipSteamMediumGeodeOfferIdLive;
			num = this.MothershipMediumSteamGeodeOfferDisplayIndexLive;
			break;
		case GeodeAtm.GeodePurchaseSize.LARGE:
			text = this.MothershipSteamLargeGeodeOfferIdDev;
			num = this.MothershipLargeSteamGeodeOfferDisplayIndexLive;
			break;
		}
		MothershipClientApiUnity.InitSteamPurchase(mothershipGeodeOfferDisplayIdLive, text, num, delegate(InitSteamPurchaseResponse Response)
		{
			this.steamOrderId = Response.SteamOrderId;
		}, delegate(MothershipError Error, int StatusCode)
		{
			this.UpdateStatusText(GeodeAtm.GetLocalizedText("GEODE_ATM_PURCHASE_ERROR", "Something went wrong trying to purchase Geodes: {errorCode} Trace ID: {traceId} Session ID: {sessionId}").Replace("{errorCode}", Error.MothershipErrorCode ?? "").Replace("{traceId}", Error.TraceId ?? "")
				.Replace("{sessionId}", MothershipClientApiUnity.SessionId ?? ""));
			Debug.Log(string.Concat(new string[]
			{
				"Something went wrong trying to purchase Geodes on Stea, ",
				Error.Message,
				" ",
				Error.MothershipErrorCode,
				" Trace ID: ",
				Error.TraceId,
				" Session ID: ",
				MothershipClientApiUnity.SessionId
			}));
		});
	}

	public void SmallPurchase()
	{
		if (!this.purchaseInFlight)
		{
			this.purchaseInFlight = true;
			this.StartPurchase(GeodeAtm.GeodePurchaseSize.SMALL);
		}
	}

	public void MediumPurchase()
	{
		if (!this.purchaseInFlight)
		{
			this.purchaseInFlight = true;
			this.StartPurchase(GeodeAtm.GeodePurchaseSize.MEDIUM);
		}
	}

	public void LargePurchase()
	{
		if (!this.purchaseInFlight)
		{
			this.purchaseInFlight = true;
			this.StartPurchase(GeodeAtm.GeodePurchaseSize.LARGE);
		}
	}

	public void RefreshGeodeBalance()
	{
		if (GeodeAtm.fetchedGeodes)
		{
			this.UpdateStatusText("");
			return;
		}
		MothershipClientApiUnity.GetUserInventory(delegate(MothershipGetInventoryResponse Result)
		{
			GeodeAtm.geodes = 0;
			GeodeAtm.fetchedGeodes = true;
			foreach (KeyValuePair<string, MothershipPlayerInventorySummary> keyValuePair in Result.Results)
			{
				foreach (MothershipInventoryItemSummary mothershipInventoryItemSummary in keyValuePair.Value.entitlements)
				{
					if (mothershipInventoryItemSummary.in_game_id.Equals("geodes", StringComparison.OrdinalIgnoreCase))
					{
						GeodeAtm.geodes += mothershipInventoryItemSummary.quantity;
					}
				}
			}
			this.UpdateStatusText("");
		}, delegate(MothershipError Error, int StatusCode)
		{
			GeodeAtm.fetchedGeodes = false;
			this.UpdateStatusText(GeodeAtm.GetLocalizedText("GEODE_ATM_BALANCE_ERROR", "Something went wrong getting current Geodes balance: {errorCode} Trace ID: {traceId} Session ID: {sessionId}").Replace("{errorCode}", Error.MothershipErrorCode ?? "").Replace("{traceId}", Error.TraceId ?? "")
				.Replace("{sessionId}", MothershipClientApiUnity.SessionId ?? ""));
			Debug.Log(string.Concat(new string[]
			{
				"Something went wrong refreshing inventory for geodes ",
				Error.Message,
				" ",
				Error.MothershipErrorCode,
				" Trace ID: ",
				Error.TraceId,
				" Session ID: ",
				MothershipClientApiUnity.SessionId
			}));
		});
	}

	private const string GEODE_ATM_PREFIX = "GEODE_ATM_";

	private const string BALANCE_KEY = "GEODE_ATM_BALANCE";

	private const string BALANCE_LOADING_KEY = "GEODE_ATM_BALANCE_LOADING";

	private const string BALANCE_ERROR_KEY = "GEODE_ATM_BALANCE_ERROR";

	private const string PURCHASE_IN_PROGRESS_KEY = "GEODE_ATM_PURCHASE_IN_PROGRESS";

	private const string PURCHASE_CANCELLED_KEY = "GEODE_ATM_PURCHASE_CANCELLED";

	private const string PURCHASE_ERROR_KEY = "GEODE_ATM_PURCHASE_ERROR";

	private const string PURCHASE_FINALIZE_ERROR_KEY = "GEODE_ATM_PURCHASE_FINALIZE_ERROR";

	private const string PURCHASE_META_ERROR_KEY = "GEODE_ATM_PURCHASE_META_ERROR";

	public static bool ProcessingGeodePurchase;

	[SerializeField]
	private UnityEvent OnGeodePurchaseComplete;

	[SerializeField]
	private List<TextMeshPro> StatusTexts;

	[Header("Global Storefront Info")]
	[SerializeField]
	private string MothershipGeodeOfferDisplayIdLive;

	[SerializeField]
	private string MothershipGeodeOfferDisplayIdDev;

	[Header("Small Geode Offer")]
	[SerializeField]
	private string QuestSmallSku;

	[SerializeField]
	private string RiftSmallSku;

	[SerializeField]
	private string MothershipSteamSmallGeodeOfferIdLive;

	[SerializeField]
	private string MothershipSteamSmallGeodeOfferIdDev;

	[SerializeField]
	private int MothershipSmallSteamGeodeOfferDisplayIndexLive;

	[SerializeField]
	private int MothershipSmallSteamGeodeOfferDisplayIndexDev;

	[Header("Medium Geode Offer")]
	[SerializeField]
	private string QuestMediumSku;

	[SerializeField]
	private string RiftMediumSku;

	[SerializeField]
	private string MothershipSteamMediumGeodeOfferIdLive;

	[SerializeField]
	private string MothershipSteamMediumGeodeOfferIdDev;

	[SerializeField]
	private int MothershipMediumSteamGeodeOfferDisplayIndexLive;

	[SerializeField]
	private int MothershipMediumSteamGeodeOfferDisplayIndexDev;

	[Header("Large Geode Offer")]
	[SerializeField]
	private string QuestLargeSku;

	[SerializeField]
	private string RiftLargeSku;

	[SerializeField]
	private string MothershipSteamLargeGeodeOfferIdLive;

	[SerializeField]
	private string MothershipSteamLargeGeodeOfferIdDev;

	[SerializeField]
	private int MothershipLargeSteamGeodeOfferDisplayIndexLive;

	[SerializeField]
	private int MothershipLargeSteamGeodeOfferDisplayIndexDev;

	private static bool fetchedGeodes;

	private static int geodes;

	private string steamOrderId = "";

	private Callback<MicroTxnAuthorizationResponse_t> _steamMicroTransactionAuthorizationResponse;

	private bool purchaseInFlight;

	private enum GeodePurchaseSize
	{
		SMALL,
		MEDIUM,
		LARGE
	}
}
