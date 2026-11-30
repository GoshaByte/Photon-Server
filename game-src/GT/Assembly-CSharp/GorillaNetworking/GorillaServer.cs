using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.CloudScriptModels;
using UnityEngine;

namespace GorillaNetworking
{
	public class GorillaServer : MonoBehaviour, ISerializationCallbackReceiver
	{
		public bool FeatureFlagsReady
		{
			get
			{
				return this.featureFlags.ready;
			}
		}

		private global::PlayFab.CloudScriptModels.EntityKey playerEntity
		{
			get
			{
				return new global::PlayFab.CloudScriptModels.EntityKey
				{
					Id = PlayFabSettings.staticPlayer.EntityId,
					Type = PlayFabSettings.staticPlayer.EntityType
				};
			}
		}

		public void Start()
		{
			this.featureFlags.FetchFeatureFlags();
		}

		private void Awake()
		{
			if (GorillaServer.Instance == null)
			{
				GorillaServer.Instance = this;
				return;
			}
			Object.Destroy(this);
		}

		public void ReturnCurrentVersion(ReturnCurrentVersionRequest request, Action<ExecuteFunctionResult> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<ExecuteFunctionResult>(successCallback, "ReturnCurrentVersion result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "ReturnCurrentVersion error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "ReturnCurrentVersionV2",
				FunctionParameter = request
			}, successCallback, errorCallback, null, null);
		}

