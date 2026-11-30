using System;
using System.Collections.Generic;
using GorillaTagScripts.VirtualStumpCustomMaps.UI;
using Modio.Mods;
using PlayFab;
using UnityEngine;

[AddComponentMenu("GorillaTag/Virtual Stump/Custom Maps Gallery View")]
public class CustomMapsGalleryView : MonoBehaviour
{
	public int TileCount
	{
		get
		{
			return this.modTiles.Count;
		}
	}

	public void ResetGallery()
	{
		for (int i = 0; i < this.modTiles.Count; i++)
		{
			this.modTiles[i].DeactivateTile();
		}
	}

	public bool DisplayGallery(List<Mod> mods, bool useMapName, out string error, IReadOnlyDictionary<string, ulong> knownPlayerCounts = null)
	{
		if (mods.Count > this.modTiles.Count)
		{
			GTDev.LogError<string>("Displayed Mod list is longer than the number of mod tiles in the gallery", null);
			error = "Displayed Mod list is longer than the number of mod tiles in the gallery";
			return false;
		}
		if (knownPlayerCounts != null)
		{
			this._synchronizer.Invalidate();
			for (int i = 0; i < mods.Count; i++)
			{
				this.modTiles[i].SetMod(mods[i], useMapName);
				ulong num;
				if (knownPlayerCounts.TryGetValue(mods[i].Id.ToString(), out num))
				{
					this.modTiles[i].PlayerCountText = PlayerCountHelper.FormatPlayerCount(num);
				}
			}
			error = string.Empty;
			return true;
		}
		Dictionary<Mod, Action<string>> dictionary = new Dictionary<Mod, Action<string>>();
		for (int j = 0; j < mods.Count; j++)
		{
			this.modTiles[j].SetMod(mods[j], useMapName);
			int idx = j;
			dictionary[mods[idx]] = delegate(string count)
			{
				this.modTiles[idx].PlayerCountText = count;
			};
		}
		this._synchronizer.SendRequest(dictionary, null);
		error = string.Empty;
		return true;
	}

	public void ShowTileText(bool show, bool useMapName)
	{
		for (int i = 0; i < this.modTiles.Count; i++)
		{
			this.modTiles[i].ShowTileText(show, useMapName);
		}
	}

	public void ShowDetailsForEntry(int entryIndex)
	{
		if (this.modTiles.Count > entryIndex)
		{
			this.modTiles[entryIndex].ShowDetails();
		}
	}

	public void HighlightTileAtIndex(int tileIndex)
	{
		if (tileIndex < 0 || tileIndex >= this.modTiles.Count)
		{
			return;
		}
		this.modTiles[tileIndex].HighlightTile();
	}

	[SerializeField]
	private List<CustomMapsModTile> modTiles = new List<CustomMapsModTile>();

	private readonly CustomMapsGalleryView.RequestSynchronizer _synchronizer = new CustomMapsGalleryView.RequestSynchronizer();

	private class RequestSynchronizer
	{
		public int LatestRequest { get; private set; } = -1;

		public void Invalidate()
		{
			int num = this.LatestRequest + 1;
			this.LatestRequest = num;
		}

		public void SendRequest(IDictionary<Mod, Action<string>> modsAndCallbacks, Action<PlayFabError> errorCallback = null)
		{
			int num = this.LatestRequest + 1;
			this.LatestRequest = num;
			new CustomMapsGalleryView.SynchronizedRequest(this, this.LatestRequest, modsAndCallbacks, errorCallback).Send();
		}
	}

	private class SynchronizedRequest
	{
		public SynchronizedRequest(CustomMapsGalleryView.RequestSynchronizer parent, int id, IDictionary<Mod, Action<string>> modsAndCallbacks, Action<PlayFabError> errorCallback)
		{
			this._parent = parent;
			this._id = id;
			this._modsAndCallbacks = modsAndCallbacks;
			this._errorCallback = errorCallback;
		}

		public void Send()
		{
			Dictionary<Mod, Action<string>> dictionary = new Dictionary<Mod, Action<string>>();
			foreach (Mod mod in this._modsAndCallbacks.Keys)
			{
				dictionary[mod] = this.WrapCallback(this._modsAndCallbacks[mod]);
			}
			PlayerCountHelper.GetPlayerCountBatched(dictionary, this._errorCallback);
		}

		private Action<string> WrapCallback(Action<string> source)
		{
			return delegate(string result)
			{
				if (this._id != this._parent.LatestRequest)
				{
					return;
				}
				source(result);
			};
		}

		private readonly CustomMapsGalleryView.RequestSynchronizer _parent;

		private readonly int _id;

		private readonly IDictionary<Mod, Action<string>> _modsAndCallbacks;

		private readonly Action<PlayFabError> _errorCallback;
	}
}
