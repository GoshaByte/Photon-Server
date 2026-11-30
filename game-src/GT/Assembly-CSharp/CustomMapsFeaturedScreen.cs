using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GorillaExtensions;
using GorillaNetworking;
using GorillaTagScripts.VirtualStumpCustomMaps.UI;
using Modio;
using Modio.Customizations;
using Modio.Mods;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Virtual Stump/Custom Maps Featured Screen")]
public class CustomMapsFeaturedScreen : CustomMapsTerminalScreen
{
	public int RowCount
	{
		get
		{
			CustomMapsFeaturedScreen.FeaturedRowView[] array = this.rows;
			if (array == null)
			{
				return 0;
			}
			return array.Length;
		}
	}

	public int ModsPerRow
	{
		get
		{
			return this.modsPerRow;
		}
	}

	public override void Initialize()
	{
	}

	public override void Show()
	{
		base.Show();
		ModIOManager.OnModIOCacheRefreshing.RemoveListener(new UnityAction(this.OnModCacheRefreshing));
		ModIOManager.OnModIOCacheRefreshing.AddListener(new UnityAction(this.OnModCacheRefreshing));
		ModIOManager.OnModIOCacheRefreshed.RemoveListener(new UnityAction(this.OnModCacheRefreshed));
		ModIOManager.OnModIOCacheRefreshed.AddListener(new UnityAction(this.OnModCacheRefreshed));
		if (!this.browseMoreButton.IsNull())
		{
			this.browseMoreButton.SetActive(true);
		}
		if (!this.placementsLoaded && !this.loadingPlacements)
		{
			this.LoadFeaturedRows(false);
		}
		else if (this.placementsLoaded)
		{
			for (int i = 0; i < this.rowStates.Length; i++)
			{
				this.RerankIfStale(i);
			}
		}
		this.RefreshScreenState();
	}

	public override void Hide()
	{
		base.Hide();
		ModIOManager.OnModIOCacheRefreshing.RemoveListener(new UnityAction(this.OnModCacheRefreshing));
		ModIOManager.OnModIOCacheRefreshed.RemoveListener(new UnityAction(this.OnModCacheRefreshed));
	}

	private void OnModCacheRefreshing()
	{
		this.RefreshScreenState();
	}

	private void OnModCacheRefreshed()
	{
		this.RefreshScreenState();
	}

	public override void PressButton(CustomMapKeyboardBinding buttonPressed)
	{
		if (Time.time < this.showTime + this.activationTime)
		{
			return;
		}
		GTDev.Log<string>("[CustomMapsFeaturedScreen::PressButton] Is Driver: " + CustomMapsTerminal.IsDriver.ToString() + ", Button Pressed: " + buttonPressed.ToString(), null);
		if (!CustomMapsTerminal.IsDriver)
		{
			return;
		}
		if (buttonPressed == CustomMapKeyboardBinding.browse)
		{
			CustomMapsTerminal.ShowListScreen();
			return;
		}
		if (this.loadingPlacements || this.loadingText.gameObject.activeSelf)
		{
			return;
		}
		if (buttonPressed == CustomMapKeyboardBinding.option3)
		{
			ModIOManager.RefreshUserProfile(delegate(bool result)
			{
				if (result)
				{
					this.Refresh();
				}
			}, false);
			return;
		}
		switch (buttonPressed)
		{
		case CustomMapKeyboardBinding.row1Left:
			this.ChangeRowPage(0, -1);
			return;
		case CustomMapKeyboardBinding.row1Right:
			this.ChangeRowPage(0, 1);
			return;
		case CustomMapKeyboardBinding.row2Left:
			this.ChangeRowPage(1, -1);
			return;
		case CustomMapKeyboardBinding.row2Right:
			this.ChangeRowPage(1, 1);
			return;
		case CustomMapKeyboardBinding.row3Left:
			this.ChangeRowPage(2, -1);
			return;
		case CustomMapKeyboardBinding.row3Right:
			this.ChangeRowPage(2, 1);
			return;
		default:
		{
			int num;
			if (CustomMapsFeaturedScreen.TryGetTileIndex(buttonPressed, out num))
			{
				int num2 = num / Mathf.Max(1, this.modsPerRow);
				int num3 = num % Mathf.Max(1, this.modsPerRow);
				if (num2 < this.rows.Length && num2 < this.rowStates.Length && !this.rows[num2].gallery.IsNull())
				{
					this.rows[num2].gallery.ShowDetailsForEntry(num3);
				}
			}
			return;
		}
		}
	}

