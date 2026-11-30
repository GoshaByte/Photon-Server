using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GorillaNetworking;
using Modio;
using Modio.Mods;
using PlayFab;
using UnityEngine.Events;

namespace GorillaTagScripts.VirtualStumpCustomMaps
{
	public static class CuratedDestinationsManager
	{
		public static bool IsLoading
		{
			get
			{
				return CuratedDestinationsManager.loadingCuratedMaps;
			}
		}

		public static bool HasRetrievedCuratedMaps
		{
			get
			{
				return CuratedDestinationsManager.curatedMapsRetrieved;
			}
		}

		public static void RetrieveCuratedMaps(bool forceRefresh = false)
		{
			if (CuratedDestinationsManager.loadingCuratedMaps || (CuratedDestinationsManager.curatedMapsRetrieved && !forceRefresh))
			{
				return;
			}
			CuratedDestinationsManager.loadingCuratedMaps = true;
			PlayFabTitleDataCache.RegisterOnLoad(delegate(PlayFabTitleDataCache cache)
			{
				cache.GetTitleData("DestinationsCurated", new Action<string>(CuratedDestinationsManager.OnGetCuratedMapsTitleData), delegate(PlayFabError error)
				{
					GTDev.LogError<string>("[CuratedDestinationsManager::RetrieveCuratedMaps] Failed to retrieve curated maps from TitleData: " + error.ErrorMessage, null);
					CuratedDestinationsManager.FinishRetrieval(false);
				}, false);
			});
		}

		public static Task<bool> RetrieveCuratedMapsAsync(bool forceRefresh = false)
		{
			if (CuratedDestinationsManager.curatedMapsRetrieved && !forceRefresh)
			{
				return Task.FromResult<bool>(true);
			}
			if (CuratedDestinationsManager.retrievalCompletion == null)
			{
				CuratedDestinationsManager.retrievalCompletion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			}
			Task<bool> task = CuratedDestinationsManager.retrievalCompletion.Task;
			CuratedDestinationsManager.RetrieveCuratedMaps(forceRefresh);
			return task;
		}

		private static async void OnGetCuratedMapsTitleData(string data)
		{
			bool succeeded = true;
			try
			{
				CuratedDestinationsManager.curatedModIds.Clear();
				CuratedDestinationsManager.curatedMods.Clear();
				if (!data.IsNullOrEmpty())
				{
					if (data.Length >= 2 && data[0] == '"' && data[data.Length - 1] == '"')
					{
						data = data.Substring(1, data.Length - 2);
					}
					Error error = await ModIOManager.Initialize();
					if (error)
					{
						GTDev.Log<string>("[CuratedDestinationsManager::OnGetCuratedMapsTitleData] mod.io not available yet, skipping curated map resolution: " + error.GetMessage(), null);
						succeeded = false;
					}
					else
					{
						string[] array = data.Split(',', StringSplitOptions.None);
						foreach (string text in array)
						{
							long curatedModId;
							if (string.IsNullOrWhiteSpace(text) || !long.TryParse(text.Trim(), out curatedModId))
							{
								GTDev.LogError<string>("[CuratedDestinationsManager::OnGetCuratedMapsTitleData] Failed to parse curated map id as a long: " + text, null);
								CuratedDestinationsManager.AddEmptySlot();
							}
							else
							{
								ValueTuple<Error, Mod> valueTuple = await ModIOManager.GetMod(new ModId(curatedModId), false, null);
								if (valueTuple.Item1)
								{
									GTDev.LogError<string>("[CuratedDestinationsManager::OnGetCuratedMapsTitleData] Failed to get mod profile " + string.Format("for curated map {0}: {1}", curatedModId, valueTuple.Item1.GetMessage()), null);
									CuratedDestinationsManager.AddEmptySlot();
								}
								else if (valueTuple.Item2.Creator == null)
								{
									CuratedDestinationsManager.AddEmptySlot();
								}
								else if (UGCPermissionManager.FeaturedMapsOnly && !ModIOManager.IsFeaturedMap(valueTuple.Item2))
								{
									CuratedDestinationsManager.AddEmptySlot();
								}
								else
								{
									CuratedDestinationsManager.curatedModIds.Add(curatedModId);
									CuratedDestinationsManager.curatedMods.Add(valueTuple.Item2);
								}
							}
						}
						string[] array2 = null;
					}
				}
			}
			catch (Exception ex)
			{
				GTDev.LogError<string>("[CuratedDestinationsManager::OnGetCuratedMapsTitleData] Failed to resolve curated maps: " + ex.Message, null);
				succeeded = false;
			}
			finally
			{
				CuratedDestinationsManager.FinishRetrieval(succeeded);
			}
		}

