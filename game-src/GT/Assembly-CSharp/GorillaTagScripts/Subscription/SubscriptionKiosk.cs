using System;
using System.Collections.Generic;
using GorillaNetworking;
using TMPro;
using UnityEngine;
using UnityEngine.Video;

namespace GorillaTagScripts.Subscription
{
	public class SubscriptionKiosk : MonoBehaviour, ITouchScreenStation, IGorillaSliceableSimple
	{
		public static bool ProcessingSubscriptionPurchase { get; set; }

		public SIScreenRegion ScreenRegion { get; }

		private void Awake()
		{
			this.toggleButtonContainers = new List<SITouchscreenButtonContainer>(base.GetComponentsInChildren<SITouchscreenButtonContainer>(true));
			for (int i = this.toggleButtonContainers.Count - 1; i >= 0; i--)
			{
				if (this.toggleButtonContainers[i].button.buttonMode != SITouchscreenButton.ButtonMode.Toggle)
				{
					this.toggleButtonContainers.RemoveAt(i);
				}
			}
			this.screensByState = new Dictionary<SubscriptionKiosk.ScreenState, GameObject>();
			this.screensByState.Add(SubscriptionKiosk.ScreenState.SafeAccount, this.safeAccountScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.WaitingForScan, this.waitingForScanScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.Scanning, this.scanningScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.SubscriptionStatusUnknown, this.subStatusUnknownScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.MainMenuSubscribed, this.mainMenuSubscribedScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.MainMenuUnsubscribed, this.mainMenuUnsubscribedScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.SubscriptionData, this.subDataScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.PurchaseSubscription, this.purchaseSubScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.SubscriptionPurchaseInProgress, this.purchaseProgressScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.SubscriptionPurchaseResult, this.purchaseResultScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.FeatureToggles, this.featureTogglesScreen);
			this.screensByState.Add(SubscriptionKiosk.ScreenState.SubscriptionSteamWarning, this.steamComingSoon);
		}

		private void OnEnable()
		{
			if (PlayFabAuthenticator.instance.GetSafety())
			{
				this.UpdateState(SubscriptionKiosk.ScreenState.SafeAccount);
				Object.Destroy(this);
				return;
			}
			this.UpdateState(SubscriptionKiosk.ScreenState.WaitingForScan);
			this.subsVideoPlayer.clip = this.defaultVideoClip;
			GorillaSlicerSimpleManager.RegisterSliceable(this);
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Combine(SubscriptionManager.OnLocalSubscriptionData, new Action(this.LocalSubscriptionDataUpdated));
		}

		private void OnDisable()
		{
			GorillaSlicerSimpleManager.UnregisterSliceable(this);
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Remove(SubscriptionManager.OnLocalSubscriptionData, new Action(this.LocalSubscriptionDataUpdated));
		}

		public void HandScanAborted()
		{
			if (this.currentState == SubscriptionKiosk.ScreenState.Scanning)
			{
				this.UpdateState(SubscriptionKiosk.ScreenState.WaitingForScan);
			}
		}

		public void KioskAbandoned()
		{
			this.UpdateState(SubscriptionKiosk.ScreenState.WaitingForScan);
		}

		public void HandScanStarted()
		{
			if (this.currentState == SubscriptionKiosk.ScreenState.WaitingForScan)
			{
				this.UpdateState(SubscriptionKiosk.ScreenState.Scanning);
			}
		}

		public void HandScanned()
		{
			if (PlayFabAuthenticator.instance.GetSafety())
			{
				return;
			}
			SubscriptionManager.SubscriptionStatus subscriptionStatus = SubscriptionManager.LocalSubscriptionStatus();
			if (subscriptionStatus == SubscriptionManager.SubscriptionStatus.Active)
			{
				this.UpdateState(SubscriptionKiosk.ScreenState.MainMenuSubscribed);
				return;
			}
			if (subscriptionStatus == SubscriptionManager.SubscriptionStatus.Inactive)
			{
				this.UpdateState(SubscriptionKiosk.ScreenState.MainMenuUnsubscribed);
				return;
			}
			this.UpdateState(SubscriptionKiosk.ScreenState.SubscriptionStatusUnknown);
		}

