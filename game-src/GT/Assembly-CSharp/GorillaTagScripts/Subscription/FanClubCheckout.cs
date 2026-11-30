using System;
using Steamworks;
using UnityEngine;

namespace GorillaTagScripts.Subscription
{
	public static class FanClubCheckout
	{
		public static bool InProgress { get; private set; }

		[RuntimeInitializeOnLoadMethod]
		private static void Init()
		{
			FanClubCheckout.InProgress = false;
			FanClubCheckout.onComplete = null;
			FanClubCheckout.steamAuthorizationCallback = null;
			FanClubCheckout.steamOrderId = null;
		}

		public static bool CanStart
		{
			get
			{
				return !FanClubCheckout.InProgress;
			}
		}

		public static bool Start(SubscriptionManager.SubscriptionTerm term, Action<FanClubCheckout.Result> complete)
		{
			if (!FanClubCheckout.CanStart)
			{
				return false;
			}
			FanClubCheckout.InProgress = true;
			FanClubCheckout.onComplete = complete;
			string text;
			int num;
			int num2;
			FanClubCheckout.GetSteamTerm(term, out text, out num, out num2);
			if (!SteamManager.Initialized)
			{
				Debug.LogError("FanClubCheckout :: Steam isn't initialized, so the purchase can't start");
				FanClubCheckout.Finish(FanClubCheckout.Result.Failure);
				return true;
			}
			if (FanClubCheckout.steamAuthorizationCallback == null)
			{
				FanClubCheckout.steamAuthorizationCallback = Callback<MicroTxnAuthorizationResponse_t>.Create(new Callback<MicroTxnAuthorizationResponse_t>.DispatchDelegate(FanClubCheckout.OnSteamAuthorization));
			}
			FanClubCheckout.steamOrderId = null;
			SubscriptionKiosk.ProcessingSubscriptionPurchase = true;
			Debug.Log(string.Format("FanClubCheckout :: Starting Steam subscription purchase ({0})", term));
			MothershipClientApiUnity.InitSteamSubscriptionTransaction("40494", text, num, num2, delegate(InitSteamSubscriptionPurchaseResponse response)
			{
				FanClubCheckout.steamOrderId = response.SteamOrderId;
			}, delegate(MothershipError error, int status)
			{
				Debug.LogError("FanClubCheckout :: Could not start the Steam purchase. Trace ID " + error.TraceId + ", Error Code: " + error.MothershipErrorCode);
				FanClubCheckout.Finish(FanClubCheckout.Result.Failure);
			});
			return true;
		}

		private static void GetSteamTerm(SubscriptionManager.SubscriptionTerm term, out string frequencyUnit, out int frequency, out int priceInUSDCents)
		{
			switch (term)
			{
			case SubscriptionManager.SubscriptionTerm.QUARTERLY:
				frequencyUnit = "Month";
				frequency = 3;
				priceInUSDCents = 2699;
				return;
			case SubscriptionManager.SubscriptionTerm.SEMIANNUAL:
				frequencyUnit = "Month";
				frequency = 6;
				priceInUSDCents = 4999;
				return;
			case SubscriptionManager.SubscriptionTerm.ANNUAL:
				frequencyUnit = "Year";
				frequency = 1;
				priceInUSDCents = 9499;
				return;
			default:
				frequencyUnit = "Month";
				frequency = 1;
				priceInUSDCents = 999;
				return;
			}
		}

		private static void OnSteamAuthorization(MicroTxnAuthorizationResponse_t response)
		{
			if (!FanClubCheckout.InProgress || string.IsNullOrEmpty(FanClubCheckout.steamOrderId))
			{
				return;
			}
			if (response.m_bAuthorized == 0)
			{
				Debug.Log("FanClubCheckout :: The player didn't authorize the Steam purchase");
				FanClubCheckout.Finish(FanClubCheckout.Result.Cancel);
				return;
			}
			MothershipClientApiUnity.FinalizeSteamSubscriptionTransaction(FanClubCheckout.steamOrderId, delegate(FinalizeSteamSubscriptionPurchaseResponse _)
			{
				FanClubCheckout.Finish(FanClubCheckout.Result.Success);
				SubscriptionManager.InitializePersonalSubscriptionData();
			}, delegate(MothershipError error, int status)
			{
				Debug.LogError("FanClubCheckout :: Could not finalize the Steam purchase. Trace ID " + error.TraceId + ", Error Code: " + error.MothershipErrorCode);
				FanClubCheckout.Finish(FanClubCheckout.Result.Failure);
			});
		}

		private static void Finish(FanClubCheckout.Result result)
		{
			FanClubCheckout.InProgress = false;
			SubscriptionKiosk.ProcessingSubscriptionPurchase = false;
			FanClubCheckout.steamOrderId = null;
			Action<FanClubCheckout.Result> action = FanClubCheckout.onComplete;
			FanClubCheckout.onComplete = null;
			if (action == null)
			{
				return;
			}
			action(result);
		}

		private static Action<FanClubCheckout.Result> onComplete;

		private static Callback<MicroTxnAuthorizationResponse_t> steamAuthorizationCallback;

		private static string steamOrderId;

		public enum Result
		{
			Success,
			Cancel,
			Failure
		}
	}
}
