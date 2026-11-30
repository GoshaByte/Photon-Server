using System;
using System.Collections.Generic;
using GorillaNetworking;
using GorillaTagScripts.VirtualStumpCustomMaps;
using GorillaTagScripts.VirtualStumpCustomMaps.UI;
using Modio;
using Modio.Mods;
using Modio.Users;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Virtual Stump/Custom Maps Dev Terminal")]
public class CustomMapsDevTerminal : CustomMapsTerminalScreen
{
	public bool IsAvailable
	{
		get
		{
			return this.isAvailable;
		}
	}

	public override void Initialize()
	{
	}

	public override void Show()
	{
		this.isShown = true;
		this.showTime = Time.time;
		this.ShowBrowseScreen();
		this.statusMessage = "";
		this.displayedPage = -1;
		this.UpdateVisibility();
		this.Redraw();
	}

	public override void Hide()
	{
		this.isShown = false;
		this.showTime = 0f;
		this.UpdateVisibility();
	}

	private void Awake()
	{
		if (this.detailsThumbnail != null)
		{
			this.defaultThumbnail = this.detailsThumbnail.sprite;
		}
		if (this.detailsWatchText != null)
		{
			this.detailsWatchText.overflowMode = TextOverflowModes.Overflow;
		}
		if (this.watchText != null)
		{
			this.watchText.overflowMode = TextOverflowModes.Overflow;
		}
		this.ShowBrowseScreen();
		this.UpdateVisibility();
		CustomMapDevWatchMode.OnWatchStarted.AddListener(new UnityAction<ModId>(this.ForwardWatchStarted));
		CustomMapDevWatchMode.OnWatchStopped.AddListener(new UnityAction<ModId>(this.ForwardWatchStopped));
		CustomMapDevWatchMode.OnReturnToPositionChanged.AddListener(new UnityAction<bool>(this.ForwardReturnToPositionChanged));
	}

	private void OnDestroy()
	{
		CustomMapDevWatchMode.OnWatchStarted.RemoveListener(new UnityAction<ModId>(this.ForwardWatchStarted));
		CustomMapDevWatchMode.OnWatchStopped.RemoveListener(new UnityAction<ModId>(this.ForwardWatchStopped));
		CustomMapDevWatchMode.OnReturnToPositionChanged.RemoveListener(new UnityAction<bool>(this.ForwardReturnToPositionChanged));
	}

	private void ForwardWatchStarted(ModId modId)
	{
		UnityEvent<long> unityEvent = this.onWatchStarted;
		if (unityEvent == null)
		{
			return;
		}
		unityEvent.Invoke(modId._id);
	}

	private void ForwardWatchStopped(ModId modId)
	{
		UnityEvent<long> unityEvent = this.onWatchStopped;
		if (unityEvent == null)
		{
			return;
		}
		unityEvent.Invoke(modId._id);
	}

	private void ForwardReturnToPositionChanged(bool _enabled)
	{
		UnityEvent<bool> unityEvent = this.onReturnToPositionChanged;
		if (unityEvent == null)
		{
			return;
		}
		unityEvent.Invoke(_enabled);
	}

	private void OnEnable()
	{
		CustomMapManager.OnMapLoadStatusChanged.AddListener(new UnityAction<MapLoadStatus, int, string>(this.OnMapLoadStatusChanged));
		CustomMapManager.OnMapLoadComplete.AddListener(new UnityAction<bool>(this.OnMapLoadComplete));
		CustomMapManager.OnMapUnloadComplete.AddListener(new UnityAction(this.OnMapUnloadComplete));
		CustomMapManager.OnRoomMapChanged.AddListener(new UnityAction<ModId>(this.OnRoomMapChanged));
		ModIOManager.OnModIOLoggedIn.AddListener(new UnityAction(this.OnModIOLoggedIn));
		ModIOManager.OnModIOLoggedOut.AddListener(new UnityAction(this.OnModIOLoggedOut));
		ModIOManager.OnModIOUserChanged.AddListener(new UnityAction<User>(this.OnModIOUserChanged));
		CustomMapDevWatchMode.OnWatchStarted.AddListener(new UnityAction<ModId>(this.OnWatchChanged));
		CustomMapDevWatchMode.OnWatchStopped.AddListener(new UnityAction<ModId>(this.OnWatchChanged));
		CustomMapDevWatchMode.OnReturnToPositionChanged.AddListener(new UnityAction<bool>(this.OnReturnToPositionChanged));
		UGCPermissionManager.SubscribeToUGCEnabled(new Action(this.OnUGCAccessChanged));
		UGCPermissionManager.SubscribeToUGCDisabled(new Action(this.OnUGCAccessChanged));
		this.RefreshAvailability(false);
	}

