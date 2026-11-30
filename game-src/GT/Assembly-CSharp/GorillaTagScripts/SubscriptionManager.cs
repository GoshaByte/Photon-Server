using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Oculus.Platform;
using Oculus.Platform.Models;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Networking;

namespace GorillaTagScripts
{
	public class SubscriptionManager : MonoBehaviour
	{
		public static bool LocalSubscriptionDataInitialized
		{
			get
			{
				return SubscriptionManager._localSubscriptionDataInitialized;
			}
		}

		public static bool LocalSubscriptionDataResolved
		{
			get
			{
				return SubscriptionManager._localSubscriptionDataResolved;
			}
		}

		public static bool SubsOnlyMatchmaking
		{
			get
			{
				return PlayerPrefs.GetInt("subsOnlyMatchmaking") == 1;
			}
			set
			{
				PlayerPrefs.SetInt("subsOnlyMatchmaking", value ? 1 : 0);
				PlayerPrefs.Save();
			}
		}

		public static string GetSubsFeatureKey(SubscriptionManager.SubscriptionFeatures feature)
		{
			return SubscriptionManager.SUBS_KEYS[(int)feature];
		}

		private async void Awake()
		{
			if (SubscriptionManager.Instance == null)
			{
				SubscriptionManager.Instance = this;
				SubscriptionManager.SUBS_KEYS = new string[3];
				for (int i = 0; i < SubscriptionManager.SUBS_KEYS.Length; i++)
				{
					SubscriptionManager.SubscriptionFeatures subscriptionFeatures = (SubscriptionManager.SubscriptionFeatures)i;
					string text = string.Empty;
					if (subscriptionFeatures != SubscriptionManager.SubscriptionFeatures.GoldenName)
					{
						if (subscriptionFeatures != SubscriptionManager.SubscriptionFeatures.IOBT)
						{
							text = subscriptionFeatures.ToString().ToUpper() + "_ENABLE_KEY";
						}
						else
						{
							text = "IOBT_ENABLE_KEY";
						}
					}
					else
					{
						text = "GOLDEN_NAME_KEY";
					}
					SubscriptionManager.SUBS_KEYS[i] = "SMKEYPREFIX" + text;
				}
				while (NetworkSystem.Instance == null && NetworkSystem.Instance.AllNetPlayers.Length == 0)
				{
					await Awaitable.WaitForSecondsAsync(0.1f, default(CancellationToken));
				}
				SubscriptionManager.DEFAULT_SEND_RATE = PhotonNetwork.SendRate;
				this.UpdatePlayerSubsDetails(NetworkSystem.Instance.LocalPlayer, null, null);
				SubscriptionManager.ForceRecheck();
			}
			else
			{
				Debug.LogError("Failed attempt to instantiate a second SubscriptionManager. Don't do that!");
				Object.DestroyImmediate(base.gameObject);
			}
		}

		protected void OnEnable()
		{
			RoomSystem.PlayerJoinedEvent += new Action<NetPlayer>(this.OnPlayerJoinedRoom);
			RoomSystem.PlayerLeftEvent += new Action<NetPlayer>(this.OnPlayerLeft);
			SubscriptionManager.InitializePersonalSubscriptionData();
		}