	private static bool TryGetTileIndex(CustomMapKeyboardBinding binding, out int tileIndex)
	{
		if (binding >= CustomMapKeyboardBinding.tile1 && binding <= CustomMapKeyboardBinding.tile12)
		{
			tileIndex = binding - CustomMapKeyboardBinding.tile1;
			return true;
		}
		tileIndex = -1;
		return false;
	}

	public void Refresh()
	{
		if (this.loadingPlacements)
		{
			return;
		}
		this.placementsLoaded = false;
		this.LoadFeaturedRows(true);
	}

	private void ChangeRowPage(int rowIndex, int delta)
	{
		if (rowIndex < 0 || rowIndex >= this.rowStates.Length)
		{
			return;
		}
		CustomMapsFeaturedScreen.RowState rowState = this.rowStates[rowIndex];
		if (rowState.loading || rowState.error)
		{
			return;
		}
		int numPages = this.GetNumPages(rowState);
		if (numPages <= 1)
		{
			return;
		}
		rowState.page = Mathf.Clamp(rowState.page + delta, 0, numPages - 1);
		if (this.RerankIfStale(rowIndex))
		{
			return;
		}
		this.RefreshRow(rowIndex);
	}

	private async void LoadFeaturedRows(bool forceRefresh)
	{
		int num = this.loadRequestId + 1;
		this.loadRequestId = num;
		int requestId = num;
		this.loadingPlacements = true;
		this.usingFallbackRows = false;
		this.RefreshScreenState();
		ValueTuple<Error, GamePlacement[]> valueTuple = await ModIOManager.GetGamePlacements(forceRefresh);
		Error item = valueTuple.Item1;
		GamePlacement[] item2 = valueTuple.Item2;
		if (requestId == this.loadRequestId)
		{
			List<GamePlacement> selectedPlacements = new List<GamePlacement>();
			if (!item && !item2.IsNullOrEmpty<GamePlacement>())
			{
				selectedPlacements = (from p in item2
					where p != null && p.Enabled && p.IsFilterPlacement
					orderby p.DisplayPosition
					select p).Take<GamePlacement>(this.rows.Length).ToList<GamePlacement>();
			}
			else if (item)
			{
				GTDev.LogError<string>("[CustomMapsFeaturedScreen::LoadFeaturedRows] Failed to retrieve featured placements from mod.io, falling back to the default rows. Error: " + item.GetMessage(), null);
			}
			if (selectedPlacements.Count == 0 && !this.fallbackRows.IsNullOrEmpty<CustomMapsFeaturedScreen.FallbackRow>())
			{
				this.usingFallbackRows = true;
				int num2 = 0;
				while (num2 < this.fallbackRows.Length && num2 < this.rows.Length)
				{
					CustomMapsFeaturedScreen.FallbackRow fallbackRow = this.fallbackRows[num2];
					selectedPlacements.Add(GamePlacement.CreateLocal(fallbackRow.title, fallbackRow.sort, fallbackRow.timespan, fallbackRow.total, num2 + 1));
					num2++;
				}
			}
			GTDev.Log<string>(string.Format("[CustomMapsFeaturedScreen::LoadFeaturedRows] Showing {0} featured rows", selectedPlacements.Count) + (this.usingFallbackRows ? " (fallback)" : "") + ": " + string.Join(", ", selectedPlacements.Select<GamePlacement, string>((GamePlacement p) => string.Concat(new string[] { p.Name, " [", p.Sort, " ", p.Timespan, "]" }))), null);
			bool flag = await this.IsMostPlayersRowEnabled();
			if (requestId == this.loadRequestId)
			{
				this.rowStates = selectedPlacements.Select<GamePlacement, CustomMapsFeaturedScreen.RowState>((GamePlacement p) => new CustomMapsFeaturedScreen.RowState
				{
					placement = p,
					loading = true
				}).ToArray<CustomMapsFeaturedScreen.RowState>();
				if (flag && this.rows.Length != 0)
				{
					CustomMapsFeaturedScreen.RowState rowState = new CustomMapsFeaturedScreen.RowState();
					rowState.placement = GamePlacement.CreateLocal(this.mostPlayersRowTitle, null, null, this.maxModsPerRow, 1);
					rowState.playerCountRow = true;
					rowState.replacedPlacement = ((this.rowStates.Length != 0) ? this.rowStates[0].placement : null);
					rowState.loading = true;
					if (this.rowStates.Length != 0)
					{
						this.rowStates[0] = rowState;
					}
					else
					{
						this.rowStates = new CustomMapsFeaturedScreen.RowState[] { rowState };
					}
				}
				this.loadingPlacements = false;
				this.RefreshScreenState();
				List<Task> list = new List<Task>(this.rowStates.Length);
				for (int i = 0; i < this.rowStates.Length; i++)
				{
					list.Add(this.LoadRowMods(i, requestId, forceRefresh));
				}
				await Task.WhenAll(list);
				if (requestId == this.loadRequestId)
				{
					this.placementsLoaded = true;
				}
			}
		}
	}