	private void OnDisable()
	{
		CustomMapManager.OnMapLoadStatusChanged.RemoveListener(new UnityAction<MapLoadStatus, int, string>(this.OnMapLoadStatusChanged));
		CustomMapManager.OnMapLoadComplete.RemoveListener(new UnityAction<bool>(this.OnMapLoadComplete));
		CustomMapManager.OnMapUnloadComplete.RemoveListener(new UnityAction(this.OnMapUnloadComplete));
		CustomMapManager.OnRoomMapChanged.RemoveListener(new UnityAction<ModId>(this.OnRoomMapChanged));
		ModIOManager.OnModIOLoggedIn.RemoveListener(new UnityAction(this.OnModIOLoggedIn));
		ModIOManager.OnModIOLoggedOut.RemoveListener(new UnityAction(this.OnModIOLoggedOut));
		ModIOManager.OnModIOUserChanged.RemoveListener(new UnityAction<User>(this.OnModIOUserChanged));
		CustomMapDevWatchMode.OnWatchStarted.RemoveListener(new UnityAction<ModId>(this.OnWatchChanged));
		CustomMapDevWatchMode.OnWatchStopped.RemoveListener(new UnityAction<ModId>(this.OnWatchChanged));
		CustomMapDevWatchMode.OnReturnToPositionChanged.RemoveListener(new UnityAction<bool>(this.OnReturnToPositionChanged));
		UGCPermissionManager.UnsubscribeFromUGCEnabled(new Action(this.OnUGCAccessChanged));
		UGCPermissionManager.UnsubscribeFromUGCDisabled(new Action(this.OnUGCAccessChanged));
		CustomMapNetworkJoinTrigger.SuppressJoins = false;
		this.refreshRequestId++;
		this.isRefreshing = false;
		this.isShown = false;
		this.SetAvailable(false);
	}

	private static bool MeetsEntryRequirements()
	{
		return !UGCPermissionManager.IsUGCDisabled && CustomMapsDevTerminal.IsLinkedToModIO();
	}

	private static bool IsLinkedToModIO()
	{
		return ModIOManager.IsLoggedIn() && !ModIOManager.IsLoggingOut() && ModIOManager.GetLastAuthMethod() == ModIOManager.ModIOAuthMethod.LinkedAccount;
	}