		private static void AddEmptySlot()
		{
			CuratedDestinationsManager.curatedModIds.Add(-1L);
			CuratedDestinationsManager.curatedMods.Add(null);
		}

		private static void FinishRetrieval(bool succeeded)
		{
			CuratedDestinationsManager.curatedMapsRetrieved = succeeded;
			CuratedDestinationsManager.loadingCuratedMaps = false;
			GTDev.Log<string>(string.Format("[CuratedDestinationsManager::FinishRetrieval] succeeded {0} curatedSlotCount {1}", succeeded, CuratedDestinationsManager.curatedModIds.Count), null);
			UnityEvent onCuratedMapsUpdated = CuratedDestinationsManager.OnCuratedMapsUpdated;
			if (onCuratedMapsUpdated != null)
			{
				onCuratedMapsUpdated.Invoke();
			}
			TaskCompletionSource<bool> taskCompletionSource = CuratedDestinationsManager.retrievalCompletion;
			CuratedDestinationsManager.retrievalCompletion = null;
			if (taskCompletionSource != null)
			{
				taskCompletionSource.TrySetResult(succeeded);
			}
			CustomMapManager.PrefetchCuratedMaps(CuratedDestinationsManager.curatedMods);
		}

		public static bool TryGetCuratedModId(CuratedDestinationsManager.CuratedDoorway doorway, out ModId modId)
		{
			return CuratedDestinationsManager.TryGetCuratedModId((int)doorway, out modId);
		}

		private static bool TryGetCuratedModId(int doorwayIndex, out ModId modId)
		{
			modId = ModId.Null;
			if (doorwayIndex < 0 || doorwayIndex >= CuratedDestinationsManager.curatedModIds.Count || CuratedDestinationsManager.curatedModIds[doorwayIndex] <= 0L)
			{
				return false;
			}
			modId = new ModId(CuratedDestinationsManager.curatedModIds[doorwayIndex]);
			return true;
		}

		public static void TryGetCuratedMod(CuratedDestinationsManager.CuratedDoorway doorway, out Mod mod)
		{
			CuratedDestinationsManager.TryGetCuratedMod((int)doorway, out mod);
		}

		private static bool TryGetCuratedMod(int doorwayIndex, out Mod mod)
		{
			mod = null;
			if (doorwayIndex < 0 || doorwayIndex >= CuratedDestinationsManager.curatedMods.Count || CuratedDestinationsManager.curatedMods[doorwayIndex] == null)
			{
				return false;
			}
			mod = CuratedDestinationsManager.curatedMods[doorwayIndex];
			return true;
		}

		private const string CURATED_MAPS_PLAYFAB_KEY = "DestinationsCurated";

		[OnEnterPlay_SetNew]
		public static UnityEvent OnCuratedMapsUpdated = new UnityEvent();

		[OnEnterPlay_Set(false)]
		private static bool loadingCuratedMaps;

		[OnEnterPlay_Set(false)]
		private static bool curatedMapsRetrieved;

		[OnEnterPlay_Clear]
		private static readonly List<long> curatedModIds = new List<long>();

		[OnEnterPlay_Clear]
		private static readonly List<Mod> curatedMods = new List<Mod>();

		[OnEnterPlay_SetNull]
		private static TaskCompletionSource<bool> retrievalCompletion;

		public enum CuratedDoorway
		{
			Left,
			Right
		}
	}
}