	private async Task LoadRowMods(int rowIndex, int requestId, bool forceRefresh)
	{
		CustomMapsFeaturedScreen.RowState state = this.rowStates[rowIndex];
		GamePlacement placement = state.placement;
		int requestCount = this.GetRequestCount(placement);
		if (state.playerCountRow)
		{
			await this.LoadPlayerCountRowMods(rowIndex, requestId, requestCount, forceRefresh, false);
		}
		else
		{
			ModSearchFilter modSearchFilter = new ModSearchFilter(0, requestCount);
			if (UGCPermissionManager.FeaturedMapsOnly)
			{
				modSearchFilter.AddTag("Featured");
			}
			ValueTuple<Error, ModioPage<Mod>> valueTuple = await ModIOManager.GetPlacementMods(placement, modSearchFilter, forceRefresh);
			Error item = valueTuple.Item1;
			ModioPage<Mod> item2 = valueTuple.Item2;
			if (requestId == this.loadRequestId && rowIndex < this.rowStates.Length && this.rowStates[rowIndex] == state)
			{
				state.mods.Clear();
				state.page = 0;
				state.loading = false;
				state.error = false;
				if (item || item2 == null)
				{
					state.error = true;
					GTDev.LogError<string>("[CustomMapsFeaturedScreen::LoadRowMods] Failed to retrieve mods for featured row '" + placement.Name + "'. Error: " + item.GetMessage(), null);
				}
				else if (item2.Data != null)
				{
					ModId modId;
					ModIOManager.TryGetNewMapsModId(out modId);
					foreach (Mod mod in item2.Data)
					{
						if (mod != null && !(mod.Id == modId))
						{
							state.mods.Add(mod);
						}
					}
				}
				if (base.gameObject.activeInHierarchy)
				{
					this.RefreshRow(rowIndex);
				}
			}
		}
	}

	private async Task<bool> IsMostPlayersRowEnabled()
	{
		float waitStart = Time.realtimeSinceStartup;
		for (;;)
		{
			GorillaServer instance = GorillaServer.Instance;
			if (instance == null || instance.FeatureFlagsReady)
			{
				goto Block_3;
			}
			if (Time.realtimeSinceStartup - waitStart > this.featureFlagsTimeoutSeconds)
			{
				break;
			}
			await Task.Delay(100);
		}
		GTDev.LogWarning<string>("[CustomMapsFeaturedScreen::IsMostPlayersRowEnabled] Timed out waiting on the feature flags; showing the mod.io rows.", null);
		return false;
		Block_3:
		bool flag;
		try
		{
			flag = GorillaServer.Instance != null && GorillaServer.Instance.CheckMostPlayersFrontPageRowEnabled();
		}
		catch (Exception ex)
		{
			GTDev.LogError<string>("[CustomMapsFeaturedScreen::IsMostPlayersRowEnabled] Failed to check the feature flag, showing the mod.io rows: " + ex.Message, null);
			flag = false;
		}
		return flag;
	}

