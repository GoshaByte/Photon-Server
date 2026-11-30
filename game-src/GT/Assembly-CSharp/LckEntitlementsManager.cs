using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Liv.Lck;
using Liv.Lck.Core.Cosmetics;
using Liv.Lck.DependencyInjection;
using Photon.Pun;
using UnityEngine;

public class LckEntitlementsManager : MonoBehaviour
{
	public static bool LckEntitlementsEnabled { get; private set; }

	public static LckEntitlementsManager Instance { get; private set; }

	private void Awake()
	{
		if (LckEntitlementsManager.Instance != null && LckEntitlementsManager.Instance != this)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		LckEntitlementsManager.Instance = this;
	}

	private void OnEnable()
	{
		this.InitializeFeatureAsync();
		this._cleanupProcessedPlayersCoroutine = base.StartCoroutine(this.CleanupProcessedPlayersCoroutine());
		this._getEntitlementsBatchingCoroutine = base.StartCoroutine(this.ProcessBatchedRemotePlayersCoroutine());
	}

	private void OnDisable()
	{
		if (this._cleanupProcessedPlayersCoroutine != null)
		{
			base.StopCoroutine(this._cleanupProcessedPlayersCoroutine);
			this._cleanupProcessedPlayersCoroutine = null;
		}
		if (this._getEntitlementsBatchingCoroutine != null)
		{
			base.StopCoroutine(this._getEntitlementsBatchingCoroutine);
			this._getEntitlementsBatchingCoroutine = null;
		}
	}

	private async Task InitializeFeatureAsync()
	{
		this._currentState = LckEntitlementsManager.FeatureState.Checking;
		bool flag = await this._featureFlagManager.IsEnabledAsync();
		if (!(this == null))
		{
			this._currentState = (flag ? LckEntitlementsManager.FeatureState.Enabled : LckEntitlementsManager.FeatureState.Disabled);
			LckEntitlementsManager.LckEntitlementsEnabled = flag;
		}
	}

	public void OnLocalPlayerSpawned(string localUserId)
	{
		if (!this.ShouldProcessPlayer(localUserId))
		{
			return;
		}
		base.StartCoroutine(this.ProcessLocalPlayerSpawn(localUserId));
	}

	public void OnRemotePlayerSpawned(string remoteUserId)
	{
		if (this._currentState == LckEntitlementsManager.FeatureState.Disabled)
		{
			return;
		}
		if (!this.ShouldProcessPlayer(remoteUserId))
		{
			return;
		}
		HashSet<string> remotePlayersToGetEntitlementsFor = this._remotePlayersToGetEntitlementsFor;
		lock (remotePlayersToGetEntitlementsFor)
		{
			this._remotePlayersToGetEntitlementsFor.Add(remoteUserId);
		}
	}

	private IEnumerator ProcessLocalPlayerSpawn(string userId)
	{
		yield return new WaitUntil(() => this._currentState > LckEntitlementsManager.FeatureState.Checking);
		if (this._currentState == LckEntitlementsManager.FeatureState.Disabled)
		{
			yield break;
		}
		base.StartCoroutine(this.AnnouncePlayerPresenceForSession(userId));
		yield break;
	}

	private bool ShouldProcessPlayer(string userId)
	{
		LckEntitlementsManager.PlayerProcessRecord playerProcessRecord;
		if (!this._processedPlayers.TryGetValue(userId, out playerProcessRecord))
		{
			playerProcessRecord = new LckEntitlementsManager.PlayerProcessRecord();
			this._processedPlayers[userId] = playerProcessRecord;
		}
		playerProcessRecord.LastSeenTimestamp = Time.time;
		if (Time.time < playerProcessRecord.TimeoutUntilTimestamp)
		{
			return false;
		}
		if (playerProcessRecord.AttemptCount > 3)
		{
			playerProcessRecord.AttemptCount = 0;
		}
		playerProcessRecord.AttemptCount++;
		if (playerProcessRecord.AttemptCount > 3)
		{
			playerProcessRecord.TimeoutUntilTimestamp = Time.time + 60f;
			return false;
		}
		return true;
	}

	private IEnumerator ProcessBatchedRemotePlayersCoroutine()
	{
		for (;;)
		{
			yield return new WaitForSeconds(15f);
			if (!this._isProcessingBatch)
			{
				HashSet<string> remotePlayersToGetEntitlementsFor = this._remotePlayersToGetEntitlementsFor;
				List<string> list;
				lock (remotePlayersToGetEntitlementsFor)
				{
					if (this._remotePlayersToGetEntitlementsFor.Count == 0)
					{
						continue;
					}
					list = this._remotePlayersToGetEntitlementsFor.ToList<string>();
					this._remotePlayersToGetEntitlementsFor.Clear();
				}
				if (list.Count > 0)
				{
					this._isProcessingBatch = true;
					this.GetCosmeticsForPlayersAsync(list, "ProcessBatchedRemotePlayers");
				}
			}
		}
		yield break;
	}