		private void UpdateState(SubscriptionKiosk.ScreenState newState)
		{
			this.lastState = this.currentState;
			this.currentState = newState;
			if (this.lastState == this.currentState)
			{
				return;
			}
			this.ActivateScreen(this.currentState);
			switch (this.currentState)
			{
			case SubscriptionKiosk.ScreenState.WaitingForScan:
			case SubscriptionKiosk.ScreenState.Scanning:
			case SubscriptionKiosk.ScreenState.SubscriptionStatusUnknown:
			case SubscriptionKiosk.ScreenState.PurchaseSubscription:
			case SubscriptionKiosk.ScreenState.SubscriptionPurchaseInProgress:
			case SubscriptionKiosk.ScreenState.SubscriptionPurchaseResult:
				break;
			case SubscriptionKiosk.ScreenState.MainMenuSubscribed:
				this.UpdateSubscribedMenu();
				return;
			case SubscriptionKiosk.ScreenState.MainMenuUnsubscribed:
				this.UpdateUnsubscribedMenu();
				return;
			case SubscriptionKiosk.ScreenState.SubscriptionData:
				this.UpdateSubscriptionData();
				return;
			case SubscriptionKiosk.ScreenState.FeatureToggles:
			{
				FeatureTogglesScreen component = this.screensByState[SubscriptionKiosk.ScreenState.FeatureToggles].GetComponent<FeatureTogglesScreen>();
				if (component != null)
				{
					component.enabled = true;
					component.MarkDirty();
				}
				break;
			}
			default:
				return;
			}
		}

		private void ActivateScreen(SubscriptionKiosk.ScreenState activeScreen)
		{
			foreach (KeyValuePair<SubscriptionKiosk.ScreenState, GameObject> keyValuePair in this.screensByState)
			{
				keyValuePair.Value.SetActive(keyValuePair.Key == activeScreen);
			}
		}

		public void AddButton(SITouchscreenButton button, bool isPopupButton = false)
		{
		}

		public void TouchscreenButtonPressed(SITouchscreenButton.SITouchscreenButtonType buttonType, int data, int actorNr)
		{
			if (actorNr != NetworkSystem.Instance.LocalPlayer.ActorNumber)
			{
				return;
			}
			switch (this.currentState)
			{
			case SubscriptionKiosk.ScreenState.MainMenuSubscribed:
				if (buttonType == SITouchscreenButton.SITouchscreenButtonType.Help)
				{
					this.UpdateState(SubscriptionKiosk.ScreenState.SubscriptionData);
					return;
				}
				if (buttonType != SITouchscreenButton.SITouchscreenButtonType.PageSelect)
				{
					return;
				}
				this.UpdateState(SubscriptionKiosk.ScreenState.FeatureToggles);
				return;
			case SubscriptionKiosk.ScreenState.MainMenuUnsubscribed:
				if (buttonType == SITouchscreenButton.SITouchscreenButtonType.Subscribe)
				{
					this.UpdateState(SubscriptionKiosk.ScreenState.SubscriptionSteamWarning);
					this.subsVideoPlayer.clip = this.steamSubsVideoClip;
					this.subsVideoObservable.ObservableBehaviorRule = this.steamObservableRule;
					return;
				}
				break;
			case SubscriptionKiosk.ScreenState.SubscriptionData:
				if (buttonType != SITouchscreenButton.SITouchscreenButtonType.Cancel)
				{
					if (buttonType == SITouchscreenButton.SITouchscreenButtonType.Back)
					{
						this.HandScanned();
						return;
					}
					if (buttonType == SITouchscreenButton.SITouchscreenButtonType.Subscribe)
					{
						this.UpdateState(SubscriptionKiosk.ScreenState.PurchaseSubscription);
						return;
					}
				}
				break;
			case SubscriptionKiosk.ScreenState.PurchaseSubscription:
				if (buttonType == SITouchscreenButton.SITouchscreenButtonType.Subscribe)
				{
					this.PurchaseSubscription((SubscriptionManager.SubscriptionTerm)data);
				}
				else if (buttonType == SITouchscreenButton.SITouchscreenButtonType.Back)
				{
					this.HandScanned();
				}
				this.subsVideoPlayer.clip = this.defaultVideoClip;
				this.subsVideoObservable.ObservableBehaviorRule = this.defaultObservableRule;
				return;
			case SubscriptionKiosk.ScreenState.SubscriptionPurchaseInProgress:
			case SubscriptionKiosk.ScreenState.FeatureToggles:
				break;
			case SubscriptionKiosk.ScreenState.SubscriptionPurchaseResult:
				if (buttonType == SITouchscreenButton.SITouchscreenButtonType.Confirm)
				{
					this.HandScanned();
				}
				break;
			case SubscriptionKiosk.ScreenState.SubscriptionSteamWarning:
				if (buttonType == SITouchscreenButton.SITouchscreenButtonType.Subscribe)
				{
					this.UpdateState(SubscriptionKiosk.ScreenState.PurchaseSubscription);
					return;
				}
				break;
			default:
				return;
			}
		}