	private int GetRequestCount(GamePlacement placement)
	{
		return Mathf.Clamp((placement.Total > 0) ? placement.Total : this.maxModsPerRow, this.modsPerRow, this.maxModsPerRow);
	}

	private bool RerankIfStale(int rowIndex)
	{
		if (rowIndex < 0 || rowIndex >= this.rowStates.Length)
		{
			return false;
		}
		CustomMapsFeaturedScreen.RowState rowState = this.rowStates[rowIndex];
		if (!rowState.playerCountRow || rowState.loading || rowState.ranking == null || !rowState.ranking.IsStale)
		{
			return false;
		}
		rowState.loading = true;
		this.RefreshRow(rowIndex);
		this.LoadPlayerCountRowMods(rowIndex, this.loadRequestId, this.GetRequestCount(rowState.placement), false, true);
		return true;
	}

	private async Task LoadPlayerCountRowMods(int rowIndex, int requestId, int requestCount, bool forceRefresh, bool reRank = false)
	{
		CustomMapsFeaturedScreen.RowState state = this.rowStates[rowIndex];
		ValueTuple<bool, PlayerCountSort.Ranking> valueTuple = await PlayerCountSort.GetModsByPlayerCount(null, forceRefresh);
		bool item = valueTuple.Item1;
		PlayerCountSort.Ranking item2 = valueTuple.Item2;
		List<Mod> mods = item2.Mods;
		if (requestId == this.loadRequestId && rowIndex < this.rowStates.Length && this.rowStates[rowIndex] == state)
		{
			if (reRank && (!item || mods.Count == 0))
			{
				GTDev.LogWarning<string>("[CustomMapsFeaturedScreen::LoadPlayerCountRowMods] Couldn't re-rank maps by player count, keeping the previous ranking.", null);
				state.loading = false;
				if (base.gameObject.activeInHierarchy)
				{
					this.RefreshRow(rowIndex);
				}
			}
			else if ((!item || mods.Count == 0) && state.replacedPlacement != null)
			{
				GTDev.LogWarning<string>("[CustomMapsFeaturedScreen::LoadPlayerCountRowMods] Couldn't rank maps by player count, falling back to the '" + state.replacedPlacement.Name + "' row.", null);
				state.placement = state.replacedPlacement;
				state.replacedPlacement = null;
				state.playerCountRow = false;
				if (base.gameObject.activeInHierarchy)
				{
					this.RefreshRow(rowIndex);
				}
				await this.LoadRowMods(rowIndex, requestId, forceRefresh);
			}
			else
			{
				state.mods.Clear();
				if (!reRank)
				{
					state.page = 0;
				}
				state.loading = false;
				state.error = !item;
				state.ranking = (item ? item2 : null);
				if (item)
				{
					state.mods.AddRange(mods.Take<Mod>(requestCount));
				}
				if (base.gameObject.activeInHierarchy)
				{
					this.RefreshRow(rowIndex);
				}
			}
		}
	}

	private void RefreshScreenState()
	{
		this.errorText.gameObject.SetActive(false);
		if (this.loadingPlacements || ModIOManager.IsRefreshing())
		{
			this.loadingText.gameObject.SetActive(true);
			for (int i = 0; i < this.rows.Length; i++)
			{
				this.HideRow(i);
			}
			return;
		}
		this.loadingText.gameObject.SetActive(false);
		if (this.rowStates.Length == 0)
		{
			for (int j = 0; j < this.rows.Length; j++)
			{
				this.HideRow(j);
			}
			this.errorText.text = this.failedToRetrieveModsString;
			this.errorText.gameObject.SetActive(true);
			return;
		}
		for (int k = 0; k < this.rows.Length; k++)
		{
			if (k < this.rowStates.Length)
			{
				this.RefreshRow(k);
			}
			else
			{
				this.HideRow(k);
			}
		}
	}

