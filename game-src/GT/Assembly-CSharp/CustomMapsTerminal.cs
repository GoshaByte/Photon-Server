using System;
using System.Collections.Generic;
using GorillaNetworking;
using GorillaTagScripts.VirtualStumpCustomMaps;
using Modio.Mods;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Virtual Stump/Custom Maps Terminal")]
public class CustomMapsTerminal : MonoBehaviour
{
	public static int LocalPlayerID
	{
		get
		{
			return NetworkSystem.Instance.LocalPlayer.ActorNumber;
		}
	}

	public static long LocalModDetailsID
	{
		get
		{
			return CustomMapsTerminal.localModDetailsID;
		}
	}

	public static int CurrentScreen
	{
		get
		{
			return (int)CustomMapsTerminal.localCurrentScreen;
		}
	}

	public static CustomMapsTerminal.ScreenType PreviousScreen
	{
		get
		{
			return CustomMapsTerminal.previousScreen;
		}
	}

	public static bool IsDriver
	{
		get
		{
			return CustomMapsTerminal.localDriverID == CustomMapsTerminal.LocalPlayerID;
		}
	}

	public static bool IsLocalOnly
	{
		get
		{
			return !NetworkSystem.Instance.InRoom || (!NetworkSystem.Instance.SessionIsPrivate && !ZoneManagement.IsInZone(GTZone.customMaps));
		}
	}

	public bool IsTentTerminal
	{
		get
		{
			return this.isTentTerminal;
		}
	}

	private static bool? TentTerminalAllowed()
	{
		NetworkSystem networkSystem = NetworkSystem.Instance;
		if (networkSystem == null)
		{
			return new bool?(false);
		}
		if (networkSystem.InRoom)
		{
			return new bool?(networkSystem.SessionIsPrivate);
		}
		if (networkSystem.netState == NetSystemState.Connecting || networkSystem.netState == NetSystemState.Disconnecting || CustomMapManager.WaitingForRoomJoin)
		{
			return null;
		}
		return new bool?(false);
	}

	private static bool IsSwitchingRooms()
	{
		if (!CustomMapManager.WaitingForRoomJoin && (!(NetworkSystem.Instance != null) || !NetworkSystem.Instance.InRoom || !VirtualStumpSerializer.IsWaitingForRoomInit()))
		{
			CustomMapsTerminal.roomSwitchStartTime = -1f;
			return false;
		}
		if (CustomMapsTerminal.roomSwitchStartTime < 0f)
		{
			CustomMapsTerminal.roomSwitchStartTime = Time.unscaledTime;
		}
		return Time.unscaledTime - CustomMapsTerminal.roomSwitchStartTime < 15f;
	}

	private static bool HasFeaturedScreen
	{
		get
		{
			return CustomMapsTerminal.hasInstance && CustomMapsTerminal.instance.modFeaturedScreen != null;
		}
	}

	private static CustomMapsTerminal.ScreenType DefaultBrowseScreen
	{
		get
		{
			if (!CustomMapsTerminal.HasFeaturedScreen)
			{
				return CustomMapsTerminal.ScreenType.AvailableMods;
			}
			return CustomMapsTerminal.ScreenType.FeaturedMods;
		}
	}