		public static async void InitializePersonalSubscriptionData()
		{
			while (!KIDManager.InitialisationComplete)
			{
				await Awaitable.WaitForSecondsAsync(0.5f, default(CancellationToken));
			}
			while (!MothershipClientApiUnity.IsClientLoggedIn())
			{
				await Awaitable.WaitForSecondsAsync(0.5f, default(CancellationToken));
			}
			SubscriptionManager.GetMySubscriptionsAndTheirBenefitsRequest requestBody = new SubscriptionManager.GetMySubscriptionsAndTheirBenefitsRequest
			{
				Refresh = true,
				MothershipId = MothershipClientContext.MothershipId,
				MothershipToken = MothershipClientContext.Token,
				MothershipEnvId = MothershipClientApiUnity.EnvironmentId,
				MothershipDeploymentId = MothershipClientApiUnity.DeploymentId
			};
			int retryCount = 0;
			for (;;)
			{
				using (UnityWebRequest request = new UnityWebRequest(PlayFabAuthenticatorSettings.IapApiBaseUrl + "/api/GetMySubscriptionsAndTheirBenefits", "POST"))
				{
					string text = JsonConvert.SerializeObject(requestBody);
					request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(text));
					request.downloadHandler = new DownloadHandlerBuffer();
					request.SetRequestHeader("Content-Type", "application/json");
					request.timeout = 15;
					await request.SendWebRequest();
					if (request.result == UnityWebRequest.Result.Success)
					{
						SubscriptionManager.GetMySubscriptionsAndTheirBenefitsResponse getMySubscriptionsAndTheirBenefitsResponse;
						try
						{
							getMySubscriptionsAndTheirBenefitsResponse = JsonConvert.DeserializeObject<SubscriptionManager.GetMySubscriptionsAndTheirBenefitsResponse>(request.downloadHandler.text);
						}
						catch (Exception)
						{
							Debug.LogError("[SubscriptionResults] Error deserializing subscription data: " + request.downloadHandler.text);
							SubscriptionManager.<InitializePersonalSubscriptionData>g__MarkResolved|37_1();
							break;
						}
						if (getMySubscriptionsAndTheirBenefitsResponse != null && getMySubscriptionsAndTheirBenefitsResponse.Subscriptions != null)
						{
							for (int i = 0; i < getMySubscriptionsAndTheirBenefitsResponse.Subscriptions.Count; i++)
							{
								if (!(getMySubscriptionsAndTheirBenefitsResponse.Subscriptions[i].Sku != "fan_club"))
								{
									SubscriptionManager.GorillaTagSubscription gorillaTagSubscription = getMySubscriptionsAndTheirBenefitsResponse.Subscriptions[i];
									int num = gorillaTagSubscription.TotalLifetimeSeconds / 86400;
									DateTime localDateTime = gorillaTagSubscription.MostRecentBillingCycleStartDate.LocalDateTime;
									DateTime localDateTime2 = gorillaTagSubscription.MostRecentBillingCycleEndDate.LocalDateTime;
									int num2 = Mathf.RoundToInt((float)(localDateTime2 - localDateTime).Days / 30f);
									SubscriptionManager.localSubscriptionDetails = new SubscriptionManager.SubscriptionDetails
									{
										active = (DateTimeOffset.UtcNow < (gorillaTagSubscription.ExpirationTime ?? gorillaTagSubscription.MostRecentBillingCycleEndDate)),
										daysAccrued = num,
										tier = 1,
										autoRenew = !gorillaTagSubscription.IsCancelling,
										autoRenewMonths = num2,
										subscriptionActiveUntilDate = localDateTime2
									};
									SubscriptionManager.Instance.subData[NetworkSystem.Instance.LocalPlayer] = SubscriptionManager.localSubscriptionDetails;
									SubscriptionManager.<InitializePersonalSubscriptionData>g__MarkInitialized|37_0();
									return;
								}
							}
						}
						SubscriptionManager.localSubscriptionDetails = default(SubscriptionManager.SubscriptionDetails);
						SubscriptionManager.Instance.subData[NetworkSystem.Instance.LocalPlayer] = SubscriptionManager.localSubscriptionDetails;
						SubscriptionManager.<InitializePersonalSubscriptionData>g__MarkInitialized|37_0();
					}
					else
					{
						Debug.LogError(string.Format("[SubscriptionResults] Error fetching subscription data: {0} (Status: {1})", request.downloadHandler.text, request.responseCode));
						bool flag = request.result != UnityWebRequest.Result.ProtocolError;
						if (!flag)
						{
							long responseCode = request.responseCode;
							if (responseCode >= 500L)
							{
								if (responseCode >= 600L)
								{
									goto IL_048B;
								}
							}
							else if (responseCode != 408L && responseCode != 429L)
							{
								goto IL_048B;
							}
							bool flag2 = true;
							goto IL_048E;
							IL_048B:
							flag2 = false;
							IL_048E:
							flag = flag2;
						}
						if (flag)
						{
							if (retryCount < SubscriptionManager.maxRetries)
							{
								await Awaitable.WaitForSecondsAsync(Random.Range(0.5f, Mathf.Pow(2f, (float)(++retryCount))), default(CancellationToken));
								continue;
							}
							Debug.LogError("[SubscriptionResults] Maximum retries attempted");
						}
						SubscriptionManager.<InitializePersonalSubscriptionData>g__MarkResolved|37_1();
					}
				}
				break;
			}
		}