	private void HideRow(int rowIndex)
	{
		CustomMapsFeaturedScreen.FeaturedRowView featuredRowView = this.rows[rowIndex];
		if (featuredRowView == null)
		{
			return;
		}
		if (!featuredRowView.titleText.IsNull())
		{
			featuredRowView.titleText.gameObject.SetActive(false);
		}
		if (!featuredRowView.pageText.IsNull())
		{
			featuredRowView.pageText.gameObject.SetActive(false);
		}
		if (!featuredRowView.leftPageButton.IsNull())
		{
			featuredRowView.leftPageButton.SetActive(false);
		}
		if (!featuredRowView.rightPageButton.IsNull())
		{
			featuredRowView.rightPageButton.SetActive(false);
		}
		if (!featuredRowView.gallery.IsNull())
		{
			featuredRowView.gallery.ResetGallery();
		}
	}

	private void RefreshRow(int rowIndex)
	{
		if (rowIndex < 0 || rowIndex >= this.rows.Length || rowIndex >= this.rowStates.Length)
		{
			return;
		}
		CustomMapsFeaturedScreen.FeaturedRowView featuredRowView = this.rows[rowIndex];
		CustomMapsFeaturedScreen.RowState rowState = this.rowStates[rowIndex];
		if (featuredRowView == null || rowState == null)
		{
			return;
		}
		if (!featuredRowView.titleText.IsNull())
		{
			featuredRowView.titleText.text = rowState.placement.GetTitle(null).ToUpperInvariant();
			featuredRowView.titleText.gameObject.SetActive(true);
		}
		if (!featuredRowView.gallery.IsNull())
		{
			featuredRowView.gallery.ResetGallery();
		}
		if (rowState.loading)
		{
			CustomMapsFeaturedScreen.SetRowPageText(featuredRowView, this.rowLoadingString, true);
			CustomMapsFeaturedScreen.SetRowArrows(featuredRowView, false, false);
			return;
		}
		if (rowState.error)
		{
			CustomMapsFeaturedScreen.SetRowPageText(featuredRowView, this.rowErrorString, true);
			CustomMapsFeaturedScreen.SetRowArrows(featuredRowView, false, false);
			return;
		}
		if (rowState.mods.Count == 0)
		{
			CustomMapsFeaturedScreen.SetRowPageText(featuredRowView, this.noModsAvailableString, true);
			CustomMapsFeaturedScreen.SetRowArrows(featuredRowView, false, false);
			return;
		}
		int numPages = this.GetNumPages(rowState);
		rowState.page = Mathf.Clamp(rowState.page, 0, numPages - 1);
		CustomMapsFeaturedScreen.SetRowPageText(featuredRowView, string.Format("{0}/{1}", rowState.page + 1, numPages), numPages > 1);
		CustomMapsFeaturedScreen.SetRowArrows(featuredRowView, rowState.page > 0, rowState.page < numPages - 1);
		if (featuredRowView.gallery.IsNull())
		{
			return;
		}
		int num = rowState.page * this.modsPerRow;
		int num2 = Mathf.Min(this.modsPerRow, rowState.mods.Count - num);
		List<Mod> range = rowState.mods.GetRange(num, Mathf.Max(0, num2));
		IReadOnlyDictionary<string, ulong> readOnlyDictionary;
		if (!rowState.playerCountRow)
		{
			readOnlyDictionary = null;
		}
		else
		{
			PlayerCountSort.Ranking ranking = rowState.ranking;
			readOnlyDictionary = ((ranking != null) ? ranking.PlayerCounts : null);
		}
		IReadOnlyDictionary<string, ulong> readOnlyDictionary2 = readOnlyDictionary;
		string text;
		if (!featuredRowView.gallery.DisplayGallery(range, this.useMapName, out text, readOnlyDictionary2))
		{
			this.errorText.text = text;
			this.errorText.gameObject.SetActive(true);
		}
	}

	private static void SetRowPageText(CustomMapsFeaturedScreen.FeaturedRowView view, string text, bool visible)
	{
		if (view.pageText.IsNull())
		{
			return;
		}
		view.pageText.text = text;
		view.pageText.gameObject.SetActive(visible);
	}

