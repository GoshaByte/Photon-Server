using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Modio;
using Modio.Mods;
using UnityEngine;

namespace GorillaTagScripts.VirtualStumpCustomMaps.UI
{
	public static class PlayerCountSort
	{
		[return: TupleElementNames(new string[] { "success", "ranking" })]
		public static async Task<ValueTuple<bool, PlayerCountSort.Ranking>> GetModsByPlayerCount(string requiredTag = null, bool forceRefresh = false)
		{
			string cacheKey = string.Format("{0}|{1}", requiredTag, UGCPermissionManager.FeaturedMapsOnly);
			PlayerCountSort.Ranking ranking;
			ValueTuple<bool, PlayerCountSort.Ranking> valueTuple;
			if (!forceRefresh && PlayerCountSort.rankingCache.TryGetValue(cacheKey, out ranking) && !ranking.IsStale)
			{
				valueTuple = new ValueTuple<bool, PlayerCountSort.Ranking>(true, ranking.Copy());
			}
			else
			{
				Task<ValueTuple<bool, PlayerCountSort.Ranking>> pending;
				if (!PlayerCountSort.pendingRankings.TryGetValue(cacheKey, out pending))
				{
					pending = PlayerCountSort.BuildRanking(requiredTag);
					PlayerCountSort.pendingRankings[cacheKey] = pending;
				}
				ValueTuple<bool, PlayerCountSort.Ranking> valueTuple2;
				try
				{
					valueTuple2 = await pending;
				}
				catch (Exception ex)
				{
					GTDev.LogError<string>("[PlayerCountSort::GetModsByPlayerCount] Failed to rank maps: " + ex.Message, null);
					valueTuple2 = new ValueTuple<bool, PlayerCountSort.Ranking>(false, PlayerCountSort.EmptyRanking);
				}
				finally
				{
					Task<ValueTuple<bool, PlayerCountSort.Ranking>> task;
					if (PlayerCountSort.pendingRankings.TryGetValue(cacheKey, out task) && task == pending)
					{
						PlayerCountSort.pendingRankings.Remove(cacheKey);
					}
				}
				if (valueTuple2.Item1)
				{
					PlayerCountSort.rankingCache[cacheKey] = valueTuple2.Item2;
				}
				valueTuple = new ValueTuple<bool, PlayerCountSort.Ranking>(valueTuple2.Item1, valueTuple2.Item2.Copy());
			}
			return valueTuple;
		}

		[return: TupleElementNames(new string[] { "success", "ranking" })]
		private static async Task<ValueTuple<bool, PlayerCountSort.Ranking>> BuildRanking(string requiredTag)
		{
			List<Mod> list = await PlayerCountSort.GetCandidates(requiredTag);
			List<Mod> candidates = list;
			ValueTuple<bool, PlayerCountSort.Ranking> valueTuple;
			if (candidates == null)
			{
				valueTuple = new ValueTuple<bool, PlayerCountSort.Ranking>(false, PlayerCountSort.EmptyRanking);
			}
			else if (candidates.Count == 0)
			{
				valueTuple = new ValueTuple<bool, PlayerCountSort.Ranking>(true, new PlayerCountSort.Ranking(candidates, new Dictionary<string, ulong>(), Time.realtimeSinceStartup));
			}
			else
			{
				List<string> list2 = candidates.Select<Mod, string>((Mod mod) => mod.Id.ToString()).ToList<string>();
				List<Task<ValueTuple<bool, Dictionary<string, ulong>>>> list3 = new List<Task<ValueTuple<bool, Dictionary<string, ulong>>>>();
				for (int i = 0; i < list2.Count; i += 25)
				{
					list3.Add(PlayerCountHelper.GetPlayerCountsAsync(list2.GetRange(i, Mathf.Min(25, list2.Count - i))));
				}
				ValueTuple<bool, Dictionary<string, ulong>>[] array = await Task.WhenAll<ValueTuple<bool, Dictionary<string, ulong>>>(list3);
				if (array.Any<ValueTuple<bool, Dictionary<string, ulong>>>(([TupleElementNames(new string[] { "success", "counts" })] ValueTuple<bool, Dictionary<string, ulong>> batch) => !batch.Item1))
				{
					GTDev.LogError<string>("[PlayerCountSort::BuildRanking] Failed to retrieve player counts for the candidate maps.", null);
					valueTuple = new ValueTuple<bool, PlayerCountSort.Ranking>(false, PlayerCountSort.EmptyRanking);
				}
				else
				{
					Dictionary<string, ulong> playerCounts = new Dictionary<string, ulong>();
					ValueTuple<bool, Dictionary<string, ulong>>[] array2 = array;
					for (int j = 0; j < array2.Length; j++)
					{
						foreach (KeyValuePair<string, ulong> keyValuePair in array2[j].Item2)
						{
							playerCounts[keyValuePair.Key] = keyValuePair.Value;
						}
					}
					List<Mod> list4 = candidates.OrderByDescending<Mod, ulong>(delegate(Mod mod)
					{
						ulong num;
						if (!playerCounts.TryGetValue(mod.Id.ToString(), out num))
						{
							return 0UL;
						}
						return num;
					}).ToList<Mod>();
					GTDev.Log<string>(string.Format("[PlayerCountSort::BuildRanking] Ranked {0} maps by player count, ", list4.Count) + string.Format("{0} with players.", playerCounts.Count<KeyValuePair<string, ulong>>((KeyValuePair<string, ulong> kvp) => kvp.Value > 0UL)), null);
					valueTuple = new ValueTuple<bool, PlayerCountSort.Ranking>(true, new PlayerCountSort.Ranking(list4, playerCounts, Time.realtimeSinceStartup));
				}
			}
			return valueTuple;
		}