	private async void RefreshAvailability(bool forceRefresh)
	{
		int num = this.refreshRequestId + 1;
		this.refreshRequestId = num;
		int requestId = num;
		if (!CustomMapsDevTerminal.MeetsEntryRequirements())
		{
			this.ownMaps.Clear();
			this.isRefreshing = false;
			this.SetAvailable(false);
			CustomMapDevWatchMode.StopWatching();
		}
		else
		{
			this.isRefreshing = true;
			this.Redraw();
			ValueTuple<Error, List<Mod>> valueTuple = await ModIOManager.GetCurrentUserMaps(forceRefresh);
			Error item = valueTuple.Item1;
			List<Mod> item2 = valueTuple.Item2;
			if (!(this == null) && requestId == this.refreshRequestId)
			{
				this.isRefreshing = false;
				if (!CustomMapsDevTerminal.MeetsEntryRequirements())
				{
					this.ownMaps.Clear();
					this.SetAvailable(false);
					CustomMapDevWatchMode.StopWatching();
				}
				else if (item)
				{
					if (this.isAvailable)
					{
						this.statusMessage = "COULDN'T REFRESH YOUR MAPS: " + item.GetMessage();
						this.Redraw();
					}
				}
				else
				{
					ModId selectedMapId = this.GetSelectedMapId();
					this.ownMaps.Clear();
					this.ownMaps.AddRange(item2);
					this.ownMaps.Sort((Mod a, Mod b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
					this.selectedIndex = Mathf.Clamp(this.selectedIndex, 0, Mathf.Max(0, this.ownMaps.Count - 1));
					for (int i = 0; i < this.ownMaps.Count; i++)
					{
						if (this.ownMaps[i].Id == selectedMapId)
						{
							this.selectedIndex = i;
							break;
						}
					}
					this.currentPage = Mathf.Clamp(this.currentPage, 0, this.PageCount - 1);
					if (this.showingDetails && !this.ContainsMap(selectedMapId))
					{
						this.ShowBrowseScreen();
					}
					this.detailsLogoMapId = ModId.Null;
					if (CustomMapDevWatchMode.IsWatching && !this.ContainsMap(CustomMapDevWatchMode.WatchedMapId))
					{
						CustomMapDevWatchMode.StopWatching();
					}
					this.statusMessage = "";
					this.SetAvailable(this.ownMaps.Count > 0);
					this.displayedPage = -1;
					this.Redraw();
				}
			}
		}
	}

	private void SetAvailable(bool available)
	{
		this.isAvailable = available;
		this.UpdateVisibility();
		if (!available && this.isShown)
		{
			CustomMapsTerminal.OnDevScreenUnavailable();
		}
	}

	private void UpdateVisibility()
	{
		bool flag = this.isShown && this.isAvailable;
		this.isVisible = flag;
		if (this.contentRoot != null && this.contentRoot.activeSelf != flag)
		{
			this.contentRoot.SetActive(flag);
		}
		if (!flag)
		{
			this.displayedPage = -1;
		}
	}

	public override void PressButton(CustomMapKeyboardBinding pressedButton)
	{
		if (pressedButton == CustomMapKeyboardBinding.dev)
		{
			CustomMapsTerminal.ToggleDevScreen();
			return;
		}
		if (!this.isVisible || Time.time < this.showTime + this.activationTime)
		{
			return;
		}
		if (!CustomMapsTerminal.IsDriver)
		{
			return;
		}
		if (pressedButton == CustomMapKeyboardBinding.option3)
		{
			this.ManualRefresh();
			return;
		}
		if (this.showingDetails)
		{
			switch (pressedButton)
			{
			case CustomMapKeyboardBinding.enter:
				this.LoadOrUnload();
				return;
			case CustomMapKeyboardBinding.option1:
				this.ToggleWatch();
				return;
			case CustomMapKeyboardBinding.option2:
				CustomMapDevWatchMode.SetReturnToPosition(!CustomMapDevWatchMode.ReturnToPosition);
				break;
			default:
				if (pressedButton == CustomMapKeyboardBinding.goback)
				{
					this.ShowBrowseScreen();
					this.statusMessage = "";
					this.Redraw();
					return;
				}
				break;
			}
			return;
		}
		int num;
		if (CustomMapsListScreen.TryGetTileIndex(pressedButton, out num))
		{
			this.OpenDetailsForTile(num);
			return;
		}
		if (pressedButton == CustomMapKeyboardBinding.up)
		{
			this.ChangePage(-1);
			return;
		}
		if (pressedButton != CustomMapKeyboardBinding.down)
		{
			return;
		}
		this.ChangePage(1);
	}

	private void OpenDetailsForTile(int tileIndex)
	{
		int num = this.currentPage * this.MapsPerPage + tileIndex;
		if (tileIndex < 0 || num >= this.ownMaps.Count)
		{
			return;
		}
		this.selectedIndex = num;
		this.statusMessage = "";
		this.ShowDetailsScreen();
		this.Redraw();
	}

	private void ShowBrowseScreen()
	{
		this.showingDetails = false;
		if (this.detailsScreen != null)
		{
			this.detailsScreen.SetActive(false);
		}
		if (this.browseScreen != null)
		{
			this.browseScreen.SetActive(true);
		}
	}

	private void ShowDetailsScreen()
	{
		this.showingDetails = true;
		if (this.browseScreen != null)
		{
			this.browseScreen.SetActive(false);
		}
		if (this.detailsScreen != null)
		{
			this.detailsScreen.SetActive(true);
		}
		this.showTime = Time.time;
	}

	private void ChangePage(int delta)
	{
		int pageCount = this.PageCount;
		if (pageCount <= 1)
		{
			return;
		}
		this.currentPage = (this.currentPage + delta + pageCount) % pageCount;
		this.statusMessage = "";
		this.Redraw();
	}

	private void LoadOrUnload()
	{
		string text;
		if (!this.CanChangeMap(out text))
		{
			this.statusMessage = text;
			this.Redraw();
			return;
		}
		if (CustomMapLoader.IsMapLoaded() || CustomMapManager.IsLoading())
		{
			if (!CustomMapManager.CanUnloadSharedMap())
			{
				this.statusMessage = "ALL PLAYERS MUST BE IN THE TENT BEFORE UNLOADING THE MAP.";
				this.Redraw();
				return;
			}
			VirtualStumpSerializer.Instance.UnloadMapSynced();
			this.statusMessage = "UNLOADING MAP...";
			this.Redraw();
			return;
		}
		else
		{
			Mod selectedMap = this.GetSelectedMap();
			if (selectedMap == null)
			{
				return;
			}
			if (NetworkSystem.Instance.InRoom && !NetworkSystem.Instance.SessionIsPrivate)
			{
				NetworkSystem.Instance.ReturnToSinglePlayer();
			}
			CustomMapNetworkJoinTrigger.SuppressJoins = true;
			GTMapLoadOrigin gtmapLoadOrigin = new GTMapLoadOrigin
			{
				Terminal = GTMapTerminal.tent,
				Page = GTMapTerminalPage.dev
			};
			VirtualStumpSerializer.Instance.LoadMapSynced(selectedMap.Id, GTMapLoadSource.dev_terminal, gtmapLoadOrigin);
			this.statusMessage = "LOADING " + CustomMapsDevTerminal.FormatMapName(selectedMap) + "...";
			this.Redraw();
			return;
		}
	}

	private bool CanChangeMap(out string reason)
	{
		reason = "";
		if (VirtualStumpSerializer.Instance == null)
		{
			reason = "MAP LOADING IS NOT AVAILABLE RIGHT NOW";
			return false;
		}
		if (CustomMapManager.IsUnloading())
		{
			reason = "WAIT FOR THE CURRENT MAP TO FINISH UNLOADING";
			return false;
		}
		if (!CustomMapsTerminal.IsLocalOnly && CustomMapsTerminal.IsLocked() && !CustomMapsTerminal.IsDriver)
		{
			reason = "THE MAP TERMINAL IS IN USE BY " + CustomMapsTerminal.GetDriverNickname();
			return false;
		}
		return true;
	}

	private void ToggleWatch()
	{
		Mod selectedMap = this.GetSelectedMap();
		if (selectedMap == null)
		{
			return;
		}
		if (CustomMapDevWatchMode.IsWatchingMap(selectedMap.Id))
		{
			CustomMapDevWatchMode.StopWatching();
			this.statusMessage = "WATCH MODE OFF";
		}
		else
		{
			CustomMapDevWatchMode.StartWatching(selectedMap.Id);
			this.statusMessage = "WATCHING " + CustomMapsDevTerminal.FormatMapName(selectedMap);
		}
		this.Redraw();
	}

	private void ManualRefresh()
	{
		if (this.isRefreshing)
		{
			return;
		}
		if (Time.time < this.lastManualRefreshTime + this.refreshCooldown)
		{
			this.statusMessage = "PLEASE WAIT BEFORE REFRESHING AGAIN";
			this.Redraw();
			return;
		}
		this.lastManualRefreshTime = Time.time;
		this.RefreshAvailability(true);
	}

	private int MapsPerPage
	{
		get
		{
			if (!(this.mapGallery != null))
			{
				return 1;
			}
			return Mathf.Max(1, this.mapGallery.TileCount);
		}
	}

	private int PageCount
	{
		get
		{
			return Mathf.Max(1, Mathf.CeilToInt((float)this.ownMaps.Count / (float)this.MapsPerPage));
		}
	}

	private void Redraw()
	{
		if (!this.isVisible)
		{
			return;
		}
		if (this.showingDetails)
		{
			this.RedrawDetails();
			return;
		}
		this.RedrawBrowse();
	}

	private void RedrawBrowse()
	{
		if (this.displayedPage != this.currentPage)
		{
			this.ShowCurrentPage();
		}
		if (this.titleText != null)
		{
			this.titleText.text = "MY MAPS - " + ModIOManager.GetCurrentUsername().ToUpperInvariant();
		}
		if (this.watchText != null)
		{
			this.watchText.text = this.BuildWatchText();
		}
		if (this.pageText != null)
		{
			this.pageText.text = this.BuildPageText();
		}
		if (this.loadingText != null)
		{
			bool flag = this.isRefreshing && this.ownMaps.Count == 0;
			this.loadingText.gameObject.SetActive(flag);
		}
	}

	private void RedrawDetails()
	{
		Mod selectedMap = this.GetSelectedMap();
		if (selectedMap == null)
		{
			this.ShowBrowseScreen();
			this.RedrawBrowse();
			return;
		}
		if (this.detailsLogoMapId != selectedMap.Id)
		{
			this.RequestDetailsLogoAndPlayerCount(selectedMap);
		}
		bool flag = CustomMapDevWatchMode.IsWatchingMap(selectedMap.Id);
		string text = (CustomMapDevWatchMode.ReturnToPosition ? "ON" : "OFF");
		CustomMapsDevTerminal.SetText(this.detailsNameText, CustomMapsDevTerminal.FormatMapName(selectedMap));
		CustomMapsDevTerminal.SetText(this.detailsCreatorText, (selectedMap.Creator != null) ? selectedMap.Creator.Username : "");
		CustomMapsDevTerminal.SetText(this.detailsStatusText, CustomMapsDevTerminal.BuildMapStatus(selectedMap));
		CustomMapsDevTerminal.SetText(this.detailsWatchText, flag ? ("WATCHING\nRETURN TO POS: " + text) : ("NOT WATCHING\nRETURN TO POS: " + text));
		string text2 = this.BuildProgressText();
		bool flag2 = !string.IsNullOrEmpty(text2);
		CustomMapsDevTerminal.SetText(this.detailsMessageText, text2);
		if (this.detailsMessageText != null)
		{
			this.detailsMessageText.gameObject.SetActive(flag2);
		}
		CustomMapsDevTerminal.SetText(this.detailsDescriptionText, selectedMap.Description ?? "");
		if (this.detailsDescriptionText != null)
		{
			this.detailsDescriptionText.gameObject.SetActive(!flag2);
		}
		if (this.loadButton != null)
		{
			this.loadButton.SetButtonText((CustomMapLoader.IsMapLoaded() || CustomMapManager.IsLoading()) ? "UNLOAD" : "LOAD");
		}
		if (this.watchButton != null)
		{
			this.watchButton.SetButtonText(flag ? "STOP WATCH" : "WATCH");
			this.watchButton.SetButtonActive(flag);
		}
		if (this.returnToPositionButton != null)
		{
			this.returnToPositionButton.SetButtonText("RETURN TO POSITION");
			this.returnToPositionButton.SetButtonActive(CustomMapDevWatchMode.ReturnToPosition);
		}
	}

	private async void RequestDetailsLogoAndPlayerCount(Mod map)
	{
		this.detailsLogoMapId = map.Id;
		if (this.detailsPlayerCountText != null)
		{
			this.detailsPlayerCountText.text = "-";
			PlayerCountHelper.GetPlayerCount(map, delegate(string count)
			{
				if (this != null && this.detailsLogoMapId == map.Id && this.detailsPlayerCountText != null)
				{
					this.detailsPlayerCountText.text = count;
				}
			}, null);
		}
		if (!(this.detailsThumbnail == null))
		{
			this.detailsThumbnail.sprite = this.defaultThumbnail;
			ValueTuple<Error, Texture2D> valueTuple = await ModIOManager.GetModLogo(map, null);
			Error item = valueTuple.Item1;
			Texture2D item2 = valueTuple.Item2;
			if (!(this == null) && !(this.detailsLogoMapId != map.Id) && !item && !(item2 == null))
			{
				this.detailsThumbnail.sprite = Sprite.Create(item2, new Rect(0f, 0f, 320f, 180f), new Vector2(0.5f, 0.5f));
			}
		}
	}

	private void ShowCurrentPage()
	{
		this.displayedPage = this.currentPage;
		if (this.mapGallery == null)
		{
			return;
		}
		this.pageMaps.Clear();
		int num = this.currentPage * this.MapsPerPage;
		int num2 = Mathf.Min(num + this.MapsPerPage, this.ownMaps.Count);
		for (int i = num; i < num2; i++)
		{
			this.pageMaps.Add(this.ownMaps[i]);
		}
		this.mapGallery.ResetGallery();
		string text;
		if (!this.mapGallery.DisplayGallery(this.pageMaps, true, out text, null))
		{
			this.statusMessage = text;
		}
	}

	private string BuildWatchText()
	{
		string text = (CustomMapDevWatchMode.ReturnToPosition ? "ON" : "OFF");
		if (!CustomMapDevWatchMode.IsWatching)
		{
			return "WATCH: OFF\nRETURN TO POS: " + text;
		}
		Mod mod = this.FindMap(CustomMapDevWatchMode.WatchedMapId);
		string text2 = ((mod != null) ? CustomMapsDevTerminal.FormatMapName(mod) : CustomMapDevWatchMode.WatchedMapId.ToString());
		return "WATCHING: " + text2 + "\nRETURN TO POS: " + text;
	}

	private string BuildPageText()
	{
		return string.Format("PAGE {0}/{1}", this.currentPage + 1, this.PageCount);
	}

	private string BuildProgressText()
	{
		if (!string.IsNullOrEmpty(this.statusMessage))
		{
			return this.statusMessage;
		}
		if (this.isRefreshing)
		{
			return "REFRESHING YOUR MAPS...";
		}
		switch (CustomMapManager.CurrentLoadStatus)
		{
		case MapLoadStatus.Downloading:
		case MapLoadStatus.Loading:
		case MapLoadStatus.Installing:
			return CustomMapManager.CurrentLoadStatus.ToString().ToUpperInvariant() + ": " + string.Format("{0}%", CustomMapManager.CurrentLoadProgress);
		case MapLoadStatus.Unloading:
			return "UNLOADING...";
		case MapLoadStatus.Error:
			return CustomMapManager.CurrentLoadMessage;
		default:
			return "";
		}
	}

	private static string BuildMapStatus(Mod map)
	{
		if (CustomMapLoader.IsMapLoaded(map.Id))
		{
			return "LOADED";
		}
		if (CustomMapManager.IsLoading(map.Id))
		{
			return "LOADING";
		}
		if (map.File == null)
		{
			return "NOT DOWNLOADED";
		}
		switch (map.File.State)
		{
		case ModFileState.Queued:
			if (!ModInstallationManagement.DoesModNeedUpdate(map))
			{
				return "NOT DOWNLOADED";
			}
			return "NEEDS UPDATE";
		case ModFileState.Downloading:
		case ModFileState.Updating:
			return "DOWNLOADING";
		case ModFileState.Downloaded:
		case ModFileState.Installing:
			return "INSTALLING";
		case ModFileState.Installed:
			return "DOWNLOADED";
		case ModFileState.Uninstalling:
			return "UNINSTALLING";
		case ModFileState.FileOperationFailed:
			return "DOWNLOAD FAILED";
		default:
			return "NOT DOWNLOADED";
		}
	}

	private static void SetText(TMP_Text text, string value)
	{
		if (text != null)
		{
			text.text = value;
		}
	}

	private static string FormatMapName(Mod map)
	{
		string text = (string.IsNullOrEmpty(map.Name) ? map.Id.ToString() : map.Name);
		if (text.Length > 25)
		{
			text = text.Substring(0, 22) + "...";
		}
		return text.Replace("<", "").Replace(">", "").ToUpperInvariant();
	}

	private Mod GetSelectedMap()
	{
		if (this.selectedIndex < 0 || this.selectedIndex >= this.ownMaps.Count)
		{
			return null;
		}
		return this.ownMaps[this.selectedIndex];
	}

	private ModId GetSelectedMapId()
	{
		Mod selectedMap = this.GetSelectedMap();
		if (selectedMap == null)
		{
			return ModId.Null;
		}
		return selectedMap.Id;
	}

	private Mod FindMap(ModId modId)
	{
		foreach (Mod mod in this.ownMaps)
		{
			if (mod.Id == modId)
			{
				return mod;
			}
		}
		return null;
	}

	private bool ContainsMap(ModId modId)
	{
		return this.FindMap(modId) != null;
	}

	private void OnUGCAccessChanged()
	{
		this.RefreshAvailability(false);
	}

	private void OnModIOLoggedIn()
	{
		this.RefreshAvailability(false);
	}

	private void OnModIOLoggedOut()
	{
		this.RefreshAvailability(false);
	}

	private void OnModIOUserChanged(User user)
	{
		this.RefreshAvailability(false);
	}

	private void OnMapLoadStatusChanged(MapLoadStatus status, int progress, string message)
	{
		this.statusMessage = "";
		this.Redraw();
	}

	private void OnMapLoadComplete(bool success)
	{
		this.statusMessage = "";
		this.Redraw();
	}

	private void OnMapUnloadComplete()
	{
		this.statusMessage = "";
		this.Redraw();
	}

	private void OnRoomMapChanged(ModId roomMapId)
	{
		this.Redraw();
	}

	private void OnWatchChanged(ModId modId)
	{
		this.Redraw();
	}

	private void OnReturnToPositionChanged(bool enabled)
	{
		this.Redraw();
	}

	[Tooltip("Everything visible on the Dev page.")]
	[SerializeField]
	private GameObject contentRoot;

	[Header("Browse screen (gallery of the player's maps)")]
	[SerializeField]
	private GameObject browseScreen;

	[SerializeField]
	private CustomMapsGalleryView mapGallery;

	[SerializeField]
	private TMP_Text titleText;

	[Tooltip("Watch mode and Return To Position state.")]
	[SerializeField]
	private TMP_Text watchText;

	[SerializeField]
	private TMP_Text pageText;

	[SerializeField]
	private TMP_Text loadingText;

	[Header("Details screen (one map, opened from a gallery tile)")]
	[SerializeField]
	private GameObject detailsScreen;

	[SerializeField]
	private SpriteRenderer detailsThumbnail;

	[SerializeField]
	private TMP_Text detailsNameText;

	[SerializeField]
	private TMP_Text detailsCreatorText;

	[SerializeField]
	private TMP_Text detailsDescriptionText;

	[SerializeField]
	private TMP_Text detailsStatusText;

	[Tooltip("Watch mode state for this map.")]
	[SerializeField]
	private TMP_Text detailsWatchText;

	[Tooltip("Load progress and messages; replaces the description while shown.")]
	[SerializeField]
	private TMP_Text detailsMessageText;

	[SerializeField]
	private TMP_Text detailsPlayerCountText;

	[SerializeField]
	private CustomMapsScreenButton loadButton;

	[SerializeField]
	private CustomMapsScreenButton watchButton;

	[SerializeField]
	private CustomMapsScreenButton returnToPositionButton;

	[Tooltip("Minimum seconds between refreshes from the refresh button; the list crawls every page of /me/mods.")]
	[SerializeField]
	private float refreshCooldown = 5f;

	[Header("Watch mode events")]
	[SerializeField]
	private UnityEvent<long> onWatchStarted = new UnityEvent<long>();

	[SerializeField]
	private UnityEvent<long> onWatchStopped = new UnityEvent<long>();

	[SerializeField]
	private UnityEvent<bool> onReturnToPositionChanged = new UnityEvent<bool>();

	private const int MaxMapNameLength = 25;

	private readonly List<Mod> ownMaps = new List<Mod>();

	private readonly List<Mod> pageMaps = new List<Mod>();

	private int selectedIndex;

	private int currentPage;

	private int displayedPage = -1;

	private bool showingDetails;

	private bool isShown;

	private ModId detailsLogoMapId = ModId.Null;

	private Sprite defaultThumbnail;

	private const float LogoWidth = 320f;

	private const float LogoHeight = 180f;

	private int refreshRequestId;

	private bool isRefreshing;

	private bool isAvailable;

	private bool isVisible;

	private float lastManualRefreshTime = float.MinValue;

	private string statusMessage = "";
}