		public void TryDistributeCurrency(Action<ExecuteFunctionResult> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<ExecuteFunctionResult>(successCallback, "TryDistributeCurrency result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "TryDistributeCurrency error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "TryDistributeCurrencyV2",
				FunctionParameter = new { }
			}, successCallback, errorCallback, null, null);
		}

		public void ReconcileBundleRewards(Action<GorillaServer.ReconcileBundleRewardsResponse> successCallback, Action<string> errorCallback)
		{
			successCallback = this.DebugWrapCb<GorillaServer.ReconcileBundleRewardsResponse>(successCallback, "ReconcileBundleRewards result");
			errorCallback = this.DebugWrapCb<string>(errorCallback, "ReconcileBundleRewards error");
			if (!MothershipClientContext.IsClientLoggedIn())
			{
				errorCallback("Not logged in to Mothership");
				return;
			}
			base.StartCoroutine(this.SendReconcileBundleRewards(successCallback, errorCallback));
		}

		private IEnumerator SendReconcileBundleRewards(Action<GorillaServer.ReconcileBundleRewardsResponse> successCallback, Action<string> errorCallback)
		{
			GorillaServer.<SendReconcileBundleRewards>d__16 <SendReconcileBundleRewards>d__ = new GorillaServer.<SendReconcileBundleRewards>d__16(0);
			<SendReconcileBundleRewards>d__.successCallback = successCallback;
			<SendReconcileBundleRewards>d__.errorCallback = errorCallback;
			return <SendReconcileBundleRewards>d__;
		}

		public void ClaimItem(string playFabItemId, Action<GorillaServer.ClaimItemResponse> successCallback, Action<string> errorCallback)
		{
			successCallback = this.DebugWrapCb<GorillaServer.ClaimItemResponse>(successCallback, "ClaimItem result");
			errorCallback = this.DebugWrapCb<string>(errorCallback, "ClaimItem error");
			if (!MothershipClientContext.IsClientLoggedIn())
			{
				errorCallback("Not logged in to Mothership");
				return;
			}
			base.StartCoroutine(this.SendClaimItem(playFabItemId, successCallback, errorCallback));
		}

		private IEnumerator SendClaimItem(string playFabItemId, Action<GorillaServer.ClaimItemResponse> successCallback, Action<string> errorCallback)
		{
			GorillaServer.<SendClaimItem>d__19 <SendClaimItem>d__ = new GorillaServer.<SendClaimItem>d__19(0);
			<SendClaimItem>d__.playFabItemId = playFabItemId;
			<SendClaimItem>d__.successCallback = successCallback;
			<SendClaimItem>d__.errorCallback = errorCallback;
			return <SendClaimItem>d__;
		}

		public void AddOrRemoveDLCOwnership(Action<ExecuteFunctionResult> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<ExecuteFunctionResult>(successCallback, "AddOrRemoveDLCOwnership result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "AddOrRemoveDLCOwnership error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "AddOrRemoveDLCOwnershipV2",
				FunctionParameter = new { }
			}, successCallback, errorCallback, null, null);
		}

		public void BroadcastMyRoom(BroadcastMyRoomRequest request, Action<ExecuteFunctionResult> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<ExecuteFunctionResult>(successCallback, "BroadcastMyRoom result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "BroadcastMyRoom error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "BroadcastMyRoomV2",
				FunctionParameter = request
			}, successCallback, errorCallback, null, null);
		}

		public void UpdateUserCosmetics()
		{
			ExecuteFunctionRequest executeFunctionRequest = new ExecuteFunctionRequest();
			executeFunctionRequest.Entity = this.playerEntity;
			executeFunctionRequest.FunctionName = "UpdatePersonalCosmeticsList";
			executeFunctionRequest.FunctionParameter = new { };
			executeFunctionRequest.GeneratePlayStreamEvent = new bool?(false);
			PlayFabCloudScriptAPI.ExecuteFunction(executeFunctionRequest, delegate(ExecuteFunctionResult result)
			{
				if (CosmeticsController.instance != null)
				{
					CosmeticsController.instance.CheckCosmeticsSharedGroup();
				}
			}, delegate(PlayFabError error)
			{
			}, null, null);
		}

		public void GetAcceptedAgreements(GetAcceptedAgreementsRequest request, Action<Dictionary<string, string>> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<Dictionary<string, string>>(successCallback, "GetAcceptedAgreements result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "GetAcceptedAgreements json error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "GetAcceptedAgreements",
				FunctionParameter = string.Join(",", request.AgreementKeys),
				GeneratePlayStreamEvent = new bool?(false)
			}, delegate(ExecuteFunctionResult result)
			{
				try
				{
					string text = Convert.ToString(result.FunctionResult);
					successCallback(JsonConvert.DeserializeObject<Dictionary<string, string>>(text));
				}
				catch (Exception ex)
				{
					errorCallback(new PlayFabError
					{
						ErrorMessage = string.Format("Invalid format for GetAcceptedAgreements ({0})", ex),
						Error = PlayFabErrorCode.JsonParseError
					});
				}
			}, errorCallback, null, null);
		}

		public void SubmitAcceptedAgreements(SubmitAcceptedAgreementsRequest request, Action<ExecuteFunctionResult> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<ExecuteFunctionResult>(successCallback, "SubmitAcceptedAgreements result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "SubmitAcceptedAgreements error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "SubmitAcceptedAgreements",
				FunctionParameter = request.Agreements,
				GeneratePlayStreamEvent = new bool?(false)
			}, successCallback, errorCallback, null, null);
		}

		public void UploadGorillanalytics(object uploadData)
		{
			ExecuteFunctionRequest executeFunctionRequest = new ExecuteFunctionRequest();
			executeFunctionRequest.Entity = this.playerEntity;
			executeFunctionRequest.FunctionName = "Gorillanalytics";
			executeFunctionRequest.FunctionParameter = uploadData;
			executeFunctionRequest.GeneratePlayStreamEvent = new bool?(false);
			PlayFabCloudScriptAPI.ExecuteFunction(executeFunctionRequest, delegate(ExecuteFunctionResult result)
			{
			}, delegate(PlayFabError error)
			{
			}, null, null);
		}

		public void CheckForBadName(CheckForBadNameRequest request, Action<ExecuteFunctionResult> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<ExecuteFunctionResult>(successCallback, "CheckForBadName result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "CheckForBadName error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "CheckForBadName",
				FunctionParameter = new
				{
					name = request.name,
					forRoom = request.forRoom.ToString(),
					forTroop = request.forTroop.ToString()
				},
				GeneratePlayStreamEvent = new bool?(false)
			}, successCallback, errorCallback, null, null);
		}

		public void GetRandomName(Action<ExecuteFunctionResult> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<ExecuteFunctionResult>(successCallback, "GetRandomName result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "GetRandomName error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "GetRandomName",
				GeneratePlayStreamEvent = new bool?(false)
			}, successCallback, errorCallback, null, null);
		}

		public void ReturnQueueStats(ReturnQueueStatsRequest request, Action<ExecuteFunctionResult> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<ExecuteFunctionResult>(successCallback, "ReturnQueueStats result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "ReturnQueueStats error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "ReturnQueueStats",
				FunctionParameter = new
				{
					QueueName = request.queueName
				},
				GeneratePlayStreamEvent = new bool?(false)
			}, successCallback, errorCallback, null, null);
		}

		public void ReturnVstumpMapStats(ReturnVstumpMapStatsRequest request, Action<ExecuteFunctionResult> successCallback, Action<PlayFabError> errorCallback)
		{
			successCallback = this.DebugWrapCb<ExecuteFunctionResult>(successCallback, "ReturnVstumpMapStats result");
			errorCallback = this.DebugWrapCb<PlayFabError>(errorCallback, "ReturnVstumpMapStats error");
			PlayFabCloudScriptAPI.ExecuteFunction(new ExecuteFunctionRequest
			{
				Entity = this.playerEntity,
				FunctionName = "ReturnVstumpMapStats",
				FunctionParameter = new
				{
					MapIds = request.mapIds
				},
				GeneratePlayStreamEvent = new bool?(false)
			}, successCallback, errorCallback, null, null);
		}

		private Action<T> DebugWrapCb<T>(Action<T> cb, string label)
		{
			return delegate(T arg)
			{
				bool flag = this.debug;
				cb(arg);
			};
		}

		private ExecuteFunctionResult toFunctionResult(global::PlayFab.ClientModels.ExecuteCloudScriptResult csResult)
		{
			FunctionExecutionError functionExecutionError = null;
			if (csResult.Error != null)
			{
				functionExecutionError = new FunctionExecutionError
				{
					Error = csResult.Error.Error,
					Message = csResult.Error.Message,
					StackTrace = csResult.Error.StackTrace
				};
			}
			return new ExecuteFunctionResult
			{
				CustomData = csResult.CustomData,
				Error = functionExecutionError,
				ExecutionTimeMilliseconds = Convert.ToInt32(Math.Round(csResult.ExecutionTimeSeconds * 1000.0)),
				FunctionName = csResult.FunctionName,
				FunctionResult = csResult.FunctionResult,
				FunctionResultTooLarge = csResult.FunctionResultTooLarge
			};
		}

		public void OnBeforeSerialize()
		{
			this.FeatureFlagsTitleDataKey = this.featureFlags.TitleDataKey;
			this.DefaultDeployFeatureFlagsEnabled.Clear();
			foreach (KeyValuePair<string, bool> keyValuePair in this.featureFlags.defaults)
			{
				if (keyValuePair.Value)
				{
					this.DefaultDeployFeatureFlagsEnabled.Add(keyValuePair.Key);
				}
			}
		}

		public void OnAfterDeserialize()
		{
			this.featureFlags.TitleDataKey = this.FeatureFlagsTitleDataKey;
			foreach (string text in this.DefaultDeployFeatureFlagsEnabled)
			{
				this.featureFlags.defaults.AddOrUpdate(text, true);
			}
		}

		public bool CheckIsInKIDOptInCohort()
		{
			return this.featureFlags.IsEnabled("2025-04-KIDOptIn");
		}

		public bool CheckIsInKIDRequiredCohort()
		{
			return this.featureFlags.IsEnabled("2025-04-KIDRequired");
		}

		public bool CheckOptedInKID()
		{
			return KIDManager.HasOptedInToKID;
		}

		public bool CheckIsTZE_Enabled()
		{
			return this.featureFlags.IsEnabled("2025-10-TelemetryZoneEventSampling");
		}

		public bool CheckIsMothershipTelemetryEnabled()
		{
			return this.featureFlags.IsEnabled("2025-09-MothershipAnalyticsSampleRate");
		}

		public bool CheckIsVStumpGrabbablesFixEnabled()
		{
			if (this.cachedVStumpGrabbablesFix.Item1)
			{
				return this.cachedVStumpGrabbablesFix.Item2;
			}
			bool flag = this.featureFlags.IsEnabled("2026-04-VStumpGrabbablesFix");
			if (this.featureFlags.ready)
			{
				this.cachedVStumpGrabbablesFix.Item2 = flag;
				this.cachedVStumpGrabbablesFix.Item1 = true;
			}
			return flag;
		}

		public bool CheckIsSuppressZonesInVStumpEnabled()
		{
			if (this.cachedSuppressZonesInVStump.Item1)
			{
				return this.cachedSuppressZonesInVStump.Item2;
			}
			bool flag = this.featureFlags.IsEnabled("2026-04-SuppressZonesInVStump");
			if (this.featureFlags.ready)
			{
				this.cachedSuppressZonesInVStump.Item2 = flag;
				this.cachedSuppressZonesInVStump.Item1 = true;
			}
			return flag;
		}

		public bool CheckRoomControlsEnabled()
		{
			return this.featureFlags.IsEnabled("2026-05-RoomControlsEnabled");
		}

		public bool CheckRoomControlsEnabledForUser(string playFabId)
		{
			return this.featureFlags.IsEnabledForUser("2026-05-RoomControlsEnabled", playFabId);
		}

		public bool CheckRoomControlsEnabledForAnyone()
		{
			return this.featureFlags.IsEnabledForAnyone("2026-05-RoomControlsEnabled");
		}

		public bool CheckAlarmClocksEnabled()
		{
			return this.featureFlags.IsEnabled("2026-09-AlarmClocksEnabled");
		}

		public bool CheckMostPlayersFrontPageRowEnabled()
		{
			return this.featureFlags.IsEnabled("2026-09-MostPlayersFrontPageRow");
		}

		public static volatile GorillaServer Instance;

		public string FeatureFlagsTitleDataKey = "DeployFeatureFlags";

		public List<string> DefaultDeployFeatureFlagsEnabled = new List<string>();

		private TitleDataFeatureFlags featureFlags = new TitleDataFeatureFlags();

		private bool debug;

		private JsonSerializerSettings serializationSettings = new JsonSerializerSettings
		{
			NullValueHandling = NullValueHandling.Ignore,
			DefaultValueHandling = DefaultValueHandling.Ignore,
			MissingMemberHandling = MissingMemberHandling.Ignore,
			ObjectCreationHandling = ObjectCreationHandling.Replace,
			ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
			TypeNameHandling = TypeNameHandling.Auto
		};

		[TupleElementNames(new string[] { "valid", "value" })]
		private ValueTuple<bool, bool> cachedVStumpGrabbablesFix;

		[TupleElementNames(new string[] { "valid", "value" })]
		private ValueTuple<bool, bool> cachedSuppressZonesInVStump;

		[Serializable]
		public class ReconcileBundleRewardsResponse
		{
			public bool success { get; set; }

			public string errorMessage { get; set; }

			public int? reconciledBundleCount { get; set; }

			public List<string> grantedBundles { get; set; }
		}

		[Serializable]
		public class ClaimItemResponse
		{
			public bool granted { get; set; }
		}
	}
}