		private static async Task<List<Mod>> GetCandidates(string requiredTag)
		{
			ModId newMapsModId;
			ModIOManager.TryGetNewMapsModId(out newMapsModId);
			List<Mod> candidates = new List<Mod>();
			HashSet<ModId> seen = new HashSet<ModId>();
			int pageIndex = 0;
			while (candidates.Count < 200)
			{
				ModSearchFilter modSearchFilter = new ModSearchFilter(pageIndex, 100);
				modSearchFilter.SortBy = SortModsBy.Popular;
				modSearchFilter.IsSortAscending = false;
				if (!string.IsNullOrEmpty(requiredTag))
				{
					modSearchFilter.AddTag(requiredTag);
				}
				if (UGCPermissionManager.FeaturedMapsOnly)
				{
					modSearchFilter.AddTag("Featured");
				}
				ValueTuple<Error, ModioPage<Mod>> valueTuple = await ModIOManager.GetMods(modSearchFilter.GetModsFilter());
				Error item = valueTuple.Item1;
				ModioPage<Mod> item2 = valueTuple.Item2;
				if (item || item2 == null)
				{
					GTDev.LogError<string>("[PlayerCountSort::GetCandidates] Failed to retrieve maps from mod.io. Error: " + item.GetMessage(), null);
					return null;
				}
				if (item2.Data == null || item2.Data.Length == 0)
				{
					break;
				}
				foreach (Mod mod in item2.Data)
				{
					if (mod != null && !(mod.Id == newMapsModId) && seen.Add(mod.Id))
					{
						candidates.Add(mod);
						if (candidates.Count >= 200)
						{
							break;
						}
					}
				}
				if ((long)((pageIndex + 1) * 100) >= item2.TotalSearchResults)
				{
					break;
				}
				pageIndex++;
			}
			return candidates;
		}

		private const int CANDIDATE_POOL_SIZE = 200;

		private const int MODIO_PAGE_SIZE = 100;

		private const int PLAYER_COUNT_BATCH_SIZE = 25;

		private const float RANKING_LIFETIME_SECONDS = 60f;

		private static readonly PlayerCountSort.Ranking EmptyRanking = new PlayerCountSort.Ranking(new List<Mod>(), new Dictionary<string, ulong>(), 0f);

		[OnEnterPlay_Clear]
		private static readonly Dictionary<string, PlayerCountSort.Ranking> rankingCache = new Dictionary<string, PlayerCountSort.Ranking>();

		[TupleElementNames(new string[] { "success", "ranking" })]
		[OnEnterPlay_Clear]
		private static readonly Dictionary<string, Task<ValueTuple<bool, PlayerCountSort.Ranking>>> pendingRankings = new Dictionary<string, Task<ValueTuple<bool, PlayerCountSort.Ranking>>>();

		public class Ranking
		{
			public Ranking(List<Mod> mods, IReadOnlyDictionary<string, ulong> playerCounts, float time)
			{
				this.Mods = mods;
				this.PlayerCounts = playerCounts;
				this.Time = time;
			}

			public bool IsStale
			{
				get
				{
					return global::UnityEngine.Time.realtimeSinceStartup - this.Time >= 60f;
				}
			}

			public PlayerCountSort.Ranking Copy()
			{
				return new PlayerCountSort.Ranking(new List<Mod>(this.Mods), this.PlayerCounts, this.Time);
			}

			public readonly List<Mod> Mods;

			public readonly IReadOnlyDictionary<string, ulong> PlayerCounts;

			public readonly float Time;
		}
	}
}
