using System;
using GorillaNetworking;
using PlayFab;

namespace GorillaTagScripts.Builder
{
	public static class SMBFeaturedMaps
	{
		public static void RequestFeaturedMapId(SMBFeaturedMaps.FeaturedSlot slot, Action<string> callback)
		{
			if (slot != SMBFeaturedMaps.FeaturedSlot.None)
			{
				Action<string> <>9__1;
				Action<PlayFabError> <>9__2;
				PlayFabTitleDataCache.RegisterOnLoad(delegate(PlayFabTitleDataCache cache)
				{
					string text = "SMBFeaturedMaps";
					Action<string> action;
					if ((action = <>9__1) == null)
					{
						action = (<>9__1 = delegate(string data)
						{
							Action<string> callback3 = callback;
							if (callback3 == null)
							{
								return;
							}
							callback3(SMBFeaturedMaps.ParseMapId(data, slot));
						});
					}
					Action<PlayFabError> action2;
					if ((action2 = <>9__2) == null)
					{
						action2 = (<>9__2 = delegate(PlayFabError error)
						{
							GTDev.LogError<string>("[SMBFeaturedMaps] Failed to get SMBFeaturedMaps: " + error.ErrorMessage, null);
							Action<string> callback4 = callback;
							if (callback4 == null)
							{
								return;
							}
							callback4(null);
						});
					}
					cache.GetTitleData(text, action, action2, false);
				});
				return;
			}
			Action<string> callback2 = callback;
			if (callback2 == null)
			{
				return;
			}
			callback2(null);
		}

		private static string ParseMapId(string data, SMBFeaturedMaps.FeaturedSlot slot)
		{
			if (data.IsNullOrEmpty())
			{
				return null;
			}
			string[] array = data.Trim().Trim('"').Split(',', StringSplitOptions.None);
			int num = slot - SMBFeaturedMaps.FeaturedSlot.A;
			if (num >= array.Length)
			{
				return null;
			}
			string text = array[num].Replace("-", "").Trim().ToUpperInvariant();
			if (text.IsNullOrEmpty())
			{
				return null;
			}
			if (!SharedBlocksManager.IsMapIDValid(text))
			{
				GTDev.LogError<string>(string.Format("[SMBFeaturedMaps] Invalid featured map code \"{0}\" for slot {1}", array[num], slot), null);
				return null;
			}
			return text;
		}

		private const string FEATURED_MAPS_TITLE_DATA_KEY = "SMBFeaturedMaps";

		public enum FeaturedSlot
		{
			None,
			A,
			B
		}
	}
}
