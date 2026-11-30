using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using GorillaExtensions;
using GorillaNetworking;
using Modio.Mods;
using PlayFab;
using PlayFab.CloudScriptModels;
using PlayFab.Json;
using UnityEngine;

namespace GorillaTagScripts.VirtualStumpCustomMaps.UI
{
	[NullableContext(1)]
	[Nullable(0)]
	public static class PlayerCountHelper
	{
		public static void GetPlayerCount(Mod mod, Action<string> successCallback, [Nullable(new byte[] { 2, 1 })] Action<PlayFabError> errorCallback = null)
		{
			PlayerCountHelper.GetPlayerCountInternal(mod.Id.ToString(), delegate(ulong count)
			{
				successCallback(PlayerCountHelper.FormatPlayerCount(count));
			}, errorCallback);
		}

		public static void GetPlayerCountBatched(IDictionary<Mod, Action<string>> modsAndCallbacks, [Nullable(new byte[] { 2, 1 })] Action<PlayFabError> errorCallback = null)
		{
			GorillaServer instance = GorillaServer.Instance;
			if (instance == null)
			{
				return;
			}
			ReturnVstumpMapStatsRequest returnVstumpMapStatsRequest = new ReturnVstumpMapStatsRequest();
			returnVstumpMapStatsRequest.mapIds = modsAndCallbacks.Keys.Select<Mod, string>((Mod mod) => mod.Id.ToString()).ToList<string>();
			ReturnVstumpMapStatsRequest returnVstumpMapStatsRequest2 = returnVstumpMapStatsRequest;
			instance.ReturnVstumpMapStats(returnVstumpMapStatsRequest2, delegate(ExecuteFunctionResult executeFunctionResult)
			{
				PlayerCountHelper.UnpackSuccessBatched(executeFunctionResult, modsAndCallbacks);
			}, errorCallback ?? new Action<PlayFabError>(PlayerCountHelper.DefaultErrorCallback));
		}

		[return: TupleElementNames(new string[] { "success", "counts" })]
		[return: Nullable(new byte[] { 1, 0, 1, 1 })]
		public static Task<ValueTuple<bool, Dictionary<string, ulong>>> GetPlayerCountsAsync(IReadOnlyCollection<string> modIds)
		{
			TaskCompletionSource<ValueTuple<bool, Dictionary<string, ulong>>> completion = new TaskCompletionSource<ValueTuple<bool, Dictionary<string, ulong>>>();
			GorillaServer instance = GorillaServer.Instance;
			if (instance == null)
			{
				completion.SetResult(new ValueTuple<bool, Dictionary<string, ulong>>(false, new Dictionary<string, ulong>()));
				return completion.Task;
			}
			ReturnVstumpMapStatsRequest returnVstumpMapStatsRequest = new ReturnVstumpMapStatsRequest
			{
				mapIds = modIds.ToList<string>()
			};
			try
			{
				instance.ReturnVstumpMapStats(returnVstumpMapStatsRequest, delegate(ExecuteFunctionResult executeFunctionResult)
				{
					completion.TrySetResult(new ValueTuple<bool, Dictionary<string, ulong>>(true, PlayerCountHelper.UnpackCounts(executeFunctionResult)));
				}, delegate(PlayFabError error)
				{
					PlayerCountHelper.DefaultErrorCallback(error);
					completion.TrySetResult(new ValueTuple<bool, Dictionary<string, ulong>>(false, new Dictionary<string, ulong>()));
				});
			}
			catch (Exception ex)
			{
				Debug.Log("Error fetching player counts: " + ex.Message);
				completion.TrySetResult(new ValueTuple<bool, Dictionary<string, ulong>>(false, new Dictionary<string, ulong>()));
			}
			return completion.Task;
		}

		private static void GetPlayerCountInternal(string modId, Action<ulong> successCallback, [Nullable(new byte[] { 2, 1 })] Action<PlayFabError> errorCallback = null)
		{
			GorillaServer instance = GorillaServer.Instance;
			if (instance == null)
			{
				return;
			}
			ReturnVstumpMapStatsRequest returnVstumpMapStatsRequest = new ReturnVstumpMapStatsRequest
			{
				mapIds = new List<string> { modId }
			};
			instance.ReturnVstumpMapStats(returnVstumpMapStatsRequest, delegate(ExecuteFunctionResult executeFunctionResult)
			{
				PlayerCountHelper.UnpackSuccess(executeFunctionResult, modId, successCallback);
			}, errorCallback ?? new Action<PlayFabError>(PlayerCountHelper.DefaultErrorCallback));
		}

		private static void UnpackSuccess(ExecuteFunctionResult result, string modId, Action<ulong> callback)
		{
			JsonObject jsonObject = result.FunctionResult as JsonObject;
			if (jsonObject == null)
			{
				return;
			}
			JsonObject jsonObject2;
			if (!jsonObject.TryGetValue<JsonObject>("Maps", out jsonObject2))
			{
				return;
			}
			JsonObject jsonObject3;
			if (jsonObject2 == null || !jsonObject2.TryGetValue<JsonObject>(modId, out jsonObject3))
			{
				return;
			}
			ulong num;
			if (jsonObject3 == null || !jsonObject3.TryGetValue<ulong>("PlayerCount", out num))
			{
				return;
			}
			callback(num);
		}

		private static void UnpackSuccessBatched(ExecuteFunctionResult result, IDictionary<Mod, Action<string>> modsAndCallbacks)
		{
			Dictionary<string, ulong> dictionary = PlayerCountHelper.UnpackCounts(result);
			foreach (KeyValuePair<Mod, Action<string>> keyValuePair in modsAndCallbacks)
			{
				ulong num;
				if (dictionary.TryGetValue(keyValuePair.Key.Id.ToString(), out num))
				{
					string text = PlayerCountHelper.FormatPlayerCount(num);
					keyValuePair.Value(text);
				}
			}
		}

		private static Dictionary<string, ulong> UnpackCounts(ExecuteFunctionResult result)
		{
			Dictionary<string, ulong> dictionary = new Dictionary<string, ulong>();
			JsonObject jsonObject = result.FunctionResult as JsonObject;
			if (jsonObject == null)
			{
				return dictionary;
			}
			JsonObject jsonObject2;
			if (!jsonObject.TryGetValue<JsonObject>("Maps", out jsonObject2))
			{
				return dictionary;
			}
			if (jsonObject2 == null)
			{
				return dictionary;
			}
			foreach (string text in jsonObject2.Keys)
			{
				JsonObject jsonObject3;
				ulong num;
				if (jsonObject2.TryGetValue<JsonObject>(text, out jsonObject3) && jsonObject3 != null && jsonObject3.TryGetValue<ulong>("PlayerCount", out num))
				{
					dictionary[text] = num;
				}
			}
			return dictionary;
		}

		private static void DefaultErrorCallback(PlayFabError error)
		{
			Debug.Log("Error fetching player count: " + error.ErrorMessage);
		}

		public static string FormatPlayerCount(ulong count)
		{
			if (count < 1000UL)
			{
				return count.ToString();
			}
			float num = count;
			foreach (char c in new char[] { 'K', 'M', 'B' })
			{
				num /= 1000f;
				if (num < 1000f)
				{
					return num.ToString("###.###") + c.ToString();
				}
			}
			throw new Exception("Tried to format too-large player count.");
		}

		private const string MapsJsonKey = "Maps";

		private const string PlayerCountJsonKey = "PlayerCount";
	}
}