		protected void OnDisable()
		{
			RoomSystem.PlayerJoinedEvent -= new Action<NetPlayer>(this.OnPlayerJoinedRoom);
			RoomSystem.PlayerLeftEvent -= new Action<NetPlayer>(this.OnPlayerLeft);
		}

		public static SubscriptionManager.SubscriptionDetails GetSubscriptionDetails(VRRig rig)
		{
			if (SubscriptionManager.Instance == null || !SubscriptionManager.Instance.rigs.ContainsKey(rig))
			{
				return default(SubscriptionManager.SubscriptionDetails);
			}
			return SubscriptionManager.GetSubscriptionDetails(SubscriptionManager.Instance.rigs[rig]);
		}

		public static SubscriptionManager.SubscriptionDetails GetSubscriptionDetails(NetPlayer np)
		{
			SubscriptionManager.SubscriptionDetails subscriptionDetails;
			if (SubscriptionManager.Instance == null || !SubscriptionManager.Instance.subData.TryGetValue(np, out subscriptionDetails))
			{
				return default(SubscriptionManager.SubscriptionDetails);
			}
			return subscriptionDetails;
		}

		public static bool IsPlayerSubscribed(VRRig rig)
		{
			return SubscriptionManager.GetSubscriptionDetails(rig).active;
		}

		public static bool IsPlayerSubscribed(NetPlayer np)
		{
			return SubscriptionManager.GetSubscriptionDetails(np).active;
		}

		public static SubscriptionManager.SubscriptionDetails GetSubscriptionDetails()
		{
			SubscriptionManager.SubscriptionDetails subscriptionDetails;
			if (SubscriptionManager.Instance == null || !SubscriptionManager.Instance.subData.TryGetValue(VRRig.LocalRig.creator, out subscriptionDetails))
			{
				return default(SubscriptionManager.SubscriptionDetails);
			}
			return subscriptionDetails;
		}

		public static SubscriptionManager.SubscriptionStatus LocalSubscriptionStatus()
		{
			SubscriptionManager.SubscriptionDetails subscriptionDetails;
			if (SubscriptionManager.Instance == null || !SubscriptionManager.Instance.subData.TryGetValue(VRRig.LocalRig.creator, out subscriptionDetails))
			{
				return SubscriptionManager.SubscriptionStatus.Unknown;
			}
			if (!subscriptionDetails.active)
			{
				return SubscriptionManager.SubscriptionStatus.Inactive;
			}
			return SubscriptionManager.SubscriptionStatus.Active;
		}

		public static SubscriptionManager.SubscriptionDetails LocalSubscriptionDetails()
		{
			return SubscriptionManager.localSubscriptionDetails;
		}

		public static bool IsLocalSubscribed()
		{
			SubscriptionManager.SubscriptionDetails subscriptionDetails;
			return !(SubscriptionManager.Instance == null) && !(VRRig.LocalRig == null) && VRRig.LocalRig.creator != null && SubscriptionManager.Instance.subData.TryGetValue(VRRig.LocalRig.creator, out subscriptionDetails) && subscriptionDetails.active;
		}

		public static void ForceRecheck()
		{
			SubscriptionManager.Instance.OnPlayerJoinedRoom(null);
		}

		private void OnPlayerJoinedRoom(NetPlayer npl)
		{
			if (SubscriptionManager.OnSubscriptionData != null)
			{
				SubscriptionManager.OnSubscriptionData();
			}
			if (NetworkSystem.Instance.AllNetPlayers.Length > SubscriptionManager.PERF_CHANGE_ROOMSIZE && PhotonNetwork.SendRate != 20)
			{
				GorillaTagger.Instance.ToggleForcedPerformanceRefresh();
				PhotonNetwork.SendRate = 20;
			}
		}