	private static void SetRowArrows(CustomMapsFeaturedScreen.FeaturedRowView view, bool showLeft, bool showRight)
	{
		if (!view.leftPageButton.IsNull())
		{
			view.leftPageButton.SetActive(showLeft);
		}
		if (!view.rightPageButton.IsNull())
		{
			view.rightPageButton.SetActive(showRight);
		}
	}

	private int GetNumPages(CustomMapsFeaturedScreen.RowState state)
	{
		if (state == null || this.modsPerRow <= 0)
		{
			return 0;
		}
		int num = state.mods.Count / this.modsPerRow;
		if (state.mods.Count % this.modsPerRow > 0)
		{
			num++;
		}
		return num;
	}

	[SerializeField]
	private TMP_Text loadingText;

	[SerializeField]
	private TMP_Text errorText;

	[SerializeField]
	private GameObject browseMoreButton;

	[SerializeField]
	private CustomMapsFeaturedScreen.FeaturedRowView[] rows = new CustomMapsFeaturedScreen.FeaturedRowView[3];

	[Tooltip("Tiles shown per row page. Must match the number of tiles in each row gallery.")]
	[SerializeField]
	private int modsPerRow = 4;

	[Tooltip("Upper bound for the number of mods requested per row, regardless of the placement's configured total.")]
	[SerializeField]
	private int maxModsPerRow = 20;

	[SerializeField]
	private bool useMapName = true;

	[SerializeField]
	private string mostPlayersRowTitle = "MOST PLAYERS";

	[Tooltip("How long the front page waits on the feature flags to decide whether the top row is the MOST PLAYERS row.")]
	[SerializeField]
	private float featureFlagsTimeoutSeconds = 5f;

	[SerializeField]
	private string rowLoadingString = "LOADING...";

	[SerializeField]
	private string rowErrorString = "FAILED TO LOAD";

	[SerializeField]
	private string noModsAvailableString = "NO MAPS AVAILABLE";

	[SerializeField]
	private string failedToRetrieveModsString = "FAILED TO RETRIEVE MAPS FROM MOD.IO \nPRESS THE 'REFRESH' BUTTON TO RETRY";

	[Tooltip("Used when mod.io returns no enabled placements (or the request fails). Mirrors the default mod.io Featured page rows.")]
	[SerializeField]
	private CustomMapsFeaturedScreen.FallbackRow[] fallbackRows = new CustomMapsFeaturedScreen.FallbackRow[]
	{
		new CustomMapsFeaturedScreen.FallbackRow
		{
			title = "TRENDING",
			sort = "-downloads_today",
			timespan = "all_time"
		},
		new CustomMapsFeaturedScreen.FallbackRow
		{
			title = "TOP RATED",
			sort = "-ratings_weighted_aggregate",
			timespan = "year"
		},
		new CustomMapsFeaturedScreen.FallbackRow
		{
			title = "RECENTLY ADDED",
			sort = "-date_live",
			timespan = "all_time"
		}
	};

	private CustomMapsFeaturedScreen.RowState[] rowStates = Array.Empty<CustomMapsFeaturedScreen.RowState>();

	private bool loadingPlacements;

	private bool placementsLoaded;

	private bool usingFallbackRows;

	private int loadRequestId;

	[Serializable]
	public class FeaturedRowView
	{
		public TMP_Text titleText;

		public TMP_Text pageText;

		public CustomMapsGalleryView gallery;

		public GameObject leftPageButton;

		public GameObject rightPageButton;
	}

	[Serializable]
	public class FallbackRow
	{
		public string title = "TRENDING";

		public string sort = "-downloads_today";

		public string timespan = "all_time";

		public int total = 20;
	}

	private class RowState
	{
		public GamePlacement placement;

		public bool playerCountRow;

		public GamePlacement replacedPlacement;

		public PlayerCountSort.Ranking ranking;

		public readonly List<Mod> mods = new List<Mod>();

		public int page;

		public bool loading;

		public bool error;
	}
}