	private static void ShowFeaturedScreenOrGallery()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		if (CustomMapsTerminal.HasFeaturedScreen)
		{
			CustomMapsTerminal.instance.modListScreen.Hide();
			CustomMapsTerminal.instance.modFeaturedScreen.Show();
			return;
		}
		if (CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.FeaturedMods)
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.AvailableMods;
		}
		if (CustomMapsTerminal.previousScreen == CustomMapsTerminal.ScreenType.FeaturedMods)
		{
			CustomMapsTerminal.previousScreen = CustomMapsTerminal.ScreenType.AvailableMods;
		}
		CustomMapsTerminal.instance.modListScreen.Show();
	}

	private void Awake()
	{
		if (!CustomMapsTerminal.hasInstance || !this.isTentTerminal)
		{
			CustomMapsTerminal.instance = this;
			CustomMapsTerminal.hasInstance = true;
		}
	}

	private void Start()
	{
		if (CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.Invalid)
		{
			CustomMapsTerminal.localDriverID = -2;
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.TerminalControlPrompt;
			CustomMapsTerminal.previousScreen = CustomMapsTerminal.ScreenType.TerminalControlPrompt;
		}
		this.controlAccessScreen.Show();
		this.detailsAccessScreen.Show();
		this.modListScreen.Hide();
		CustomMapsFeaturedScreen customMapsFeaturedScreen = this.modFeaturedScreen;
		if (customMapsFeaturedScreen != null)
		{
			customMapsFeaturedScreen.Hide();
		}
		this.modDetailsScreen.Hide();
		if (this.devScreen != null)
		{
			this.devScreen.Hide();
		}
		ModIOManager.OnModIOLoggedIn.AddListener(new UnityAction(this.OnModIOLoggedIn));
		ModIOManager.OnModIOLoggedOut.AddListener(new UnityAction(this.OnModIOLoggedOut));
		NetworkSystem.Instance.OnMultiplayerStarted += this.OnJoinedRoom;
		NetworkSystem.Instance.OnReturnedToSinglePlayer += this.OnReturnedToSinglePlayer;
		if (this.isTentTerminal)
		{
			NetworkSystem.Instance.OnJoinedRoomEvent += this.UpdateTentVisibility;
			NetworkSystem.Instance.OnReturnedToSinglePlayer += this.UpdateTentVisibility;
			if (CustomMapsTerminal.instance == this)
			{
				this.SyncWithSharedState();
			}
		}
	}

	private void OnEnable()
	{
		if (!CustomMapsTerminal.enabledTerminals.Contains(this))
		{
			CustomMapsTerminal.enabledTerminals.Add(this);
		}
		if (!this.isTentTerminal)
		{
			return;
		}
		this.BecomeActiveTerminal();
		this.UpdateTentVisibility();
	}

	private void OnDisable()
	{
		CustomMapsTerminal.enabledTerminals.Remove(this);
		if (this.isTentTerminal)
		{
			CustomMapsTerminal.atriumMap = null;
		}
		if (!CustomMapsTerminal.hasInstance || CustomMapsTerminal.instance != this)
		{
			return;
		}
		if (this.isTentTerminal)
		{
			CustomMapsTerminal.ReleaseLocalTerminalControl();
		}
		if (CustomMapsTerminal.enabledTerminals.Count > 0)
		{
			CustomMapsTerminal.enabledTerminals[CustomMapsTerminal.enabledTerminals.Count - 1].BecomeActiveTerminal();
		}
	}

	private void LateUpdate()
	{
		this.RefreshConnectingMessage();
		if (!this.isTentTerminal)
		{
			return;
		}
		this.UpdateTentVisibility();
		if (!CustomMapsTerminal.hasInstance || CustomMapsTerminal.instance != this)
		{
			return;
		}
		this.RefreshDevButton();
	}

	private void RefreshConnectingMessage()
	{
		bool flag = CustomMapsTerminal.localDriverID == -2 && CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.TerminalControlPrompt;
		bool flag2 = flag && CustomMapsTerminal.IsSwitchingRooms();
		if (flag2)
		{
			this.controlAccessScreen.DisplayError("CONNECTING TO YOUR ROOM...");
		}
		else if (this.showingConnecting && flag)
		{
			this.controlAccessScreen.Reset();
			this.controlAccessScreen.Show();
		}
		this.showingConnecting = flag2;
	}

	private void UpdateTentVisibility()
	{
		if (!this.isTentTerminal)
		{
			return;
		}
		bool? flag = CustomMapsTerminal.TentTerminalAllowed();
		if (flag == null && this.tentVisible != null)
		{
			return;
		}
		bool valueOrDefault = flag.GetValueOrDefault();
		bool flag2 = valueOrDefault;
		bool? flag3 = this.tentVisible;
		if ((flag2 == flag3.GetValueOrDefault()) & (flag3 != null))
		{
			return;
		}
		this.tentVisible = new bool?(valueOrDefault);
		if (this.tentVisuals != null)
		{
			foreach (GameObject gameObject in this.tentVisuals)
			{
				if (gameObject != null && gameObject.activeSelf != valueOrDefault)
				{
					gameObject.SetActive(valueOrDefault);
				}
			}
		}
		if (!valueOrDefault && CustomMapsTerminal.hasInstance && CustomMapsTerminal.instance == this)
		{
			CustomMapsTerminal.ReleaseLocalTerminalControl();
		}
	}

	private void RefreshDevButton()
	{
		if (this.devButton == null)
		{
			return;
		}
		bool flag = !CustomMapsTerminal.IsLocked();
		bool flag2 = this.devScreen != null && this.devScreen.IsAvailable && (CustomMapsTerminal.IsDriver || (flag && !CustomMapsTerminal.IsSwitchingRooms())) && CustomMapsTerminal.localCurrentScreen != CustomMapsTerminal.ScreenType.ModDetails;
		if (this.devButton.gameObject.activeSelf != flag2)
		{
			this.devButton.gameObject.SetActive(flag2);
		}
		bool flag3 = CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.DevMaps;
		if (flag2 && flag3 != this.devButtonShowsDevPage)
		{
			this.devButtonShowsDevPage = flag3;
			this.devButton.SetButtonActive(flag3);
		}
	}

	private void OnDestroy()
	{
		ModIOManager.OnModIOLoggedIn.RemoveListener(new UnityAction(this.OnModIOLoggedIn));
		ModIOManager.OnModIOLoggedOut.RemoveListener(new UnityAction(this.OnModIOLoggedOut));
		NetworkSystem.Instance.OnMultiplayerStarted -= this.OnJoinedRoom;
		NetworkSystem.Instance.OnReturnedToSinglePlayer -= this.OnReturnedToSinglePlayer;
		if (this.isTentTerminal)
		{
			NetworkSystem.Instance.OnJoinedRoomEvent -= this.UpdateTentVisibility;
			NetworkSystem.Instance.OnReturnedToSinglePlayer -= this.UpdateTentVisibility;
		}
	}

	public static void ShowDetailsScreen(Mod mod)
	{
		CustomMapsTerminal.previousScreen = CustomMapsTerminal.localCurrentScreen;
		CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.ModDetails;
		CustomMapsTerminal.localModDetailsID = mod.Id;
		CustomMapsTerminal.takenAtriumMapOrigin = default(GTMapLoadOrigin);
		if (!CustomMapsTerminal.instance.isTentTerminal)
		{
			CustomMapsTerminal.atriumMap = mod;
			CustomMapsTerminal.atriumMapOrigin = CustomMapsTerminal.instance.GetPageLoadOrigin(CustomMapsTerminal.previousScreen);
		}
		CustomMapsTerminal.HideDevScreen();
		CustomMapsTerminal.instance.modListScreen.Hide();
		CustomMapsFeaturedScreen customMapsFeaturedScreen = CustomMapsTerminal.instance.modFeaturedScreen;
		if (customMapsFeaturedScreen != null)
		{
			customMapsFeaturedScreen.Hide();
		}
		CustomMapsTerminal.instance.controlAccessScreen.Hide();
		CustomMapsTerminal.instance.detailsAccessScreen.Hide();
		CustomMapsTerminal.instance.modDetailsScreen.Show();
		CustomMapsTerminal.instance.modDetailsScreen.SetModProfile(mod);
		CustomMapsTerminal.instance.modDisplayScreen.Show();
		CustomMapsTerminal.instance.modDisplayScreen.SetModProfile(mod);
		CustomMapsTerminal.instance.modSearchScreen.Hide();
		CustomMapsTerminal.SendTerminalStatus();
	}

	public static void ReturnFromDetailsScreen()
	{
		CustomMapsTerminal.HideDevScreen();
		CustomMapsTerminal.takenAtriumMapOrigin = default(GTMapLoadOrigin);
		if (!CustomMapsTerminal.instance.isTentTerminal)
		{
			CustomMapsTerminal.atriumMap = null;
		}
		CustomMapsTerminal.ScreenType screenType = CustomMapsTerminal.previousScreen;
		if (screenType == CustomMapsTerminal.ScreenType.ModDetails || screenType == CustomMapsTerminal.ScreenType.Invalid || screenType == CustomMapsTerminal.ScreenType.TerminalControlPrompt || screenType == CustomMapsTerminal.ScreenType.DevMaps)
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.DefaultBrowseScreen;
			CustomMapsTerminal.previousScreen = CustomMapsTerminal.DefaultBrowseScreen;
		}
		else
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.previousScreen;
		}
		switch (CustomMapsTerminal.localCurrentScreen)
		{
		case CustomMapsTerminal.ScreenType.TerminalControlPrompt:
		{
			CustomMapsTerminal.instance.modListScreen.Hide();
			CustomMapsFeaturedScreen customMapsFeaturedScreen = CustomMapsTerminal.instance.modFeaturedScreen;
			if (customMapsFeaturedScreen != null)
			{
				customMapsFeaturedScreen.Hide();
			}
			CustomMapsTerminal.instance.modDetailsScreen.Hide();
			CustomMapsTerminal.instance.modDisplayScreen.Hide();
			CustomMapsTerminal.instance.modSearchScreen.Hide();
			CustomMapsTerminal.instance.controlAccessScreen.Show();
			CustomMapsTerminal.instance.detailsAccessScreen.Show();
			break;
		}
		case CustomMapsTerminal.ScreenType.AvailableMods:
		case CustomMapsTerminal.ScreenType.InstalledMods:
		case CustomMapsTerminal.ScreenType.FavoriteMods:
		case CustomMapsTerminal.ScreenType.SubscribedMods:
		{
			CustomMapsTerminal.instance.modListScreen.Show();
			CustomMapsFeaturedScreen customMapsFeaturedScreen2 = CustomMapsTerminal.instance.modFeaturedScreen;
			if (customMapsFeaturedScreen2 != null)
			{
				customMapsFeaturedScreen2.Hide();
			}
			CustomMapsTerminal.instance.modSearchScreen.Hide();
			CustomMapsTerminal.instance.modDetailsScreen.Hide();
			CustomMapsTerminal.instance.modDisplayScreen.Hide();
			CustomMapsTerminal.instance.controlAccessScreen.Hide();
			CustomMapsTerminal.instance.detailsAccessScreen.Show();
			break;
		}
		case CustomMapsTerminal.ScreenType.SearchMods:
		{
			CustomMapsTerminal.instance.modListScreen.Hide();
			CustomMapsFeaturedScreen customMapsFeaturedScreen3 = CustomMapsTerminal.instance.modFeaturedScreen;
			if (customMapsFeaturedScreen3 != null)
			{
				customMapsFeaturedScreen3.Hide();
			}
			CustomMapsTerminal.instance.modSearchScreen.ReturnFromDetailsScreen();
			CustomMapsTerminal.instance.modDetailsScreen.Hide();
			CustomMapsTerminal.instance.modDisplayScreen.Hide();
			CustomMapsTerminal.instance.controlAccessScreen.Hide();
			CustomMapsTerminal.instance.detailsAccessScreen.Show();
			break;
		}
		case CustomMapsTerminal.ScreenType.FeaturedMods:
			CustomMapsTerminal.ShowFeaturedScreenOrGallery();
			CustomMapsTerminal.instance.modSearchScreen.Hide();
			CustomMapsTerminal.instance.modDetailsScreen.Hide();
			CustomMapsTerminal.instance.modDisplayScreen.Hide();
			CustomMapsTerminal.instance.controlAccessScreen.Hide();
			CustomMapsTerminal.instance.detailsAccessScreen.Show();
			break;
		}
		CustomMapsTerminal.SendTerminalStatus();
	}

	public static void ShowListScreen()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		CustomMapsTerminal.previousScreen = CustomMapsTerminal.localCurrentScreen;
		CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.AvailableMods;
		CustomMapsTerminal.HideDevScreen();
		CustomMapsFeaturedScreen customMapsFeaturedScreen = CustomMapsTerminal.instance.modFeaturedScreen;
		if (customMapsFeaturedScreen != null)
		{
			customMapsFeaturedScreen.Hide();
		}
		CustomMapsTerminal.instance.modSearchScreen.Hide();
		CustomMapsTerminal.instance.modDetailsScreen.Hide();
		CustomMapsTerminal.instance.modDisplayScreen.Hide();
		CustomMapsTerminal.instance.controlAccessScreen.Hide();
		CustomMapsTerminal.instance.detailsAccessScreen.SetDetailsScreenForDriver();
		CustomMapsTerminal.instance.detailsAccessScreen.Show();
		CustomMapsTerminal.instance.modListScreen.SwapListDisplay(CustomMapsListScreen.ListScreenState.AvailableMods, false);
		CustomMapsTerminal.instance.modListScreen.Show();
		CustomMapsTerminal.SendTerminalStatus();
	}

	public static void ShowFeaturedScreen()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		CustomMapsTerminal.previousScreen = CustomMapsTerminal.localCurrentScreen;
		CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.DefaultBrowseScreen;
		CustomMapsTerminal.HideDevScreen();
		CustomMapsTerminal.instance.modListScreen.Hide();
		CustomMapsTerminal.instance.modSearchScreen.Hide();
		CustomMapsTerminal.instance.modDetailsScreen.Hide();
		CustomMapsTerminal.instance.modDisplayScreen.Hide();
		CustomMapsTerminal.instance.controlAccessScreen.Hide();
		CustomMapsTerminal.instance.detailsAccessScreen.SetDetailsScreenForDriver();
		CustomMapsTerminal.instance.detailsAccessScreen.Show();
		CustomMapsTerminal.ShowFeaturedScreenOrGallery();
		CustomMapsTerminal.SendTerminalStatus();
	}

	public static void ShowSearchScreen()
	{
		CustomMapsTerminal.previousScreen = CustomMapsTerminal.localCurrentScreen;
		CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.SearchMods;
		CustomMapsTerminal.HideDevScreen();
		CustomMapsTerminal.instance.modListScreen.Hide();
		CustomMapsFeaturedScreen customMapsFeaturedScreen = CustomMapsTerminal.instance.modFeaturedScreen;
		if (customMapsFeaturedScreen != null)
		{
			customMapsFeaturedScreen.Hide();
		}
		CustomMapsTerminal.instance.controlAccessScreen.Hide();
		CustomMapsTerminal.instance.detailsAccessScreen.SetDetailsScreenForDriver();
		CustomMapsTerminal.instance.detailsAccessScreen.Show();
		CustomMapsTerminal.instance.modDetailsScreen.Hide();
		CustomMapsTerminal.instance.modDisplayScreen.Hide();
		CustomMapsTerminal.instance.modSearchScreen.Show();
		CustomMapsTerminal.SendTerminalStatus();
	}

	public static void ReturnFromSearchScreen()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.AvailableMods;
		CustomMapsTerminal.previousScreen = CustomMapsTerminal.ScreenType.AvailableMods;
		CustomMapsTerminal.HideDevScreen();
		CustomMapsFeaturedScreen customMapsFeaturedScreen = CustomMapsTerminal.instance.modFeaturedScreen;
		if (customMapsFeaturedScreen != null)
		{
			customMapsFeaturedScreen.Hide();
		}
		CustomMapsTerminal.instance.modSearchScreen.Hide();
		CustomMapsTerminal.instance.modDetailsScreen.Hide();
		CustomMapsTerminal.instance.modDisplayScreen.Hide();
		CustomMapsTerminal.instance.controlAccessScreen.Hide();
		CustomMapsTerminal.instance.detailsAccessScreen.SetDetailsScreenForDriver();
		CustomMapsTerminal.instance.detailsAccessScreen.Show();
		CustomMapsTerminal.instance.modListScreen.SwapListDisplay(CustomMapsListScreen.ListScreenState.AvailableMods, false);
		CustomMapsTerminal.instance.modListScreen.Show();
		CustomMapsTerminal.SendTerminalStatus();
	}

	public static void ShowDevScreen()
	{
		if (!CustomMapsTerminal.hasInstance || !CustomMapsTerminal.instance.isTentTerminal || CustomMapsTerminal.instance.devScreen == null || !CustomMapsTerminal.instance.devScreen.IsAvailable)
		{
			return;
		}
		if (!CustomMapsTerminal.IsLocked() || !CustomMapsTerminal.IsDriver)
		{
			return;
		}
		CustomMapsTerminal.previousScreen = CustomMapsTerminal.localCurrentScreen;
		CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.DevMaps;
		CustomMapsTerminal.instance.modListScreen.Hide();
		CustomMapsFeaturedScreen customMapsFeaturedScreen = CustomMapsTerminal.instance.modFeaturedScreen;
		if (customMapsFeaturedScreen != null)
		{
			customMapsFeaturedScreen.Hide();
		}
		CustomMapsTerminal.instance.modSearchScreen.Hide();
		CustomMapsTerminal.instance.modDetailsScreen.Hide();
		CustomMapsTerminal.instance.modDisplayScreen.Hide();
		CustomMapsTerminal.instance.controlAccessScreen.Hide();
		CustomMapsTerminal.instance.detailsAccessScreen.Hide();
		CustomMapsTerminal.instance.devScreen.Show();
		CustomMapsTerminal.SendTerminalStatus();
	}

	public static void ToggleDevScreen()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		if (!CustomMapsTerminal.IsLocked())
		{
			if (CustomMapsTerminal.IsSwitchingRooms())
			{
				return;
			}
			CustomMapsTerminal.openDevScreenOnControl = true;
			CustomMapsTerminal.instance.HandleTerminalControlButtonPressed();
			return;
		}
		else
		{
			if (CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.DevMaps)
			{
				CustomMapsTerminal.ShowFeaturedScreen();
				return;
			}
			CustomMapsTerminal.ShowDevScreen();
			return;
		}
	}

	public static void OnDevScreenUnavailable()
	{
		if (CustomMapsTerminal.hasInstance && CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.DevMaps && CustomMapsTerminal.IsDriver)
		{
			CustomMapsTerminal.ShowFeaturedScreen();
		}
	}

	private static void HideDevScreen()
	{
		if (CustomMapsTerminal.hasInstance && CustomMapsTerminal.instance.devScreen != null)
		{
			CustomMapsTerminal.instance.devScreen.Hide();
		}
	}

	public static void SendTerminalStatus()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		VirtualStumpSerializer.Instance.SendTerminalStatus();
	}

	public static void ResetTerminalControl()
	{
		CustomMapsTerminal.localDriverID = -2;
		CustomMapsTerminal.instance.terminalControlButton.UnlockTerminalControl();
		CustomMapsTerminal.ShowTerminalControlScreen();
		CustomMapDevWatchMode.StopWatching();
	}

	private static void StopWatchIfControlLost(bool wasDriver)
	{
		if (wasDriver && !CustomMapsTerminal.IsDriver)
		{
			CustomMapDevWatchMode.StopWatching();
		}
	}

	public static void HandleTerminalControlStatusChangeRequest(bool lockedStatus, int playerID)
	{
		if (lockedStatus && playerID == -2)
		{
			return;
		}
		if (CustomMapsTerminal.localDriverID == -2)
		{
			if (!lockedStatus)
			{
				return;
			}
		}
		else if (CustomMapsTerminal.localDriverID != playerID)
		{
			return;
		}
		CustomMapsTerminal.SetTerminalControlStatus(lockedStatus, playerID, true);
	}

	public static void SetTerminalControlStatus(bool isLocked, int driverID = -2, bool sendRPC = false)
	{
		GTDev.Log<string>(string.Format("[CustomMapsTerminal::SetTerminalControlStatus] isLocked: {0} | driverID: {1} | playerId {2} | sendRPC: {3}", new object[]
		{
			isLocked,
			driverID,
			CustomMapsTerminal.LocalPlayerID,
			sendRPC
		}), null);
		bool isDriver = CustomMapsTerminal.IsDriver;
		if (isLocked)
		{
			CustomMapsTerminal.localDriverID = driverID;
			CustomMapsTerminal.instance.terminalControlButton.LockTerminalControl();
			if (CustomMapsTerminal.IsDriver)
			{
				CustomMapsTerminal.HideTerminalControlScreens();
				if (CustomMapsTerminal.openDevScreenOnControl)
				{
					CustomMapsTerminal.openDevScreenOnControl = false;
					CustomMapsTerminal.ShowDevScreen();
				}
			}
			else
			{
				CustomMapsTerminal.openDevScreenOnControl = false;
				CustomMapsTerminal.ShowTerminalControlScreen();
			}
		}
		else
		{
			CustomMapsTerminal.openDevScreenOnControl = false;
			CustomMapsTerminal.localDriverID = -2;
			CustomMapsTerminal.instance.terminalControlButton.UnlockTerminalControl();
			CustomMapsTerminal.ShowTerminalControlScreen();
		}
		CustomMapsTerminal.StopWatchIfControlLost(isDriver);
		if (sendRPC && !CustomMapsTerminal.IsLocalOnly && NetworkSystem.Instance.IsMasterClient)
		{
			VirtualStumpSerializer.Instance.SetTerminalControlStatus(isLocked, CustomMapsTerminal.localDriverID);
		}
	}

	public static void UpdateFromDriver(int currentScreen, long modDetailsID, int driverID)
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		CustomMapsTerminal.localDriverID = driverID;
		CustomMapsTerminal.cachedModDetailsID = modDetailsID;
		CustomMapsTerminal.localModDetailsID = modDetailsID;
		CustomMapsTerminal.cachedCurrentScreen = (CustomMapsTerminal.ScreenType)currentScreen;
		CustomMapsTerminal.localCurrentScreen = (CustomMapsTerminal.ScreenType)currentScreen;
		Debug.Log(string.Format("[CustomMapsTerminal::UpdateFromDriver] currentScreen {0} modDetailsID {1}", CustomMapsTerminal.localCurrentScreen, CustomMapsTerminal.localModDetailsID));
		if (CustomMapsTerminal.localDriverID != -2)
		{
			CustomMapsTerminal.RefreshDriverNickName();
		}
		switch (CustomMapsTerminal.localCurrentScreen)
		{
		case CustomMapsTerminal.ScreenType.TerminalControlPrompt:
		case CustomMapsTerminal.ScreenType.AvailableMods:
		case CustomMapsTerminal.ScreenType.InstalledMods:
		case CustomMapsTerminal.ScreenType.FavoriteMods:
		case CustomMapsTerminal.ScreenType.SubscribedMods:
		case CustomMapsTerminal.ScreenType.SearchMods:
		case CustomMapsTerminal.ScreenType.FeaturedMods:
		case CustomMapsTerminal.ScreenType.DevMaps:
			CustomMapsTerminal.ShowTerminalControlScreen();
			return;
		case CustomMapsTerminal.ScreenType.ModDetails:
			CustomMapsTerminal.ShowTerminalControlScreen();
			if (CustomMapsTerminal.localModDetailsID <= 0L)
			{
				return;
			}
			CustomMapsTerminal.instance.detailsAccessScreen.Hide();
			CustomMapsTerminal.instance.modDisplayScreen.Show();
			CustomMapsTerminal.instance.modDisplayScreen.RetrieveModFromModIO(CustomMapsTerminal.localModDetailsID, false, null);
			return;
		default:
			return;
		}
	}

	private void UpdateControlScreenForDriver()
	{
		GTDev.Log<string>(string.Format("[CustomMapsTerminal::UpdateScreenToMatchStatus] driverID: {0} ", CustomMapsTerminal.localDriverID) + string.Format("| currentScreen: {0} ", CustomMapsTerminal.localCurrentScreen) + string.Format("| previousScreen: {0} ", CustomMapsTerminal.previousScreen), null);
		if (CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.DevMaps && (this.devScreen == null || !this.devScreen.IsAvailable))
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.DefaultBrowseScreen;
		}
		if (CustomMapsTerminal.localCurrentScreen != CustomMapsTerminal.ScreenType.DevMaps && this.devScreen != null)
		{
			this.devScreen.Hide();
		}
		switch (CustomMapsTerminal.localCurrentScreen)
		{
		case CustomMapsTerminal.ScreenType.TerminalControlPrompt:
			return;
		case CustomMapsTerminal.ScreenType.AvailableMods:
		case CustomMapsTerminal.ScreenType.InstalledMods:
		case CustomMapsTerminal.ScreenType.FavoriteMods:
		case CustomMapsTerminal.ScreenType.SubscribedMods:
		{
			this.controlAccessScreen.Hide();
			this.modSearchScreen.Hide();
			this.detailsAccessScreen.SetDetailsScreenForDriver();
			this.detailsAccessScreen.Show();
			CustomMapsFeaturedScreen customMapsFeaturedScreen = this.modFeaturedScreen;
			if (customMapsFeaturedScreen != null)
			{
				customMapsFeaturedScreen.Hide();
			}
			this.modListScreen.Show();
			this.modDetailsScreen.Hide();
			this.modDisplayScreen.Hide();
			return;
		}
		case CustomMapsTerminal.ScreenType.SearchMods:
		{
			this.controlAccessScreen.Hide();
			this.modSearchScreen.Show();
			this.detailsAccessScreen.SetDetailsScreenForDriver();
			this.detailsAccessScreen.Show();
			this.modListScreen.Hide();
			CustomMapsFeaturedScreen customMapsFeaturedScreen2 = this.modFeaturedScreen;
			if (customMapsFeaturedScreen2 != null)
			{
				customMapsFeaturedScreen2.Hide();
			}
			this.modDetailsScreen.Hide();
			this.modDisplayScreen.Hide();
			return;
		}
		case CustomMapsTerminal.ScreenType.ModDetails:
		{
			this.controlAccessScreen.Hide();
			this.modSearchScreen.Hide();
			this.detailsAccessScreen.Hide();
			this.modListScreen.Hide();
			CustomMapsFeaturedScreen customMapsFeaturedScreen3 = this.modFeaturedScreen;
			if (customMapsFeaturedScreen3 != null)
			{
				customMapsFeaturedScreen3.Hide();
			}
			this.modDetailsScreen.Show();
			this.modDetailsScreen.RetrieveModFromModIO(CustomMapsTerminal.localModDetailsID, false, null);
			this.modDisplayScreen.Show();
			this.modDisplayScreen.RetrieveModFromModIO(CustomMapsTerminal.localModDetailsID, false, null);
			return;
		}
		case CustomMapsTerminal.ScreenType.FeaturedMods:
			this.controlAccessScreen.Hide();
			this.modSearchScreen.Hide();
			this.detailsAccessScreen.SetDetailsScreenForDriver();
			this.detailsAccessScreen.Show();
			CustomMapsTerminal.ShowFeaturedScreenOrGallery();
			this.modDetailsScreen.Hide();
			this.modDisplayScreen.Hide();
			return;
		case CustomMapsTerminal.ScreenType.DevMaps:
		{
			this.controlAccessScreen.Hide();
			this.detailsAccessScreen.Hide();
			this.modSearchScreen.Hide();
			this.modListScreen.Hide();
			CustomMapsFeaturedScreen customMapsFeaturedScreen4 = this.modFeaturedScreen;
			if (customMapsFeaturedScreen4 != null)
			{
				customMapsFeaturedScreen4.Hide();
			}
			this.modDetailsScreen.Hide();
			this.modDisplayScreen.Hide();
			this.devScreen.Show();
			return;
		}
		default:
			return;
		}
	}

	private void ValidateLocalStatus()
	{
		if (CustomMapsTerminal.localDriverID == -2)
		{
			return;
		}
		if (CustomMapLoader.IsMapLoaded())
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.ModDetails;
			CustomMapsTerminal.localModDetailsID = CustomMapLoader.LoadedMapModId;
			CustomMapsTerminal.SendTerminalStatus();
			return;
		}
		if (CustomMapManager.IsLoading())
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.ModDetails;
			CustomMapsTerminal.localModDetailsID = CustomMapManager.LoadingMapId;
			CustomMapsTerminal.SendTerminalStatus();
			return;
		}
		if (CustomMapManager.GetRoomMapId() != ModId.Null)
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.ModDetails;
			CustomMapsTerminal.localModDetailsID = CustomMapManager.GetRoomMapId()._id;
			CustomMapsTerminal.SendTerminalStatus();
		}
	}

	private void OnModIOLoggedIn()
	{
	}

	private void OnModIOLoggedOut()
	{
		if (CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.SubscribedMods)
		{
			if (this.modListScreen.isActiveAndEnabled)
			{
				this.modListScreen.SwapListDisplay(CustomMapsListScreen.ListScreenState.AvailableMods, false);
			}
			else
			{
				CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.AvailableMods;
			}
		}
		if (CustomMapsTerminal.previousScreen == CustomMapsTerminal.ScreenType.SubscribedMods)
		{
			CustomMapsTerminal.previousScreen = CustomMapsTerminal.ScreenType.AvailableMods;
		}
	}

	private void BecomeActiveTerminal()
	{
		if (CustomMapsTerminal.hasInstance && CustomMapsTerminal.instance == this)
		{
			return;
		}
		CustomMapsTerminal.instance = this;
		CustomMapsTerminal.hasInstance = true;
		if (CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.Invalid)
		{
			return;
		}
		this.SyncWithSharedState();
	}

	private void SyncWithSharedState()
	{
		if (CustomMapsTerminal.IsLocalOnly || CustomMapsTerminal.localDriverID == -2)
		{
			CustomMapsTerminal.ResetTerminalControl();
			return;
		}
		this.terminalControlButton.LockTerminalControl();
		if (CustomMapsTerminal.IsDriver)
		{
			this.UpdateControlScreenForDriver();
			return;
		}
		CustomMapsTerminal.UpdateFromDriver((int)CustomMapsTerminal.localCurrentScreen, CustomMapsTerminal.localModDetailsID, CustomMapsTerminal.localDriverID);
	}

	public void HandleTerminalControlButtonPressed()
	{
		if (!CustomMapsTerminal.IsDriver && CustomMapsTerminal.IsSwitchingRooms())
		{
			return;
		}
		this.BecomeActiveTerminal();
		if (CustomMapsTerminal.IsLocalOnly)
		{
			CustomMapsTerminal.SetTerminalControlStatus(!this.terminalControlButton.IsLocked, CustomMapsTerminal.LocalPlayerID, false);
			return;
		}
		if (CustomMapsTerminal.localDriverID != -2 && !CustomMapsTerminal.IsDriver)
		{
			return;
		}
		if (VirtualStumpSerializer.Instance.HasAuthority)
		{
			CustomMapsTerminal.HandleTerminalControlStatusChangeRequest(!this.terminalControlButton.IsLocked, CustomMapsTerminal.LocalPlayerID);
			return;
		}
		VirtualStumpSerializer.Instance.RequestTerminalControlStatusChange(!this.terminalControlButton.IsLocked);
	}

	public static void ReleaseLocalTerminalControl()
	{
		if (!CustomMapsTerminal.hasInstance || CustomMapsTerminal.localDriverID == -2 || !CustomMapsTerminal.IsDriver)
		{
			return;
		}
		if (CustomMapsTerminal.IsLocalOnly)
		{
			CustomMapsTerminal.SetTerminalControlStatus(false, CustomMapsTerminal.LocalPlayerID, false);
			return;
		}
		if (VirtualStumpSerializer.Instance == null)
		{
			return;
		}
		if (VirtualStumpSerializer.Instance.HasAuthority)
		{
			CustomMapsTerminal.HandleTerminalControlStatusChangeRequest(false, CustomMapsTerminal.LocalPlayerID);
			return;
		}
		VirtualStumpSerializer.Instance.RequestTerminalControlStatusChange(false);
	}

	private static void ShowTerminalControlScreen()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		if (CustomMapsTerminal.localDriverID == -2)
		{
			CustomMapsTerminal.instance.controlAccessScreen.Reset();
			CustomMapsTerminal.instance.detailsAccessScreen.Reset();
		}
		else
		{
			CustomMapsTerminal.instance.controlAccessScreen.SetDriverName();
			CustomMapsTerminal.instance.detailsAccessScreen.SetDriverName();
		}
		CustomMapsTerminal.HideDevScreen();
		CustomMapsTerminal.instance.modListScreen.Hide();
		CustomMapsFeaturedScreen customMapsFeaturedScreen = CustomMapsTerminal.instance.modFeaturedScreen;
		if (customMapsFeaturedScreen != null)
		{
			customMapsFeaturedScreen.Hide();
		}
		CustomMapsTerminal.instance.modDetailsScreen.Hide();
		CustomMapsTerminal.instance.modDisplayScreen.Hide();
		CustomMapsTerminal.instance.controlAccessScreen.Show();
		CustomMapsTerminal.instance.detailsAccessScreen.Show();
		CustomMapsTerminal.instance.modSearchScreen.Hide();
		CustomMapsTerminal.previousScreen = CustomMapsTerminal.localCurrentScreen;
		CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.TerminalControlPrompt;
	}

	private static void HideTerminalControlScreens()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		if (CustomMapsTerminal.localCurrentScreen != CustomMapsTerminal.ScreenType.TerminalControlPrompt)
		{
			return;
		}
		long num;
		if (CustomMapsTerminal.previousScreen > CustomMapsTerminal.ScreenType.TerminalControlPrompt)
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.previousScreen;
			if ((CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.SubscribedMods || CustomMapsTerminal.localCurrentScreen == CustomMapsTerminal.ScreenType.FavoriteMods) && !ModIOManager.IsLoggedIn())
			{
				CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.AvailableMods;
			}
		}
		else if (CustomMapLoader.IsMapLoaded() || CustomMapManager.IsLoading() || CustomMapManager.GetRoomMapId() != ModId.Null)
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.ModDetails;
		}
		else if (CustomMapsTerminal.instance.isTentTerminal && CustomMapsTerminal.TryTakeAtriumMap(out num))
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.ScreenType.ModDetails;
			CustomMapsTerminal.localModDetailsID = num;
		}
		else
		{
			CustomMapsTerminal.localCurrentScreen = CustomMapsTerminal.DefaultBrowseScreen;
		}
		CustomMapsTerminal.instance.UpdateControlScreenForDriver();
	}

	private static bool TryTakeAtriumMap(out long mapId)
	{
		mapId = 0L;
		Mod mod = CustomMapsTerminal.atriumMap;
		GTMapLoadOrigin gtmapLoadOrigin = CustomMapsTerminal.atriumMapOrigin;
		CustomMapsTerminal.atriumMap = null;
		CustomMapsTerminal.atriumMapOrigin = default(GTMapLoadOrigin);
		if (mod == null || mod.File == null || mod.File.State != ModFileState.Installed)
		{
			return false;
		}
		mapId = mod.Id;
		if (mapId <= 0L)
		{
			return false;
		}
		CustomMapsTerminal.takenAtriumMapOrigin = gtmapLoadOrigin;
		CustomMapsTerminal.takenAtriumMapOrigin.Terminal = GTMapTerminal.tent;
		return true;
	}

	public GTMapLoadOrigin GetDetailsLoadOrigin()
	{
		if (this.isTentTerminal && CustomMapsTerminal.takenAtriumMapOrigin.Page != GTMapTerminalPage.none)
		{
			CustomMapsTerminal.ScreenType screenType = CustomMapsTerminal.previousScreen;
			if (screenType == CustomMapsTerminal.ScreenType.Invalid || screenType == CustomMapsTerminal.ScreenType.TerminalControlPrompt)
			{
				return CustomMapsTerminal.takenAtriumMapOrigin;
			}
		}
		return this.GetPageLoadOrigin(CustomMapsTerminal.previousScreen);
	}

	private GTMapLoadOrigin GetPageLoadOrigin(CustomMapsTerminal.ScreenType page)
	{
		GTMapLoadOrigin gtmapLoadOrigin = new GTMapLoadOrigin
		{
			Terminal = (this.isTentTerminal ? GTMapTerminal.tent : GTMapTerminal.atrium)
		};
		switch (page)
		{
		case CustomMapsTerminal.ScreenType.AvailableMods:
		case CustomMapsTerminal.ScreenType.InstalledMods:
		case CustomMapsTerminal.ScreenType.FavoriteMods:
		case CustomMapsTerminal.ScreenType.SubscribedMods:
			switch (this.modListScreen.currentState)
			{
			case CustomMapsListScreen.ListScreenState.AvailableMods:
				gtmapLoadOrigin.Page = (this.modListScreen.CommunityMapsOnly ? GTMapTerminalPage.community : GTMapTerminalPage.browse);
				gtmapLoadOrigin.BrowseSort = this.modListScreen.BrowseSort;
				gtmapLoadOrigin.BrowsePage = this.modListScreen.CurrentModPage + 1;
				break;
			case CustomMapsListScreen.ListScreenState.InstalledMods:
				gtmapLoadOrigin.Page = GTMapTerminalPage.installed;
				break;
			case CustomMapsListScreen.ListScreenState.FavoriteMods:
				gtmapLoadOrigin.Page = GTMapTerminalPage.favorites;
				break;
			case CustomMapsListScreen.ListScreenState.SubscribedMods:
				gtmapLoadOrigin.Page = GTMapTerminalPage.subscribed;
				break;
			}
			break;
		case CustomMapsTerminal.ScreenType.SearchMods:
			gtmapLoadOrigin.Page = GTMapTerminalPage.search;
			break;
		case CustomMapsTerminal.ScreenType.FeaturedMods:
			gtmapLoadOrigin.Page = GTMapTerminalPage.front_page;
			break;
		case CustomMapsTerminal.ScreenType.DevMaps:
			gtmapLoadOrigin.Page = GTMapTerminalPage.dev;
			break;
		}
		return gtmapLoadOrigin;
	}

	public static void RequestDriverNickNameRefresh()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		if (!CustomMapsTerminal.IsDriver)
		{
			return;
		}
		CustomMapsTerminal.RefreshDriverNickName();
		VirtualStumpSerializer.Instance.RefreshDriverNickName();
	}

	public static void RefreshDriverNickName()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return;
		}
		bool flag = KIDManager.HasPermissionToUseFeature(EKIDFeatures.Custom_Nametags);
		CustomMapsTerminal.instance.terminalControllerLabelText.gameObject.SetActive(true);
		if (NetworkSystem.Instance.InRoom)
		{
			NetPlayer netPlayerByID = NetworkSystem.Instance.GetNetPlayerByID(CustomMapsTerminal.localDriverID);
			CustomMapsTerminal.instance.terminalControllerText.text = netPlayerByID.DefaultName;
			if (GorillaComputer.instance.NametagsEnabled && flag)
			{
				RigContainer rigContainer;
				if (netPlayerByID.IsLocal)
				{
					CustomMapsTerminal.instance.terminalControllerText.text = netPlayerByID.NickName;
				}
				else if (VRRigCache.Instance.TryGetVrrig(netPlayerByID, out rigContainer))
				{
					CustomMapsTerminal.instance.terminalControllerText.text = rigContainer.Rig.playerNameVisible;
				}
			}
		}
		else
		{
			CustomMapsTerminal.instance.terminalControllerText.text = ((GorillaComputer.instance.NametagsEnabled && flag) ? NetworkSystem.Instance.LocalPlayer.NickName : NetworkSystem.Instance.LocalPlayer.DefaultName);
		}
		CustomMapsTerminal.instance.terminalControllerText.gameObject.SetActive(true);
		CustomMapsTerminal.instance.modListScreen.RefreshDriverNickname(CustomMapsTerminal.instance.terminalControllerText.text);
	}

	private void OnReturnedToSinglePlayer()
	{
		if (CustomMapsTerminal.localDriverID != CustomMapsTerminal.cachedLocalPlayerID)
		{
			CustomMapsTerminal.ResetTerminalControl();
		}
		else
		{
			CustomMapsTerminal.localDriverID = CustomMapsTerminal.LocalPlayerID;
			CustomMapDevWatchMode.StopWatching();
		}
		CustomMapsTerminal.cachedLocalPlayerID = -1;
	}

	private void OnJoinedRoom()
	{
		CustomMapsTerminal.cachedLocalPlayerID = CustomMapsTerminal.LocalPlayerID;
		CustomMapsTerminal.ResetTerminalControl();
	}

	public static bool IsLocked()
	{
		return CustomMapsTerminal.localDriverID != -2;
	}

	public static int GetDriverID()
	{
		return CustomMapsTerminal.localDriverID;
	}

	public static string GetDriverNickname()
	{
		if (!CustomMapsTerminal.hasInstance)
		{
			return "";
		}
		return CustomMapsTerminal.instance.terminalControllerText.text;
	}

	[SerializeField]
	private CustomMapsAccessScreen controlAccessScreen;

	[SerializeField]
	private CustomMapsAccessScreen detailsAccessScreen;

	[SerializeField]
	private CustomMapsListScreen modListScreen;

	[SerializeField]
	private CustomMapsDetailsScreen modDetailsScreen;

	[SerializeField]
	private CustomMapsDisplayScreen modDisplayScreen;

	[SerializeField]
	private CustomMapsSearchScreen modSearchScreen;

	[SerializeField]
	private CustomMapsFeaturedScreen modFeaturedScreen;

	[SerializeField]
	private CustomMapsTerminalControlButton terminalControlButton;

	[SerializeField]
	private TMP_Text terminalControllerLabelText;

	[SerializeField]
	private TMP_Text terminalControllerText;

	[Header("Tent terminal")]
	[SerializeField]
	private bool isTentTerminal;

	[SerializeField]
	private GameObject[] tentVisuals;

	[SerializeField]
	private CustomMapsDevTerminal devScreen;

	[SerializeField]
	private CustomMapsScreenButton devButton;

	public const int NO_DRIVER_ID = -2;

	private static CustomMapsTerminal instance;

	private static bool hasInstance;

	private static readonly List<CustomMapsTerminal> enabledTerminals = new List<CustomMapsTerminal>();

	private bool devButtonShowsDevPage;

	private bool showingConnecting;

	private bool? tentVisible;

	private static bool openDevScreenOnControl;

	private static Mod atriumMap;

	private static GTMapLoadOrigin atriumMapOrigin;

	private static GTMapLoadOrigin takenAtriumMapOrigin;

	private static long localModDetailsID = -1L;

	private static long cachedModDetailsID = -1L;

	private static int localDriverID = -1;

	private static int cachedLocalPlayerID = -1;

	private static CustomMapsTerminal.ScreenType localCurrentScreen = CustomMapsTerminal.ScreenType.Invalid;

	private static CustomMapsTerminal.ScreenType cachedCurrentScreen = CustomMapsTerminal.ScreenType.Invalid;

	private static CustomMapsTerminal.ScreenType previousScreen = CustomMapsTerminal.ScreenType.Invalid;

	private const float MaxRoomSwitchWaitSeconds = 15f;

	private const string ConnectingText = "CONNECTING TO YOUR ROOM...";

	private static float roomSwitchStartTime = -1f;

	public enum ScreenType
	{
		Invalid = -1,
		TerminalControlPrompt,
		AvailableMods,
		InstalledMods,
		FavoriteMods,
		SubscribedMods,
		SearchMods,
		ModDetails,
		FeaturedMods,
		DevMaps
	}
}