		private void UpdatePlayerSubsDetails(NetPlayer player, bool? isSubscribed = null, int? daysAccrued = null)
		{
			if (player == null)
			{
				return;
			}
			RigContainer rigContainer;
			if (VRRigCache.Instance.TryGetVrrig(player.ActorNumber, out rigContainer))
			{
				this.rigs[rigContainer.Rig] = player;
			}
			if (player != NetworkSystem.Instance.LocalPlayer)
			{
				bool flag = player == VRRig.LocalRig.creator;
			}
			bool flag2 = false;
			int num = 0;
			int num2 = 0;
			if (isSubscribed != null)
			{
				flag2 = isSubscribed.Value;
				num2 = (flag2 ? 1 : 0);
				num = daysAccrued.GetValueOrDefault();
			}
			SubscriptionManager.SubscriptionDetails subscriptionDetails = new SubscriptionManager.SubscriptionDetails
			{
				active = flag2,
				tier = num2,
				daysAccrued = num
			};
			this.subData[player] = subscriptionDetails;
		}

		private void OnPlayerLeft(NetPlayer pl)
		{
			if (this.subData.ContainsKey(pl))
			{
				this.subData.Remove(pl);
			}
			NetPlayer[] allNetPlayers = NetworkSystem.Instance.AllNetPlayers;
			if (allNetPlayers.Length <= SubscriptionManager.PERF_CHANGE_ROOMSIZE && PhotonNetwork.SendRate != SubscriptionManager.DEFAULT_SEND_RATE)
			{
				GorillaTagger.Instance.ToggleDefaultPerformanceRefresh();
				PhotonNetwork.SendRate = SubscriptionManager.DEFAULT_SEND_RATE;
			}
			NetPlayer lowestNetPlayer = this.GetLowestNetPlayer(allNetPlayers);
			if (lowestNetPlayer != null && lowestNetPlayer == NetworkSystem.Instance.LocalPlayer)
			{
				byte currentRoomExpectedSize = RoomSystem.GetCurrentRoomExpectedSize();
				PhotonNetwork.CurrentRoom.MaxPlayers = currentRoomExpectedSize;
			}
		}

		private NetPlayer GetLowestNetPlayer(NetPlayer[] players)
		{
			NetPlayer netPlayer = null;
			int num = int.MaxValue;
			for (int i = 0; i < players.Length; i++)
			{
				if (players[i].ActorNumber < num)
				{
					num = players[i].ActorNumber;
					netPlayer = players[i];
				}
			}
			return netPlayer;
		}

		private void OnGetViewerPurchasesStartup(Message msg)
		{
			if (msg.IsError)
			{
				if (this.attempts < 3)
				{
					this.attempts++;
					IAP.GetViewerPurchases().OnComplete(new Message<PurchaseList>.Callback(this.OnGetViewerPurchasesStartup));
				}
				return;
			}
			if (msg.GetPurchaseList() == null)
			{
				return;
			}
			if (SubscriptionManager._localSubscriptionDataInitialized)
			{
				return;
			}
			bool flag = false;
			foreach (Purchase purchase in msg.GetPurchaseList())
			{
				if (purchase.Type == ProductType.SUBSCRIPTION && purchase.Sku.Contains("fan_club"))
				{
					flag = true;
					SubscriptionManager.localSubscriptionDetails = new SubscriptionManager.SubscriptionDetails
					{
						active = (DateTime.Now < purchase.ExpirationTime),
						subscriptionActiveUntilDate = purchase.ExpirationTime
					};
				}
			}
			if (!flag)
			{
				SubscriptionManager.localSubscriptionDetails = new SubscriptionManager.SubscriptionDetails
				{
					active = false
				};
			}
		}