		public void TouchscreenToggleButtonPressed(SITouchscreenButton.SITouchscreenButtonType buttonType, int data, int actorNr, bool isToggledOn)
		{
			int actorNumber = NetworkSystem.Instance.LocalPlayer.ActorNumber;
		}

		public void OnToggleFeaturesExitButtonPressed(SITouchscreenButton.SITouchscreenButtonType buttonType, int data, int actorNr)
		{
			if (actorNr != NetworkSystem.Instance.LocalPlayer.ActorNumber)
			{
				return;
			}
			this.UpdateState(SubscriptionKiosk.ScreenState.MainMenuSubscribed);
		}

		private void UpdateToggleButtonState(int buttonData, bool state)
		{
			foreach (SITouchscreenButtonContainer sitouchscreenButtonContainer in this.toggleButtonContainers)
			{
				if (sitouchscreenButtonContainer.button.data == buttonData)
				{
					sitouchscreenButtonContainer.button.SetToggleState(state, true);
					break;
				}
			}
		}

		private bool GetSubscriptionFeatureState(int buttonData)
		{
			switch (buttonData)
			{
			case 0:
				return SubscriptionManager.GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures.GoldenName);
			case 1:
				return SubscriptionManager.GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures.IOBT);
			case 2:
				return SubscriptionManager.GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures.HandTracking);
			default:
				Debug.Log(string.Format("Getting current state for subscription kiosk {0}", buttonData));
				return false;
			}
		}

		public void UpdateGoldNameTag(bool state)
		{
			this.ToggleSubscriptionSettingValue(SubscriptionManager.SubscriptionFeatures.GoldenName, state);
			VRRig.LocalRig.OnSubscriptionData();
			if (GorillaScoreboardTotalUpdater.instance != null)
			{
				GorillaScoreboardTotalUpdater.instance.UpdateActiveScoreboards();
			}
		}

		public void UpdateIOTBExperimentalFeature(bool state)
		{
			this.ToggleSubscriptionSettingValue(SubscriptionManager.SubscriptionFeatures.IOBT, state);
			if (GorillaIK.playerIK != null)
			{
				GorillaIK.playerIK.DelayedUpdateIK(state);
			}
		}

		public void UpdateHandTrackingExperimentalFeature(bool state)
		{
			this.ToggleSubscriptionSettingValue(SubscriptionManager.SubscriptionFeatures.HandTracking, state);
		}

		private void ToggleSubscriptionSettingValue(SubscriptionManager.SubscriptionFeatures feature, bool state)
		{
			SubscriptionManager.SetSubscriptionSettingValue(feature, state ? 1 : 0);
		}

		private void UpdateSubscribedMenu()
		{
			this.subMenuPlayerName.text = NetworkSystem.Instance.LocalPlayer.SanitizedNickName;
			this.subMenuDaysAccrued.text = SubscriptionManager.GetSubscriptionDetails().daysAccrued.ToString();
			foreach (SITouchscreenButtonContainer sitouchscreenButtonContainer in this.toggleButtonContainers)
			{
				this.UpdateToggleButtonState(sitouchscreenButtonContainer.data, this.GetSubscriptionFeatureState(sitouchscreenButtonContainer.data));
			}
		}

		private void UpdateUnsubscribedMenu()
		{
			this.unsubscribedMenuPlayerName.text = NetworkSystem.Instance.LocalPlayer.SanitizedNickName;
			this.mainMenuUnsubscribedQuestText.SetActive(false);
			this.mainMenuUnsubscribedSteamText.SetActive(true);
			this.subsVideoPlayer.clip = this.defaultVideoClip;
			this.subsVideoObservable.ObservableBehaviorRule = this.defaultObservableRule;
		}

		private void UpdateSubscriptionData()
		{
			SubscriptionManager.SubscriptionDetails subscriptionDetails = SubscriptionManager.GetSubscriptionDetails();
			this.subDataPlayerName.text = NetworkSystem.Instance.LocalPlayer.SanitizedNickName;
			this.subDataDaysAccrued.text = subscriptionDetails.daysAccrued.ToString();
			this.subDataDaysRemaining.text = Mathf.RoundToInt((float)(subscriptionDetails.subscriptionActiveUntilDate - DateTime.UtcNow).TotalDays).ToString();
			this.subDataAutoRenew.text = (subscriptionDetails.autoRenew ? "ENABLED" : "DISABLED");
			this.subDataRenewDate.text = subscriptionDetails.subscriptionActiveUntilDate.ToString("MMM d, yyyy").ToUpper();
			this.subDataSubscriptionTerm.text = subscriptionDetails.autoRenewMonths.ToString() + " MONTH" + ((subscriptionDetails.autoRenewMonths > 1) ? "S" : "");
			if (this.subDataSubscribeButton.activeSelf == subscriptionDetails.autoRenew)
			{
				this.subDataSubscribeButton.SetActive(!subscriptionDetails.autoRenew);
			}
		}

		private void UpdatePurchaseResultScreen(SubscriptionKiosk.PurchaseResult result)
		{
			this.lastPurchase = result;
			string text = "";
			if (result == SubscriptionKiosk.PurchaseResult.Success)
			{
				text = "SUBSCRIPTION SUCCESSFUL! WELCOME TO THE FAN CLUB, YOU ARE NOW A VERY IMPORTANT MONKE (V.I.M.)!";
				LocalisationManager.TryGetKeyForCurrentLocale("SUBKIOSKPURCHASE_SUCCESS", out text, text);
			}
			else if (result == SubscriptionKiosk.PurchaseResult.Failure)
			{
				text = "PURCHASE FAILED! WE'RE NOT SURE WHAT HAPPENED, BUT PLEASE CHECK YOUR INFORMATION, OR TRY AGAIN LATER. IF IT LOOKED LIKE THE PURCHASE SHOULD HAVE SUCCEEDED, TRY RESTARTING THE GAME.";
				LocalisationManager.TryGetKeyForCurrentLocale("SUBKIOSKPURCHASE_FAIL", out text, text);
			}
			else if (result == SubscriptionKiosk.PurchaseResult.Cancel)
			{
				text = "PURCHASE CANCELED! WE'LL BE HERE IF YOU CHANGE YOUR MIND!";
				LocalisationManager.TryGetKeyForCurrentLocale("SUBKIOSKPURCHASE_CANCEL", out text, text);
			}
			this.purchaseResultText.text = text;
		}

		private void PurchaseSubscription(SubscriptionManager.SubscriptionTerm subTerm)
		{
			this.UpdateState(SubscriptionKiosk.ScreenState.SubscriptionPurchaseInProgress);
			if (!FanClubCheckout.Start(subTerm, new Action<FanClubCheckout.Result>(this.OnPurchaseComplete)))
			{
				this.UpdateState(SubscriptionKiosk.ScreenState.PurchaseSubscription);
			}
		}

		private void OnPurchaseComplete(FanClubCheckout.Result result)
		{
			if (this == null)
			{
				return;
			}
			SubscriptionKiosk.PurchaseResult purchaseResult;
			if (result != FanClubCheckout.Result.Success)
			{
				if (result != FanClubCheckout.Result.Cancel)
				{
					purchaseResult = SubscriptionKiosk.PurchaseResult.Failure;
				}
				else
				{
					purchaseResult = SubscriptionKiosk.PurchaseResult.Cancel;
				}
			}
			else
			{
				purchaseResult = SubscriptionKiosk.PurchaseResult.Success;
			}
			this.UpdatePurchaseResultScreen(purchaseResult);
			this.UpdateState(SubscriptionKiosk.ScreenState.SubscriptionPurchaseResult);
		}

		public void LocalSubscriptionDataUpdated()
		{
			SubscriptionManager.SubscriptionDetails subscriptionDetails = SubscriptionManager.LocalSubscriptionDetails();
			if (subscriptionDetails.active)
			{
				if (this.lastPurchase == SubscriptionKiosk.PurchaseResult.Failure)
				{
					this.UpdatePurchaseResultScreen(SubscriptionKiosk.PurchaseResult.Success);
				}
				if (this.currentState == SubscriptionKiosk.ScreenState.MainMenuUnsubscribed)
				{
					this.UpdateState(SubscriptionKiosk.ScreenState.MainMenuSubscribed);
				}
				if (this.currentState == SubscriptionKiosk.ScreenState.PurchaseSubscription && subscriptionDetails.autoRenew)
				{
					this.UpdateState(SubscriptionKiosk.ScreenState.SubscriptionData);
				}
			}
			this.subsVideoPlayer.clip = this.defaultVideoClip;
		}

		private void UpdateSubsVideo()
		{
			if (SubscriptionManager.IsLocalSubscribed())
			{
				this.subsVideoObservable.ObservableBehaviorRule = this.defaultObservableRule;
				this.subsVideoPlayer.clip = this.defaultVideoClip;
				return;
			}
			this.subsVideoPlayer.clip = this.steamSubsVideoClip;
			this.subsVideoObservable.ObservableBehaviorRule = this.steamObservableRule;
		}

		public void SliceUpdate()
		{
			if (this.currentState == SubscriptionKiosk.ScreenState.SubscriptionStatusUnknown)
			{
				this.HandScanned();
			}
			if (VRRig.LocalRig == null)
			{
				return;
			}
			Vector3 vector = VRRig.LocalRig.transform.position - base.transform.position;
			float sqrMagnitude = vector.sqrMagnitude;
			bool flag = Vector3.Dot(base.transform.forward, vector.normalized) > 0f && sqrMagnitude < this.videoViewableDist * this.videoViewableDist;
			if (this.subsVideoPlayer.enabled)
			{
				if (!flag)
				{
					this.subsVideoPlayer.enabled = false;
					return;
				}
			}
			else if (flag)
			{
				this.subsVideoPlayer.enabled = true;
				this.subsVideoPlayer.Play();
			}
		}

		private void OnDrawGizmosSelected()
		{
			Gizmos.color = Color.magenta;
			Gizmos.DrawWireSphere(base.transform.position, this.videoViewableDist);
		}

		GameObject ITouchScreenStation.get_gameObject()
		{
			return base.gameObject;
		}

		private const string SUBSCRIPTION_KIOSK_PREFIX = "SUBKIOSK";

		private const string PURCHASE_SUCCESS_KEY = "SUBKIOSKPURCHASE_SUCCESS";

		private const string PURCHASE_CANCEL_KEY = "SUBKIOSKPURCHASE_CANCEL";

		private const string PURCHASE_FAIL_KEY = "SUBKIOSKPURCHASE_FAIL";

		[Space]
		[SerializeField]
		private VideoPlayer subsVideoPlayer;

		[SerializeField]
		private ObservableBehavior subsVideoObservable;

		[SerializeField]
		private VideoClip defaultVideoClip;

		[SerializeField]
		private VideoClip steamSubsVideoClip;

		[SerializeField]
		private float videoViewableDist = 15f;

		[SerializeField]
		private ObservableBehaviorRule defaultObservableRule;

		[SerializeField]
		private ObservableBehaviorRule steamObservableRule;

		[Space]
		[SerializeField]
		private GameObject steamComingSoon;

		[SerializeField]
		private GameObject safeAccountScreen;

		[SerializeField]
		private GameObject waitingForScanScreen;

		[SerializeField]
		private GameObject scanningScreen;

		[SerializeField]
		private GameObject subStatusUnknownScreen;

		[SerializeField]
		private GameObject mainMenuSubscribedScreen;

		[Space]
		[SerializeField]
		private GameObject mainMenuUnsubscribedScreen;

		[SerializeField]
		private GameObject mainMenuUnsubscribedQuestText;

		[SerializeField]
		private GameObject mainMenuUnsubscribedSteamText;

		[Space]
		[SerializeField]
		private GameObject subDataScreen;

		[SerializeField]
		private GameObject purchaseSubScreen;

		[SerializeField]
		private GameObject purchaseProgressScreen;

		[SerializeField]
		private GameObject purchaseResultScreen;

		[SerializeField]
		private GameObject featureTogglesScreen;

		private List<SITouchscreenButtonContainer> toggleButtonContainers;

		private Dictionary<SubscriptionKiosk.ScreenState, GameObject> screensByState;

		[SerializeField]
		private TextMeshPro subMenuPlayerName;

		[SerializeField]
		private TextMeshPro subMenuDaysAccrued;

		[SerializeField]
		private TextMeshPro unsubscribedMenuPlayerName;

		[SerializeField]
		private TextMeshPro subDataPlayerName;

		[SerializeField]
		private TextMeshPro subDataDaysAccrued;

		[SerializeField]
		private TextMeshPro subDataDaysRemaining;

		[SerializeField]
		private TextMeshPro subDataAutoRenew;

		[SerializeField]
		private TextMeshPro subDataRenewDate;

		[SerializeField]
		private TextMeshPro subDataSubscriptionTerm;

		[SerializeField]
		private GameObject subDataSubscribeButton;

		[SerializeField]
		private TextMeshPro purchaseResultText;

		private SubscriptionKiosk.ScreenState currentState = SubscriptionKiosk.ScreenState.WaitingForScan;

		private SubscriptionKiosk.ScreenState lastState;

		private SubscriptionKiosk.PurchaseResult lastPurchase;

		private enum ScreenState
		{
			SafeAccount,
			WaitingForScan,
			Scanning,
			SubscriptionStatusUnknown,
			MainMenuSubscribed,
			MainMenuUnsubscribed,
			SubscriptionData,
			PurchaseSubscription,
			SubscriptionPurchaseInProgress,
			SubscriptionPurchaseResult,
			FeatureToggles,
			SubscriptionSteamWarning,
			None
		}

		private enum PurchaseResult
		{
			Success,
			Failure,
			Cancel
		}
	}
}