	private IEnumerator AnnouncePlayerPresenceForSession(string localPlayerId)
	{
		if (PhotonNetwork.CurrentRoom == null)
		{
			Debug.LogError("LCK: Called AnnouncePlayerPresenceForSession() but no room was found. Player not announced.");
			yield break;
		}
		string sessionId = "DefaultSessionId";
		int num;
		for (int attempt = 1; attempt <= 2; attempt = num + 1)
		{
			LckEntitlementsManager.<>c__DisplayClass33_0 CS$<>8__locals1 = new LckEntitlementsManager.<>c__DisplayClass33_0();
			CS$<>8__locals1.announcementAsync = this._lckCosmeticsCoordinator.AnnouncePlayerPresenceForSessionAsync(localPlayerId, sessionId);
			yield return new WaitUntil(() => CS$<>8__locals1.announcementAsync.IsCompleted);
			if (!CS$<>8__locals1.announcementAsync.IsFaulted && CS$<>8__locals1.announcementAsync.Result.IsOk)
			{
				yield break;
			}
			string text = (CS$<>8__locals1.announcementAsync.IsFaulted ? CS$<>8__locals1.announcementAsync.Exception.ToString() : CS$<>8__locals1.announcementAsync.Result.Message.ToString());
			Debug.LogError(string.Format("LCK: Error setting session entitlement (Attempt {0}/{1}): {2}", attempt, 2, text));
			CS$<>8__locals1 = null;
			num = attempt;
		}
		Debug.LogError("LCK: All attempts to set session entitlement failed.");
		yield break;
	}

	private async Task GetCosmeticsForPlayersAsync(List<string> userIdList, string methodNameForLogging)
	{
		LckEntitlementsManager.<>c__DisplayClass34_0 CS$<>8__locals1 = new LckEntitlementsManager.<>c__DisplayClass34_0();
		CS$<>8__locals1.<>4__this = this;
		CS$<>8__locals1.userIdList = userIdList;
		CS$<>8__locals1.methodNameForLogging = methodNameForLogging;
		try
		{
			if (CS$<>8__locals1.userIdList != null && CS$<>8__locals1.userIdList.Count != 0)
			{
				if (PhotonNetwork.CurrentRoom == null)
				{
					Debug.LogError("LCK: Called " + CS$<>8__locals1.methodNameForLogging + " but no room was found.");
				}
				else
				{
					CS$<>8__locals1.sessionId = "DefaultSessionId";
					await Task.Run(delegate
					{
						LckEntitlementsManager.<>c__DisplayClass34_0.<<GetCosmeticsForPlayersAsync>b__0>d <<GetCosmeticsForPlayersAsync>b__0>d;
						<<GetCosmeticsForPlayersAsync>b__0>d.<>t__builder = AsyncTaskMethodBuilder.Create();
						<<GetCosmeticsForPlayersAsync>b__0>d.<>4__this = CS$<>8__locals1;
						<<GetCosmeticsForPlayersAsync>b__0>d.<>1__state = -1;
						<<GetCosmeticsForPlayersAsync>b__0>d.<>t__builder.Start<LckEntitlementsManager.<>c__DisplayClass34_0.<<GetCosmeticsForPlayersAsync>b__0>d>(ref <<GetCosmeticsForPlayersAsync>b__0>d);
						return <<GetCosmeticsForPlayersAsync>b__0>d.<>t__builder.Task;
					});
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogError(string.Format("LCK: An exception occurred in GetCosmeticsForPlayersAsync: {0}", ex));
		}
		finally
		{
			this._isProcessingBatch = false;
		}
	}

	private IEnumerator CleanupProcessedPlayersCoroutine()
	{
		List<string> playersToRemove = new List<string>();
		for (;;)
		{
			yield return new WaitForSeconds(60f);
			playersToRemove.Clear();
			float time = Time.time;
			foreach (KeyValuePair<string, LckEntitlementsManager.PlayerProcessRecord> keyValuePair in this._processedPlayers)
			{
				if (time > keyValuePair.Value.LastSeenTimestamp + 300f)
				{
					playersToRemove.Add(keyValuePair.Key);
				}
			}
			if (playersToRemove.Count > 0)
			{
				using (List<string>.Enumerator enumerator2 = playersToRemove.GetEnumerator())
				{
					while (enumerator2.MoveNext())
					{
						string text = enumerator2.Current;
						this._processedPlayers.Remove(text);
					}
					continue;
				}
				yield break;
			}
		}
	}

	[InjectLck]
	private ILckCosmeticsCoordinator _lckCosmeticsCoordinator;

	[InjectLck]
	private ILckCosmeticsFeatureFlagManager _featureFlagManager;

	private const int MAX_API_CALL_ATTEMPTS = 2;

	private const int MAX_CONSECUTIVE_ATTEMPTS = 3;

	private const float ABUSE_TIMEOUT_MINUTES = 1f;

	private const float BATCH_GET_ENTITLEMENTS_INTERVAL_SECONDS = 15f;

	private const float STALE_PLAYER_TIMEOUT_MINUTES = 5f;

	private const string DEFAULT_SESSION_ID = "DefaultSessionId";

	private LckEntitlementsManager.FeatureState _currentState;

	private readonly HashSet<string> _remotePlayersToGetEntitlementsFor = new HashSet<string>();

	private Coroutine _getEntitlementsBatchingCoroutine;

	private readonly Dictionary<string, LckEntitlementsManager.PlayerProcessRecord> _processedPlayers = new Dictionary<string, LckEntitlementsManager.PlayerProcessRecord>();

	private Coroutine _cleanupProcessedPlayersCoroutine;

	private bool _isProcessingBatch;

	private class PlayerProcessRecord
	{
		public int AttemptCount;

		public float TimeoutUntilTimestamp;

		public float LastSeenTimestamp;
	}

	private enum FeatureState
	{
		Checking,
		Enabled,
		Disabled
	}
}