		public static void SetSubscriptionSettingValue(SubscriptionManager.SubscriptionFeatures feature, int settingValue)
		{
			string subsFeatureKey = SubscriptionManager.GetSubsFeatureKey(feature);
			PlayerPrefs.SetInt(subsFeatureKey, settingValue);
			SubscriptionManager.subSettings[subsFeatureKey] = settingValue;
			PlayerPrefs.Save();
		}

		public static int GetSubscriptionSettingValue(SubscriptionManager.SubscriptionFeatures feature)
		{
			string subsFeatureKey = SubscriptionManager.GetSubsFeatureKey(feature);
			int num;
			if (SubscriptionManager.subSettings.TryGetValue(subsFeatureKey, out num))
			{
				return num;
			}
			SubscriptionManager.subSettings[subsFeatureKey] = PlayerPrefs.GetInt(subsFeatureKey, 1);
			return SubscriptionManager.subSettings[subsFeatureKey];
		}

		public static bool GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures feature)
		{
			return SubscriptionManager.GetSubscriptionSettingValue(feature) >= 1;
		}

		public static bool IsSubscriptionFeatureAvailable(SubscriptionManager.SubscriptionFeatures feature)
		{
			if (feature != SubscriptionManager.SubscriptionFeatures.IOBT)
			{
				return feature != SubscriptionManager.SubscriptionFeatures.HandTracking || global::UnityEngine.Application.platform == RuntimePlatform.Android;
			}
			if (global::UnityEngine.Application.platform != RuntimePlatform.Android)
			{
				return false;
			}
			OVRPlugin.SystemHeadset systemHeadsetType = OVRPlugin.GetSystemHeadsetType();
			return systemHeadsetType == OVRPlugin.SystemHeadset.Meta_Quest_3 || systemHeadsetType == OVRPlugin.SystemHeadset.Meta_Quest_3S || systemHeadsetType == OVRPlugin.SystemHeadset.Meta_Link_Quest_3 || systemHeadsetType == OVRPlugin.SystemHeadset.Meta_Link_Quest_3S;
		}

		public static bool CheckSubscriptionFeaturePermission(SubscriptionManager.SubscriptionFeatures feature)
		{
			if (feature != SubscriptionManager.SubscriptionFeatures.IOBT)
			{
				return feature != SubscriptionManager.SubscriptionFeatures.HandTracking || OVRPermissionsRequester.IsPermissionGranted(OVRPermissionsRequester.Permission.BodyTracking);
			}
			return OVRPermissionsRequester.IsPermissionGranted(OVRPermissionsRequester.Permission.BodyTracking);
		}

		[RuntimeInitializeOnLoadMethod]
		private static void OnLoad()
		{
		}

		public static void UpdatePlayerSubscriptionData(NetPlayer player, bool isSubscribed, int daysAccrued = 0)
		{
			if (SubscriptionManager.Instance == null)
			{
				Debug.LogWarning("SubscriptionManager: Instance is null, cannot update player subscription data");
				return;
			}
			if (player == null)
			{
				Debug.LogWarning("SubscriptionManager: NetPlayer is null, cannot update subscription data");
				return;
			}
			SubscriptionManager.Instance.UpdatePlayerSubsDetails(player, new bool?(isSubscribed), new int?(daysAccrued));
			if (SubscriptionManager.OnSubscriptionData != null)
			{
				SubscriptionManager.OnSubscriptionData();
			}
		}

		[CompilerGenerated]
		internal static void <InitializePersonalSubscriptionData>g__MarkInitialized|37_0()
		{
			SubscriptionManager._localSubscriptionDataInitialized = true;
			Action onLocalSubscriptionData = SubscriptionManager.OnLocalSubscriptionData;
			if (onLocalSubscriptionData != null)
			{
				onLocalSubscriptionData();
			}
			SubscriptionManager.<InitializePersonalSubscriptionData>g__MarkResolved|37_1();
		}

		[CompilerGenerated]
		internal static void <InitializePersonalSubscriptionData>g__MarkResolved|37_1()
		{
			SubscriptionManager._localSubscriptionDataResolved = true;
			Action onLocalSubscriptionDataResolved = SubscriptionManager.OnLocalSubscriptionDataResolved;
			if (onLocalSubscriptionDataResolved == null)
			{
				return;
			}
			onLocalSubscriptionDataResolved();
		}

		public const string FAN_CLUB_BASE_SKU = "fan_club";

		public const string FAN_CLUB_STEAM_SKU = "40494";

		public const string SUBSCRIBER_NAME_COLOR_HEX = "#ffc600";

		public static Color SUBSCRIBER_NAME_COLOR = Color.gold;

		public const int PERF_SEND_RATE = 20;

		public static int DEFAULT_SEND_RATE = 30;

		public static int PERF_CHANGE_ROOMSIZE = 10;

		private static SubscriptionManager Instance;

		public static Action OnSubscriptionData;

		public static Action OnLocalSubscriptionData;

		public static Action OnLocalSubscriptionDataResolved;

		private Dictionary<NetPlayer, SubscriptionManager.SubscriptionDetails> subData = new Dictionary<NetPlayer, SubscriptionManager.SubscriptionDetails>();

		private Dictionary<VRRig, NetPlayer> rigs = new Dictionary<VRRig, NetPlayer>();

		private static SubscriptionManager.SubscriptionDetails localSubscriptionDetails;

		private static bool _localSubscriptionDataInitialized;

		private static bool _localSubscriptionDataResolved;

		public const string SUB_PREFIX = "SMKEYPREFIX";

		public static string[] SUBS_KEYS;

		private static int maxRetries = 3;

		private int attempts;

		private static Dictionary<string, int> subSettings = new Dictionary<string, int>();

		public enum SubscriptionStatus
		{
			Active,
			Inactive,
			Unknown
		}

		public enum SubscriptionTerm
		{
			MONTHLY,
			QUARTERLY,
			SEMIANNUAL,
			ANNUAL
		}

		public enum SubscriptionFeatures
		{
			GoldenName,
			IOBT,
			HandTracking,
			SubscriptionFeatureCount
		}

		public struct SubscriptionDetails
		{
			public bool active;

			public int daysAccrued;

			public bool[] subscriptionFeatureSettings;

			public int tier;

			public DateTime subscriptionActiveUntilDate;

			public bool autoRenew;

			public int autoRenewMonths;
		}

		[Serializable]
		private class GorillaTagSubscription
		{
			public string SubscriptionId;

			public DateTimeOffset EarliestStartDate;

			public DateTimeOffset CurrentStartDate;

			public DateTimeOffset MostRecentBillingCycleStartDate;

			public DateTimeOffset MostRecentBillingCycleEndDate;

			public DateTimeOffset? ExpirationTime;

			public int TotalLifetimeSeconds;

			public bool IsActive;

			public bool IsCancelling;

			public string Sku;

			public string PlayerId;

			public string TrialType;

			public string ExternalServiceName;

			public string ExternalSubscriptionId;

			public string SubscriptionCatalogItemId;
		}

		[Serializable]
		private class GrantedSubscriptionBenefit
		{
			public string BenefitId;

			public DateTimeOffset GrantedTime;

			public string PlayFabItemId;
		}

		[Serializable]
		private class GetMySubscriptionsAndTheirBenefitsRequest
		{
			public bool Refresh;

			public bool? SkipBenefitsCheck;

			public bool? SkipSharedGroupDataUpdate;

			public string MothershipId;

			public string MothershipToken;

			public string MothershipEnvId;

			public string MothershipDeploymentId;
		}

		[Serializable]
		private class GetMySubscriptionsAndTheirBenefitsResponse
		{
			public List<SubscriptionManager.GorillaTagSubscription> Subscriptions;

			public Dictionary<string, List<SubscriptionManager.GrantedSubscriptionBenefit>> PreviouslyGrantedBenefitsBySubscriptionSku;

			public Dictionary<string, List<SubscriptionManager.GrantedSubscriptionBenefit>> NewlyGrantedBenefitsBySubscriptionSku;

			public bool? SharedGroupDataUpdateSucceeded;
		}
	}
}
