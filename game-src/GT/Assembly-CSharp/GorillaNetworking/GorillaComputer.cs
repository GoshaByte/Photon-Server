using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using GorillaGameModes;
using GorillaNetworking.ScheduledEvents;
using GorillaTag.Audio;
using GorillaTagScripts;
using GorillaTagScripts.Subscription;
using GorillaTagScripts.VirtualStumpCustomMaps;
using KID.Model;
using Photon.Pun;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.CloudScriptModels;
using PlayFab.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

namespace GorillaNetworking
{
	public class GorillaComputer : MonoBehaviour, IGorillaSliceableSimple
	{
		private void InitializeAutoMuteState()
		{
			int @int = PlayerPrefs.GetInt("autoMute", 1);
			if (@int == 0)
			{
				this.autoMuteType = "OFF";
				return;
			}
			if (@int == 1)
			{
				this.autoMuteType = "MODERATE";
				return;
			}
			if (@int == 2)
			{
				this.autoMuteType = "AGGRESSIVE";
			}
		}

		private void ProcessAutoMuteState(GorillaKeyboardBindings buttonPressed)
		{
			switch (buttonPressed)
			{
			case GorillaKeyboardBindings.option1:
				this.autoMuteType = "AGGRESSIVE";
				PlayerPrefs.SetInt("autoMute", 2);
				PlayerPrefs.Save();
				RigContainer.RefreshAllRigVoices();
				break;
			case GorillaKeyboardBindings.option2:
				this.autoMuteType = "MODERATE";
				PlayerPrefs.SetInt("autoMute", 1);
				PlayerPrefs.Save();
				RigContainer.RefreshAllRigVoices();
				break;
			case GorillaKeyboardBindings.option3:
				this.autoMuteType = "OFF";
				PlayerPrefs.SetInt("autoMute", 0);
				PlayerPrefs.Save();
				RigContainer.RefreshAllRigVoices();
				break;
			}
			this.UpdateScreen();
		}

		private void AutomuteScreen()
		{
			string text = "AUTOMOD AUTOMATICALLY MUTES PLAYERS WHEN THEY JOIN YOUR ROOM IF A LOT OF OTHER PLAYERS HAVE MUTED THEM";
			string text2 = GorillaComputer.GetLocalisedText("AUTOMOD_SCREEN_INTRO", text, "Automute Screen");
			this.screenText.Set(text2);
			text = "\nPRESS OPTION 1 FOR AGGRESSIVE MUTING\nPRESS OPTION 2 FOR MODERATE MUTING\nPRESS OPTION 3 TO TURN AUTOMOD OFF";
			text2 = GorillaComputer.GetLocalisedText("AUTOMOD_SCREEN_OPTIONS", text, "Automute Screen");
			string text3;
			GorillaComputer.TryColorSentences(text2, out text3, new Color[]
			{
				GorillaComputer.AutomodAggressiveColor,
				GorillaComputer.AutomodModerateColor,
				GorillaComputer.AutomodOffColor
			});
			this.screenText.Append(text3);
			text = "\n\nCURRENT AUTOMOD LEVEL: ";
			text2 = GorillaComputer.GetLocalisedText("AUTOMOD_SCREEN_CURRENT", text, "Automute Screen");
			this.screenText.Append(text2.TrailingSpace());
			string text4 = "AUTOMOD_OFF";
			string text5 = this.autoMuteType;
			if (!(text5 == "OFF"))
			{
				if (!(text5 == "MODERATE"))
				{
					if (text5 == "AGGRESSIVE")
					{
						text4 = "AUTOMOD_AGGRESSIVE";
					}
				}
				else
				{
					text4 = "AUTOMOD_MODERATE";
				}
			}
			else
			{
				text4 = "AUTOMOD_OFF";
			}
			text2 = GorillaComputer.GetLocalisedText(text4, this.autoMuteType, "Automute Screen");
			this.screenText.Append(text2);
		}

		private void InitializeColorState()
		{
			this.redValue = PlayerPrefs.GetFloat("redValue", 0f);
			this.greenValue = PlayerPrefs.GetFloat("greenValue", 0f);
			this.blueValue = PlayerPrefs.GetFloat("blueValue", 0f);
			this.colorCursorLine = 0;
			GorillaTagger.Instance.UpdateColor(this.redValue, this.greenValue, this.blueValue);
		}

		private void ProcessColorState(GorillaKeyboardBindings buttonPressed)
		{
			switch (buttonPressed)
			{
			case GorillaKeyboardBindings.enter:
				return;
			case GorillaKeyboardBindings.option1:
				this.colorCursorLine = 0;
				return;
			case GorillaKeyboardBindings.option2:
				this.colorCursorLine = 1;
				return;
			case GorillaKeyboardBindings.option3:
				this.colorCursorLine = 2;
				return;
			default:
				if (buttonPressed < GorillaKeyboardBindings.up)
				{
					switch (this.colorCursorLine)
					{
					case 0:
						this.redValue = (float)buttonPressed / 9f;
						PlayerPrefs.SetFloat("redValue", this.redValue);
						break;
					case 1:
						this.greenValue = (float)buttonPressed / 9f;
						PlayerPrefs.SetFloat("greenValue", this.greenValue);
						break;
					case 2:
						this.blueValue = (float)buttonPressed / 9f;
						PlayerPrefs.SetFloat("blueValue", this.blueValue);
						break;
					}
					GorillaTagger.Instance.UpdateColor(this.redValue, this.greenValue, this.blueValue);
					PlayerPrefs.Save();
					if (NetworkSystem.Instance.InRoom)
					{
						GorillaTagger.Instance.myVRRig.SendRPC("RPC_InitializeNoobMaterial", RpcTarget.All, new object[] { this.redValue, this.greenValue, this.blueValue });
					}
				}
				return;
			}
		}

		private void ColorScreen()
		{
			string text = GorillaComputer.GetLocalisedText("COLOR_SELECT_INTRO", "USE THE OPTIONS BUTTONS TO SELECT THE COLOR TO UPDATE, THEN PRESS 0-9 TO SET A NEW VALUE.", "Color Screen");
			this.screenText.Set(text);
			text = GorillaComputer.GetLocalisedText("COLOR_RED", "RED", "Color Screen");
			this.screenText.Append("\n\n");
			this.screenText.Append(text);
			this.screenText.Append(Mathf.FloorToInt(this.redValue * 9f).ToString() + ((this.colorCursorLine == 0) ? "<--" : ""));
			text = GorillaComputer.GetLocalisedText("COLOR_GREEN", "GREEN", "Color Screen");
			this.screenText.Append("\n\n");
			this.screenText.Append(text);
			this.screenText.Append(Mathf.FloorToInt(this.greenValue * 9f).ToString() + ((this.colorCursorLine == 1) ? "<--" : ""));
			text = GorillaComputer.GetLocalisedText("COLOR_BLUE", "BLUE", "Color Screen");
			this.screenText.Append("\n\n");
			this.screenText.Append(text);
			this.screenText.Append(Mathf.FloorToInt(this.blueValue * 9f).ToString() + ((this.colorCursorLine == 2) ? "<--" : ""));
		}

		public void UpdateColor(float red, float green, float blue)
		{
			this.redValue = Mathf.Clamp(red, 0f, 1f);
			this.greenValue = Mathf.Clamp(green, 0f, 1f);
			this.blueValue = Mathf.Clamp(blue, 0f, 1f);
		}

		private void InitializeCreditsState()
		{
		}

		private void ProcessCreditsState(GorillaKeyboardBindings buttonPressed)
		{
			if (buttonPressed == GorillaKeyboardBindings.enter)
			{
				this.creditsView.ProcessButtonPress(buttonPressed);
			}
		}

		private void CreditsScreen()
		{
			this.screenText.Set(this.creditsView.GetScreenText());
		}

		public string versionMismatch
		{
			get
			{
				return this._versionMismatchText.Value;
			}
		}

		public string unableToConnect
		{
			get
			{
				return this._unableToConnectText.Value;
			}
		}

		public DateTime GetServerTime()
		{
			return this.startupTime + TimeSpan.FromSeconds((double)Time.realtimeSinceStartup);
		}

		public void AddServerTime(int m)
		{
			this.startupTime = this.startupTime.AddMinutes((double)m);
			if (ScheduledEventManager.Instance != null)
			{
				ScheduledEventManager.Instance.AddMinutes(m);
			}
		}

		public string[] allowedMapsToJoin { get; set; }

		public string version { get; private set; }

		public string VStumpRoomPrepend
		{
			get
			{
				return this.virtualStumpRoomPrepend;
			}
		}

		private static bool IsValidVStumpModePrefix(char c)
		{
			return c == 'A' || c == 'B' || c == 'C';
		}

		public bool IsVStumpRoomName(string roomName)
		{
			return !string.IsNullOrEmpty(roomName) && !string.IsNullOrEmpty(this.virtualStumpRoomPrepend) && (roomName.Length > 1 && GorillaComputer.IsValidVStumpModePrefix(roomName[0])) && roomName[1] == this.virtualStumpRoomPrepend[0];
		}

		public string VStumpRoomFullPrepend
		{
			get
			{
				return this.virtualStumpRoomModePrefix + this.virtualStumpRoomPrepend;
			}
		}

		public void SetVStumpRoomModePrefix(string prefix)
		{
			this.virtualStumpRoomModePrefix = ((prefix != null && prefix.Length == 1 && GorillaComputer.IsValidVStumpModePrefix(prefix[0])) ? prefix : "C");
		}

		public string StripVStumpRoomPrefix(string roomName)
		{
			if (string.IsNullOrEmpty(roomName) || string.IsNullOrEmpty(this.virtualStumpRoomPrepend))
			{
				return roomName;
			}
			int num = roomName.IndexOf(this.virtualStumpRoomPrepend, StringComparison.Ordinal);
			if (num < 0)
			{
				return roomName;
			}
			return roomName.Substring(num + this.virtualStumpRoomPrepend.Length);
		}

		public string GetVStumpRoomDisplayName(string roomName)
		{
			if (!this.IsVStumpRoomName(roomName))
			{
				return roomName;
			}
			char c = roomName[0];
			if (c == 'A')
			{
				return "WEST" + roomName.Substring(1);
			}
			if (c != 'B')
			{
				return roomName.Substring(1);
			}
			return "EAST" + roomName.Substring(1);
		}

		public GorillaComputer.ComputerState currentState
		{
			get
			{
				GorillaComputer.ComputerState computerState;
				this.stateStack.TryPeek(out computerState);
				return computerState;
			}
		}

		public string NameTagPlayerPref
		{
			get
			{
				if (PlayFabAuthenticator.instance == null)
				{
					Debug.LogError("Trying to access PlayFab Authenticator Instance, but it is null. Will use a shared key for the nametag instead");
					return "nameTagsOn";
				}
				return "nameTagsOn-" + PlayFabAuthenticator.instance.GetPlayFabPlayerId();
			}
		}

		public bool NametagsEnabled { get; private set; }

		public GorillaComputer.RedemptionResult RedemptionStatus
		{
			get
			{
				return this.redemptionResult;
			}
			set
			{
				this.redemptionResult = value;
				this.UpdateScreen();
			}
		}

		public string RedemptionCode
		{
			get
			{
				return this.redemptionCode;
			}
			set
			{
				this.redemptionCode = value;
			}
		}

		public DateTimeOffset? RedemptionRestrictionTime { get; set; }

		private void Awake()
		{
			if (GorillaComputer.instance == null)
			{
				GorillaComputer.instance = this;
				GorillaComputer.hasInstance = true;
			}
			else if (GorillaComputer.instance != this)
			{
				Object.Destroy(base.gameObject);
			}
			this.version = Application.version;
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append(string.Concat(new string[] { "==== GORILLA TAG - VERSION: ", this.version, ", BUILD NUMBER: ", this.buildCode, ", BUILD DATE: ", this.buildDate, " ====\n.\n" }));
			foreach (string text in GorillaComputer.StartupFace)
			{
				stringBuilder.Append(".    ").Append(text.TrimEnd()).Append('\n');
			}
			stringBuilder.Append(".\n.\n");
			Debug.Log(stringBuilder.ToString());
			this._activeOrderList = this.OrderList;
			this.defaultUpdateCooldown = this.updateCooldown;
		}

		private void Start()
		{
			GTDev.Log<string>("Computer Init", null);
			this.Initialize();
		}

		public void OnEnable()
		{
			KIDManager.RegisterSessionUpdatedCallback_VoiceChat(new Action<bool, Permission.ManagedByEnum>(this.SetVoiceChatBySafety));
			KIDManager.RegisterSessionUpdatedCallback_CustomUsernames(new Action<bool, Permission.ManagedByEnum>(this.OnKIDSessionUpdated_CustomNicknames));
			GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
			BananaMail.BananaMailStatusChange += this.OnBananaMailStatusChange;
		}

		public void OnDisable()
		{
			this.LoadingRoutine = null;
			KIDManager.UnregisterSessionUpdatedCallback_VoiceChat(new Action<bool, Permission.ManagedByEnum>(this.SetVoiceChatBySafety));
			KIDManager.UnregisterSessionUpdatedCallback_CustomUsernames(new Action<bool, Permission.ManagedByEnum>(this.OnKIDSessionUpdated_CustomNicknames));
			GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
			BananaMail.BananaMailStatusChange -= this.OnBananaMailStatusChange;
		}

		protected void OnDestroy()
		{
			if (GorillaComputer.instance == this)
			{
				GorillaComputer.hasInstance = false;
				GorillaComputer.instance = null;
			}
			KIDManager.UnregisterSessionUpdateCallback_AnyPermission(new Action(this.OnSessionUpdate_GorillaComputer));
			if (!this.initialized)
			{
				return;
			}
			GameEvents.OnGorrillaKeyboardButtonPressedEvent.RemoveListener(new UnityAction<GorillaKeyboardBindings>(this.PressButton));
			RoomSystem.JoinedRoomEvent -= new Action(GorillaComputer.OnFirstJoinedRoom_IncrementSessionCount);
			RoomSystem.JoinedRoomEvent -= new Action(this.UpdateScreen);
			RoomSystem.LeftRoomEvent -= new Action(this.UpdateScreen);
			RoomSystem.PlayerJoinedEvent -= new Action<NetPlayer>(this.PlayerCountChangedCallback);
			RoomSystem.PlayerLeftEvent -= new Action<NetPlayer>(this.PlayerCountChangedCallback);
			LocalisationManager.UnregisterOnLanguageChanged(new Action(this.OnLanguageChanged_RefreshNames));
			LocalisationManager.UnregisterOnLanguageChanged(new Action(this.OnLanguageChanged));
		}

		private void OnLanguageChanged_RefreshNames()
		{
			this.RefreshFunctionNames();
			this.UpdateGameModeText();
		}

		public void SliceUpdate()
		{
			this.UpdateStartupScreensaver();
			this.UpdateStartupScreenAnimation();
			this.UpdateSnake();
			if ((this.internetFailure && Time.realtimeSinceStartup < this.lastCheckedWifi + this.checkIfConnectedSeconds) || (!this.internetFailure && Time.realtimeSinceStartup < this.lastCheckedWifi + this.checkIfDisconnectedSeconds))
			{
				if (!this.internetFailure && this.isConnectedToMaster && Time.realtimeSinceStartup > this.lastUpdateTime + this.updateCooldown)
				{
					this.lastUpdateTime = Time.realtimeSinceStartup;
					this.UpdateScreen();
				}
				return;
			}
			this.lastCheckedWifi = Time.realtimeSinceStartup;
			if (!this.CheckInternetConnection())
			{
				string text = "NO WIFI OR LAN CONNECTION DETECTED.";
				string localisedText = GorillaComputer.GetLocalisedText("NO_CONNECTION", text, "Wifi Issue");
				this.UpdateFailureText(localisedText);
				this.internetFailure = true;
				return;
			}
			if (!this.internetFailure)
			{
				if (this.isConnectedToMaster && Time.realtimeSinceStartup > this.lastUpdateTime + this.updateCooldown)
				{
					this.lastUpdateTime = Time.realtimeSinceStartup;
					this.UpdateScreen();
				}
				return;
			}
			this.internetFailure = false;
			if (this.generalFailureText != null)
			{
				this.UpdateFailureText(this.generalFailureText);
				return;
			}
			this.RestoreFromFailureState();
			this.UpdateScreen();
		}

		private void Initialize()
		{
			GameEvents.OnGorrillaKeyboardButtonPressedEvent.AddListener(new UnityAction<GorillaKeyboardBindings>(this.PressButton));
			RoomSystem.JoinedRoomEvent += new Action(GorillaComputer.OnFirstJoinedRoom_IncrementSessionCount);
			RoomSystem.JoinedRoomEvent += new Action(this.UpdateScreen);
			RoomSystem.LeftRoomEvent += new Action(this.UpdateScreen);
			RoomSystem.PlayerJoinedEvent += new Action<NetPlayer>(this.PlayerCountChangedCallback);
			RoomSystem.PlayerLeftEvent += new Action<NetPlayer>(this.PlayerCountChangedCallback);
			LocalisationManager.RegisterOnLanguageChanged(new Action(this.OnLanguageChanged_RefreshNames));
			this.RefreshFunctionNames();
			this.InitializeRoomScreens();
			this.InitializeStrings();
			this.InitializeAllRoomStates();
			this.UpdateScreen();
			byte[] array = new byte[] { Convert.ToByte(64) };
			this.virtualStumpRoomPrepend = Encoding.ASCII.GetString(array);
			this.initialized = true;
		}

		private void InitializeRoomScreens()
		{
			this.screenText.Initialize(this.computerScreenRenderer.materials, this.wrongVersionMaterial, GameEvents.ScreenTextChangedEvent, GameEvents.ScreenTextMaterialsEvent);
			this.functionSelectText.Initialize(this.computerScreenRenderer.materials, this.wrongVersionMaterial, GameEvents.FunctionSelectTextChangedEvent, null);
		}

		private void InitializeStrings()
		{
			this.roomToJoin = string.Empty;
			this.currentName = string.Empty;
			this.savedName = string.Empty;
		}

		private void InitializeAllRoomStates()
		{
			this.SwitchState(GorillaComputer.ComputerState.Startup, true);
			this.InitializeLanguageState();
			this.InitializeNameState();
			this.InitializeRoomState();
			this.InitializeTurnState();
			this.InitializeStartupState();
			this.InitializeQueueState();
			this.InitializeMicState();
			this.InitializeGroupState();
			this.InitializeVoiceState();
			this.InitializeAutoMuteState();
			this.InitializeGameMode();
			this.InitializeVisualsState();
			this.InitializeCreditsState();
			this.InitializeTimeState();
			this.InitializeSupportState();
			this.InitializeTroopState();
			this.InitializeKIdState();
			this.InitializeRedeemState();
		}

		private void InitializeStartupState()
		{
		}

		public void InitializeGameMode(string gameMode)
		{
			this.leftHanded = PlayerPrefs.GetInt("leftHanded", 0) == 1;
			this.OnModeSelectButtonPress(gameMode, this.leftHanded);
			GameModePages.SetSelectedGameModeShared(gameMode);
			this.didInitializeGameMode = true;
		}

		private void InitializeGameMode()
		{
			if (this.didInitializeGameMode)
			{
				return;
			}
			GorillaComputer.sessionCount = PlayerPrefs.GetInt("sessionCount", -1);
			string text = PlayerPrefs.GetString("currentGameModePostSI");
			if (GorillaComputer.sessionCount == -1)
			{
				GorillaComputer.sessionCount = ((text.Length == 0) ? 0 : 100);
				PlayerPrefs.SetInt("sessionCount", GorillaComputer.sessionCount);
				text = GameModeType.Infection.ToString();
				PlayerPrefs.SetString("currentGameModePostSI", text);
				PlayerPrefs.Save();
			}
			GameModeType gameModeType;
			try
			{
				gameModeType = Enum.Parse<GameModeType>(text, true);
			}
			catch
			{
				gameModeType = GameModeType.SuperInfect;
				text = GameModeType.SuperInfect.ToString();
			}
			if (!GameMode.GameModeZoneMapping.AllModes.Contains(gameModeType) || gameModeType == GameModeType.None || gameModeType == GameModeType.Count)
			{
				GTDev.Log<string>("[GT/GorillaComputer]  InitializeGameMode: Falling back to default game mode " + string.Format("\"{0}\" because stored game mode \"{1}\" is not available in any zone.", GameModeType.SuperInfect, gameModeType), null);
				PlayerPrefs.SetString("currentGameModePostSI", GameModeType.SuperInfect.ToString());
				PlayerPrefs.Save();
				text = GameModeType.SuperInfect.ToString();
			}
			this.leftHanded = PlayerPrefs.GetInt("leftHanded", 0) == 1;
			this.OnModeSelectButtonPress(text, this.leftHanded);
			GameModePages.SetSelectedGameModeShared(text);
		}

		private bool CheckInternetConnection()
		{
			return Application.internetReachability > NetworkReachability.NotReachable;
		}

		public void OnConnectedToMasterStuff()
		{
			if (!this.isConnectedToMaster)
			{
				this.isConnectedToMaster = true;
				GorillaServer.Instance.ReturnCurrentVersion(new ReturnCurrentVersionRequest
				{
					CurrentVersion = NetworkSystemConfig.AppVersionStripped,
					UpdatedSynchTest = new int?(this.includeUpdatedServerSynchTest)
				}, new Action<ExecuteFunctionResult>(this.OnReturnCurrentVersion), new Action<PlayFabError>(GorillaComputer.OnErrorShared));
				if (this.startupMillis == 0L && !this.tryGetTimeAgain)
				{
					this.GetCurrentTime();
				}
				bool safety = PlayFabAuthenticator.instance.GetSafety();
				if (!KIDManager.KidEnabledAndReady && !KIDManager.HasSession)
				{
					this.SetComputerSettingsBySafety(safety, new GorillaComputer.ComputerState[]
					{
						GorillaComputer.ComputerState.Voice,
						GorillaComputer.ComputerState.AutoMute,
						GorillaComputer.ComputerState.Name,
						GorillaComputer.ComputerState.Group
					}, false);
				}
			}
		}

		private void OnReturnCurrentVersion(ExecuteFunctionResult result)
		{
			JsonObject jsonObject = (JsonObject)result.FunctionResult;
			if (jsonObject == null)
			{
				this.GeneralFailureMessage(this.versionMismatch);
				return;
			}
			object obj;
			if (jsonObject.TryGetValue("SynchTime", out obj))
			{
				GTDev.Log<string>("message value is: " + (string)obj, null);
			}
			if (jsonObject.TryGetValue("Fail", out obj) && (bool)obj)
			{
				this.GeneralFailureMessage(this.versionMismatch);
				return;
			}
			if (jsonObject.TryGetValue("ResultCode", out obj) && (ulong)obj != 0UL)
			{
				this.GeneralFailureMessage(this.versionMismatch);
				return;
			}
			if (jsonObject.TryGetValue("QueueStats", out obj))
			{
				JsonObject jsonObject2 = (JsonObject)obj;
				string text = "QueueStats: ";
				JsonObject jsonObject3 = jsonObject2;
				GTDev.Log<string>(text + ((jsonObject3 != null) ? jsonObject3.ToString() : null), null);
				if (jsonObject2.TryGetValue("TopTroops", out obj))
				{
					this.topTroops.Clear();
					foreach (object obj2 in ((JsonArray)obj))
					{
						this.topTroops.Add(obj2.ToString());
					}
				}
				if (jsonObject2.TryGetValue("TopVstumpMapIds", out obj))
				{
					this.topVstumpMaps.Clear();
					foreach (object obj3 in ((JsonArray)obj))
					{
						this.topVstumpMaps.Add(obj3.ToString());
					}
				}
			}
			if (jsonObject.TryGetValue("BannedUsers", out obj))
			{
				this.usersBanned = int.Parse((string)obj);
			}
			this.UpdateScreen();
		}

		public void PressButton(GorillaKeyboardBindings buttonPressed)
		{
			if (this.screenText.IsFailed)
			{
				return;
			}
			this.lastKeyPressTime = Time.time;
			this.nameCheckRateLimited = false;
			if ((buttonPressed == GorillaKeyboardBindings.none || buttonPressed == GorillaKeyboardBindings.messages) && this.currentState != GorillaComputer.ComputerState.Snake)
			{
				this.ProcessMessagesKey();
				return;
			}
			if (this.currentState == GorillaComputer.ComputerState.Messages)
			{
				this.ProcessMessagesState(buttonPressed);
				this.UpdateScreen();
				return;
			}
			if (this.currentState == GorillaComputer.ComputerState.Startup)
			{
				if (buttonPressed == GorillaKeyboardBindings.delete && this.TryToggleStartupRoomCode())
				{
					return;
				}
				this.ProcessStartupState(buttonPressed);
				this.UpdateScreen();
				return;
			}
			else
			{
				if (this.currentState == GorillaComputer.ComputerState.Snake)
				{
					this.ProcessSnakeState(buttonPressed);
					this.UpdateScreen();
					return;
				}
				if (this.currentState != GorillaComputer.ComputerState.Room)
				{
					this.ResetSnakeSecretCode();
				}
				this.RequestTroopPopulation(false);
				bool flag = true;
				if (buttonPressed == GorillaKeyboardBindings.up)
				{
					flag = false;
					this.DecreaseState();
				}
				else if (buttonPressed == GorillaKeyboardBindings.down)
				{
					flag = false;
					this.IncreaseState();
				}
				if (flag)
				{
					switch (this.currentState)
					{
					case GorillaComputer.ComputerState.Name:
						this.ProcessNameState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Turn:
						this.ProcessTurnState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Mic:
						this.ProcessMicState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Room:
						this.ProcessRoomState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Queue:
						this.ProcessQueueState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Group:
						this.ProcessGroupState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Voice:
						this.ProcessVoiceState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.AutoMute:
						this.ProcessAutoMuteState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Credits:
						this.ProcessCreditsState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Visuals:
						this.ProcessVisualsState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.NameWarning:
						this.ProcessNameWarningState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Support:
						this.ProcessSupportState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Troop:
						this.ProcessTroopState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.KID:
						this.ProcessKIdState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Redemption:
						this.ProcessRedemptionState(buttonPressed);
						break;
					case GorillaComputer.ComputerState.Language:
						this.ProcessLanguageState(buttonPressed);
						break;
					}
				}
				this.UpdateScreen();
				return;
			}
		}

		public void OnModeSelectButtonPress(string gameMode, bool leftHand)
		{
			this.lastPressedGameMode = gameMode;
			this.lastPressedGameModeType = (GameModeType)GameMode.gameModeKeyByName.GetValueOrDefault(gameMode, 11);
			PlayerPrefs.SetString("currentGameModePostSI", gameMode);
			if (leftHand != this.leftHanded)
			{
				PlayerPrefs.SetInt("leftHanded", leftHand ? 1 : 0);
				this.leftHanded = leftHand;
			}
			PlayerPrefs.Save();
			if (FriendshipGroupDetection.Instance.IsInParty)
			{
				FriendshipGroupDetection.Instance.SendRequestPartyGameMode(gameMode);
				return;
			}
			this.SetGameModeWithoutButton(gameMode);
		}

		public void SetGameModeWithoutButton(string gameMode)
		{
			this.currentGameMode.Value = gameMode;
			this.UpdateGameModeText();
			PhotonNetworkController.Instance.UpdateTriggerScreens();
		}

		public void CompQueueUnlockButtonPress()
		{
			this.allowedInCompetitive = true;
			PlayerPrefs.SetInt("allowedInCompetitive", 1);
			PlayerPrefs.Save();
			if (RankedProgressionManager.Instance != null)
			{
				RankedProgressionManager.Instance.RequestUnlockCompetitiveQueue(true);
			}
		}

		private void SwitchState(GorillaComputer.ComputerState newState, bool clearStack = true)
		{
			if (this.currentComputerState == GorillaComputer.ComputerState.Mic && this.currentComputerState != newState)
			{
				this.updateCooldown = this.defaultUpdateCooldown;
			}
			else if (newState == GorillaComputer.ComputerState.Mic)
			{
				this.updateCooldown = this.micUpdateCooldown;
			}
			if (this.previousComputerState != this.currentComputerState)
			{
				this.previousComputerState = this.currentComputerState;
			}
			this.currentComputerState = newState;
			this.startupShowRoomCode = false;
			if (this.LoadingRoutine != null)
			{
				base.StopCoroutine(this.LoadingRoutine);
				this.LoadingRoutine = null;
			}
			if (clearStack)
			{
				this.stateStack.Clear();
			}
			this.stateStack.Push(newState);
		}

		private void PopState()
		{
			this.currentComputerState = this.previousComputerState;
			this.startupShowRoomCode = false;
			if (this.stateStack.Count <= 1)
			{
				Debug.LogError("Can't pop into an empty stack");
				return;
			}
			this.stateStack.Pop();
			this.UpdateScreen();
		}

		private void SwitchToLoadingState()
		{
			this.SwitchState(GorillaComputer.ComputerState.Loading, false);
		}

		private void ProcessStartupState(GorillaKeyboardBindings buttonPressed)
		{
			this.SwitchState(this.GetState(this.currentStateIndex), true);
		}

		public void JoinDefaultQueue()
		{
			this.JoinQueue("DEFAULT", false);
		}

		private bool IsValidTroopName(string troop)
		{
			return !string.IsNullOrEmpty(troop) && troop.Length <= 12 && (this.allowedInCompetitive || troop != "COMPETITIVE");
		}

		private string GetQueueNameForTroop(string troop)
		{
			return troop;
		}

		public void UpdateScreen()
		{
			if (NetworkSystem.Instance != null && !NetworkSystem.Instance.WrongVersion)
			{
				this.UpdateFunctionScreen();
				switch (this.currentState)
				{
				case GorillaComputer.ComputerState.Startup:
					this.StartupScreen();
					break;
				case GorillaComputer.ComputerState.Name:
					this.NameScreen();
					break;
				case GorillaComputer.ComputerState.Turn:
					this.TurnScreen();
					break;
				case GorillaComputer.ComputerState.Mic:
					this.MicScreen();
					break;
				case GorillaComputer.ComputerState.Room:
					this.RoomScreen();
					break;
				case GorillaComputer.ComputerState.Queue:
					this.QueueScreen();
					break;
				case GorillaComputer.ComputerState.Group:
					this.GroupScreen();
					break;
				case GorillaComputer.ComputerState.Voice:
					this.VoiceScreen();
					break;
				case GorillaComputer.ComputerState.AutoMute:
					this.AutomuteScreen();
					break;
				case GorillaComputer.ComputerState.Credits:
					this.CreditsScreen();
					break;
				case GorillaComputer.ComputerState.Visuals:
					this.VisualsScreen();
					break;
				case GorillaComputer.ComputerState.Time:
					this.TimeScreen();
					break;
				case GorillaComputer.ComputerState.NameWarning:
					this.NameWarningScreen();
					break;
				case GorillaComputer.ComputerState.Loading:
					this.LoadingScreen();
					break;
				case GorillaComputer.ComputerState.Support:
					this.SupportScreen();
					break;
				case GorillaComputer.ComputerState.Troop:
					this.TroopScreen();
					break;
				case GorillaComputer.ComputerState.KID:
					this.KIdScreen();
					break;
				case GorillaComputer.ComputerState.Redemption:
					this.RedemptionScreen();
					break;
				case GorillaComputer.ComputerState.Language:
					this.LanguageScreen();
					break;
				case GorillaComputer.ComputerState.Snake:
					this.SnakeScreen();
					break;
				case GorillaComputer.ComputerState.Messages:
					this.MessagesScreen();
					break;
				}
			}
			this.UpdateGameModeText();
			this.UpdateKeyLabelColors();
		}

		private void LoadingScreen()
		{
			GorillaComputer.<>c__DisplayClass351_0 CS$<>8__locals1 = new GorillaComputer.<>c__DisplayClass351_0();
			CS$<>8__locals1.<>4__this = this;
			if (this.LoadingRoutine != null)
			{
				return;
			}
			string text = "LOADING";
			CS$<>8__locals1.result = GorillaComputer.GetLocalisedText("LOADING_SCREEN", text, "Loading Screen").TrimEnd(new char[] { '.', '…', ' ' });
			this.LoadingRoutine = base.StartCoroutine(CS$<>8__locals1.<LoadingScreen>g__LoadingScreenLocal|0());
		}

		private void LimitedOnlineFunctionalityScreen()
		{
			string text = "NOT AVAILABLE IN RANKED PLAY";
			string localisedText = GorillaComputer.GetLocalisedText("LIMITED_ONLINE_FUNC", text, "Limited Functionality Screen");
			this.screenText.Set(localisedText);
		}

		private void NameCheckRateLimitedMessage()
		{
			string text = "\n\nTOO MANY NAME CHECKS!\nWAIT A MINUTE AND TRY AGAIN.";
			string localisedText = GorillaComputer.GetLocalisedText("NAME_CHECK_RATE_LIMITED", text, "Name Check Rate Limited");
			this.screenText.Append(localisedText);
		}

		private void UpdateGameModeText()
		{
			string text = "CURRENT MODE";
			string text2 = GorillaComputer.GetLocalisedText("CURRENT_MODE", text, "Limited Functionality Screen");
			string text4;
			if (!NetworkSystem.Instance.InRoom || GorillaGameManager.instance == null)
			{
				string text3 = text2;
				text = "-NOT IN ROOM-";
				text2 = GorillaComputer.GetLocalisedText("NOT_IN_ROOM", text, "Limited Functionality Screen");
				text4 = text3 + text2;
			}
			else
			{
				text4 = text2 + "\n" + GorillaGameManager.instance.GameModeName();
			}
			if (this.currentGameModeText.Value != text4)
			{
				this.currentGameModeText.Value = text4;
			}
		}

		private void UpdateFunctionScreen()
		{
			int stateIndex = this.GetStateIndex(this.currentState);
			if (!this.functionListTextDirty && stateIndex == this.functionListTextIndex && this.MaxVisibleFunctions == this.functionListTextMaxVisible)
			{
				return;
			}
			this.functionListTextDirty = false;
			this.functionListTextIndex = stateIndex;
			this.functionListTextMaxVisible = this.MaxVisibleFunctions;
			this.functionSelectText.Set(this.GetOrderListForScreen(this.currentState));
		}

		private void CheckAutoBanListForRoomName(string nameToCheck)
		{
			this.SwitchToLoadingState();
			this.CheckForBadRoomName(nameToCheck);
		}

		private void CheckAutoBanListForPlayerName(string nameToCheck)
		{
			this.SwitchToLoadingState();
			this.CheckForBadPlayerName(nameToCheck);
		}

		private void CheckAutoBanListForTroopName(string nameToCheck)
		{
			if (this.IsValidTroopName(this.troopToJoin))
			{
				this.SwitchToLoadingState();
				this.CheckForBadTroopName(nameToCheck);
			}
		}

		private void CheckForBadRoomName(string nameToCheck)
		{
			GorillaServer.Instance.CheckForBadName(new CheckForBadNameRequest
			{
				name = nameToCheck,
				forRoom = true,
				forTroop = false
			}, new Action<ExecuteFunctionResult>(this.OnRoomNameChecked), new Action<PlayFabError>(this.OnErrorNameCheck));
		}

		private void CheckForBadPlayerName(string nameToCheck)
		{
			GorillaServer.Instance.CheckForBadName(new CheckForBadNameRequest
			{
				name = nameToCheck,
				forRoom = false,
				forTroop = false
			}, new Action<ExecuteFunctionResult>(this.OnPlayerNameChecked), new Action<PlayFabError>(this.OnErrorNameCheck));
		}

		private void CheckForBadTroopName(string nameToCheck)
		{
			GorillaServer.Instance.CheckForBadName(new CheckForBadNameRequest
			{
				name = nameToCheck,
				forRoom = false,
				forTroop = true
			}, new Action<ExecuteFunctionResult>(this.OnTroopNameChecked), new Action<PlayFabError>(this.OnErrorNameCheck));
		}

		private void OnRoomNameChecked(ExecuteFunctionResult result)
		{
			object obj;
			if (((JsonObject)result.FunctionResult).TryGetValue("result", out obj))
			{
				switch (int.Parse(obj.ToString()))
				{
				case 0:
					if (FriendshipGroupDetection.Instance.IsInParty && !FriendshipGroupDetection.Instance.IsPartyWithinCollider(this.friendJoinCollider, false))
					{
						FriendshipGroupDetection.Instance.LeaveParty();
					}
					if (this.playerInVirtualStump)
					{
						if (CustomMapManager.IsInFeaturedMode())
						{
							CustomMapManager.PrepareFeaturedMapReloadOnRoomChange();
						}
						CustomMapManager.UnloadMap(false);
					}
					this.networkController.AttemptToJoinSpecificRoom(this.roomToJoin, FriendshipGroupDetection.Instance.IsInParty ? JoinType.ForceJoinWithParty : JoinType.Solo);
					break;
				case 1:
					this.roomToJoin = "";
					this.roomToJoin += (this.playerInVirtualStump ? this.VStumpRoomFullPrepend : "");
					this.SwitchToWarningState();
					break;
				case 2:
					this.roomToJoin = "";
					this.roomToJoin += (this.playerInVirtualStump ? this.VStumpRoomFullPrepend : "");
					GorillaGameManager.ForceStopGame_DisconnectAndDestroy();
					break;
				}
			}
			if (this.currentState == GorillaComputer.ComputerState.Loading)
			{
				this.PopState();
			}
		}

		private void OnPlayerNameChecked(ExecuteFunctionResult result)
		{
			object obj;
			if (((JsonObject)result.FunctionResult).TryGetValue("result", out obj))
			{
				switch (int.Parse(obj.ToString()))
				{
				case 0:
					NetworkSystem.Instance.SetMyNickName(this.currentName);
					CustomMapsTerminal.RequestDriverNickNameRefresh();
					break;
				case 1:
					NetworkSystem.Instance.SetMyNickName("gorilla");
					CustomMapsTerminal.RequestDriverNickNameRefresh();
					this.currentName = "gorilla";
					this.SwitchToWarningState();
					break;
				case 2:
					NetworkSystem.Instance.SetMyNickName("gorilla");
					CustomMapsTerminal.RequestDriverNickNameRefresh();
					this.currentName = "gorilla";
					GorillaGameManager.ForceStopGame_DisconnectAndDestroy();
					break;
				}
			}
			this.SetLocalNameTagText(this.currentName);
			this.savedName = this.currentName;
			PlayerPrefs.SetString("playerName", this.currentName);
			PlayerPrefs.Save();
			if (NetworkSystem.Instance.InRoom)
			{
				GorillaTagger.Instance.myVRRig.SendRPC("RPC_InitializeNoobMaterial", RpcTarget.All, new object[] { this.redValue, this.greenValue, this.blueValue });
			}
			if (this.currentState == GorillaComputer.ComputerState.Loading)
			{
				this.PopState();
			}
		}

		private void OnTroopNameChecked(ExecuteFunctionResult result)
		{
			object obj;
			if (((JsonObject)result.FunctionResult).TryGetValue("result", out obj))
			{
				switch (int.Parse(obj.ToString()))
				{
				case 0:
					this.JoinTroop(this.troopToJoin);
					break;
				case 1:
					this.troopToJoin = string.Empty;
					this.SwitchToWarningState();
					break;
				case 2:
					this.troopToJoin = string.Empty;
					GorillaGameManager.ForceStopGame_DisconnectAndDestroy();
					break;
				}
			}
			if (this.currentState == GorillaComputer.ComputerState.Loading)
			{
				this.PopState();
			}
		}

		private void OnErrorNameCheck(PlayFabError error)
		{
			this.nameCheckRateLimited = GorillaComputer.IsNameCheckRateLimited(error);
			if (this.currentState == GorillaComputer.ComputerState.Loading)
			{
				this.PopState();
			}
			GorillaComputer.OnErrorShared(error);
		}

		private static bool IsNameCheckRateLimited(PlayFabError error)
		{
			return error.ErrorMessage != null && error.ErrorMessage.Contains("HTTP status TooManyRequests");
		}

		public bool CheckAutoBanListForName(string nameToCheck)
		{
			nameToCheck = nameToCheck.ToLower();
			nameToCheck = new string(Array.FindAll<char>(nameToCheck.ToCharArray(), (char c) => char.IsLetterOrDigit(c)));
			foreach (string text in this.anywhereTwoWeek)
			{
				if (nameToCheck.IndexOf(text) >= 0)
				{
					return false;
				}
			}
			foreach (string text2 in this.anywhereOneWeek)
			{
				if (nameToCheck.IndexOf(text2) >= 0 && !nameToCheck.Contains("fagol"))
				{
					return false;
				}
			}
			string[] array = this.exactOneWeek;
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i] == nameToCheck)
				{
					return false;
				}
			}
			return true;
		}

		public void UpdateFailureText(string failMessage)
		{
			GorillaScoreboardTotalUpdater.instance.SetOfflineFailureText(failMessage);
			PhotonNetworkController.Instance.UpdateTriggerScreens();
			this.screenText.EnableFailedState(this.BuildFailureScreen(failMessage));
			this.functionSelectText.EnableFailedState(failMessage);
			this.UpdateKeyLabelColors();
		}

		private void RestoreFromFailureState()
		{
			GorillaScoreboardTotalUpdater.instance.ClearOfflineFailureText();
			PhotonNetworkController.Instance.UpdateTriggerScreens();
			this.screenText.DisableFailedState();
			this.functionSelectText.DisableFailedState();
		}

		public void GeneralFailureMessage(string failMessage)
		{
			this.generalFailureText = failMessage;
			this.isConnectedToMaster = false;
			NetworkSystem.Instance.SetWrongVersion();
			this.UpdateFailureText(failMessage);
			this.UpdateScreen();
		}

		private static void OnErrorShared(PlayFabError error)
		{
			if (error.Error == PlayFabErrorCode.NotAuthenticated)
			{
				PlayFabAuthenticator.instance.AuthenticateWithPlayFab();
			}
			else if (error.Error == PlayFabErrorCode.AccountBanned)
			{
				GorillaGameManager.ForceStopGame_DisconnectAndDestroy();
			}
			if (error.ErrorMessage == "The account making this request is currently banned")
			{
				using (Dictionary<string, List<string>>.Enumerator enumerator = error.ErrorDetails.GetEnumerator())
				{
					if (!enumerator.MoveNext())
					{
						return;
					}
					KeyValuePair<string, List<string>> keyValuePair = enumerator.Current;
					if (keyValuePair.Value[0] != "Indefinite")
					{
						GorillaComputer.instance.GeneralFailureMessage(string.Concat(new string[]
						{
							"YOUR ACCOUNT ",
							PlayFabAuthenticator.instance.GetPlayFabPlayerId(),
							" HAS BEEN BANNED. YOU WILL NOT BE ABLE TO PLAY UNTIL THE BAN EXPIRES.\nREASON: ",
							keyValuePair.Key,
							"\nHOURS LEFT: ",
							((int)((DateTime.Parse(keyValuePair.Value[0]) - DateTime.UtcNow).TotalHours + 1.0)).ToString()
						}));
						return;
					}
					GorillaComputer.instance.GeneralFailureMessage("YOUR ACCOUNT " + PlayFabAuthenticator.instance.GetPlayFabPlayerId() + " HAS BEEN BANNED INDEFINITELY.\nREASON: " + keyValuePair.Key);
					return;
				}
			}
			if (error.ErrorMessage == "The IP making this request is currently banned")
			{
				using (Dictionary<string, List<string>>.Enumerator enumerator = error.ErrorDetails.GetEnumerator())
				{
					if (enumerator.MoveNext())
					{
						KeyValuePair<string, List<string>> keyValuePair2 = enumerator.Current;
						if (keyValuePair2.Value[0] != "Indefinite")
						{
							GorillaComputer.instance.GeneralFailureMessage("THIS IP HAS BEEN BANNED. YOU WILL NOT BE ABLE TO PLAY UNTIL THE BAN EXPIRES.\nREASON: " + keyValuePair2.Key + "\nHOURS LEFT: " + ((int)((DateTime.Parse(keyValuePair2.Value[0]) - DateTime.UtcNow).TotalHours + 1.0)).ToString());
						}
						else
						{
							GorillaComputer.instance.GeneralFailureMessage("THIS IP HAS BEEN BANNED INDEFINITELY.\nREASON: " + keyValuePair2.Key);
						}
					}
				}
			}
		}

		private void DecreaseState()
		{
			int num = this.currentStateIndex;
			this.currentStateIndex--;
			if (this.GetState(this.currentStateIndex) == GorillaComputer.ComputerState.Time)
			{
				this.currentStateIndex--;
			}
			if (this.currentStateIndex < 0)
			{
				if (!this.LoopFunctionSelection)
				{
					this.currentStateIndex = num;
					return;
				}
				this.currentStateIndex = this.FunctionsCount - 1;
			}
			this.SwitchState(this.GetState(this.currentStateIndex), true);
		}

		private void IncreaseState()
		{
			int num = this.currentStateIndex;
			this.currentStateIndex++;
			if (this.GetState(this.currentStateIndex) == GorillaComputer.ComputerState.Time)
			{
				this.currentStateIndex++;
			}
			if (this.currentStateIndex >= this.FunctionsCount)
			{
				if (!this.LoopFunctionSelection)
				{
					this.currentStateIndex = num;
					return;
				}
				this.currentStateIndex = 0;
			}
			this.SwitchState(this.GetState(this.currentStateIndex), true);
		}

		public GorillaComputer.ComputerState GetState(int index)
		{
			GorillaComputer.ComputerState computerState;
			try
			{
				computerState = this._activeOrderList[index].State;
			}
			catch
			{
				computerState = this._activeOrderList[0].State;
			}
			return computerState;
		}

		public int GetStateIndex(GorillaComputer.ComputerState state)
		{
			for (int i = 0; i < this._activeOrderList.Count; i++)
			{
				if (this._activeOrderList[i].State == state)
				{
					return i;
				}
			}
			return -1;
		}

		public string GetOrderListForScreen(GorillaComputer.ComputerState currentState)
		{
			StringBuilder stringBuilder = new StringBuilder();
			int stateIndex = this.GetStateIndex(currentState);
			bool flag = this.MaxVisibleFunctions > 0 && this.FunctionsCount > this.MaxVisibleFunctions;
			int num = 0;
			int num2 = this.FunctionsCount;
			if (flag)
			{
				num2 = Mathf.Min(this.MaxVisibleFunctions, this.FunctionsCount);
				this.UpdateFunctionScrollOffset(stateIndex, num2);
				num = this._functionScrollOffset;
				if (num > 0)
				{
					stringBuilder.Append(this.ScrollUpIndicator);
				}
				stringBuilder.Append("\n");
			}
			int num3 = num + num2 - 1;
			for (int i = num; i <= num3; i++)
			{
				stringBuilder.Append(this.FunctionNames[i]);
				if (i == stateIndex)
				{
					stringBuilder.Append(this.Pointer);
				}
				if (i < num3)
				{
					stringBuilder.Append("\n");
				}
			}
			if (flag && num3 < this.FunctionsCount - 1)
			{
				stringBuilder.Append("\n").Append(this.ScrollDownIndicator);
			}
			return stringBuilder.ToString();
		}

		private void UpdateFunctionScrollOffset(int currentIndex, int visibleCount)
		{
			if (currentIndex < 0)
			{
				currentIndex = 0;
			}
			if (currentIndex < this._functionScrollOffset)
			{
				this._functionScrollOffset = currentIndex;
			}
			else if (currentIndex >= this._functionScrollOffset + visibleCount)
			{
				this._functionScrollOffset = currentIndex - visibleCount + 1;
			}
			this._functionScrollOffset = Mathf.Clamp(this._functionScrollOffset, 0, this.FunctionsCount - visibleCount);
		}

		private void GetCurrentTime()
		{
			this.tryGetTimeAgain = true;
			PlayFabClientAPI.GetTime(new GetTimeRequest(), new Action<GetTimeResult>(this.OnGetTimeSuccess), new Action<PlayFabError>(this.OnGetTimeFailure), null, null);
		}

		private void OnGetTimeSuccess(GetTimeResult result)
		{
			this.startupMillis = (long)(TimeSpan.FromTicks(result.Time.Ticks).TotalMilliseconds - (double)(Time.realtimeSinceStartup * 1000f));
			this.startupTime = result.Time - TimeSpan.FromSeconds((double)Time.realtimeSinceStartup);
			Action onServerTimeUpdated = this.OnServerTimeUpdated;
			if (onServerTimeUpdated == null)
			{
				return;
			}
			onServerTimeUpdated();
		}

		private void OnGetTimeFailure(PlayFabError error)
		{
			this.startupMillis = (long)(TimeSpan.FromTicks(DateTime.UtcNow.Ticks).TotalMilliseconds - (double)(Time.realtimeSinceStartup * 1000f));
			this.startupTime = DateTime.UtcNow - TimeSpan.FromSeconds((double)Time.realtimeSinceStartup);
			Action onServerTimeUpdated = this.OnServerTimeUpdated;
			if (onServerTimeUpdated != null)
			{
				onServerTimeUpdated();
			}
			if (error.Error == PlayFabErrorCode.NotAuthenticated)
			{
				PlayFabAuthenticator.instance.AuthenticateWithPlayFab();
				return;
			}
			if (error.Error == PlayFabErrorCode.AccountBanned)
			{
				GorillaGameManager.ForceStopGame_DisconnectAndDestroy();
			}
		}

		private void PlayerCountChangedCallback(NetPlayer player)
		{
			this.UpdateScreen();
		}

		private static void OnFirstJoinedRoom_IncrementSessionCount()
		{
			RoomSystem.JoinedRoomEvent -= new Action(GorillaComputer.OnFirstJoinedRoom_IncrementSessionCount);
			GorillaComputer.sessionCount++;
			PlayerPrefs.SetInt("sessionCount", GorillaComputer.sessionCount);
			PlayerPrefs.Save();
		}

		public void SetNameBySafety(bool isSafety)
		{
			if (!isSafety)
			{
				return;
			}
			PlayerPrefs.SetString("playerNameBackup", this.currentName);
			this.currentName = "gorilla" + Random.Range(0, 9999).ToString().PadLeft(4, '0');
			this.savedName = this.currentName;
			NetworkSystem.Instance.SetMyNickName(this.currentName);
			this.SetLocalNameTagText(this.currentName);
			PlayerPrefs.SetString("playerName", this.currentName);
			PlayerPrefs.Save();
			if (NetworkSystem.Instance.InRoom)
			{
				GorillaTagger.Instance.myVRRig.SendRPC("RPC_InitializeNoobMaterial", RpcTarget.All, new object[] { this.redValue, this.greenValue, this.blueValue });
			}
		}

		public void SetLocalNameTagText(string newName)
		{
			VRRig.LocalRig.SetNameTagText(newName);
		}

		public void SetComputerSettingsBySafety(bool isSafety, GorillaComputer.ComputerState[] toFilterOut, bool shouldHide)
		{
			this._activeOrderList = this.OrderList;
			if (!isSafety)
			{
				this._activeOrderList = this.OrderList;
				if (this._filteredStates.Count > 0 && toFilterOut.Length != 0)
				{
					for (int i = 0; i < toFilterOut.Length; i++)
					{
						if (this._filteredStates.Contains(toFilterOut[i]))
						{
							this._filteredStates.Remove(toFilterOut[i]);
						}
					}
				}
			}
			else if (shouldHide)
			{
				for (int j = 0; j < toFilterOut.Length; j++)
				{
					if (!this._filteredStates.Contains(toFilterOut[j]))
					{
						this._filteredStates.Add(toFilterOut[j]);
					}
				}
			}
			if (this._filteredStates.Count > 0)
			{
				int k = 0;
				int num = this._activeOrderList.Count;
				while (k < num)
				{
					if (this._filteredStates.Contains(this._activeOrderList[k].State))
					{
						this._activeOrderList.RemoveAt(k);
						k--;
						num--;
					}
					k++;
				}
			}
			this.FunctionsCount = this._activeOrderList.Count;
			this.FunctionNames.Clear();
			this.functionListTextDirty = true;
			this._activeOrderList.ForEach(delegate(GorillaComputer.StateOrderItem s)
			{
				string name = s.GetName();
				if (name.Length > this.highestCharacterCount)
				{
					this.highestCharacterCount = name.Length;
				}
				this.FunctionNames.Add(name);
			});
			for (int l = 0; l < this.FunctionsCount; l++)
			{
				int num2 = this.highestCharacterCount - this.FunctionNames[l].Length;
				for (int m = 0; m < num2; m++)
				{
					List<string> functionNames = this.FunctionNames;
					int num3 = l;
					functionNames[num3] += " ";
				}
			}
			this.UpdateScreen();
		}

		public void KID_SetVoiceChatSettingOnStart(bool voiceChatEnabled, Permission.ManagedByEnum managedBy, bool hasOptedInPreviously)
		{
			if (managedBy == Permission.ManagedByEnum.PROHIBITED)
			{
				return;
			}
			this.SetVoice(voiceChatEnabled, !hasOptedInPreviously);
		}

		private void SetVoice(bool setting, bool saveSetting = true)
		{
			this.voiceChatOn = (setting ? "TRUE" : "FALSE");
			if (setting && !KIDManager.CheckFeatureOptIn(EKIDFeatures.Voice_Chat, null).Item2)
			{
				KIDManager.SetFeatureOptIn(EKIDFeatures.Voice_Chat, true);
				KIDManager.SendOptInPermissions();
			}
			if (!saveSetting)
			{
				return;
			}
			PlayerPrefs.SetString("voiceChatOn", this.voiceChatOn);
			PlayerPrefs.Save();
		}

		public bool CheckVoiceChatEnabled()
		{
			return this.voiceChatOn == "TRUE";
		}

		private void SetVoiceChatBySafety(bool voiceChatEnabled, Permission.ManagedByEnum managedBy)
		{
			bool flag = !voiceChatEnabled;
			this.SetComputerSettingsBySafety(flag, new GorillaComputer.ComputerState[]
			{
				GorillaComputer.ComputerState.Voice,
				GorillaComputer.ComputerState.AutoMute,
				GorillaComputer.ComputerState.Mic
			}, false);
			string text = PlayerPrefs.GetString("voiceChatOn", "");
			if (KIDManager.KidEnabledAndReady)
			{
				Permission permissionDataByFeature = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Voice_Chat);
				if (permissionDataByFeature != null)
				{
					ValueTuple<bool, bool> valueTuple = KIDManager.CheckFeatureOptIn(EKIDFeatures.Voice_Chat, permissionDataByFeature);
					if (valueTuple.Item1 && !valueTuple.Item2)
					{
						text = "FALSE";
					}
				}
				else
				{
					Debug.LogErrorFormat("[KID] Could not find permission data for [" + EKIDFeatures.Voice_Chat.ToStandardisedString() + "]", Array.Empty<object>());
				}
			}
			switch (managedBy)
			{
			case Permission.ManagedByEnum.PLAYER:
				if (string.IsNullOrEmpty(text))
				{
					this.voiceChatOn = (voiceChatEnabled ? "TRUE" : "FALSE");
				}
				else
				{
					this.voiceChatOn = text;
				}
				break;
			case Permission.ManagedByEnum.GUARDIAN:
				if (KIDManager.GetPermissionDataByFeature(EKIDFeatures.Voice_Chat).Enabled)
				{
					if (string.IsNullOrEmpty(text))
					{
						this.voiceChatOn = "TRUE";
					}
					else
					{
						this.voiceChatOn = text;
					}
				}
				else
				{
					this.voiceChatOn = "FALSE";
				}
				break;
			case Permission.ManagedByEnum.PROHIBITED:
				this.voiceChatOn = "FALSE";
				break;
			}
			RigContainer.RefreshAllRigVoices();
			GTDev.Log<string>("[KID] On Session Update - Voice Chat Permission changed - Has enabled voiceChat? [" + voiceChatEnabled.ToString() + "]", null);
		}

		public void SetNametagSetting(bool setting, Permission.ManagedByEnum managedBy, bool hasOptedInPreviously)
		{
			if (managedBy == Permission.ManagedByEnum.PROHIBITED)
			{
				return;
			}
			if (managedBy == Permission.ManagedByEnum.GUARDIAN)
			{
				int @int = PlayerPrefs.GetInt(this.NameTagPlayerPref, 1);
				setting = setting && @int == 1;
				this.UpdateNametagSetting(setting, false);
				return;
			}
			setting = PlayerPrefs.GetInt(this.NameTagPlayerPref, setting ? 1 : 0) == 1;
			this.UpdateNametagSetting(setting, !hasOptedInPreviously && setting);
		}

		public static void RegisterOnNametagSettingChanged(Action<bool> callback)
		{
			GorillaComputer.onNametagSettingChangedAction = (Action<bool>)Delegate.Combine(GorillaComputer.onNametagSettingChangedAction, callback);
		}

		public static void UnregisterOnNametagSettingChanged(Action<bool> callback)
		{
			GorillaComputer.onNametagSettingChangedAction = (Action<bool>)Delegate.Remove(GorillaComputer.onNametagSettingChangedAction, callback);
		}

		private void UpdateNametagSetting(bool newSettingValue, bool saveSetting = true)
		{
			if (newSettingValue)
			{
				KIDManager.SetFeatureOptIn(EKIDFeatures.Custom_Nametags, true);
			}
			this.NametagsEnabled = newSettingValue;
			NetworkSystem.Instance.SetMyNickName(this.NametagsEnabled ? this.savedName : NetworkSystem.Instance.GetMyDefaultName());
			if (NetworkSystem.Instance.InRoom)
			{
				GorillaTagger.Instance.myVRRig.SendRPC("RPC_InitializeNoobMaterial", RpcTarget.All, new object[] { this.redValue, this.greenValue, this.blueValue });
			}
			Action<bool> action = GorillaComputer.onNametagSettingChangedAction;
			if (action != null)
			{
				action(this.NametagsEnabled);
			}
			if (!saveSetting)
			{
				return;
			}
			int num = (this.NametagsEnabled ? 1 : 0);
			PlayerPrefs.SetInt(this.NameTagPlayerPref, num);
			PlayerPrefs.Save();
		}

		public void SetInVirtualStump(bool inVirtualStump)
		{
			GrowingSnowballThrowable.ForceAOEEnabled = inVirtualStump;
			this.playerInVirtualStump = inVirtualStump;
			this.roomToJoin = (this.playerInVirtualStump ? (this.VStumpRoomFullPrepend + this.roomToJoin) : this.StripVStumpRoomPrefix(this.roomToJoin));
		}

		public bool IsPlayerInVirtualStump()
		{
			return this.playerInVirtualStump;
		}

		public void SetLimitOnlineScreens(bool isLimited)
		{
			this.limitOnlineScreens = isLimited;
			this.UpdateScreen();
		}

		private void InitializeGroupState()
		{
			this.groupMapJoin = PlayerPrefs.GetString("groupMapJoin", "FOREST");
			this.groupMapJoinIndex = PlayerPrefs.GetInt("groupMapJoinIndex", 0);
			this.allowedMapsToJoin = this.friendJoinCollider.myAllowedMapsToJoin;
		}

		public void RegisterPrimaryJoinTrigger(GorillaNetworkJoinTrigger trigger)
		{
			this.primaryTriggersByZone[trigger.networkZone] = trigger;
		}

		private GorillaNetworkJoinTrigger GetSelectedMapJoinTrigger()
		{
			string text = this.groupMapJoin.ToLowerInvariant();
			if (Array.IndexOf<string>(this.allowedMapsToJoin, text) < 0)
			{
				text = this.allowedMapsToJoin[Mathf.Min(this.allowedMapsToJoin.Length - 1, this.groupMapJoinIndex)];
			}
			GorillaNetworkJoinTrigger gorillaNetworkJoinTrigger;
			this.primaryTriggersByZone.TryGetValue(text, out gorillaNetworkJoinTrigger);
			return gorillaNetworkJoinTrigger;
		}

		public GorillaNetworkJoinTrigger GetJoinTriggerForZone(string zone)
		{
			GorillaNetworkJoinTrigger gorillaNetworkJoinTrigger;
			this.primaryTriggersByZone.TryGetValue(zone, out gorillaNetworkJoinTrigger);
			return gorillaNetworkJoinTrigger;
		}

		public GorillaNetworkJoinTrigger GetJoinTriggerFromFullGameModeString(string gameModeString)
		{
			return this.GetJoinTriggerForZone(GameModeString.ZoneFromPropertyString(gameModeString));
		}

		public void OnGroupJoinButtonPress(int mapJoinIndex, GorillaFriendCollider chosenFriendJoinCollider)
		{
			GTDev.Log<string>("On Group button press. Map:" + mapJoinIndex.ToString() + " - collider: " + chosenFriendJoinCollider.name, null);
			if (mapJoinIndex >= this.allowedMapsToJoin.Length)
			{
				this.roomNotAllowed = true;
				this.currentStateIndex = 0;
				this.SwitchState(this.GetState(this.currentStateIndex), true);
				return;
			}
			GorillaNetworkJoinTrigger selectedMapJoinTrigger = this.GetSelectedMapJoinTrigger();
			if (!FriendshipGroupDetection.Instance.IsInParty)
			{
				if (NetworkSystem.Instance.InRoom && NetworkSystem.Instance.SessionIsPrivate)
				{
					PhotonNetworkController.Instance.SetFriendIDList(chosenFriendJoinCollider.playerIDsCurrentlyTouching);
					GTDev.Log<string>("Friend IDs: " + string.Join(", ", this.networkController.FriendIDList), null);
					PhotonNetworkController.Instance.shuffler = Random.Range(0, 99).ToString().PadLeft(2, '0') + Random.Range(0, 99999999).ToString().PadLeft(8, '0');
					PhotonNetworkController.Instance.keyStr = Random.Range(0, 99999999).ToString().PadLeft(8, '0');
					RoomSystem.SendNearbyFollowCommand(chosenFriendJoinCollider, PhotonNetworkController.Instance.shuffler, PhotonNetworkController.Instance.keyStr);
					PhotonNetwork.SendAllOutgoingCommands();
					PhotonNetworkController.Instance.AttemptToJoinPublicRoom(selectedMapJoinTrigger, JoinType.JoinWithNearby, null, false);
					this.currentStateIndex = 0;
					this.SwitchState(this.GetState(this.currentStateIndex), true);
				}
				return;
			}
			if (selectedMapJoinTrigger != null && selectedMapJoinTrigger.CanPartyJoin())
			{
				PhotonNetworkController.Instance.AttemptToJoinPublicRoom(selectedMapJoinTrigger, JoinType.ForceJoinWithParty, null, false);
				this.currentStateIndex = 0;
				this.SwitchState(this.GetState(this.currentStateIndex), true);
				return;
			}
			this.UpdateScreen();
		}

		private void ProcessGroupState(GorillaKeyboardBindings buttonPressed)
		{
			if (this.limitOnlineScreens)
			{
				return;
			}
			switch (buttonPressed)
			{
			case GorillaKeyboardBindings.one:
				this.SetGroupMapJoin("FOREST", 0);
				break;
			case GorillaKeyboardBindings.two:
				this.SetGroupMapJoin("CANYON", 1);
				break;
			case GorillaKeyboardBindings.three:
				this.SetGroupMapJoin("CITY", 2);
				break;
			default:
				if (buttonPressed == GorillaKeyboardBindings.enter)
				{
					this.OnGroupJoinButtonPress(Mathf.Min(this.allowedMapsToJoin.Length - 1, this.groupMapJoinIndex), this.friendJoinCollider);
				}
				break;
			}
			this.roomFull = false;
		}

		private void SetGroupMapJoin(string groupMap, int groupMapIndex)
		{
			this.groupMapJoin = groupMap;
			this.groupMapJoinIndex = groupMapIndex;
			PlayerPrefs.SetString("groupMapJoin", this.groupMapJoin);
			PlayerPrefs.SetInt("groupMapJoinIndex", this.groupMapJoinIndex);
			PlayerPrefs.Save();
		}

		private void GroupScreen()
		{
			if (this.limitOnlineScreens)
			{
				this.LimitedOnlineFunctionalityScreen();
				return;
			}
			string text = ((this.allowedMapsToJoin.Length > 1) ? this.groupMapJoin : this.allowedMapsToJoin[0].ToUpper());
			string text2 = "";
			string text3;
			string text4;
			if (this.allowedMapsToJoin.Length > 1)
			{
				text3 = "\n\nUSE NUMBER KEYS TO SELECT DESTINATION\n1: FOREST, 2: CANYON, 3: CITY.";
				text4 = GorillaComputer.GetLocalisedText("GROUP_SCREEN_DESTINATIONS", text3, "Groups Screen");
				text2 = GorillaComputer.HighlightNumberedEntries(GorillaComputer.HighlightNumberKeys(text4));
			}
			text3 = "\n\nACTIVE ZONE WILL BE:";
			text4 = GorillaComputer.GetLocalisedText("GROUP_SCREEN_ACTIVE_ZONES", text3, "Groups Screen");
			string text5 = text4.TrailingSpace();
			text5 = text5 + text + text2;
			if (FriendshipGroupDetection.Instance.IsInParty)
			{
				GorillaNetworkJoinTrigger selectedMapJoinTrigger = this.GetSelectedMapJoinTrigger();
				string text6 = "";
				if (!selectedMapJoinTrigger.CanPartyJoin())
				{
					text3 = "\n\n<color=red>CANNOT JOIN BECAUSE YOUR GROUP IS NOT HERE</color>";
					text4 = GorillaComputer.GetLocalisedText("GROUP_SCREEN_CANNOT_JOIN", text3, "Groups Screen");
					text6 = text4;
				}
				text3 = "PRESS ENTER TO JOIN A PUBLIC GAME WITH YOUR FRIENDSHIP GROUP.";
				text4 = GorillaComputer.GetLocalisedText("GROUP_SCREEN_ENTER_PARTY", text3, "Groups Screen");
				this.screenText.Set(text4);
				text5 += text6;
				this.screenText.Append(text5);
				return;
			}
			text3 = "PRESS ENTER TO JOIN A PUBLIC GAME AND BRING EVERYONE IN THIS ROOM WITH YOU.";
			text4 = GorillaComputer.GetLocalisedText("GROUP_SCREEN_ENTER_NOPARTY", text3, "Groups Screen");
			this.screenText.Set(text4);
			this.screenText.Append(text5);
		}

		public static Color? GetFunctionKeyColor(GorillaKeyboardBindings binding)
		{
			if (!GorillaComputer.functionKeyColorsEnabled)
			{
				return null;
			}
			if (binding - GorillaKeyboardBindings.up <= 6 || binding - GorillaKeyboardBindings.option4 <= 2)
			{
				return new Color?(GorillaComputer.FunctionKeyColor);
			}
			return null;
		}

		private bool IsKeyLabelColorActive(GorillaKeyboardBindings binding)
		{
			GorillaComputer.ComputerState currentState = this.currentState;
			if (currentState == GorillaComputer.ComputerState.Queue)
			{
				return binding != GorillaKeyboardBindings.option3 || this.allowedInCompetitive;
			}
			if (currentState != GorillaComputer.ComputerState.Visuals)
			{
				return currentState != GorillaComputer.ComputerState.Troop || this.IsTroopOptionShown(binding);
			}
			if (binding != GorillaKeyboardBindings.option3)
			{
				return binding != GorillaKeyboardBindings.option4 || SubscriptionManager.IsLocalSubscribed();
			}
			return SubscriptionManager.IsSubscriptionFeatureAvailable(SubscriptionManager.SubscriptionFeatures.IOBT);
		}

		private bool IsTroopOptionShown(GorillaKeyboardBindings binding)
		{
			if (this.limitOnlineScreens || !this.IsValidTroopName(this.troopName) || !KIDManager.HasPermissionToUseFeature(EKIDFeatures.Groups) || !KIDManager.HasPermissionToUseFeature(EKIDFeatures.Multiplayer))
			{
				return false;
			}
			if (binding != GorillaKeyboardBindings.option1)
			{
				return binding != GorillaKeyboardBindings.option2 || this.troopQueueActive;
			}
			return !this.troopQueueActive;
		}

		public static bool OptionTextAndKeyColorsEnabled
		{
			get
			{
				return GorillaComputer.optionTextAndKeyColorsEnabled;
			}
			set
			{
				if (GorillaComputer.optionTextAndKeyColorsEnabled == value)
				{
					return;
				}
				GorillaComputer.optionTextAndKeyColorsEnabled = value;
				Action action = GorillaComputer.onKeyLabelColorsChanged;
				if (action == null)
				{
					return;
				}
				action();
			}
		}

		public static void RegisterOnKeyLabelColorsChanged(Action callback)
		{
			GorillaComputer.onKeyLabelColorsChanged = (Action)Delegate.Combine(GorillaComputer.onKeyLabelColorsChanged, callback);
		}

		public static void UnregisterOnKeyLabelColorsChanged(Action callback)
		{
			GorillaComputer.onKeyLabelColorsChanged = (Action)Delegate.Remove(GorillaComputer.onKeyLabelColorsChanged, callback);
		}

		public bool TryGetKeyLabelColor(GorillaKeyboardBindings binding, out Color color)
		{
			color = default(Color);
			Dictionary<GorillaKeyboardBindings, Color> dictionary;
			return GorillaComputer.optionTextAndKeyColorsEnabled && !this.screenText.IsFailed && GorillaComputer.optionKeyBodyColorsEnabled && (GorillaComputer.pageKeyLabelColors.TryGetValue(this.currentState, out dictionary) && dictionary.TryGetValue(binding, out color)) && this.IsKeyLabelColorActive(binding);
		}

		private void UpdateKeyLabelColors()
		{
			bool isFailed = this.screenText.IsFailed;
			ulong coloredKeys = this.GetColoredKeys();
			GorillaComputer.ComputerState? computerState = this.keyLabelColorsState;
			GorillaComputer.ComputerState currentState = this.currentState;
			if (((computerState.GetValueOrDefault() == currentState) & (computerState != null)) && this.keyLabelColorsFailed == isFailed && this.keyLabelColorsActiveKeys == coloredKeys)
			{
				return;
			}
			this.keyLabelColorsState = new GorillaComputer.ComputerState?(this.currentState);
			this.keyLabelColorsFailed = isFailed;
			this.keyLabelColorsActiveKeys = coloredKeys;
			Action action = GorillaComputer.onKeyLabelColorsChanged;
			if (action == null)
			{
				return;
			}
			action();
		}

		private ulong GetColoredKeys()
		{
			Dictionary<GorillaKeyboardBindings, Color> dictionary;
			if (!GorillaComputer.pageKeyLabelColors.TryGetValue(this.currentState, out dictionary))
			{
				return 0UL;
			}
			ulong num = 0UL;
			foreach (GorillaKeyboardBindings gorillaKeyboardBindings in dictionary.Keys)
			{
				if (this.IsKeyLabelColorActive(gorillaKeyboardBindings))
				{
					num |= 1UL << (int)gorillaKeyboardBindings;
				}
			}
			return num;
		}

		private static bool TryColorSentences(string text, out string colored, params Color[] colors)
		{
			if (!GorillaComputer.optionTextAndKeyColorsEnabled)
			{
				colored = text;
				return false;
			}
			if (GorillaComputer.coloredSentencesCache.TryGetValue(text, out colored))
			{
				return colored != text;
			}
			colored = text;
			GorillaComputer.coloredSentencesCache[text] = text;
			string text2 = text.Trim();
			if (text2.Length == 0)
			{
				return false;
			}
			List<string> list = GorillaComputer.SplitNonEmpty(text2.Split('\n', StringSplitOptions.None));
			if (list.Count != colors.Length)
			{
				list = GorillaComputer.SplitNonEmpty(GorillaComputer.sentenceEnd.Split(text2));
			}
			if (list.Count != colors.Length)
			{
				return false;
			}
			string text3 = GorillaComputer.FindOptionWord(GorillaComputer.optionNumber.Matches(text2));
			int num = text.IndexOf(text2, StringComparison.Ordinal);
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append(text, 0, num);
			for (int i = 0; i < list.Count; i++)
			{
				if (i > 0)
				{
					stringBuilder.Append('\n');
				}
				GorillaComputer.AppendOptionHighlighted(stringBuilder, list[i], colors[i], text3);
			}
			stringBuilder.Append(text, num + text2.Length, text.Length - num - text2.Length);
			colored = stringBuilder.ToString();
			GorillaComputer.coloredSentencesCache[text] = colored;
			return true;
		}

		private static bool TryColorOptionNumbers(string text, out string colored, [TupleElementNames(new string[] { "number", "color" })] params ValueTuple<int, Color>[] options)
		{
			if (!GorillaComputer.optionTextAndKeyColorsEnabled)
			{
				colored = text;
				return false;
			}
			if (GorillaComputer.coloredSentencesCache.TryGetValue(text, out colored))
			{
				return colored != text;
			}
			colored = text;
			GorillaComputer.coloredSentencesCache[text] = text;
			MatchCollection matchCollection = GorillaComputer.optionNumber.Matches(text);
			string text2 = GorillaComputer.FindOptionWord(matchCollection);
			if (text2 == null)
			{
				return false;
			}
			List<ValueTuple<Match, Color>> list = new List<ValueTuple<Match, Color>>();
			foreach (object obj in matchCollection)
			{
				Match match = (Match)obj;
				if (!(match.Groups[1].Value != text2))
				{
					int number2 = int.Parse(match.Groups[2].Value);
					int num = Array.FindIndex<ValueTuple<int, Color>>(options, ([TupleElementNames(new string[] { "number", "color" })] ValueTuple<int, Color> o) => o.Item1 == number2);
					if (num < 0)
					{
						return false;
					}
					list.Add(new ValueTuple<Match, Color>(match, options[num].Item2));
				}
			}
			for (int i = 0; i < options.Length; i++)
			{
				ValueTuple<int, Color> valueTuple = options[i];
				int number = valueTuple.Item1;
				if (list.FindAll(([TupleElementNames(new string[] { "match", "color" })] ValueTuple<Match, Color> f) => int.Parse(f.Item1.Groups[2].Value) == number).Count != 1)
				{
					return false;
				}
			}
			StringBuilder stringBuilder = new StringBuilder();
			int num2 = 0;
			foreach (ValueTuple<Match, Color> valueTuple2 in list)
			{
				Match item = valueTuple2.Item1;
				Color item2 = valueTuple2.Item2;
				stringBuilder.Append(text, num2, item.Index - num2);
				GorillaComputer.AppendColored(stringBuilder, item.Value, item2);
				num2 = item.Index + item.Length;
			}
			stringBuilder.Append(text, num2, text.Length - num2);
			colored = stringBuilder.ToString();
			GorillaComputer.coloredSentencesCache[text] = colored;
			return true;
		}

		private static string FindOptionWord(MatchCollection matches)
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			string text = null;
			foreach (object obj in matches)
			{
				string value = ((Match)obj).Groups[1].Value;
				int num;
				dictionary.TryGetValue(value, out num);
				num = (dictionary[value] = num + 1);
				if (text == null || num > dictionary[text])
				{
					text = value;
				}
			}
			return text;
		}

		private static void AppendOptionHighlighted(StringBuilder builder, string line, Color color, string optionWord)
		{
			if (optionWord != null && color.a > 0f)
			{
				foreach (object obj in GorillaComputer.optionNumber.Matches(line))
				{
					Match match = (Match)obj;
					if (!(match.Groups[1].Value != optionWord))
					{
						builder.Append(line, 0, match.Index);
						GorillaComputer.AppendColored(builder, match.Value, color);
						builder.Append(line, match.Index + match.Length, line.Length - match.Index - match.Length);
						return;
					}
				}
			}
			builder.Append(line);
		}

		private static string HighlightPhrase(string text, string[] phrases)
		{
			if (!GorillaComputer.optionTextAndKeyColorsEnabled || string.IsNullOrEmpty(text))
			{
				return text;
			}
			foreach (string text2 in phrases)
			{
				int num = text.IndexOf(text2, StringComparison.OrdinalIgnoreCase);
				if (num >= 0)
				{
					StringBuilder stringBuilder = new StringBuilder();
					stringBuilder.Append(text, 0, num);
					GorillaComputer.AppendColored(stringBuilder, text.Substring(num, text2.Length), GorillaComputer.OptionTextHighlightColor);
					stringBuilder.Append(text, num + text2.Length, text.Length - num - text2.Length);
					return stringBuilder.ToString();
				}
			}
			return text;
		}

		private static string HighlightNumberKeys(string text)
		{
			return GorillaComputer.HighlightPhrase(text, GorillaComputer.numberKeysPhrases);
		}

		public static string HighlightEnterKey(string text)
		{
			return GorillaComputer.HighlightPhrase(text, GorillaComputer.enterKeyPhrases);
		}

		private static string HighlightVolumeRange(string text)
		{
			return GorillaComputer.HighlightPhrase(text, GorillaComputer.volumeRangePhrases);
		}

		private static string HighlightNumberedEntries(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return text;
			}
			return GorillaComputer.numberedEntry.Replace(text, (Match match) => GorillaComputer.HighlightNumber(match.Groups[1].Value));
		}

		private static string HighlightNumber(string number)
		{
			if (!GorillaComputer.optionTextAndKeyColorsEnabled)
			{
				return number + ")";
			}
			StringBuilder stringBuilder = new StringBuilder();
			GorillaComputer.AppendColored(stringBuilder, number + ")", GorillaComputer.OptionTextHighlightColor);
			return stringBuilder.ToString();
		}

		private static void AppendColored(StringBuilder builder, string text, Color color)
		{
			if (color.a <= 0f)
			{
				builder.Append(text);
				return;
			}
			builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(GorillaComputer.OptionTextHighlightColor)).Append('>')
				.Append(text)
				.Append("</color>");
		}

		private static List<string> SplitNonEmpty(string[] pieces)
		{
			List<string> list = new List<string>();
			for (int i = 0; i < pieces.Length; i++)
			{
				string text = pieces[i].Trim();
				if (text.Length > 0)
				{
					list.Add(text);
				}
			}
			return list;
		}

		private static bool ShowsMailSteamWarning
		{
			get
			{
				return true;
			}
		}

		private void ProcessMessagesKey()
		{
			if (this.currentState == GorillaComputer.ComputerState.Messages && this.mailCheckoutState == GorillaComputer.MailCheckoutState.InProgress)
			{
				return;
			}
			if (this.currentState != GorillaComputer.ComputerState.Messages)
			{
				if (this.mailCheckoutState != GorillaComputer.MailCheckoutState.InProgress && (this.mailCheckoutState != GorillaComputer.MailCheckoutState.Done || this.mailCheckoutResultSeen))
				{
					this.mailCheckoutState = GorillaComputer.MailCheckoutState.None;
					this.mailIndex = 0;
				}
				this.SwitchState(GorillaComputer.ComputerState.Messages, true);
			}
			else
			{
				this.mailCheckoutState = GorillaComputer.MailCheckoutState.None;
				if (BananaMail.Status == BananaMail.BananaMailStatus.ready)
				{
					this.mailIndex = (this.mailIndex + 1) % (BananaMail.Messages.Length + 1);
				}
			}
			this.mailPage = 0;
			this.UpdateScreen();
		}

		private void ProcessMessagesState(GorillaKeyboardBindings buttonPressed)
		{
			switch (buttonPressed)
			{
			case GorillaKeyboardBindings.up:
				if (this.mailPage > 0)
				{
					this.mailPage--;
					return;
				}
				break;
			case GorillaKeyboardBindings.down:
				if (this.mailPage < this.mailPageCount - 1)
				{
					this.mailPage++;
					return;
				}
				break;
			case GorillaKeyboardBindings.delete:
				this.ProcessStartupState(buttonPressed);
				break;
			case GorillaKeyboardBindings.enter:
				break;
			case GorillaKeyboardBindings.option1:
				this.TryStartMailCheckout();
				return;
			default:
				return;
			}
		}

		private void TryStartMailCheckout()
		{
			if (this.mailCheckoutState == GorillaComputer.MailCheckoutState.None)
			{
				if (BananaMail.Status != BananaMail.BananaMailStatus.ready || this.mailIndex >= BananaMail.Messages.Length || !BananaMail.Messages[this.mailIndex].OffersFanClubSignUp)
				{
					return;
				}
				if (this.ShowMailCheckoutBlocked())
				{
					return;
				}
				if (GorillaComputer.ShowsMailSteamWarning)
				{
					this.mailCheckoutState = GorillaComputer.MailCheckoutState.SteamWarning;
					this.mailPage = 0;
					return;
				}
			}
			else if (this.mailCheckoutState != GorillaComputer.MailCheckoutState.SteamWarning)
			{
				return;
			}
			if (this.ShowMailCheckoutBlocked())
			{
				return;
			}
			this.mailCheckoutState = GorillaComputer.MailCheckoutState.InProgress;
			this.mailCheckoutResultSeen = false;
			if (!FanClubCheckout.Start(SubscriptionManager.SubscriptionTerm.MONTHLY, new Action<FanClubCheckout.Result>(this.OnMailCheckoutComplete)))
			{
				this.mailCheckoutState = (FanClubCheckout.InProgress ? GorillaComputer.MailCheckoutState.Busy : GorillaComputer.MailCheckoutState.Unavailable);
			}
		}

		private bool ShowMailCheckoutBlocked()
		{
			if (SubscriptionManager.IsLocalSubscribed())
			{
				this.mailCheckoutState = GorillaComputer.MailCheckoutState.AlreadySubscribed;
			}
			else if (FanClubCheckout.InProgress)
			{
				this.mailCheckoutState = GorillaComputer.MailCheckoutState.Busy;
			}
			else
			{
				if (FanClubCheckout.CanStart)
				{
					return false;
				}
				this.mailCheckoutState = GorillaComputer.MailCheckoutState.Unavailable;
			}
			this.mailPage = 0;
			return true;
		}

		private void OnMailCheckoutComplete(FanClubCheckout.Result result)
		{
			if (this.mailCheckoutState != GorillaComputer.MailCheckoutState.InProgress)
			{
				return;
			}
			this.mailCheckoutState = GorillaComputer.MailCheckoutState.Done;
			this.mailCheckoutResult = result;
			this.mailCheckoutResultSeen = false;
			if (this.currentState == GorillaComputer.ComputerState.Messages)
			{
				this.UpdateScreen();
			}
		}

		private void OnBananaMailStatusChange()
		{
			if (this.currentState == GorillaComputer.ComputerState.Messages)
			{
				this.UpdateScreen();
			}
		}

		private void MessagesScreen()
		{
			string localisedText = GorillaComputer.GetLocalisedText("MAIL_EXIT_HINT", "DELETE: EXIT", "Messages Screen");
			this.mailContentLines.Clear();
			if (BananaMail.Status != BananaMail.BananaMailStatus.ready)
			{
				this.mailContentLines.Add(GorillaComputer.GetLocalisedText("MAIL_UNAVAILABLE_TITLE", "NO BANANA", "Messages Screen"));
				this.mailContentLines.Add(string.Empty);
				GorillaComputer.WrapMailText(GorillaComputer.GetLocalisedText("MAIL_UNAVAILABLE", "TRY AGAIN LATER.", "Messages Screen"), this.mailContentLines);
				this.DrawMailScreen("BANAN@MAIL =", localisedText, localisedText, true);
				return;
			}
			BananaMail.BananaMailMessage[] messages = BananaMail.Messages;
			string localisedText2 = GorillaComputer.GetLocalisedText("MAIL_NEXT_HINT", "PRESS BANANA FOR THE NEXT MESSAGE", "Messages Screen");
			if (this.mailCheckoutState != GorillaComputer.MailCheckoutState.None)
			{
				this.MailCheckoutScreen(localisedText2, localisedText);
				return;
			}
			if (this.mailIndex >= messages.Length)
			{
				this.mailContentLines.Add(GorillaComputer.GetLocalisedText("MAIL_END", "HAVE A BANANA!", "Messages Screen"));
				this.mailContentLines.Add(string.Empty);
				this.mailContentLines.AddRange(GorillaComputer.MailEndBanana);
				string text = GorillaComputer.GetLocalisedText("MAIL_UNAVAILABLE_TITLE", "NO BANANA", "Messages Screen") + "\n" + localisedText;
				this.DrawMailScreen("BANAN@MAIL =", text, text, false);
				return;
			}
			BananaMail.BananaMailMessage bananaMailMessage = messages[this.mailIndex];
			BananaMail.MarkMessageRead(bananaMailMessage.GetId());
			string text2 = ((bananaMailMessage.SubjectKey != null) ? GorillaComputer.GetLocalisedText(bananaMailMessage.SubjectKey, bananaMailMessage.Subject, "Messages Screen") : bananaMailMessage.Subject);
			string text3 = ((bananaMailMessage.BodyKey != null) ? GorillaComputer.GetLocalisedText(bananaMailMessage.BodyKey, bananaMailMessage.Body, "Messages Screen") : bananaMailMessage.Body);
			GorillaComputer.WrapMailText(GorillaComputer.GetLocalisedText("MAIL_SENT", "SENT:", "Messages Screen") + " " + bananaMailMessage.Sent.ToString("M/d/yyyy", CultureInfo.InvariantCulture), this.mailContentLines);
			GorillaComputer.WrapMailText(GorillaComputer.GetLocalisedText("MAIL_SUBJECT", "SUBJ:", "Messages Screen") + " " + text2, this.mailContentLines);
			this.mailContentLines.Add(string.Empty);
			this.AddMailBody(text3, bananaMailMessage.HighlightPhrases);
			string text4 = "BANAN@MAIL = " + GorillaComputer.GetLocalisedText("MAIL_MESSAGE_NUMBER", "MSG", "Messages Screen") + string.Format(" {0}/{1}", this.mailIndex + 1, messages.Length);
			string localisedText3 = GorillaComputer.GetLocalisedText("MAIL_PAGE_HINT", "UP/DOWN: PAGE", "Messages Screen");
			this.DrawMailScreen(text4, string.Concat(new string[] { localisedText2, "\n", localisedText3, "  ", localisedText }), localisedText2 + "\n" + localisedText, true);
		}

		private void MailCheckoutScreen(string nextHint, string exitHint)
		{
			string text = nextHint + "\n" + exitHint;
			if (this.mailCheckoutState == GorillaComputer.MailCheckoutState.SteamWarning)
			{
				this.mailContentLines.Add(GorillaComputer.GetLocalisedText("MAIL_STEAM_WARNING_TITLE", "STEAM-SPECIFIC DETAILS:", "Messages Screen"));
				this.mailContentLines.Add(string.Empty);
				GorillaComputer.WrapMailText(GorillaComputer.GetLocalisedText("MAIL_STEAM_WARNING", "-YOU NEED A CREDIT OR DEBIT CARD ON YOUR ACCOUNT (EVEN IF YOU USE STEAM WALLET).\n-UPDATE STEAMVR, NO MODS, & STEAM OVERLAY IS TURNED ON.\n-PLEASE USE PCVR STEAMVR (HORIZON LINK OR WIRED) TO BUY. NOT STEAMLINK ON META STORE!\n-NOT WORKING? CONTACT STEAM FOR PAYMENT SUPPORT.", "Messages Screen"), this.mailContentLines);
				string localisedText = GorillaComputer.GetLocalisedText("MAIL_CONTINUE_HINT", "OPTION 1: CONTINUE", "Messages Screen");
				string localisedText2 = GorillaComputer.GetLocalisedText("MAIL_PAGE_HINT", "UP/DOWN: PAGE", "Messages Screen");
				this.DrawMailScreen("BANAN@MAIL =", string.Concat(new string[] { nextHint, "\n", localisedText, "  ", localisedText2, "  ", exitHint }), string.Concat(new string[] { nextHint, "\n", localisedText, "  ", exitHint }), true);
				return;
			}
			string text2;
			if (this.mailCheckoutState == GorillaComputer.MailCheckoutState.InProgress)
			{
				text2 = GorillaComputer.GetLocalisedText("MAIL_CHECKOUT_IN_PROGRESS", "OPENING THE CHECKOUT...", "Messages Screen");
				text = exitHint;
			}
			else if (this.mailCheckoutState == GorillaComputer.MailCheckoutState.AlreadySubscribed)
			{
				text2 = GorillaComputer.GetLocalisedText("MAIL_CHECKOUT_ALREADY_SUBSCRIBED", "YOU'RE ALREADY IN THE FAN CLUB! THANKS FOR BEING A VERY IMPORTANT MONKE (V.I.M.)!", "Messages Screen");
			}
			else if (this.mailCheckoutState == GorillaComputer.MailCheckoutState.Busy)
			{
				text2 = GorillaComputer.GetLocalisedText("MAIL_CHECKOUT_BUSY", "ANOTHER PURCHASE IS ALREADY IN PROGRESS. FINISH IT, THEN TRY AGAIN.", "Messages Screen");
			}
			else if (this.mailCheckoutState == GorillaComputer.MailCheckoutState.Unavailable)
			{
				text2 = GorillaComputer.GetLocalisedText("MAIL_CHECKOUT_UNAVAILABLE", "THE FAN CLUB ISN'T AVAILABLE ON THIS PLATFORM. SORRY!", "Messages Screen");
			}
			else if (this.mailCheckoutResult == FanClubCheckout.Result.Success)
			{
				text2 = GorillaComputer.GetLocalisedText("MAIL_CHECKOUT_SUCCESS", "SUBSCRIPTION SUCCESSFUL! WELCOME TO THE FAN CLUB, YOU ARE NOW A VERY IMPORTANT MONKE (V.I.M.)!", "Messages Screen");
			}
			else if (this.mailCheckoutResult == FanClubCheckout.Result.Cancel)
			{
				text2 = GorillaComputer.GetLocalisedText("MAIL_CHECKOUT_CANCEL", "PURCHASE CANCELED! WE'LL BE HERE IF YOU CHANGE YOUR MIND!", "Messages Screen");
			}
			else
			{
				text2 = GorillaComputer.GetLocalisedText("MAIL_CHECKOUT_FAIL", "PURCHASE FAILED! WE'RE NOT SURE WHAT HAPPENED, BUT PLEASE CHECK YOUR INFORMATION, OR TRY AGAIN LATER. IF IT LOOKED LIKE THE PURCHASE SHOULD HAVE SUCCEEDED, TRY RESTARTING THE GAME.", "Messages Screen");
			}
			if (this.mailCheckoutState == GorillaComputer.MailCheckoutState.Done)
			{
				this.mailCheckoutResultSeen = true;
			}
			GorillaComputer.WrapMailText(text2, this.mailContentLines);
			this.DrawMailScreen("BANAN@MAIL =", text, text, true);
		}

		private void DrawMailScreen(string header, string hintWithPages, string hintOnePage, bool highlightFirstHintLine = true)
		{
			int num = this.GetMailContentRows(hintWithPages);
			this.mailPageCount = Mathf.Max(1, (this.mailContentLines.Count + num - 1) / num);
			if (this.mailPageCount == 1)
			{
				num = this.GetMailContentRows(hintOnePage);
			}
			this.mailPage = Mathf.Clamp(this.mailPage, 0, this.mailPageCount - 1);
			string text = header;
			if (this.mailPageCount > 1)
			{
				string text2 = GorillaComputer.GetLocalisedText("MAIL_PAGE_NUMBER", "PAGE", "Messages Screen") + string.Format(" {0}/{1}", this.mailPage + 1, this.mailPageCount);
				text = text + new string(' ', Mathf.Max(1, 44 - header.Length - text2.Length)) + text2;
			}
			this.mailScreen.Clear();
			GorillaComputer.AppendColored(this.mailScreen, text, GorillaComputer.OptionTextHighlightColor);
			int num2 = this.mailPage * num;
			for (int i = 0; i < num; i++)
			{
				this.mailScreen.Append('\n');
				int num3 = num2 + i;
				if (num3 < this.mailContentLines.Count)
				{
					this.mailScreen.Append(this.mailContentLines[num3]);
				}
			}
			this.mailScreen.Append('\n');
			for (int j = 0; j < this.mailHintLines.Count; j++)
			{
				this.mailScreen.Append('\n');
				this.mailScreen.Append((j == 0 && !highlightFirstHintLine) ? this.mailHintLines[j] : GorillaComputer.HighlightMailHintKeys(this.mailHintLines[j]));
			}
			this.screenText.Set(this.mailScreen.ToString());
		}

		private void AddMailBody(string body, string[] highlightPhrases)
		{
			if (highlightPhrases == null || highlightPhrases.Length == 0)
			{
				GorillaComputer.WrapMailText(body, this.mailContentLines);
				return;
			}
			foreach (string text in highlightPhrases)
			{
				if (!string.IsNullOrEmpty(text))
				{
					body = body.Replace(text, text.ToUpperInvariant().Replace(' ', '\u001f'), StringComparison.OrdinalIgnoreCase);
				}
			}
			int count = this.mailContentLines.Count;
			GorillaComputer.WrapMailText(body, this.mailContentLines);
			for (int j = count; j < this.mailContentLines.Count; j++)
			{
				string text2 = this.mailContentLines[j].Replace('\u001f', ' ');
				foreach (string text3 in highlightPhrases)
				{
					GorillaComputer.mailSinglePhrase[0] = text3;
					text2 = GorillaComputer.HighlightPhrase(text2, GorillaComputer.mailSinglePhrase);
				}
				this.mailContentLines[j] = text2;
			}
		}

		private static string HighlightMailHintKeys(string hintLine)
		{
			foreach (string[] array2 in GorillaComputer.mailHintKeyPhrases)
			{
				hintLine = GorillaComputer.HighlightPhrase(hintLine, array2);
			}
			return hintLine;
		}

		private int GetMailContentRows(string hint)
		{
			this.mailHintLines.Clear();
			GorillaComputer.WrapMailText(hint, this.mailHintLines);
			return Mathf.Max(1, 13 - this.mailHintLines.Count);
		}

		private static void WrapMailText(string text, List<string> lines)
		{
			StringBuilder stringBuilder = new StringBuilder(44);
			foreach (string text2 in text.Replace("\r", string.Empty).Split('\n', StringSplitOptions.None))
			{
				int num = 0;
				while (num < text2.Length && text2[num] == ' ')
				{
					num++;
				}
				stringBuilder.Clear();
				stringBuilder.Append(' ', Mathf.Min(num, 22));
				bool flag = false;
				foreach (string text3 in text2.Substring(num).Split(' ', StringSplitOptions.None))
				{
					if (text3.Length == 0)
					{
						if (flag && stringBuilder.Length < 44)
						{
							stringBuilder.Append(' ');
						}
					}
					else
					{
						string text4 = text3;
						while (text4.Length > 0)
						{
							int num2 = (flag ? 1 : 0);
							if (stringBuilder.Length + num2 + text4.Length <= 44)
							{
								if (flag)
								{
									stringBuilder.Append(' ');
								}
								stringBuilder.Append(text4);
								flag = true;
								text4 = string.Empty;
							}
							else if (flag)
							{
								lines.Add(stringBuilder.ToString());
								stringBuilder.Clear();
								flag = false;
							}
							else
							{
								int num3 = Mathf.Max(1, 44 - stringBuilder.Length);
								stringBuilder.Append(text4, 0, num3);
								text4 = text4.Substring(num3);
								lines.Add(stringBuilder.ToString());
								stringBuilder.Clear();
							}
						}
					}
				}
				lines.Add(stringBuilder.ToString());
			}
		}

		private void InitializeMicState()
		{
			this.pttType = PlayerPrefs.GetString("pttType", "OPEN MIC");
			if (this.pttType == "ALL CHAT")
			{
				this.pttType = "OPEN MIC";
				PlayerPrefs.SetString("pttType", this.pttType);
				PlayerPrefs.Save();
			}
		}

		private void ProcessMicState(GorillaKeyboardBindings buttonPressed)
		{
			switch (buttonPressed)
			{
			case GorillaKeyboardBindings.option1:
				this.pttType = "OPEN MIC";
				PlayerPrefs.SetString("pttType", this.pttType);
				PlayerPrefs.Save();
				return;
			case GorillaKeyboardBindings.option2:
				this.pttType = "PUSH TO TALK";
				PlayerPrefs.SetString("pttType", this.pttType);
				PlayerPrefs.Save();
				return;
			case GorillaKeyboardBindings.option3:
				this.pttType = "PUSH TO MUTE";
				PlayerPrefs.SetString("pttType", this.pttType);
				PlayerPrefs.Save();
				return;
			default:
				return;
			}
		}

		private void RefreshMicAvailability()
		{
			if (Time.realtimeSinceStartup < this.lastMicAvailabilityCheckTime + 1f)
			{
				return;
			}
			this.lastMicAvailabilityCheckTime = Time.realtimeSinceStartup;
			this.micDeviceFound = this.micPermissionGranted && Microphone.devices.Length != 0;
		}

		private static string GetMicInputTestUnavailableReason()
		{
			if (NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom)
			{
				return "NOT AVAILABLE. JOIN A ROOM TO TEST YOUR MIC.";
			}
			GTRecorder gtrecorder = NetworkSystem.Instance.LocalRecorder as GTRecorder;
			if (gtrecorder == null || !gtrecorder.IsRecording)
			{
				return "NOT AVAILABLE. MIC IS NOT RECORDING.";
			}
			return null;
		}

		private void MicScreen()
		{
			if (KIDManager.GetPermissionDataByFeature(EKIDFeatures.Voice_Chat).ManagedBy == Permission.ManagedByEnum.PROHIBITED)
			{
				this.MicScreen_KIdProhibited();
				return;
			}
			this.RefreshMicAvailability();
			bool flag = false;
			string text = "";
			if (!this.micDeviceFound)
			{
				flag = true;
				text = "NO MICROPHONE DETECTED";
			}
			if (flag)
			{
				string localisedText = GorillaComputer.GetLocalisedText("MIC_SCREEN_MIC_DISABLED", "MIC DISABLED: ", "Mic Screen");
				this.screenText.Set(localisedText.TrailingSpace() + text);
				return;
			}
			string text2 = "PRESS OPTION 1 = ALL CHAT.\nPRESS OPTION 2 = PUSH TO TALK.\nPRESS OPTION 3 = PUSH TO MUTE.";
			string text3 = GorillaComputer.GetLocalisedText("MIC_SCREEN_OPTIONS", text2, "Mic Screen");
			string text4;
			GorillaComputer.TryColorSentences(text3, out text4, new Color[]
			{
				GorillaComputer.MicAllChatColor,
				GorillaComputer.MicPushToTalkColor,
				GorillaComputer.MicPushToMuteColor
			});
			this.screenText.Set(text4);
			text2 = "\n\nCURRENT MIC SETTING:";
			text3 = GorillaComputer.GetLocalisedText("MIC_SCREEN_CURRENT", text2, "Mic Screen");
			this.screenText.Append(text3.TrailingSpace());
			string text5 = "";
			string text6 = this.pttType;
			if (!(text6 == "PUSH TO MUTE"))
			{
				if (!(text6 == "PUSH TO TALK"))
				{
					if (!(text6 == "OPEN MIC"))
					{
						if (text6 == "ALL CHAT")
						{
							text5 = "OPEN_MIC";
						}
					}
					else
					{
						text5 = "OPEN_MIC";
					}
				}
				else
				{
					text5 = "PUSH_TO_TALK_MIC";
				}
			}
			else
			{
				text5 = "PUSH_TO_MUTE_MIC";
			}
			text3 = GorillaComputer.GetLocalisedText(text5, this.pttType, "Mic Screen");
			this.screenText.Append(text3);
			if (this.pttType == "PUSH TO MUTE")
			{
				text2 = "- MIC IS OPEN.\n- HOLD ANY FACE BUTTON TO MUTE.";
				text3 = GorillaComputer.GetLocalisedText("MIC_SCREEN_PUSH_TO_MUTE_TOOLTIP", text2, "Mic Screen");
				this.screenText.Append("\n" + text3.Trim() + "\n\n");
			}
			else if (this.pttType == "PUSH TO TALK")
			{
				text2 = "- MIC IS MUTED.\n- HOLD ANY FACE BUTTON TO TALK.";
				text3 = GorillaComputer.GetLocalisedText("MIC_SCREEN_PUSH_TO_TALK_TOOLTIP", text2, "Mic Screen");
				this.screenText.Append("\n" + text3.Trim() + "\n\n");
			}
			else
			{
				this.screenText.Append("\n\n\n");
			}
			string micInputTestUnavailableReason = GorillaComputer.GetMicInputTestUnavailableReason();
			if (micInputTestUnavailableReason != null)
			{
				this.micInputTestTimer = 0f;
				this.lastMicInputTestTime = Time.realtimeSinceStartup;
				text2 = "INPUT TEST: ";
				text3 = GorillaComputer.GetLocalisedText("MIC_SCREEN_INPUT_TEST_LABEL", text2, "Mic Screen");
				this.screenText.Append(text3.TrimStart('\n'));
				this.screenText.Append(micInputTestUnavailableReason);
				return;
			}
			if (this.speakerLoudness == null)
			{
				this.speakerLoudness = GorillaTagger.Instance.offlineVRRig.GetComponent<GorillaSpeakerLoudness>();
			}
			if (this.speakerLoudness != null)
			{
				float realtimeSinceStartup = Time.realtimeSinceStartup;
				float num = Mathf.Min(realtimeSinceStartup - this.lastMicInputTestTime, 1f);
				this.lastMicInputTestTime = realtimeSinceStartup;
				float num2 = Mathf.Sqrt(this.speakerLoudness.LoudnessNormalized);
				if (num2 <= 0.01f)
				{
					this.micInputTestTimer += num;
				}
				else
				{
					this.micInputTestTimer = 0f;
				}
				if (this.pttType != "OPEN MIC")
				{
					bool flag2 = ControllerInputPoller.PrimaryButtonPress(XRNode.RightHand);
					bool flag3 = ControllerInputPoller.SecondaryButtonPress(XRNode.RightHand);
					bool flag4 = ControllerInputPoller.PrimaryButtonPress(XRNode.LeftHand);
					bool flag5 = ControllerInputPoller.SecondaryButtonPress(XRNode.LeftHand);
					bool flag6 = flag2 || flag3 || flag4 || flag5;
					if (flag6 && this.pttType == "PUSH TO MUTE")
					{
						text2 = "INPUT TEST: ";
						text3 = GorillaComputer.GetLocalisedText("MIC_SCREEN_INPUT_TEST_LABEL", text2, "Mic Screen");
						this.screenText.Append(text3.TrimStart('\n'));
						return;
					}
					if (!flag6 && this.pttType == "PUSH TO TALK")
					{
						text2 = "INPUT TEST: ";
						text3 = GorillaComputer.GetLocalisedText("MIC_SCREEN_INPUT_TEST_LABEL", text2, "Mic Screen");
						this.screenText.Append(text3.TrimStart('\n'));
						return;
					}
				}
				if (this.micInputTestTimer >= this.micInputTestTimerThreshold)
				{
					text2 = "NO MIC INPUT DETECTED. CHECK MIC SETTINGS IN THE OPERATING SYSTEM.";
					text3 = GorillaComputer.GetLocalisedText("MIC_SCREEN_INPUT_TEST_NO_MIC", text2, "Mic Screen");
					this.screenText.Append(text3);
					return;
				}
				text2 = "INPUT TEST: ";
				text3 = GorillaComputer.GetLocalisedText("MIC_SCREEN_INPUT_TEST_LABEL", text2, "Mic Screen");
				this.screenText.Append(text3.TrimStart('\n'));
				for (int i = 0; i < Mathf.FloorToInt(num2 * 50f); i++)
				{
					this.screenText.Append("|");
				}
			}
		}

		private void InitializeNameState()
		{
			int @int = PlayerPrefs.GetInt("nameTagsOn", -1);
			Permission permissionDataByFeature = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Custom_Nametags);
			switch (permissionDataByFeature.ManagedBy)
			{
			case Permission.ManagedByEnum.PLAYER:
				if (@int == -1)
				{
					this.NametagsEnabled = permissionDataByFeature.Enabled;
				}
				else
				{
					this.NametagsEnabled = @int > 0;
				}
				break;
			case Permission.ManagedByEnum.GUARDIAN:
				this.NametagsEnabled = permissionDataByFeature.Enabled && @int > 0;
				break;
			case Permission.ManagedByEnum.PROHIBITED:
				this.NametagsEnabled = false;
				break;
			}
			this.savedName = PlayerPrefs.GetString("playerName", "gorilla");
			NetworkSystem.Instance.SetMyNickName(this.savedName);
			this.currentName = this.savedName;
			VRRigCache.Instance.localRig.Rig.UpdateName();
			this.exactOneWeek = this.exactOneWeekFile.text.Split('\n', StringSplitOptions.None);
			this.anywhereOneWeek = this.anywhereOneWeekFile.text.Split('\n', StringSplitOptions.None);
			this.anywhereTwoWeek = this.anywhereTwoWeekFile.text.Split('\n', StringSplitOptions.None);
			for (int i = 0; i < this.exactOneWeek.Length; i++)
			{
				this.exactOneWeek[i] = this.exactOneWeek[i].ToLower().TrimEnd(new char[] { '\r', '\n' });
			}
			for (int j = 0; j < this.anywhereOneWeek.Length; j++)
			{
				this.anywhereOneWeek[j] = this.anywhereOneWeek[j].ToLower().TrimEnd(new char[] { '\r', '\n' });
			}
			for (int k = 0; k < this.anywhereTwoWeek.Length; k++)
			{
				this.anywhereTwoWeek[k] = this.anywhereTwoWeek[k].ToLower().TrimEnd(new char[] { '\r', '\n' });
			}
		}

		private void SwitchToWarningState()
		{
			this.warningConfirmationInputString = string.Empty;
			this.SwitchState(GorillaComputer.ComputerState.NameWarning, false);
		}

		public void ProcessNameState(GorillaKeyboardBindings buttonPressed)
		{
			if (KIDManager.HasPermissionToUseFeature(EKIDFeatures.Custom_Nametags))
			{
				switch (buttonPressed)
				{
				case GorillaKeyboardBindings.delete:
					if (this.currentName.Length > 0 && this.NametagsEnabled)
					{
						this.currentName = this.currentName.Substring(0, this.currentName.Length - 1);
						return;
					}
					break;
				case GorillaKeyboardBindings.enter:
					if (this.currentName != this.savedName && this.currentName != "" && this.NametagsEnabled)
					{
						this.CheckAutoBanListForPlayerName(this.currentName);
						return;
					}
					break;
				case GorillaKeyboardBindings.option1:
					this.UpdateNametagSetting(!this.NametagsEnabled, true);
					return;
				default:
				{
					string text;
					if (this.NametagsEnabled && this.currentName.Length < 12 && buttonPressed.TryGetTypedText(out text))
					{
						this.currentName += text;
					}
					break;
				}
				}
			}
		}

		private void ProcessNameWarningState(GorillaKeyboardBindings buttonPressed)
		{
			if (this.warningConfirmationInputString.ToLower() == "yes")
			{
				this.PopState();
				return;
			}
			string text;
			if (buttonPressed == GorillaKeyboardBindings.delete)
			{
				if (this.warningConfirmationInputString.Length > 0)
				{
					this.warningConfirmationInputString = this.warningConfirmationInputString.Substring(0, this.warningConfirmationInputString.Length - 1);
					return;
				}
			}
			else if (this.warningConfirmationInputString.Length < 3 && buttonPressed.TryGetTypedText(out text))
			{
				this.warningConfirmationInputString += text;
			}
		}

		private void NameWarningScreen()
		{
			string text = "<color=red>WARNING: PLEASE CHOOSE A BETTER NAME\n\nENTERING ANOTHER BAD NAME WILL RESULT IN A BAN</color>";
			string text2 = GorillaComputer.GetLocalisedText("WARNING_SCREEN", text, "Name Warning Screen");
			this.screenText.Set(text2);
			if (this.warningConfirmationInputString.ToLower() == "yes")
			{
				text = "\n\nPRESS ANY KEY TO CONTINUE";
				text2 = GorillaComputer.GetLocalisedText("WARNING_SCREEN_CONFIRMATION", text, "Name Warning Screen");
				this.screenText.Append(text2);
				return;
			}
			text = "\n\nTYPE 'YES' TO CONFIRM:";
			text2 = GorillaComputer.GetLocalisedText("WARNING_SCREEN_TYPE_YES", text, "Name Warning Screen");
			this.screenText.Append(text2.TrailingSpace());
			this.screenText.Append(this.warningConfirmationInputString);
		}

		private void NameScreen()
		{
			Permission permissionDataByFeature = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Custom_Nametags);
			if (KIDManager.HasPermissionToUseFeature(EKIDFeatures.Custom_Nametags))
			{
				string text = "PRESS ENTER TO CHANGE YOUR NAME TO THE ENTERED NEW NAME.\n\n";
				string text2 = GorillaComputer.GetLocalisedText("NAME_SCREEN", text, "Name Screen");
				this.screenText.Set(text2);
				text = "CURRENT NAME: ";
				text2 = GorillaComputer.GetLocalisedText("CURRENT_NAME", text, "Name Screen");
				this.screenText.Append(text2.TrailingSpace());
				this.screenText.Append(this.savedName);
				if (this.NametagsEnabled)
				{
					text = "NEW NAME: ";
					text2 = GorillaComputer.GetLocalisedText("NEW_NAME", text, "Name Screen");
					this.screenText.Append(text2.TrailingSpace());
					this.screenText.Append(this.currentName);
					if (this.nameCheckRateLimited)
					{
						this.NameCheckRateLimitedMessage();
					}
				}
				text = "PRESS OPTION 1 TO TOGGLE NAMETAGS.\nCURRENTLY NAMETAGS ARE: ";
				text2 = GorillaComputer.GetLocalisedText("NAME_SCREEN_TOGGLE_NAMETAGS", text, "Name Screen");
				string text3 = (this.NametagsEnabled ? "ON_KEY" : "OFF_KEY");
				string text4;
				GorillaComputer.TryColorOptionNumbers(text2, out text4, new ValueTuple<int, Color>[]
				{
					new ValueTuple<int, Color>(1, GorillaComputer.NameNametagsColor)
				});
				this.screenText.Append(text4.TrailingSpace());
				text = (this.NametagsEnabled ? "ON" : "OFF");
				text2 = GorillaComputer.GetLocalisedText(text3, text, "Name Screen");
				this.screenText.Append(text2);
				return;
			}
			if (permissionDataByFeature.ManagedBy == Permission.ManagedByEnum.PROHIBITED)
			{
				this.NameScreen_KIdProhibited();
				return;
			}
			this.NameScreen_Permission();
		}

		private void InitializeQueueState()
		{
			this.currentQueue = PlayerPrefs.GetString("currentQueue", "DEFAULT");
			this.allowedInCompetitive = PlayerPrefs.GetInt("allowedInCompetitive", 0) == 1;
			if (!this.allowedInCompetitive && this.currentQueue == "COMPETITIVE")
			{
				PlayerPrefs.SetString("currentQueue", "DEFAULT");
				PlayerPrefs.Save();
				this.currentQueue = "DEFAULT";
			}
		}

		private void ProcessQueueState(GorillaKeyboardBindings buttonPressed)
		{
			if (this.limitOnlineScreens)
			{
				return;
			}
			switch (buttonPressed)
			{
			case GorillaKeyboardBindings.option1:
				this.JoinQueue("DEFAULT", false);
				return;
			case GorillaKeyboardBindings.option2:
				this.JoinQueue("MINIGAMES", false);
				return;
			case GorillaKeyboardBindings.option3:
				if (this.allowedInCompetitive)
				{
					this.JoinQueue("COMPETITIVE", false);
				}
				return;
			default:
				return;
			}
		}

		private void JoinQueue(string queueName, bool isTroopQueue = false)
		{
			this.currentQueue = queueName;
			this.troopQueueActive = isTroopQueue;
			this.currentTroopPopulation = -1;
			PlayerPrefs.SetString("currentQueue", this.currentQueue);
			PlayerPrefs.SetInt("troopQueueActive", this.troopQueueActive ? 1 : 0);
			PlayerPrefs.Save();
		}

		private void QueueScreen()
		{
			if (this.limitOnlineScreens)
			{
				this.LimitedOnlineFunctionalityScreen();
				return;
			}
			string text = "THIS OPTION AFFECTS WHO YOU PLAY WITH. DEFAULT IS FOR ANYONE TO PLAY NORMALLY. MINIGAMES IS FOR PEOPLE LOOKING TO PLAY WITH THEIR OWN MADE UP RULES.";
			string text2 = GorillaComputer.GetLocalisedText("QUEUE_SCREEN", text, "Queue Screen");
			this.screenText.Set(text2.TrailingSpace());
			if (this.allowedInCompetitive)
			{
				text = "COMPETITIVE IS FOR PLAYERS WHO WANT TO PLAY THE GAME AND TRY AS HARD AS THEY CAN.";
				text2 = GorillaComputer.GetLocalisedText("COMPETITIVE_DESC", text, "Queue Screen");
				this.screenText.Append(text2.TrailingSpace());
				text = "PRESS OPTION 1 FOR DEFAULT, OPTION 2 FOR MINIGAMES, OR OPTION 3 FOR COMPETITIVE.";
				text2 = GorillaComputer.GetLocalisedText("QUEUE_SCREEN_ALL_QUEUES", text, "Queue Screen");
				string text3;
				GorillaComputer.TryColorOptionNumbers(text2, out text3, new ValueTuple<int, Color>[]
				{
					new ValueTuple<int, Color>(1, GorillaComputer.QueueDefaultColor),
					new ValueTuple<int, Color>(2, GorillaComputer.QueueMinigamesColor),
					new ValueTuple<int, Color>(3, GorillaComputer.QueueCompetitiveColor)
				});
				this.screenText.Append(text3);
			}
			else
			{
				text = "BEAT THE OBSTACLE COURSE IN CITY TO ALLOW COMPETITIVE PLAY.";
				text2 = GorillaComputer.GetLocalisedText("BEAT_OBSTACLE_COURSE", text, "Queue Screen");
				this.screenText.Append(text2.TrailingSpace());
				text = "PRESS OPTION 1 FOR DEFAULT, OR OPTION 2 FOR MINIGAMES.";
				text2 = GorillaComputer.GetLocalisedText("QUEUE_SCREEN_DEFAULT_QUEUES", text, "Queue Screen");
				string text4;
				GorillaComputer.TryColorOptionNumbers(text2, out text4, new ValueTuple<int, Color>[]
				{
					new ValueTuple<int, Color>(1, GorillaComputer.QueueDefaultColor),
					new ValueTuple<int, Color>(2, GorillaComputer.QueueMinigamesColor)
				});
				this.screenText.Append(text4);
			}
			text = "\n\nCURRENT QUEUE:";
			text2 = GorillaComputer.GetLocalisedText("CURRENT_QUEUE", text, "Queue Screen");
			this.screenText.Append(text2.TrailingSpace());
			string text5 = this.currentQueue;
			string text6;
			if (!(text5 == "DEFAULT"))
			{
				if (text5 == "COMPETITIVE")
				{
					text6 = "COMPETITIVE_QUEUE";
					goto IL_01C9;
				}
				if (text5 == "MINIGAMES")
				{
					text6 = "MINIGAMES_QUEUE";
					goto IL_01C9;
				}
			}
			text6 = "DEFAULT_QUEUE";
			IL_01C9:
			text = this.currentQueue;
			text2 = GorillaComputer.GetLocalisedText(text6, text, "Queue Screen");
			this.screenText.Append(text2);
		}

		private void InitializeRedeemState()
		{
			this.RedemptionStatus = GorillaComputer.RedemptionResult.Empty;
		}

		private void ProcessRedemptionState(GorillaKeyboardBindings buttonPressed)
		{
			if (this.RedemptionStatus == GorillaComputer.RedemptionResult.Checking)
			{
				return;
			}
			if (buttonPressed != GorillaKeyboardBindings.delete)
			{
				string text;
				if (buttonPressed == GorillaKeyboardBindings.enter)
				{
					if (this.redemptionCode != "")
					{
						if (this.redemptionCode.Length < 8)
						{
							this.RedemptionStatus = GorillaComputer.RedemptionResult.Invalid;
							return;
						}
						CodeRedemption.Instance.HandleCodeRedemption(this.redemptionCode);
						this.RedemptionStatus = GorillaComputer.RedemptionResult.Checking;
						return;
					}
					else if (this.RedemptionStatus != GorillaComputer.RedemptionResult.Success)
					{
						this.RedemptionStatus = GorillaComputer.RedemptionResult.Empty;
						return;
					}
				}
				else if (this.redemptionCode.Length < 8 && buttonPressed.TryGetTypedText(out text))
				{
					this.redemptionCode += text;
				}
			}
			else if (this.redemptionCode.Length > 0)
			{
				this.redemptionCode = this.redemptionCode.Substring(0, this.redemptionCode.Length - 1);
				return;
			}
		}

		private void RedemptionScreen()
		{
			string text = "TYPE REDEMPTION CODE AND PRESS ENTER";
			string text2 = GorillaComputer.GetLocalisedText("REDEMPTION_INTRO", text, "Redemption Screen");
			this.screenText.Set(text2);
			text = "\n\nCODE: " + this.redemptionCode;
			text2 = GorillaComputer.GetLocalisedText("REDEMPTION_CODE_LABEL", text, "Redemption Screen");
			this.screenText.Append(text2.TrailingSpace());
			this.screenText.Append(this.redemptionCode);
			switch (this.RedemptionStatus)
			{
			case GorillaComputer.RedemptionResult.Empty:
				break;
			case GorillaComputer.RedemptionResult.Invalid:
				text = "\n\nINVALID CODE";
				text2 = GorillaComputer.GetLocalisedText("REDEMPTION_CODE_INVALID", text, "Redemption Screen");
				this.screenText.Append(text2);
				return;
			case GorillaComputer.RedemptionResult.Checking:
				text = "\n\nVALIDATING...";
				text2 = GorillaComputer.GetLocalisedText("REDEMPTION_CODE_VALIDATING", text, "Redemption Screen");
				this.screenText.Append(text2);
				return;
			case GorillaComputer.RedemptionResult.AlreadyUsed:
				text = "\n\nCODE ALREADY CLAIMED";
				text2 = GorillaComputer.GetLocalisedText("REDEMPTION_CODE_ALREADY_USED", text, "Redemption Screen");
				this.screenText.Append(text2);
				return;
			case GorillaComputer.RedemptionResult.TooEarly:
				text = "CODE IS NOT REDEEMABLE UNTIL";
				text2 = GorillaComputer.GetLocalisedText("REDEMPTION_CODE_TOO_EARLY", text, "Redemption Screen");
				this.screenText.Append((this.RedemptionRestrictionTime != null) ? ("\n\n" + text2 + "\n" + this.RedemptionRestrictionTime.Value.ToLocalTime().ToString("f").ToUpper()) : ("\n\n" + text2 + "\n[MISSING]"));
				return;
			case GorillaComputer.RedemptionResult.TooLate:
				text = "CODE EXPIRED";
				text2 = GorillaComputer.GetLocalisedText("REDEMPTION_CODE_TOO_LATE", text, "Redemption Screen");
				this.screenText.Append((this.RedemptionRestrictionTime != null) ? ("\n\n" + text2 + "\n" + this.RedemptionRestrictionTime.Value.ToLocalTime().ToString("f").ToUpper()) : ("\n\n" + text2 + "\n[MISSING]"));
				return;
			case GorillaComputer.RedemptionResult.AlreadyGranted:
				text = "ITEM ALREADY GRANTED";
				text2 = GorillaComputer.GetLocalisedText("REDEMPTION_CODE_ALREADY_GRANTED", text, "Redemption Screen");
				this.screenText.Append("\n\n" + text2);
				return;
			case GorillaComputer.RedemptionResult.Success:
				text = "\n\nSUCCESSFULLY CLAIMED!";
				text2 = GorillaComputer.GetLocalisedText("REDEMPTION_CODE_SUCCESS", text, "Redemption Screen");
				this.screenText.Append(text2);
				break;
			default:
				return;
			}
		}

		private bool IsRoomLimitedInRanked
		{
			get
			{
				return this.limitOnlineScreens;
			}
		}

		private void InitializeRoomState()
		{
		}

		private void ProcessRoomState(GorillaKeyboardBindings buttonPressed)
		{
			if (this.TryEnterSnakeSecretCode(buttonPressed))
			{
				return;
			}
			if (this.IsRoomLimitedInRanked)
			{
				return;
			}
			bool flag = KIDManager.HasPermissionToUseFeature(EKIDFeatures.Groups) && KIDManager.HasPermissionToUseFeature(EKIDFeatures.Multiplayer);
			switch (buttonPressed)
			{
			case GorillaKeyboardBindings.delete:
				if (flag && ((this.playerInVirtualStump && this.roomToJoin.Length > this.VStumpRoomFullPrepend.Length) || (!this.playerInVirtualStump && this.roomToJoin.Length > 0)))
				{
					this.roomToJoin = this.roomToJoin.Substring(0, this.roomToJoin.Length - 1);
					return;
				}
				break;
			case GorillaKeyboardBindings.enter:
				if (flag && ((!this.playerInVirtualStump && this.roomToJoin != "") || (this.playerInVirtualStump && this.roomToJoin.Length > this.VStumpRoomFullPrepend.Length)))
				{
					this.CheckAutoBanListForRoomName(this.roomToJoin);
					return;
				}
				break;
			case GorillaKeyboardBindings.option1:
				if (!FriendshipGroupDetection.Instance.IsInParty)
				{
					NetworkSystem.Instance.ReturnToSinglePlayer();
					return;
				}
				if (FriendshipGroupDetection.Instance.IsPartyWithinCollider(this.friendJoinCollider, false))
				{
					this.OnGroupJoinButtonPress(0, this.friendJoinCollider);
					return;
				}
				FriendshipGroupDetection.Instance.LeaveParty();
				this.DisconnectAfterDelay(1f);
				return;
			case GorillaKeyboardBindings.option2:
				this.RequestUpdatedPermissions();
				return;
			case GorillaKeyboardBindings.option3:
				break;
			default:
			{
				string text;
				if (flag && this.roomToJoin.Length < 10 && buttonPressed.TryGetTypedText(out text))
				{
					this.roomToJoin += text;
				}
				break;
			}
			}
		}

		private async void DisconnectAfterDelay(float seconds)
		{
			await Task.Delay((int)(1000f * seconds));
			await NetworkSystem.Instance.ReturnToSinglePlayer();
		}

		private void RoomScreen()
		{
			if (this.IsRoomLimitedInRanked)
			{
				this.LimitedOnlineFunctionalityScreen();
				return;
			}
			Permission permissionDataByFeature = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Groups);
			Permission permissionDataByFeature2 = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Multiplayer);
			bool item = KIDManager.CheckFeatureOptIn(EKIDFeatures.Multiplayer, null).Item2;
			bool flag = KIDManager.HasPermissionToUseFeature(EKIDFeatures.Groups) && KIDManager.HasPermissionToUseFeature(EKIDFeatures.Multiplayer) && item;
			this.screenText.Set("");
			string text;
			string text2;
			if (flag)
			{
				text = "PRESS ENTER TO JOIN OR CREATE A CUSTOM ROOM WITH THE ENTERED CODE.";
				text2 = GorillaComputer.GetLocalisedText("ROOM_INTRO", text, "Room Screen");
				this.screenText.Append(text2.TrailingSpace());
			}
			text = "PRESS OPTION 1 TO DISCONNECT FROM THE CURRENT ROOM.";
			text2 = GorillaComputer.GetLocalisedText("ROOM_OPTION", text, "Room Screen");
			string text3;
			GorillaComputer.TryColorOptionNumbers(text2, out text3, new ValueTuple<int, Color>[]
			{
				new ValueTuple<int, Color>(1, GorillaComputer.RoomDisconnectColor)
			});
			this.screenText.Append(text3.TrailingSpace());
			if (FriendshipGroupDetection.Instance.IsInParty)
			{
				if (FriendshipGroupDetection.Instance.IsPartyWithinCollider(this.friendJoinCollider, false))
				{
					text = "\nYOUR GROUP WILL TRAVEL WITH YOU.";
					text2 = GorillaComputer.GetLocalisedText("ROOM_GROUP_TRAVEL", text, "Room Screen");
					this.screenText.Append(text2.TrailingSpace());
				}
				else
				{
					text = "\n<color=red>YOU WILL LEAVE YOUR PARTY UNLESS YOU GATHER THEM HERE FIRST!</color> ";
					text2 = GorillaComputer.GetLocalisedText("ROOM_PARTY_WARNING", text, "Room Screen");
					this.screenText.Append(text2);
				}
			}
			text = "\n\nCURRENT ROOM:";
			text2 = GorillaComputer.GetLocalisedText("ROOM_TEXT_CURRENT_ROOM", text, "Room Screen");
			this.screenText.Append(text2.TrailingSpace());
			if (NetworkSystem.Instance.InRoom)
			{
				this.screenText.Append(this.GetVStumpRoomDisplayName(NetworkSystem.Instance.RoomName).TrailingSpace());
				if (NetworkSystem.Instance.SessionIsPrivate)
				{
					GorillaGameManager activeGameMode = GameMode.ActiveGameMode;
					string text4 = ((activeGameMode != null) ? activeGameMode.GameModeNameRoomLabel() : null);
					if (!string.IsNullOrEmpty(text4))
					{
						this.screenText.Append(text4 ?? "");
					}
				}
				text = "\n\nPLAYERS IN ROOM:";
				text2 = GorillaComputer.GetLocalisedText("PLAYERS_IN_ROOM", text, "Room Screen");
				this.screenText.Append(text2.TrailingSpace());
				this.screenText.Append(NetworkSystem.Instance.RoomPlayerCount.ToString());
			}
			else
			{
				text = "-NOT IN ROOM-";
				text2 = GorillaComputer.GetLocalisedText("NOT_IN_ROOM", text, "Room Screen");
				this.screenText.Append(text2);
				text = "\n\nPLAYERS ONLINE:";
				text2 = GorillaComputer.GetLocalisedText("PLAYERS_ONLINE", text, "Room Screen");
				this.screenText.Append(text2.TrailingSpace());
				this.screenText.Append(HowManyMonke.ThisMany.ToString());
			}
			if (flag)
			{
				text = "\n\nROOM TO JOIN:";
				text2 = GorillaComputer.GetLocalisedText("ROOM_TO_JOIN", text, "Room Screen");
				this.screenText.Append(text2.TrailingSpace());
				this.screenText.Append(this.GetVStumpRoomDisplayName(this.roomToJoin));
				if (this.nameCheckRateLimited)
				{
					this.NameCheckRateLimitedMessage();
					return;
				}
				if (this.roomFull)
				{
					text = "\n\nROOM FULL. JOIN ROOM FAILED.";
					text2 = GorillaComputer.GetLocalisedText("ROOM_FULL", text, "Room Screen");
					this.screenText.Append(text2);
					return;
				}
				if (this.roomNotAllowed)
				{
					text = "\n\nCANNOT JOIN ROOM TYPE FROM HERE.";
					text2 = GorillaComputer.GetLocalisedText("ROOM_JOIN_NOT_ALLOWED", text, "Room Screen");
					this.screenText.Append(text2);
					return;
				}
			}
			else
			{
				if (permissionDataByFeature.ManagedBy == Permission.ManagedByEnum.PROHIBITED || permissionDataByFeature2.ManagedBy == Permission.ManagedByEnum.PROHIBITED)
				{
					this.RoomScreen_KIdProhibited();
					return;
				}
				this.RoomScreen_Permission();
			}
		}

		private int SnakeDifficulty
		{
			get
			{
				if (!this._snakeHardMode)
				{
					return 0;
				}
				return 1;
			}
		}

		private void UpdateSnakeLayout()
		{
			float num = 1f;
			float num2 = 0.75f;
			TMP_FontAsset tmp_FontAsset = this.monospaceScreenFont;
			if (tmp_FontAsset != null && tmp_FontAsset.faceInfo.pointSize > 0f)
			{
				num = tmp_FontAsset.faceInfo.lineHeight / tmp_FontAsset.faceInfo.pointSize;
				TMP_Character tmp_Character;
				if (tmp_FontAsset.characterLookupTable != null && tmp_FontAsset.characterLookupTable.TryGetValue(35U, out tmp_Character) && tmp_Character.glyph != null)
				{
					num2 = tmp_Character.glyph.metrics.horizontalAdvance / tmp_FontAsset.faceInfo.pointSize;
				}
			}
			float num3 = this.SnakeScreenLineSpacing / 100f;
			float num4 = num + num3;
			float num5 = num * (float)this.SnakeLineHeightPercent / 100f + num3;
			int num6 = Mathf.FloorToInt(15f * num4 / Mathf.Max(0.01f, num5) + 0.001f);
			this._snakeRows = Mathf.Max(5, num6 - 2);
			this._snakeVerticalStepScale = Mathf.Max(0.1f, num5 / Mathf.Max(0.01f, num2));
			if (this._snakeGrid == null || this._snakeGrid.GetLength(0) != this._snakeRows)
			{
				this._snakeGrid = new char[this._snakeRows, 42];
			}
		}

		private float GetSnakeStepTime(Vector2Int direction)
		{
			if (direction.y == 0)
			{
				return this._snakeStepTime;
			}
			return this._snakeStepTime * this._snakeVerticalStepScale;
		}

		private bool TryEnterSnakeSecretCode(GorillaKeyboardBindings buttonPressed)
		{
			if (buttonPressed != GorillaComputer.SnakeSecretCode[this._snakeSecretCodeProgress])
			{
				this._snakeSecretCodeProgress = ((buttonPressed == GorillaComputer.SnakeSecretCode[0]) ? 1 : 0);
				return false;
			}
			this._snakeSecretCodeProgress++;
			if (this._snakeSecretCodeProgress < GorillaComputer.SnakeSecretCode.Length)
			{
				return false;
			}
			this._snakeSecretCodeProgress = 0;
			this.SwitchState(GorillaComputer.ComputerState.Snake, true);
			this.ShowSnakeTitle();
			this.PlaySnakeSound(this.SnakeOpenClip);
			return true;
		}

		private void ResetSnakeSecretCode()
		{
			this._snakeSecretCodeProgress = 0;
		}

		private void EndSnakeGame(bool crashed, bool won = false)
		{
			this._snakeGameState = GorillaComputer.SnakeGameState.GameOver;
			this._snakeGameOverTime = Time.time;
			this._snakeGameDuration = Time.time - this._snakeGameStartTime;
			this._snakeCrashed = crashed;
			this._snakeWon = won;
			int snakeDifficulty = this.SnakeDifficulty;
			this.LoadSnakeBestScores();
			this._snakeLastScores[snakeDifficulty] = this._snakeScore;
			this._snakeNewBestScore = this._snakeScore > this._snakeBestScores[snakeDifficulty];
			if (this._snakeNewBestScore)
			{
				this._snakeBestScores[snakeDifficulty] = this._snakeScore;
				PlayerPrefs.SetInt(GorillaComputer.SnakeBestScorePrefs[snakeDifficulty], this._snakeScore);
				PlayerPrefs.Save();
			}
			this.PlaySnakeGameOverSounds(crashed);
		}

		private void PlaySnakeSound(AudioClip clip)
		{
			if (clip == null)
			{
				return;
			}
			if (this._snakeAudioSource == null)
			{
				this._snakeAudioSource = base.gameObject.AddComponent<AudioSource>();
				this._snakeAudioSource.playOnAwake = false;
				this._snakeAudioSource.spatialBlend = 0f;
			}
			this._snakeAudioSource.GTPlayOneShot(clip, this.SnakeSoundVolume);
		}

		private void PlaySnakeGameOverSounds(bool crashed)
		{
			this.StopSnakeGameOverSound();
			AudioClip audioClip = ((this._snakeNewBestScore || this._snakeWon) ? this.SnakeNewBestClip : this.SnakeGameOverClip);
			if (!crashed || this.SnakeCrashClip == null)
			{
				this.PlaySnakeSound(audioClip);
				return;
			}
			this.PlaySnakeSound(this.SnakeCrashClip);
			this._snakeGameOverSoundRoutine = base.StartCoroutine(this.PlaySnakeSoundAfter(audioClip, this.SnakeCrashClip.length));
		}

		private IEnumerator PlaySnakeSoundAfter(AudioClip clip, float delay)
		{
			yield return new WaitForSeconds(delay);
			this._snakeGameOverSoundRoutine = null;
			if (this.currentState == GorillaComputer.ComputerState.Snake && this._snakeGameState == GorillaComputer.SnakeGameState.GameOver)
			{
				this.PlaySnakeSound(clip);
			}
			yield break;
		}

		private void StopSnakeGameOverSound()
		{
			if (this._snakeGameOverSoundRoutine != null)
			{
				base.StopCoroutine(this._snakeGameOverSoundRoutine);
				this._snakeGameOverSoundRoutine = null;
			}
		}

		private void LoadSnakeBestScores()
		{
			for (int i = 0; i < this._snakeBestScores.Length; i++)
			{
				if (this._snakeBestScores[i] < 0)
				{
					this._snakeBestScores[i] = Mathf.Max(0, PlayerPrefs.GetInt(GorillaComputer.SnakeBestScorePrefs[i], 0));
				}
			}
		}

		private void ShowSnakeTitle()
		{
			this.StopSnakeGameOverSound();
			this.LoadSnakeBestScores();
			this.UpdateSnakeLayout();
			this._snakeBody.Clear();
			this._snakeWalls.Clear();
			this._snakeDirection = Vector2Int.zero;
			this._snakeLastStepDirection = Vector2Int.zero;
			this._snakeScore = 0;
			this._snakeNewBestScore = false;
			this._snakeGameState = GorillaComputer.SnakeGameState.Title;
		}

		private void ResetSnakeGame(bool hardMode)
		{
			this.StopSnakeGameOverSound();
			this._snakeHardMode = hardMode;
			this.LoadSnakeBestScores();
			this.UpdateSnakeLayout();
			this._snakeBody.Clear();
			this._snakeBody.Add(new Vector2Int(21, this._snakeRows / 2));
			this._snakeWalls.Clear();
			this._snakeDirection = Vector2Int.zero;
			this._snakeLastStepDirection = Vector2Int.zero;
			this._snakeScore = 0;
			this._snakeNewBestScore = false;
			this._snakeStepTime = (hardMode ? (this.SnakeStartStepTime / Mathf.Max(0.01f, this.SnakeHardStartSpeedMultiplier)) : this.SnakeStartStepTime);
			this._snakeGameState = GorillaComputer.SnakeGameState.Waiting;
			this.SpawnSnakePellet();
		}

		private void ProcessSnakeState(GorillaKeyboardBindings buttonPressed)
		{
			if (buttonPressed <= GorillaKeyboardBindings.enter)
			{
				if (buttonPressed <= GorillaKeyboardBindings.two)
				{
					if (buttonPressed == GorillaKeyboardBindings.one)
					{
						if (this._snakeGameState == GorillaComputer.SnakeGameState.Title || this._snakeGameState == GorillaComputer.SnakeGameState.Waiting)
						{
							this.ResetSnakeGame(false);
						}
						return;
					}
					if (buttonPressed != GorillaKeyboardBindings.two)
					{
						return;
					}
					if (this._snakeGameState == GorillaComputer.SnakeGameState.Title || this._snakeGameState == GorillaComputer.SnakeGameState.Waiting)
					{
						this.ResetSnakeGame(true);
					}
					return;
				}
				else
				{
					if (buttonPressed == GorillaKeyboardBindings.delete)
					{
						this.ExitSnake();
						return;
					}
					if (buttonPressed != GorillaKeyboardBindings.enter)
					{
						return;
					}
					if (this._snakeGameState == GorillaComputer.SnakeGameState.GameOver)
					{
						this.ShowSnakeTitle();
					}
					return;
				}
			}
			else if (buttonPressed <= GorillaKeyboardBindings.D)
			{
				if (buttonPressed == GorillaKeyboardBindings.A)
				{
					this.TurnSnake(Vector2Int.left);
					return;
				}
				if (buttonPressed != GorillaKeyboardBindings.D)
				{
					return;
				}
				this.TurnSnake(Vector2Int.right);
				return;
			}
			else
			{
				if (buttonPressed == GorillaKeyboardBindings.S)
				{
					this.TurnSnake(Vector2Int.up);
					return;
				}
				if (buttonPressed != GorillaKeyboardBindings.W)
				{
					return;
				}
				this.TurnSnake(Vector2Int.down);
				return;
			}
		}

		private void ExitSnake()
		{
			this.StopSnakeGameOverSound();
			this._snakeGameState = GorillaComputer.SnakeGameState.Title;
			this._snakeBody.Clear();
			this._snakeWalls.Clear();
			this.SwitchState(this.GetState(this.currentStateIndex), true);
		}

		private void TurnSnake(Vector2Int direction)
		{
			if (this._snakeGameState == GorillaComputer.SnakeGameState.Title || (this._snakeGameState == GorillaComputer.SnakeGameState.GameOver && Time.time >= this._snakeGameOverTime + 0.5f))
			{
				this.ResetSnakeGame(this._snakeHardMode);
			}
			if (this._snakeGameState == GorillaComputer.SnakeGameState.GameOver)
			{
				return;
			}
			if (direction == -this._snakeLastStepDirection)
			{
				return;
			}
			if (this._snakeGameState == GorillaComputer.SnakeGameState.Waiting)
			{
				this._snakeDirection = direction;
				this._snakeGameState = GorillaComputer.SnakeGameState.Playing;
				this._snakeLastStepTime = Time.time;
				this._snakeGameStartTime = Time.time;
				this.PlaySnakeSound(this.SnakeStartClip);
				return;
			}
			this._snakeDirection = direction;
		}

		private void UpdateSnake()
		{
			if (this.currentState != GorillaComputer.ComputerState.Snake)
			{
				return;
			}
			if (this._snakeGameState == GorillaComputer.SnakeGameState.GameOver && ((this._snakeNewBestScore && this.IsSnakeNewBestVisible() != this._shownSnakeNewBest) || (this._snakeCrashed && this.IsSnakeDeadRedVisible() != this._shownSnakeDeadRed)))
			{
				this.UpdateScreen();
				return;
			}
			if (this._snakeGameState != GorillaComputer.SnakeGameState.Playing || Time.time < this._snakeLastStepTime + this.GetSnakeStepTime(this._snakeDirection))
			{
				return;
			}
			this._snakeLastStepTime = Time.time;
			this.StepSnake();
			this.UpdateScreen();
		}

		private void StepSnake()
		{
			Vector2Int vector2Int = this._snakeBody[0] + this._snakeDirection;
			this._snakeLastStepDirection = this._snakeDirection;
			bool flag = vector2Int.x < 0 || vector2Int.x >= 42 || vector2Int.y < 0 || vector2Int.y >= this._snakeRows || this._snakeWalls.Contains(vector2Int);
			bool flag2 = vector2Int == this._snakePellet;
			int num = (flag2 ? this._snakeBody.Count : (this._snakeBody.Count - 1));
			bool flag3 = false;
			for (int i = 0; i < num; i++)
			{
				if (this._snakeBody[i] == vector2Int)
				{
					flag3 = true;
					break;
				}
			}
			if (flag || flag3)
			{
				this.EndSnakeGame(true, false);
				return;
			}
			this._snakeBody.Insert(0, vector2Int);
			if (!flag2)
			{
				this._snakeBody.RemoveAt(this._snakeBody.Count - 1);
				return;
			}
			this._snakeScore++;
			this.PlaySnakeSound(this.SnakeEatClip);
			float num2 = (this._snakeHardMode ? this.SnakeHardStepTimeMultiplier : this.SnakeStepTimeMultiplier);
			float num3 = (this._snakeHardMode ? this.SnakeHardMinStepTime : this.SnakeMinStepTime);
			this._snakeStepTime = Mathf.Max(num3, this._snakeStepTime * num2);
			if (this._snakeScore >= GorillaComputer.SnakeWinScores[this.SnakeDifficulty])
			{
				this.EndSnakeGame(false, true);
				return;
			}
			if (!this.SpawnSnakePellet())
			{
				this.EndSnakeGame(false, false);
				return;
			}
			if (this._snakeHardMode && this._snakeScore % 2 == 0)
			{
				int num4 = ((this._snakeScore > 50) ? 2 : 1);
				for (int j = 0; j < num4; j++)
				{
					this.SpawnSnakeWall();
				}
			}
		}

		private bool SpawnSnakePellet()
		{
			Vector2Int vector2Int;
			if (!this.TryPickFreeSnakeCell(false, out vector2Int))
			{
				return false;
			}
			this._snakePellet = vector2Int;
			return true;
		}

		private void SpawnSnakeWall()
		{
			Vector2Int vector2Int;
			if (this.TryPickFreeSnakeCell(true, out vector2Int))
			{
				this._snakeWalls.Add(vector2Int);
			}
		}

		private bool IsInFrontOfSnake(Vector2Int cell)
		{
			if (this._snakeBody.Count == 0 || this._snakeDirection == Vector2Int.zero)
			{
				return false;
			}
			Vector2Int vector2Int = this._snakeBody[0];
			for (int i = 0; i < 5; i++)
			{
				vector2Int += this._snakeDirection;
				if (cell == vector2Int)
				{
					return true;
				}
			}
			return false;
		}

		private bool IsSnakeCellFree(Vector2Int cell, bool avoidPellet)
		{
			return !this._snakeBody.Contains(cell) && !this._snakeWalls.Contains(cell) && (!avoidPellet || (cell != this._snakePellet && !this.IsInFrontOfSnake(cell)));
		}

		private bool TryPickFreeSnakeCell(bool avoidPellet, out Vector2Int picked)
		{
			picked = default(Vector2Int);
			int num = 0;
			for (int i = 0; i < this._snakeRows; i++)
			{
				for (int j = 0; j < 42; j++)
				{
					if (this.IsSnakeCellFree(new Vector2Int(j, i), avoidPellet))
					{
						num++;
					}
				}
			}
			if (num <= 0)
			{
				return false;
			}
			int num2 = Random.Range(0, num);
			for (int k = 0; k < this._snakeRows; k++)
			{
				for (int l = 0; l < 42; l++)
				{
					Vector2Int vector2Int = new Vector2Int(l, k);
					if (this.IsSnakeCellFree(vector2Int, avoidPellet) && num2-- == 0)
					{
						picked = vector2Int;
						return true;
					}
				}
			}
			return false;
		}

		private void SnakeScreen()
		{
			if (this._snakeGrid == null || (this._snakeGameState != GorillaComputer.SnakeGameState.Title && this._snakeBody.Count == 0))
			{
				this.ShowSnakeTitle();
			}
			for (int i = 0; i < this._snakeRows; i++)
			{
				for (int j = 0; j < 42; j++)
				{
					this._snakeGrid[i, j] = ' ';
				}
			}
			this._snakeHighlights.Clear();
			this._shownSnakeDeadRed = this._snakeGameState == GorillaComputer.SnakeGameState.GameOver && this._snakeCrashed && this.IsSnakeDeadRedVisible();
			this._snakePelletShown = false;
			if (this._snakeGameState != GorillaComputer.SnakeGameState.Title)
			{
				foreach (Vector2Int vector2Int in this._snakeWalls)
				{
					this._snakeGrid[vector2Int.y, vector2Int.x] = 'X';
				}
				this._snakeGrid[this._snakePellet.y, this._snakePellet.x] = 'O';
				this._snakePelletShown = true;
				for (int k = 0; k < this._snakeBody.Count; k++)
				{
					Vector2Int vector2Int2 = this._snakeBody[k];
					if (vector2Int2.x >= 0 && vector2Int2.x < 42 && vector2Int2.y >= 0 && vector2Int2.y < this._snakeRows)
					{
						this._snakeGrid[vector2Int2.y, vector2Int2.x] = ((k == 0) ? this.GetSnakeHeadChar() : '■');
					}
				}
			}
			if (this._snakeGameState == GorillaComputer.SnakeGameState.Title || this._snakeGameState == GorillaComputer.SnakeGameState.Waiting)
			{
				this.DrawSnakeTitle();
			}
			if (this._snakeGameState == GorillaComputer.SnakeGameState.GameOver)
			{
				this.WriteSnakeGridCentered(this._snakeRows / 2 - 2, this._snakeWon ? "CONGRATULATIONS, YOU WIN!" : "GAME OVER");
				this.WriteSnakeGridCentered(this._snakeRows / 2, "TIME: " + this._snakeGameDuration.ToString("0.00", CultureInfo.InvariantCulture) + " SECS");
				if (this._snakeNewBestScore)
				{
					this._shownSnakeNewBest = this.IsSnakeNewBestVisible();
					int num = this._snakeRows / 2 - 1;
					if (this._shownSnakeNewBest)
					{
						int num2 = this.WriteSnakeGridCentered(num, "NEW HIGH SCORE");
						this._snakeHighlights.Add(new ValueTuple<int, int, int>(num, num2, "NEW HIGH SCORE".Length));
					}
					else
					{
						this.WriteSnakeGridCentered(num, new string(' ', "NEW HIGH SCORE".Length));
					}
				}
				this.WriteSnakeGridCentered(this._snakeRows / 2 + 2, "WASD: RESTART");
				this.WriteSnakeGridCentered(this._snakeRows / 2 + 3, "ENTER: RETURN TO TITLE");
			}
			string text = " " + this._snakeScore.ToString() + " ";
			this._snakeScreen.Clear();
			this._snakeScreen.Append("<line-height=").Append(this.SnakeLineHeightPercent).Append("%>");
			int snakeDifficulty = this.SnakeDifficulty;
			string text2 = string.Concat(new string[]
			{
				" BEST: ",
				this._snakeBestScores[snakeDifficulty].ToString(),
				"  LAST: ",
				this._snakeLastScores[snakeDifficulty].ToString(),
				" "
			});
			this._snakeScreen.Append('#');
			this._snakeScreen.Append(text2);
			this._snakeScreen.Append('#', Mathf.Max(1, 44 - text2.Length - text.Length - 2));
			this._snakeScreen.Append(text);
			this._snakeScreen.Append('#');
			for (int l = 0; l < this._snakeRows; l++)
			{
				this._snakeScreen.Append('\n');
				this._snakeScreen.Append('#');
				bool flag = false;
				for (int m = 0; m < 42; m++)
				{
					bool flag2 = this._shownSnakeDeadRed && this.IsSnakeCell(l, m);
					if (flag2 != flag)
					{
						this._snakeScreen.Append(flag2 ? GorillaComputer.SnakeDeadColorTag : "</color>");
						flag = flag2;
					}
					int snakeHighlightLength = this.GetSnakeHighlightLength(l, m);
					if (snakeHighlightLength > 0)
					{
						if (flag)
						{
							this._snakeScreen.Append("</color>");
							flag = false;
						}
						this._snakeScreen.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(GorillaComputer.SnakePelletColor)).Append('>');
						int num3 = 0;
						while (num3 < snakeHighlightLength && m < 42)
						{
							this._snakeScreen.Append(this._snakeGrid[l, m]);
							num3++;
							m++;
						}
						this._snakeScreen.Append("</color>");
						m--;
					}
					else
					{
						char c = this._snakeGrid[l, m];
						if (this._snakePelletShown && l == this._snakePellet.y && m == this._snakePellet.x)
						{
							GorillaComputer.AppendColored(this._snakeScreen, "O", GorillaComputer.SnakePelletColor);
						}
						else if (c == 'X' && this._snakeWalls.Contains(new Vector2Int(m, l)))
						{
							this._snakeScreen.Append(GorillaComputer.SnakeWallString);
						}
						else
						{
							this._snakeScreen.Append(c);
						}
					}
				}
				if (flag)
				{
					this._snakeScreen.Append("</color>");
				}
				this._snakeScreen.Append('#');
			}
			this._snakeScreen.Append('\n');
			string text3 = " " + GorillaComputer.SnakeDifficultyNames[snakeDifficulty] + " ";
			string text4 = ((this._snakeGameState == GorillaComputer.SnakeGameState.Title || this._snakeGameState == GorillaComputer.SnakeGameState.Waiting) ? " WASD: MOVE  DELETE: EXIT " : " DELETE: EXIT ");
			int num4 = 0;
			foreach (string text5 in GorillaComputer.SnakeDifficultyNames)
			{
				num4 = Mathf.Max(num4, text5.Length + 2);
			}
			int num5 = Mathf.Max((44 - text4.Length) / 2, 1 + num4 + 1);
			this._snakeScreen.Append('#');
			this._snakeScreen.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(GorillaComputer.SnakePelletColor)).Append('>')
				.Append(text3)
				.Append("</color>");
			this._snakeScreen.Append('#', num5 - 1 - text3.Length);
			this._snakeScreen.Append(text4);
			this._snakeScreen.Append('#', Mathf.Max(1, 44 - num5 - text4.Length));
			this.screenText.Set(this._snakeScreen.ToString());
		}

		private void DrawSnakeTitle()
		{
			int num = this._snakeRows / 2;
			int num2 = Mathf.Max(0, num - 2 - GorillaComputer.SnakeTitle.Length);
			int num3 = 0;
			while (num3 < GorillaComputer.SnakeTitle.Length && num2 < num - 1)
			{
				int num4 = this.WriteSnakeGridCentered(num2, GorillaComputer.SnakeTitle[num3]);
				this._snakeHighlights.Add(new ValueTuple<int, int, int>(num2, num4, GorillaComputer.SnakeTitle[num3].Length));
				num3++;
				num2++;
			}
			if (num2 < num - 1)
			{
				this.WriteSnakeGridCentered(num2, "V1.1");
			}
			num2 = num + 2;
			int num5 = 0;
			while (num5 < GorillaComputer.SnakeDifficultyLines.Length && num2 < this._snakeRows)
			{
				int num6 = this.WriteSnakeGridCentered(num2, GorillaComputer.SnakeDifficultyLines[num5]);
				this._snakeHighlights.Add(new ValueTuple<int, int, int>(num2, num6 + 6, 1));
				num5++;
				num2++;
			}
			num2++;
			if (num2 < this._snakeRows)
			{
				int num7 = this.WriteSnakeGridCentered(num2, "PRESS WASD TO START");
				this._snakeHighlights.Add(new ValueTuple<int, int, int>(num2, num7 + "PRESS WASD TO START".IndexOf("WASD", StringComparison.Ordinal), 4));
			}
		}

		private int GetSnakeHighlightLength(int row, int column)
		{
			foreach (ValueTuple<int, int, int> valueTuple in this._snakeHighlights)
			{
				int item = valueTuple.Item1;
				int item2 = valueTuple.Item2;
				int item3 = valueTuple.Item3;
				if (item == row && item2 == column)
				{
					return item3;
				}
			}
			return 0;
		}

		private char GetSnakeHeadChar()
		{
			Vector2Int vector2Int = ((this._snakeGameState == GorillaComputer.SnakeGameState.Playing || this._snakeLastStepDirection == Vector2Int.zero) ? this._snakeDirection : this._snakeLastStepDirection);
			if (vector2Int == Vector2Int.left)
			{
				return '◄';
			}
			if (vector2Int == Vector2Int.right)
			{
				return '►';
			}
			if (vector2Int == Vector2Int.down)
			{
				return '▲';
			}
			if (vector2Int == Vector2Int.up)
			{
				return '▼';
			}
			return '■';
		}

		private bool IsSnakeDeadRedVisible()
		{
			float num = Mathf.Max(0.1f, this.SnakeDeadBlinkTime);
			return (Time.time - this._snakeGameOverTime) % (num * 2f) < num;
		}

		private bool IsSnakeCell(int row, int column)
		{
			char c = this._snakeGrid[row, column];
			return c == '■' || (this._snakeBody.Count > 0 && this._snakeBody[0].x == column && this._snakeBody[0].y == row && c == this.GetSnakeHeadChar());
		}

		private int WriteSnakeGridCentered(int row, string text)
		{
			int num = Mathf.Max(0, (42 - text.Length) / 2);
			if (row < 0 || row >= this._snakeRows)
			{
				return num;
			}
			int num2 = 0;
			while (num2 < text.Length && num + num2 < 42)
			{
				this._snakeGrid[row, num + num2] = text[num2];
				if (row == this._snakePellet.y && num + num2 == this._snakePellet.x)
				{
					this._snakePelletShown = false;
				}
				num2++;
			}
			return num;
		}

		private bool IsSnakeNewBestVisible()
		{
			float num = Mathf.Max(0.1f, this.SnakeNewBestBlinkTime);
			return Time.time % (num * 2f) < num;
		}

		private int GetStartupFaceFrame()
		{
			float num = Mathf.Max(0.1f, this.startupFaceFrameTime);
			return Mathf.Min((int)(Time.time % this.GetStartupFaceCycleLength() / num), GorillaComputer.StartupFaceLookCycle.Length - 1);
		}

		private float GetStartupFaceCycleLength()
		{
			return Mathf.Max(0.1f, this.startupFaceFrameTime) * (float)GorillaComputer.StartupFaceLookCycle.Length + Mathf.Max(0f, this.startupFacePauseTime);
		}

		private char GetStartupFaceEye()
		{
			int num = (int)(Time.time / this.GetStartupFaceCycleLength());
			if (num == this.startupFaceEyeCycle)
			{
				return this.startupFaceEye;
			}
			this.startupFaceEyeCycle = num;
			this.startupFaceEye = 'O';
			float value = Random.value;
			for (int i = 0; i < GorillaComputer.StartupFaceRareEyes.Length; i++)
			{
				if (value < this.startupFaceRareEyeChance * (float)(i + 1))
				{
					this.startupFaceEye = GorillaComputer.StartupFaceRareEyes[i];
					break;
				}
			}
			return this.startupFaceEye;
		}

		private bool IsStartupPressKeyVisible()
		{
			float num = Mathf.Max(0.1f, this.startupPressKeyFlashInterval);
			return Time.time % num >= Mathf.Clamp(this.startupPressKeyFlashOffTime, 0f, num);
		}

		private void UpdateStartupScreensaver()
		{
			if (this.currentState == GorillaComputer.ComputerState.Startup || this.currentState == GorillaComputer.ComputerState.Loading || this.currentState == GorillaComputer.ComputerState.NameWarning || this.currentState == GorillaComputer.ComputerState.Snake || this.screenText.IsFailed)
			{
				this.lastKeyPressTime = Time.time;
				return;
			}
			if (Time.time - this.lastKeyPressTime < this.startupScreensaverTime)
			{
				return;
			}
			this.SwitchState(GorillaComputer.ComputerState.Startup, true);
			this.UpdateScreen();
		}

		private void UpdateStartupScreenAnimation()
		{
			if (this.currentState != GorillaComputer.ComputerState.Startup || this.internetFailure)
			{
				return;
			}
			if (this.GetStartupFaceFrame() != this.shownStartupFaceFrame || this.IsStartupPressKeyVisible() != this.shownStartupPressKey)
			{
				this.UpdateScreen();
			}
		}

		public bool IsScreenTextFullScreen
		{
			get
			{
				return this.currentState == GorillaComputer.ComputerState.Startup || this.currentState == GorillaComputer.ComputerState.Snake || this.currentState == GorillaComputer.ComputerState.Messages || this.screenText.IsFailed;
			}
		}

		private void GetStartupScreenText(out string header, out string players, out string pressKey)
		{
			header = "GORILLA TAG - " + this.version.ToUpper();
			players = GorillaComputer.GetLocalisedText("STARTUP_PLAYERS_ONLINE", "{playersOnline} PLAYERS ONLINE", "Start Up").Trim().Replace("{playersOnline}", HowManyMonke.ThisMany.ToString());
			pressKey = GorillaComputer.GetLocalisedText("WARNING_SCREEN_CONFIRMATION", "PRESS ANY KEY TO CONTINUE", "Start Up").Trim();
		}

		private static int GetBorderedInnerWidth(string header, string players, string pressKey)
		{
			return Mathf.Max(new int[]
			{
				40,
				header.Length,
				players.Length,
				pressKey.Length,
				GorillaComputer.StartupFace[0].Length
			});
		}

		private static string GetStartupPlayersLine(string players, int width)
		{
			int num = width - players.Length - " ".Length;
			DateTime now = DateTime.Now;
			for (int i = 0; i < GorillaComputer.StartupDateTimeFormats.Length; i++)
			{
				string text = now.ToString(GorillaComputer.StartupDateTimeFormats[i], CultureInfo.InvariantCulture);
				if (text.Length <= num)
				{
					return players + (" " + text).PadLeft(width - players.Length);
				}
			}
			return players.PadRight(width);
		}

		private bool TryToggleStartupRoomCode()
		{
			if (this.currentState != GorillaComputer.ComputerState.Startup || this.screenText.IsFailed || NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom || NetworkSystem.Instance.SessionIsPrivate)
			{
				return false;
			}
			this.startupShowRoomCode = !this.startupShowRoomCode;
			this.UpdateScreen();
			return true;
		}

		private string GetStartupRoomLine(int width)
		{
			string text;
			if (NetworkSystem.Instance != null && NetworkSystem.Instance.InRoom)
			{
				if (NetworkSystem.Instance.SessionIsPrivate)
				{
					text = GorillaComputer.GetLocalisedText("STARTUP_ROOM_IN_PRIVATE", "IN A PRIVATE ROOM", "Start Up").Trim();
				}
				else if (this.startupShowRoomCode)
				{
					text = GorillaComputer.GetLocalisedText("ROOM_TEXT_CURRENT_ROOM", "CURRENT ROOM:", "Start Up").Trim().TrailingSpace() + this.GetVStumpRoomDisplayName(NetworkSystem.Instance.RoomName);
				}
				else
				{
					text = GorillaComputer.GetLocalisedText("STARTUP_ROOM_IN_PUBLIC", "IN A PUBLIC ROOM", "Start Up").Trim();
				}
			}
			else
			{
				text = GorillaComputer.GetLocalisedText("NOT_IN_ROOM", "-NOT IN ROOM-", "Start Up").Trim();
			}
			if (text.Length <= width)
			{
				return text.PadRight(width);
			}
			return text.Substring(0, width);
		}

		private void StartupScreen()
		{
			string text;
			string text2;
			string text3;
			this.GetStartupScreenText(out text, out text2, out text3);
			int borderedInnerWidth = GorillaComputer.GetBorderedInnerWidth(text, text2, text3);
			string text4 = new string('=', borderedInnerWidth + 4);
			this.borderedScreen.Clear();
			this.borderedScreen.Append(text4);
			this.borderedLineCount = 1;
			this.AppendBorderedLine(text.PadRight(borderedInnerWidth));
			this.AppendBorderedLine(GorillaComputer.GetStartupPlayersLine(text2, borderedInnerWidth));
			this.AppendBorderedLine(this.GetStartupRoomLine(borderedInnerWidth));
			this.AppendBorderedLine(string.Empty.PadRight(borderedInnerWidth));
			this.shownStartupFaceFrame = this.GetStartupFaceFrame();
			this.AppendBorderedFace(GorillaComputer.StartupFaceLookCycle[this.shownStartupFaceFrame].Replace('O', this.GetStartupFaceEye()), borderedInnerWidth);
			if (KIDManager.GetActiveAccountStatus() == AgeStatusType.DIGITALMINOR)
			{
				foreach (string text5 in GorillaComputer.WrapBorderedText(GorillaComputer.GetLocalisedText("STARTUP_MANAGED", "YOU ARE PLAYING ON A MANAGED ACCOUNT. SOME SETTINGS MAY BE DISABLED WITHOUT PARENT OR GUARDIAN APPROVAL", "Start Up").Trim(), borderedInnerWidth))
				{
					this.AppendBorderedLine(GorillaComputer.CentreBorderedText(text5, borderedInnerWidth));
				}
				this.AppendBorderedLine(string.Empty.PadRight(borderedInnerWidth));
			}
			while (this.borderedLineCount < 13)
			{
				this.AppendBorderedLine(string.Empty.PadRight(borderedInnerWidth));
			}
			this.shownStartupPressKey = this.IsStartupPressKeyVisible();
			this.AppendBorderedLine(this.shownStartupPressKey ? GorillaComputer.CentreBorderedText(text3, borderedInnerWidth) : string.Empty.PadRight(borderedInnerWidth));
			this.borderedScreen.Append("\n");
			this.borderedScreen.Append(text4);
			this.screenText.Set(this.borderedScreen.ToString());
		}

		private string BuildFailureScreen(string failMessage)
		{
			string text;
			string text2;
			string text3;
			this.GetStartupScreenText(out text, out text2, out text3);
			int borderedInnerWidth = GorillaComputer.GetBorderedInnerWidth(text, text2, text3);
			string text4 = new string('=', borderedInnerWidth + 4);
			this.borderedScreen.Clear();
			this.borderedScreen.Append(text4);
			this.borderedLineCount = 1;
			string[] array = failMessage.Trim().Split('\n', StringSplitOptions.None);
			for (int i = 0; i < array.Length; i++)
			{
				List<string> list = GorillaComputer.WrapBorderedText(array[i].Trim(), borderedInnerWidth);
				if (list.Count == 0)
				{
					this.AppendBorderedLine(string.Empty.PadRight(borderedInnerWidth));
				}
				foreach (string text5 in list)
				{
					this.AppendBorderedLine(text5.PadRight(borderedInnerWidth));
				}
			}
			while (this.borderedLineCount < 15 - GorillaComputer.StartupFace.Length - 1)
			{
				this.AppendBorderedLine(string.Empty.PadRight(borderedInnerWidth));
			}
			this.AppendBorderedFace("       [ | (X) (X) | ]        ", borderedInnerWidth);
			this.borderedScreen.Append("\n");
			this.borderedScreen.Append(text4);
			return this.borderedScreen.ToString();
		}

		private void AppendBorderedLine(string paddedContent)
		{
			this.borderedLineCount++;
			this.borderedScreen.Append("\n| ");
			this.borderedScreen.Append(paddedContent);
			this.borderedScreen.Append(" |");
		}

		private void AppendBorderedFace(string eyesLine, int innerWidth)
		{
			for (int i = 0; i < GorillaComputer.StartupFace.Length; i++)
			{
				string text = ((i == 4) ? eyesLine : GorillaComputer.StartupFace[i]);
				this.AppendBorderedLine(GorillaComputer.CentreBorderedText(text, innerWidth));
			}
		}

		private static string CentreBorderedText(string text, int width)
		{
			int num = Mathf.Max(0, (width - text.Length) / 2);
			return text.PadLeft(text.Length + num).PadRight(width);
		}

		private static List<string> WrapBorderedText(string text, int width)
		{
			List<string> list = new List<string>();
			string text2 = string.Empty;
			foreach (string text3 in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
			{
				if (text2.Length > 0 && text2.Length + 1 + text3.Length > width)
				{
					list.Add(text2);
					text2 = string.Empty;
				}
				text2 = ((text2.Length > 0) ? (text2 + " " + text3) : text3);
			}
			if (text2.Length > 0)
			{
				list.Add(text2);
			}
			return list;
		}

		private void InitializeSupportState()
		{
			this.displaySupport = false;
		}

		private void ProcessSupportState(GorillaKeyboardBindings buttonPressed)
		{
			if (buttonPressed == GorillaKeyboardBindings.enter)
			{
				this.displaySupport = true;
			}
		}

		private void SupportScreen()
		{
			this.screenText.Set("");
			if (this.displaySupport)
			{
				string text = PlayFabAuthenticator.instance.platform.ToString().ToUpper();
				string text2;
				if (text == "PC")
				{
					text2 = "OCULUS PC";
				}
				else
				{
					text2 = text;
				}
				text = text2;
				string text3;
				text = GorillaComputer.GetLocalisedText(GorillaComputer.SupportPlatformKeys.TryGetValue(text, out text3) ? text3 : "UNKNOWN_PLATFORM", text, "Support Screen");
				string text4 = "SUPPORT";
				string text5 = GorillaComputer.GetLocalisedText("SUPPORT_SCREEN_INTRO", text4, "Support Screen");
				this.screenText.Append(text5);
				text4 = "\n\nPLAYER ID";
				text5 = GorillaComputer.GetLocalisedText("SUPPORT_SCREEN_DETAILS_PLAYERID", text4, "Support Screen");
				this.screenText.Append(text5 + "  ");
				this.screenText.Append(PlayFabAuthenticator.instance.GetPlayFabPlayerId());
				text4 = "\nVERSION";
				text5 = GorillaComputer.GetLocalisedText("SUPPORT_SCREEN_DETAILS_VERSION", text4, "Support Screen");
				this.screenText.Append(text5 + " ");
				this.screenText.Append(this.version.ToUpper());
				text4 = "\nPLATFORM";
				text5 = GorillaComputer.GetLocalisedText("SUPPORT_SCREEN_DETAILS_PLATFORM", text4, "Support Screen");
				this.screenText.Append(text5 + " ");
				this.screenText.Append(text);
				text4 = "\nBUILD DATE";
				text5 = GorillaComputer.GetLocalisedText("SUPPORT_SCREEN_DETAILS_BUILD_DATE", text4, "Support Screen");
				this.screenText.Append(text5 + " ");
				this.screenText.Append(this.buildDate);
				text4 = "\nSESSION ID";
				text5 = GorillaComputer.GetLocalisedText("SUPPORT_SCREEN_DETAILS_MOTHERSHIP_SESSION_ID", text4, "Support Screen");
				string sessionId = MothershipClientApiUnity.SessionId;
				string text6 = sessionId;
				int num = sessionId.LastIndexOf('-');
				if (num >= 0)
				{
					string text7 = sessionId.Substring(0, num);
					string text8 = "\n            ";
					text2 = sessionId;
					int num2 = num + 1;
					text6 = text7 + text8 + text2.Substring(num2, text2.Length - num2);
				}
				this.screenText.Append(text5 + " ");
				this.screenText.Append(text6);
				if (KIDManager.KidEnabled)
				{
					text4 = "\nk-ID ACCOUNT TYPE:";
					text5 = GorillaComputer.GetLocalisedText("SUPPORT_KID_ACCOUNT_TYPE", text4, "Support Screen");
					this.screenText.Append(text5.TrailingSpace());
					this.screenText.Append(KIDManager.GetActiveAccountStatusNiceString().ToUpper());
					return;
				}
			}
			else
			{
				string text9 = "SUPPORT";
				string text10 = GorillaComputer.GetLocalisedText("SUPPORT_SCREEN_INTRO", text9, "Support Screen");
				this.screenText.Append(text10);
				text9 = "\n\nPRESS ENTER TO DISPLAY SUPPORT AND ACCOUNT INFORMATION";
				text10 = GorillaComputer.GetLocalisedText("SUPPORT_SCREEN_INITIAL", text9, "Support Screen");
				this.screenText.Append(GorillaComputer.HighlightEnterKey(text10));
				text9 = "\n\n\n\n<color=red>DO NOT SHARE ACCOUNT INFORMATION WITH ANYONE OTHER THAN ANOTHER AXIOM</color>";
				text10 = GorillaComputer.GetLocalisedText("SUPPORT_SCREEN_INITIAL_WARNING", text9, "Support Screen");
				this.screenText.Append(text10);
			}
		}

		private void InitializeTimeState()
		{
			BetterDayNightManager.instance.currentSetting = TimeSettings.Normal;
		}

		private void TimeScreen()
		{
			string text = "UPDATE TIME SETTINGS. (LOCALLY ONLY). \nPRESS OPTION 1 FOR NORMAL MODE. \nPRESS OPTION 2 FOR STATIC MODE. \nPRESS 1-10 TO CHANGE TIME OF DAY. \nCURRENT MODE: {currentSetting}.\nTIME OF DAY: {currentTimeOfDay}.\n";
			string text2 = GorillaComputer.GetLocalisedText("TIME_SCREEN", text, "Support Screen");
			text2 = text2.Replace("{currentSetting}", BetterDayNightManager.instance.currentSetting.ToString().ToUpper()).Replace("{currentTimeOfDay}", BetterDayNightManager.instance.currentTimeOfDay.ToUpper());
			this.screenText.Set(text2);
		}

		private void InitializeTroopState()
		{
			bool flag = false;
			this.troopToJoin = (this.troopName = PlayerPrefs.GetString("troopName", string.Empty));
			if (!this.rememberTroopQueueState)
			{
				bool flag2 = PlayerPrefs.GetInt("troopQueueActive", 0) == 1;
				bool flag3 = this.currentQueue != "DEFAULT" && this.currentQueue != "COMPETITIVE" && this.currentQueue != "MINIGAMES";
				if (flag2 || flag3)
				{
					this.currentQueue = "DEFAULT";
					PlayerPrefs.SetInt("troopQueueActive", 0);
					PlayerPrefs.SetString("currentQueue", this.currentQueue);
					PlayerPrefs.Save();
				}
			}
			this.troopQueueActive = PlayerPrefs.GetInt("troopQueueActive", 0) == 1;
			if (this.troopQueueActive && !this.IsValidTroopName(this.troopName))
			{
				this.troopQueueActive = false;
				PlayerPrefs.SetInt("troopQueueActive", this.troopQueueActive ? 1 : 0);
				this.currentQueue = "DEFAULT";
				PlayerPrefs.SetString("currentQueue", this.currentQueue);
				flag = true;
			}
			if (this.troopQueueActive)
			{
				base.StartCoroutine(this.HandleInitialTroopQueueState());
			}
			if (flag)
			{
				PlayerPrefs.Save();
			}
		}

		private IEnumerator HandleInitialTroopQueueState()
		{
			GTDev.Log<string>("HandleInitialTroopQueueState()", null);
			while (!PlayFabCloudScriptAPI.IsEntityLoggedIn())
			{
				yield return null;
			}
			this.RequestTroopPopulation(false);
			while (this.currentTroopPopulation < 0)
			{
				yield return null;
			}
			if (this.currentTroopPopulation < 2)
			{
				GTDev.Log<string>("Low population - starting in DEFAULT queue", null);
				this.JoinDefaultQueue();
			}
			yield break;
		}

		public void JoinTroop(string newTroopName)
		{
			if (this.IsValidTroopName(newTroopName))
			{
				this.currentTroopPopulation = -1;
				this.troopName = newTroopName;
				PlayerPrefs.SetString("troopName", this.troopName);
				if (this.troopQueueActive)
				{
					this.currentQueue = this.GetQueueNameForTroop(this.troopName);
					PlayerPrefs.SetString("currentQueue", this.currentQueue);
				}
				PlayerPrefs.Save();
				this.JoinTroopQueue();
			}
		}

		public void JoinTroopQueue()
		{
			if (this.IsValidTroopName(this.troopName))
			{
				this.currentTroopPopulation = -1;
				this.JoinQueue(this.GetQueueNameForTroop(this.troopName), true);
				this.RequestTroopPopulation(true);
			}
		}

		private void RequestTroopPopulation(bool forceUpdate = false)
		{
			if (!PlayFabCloudScriptAPI.IsEntityLoggedIn())
			{
				return;
			}
			if (!this.hasRequestedInitialTroopPopulation || forceUpdate)
			{
				if (this.nextPopulationCheckTime > Time.realtimeSinceStartup)
				{
					return;
				}
				this.nextPopulationCheckTime = Time.realtimeSinceStartup + this.troopPopulationCheckCooldown;
				this.hasRequestedInitialTroopPopulation = true;
				GorillaServer.Instance.ReturnQueueStats(new ReturnQueueStatsRequest
				{
					queueName = this.troopName
				}, delegate(ExecuteFunctionResult result)
				{
					GTDev.Log<string>("Troop pop received", null);
					object obj;
					if (((JsonObject)result.FunctionResult).TryGetValue("PlayerCount", out obj))
					{
						this.currentTroopPopulation = int.Parse(obj.ToString());
						if (this.currentComputerState == GorillaComputer.ComputerState.Queue)
						{
							this.UpdateScreen();
							return;
						}
					}
					else
					{
						this.currentTroopPopulation = 0;
					}
				}, delegate(PlayFabError error)
				{
					Debug.LogError(string.Format("Error requesting troop population: {0}", error));
					this.currentTroopPopulation = -1;
				});
			}
		}

		public void LeaveTroop()
		{
			if (this.IsValidTroopName(this.troopName))
			{
				this.troopToJoin = this.troopName;
			}
			this.currentTroopPopulation = -1;
			this.troopName = string.Empty;
			PlayerPrefs.SetString("troopName", this.troopName);
			if (this.troopQueueActive)
			{
				this.JoinDefaultQueue();
			}
			PlayerPrefs.Save();
		}

		public string GetCurrentTroop()
		{
			if (this.troopQueueActive)
			{
				return this.troopName;
			}
			return this.currentQueue;
		}

		public int GetCurrentTroopPopulation()
		{
			if (this.troopQueueActive)
			{
				return this.currentTroopPopulation;
			}
			return -1;
		}

		private void ProcessTroopState(GorillaKeyboardBindings buttonPressed)
		{
			if (this.limitOnlineScreens)
			{
				return;
			}
			bool flag = KIDManager.HasPermissionToUseFeature(EKIDFeatures.Groups);
			bool flag2 = this.IsValidTroopName(this.troopName);
			if (flag)
			{
				switch (buttonPressed)
				{
				case GorillaKeyboardBindings.delete:
					if (!flag2 && this.troopToJoin.Length > 0)
					{
						this.troopToJoin = this.troopToJoin.Substring(0, this.troopToJoin.Length - 1);
						return;
					}
					break;
				case GorillaKeyboardBindings.enter:
					if (!flag2)
					{
						this.CheckAutoBanListForTroopName(this.troopToJoin);
						return;
					}
					break;
				case GorillaKeyboardBindings.option1:
					this.JoinTroopQueue();
					return;
				case GorillaKeyboardBindings.option2:
					this.JoinDefaultQueue();
					return;
				default:
				{
					if (buttonPressed == GorillaKeyboardBindings.option4)
					{
						this.LeaveTroop();
						return;
					}
					string text;
					if (!flag2 && this.troopToJoin.Length < 12 && buttonPressed.TryGetTypedText(out text))
					{
						this.troopToJoin += text;
						return;
					}
					break;
				}
				}
			}
			else
			{
				switch (buttonPressed)
				{
				case GorillaKeyboardBindings.option1:
					break;
				case GorillaKeyboardBindings.option2:
					if (this._currentScreenState != GorillaComputer.EKidScreenState.Ready)
					{
						this.ProcessScreen_SetupKID();
						return;
					}
					this.RequestUpdatedPermissions();
					return;
				case GorillaKeyboardBindings.option3:
					if (this._currentScreenState != GorillaComputer.EKidScreenState.Show_OTP)
					{
						return;
					}
					this.ProcessScreen_SetupKID();
					break;
				default:
					return;
				}
			}
		}

		private void TroopScreen()
		{
			if (this.limitOnlineScreens)
			{
				this.LimitedOnlineFunctionalityScreen();
				return;
			}
			Permission permissionDataByFeature = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Groups);
			Permission permissionDataByFeature2 = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Multiplayer);
			bool flag = KIDManager.HasPermissionToUseFeature(EKIDFeatures.Groups) && KIDManager.HasPermissionToUseFeature(EKIDFeatures.Multiplayer);
			bool flag2 = this.IsValidTroopName(this.troopName);
			this.screenText.Set(string.Empty);
			string text = "";
			string text2;
			if (flag)
			{
				text2 = "PLAY WITH A PERSISTENT GROUP ACROSS MULTIPLE ROOMS.";
				text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_INTRO", text2, "Troop Screen");
				this.screenText.Set(text);
				if (!flag2)
				{
					text2 = " PRESS ENTER TO JOIN OR CREATE A TROOP.";
					text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_INSTRUCTIONS", text2, "Troop Screen");
					this.screenText.Append(text);
				}
			}
			text2 = "\n\nCURRENT TROOP: ";
			text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_CURRENT_TROOP", text2, "Troop Screen");
			this.screenText.Append(text.TrailingSpace());
			if (flag2)
			{
				this.screenText.Append(this.troopName ?? "");
				if (flag)
				{
					bool flag3 = this.currentTroopPopulation > -1;
					if (this.troopQueueActive)
					{
						text2 = "\n  -IN TROOP QUEUE-";
						text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_IN_QUEUE", text2, "Troop Screen");
						this.screenText.Append(text);
						if (flag3)
						{
							text2 = "\n\nPLAYERS IN TROOP: ";
							text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_PLAYERS_IN_TROOP", text2, "Troop Screen");
							this.screenText.Append(text.TrailingSpace());
							this.screenText.Append(Mathf.Max(1, this.currentTroopPopulation).ToString());
						}
						text2 = "\n\nPRESS OPTION 2 FOR DEFAULT QUEUE.";
						text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_DEFAULT_QUEUE", text2, "Troop Screen");
						GorillaComputer.TryColorOptionNumbers(text, out text, new ValueTuple<int, Color>[]
						{
							new ValueTuple<int, Color>(2, GorillaComputer.TroopDefaultQueueColor)
						});
						this.screenText.Append(text);
					}
					else
					{
						text2 = "\n  -IN {currentQueue} QUEUE-";
						text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_CURRENT_QUEUE", text2, "Troop Screen");
						string text3 = this.currentQueue;
						string text4;
						if (!(text3 == "DEFAULT"))
						{
							if (text3 == "MINIGAMES")
							{
								text4 = "MINIGAMES_QUEUE";
								goto IL_0247;
							}
							if (text3 == "COMPETITIVE")
							{
								text4 = "COMPETITIVE_QUEUE";
								goto IL_0247;
							}
						}
						text4 = "DEFAULT_QUEUE";
						IL_0247:
						text2 = this.currentQueue;
						string localisedText = GorillaComputer.GetLocalisedText(text4, text2, "Troop Screen");
						text = text.Replace("{currentQueue}", localisedText);
						this.screenText.Append(text);
						if (flag3)
						{
							text2 = "\n\nPLAYERS IN TROOP: ";
							text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_PLAYERS_IN_TROOP", text2, "Troop Screen");
							this.screenText.Append(text.TrailingSpace());
							this.screenText.Append(Mathf.Max(1, this.currentTroopPopulation).ToString());
						}
						text2 = "\n\nPRESS OPTION 1 FOR TROOP QUEUE.";
						text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_TROOP_QUEUE", text2, "Troop Screen");
						GorillaComputer.TryColorOptionNumbers(text, out text, new ValueTuple<int, Color>[]
						{
							new ValueTuple<int, Color>(1, GorillaComputer.TroopQueueColor)
						});
						this.screenText.Append(text);
					}
					text2 = "\nPRESS OPTION 4 TO LEAVE YOUR TROOP.";
					text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_LEAVE", text2, "Troop Screen");
					GorillaComputer.TryColorOptionNumbers(text, out text, new ValueTuple<int, Color>[]
					{
						new ValueTuple<int, Color>(4, GorillaComputer.TroopLeaveColor)
					});
					this.screenText.Append(text);
				}
			}
			else
			{
				text2 = "-NOT IN TROOP-";
				text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_NOT_IN_TROOP", text2, "Troop Screen");
				this.screenText.Append(text);
			}
			if (flag)
			{
				if (!flag2)
				{
					text2 = "\n\nTROOP TO JOIN: ";
					text = GorillaComputer.GetLocalisedText("TROOP_SCREEN_JOIN_TROOP", text2, "Troop Screen");
					this.screenText.Append(text.TrailingSpace());
					this.screenText.Append(this.troopToJoin);
					if (this.nameCheckRateLimited)
					{
						this.NameCheckRateLimitedMessage();
						return;
					}
				}
			}
			else
			{
				if (permissionDataByFeature.ManagedBy == Permission.ManagedByEnum.PROHIBITED || permissionDataByFeature2.ManagedBy == Permission.ManagedByEnum.PROHIBITED)
				{
					this.TroopScreen_KIdProhibited();
					return;
				}
				this.TroopScreen_Permission();
			}
		}

		private void InitializeTurnState()
		{
			GorillaSnapTurn.LoadSettingsFromPlayerPrefs();
		}

		private void ProcessTurnState(GorillaKeyboardBindings buttonPressed)
		{
			if (buttonPressed < GorillaKeyboardBindings.up)
			{
				GorillaSnapTurn.UpdateAndSaveTurnFactor((int)buttonPressed);
				return;
			}
			string text = string.Empty;
			switch (buttonPressed)
			{
			case GorillaKeyboardBindings.option1:
				text = "SNAP";
				break;
			case GorillaKeyboardBindings.option2:
				text = "SMOOTH";
				break;
			case GorillaKeyboardBindings.option3:
				text = "NONE";
				break;
			}
			if (text.Length > 0)
			{
				GorillaSnapTurn.UpdateAndSaveTurnType(text);
			}
		}

		private void TurnScreen()
		{
			string text = "PRESS OPTION 1 TO USE SNAP TURN. PRESS OPTION 2 TO USE SMOOTH TURN. PRESS OPTION 3 TO USE NO ARTIFICIAL TURNING.";
			string text2 = "";
			string text3 = GorillaComputer.GetLocalisedText("TURN_SCREEN", text, "Turn Screen");
			string text4;
			if (GorillaComputer.TryColorSentences(text3, out text4, new Color[]
			{
				GorillaComputer.TurnSnapColor,
				GorillaComputer.TurnSmoothColor,
				GorillaComputer.TurnNoTurnColor
			}))
			{
				text2 = text2 + text4 + "\n\n";
			}
			else
			{
				text2 += text3.TrailingSpace();
			}
			text = "PRESS THE NUMBER KEYS TO CHOOSE A TURNING SPEED.";
			text3 = GorillaComputer.GetLocalisedText("TURN_SCREEN_TURNING_SPEED", text, "Turn Screen");
			text2 = text2 + GorillaComputer.HighlightNumberKeys(text3) + "\n";
			text = "\n CURRENT TURN TYPE: ";
			text3 = GorillaComputer.GetLocalisedText("TURN_SCREEN_TURN_TYPE", text, "Turn Screen");
			text2 += text3.TrailingSpace();
			string text5 = "TURN_TYPE_NO_TURN";
			string turnType = GorillaSnapTurn.CachedSnapTurnRef.turnType;
			if (!(turnType == "SNAP"))
			{
				if (!(turnType == "SMOOTH"))
				{
					if (!(turnType == "NONE"))
					{
						Debug.LogError("[LOCALIZATION::GORILLA_COMPUTER::TURN] Could not match [" + GorillaSnapTurn.CachedSnapTurnRef.turnType + "] to any case. Defaulting to NO_TURN");
					}
					else
					{
						text5 = "TURN_TYPE_NO_TURN";
					}
				}
				else
				{
					text5 = "TURN_TYPE_SMOOTH_TURN";
				}
			}
			else
			{
				text5 = "TURN_TYPE_SNAP_TURN";
			}
			text3 = GorillaComputer.GetLocalisedText(text5, GorillaSnapTurn.CachedSnapTurnRef.turnType, "Turn Screen");
			text2 += text3;
			text = "\nCURRENT TURN SPEED: ";
			text3 = GorillaComputer.GetLocalisedText("TURN_SCREEN_TURN_SPEED", text, "Turn Screen");
			text2 += text3.TrailingSpace();
			text2 += GorillaSnapTurn.CachedSnapTurnRef.turnFactor.ToString();
			this.screenText.Set(text2);
		}

		private void InitializeVisualsState()
		{
			this.disableParticles = PlayerPrefs.GetString("disableParticles", "FALSE") == "TRUE";
			GorillaTagger.Instance.ShowCosmeticParticles(!this.disableParticles);
			this.instrumentVolume = PlayerPrefs.GetFloat("instrumentVolume", 0.1f);
			this.iobtMode = SubscriptionManager.GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures.IOBT);
		}

		private void ProcessVisualsState(GorillaKeyboardBindings buttonPressed)
		{
			if (buttonPressed < GorillaKeyboardBindings.up)
			{
				this.instrumentVolume = (float)buttonPressed / 50f;
				PlayerPrefs.SetFloat("instrumentVolume", this.instrumentVolume);
				PlayerPrefs.Save();
				return;
			}
			switch (buttonPressed)
			{
			case GorillaKeyboardBindings.delete:
				if (SubscriptionManager.IsSubscriptionFeatureAvailable(SubscriptionManager.SubscriptionFeatures.IOBT) && GorillaIK.playerIK != null)
				{
					GorillaIK.playerIK.ResetLeanOffset();
				}
				break;
			case GorillaKeyboardBindings.enter:
				break;
			case GorillaKeyboardBindings.option1:
				this.disableParticles = false;
				PlayerPrefs.SetString("disableParticles", "FALSE");
				PlayerPrefs.Save();
				GorillaTagger.Instance.ShowCosmeticParticles(!this.disableParticles);
				return;
			case GorillaKeyboardBindings.option2:
				this.disableParticles = true;
				PlayerPrefs.SetString("disableParticles", "TRUE");
				PlayerPrefs.Save();
				GorillaTagger.Instance.ShowCosmeticParticles(!this.disableParticles);
				return;
			case GorillaKeyboardBindings.option3:
				if (SubscriptionManager.IsSubscriptionFeatureAvailable(SubscriptionManager.SubscriptionFeatures.IOBT) && GorillaIK.playerIK != null && GorillaIK.playerIK.CanUpdateIK())
				{
					SubscriptionManager.SetSubscriptionSettingValue(SubscriptionManager.SubscriptionFeatures.IOBT, (!this.iobtMode) ? 1 : 0);
					this.iobtMode = SubscriptionManager.GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures.IOBT);
					GorillaIK.playerIK.DelayedUpdateIK(this.iobtMode);
					return;
				}
				break;
			default:
				if (buttonPressed != GorillaKeyboardBindings.Q)
				{
					if (buttonPressed != GorillaKeyboardBindings.option4)
					{
						return;
					}
					if (SubscriptionManager.IsLocalSubscribed())
					{
						GorillaComputer.ToggleGoldNameTag();
						return;
					}
				}
				else if (SubscriptionManager.IsSubscriptionFeatureAvailable(SubscriptionManager.SubscriptionFeatures.IOBT) && GorillaIK.playerIK != null)
				{
					GorillaIK.playerIK.CalibrateLeanOffset();
					return;
				}
				break;
			}
		}

		private static void ToggleGoldNameTag()
		{
			bool subscriptionSettingBool = SubscriptionManager.GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures.GoldenName);
			SubscriptionManager.SetSubscriptionSettingValue(SubscriptionManager.SubscriptionFeatures.GoldenName, subscriptionSettingBool ? 0 : 1);
			VRRig.LocalRig.OnSubscriptionData();
			if (GorillaScoreboardTotalUpdater.instance != null)
			{
				GorillaScoreboardTotalUpdater.instance.UpdateActiveScoreboards();
			}
		}

		private void VisualsScreen()
		{
			string text = "UPDATE ITEMS SETTINGS.";
			string text2 = GorillaComputer.GetLocalisedText("VISUALS_SCREEN_INTRO", text, "Visuals Screen");
			this.screenText.Set(text2.TrailingSpace());
			text = "PRESS OPTION 1 TO ENABLE ITEM PARTICLES. PRESS OPTION 2 TO DISABLE PARTICLES. PRESS 1-10 TO CHANGE INSTRUMENT VOLUME FOR OTHER PLAYERS.";
			text2 = GorillaComputer.GetLocalisedText("VISUALS_SCREEN_OPTIONS", text, "Visuals Screen");
			string text3;
			GorillaComputer.TryColorSentences(text2, out text3, new Color[]
			{
				GorillaComputer.ItemsParticlesOnColor,
				GorillaComputer.ItemsParticlesOffColor,
				Color.clear
			});
			this.screenText.Append(GorillaComputer.HighlightVolumeRange(text3));
			text = "\n\nITEM PARTICLES ON:";
			text2 = GorillaComputer.GetLocalisedText("VISUALS_SCREEN_CURRENT", text, "Visuals Screen");
			this.screenText.Append(text2.TrailingSpace());
			string text4 = (this.disableParticles ? "FALSE" : "TRUE");
			text2 = GorillaComputer.GetLocalisedText(text4, text4, "Visuals Screen");
			this.screenText.Append(text2);
			text = "\nINSTRUMENT VOLUME:";
			text2 = GorillaComputer.GetLocalisedText("VISUALS_SCREEN_VOLUME", text, "Visuals Screen");
			this.screenText.Append(text2.TrailingSpace());
			this.screenText.Append(Mathf.CeilToInt(this.instrumentVolume * 50f).ToString());
			if (SubscriptionManager.IsSubscriptionFeatureAvailable(SubscriptionManager.SubscriptionFeatures.IOBT))
			{
				this.IobtSettingsScreen();
			}
			if (SubscriptionManager.IsLocalSubscribed())
			{
				text = "PRESS OPTION 4 TO TOGGLE GOLD NAME TAG:";
				text2 = GorillaComputer.GetLocalisedText("VISUALS_SCREEN_GOLD_NAME_TAG", text, "Visuals Screen");
				GorillaComputer.TryColorOptionNumbers(text2, out text2, new ValueTuple<int, Color>[]
				{
					new ValueTuple<int, Color>(4, GorillaComputer.ItemsGoldNameTagColor)
				});
				this.screenText.Append("\n\n" + text2.TrailingSpace());
				text4 = (SubscriptionManager.GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures.GoldenName) ? "TRUE" : "FALSE");
				this.screenText.Append(GorillaComputer.GetLocalisedText(text4, text4, "Visuals Screen"));
			}
		}

		private void IobtSettingsScreen()
		{
			string text;
			GorillaComputer.TryColorOptionNumbers("\n\nPRESS OPTION 3 TO TOGGLE IOBT:", out text, new ValueTuple<int, Color>[]
			{
				new ValueTuple<int, Color>(3, GorillaComputer.ItemsIobtColor)
			});
			this.screenText.Append(text.TrailingSpace());
			this.iobtMode = SubscriptionManager.GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures.IOBT);
			string text2 = (this.iobtMode ? "TRUE" : "FALSE");
			text = GorillaComputer.GetLocalisedText(text2, text2, "Visuals Screen");
			this.screenText.Append(text);
			text = GorillaComputer.HighlightPhrase(GorillaComputer.HighlightPhrase("\n-PRESS Q TO CALIBRATE / DELETE TO RESET", GorillaComputer.calibrateKeyPhrase), GorillaComputer.resetKeyPhrase);
			this.screenText.Append(text);
		}

		private void InitializeVoiceState()
		{
			Permission permissionDataByFeature = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Voice_Chat);
			string text = PlayerPrefs.GetString("voiceChatOn", "");
			string text2 = "FALSE";
			switch (permissionDataByFeature.ManagedBy)
			{
			case Permission.ManagedByEnum.PLAYER:
				if (string.IsNullOrEmpty(text))
				{
					text2 = (permissionDataByFeature.Enabled ? "TRUE" : "FALSE");
				}
				else
				{
					text2 = text;
				}
				break;
			case Permission.ManagedByEnum.GUARDIAN:
				if (permissionDataByFeature.Enabled)
				{
					text = (string.IsNullOrEmpty(text) ? "FALSE" : text);
					text2 = text;
				}
				else
				{
					text2 = "FALSE";
				}
				break;
			case Permission.ManagedByEnum.PROHIBITED:
				text2 = "FALSE";
				break;
			}
			this.voiceChatOn = PlayerPrefs.GetString("voiceChatOn", text2);
		}

		private void MuteAllVoices()
		{
			this.voiceChatOn = "OFF";
			PlayerPrefs.SetString("voiceChatOn", this.voiceChatOn);
			PlayerPrefs.Save();
		}

		private void ProcessVoiceState(GorillaKeyboardBindings buttonPressed)
		{
			if (KIDManager.HasPermissionToUseFeature(EKIDFeatures.Voice_Chat))
			{
				if (buttonPressed != GorillaKeyboardBindings.option1)
				{
					if (buttonPressed != GorillaKeyboardBindings.option2)
					{
						if (buttonPressed == GorillaKeyboardBindings.option4)
						{
							this.MuteAllVoices();
						}
					}
					else
					{
						this.SetVoice(false, true);
					}
				}
				else
				{
					this.SetVoice(true, true);
				}
			}
			else if (buttonPressed != GorillaKeyboardBindings.option2)
			{
				if (buttonPressed == GorillaKeyboardBindings.option3)
				{
					if (this._currentScreenState != GorillaComputer.EKidScreenState.Show_OTP)
					{
						return;
					}
					this.ProcessScreen_SetupKID();
				}
			}
			else if (this._currentScreenState != GorillaComputer.EKidScreenState.Ready)
			{
				this.ProcessScreen_SetupKID();
			}
			else
			{
				this.RequestUpdatedPermissions();
			}
			RigContainer.RefreshAllRigVoices();
		}

		private void VoiceScreen()
		{
			Permission permissionDataByFeature = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Voice_Chat);
			if (KIDManager.HasPermissionToUseFeature(EKIDFeatures.Voice_Chat))
			{
				string text = "CHOOSE WHICH TYPE OF VOICE YOU WANT TO HEAR AND SPEAK.";
				string text2 = GorillaComputer.GetLocalisedText("VOICE_CHAT_SCREEN_INTRO", text, "Voice Screen");
				this.screenText.Set(text2);
				text = "\nPRESS OPTION 1 = HUMAN VOICES.\nPRESS OPTION 2 = MONKE VOICES.";
				text2 = GorillaComputer.GetLocalisedText("VOICE_CHAT_SCREEN_OPTIONS", text, "Voice Screen");
				string text3;
				GorillaComputer.TryColorSentences(text2, out text3, new Color[]
				{
					GorillaComputer.VoiceHumanColor,
					GorillaComputer.VoiceMonkeColor
				});
				this.screenText.Append(text3);
				text = "PRESS OPTION 4 = MUTE ALL VOICES.";
				text2 = GorillaComputer.GetLocalisedText("VOICE_CHAT_SCREEN_MUTE_ALL", text, "Voice Screen");
				GorillaComputer.TryColorSentences(text2, out text3, new Color[] { GorillaComputer.VoiceMuteAllColor });
				this.screenText.Append("\n" + text3.Trim());
				text = "\n\nVOICE TYPE:";
				text2 = GorillaComputer.GetLocalisedText("VOICE_CHAT_SCREEN_CURRENT", text, "Voice Screen");
				this.screenText.Append(text2.TrailingSpace());
				string text4 = ((this.voiceChatOn == "TRUE") ? "VOICE_OPTION_HUMAN" : ((this.voiceChatOn == "FALSE") ? "VOICE_OPTION_MONKE" : "VOICE_OPTION_OFF"));
				text = ((this.voiceChatOn == "TRUE") ? "HUMAN" : ((this.voiceChatOn == "FALSE") ? "MONKE" : "OFF"));
				text2 = GorillaComputer.GetLocalisedText(text4, text, "Voice Screen");
				this.screenText.Append(text2);
				return;
			}
			if (permissionDataByFeature.ManagedBy == Permission.ManagedByEnum.PROHIBITED)
			{
				this.VoiceScreen_KIdProhibited();
				return;
			}
			this.VoiceScreen_Permission();
		}

		private void InitializeKIdState()
		{
			KIDManager.RegisterSessionUpdateCallback_AnyPermission(new Action(this.OnSessionUpdate_GorillaComputer));
		}

		private void UpdateKidState()
		{
			this._currentScreenState = GorillaComputer.EKidScreenState.Ready;
		}

		private void RequestUpdatedPermissions()
		{
			if (!KIDManager.KidEnabledAndReady)
			{
				return;
			}
			if (this._waitingForUpdatedSession)
			{
				return;
			}
			if (Time.realtimeSinceStartup < this._nextUpdateAttemptTime)
			{
				return;
			}
			this._waitingForUpdatedSession = true;
			this.UpdateSession();
		}

		private async void UpdateSession()
		{
			this._nextUpdateAttemptTime = Time.realtimeSinceStartup + this._updateAttemptCooldown;
			await KIDManager.UpdateSession(null);
			this._waitingForUpdatedSession = false;
		}

		private void OnSessionUpdate_GorillaComputer()
		{
			this.UpdateKidState();
			this.UpdateScreen();
		}

		private void ProcessScreen_SetupKID()
		{
			if (!KIDManager.KidEnabledAndReady)
			{
				Debug.LogError("[KID] Unable to start k-ID Flow. Kid is disabled");
				return;
			}
		}

		private bool GuardianConsentMessage(string setupKIDButtonName, string featureDescription)
		{
			string text = "PARENT/GUARDIAN PERMISSION REQUIRED TO ";
			string text2 = GorillaComputer.GetLocalisedText("KID_PERMISSION_NEEDED", text, "K-ID Permission Screen");
			this.screenText.Append(text2);
			this.screenText.Append(featureDescription + "!");
			if (this._waitingForUpdatedSession)
			{
				text = "\n\nWAITING FOR PARENT/GUARDIAN CONSENT!";
				text2 = GorillaComputer.GetLocalisedText("KID_WAITING_PERMISSION", text, "K-ID Permission Screen");
				this.screenText.Append(text2);
				return true;
			}
			if (Time.realtimeSinceStartup >= this._nextUpdateAttemptTime)
			{
				text = "\n\nPRESS OPTION 2 TO REFRESH PERMISSIONS!";
				text2 = GorillaComputer.GetLocalisedText("KID_REFRESH_PERMISSIONS", text, "K-ID Permission Screen");
				this.screenText.Append(text2);
			}
			else
			{
				text = "CHECK AGAIN IN {time} SECONDS!";
				text2 = GorillaComputer.GetLocalisedText("KID_CHECK_AGAIN_COOLDOWN", text, "K-ID Permission Screen");
				text2 = text2.Replace("{time}", ((int)(this._nextUpdateAttemptTime - Time.realtimeSinceStartup)).ToString());
				this.screenText.Append(text2);
			}
			return false;
		}

		private void ProhibitedMessage(string verb)
		{
			"\n\nYOU ARE NOT ALLOWED TO " + verb + " IN YOUR JURISDICTION.";
			string text = GorillaComputer.GetLocalisedText("KID_PROHIBITED_MESSAGE", "SET CUSTOM NICKNAMES", "Name Screen");
			text = text.Replace("{verb}", verb);
			this.screenText.Append(text);
		}

		private void RoomScreen_Permission()
		{
			if (!KIDManager.KidEnabled)
			{
				string text = "YOU CANNOT USE THE PRIVATE ROOM FEATURE RIGHT NOW";
				string localisedText = GorillaComputer.GetLocalisedText("ROOM_SCREEN_DISABLED", text, "Room Screen");
				this.screenText.Set(localisedText);
				return;
			}
			this.screenText.Set("");
			string text2 = "CREATE OR JOIN PRIVATE ROOMS";
			string localisedText2 = GorillaComputer.GetLocalisedText("ROOM_SCREEN_KID_PROHIBITED_VERB", text2, "Room Screen");
			this.GuardianConsentMessage("OPTION 3", localisedText2);
		}

		private void RoomScreen_KIdProhibited()
		{
			string text = "CREATE OR JOIN PRIVATE ROOMS";
			string localisedText = GorillaComputer.GetLocalisedText("ROOM_SCREEN_KID_PROHIBITED_VERB", text, "Room Screen");
			this.ProhibitedMessage(localisedText);
		}

		private void VoiceScreen_Permission()
		{
			string text = "VOICE TYPE: \"MONKE\"\n\n";
			string text2 = GorillaComputer.GetLocalisedText("VOICE_SCREEN_KID_CURRENT_VOICE", text, "Voice Screen");
			this.screenText.Set(text2);
			if (!KIDManager.KidEnabled)
			{
				text = "YOU CANNOT USE THE HUMAN VOICE TYPE FEATURE RIGHT NOW";
				text2 = GorillaComputer.GetLocalisedText("VOICE_SCREEN_DISABLED", text, "Voice Screen");
				this.screenText.Append(text2);
				return;
			}
			text = "ENABLE HUMAN VOICE CHAT";
			text2 = GorillaComputer.GetLocalisedText("MIC_SCREEN_GUARDIAN_FEATURE_DESC", text, "Voice Screen");
			this.GuardianConsentMessage("OPTION 3", text2);
		}

		private void VoiceScreen_KIdProhibited()
		{
			string text = "USE THE VOICE CHAT";
			string localisedText = GorillaComputer.GetLocalisedText("VOICE_SCREEN_KID_PROHIBITED_VERB", text, "Voice Screen");
			this.ProhibitedMessage(localisedText);
		}

		private void MicScreen_Permission()
		{
			this.screenText.Set("");
			string text = "ENABLE HUMAN VOICE CHAT";
			string localisedText = GorillaComputer.GetLocalisedText("MIC_SCREEN_GUARDIAN_FEATURE_DESC", text, "Mic Screen");
			this.GuardianConsentMessage("OPTION 3", localisedText);
		}

		private void MicScreen_KIdProhibited()
		{
			this.VoiceScreen_KIdProhibited();
		}

		private void NameScreen_Permission()
		{
			if (!KIDManager.KidEnabled)
			{
				string text = "YOU CANNOT USE THE CUSTOM NICKNAME FEATURE RIGHT NOW";
				string localisedText = GorillaComputer.GetLocalisedText("NAME_SCREEN_DISABLED", text, "K-ID Permission Screen");
				this.screenText.Append(localisedText);
				return;
			}
			this.screenText.Set("");
			string localisedText2 = GorillaComputer.GetLocalisedText("NAME_SCREEN_KID_PROHIBITED_VERB", "SET CUSTOM NICKNAMES", "Name Screen");
			this.GuardianConsentMessage("OPTION 3", localisedText2);
		}

		private void NameScreen_KIdProhibited()
		{
			string localisedText = GorillaComputer.GetLocalisedText("NAME_SCREEN_KID_PROHIBITED_VERB", "SET CUSTOM NICKNAMES", "Name Screen");
			this.ProhibitedMessage(localisedText);
		}

		private void OnKIDSessionUpdated_CustomNicknames(bool showCustomNames, Permission.ManagedByEnum managedBy)
		{
			bool flag = (showCustomNames || managedBy == Permission.ManagedByEnum.PLAYER) && managedBy != Permission.ManagedByEnum.PROHIBITED;
			this.SetComputerSettingsBySafety(!flag, new GorillaComputer.ComputerState[] { GorillaComputer.ComputerState.Name }, false);
			int @int = PlayerPrefs.GetInt(this.NameTagPlayerPref, -1);
			bool flag2 = @int > 0;
			switch (managedBy)
			{
			case Permission.ManagedByEnum.PLAYER:
				if (showCustomNames)
				{
					this.NametagsEnabled = @int == -1 || flag2;
				}
				else
				{
					this.NametagsEnabled = @int != -1 && flag2;
				}
				break;
			case Permission.ManagedByEnum.GUARDIAN:
				this.NametagsEnabled = showCustomNames && (flag2 || @int == -1);
				break;
			case Permission.ManagedByEnum.PROHIBITED:
				this.NametagsEnabled = false;
				break;
			}
			if (this.NametagsEnabled)
			{
				NetworkSystem.Instance.SetMyNickName(this.savedName);
			}
			Action<bool> action = GorillaComputer.onNametagSettingChangedAction;
			if (action == null)
			{
				return;
			}
			action(this.NametagsEnabled);
		}

		private void TroopScreen_Permission()
		{
			this.screenText.Set("");
			if (!KIDManager.KidEnabled)
			{
				string localisedText = GorillaComputer.GetLocalisedText("TROOP_SCREEN_DISABLED", "YOU CANNOT USE THE TROOPS FEATURE RIGHT NOW", "Name Screen");
				this.screenText.Append(localisedText);
				return;
			}
			string localisedText2 = GorillaComputer.GetLocalisedText("TROOP_SCREEN_KID_DESC", "JOIN TROOPS", "Name Screen");
			this.GuardianConsentMessage("OPTION 3", localisedText2);
		}

		private void TroopScreen_KIdProhibited()
		{
			string localisedText = GorillaComputer.GetLocalisedText("TROOP_SCREEN_KID_PROHIBITED_VERB", "CREATE OR JOIN TROOPS", "Name Screen");
			this.ProhibitedMessage(localisedText);
		}

		private void ProcessKIdState(GorillaKeyboardBindings buttonPressed)
		{
			if (buttonPressed == GorillaKeyboardBindings.option1 && this._currentScreenState == GorillaComputer.EKidScreenState.Ready)
			{
				this.RequestUpdatedPermissions();
			}
		}

		private void KIdScreen()
		{
			if (!KIDManager.KidEnabledAndReady)
			{
				return;
			}
			if (!KIDManager.HasSession)
			{
				this.GuardianConsentMessage("OPTION 3", "");
				return;
			}
			this.KIdScreen_DisplayPermissions();
		}

		private void KIdScreen_DisplayPermissions()
		{
			AgeStatusType activeAccountStatus = KIDManager.GetActiveAccountStatus();
			string text = ((!KIDManager.InitialisationSuccessful) ? "NOT READY" : activeAccountStatus.ToString());
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("k-ID Account Status:\t" + text);
			if (activeAccountStatus == (AgeStatusType)0)
			{
				stringBuilder.AppendLine("\nPress 'OPTION 1' to get permissions!");
				this.screenText.Set(stringBuilder.ToString());
				return;
			}
			if (this._waitingForUpdatedSession)
			{
				stringBuilder.AppendLine("\nWAITING FOR PARENT/GUARDIAN CONSENT!");
				this.screenText.Set(stringBuilder.ToString());
				return;
			}
			stringBuilder.AppendLine("\nPermissions:");
			List<Permission> allPermissionsData = KIDManager.GetAllPermissionsData();
			int count = allPermissionsData.Count;
			int num = 1;
			for (int i = 0; i < count; i++)
			{
				if (this._interestedPermissionNames.Contains(allPermissionsData[i].Name))
				{
					string text2 = (allPermissionsData[i].Enabled ? "<color=#85ffa5>" : "<color=\"RED\">");
					stringBuilder.AppendLine(string.Concat(new string[]
					{
						"[",
						num.ToString(),
						"] ",
						text2,
						allPermissionsData[i].Name,
						"</color>"
					}));
					num++;
				}
			}
			stringBuilder.AppendLine("\nTO REFRESH PERMISSIONS PRESS OPTION 1!");
			this.screenText.Set(stringBuilder.ToString());
		}

		private string GetLocalisedLanguageScreen()
		{
			return this.GetLanguageScreenLocalisation();
		}

		private void GetLangaugesList(ref string langStr)
		{
			this._languagesDisplaySB.Clear();
			int num = 12;
			int num2 = 3;
			int num3 = 0;
			StringBuilder stringBuilder = new StringBuilder();
			foreach (KeyValuePair<int, Locale> keyValuePair in LocalisationManager.GetAllBindings())
			{
				num3++;
				string text = LocalisationManager.LocaleToFriendlyString(keyValuePair.Value, false).ToUpper();
				string text2 = GorillaComputer.HighlightNumber(keyValuePair.Key.ToString()) + " " + text;
				stringBuilder.Append(text2);
				int remainingChars = this.GetRemainingChars(text, num);
				stringBuilder.Append(' ', remainingChars);
				if (num3 >= num2)
				{
					this._languagesDisplaySB.AppendLine(stringBuilder.ToString());
					stringBuilder.Clear();
					num3 = 0;
				}
			}
			this._languagesDisplaySB.AppendLine(stringBuilder.ToString());
			langStr = langStr + this._languagesDisplaySB.ToString() + "\n";
		}

		private int GetRemainingChars(string value, int maxLength)
		{
			int num;
			if (value == "日本語")
			{
				num = ((LocalisationManager.CurrentLanguage.Identifier.Code == "ja") ? 7 : 7);
			}
			else
			{
				num = Mathf.Clamp(maxLength - value.Length, 0, maxLength);
			}
			return num;
		}

		private string GetLanguageScreenLocalisation()
		{
			string text = "";
			string text2 = GorillaComputer.GetLocalisedText("LANG_SCREEN_TITLE", "CHOOSE YOUR LANGUAGE\n", "Language Screen");
			text += text2;
			this.GetLangaugesList(ref text);
			text2 = GorillaComputer.GetLocalisedText("LANG_SCREEN_INSTRUCTIONS", "PRESS NUMBER KEYS TO CHOOSE A LANGUAGE\n", "Language Screen");
			text += GorillaComputer.HighlightNumberKeys(text2);
			text2 = GorillaComputer.GetLocalisedText("LANG_SCREEN_CURRENT_LANGUAGE", "CURRENT LANGUAGE: ", "Language Screen");
			text = text + text2.TrailingSpace() + LocalisationManager.LocaleToFriendlyString(null, false).ToUpper();
			return text;
		}

		private static string GetLocalisedText(string key, string fallback, string context)
		{
			Locale currentLanguage = LocalisationManager.CurrentLanguage;
			if (GorillaComputer.localisedTextCacheLocale != currentLanguage)
			{
				GorillaComputer.localisedTextCache.Clear();
				GorillaComputer.localisedTextCacheLocale = currentLanguage;
			}
			string text;
			if (key != null && GorillaComputer.localisedTextCache.TryGetValue(key, out text))
			{
				return text;
			}
			string text2;
			if (!LocalisationManager.TryGetKeyForCurrentLocale(key, out text2, fallback))
			{
				return text2;
			}
			if (key != null)
			{
				GorillaComputer.localisedTextCache[key] = text2;
			}
			return text2;
		}

		private void InitializeLanguageState()
		{
			this._previousLocalisationSetting = LocalisationManager.CurrentLanguage;
			LocalisationManager.RegisterOnLanguageChanged(new Action(this.OnLanguageChanged));
		}

		private void LanguageScreen()
		{
			this.screenText.Set(this.GetLocalisedLanguageScreen());
		}

		private void ProcessLanguageState(GorillaKeyboardBindings buttonPressed)
		{
			int num;
			if (!buttonPressed.FromNumberBindingToInt(out num))
			{
				return;
			}
			Locale locale;
			if (!LocalisationManager.TryGetLocaleBinding(num, out locale))
			{
				return;
			}
			LocalisationManager.Instance.OnLanguageButtonPressed(locale.Identifier.Code, true);
			this.RefreshFunctionNames();
		}

		private void OnLanguageChanged()
		{
			if (this._previousLocalisationSetting == LocalisationManager.CurrentLanguage)
			{
				Debug.Log("[LOCALISATION::GORILLA_COMPUTER] Language changed, but no different to previous setting [" + this._previousLocalisationSetting.ToString() + "]");
				return;
			}
			this._previousLocalisationSetting = LocalisationManager.CurrentLanguage;
			this.RefreshFunctionNames();
		}

		private void RefreshFunctionNames()
		{
			this.FunctionNames.Clear();
			this.functionListTextDirty = true;
			this.FunctionsCount = this.OrderList.Count;
			this.highestCharacterCount = int.MinValue;
			this.OrderList.ForEach(delegate(GorillaComputer.StateOrderItem s)
			{
				string name = s.GetName();
				if (name.Length > this.highestCharacterCount)
				{
					this.highestCharacterCount = name.Length;
				}
				this.FunctionNames.Add(name);
			});
			for (int i = 0; i < this.FunctionsCount; i++)
			{
				int num = this.highestCharacterCount - this.FunctionNames[i].Length;
				for (int j = 0; j < num; j++)
				{
					List<string> functionNames = this.FunctionNames;
					int num2 = i;
					functionNames[num2] += " ";
				}
			}
		}

		private const string VERSION_MISMATCH_KEY = "VERSION_MISMATCH";

		private const string CONNECTION_ISSUE_KEY = "CONNECTION_ISSUE";

		private const string NO_CONNECTION_KEY = "NO_CONNECTION";

		private const string STARTUP_INTRO_KEY = "STARTUP_INTRO";

		private const string STARTUP_PLAYERS_ONLINE_KEY = "STARTUP_PLAYERS_ONLINE";

		private const string STARTUP_USERS_BANNED_KEY = "STARTUP_USERS_BANNED";

		private const string STARTUP_PRESS_KEY_KEY = "STARTUP_PRESS_KEY";

		private const string STARTUP_MANAGED_KEY = "STARTUP_MANAGED";

		private const string COLOR_SELECT_INTRO_KEY = "COLOR_SELECT_INTRO";

		private const string COLOR_RED_KEY = "COLOR_RED";

		private const string COLOR_GREEN_KEY = "COLOR_GREEN";

		private const string COLOR_BLUE_KEY = "COLOR_BLUE";

		private const string ROOM_INTRO_KEY = "ROOM_INTRO";

		private const string ROOM_OPTION_KEY = "ROOM_OPTION";

		private const string ROOM_TEXT_CURRENT_ROOM_KEY = "ROOM_TEXT_CURRENT_ROOM";

		private const string PLAYERS_IN_ROOM_KEY = "PLAYERS_IN_ROOM";

		private const string NOT_IN_ROOM_KEY = "NOT_IN_ROOM";

		private const string PLAYERS_ONLINE_KEY = "PLAYERS_ONLINE";

		private const string ROOM_TO_JOIN_KEY = "ROOM_TO_JOIN";

		private const string ROOM_FULL_KEY = "ROOM_FULL";

		private const string ROOM_JOIN_NOT_ALLOWED_KEY = "ROOM_JOIN_NOT_ALLOWED";

		private const string NAME_SCREEN_KEY = "NAME_SCREEN";

		private const string CURRENT_NAME_KEY = "CURRENT_NAME";

		private const string NEW_NAME_KEY = "NEW_NAME";

		private const string NAME_CHECK_RATE_LIMITED_KEY = "NAME_CHECK_RATE_LIMITED";

		private const string TURN_SCREEN_KEY = "TURN_SCREEN";

		private const string TURN_SCREEN_TURNING_SPEED_KEY = "TURN_SCREEN_TURNING_SPEED";

		private const string TURN_SCREEN_TURN_TYPE_KEY = "TURN_SCREEN_TURN_TYPE";

		private const string TURN_SCREEN_TURN_SPEED_KEY = "TURN_SCREEN_TURN_SPEED";

		private const string TURN_TYPE_SNAP_TURN_KEY = "TURN_TYPE_SNAP_TURN";

		private const string TURN_TYPE_SMOOTH_TURN_KEY = "TURN_TYPE_SMOOTH_TURN";

		private const string TURN_TYPE_NO_TURN_KEY = "TURN_TYPE_NO_TURN";

		private const string QUEUE_SCREEN_KEY = "QUEUE_SCREEN";

		private const string BEAT_OBSTACLE_COURSE_KEY = "BEAT_OBSTACLE_COURSE";

		private const string COMPETITIVE_DESC_KEY = "COMPETITIVE_DESC";

		private const string QUEUE_SCREEN_ALL_QUEUES_KEY = "QUEUE_SCREEN_ALL_QUEUES";

		private const string QUEUE_SCREEN_DEFAULT_QUEUES_KEY = "QUEUE_SCREEN_DEFAULT_QUEUES";

		private const string CURRENT_QUEUE_KEY = "CURRENT_QUEUE";

		private const string DEFAULT_QUEUE_KEY = "DEFAULT_QUEUE";

		private const string MINIGAMES_QUEUE_KEY = "MINIGAMES_QUEUE";

		private const string COMPETITIVE_QUEUE_KEY = "COMPETITIVE_QUEUE";

		private const string MIC_SCREEN_OPTIONS_KEY = "MIC_SCREEN_OPTIONS";

		private const string MIC_SCREEN_CURRENT_KEY = "MIC_SCREEN_CURRENT";

		private const string MIC_SCREEN_PUSH_TO_MUTE_TOOLTIP_KEY = "MIC_SCREEN_PUSH_TO_MUTE_TOOLTIP";

		private const string MIC_SCREEN_MIC_DISABLED_KEY = "MIC_SCREEN_MIC_DISABLED";

		private const string MIC_SCREEN_NO_MIC_KEY = "MIC_SCREEN_NO_MIC";

		private const string MIC_SCREEN_NO_PERMISSIONS_KEY = "MIC_SCREEN_NO_PERMISSIONS";

		private const string MIC_SCREEN_PUSH_TO_TALK_TOOLTIP_KEY = "MIC_SCREEN_PUSH_TO_TALK_TOOLTIP";

		private const string MIC_SCREEN_INPUT_TEST_LABEL_KEY = "MIC_SCREEN_INPUT_TEST_LABEL";

		private const string MIC_SCREEN_INPUT_TEST_NO_MIC_KEY = "MIC_SCREEN_INPUT_TEST_NO_MIC";

		private const string PUSH_TO_TALK_MIC_KEY = "PUSH_TO_TALK_MIC";

		private const string PUSH_TO_MUTE_MIC_KEY = "PUSH_TO_MUTE_MIC";

		private const string OPEN_MIC_KEY = "OPEN_MIC";

		private const string AUTOMOD_SCREEN_INTRO_KEY = "AUTOMOD_SCREEN_INTRO";

		private const string AUTOMOD_SCREEN_OPTIONS_KEY = "AUTOMOD_SCREEN_OPTIONS";

		private const string AUTOMOD_SCREEN_CURRENT_KEY = "AUTOMOD_SCREEN_CURRENT";

		private const string AUTOMOD_AGGRESSIVE_KEY = "AUTOMOD_AGGRESSIVE";

		private const string AUTOMOD_MODERATE_KEY = "AUTOMOD_MODERATE";

		private const string AUTOMOD_OFF_KEY = "AUTOMOD_OFF";

		private const string TRUE_KEY = "TRUE";

		private const string FALSE_KEY = "FALSE";

		private const string VOICE_CHAT_SCREEN_INTRO_KEY = "VOICE_CHAT_SCREEN_INTRO";

		private const string VOICE_CHAT_SCREEN_OPTIONS_KEY = "VOICE_CHAT_SCREEN_OPTIONS";

		private const string VOICE_CHAT_SCREEN_CURRENT_KEY = "VOICE_CHAT_SCREEN_CURRENT";

		private const string VOICE_OPTION_HUMAN_KEY = "VOICE_OPTION_HUMAN";

		private const string VOICE_OPTION_MONKE_KEY = "VOICE_OPTION_MONKE";

		private const string VOICE_OPTION_OFF_KEY = "VOICE_OPTION_OFF";

		private const string VISUALS_SCREEN_INTRO_KEY = "VISUALS_SCREEN_INTRO";

		private const string VISUALS_SCREEN_OPTIONS_KEY = "VISUALS_SCREEN_OPTIONS";

		private const string VISUALS_SCREEN_CURRENT_KEY = "VISUALS_SCREEN_CURRENT";

		private const string VISUALS_SCREEN_VOLUME_KEY = "VISUALS_SCREEN_VOLUME";

		private const string TIME_SCREEN_KEY = "TIME_SCREEN";

		private const string PLATFORM_STEAM_KEY = "PLATFORM_STEAM";

		private const string PLATFORM_QUEST_KEY = "PLATFORM_QUEST";

		private const string PLATFORM_PSVR_KEY = "PLATFORM_PSVR";

		private const string PLATFORM_PICO_KEY = "PLATFORM_PICO";

		private const string PLATFORM_OCULUS_PC_KEY = "PLATFORM_OCULUS_PC";

		private const string SUPPORT_SCREEN_INTRO_KEY = "SUPPORT_SCREEN_INTRO";

		private const string SUPPORT_SCREEN_DETAILS_PLAYER_ID_KEY = "SUPPORT_SCREEN_DETAILS_PLAYERID";

		private const string SUPPORT_SCREEN_DETAILS_VERSION_KEY = "SUPPORT_SCREEN_DETAILS_VERSION";

		private const string SUPPORT_SCREEN_DETAILS_PLATFORM_KEY = "SUPPORT_SCREEN_DETAILS_PLATFORM";

		private const string SUPPORT_SCREEN_DETAILS_BUILD_DATE_KEY = "SUPPORT_SCREEN_DETAILS_BUILD_DATE";

		private const string SUPPORT_SCREEN_DETAILS_MOTHERSHIP_SESSION_ID_KEY = "SUPPORT_SCREEN_DETAILS_MOTHERSHIP_SESSION_ID";

		private const string SUPPORT_SCREEN_INITIAL_KEY = "SUPPORT_SCREEN_INITIAL";

		private const string SUPPORT_SCREEN_INITIAL_WARNING_KEY = "SUPPORT_SCREEN_INITIAL_WARNING";

		private const string OCULUS_BUILD_CODE_KEY = "OCULUS_BUILD_CODE";

		private const string LOADING_SCREEN_KEY = "LOADING_SCREEN";

		private const string WARNING_SCREEN_KEY = "WARNING_SCREEN";

		private const string WARNING_SCREEN_CONFIRMATION_KEY = "WARNING_SCREEN_CONFIRMATION";

		private const string WARNING_SCREEN_TYPE_YES_KEY = "WARNING_SCREEN_TYPE_YES";

		private const string COMPUTER_KEYBOARD_DELETE_KEY = "COMPUTER_KEYBOARD_DELETE";

		private const string COMPUTER_KEYBOARD_ENTER_KEY = "COMPUTER_KEYBOARD_ENTER";

		private const string COMPUTER_KEYBOARD_OPTION1_KEY = "COMPUTER_KEYBOARD_OPTION1";

		private const string COMPUTER_KEYBOARD_OPTION2_KEY = "COMPUTER_KEYBOARD_OPTION2";

		private const string COMPUTER_KEYBOARD_OPTION3_KEY = "COMPUTER_KEYBOARD_OPTION3";

		private const string WARNING_SCREEN_YES_INPUT_KEY = "WARNING_SCREEN_YES_INPUT";

		private const string GROUP_SCREEN_ENTER_PARTY_KEY = "GROUP_SCREEN_ENTER_PARTY";

		private const string GROUP_SCREEN_ENTER_NOPARTY_KEY = "GROUP_SCREEN_ENTER_NOPARTY";

		private const string GROUP_SCREEN_CANNOT_JOIN_KEY = "GROUP_SCREEN_CANNOT_JOIN";

		private const string GROUP_SCREEN_ACTIVE_ZONES_KEY = "GROUP_SCREEN_ACTIVE_ZONES";

		private const string GROUP_SCREEN_DESTINATIONS_KEY = "GROUP_SCREEN_DESTINATIONS";

		private const string NAME_SCREEN_TOGGLE_NAMETAGS_KEY = "NAME_SCREEN_TOGGLE_NAMETAGS";

		private const string NAME_SCREEN_KID_PROHIBITED_VERB_KEY = "NAME_SCREEN_KID_PROHIBITED_VERB";

		private const string NAME_SCREEN_DISABLED_KEY = "NAME_SCREEN_DISABLED";

		private const string ON_KEY = "ON_KEY";

		private const string OFF_KEY = "OFF_KEY";

		private const string KID_PROHIBITED_MESSAGE_KEY = "KID_PROHIBITED_MESSAGE";

		private const string KID_PERMISSION_NEEDED_KEY = "KID_PERMISSION_NEEDED";

		private const string KID_WAITING_PERMISSION_KEY = "KID_WAITING_PERMISSION";

		private const string KID_REFRESH_PERMISSIONS_KEY = "KID_REFRESH_PERMISSIONS";

		private const string KID_CHECK_AGAIN_COOLDOWN_KEY = "KID_CHECK_AGAIN_COOLDOWN";

		private const string STARTUP_TROOP_TEXT_KEY = "STARTUP_TROOP_TEXT";

		private const string ROOM_GROUP_TRAVEL_KEY = "ROOM_GROUP_TRAVEL";

		private const string ROOM_PARTY_WARNING_KEY = "ROOM_PARTY_WARNING";

		private const string ROOM_GAME_LABEL_KEY = "ROOM_GAME_LABEL";

		private const string ROOM_SCREEN_KID_PROHIBITED_VERB_KEY = "ROOM_SCREEN_KID_PROHIBITED_VERB";

		private const string ROOM_SCREEN_DISABLED_KEY = "ROOM_SCREEN_DISABLED";

		private const string REDEMPTION_INTRO_KEY = "REDEMPTION_INTRO";

		private const string REDEMPTION_CODE_LABEL_KEY = "REDEMPTION_CODE_LABEL";

		private const string REDEMPTION_CODE_INVALID_KEY = "REDEMPTION_CODE_INVALID";

		private const string REDEMPTION_CODE_VALIDATING_KEY = "REDEMPTION_CODE_VALIDATING";

		private const string REDEMPTION_CODE_ALREADY_USED_KEY = "REDEMPTION_CODE_ALREADY_USED";

		private const string REDEMPTION_CODE_TOO_EARLY_KEY = "REDEMPTION_CODE_TOO_EARLY";

		private const string REDEMPTION_CODE_TOO_LATE_KEY = "REDEMPTION_CODE_TOO_LATE";

		private const string REDEMPTION_CODE_ALREADY_GRANTED_KEY = "REDEMPTION_CODE_ALREADY_GRANTED";

		private const string REDEMPTION_CODE_SUCCESS_KEY = "REDEMPTION_CODE_SUCCESS";

		private const string LIMITED_ONLINE_FUNC_KEY = "LIMITED_ONLINE_FUNC";

		private const string CURRENT_MODE_KEY = "CURRENT_MODE";

		private const string SUPPORT_META_ACCOUNT_TYPE_KEY = "SUPPORT_META_ACCOUNT_TYPE";

		private const string SUPPORT_FINAL_QUEST_ONE_KEY = "SUPPORT_FINAL_QUEST_ONE";

		private const string SUPPORT_KID_ACCOUNT_TYPE_KEY = "SUPPORT_KID_ACCOUNT_TYPE";

		private const string VOICE_SCREEN_KID_PROHIBITED_VERB_KEY = "VOICE_SCREEN_KID_PROHIBITED_VERB";

		private const string VOICE_SCREEN_DISABLED_KEY = "VOICE_SCREEN_DISABLED";

		private const string MIC_SCREEN_GUARDIAN_FEATURE_DESC_KEY = "MIC_SCREEN_GUARDIAN_FEATURE_DESC";

		private const string VOICE_SCREEN_KID_CURRENT_VOICE_KEY = "VOICE_SCREEN_KID_CURRENT_VOICE";

		private const string TROOP_SCREEN_INTRO_KEY = "TROOP_SCREEN_INTRO";

		private const string TROOP_SCREEN_INSTRUCTIONS_KEY = "TROOP_SCREEN_INSTRUCTIONS";

		private const string TROOP_SCREEN_CURRENT_TROOP_KEY = "TROOP_SCREEN_CURRENT_TROOP";

		private const string TROOP_SCREEN_IN_QUEUE_KEY = "TROOP_SCREEN_IN_QUEUE";

		private const string TROOP_SCREEN_PLAYERS_IN_TROOP_KEY = "TROOP_SCREEN_PLAYERS_IN_TROOP";

		private const string TROOP_SCREEN_DEFAULT_QUEUE_KEY = "TROOP_SCREEN_DEFAULT_QUEUE";

		private const string TROOP_SCREEN_CURRENT_QUEUE_KEY = "TROOP_SCREEN_CURRENT_QUEUE";

		private const string TROOP_SCREEN_TROOP_QUEUE_KEY = "TROOP_SCREEN_TROOP_QUEUE";

		private const string TROOP_SCREEN_LEAVE_KEY = "TROOP_SCREEN_LEAVE";

		private const string TROOP_SCREEN_NOT_IN_TROOP_KEY = "TROOP_SCREEN_NOT_IN_TROOP";

		private const string TROOP_SCREEN_JOIN_TROOP_KEY = "TROOP_SCREEN_JOIN_TROOP";

		private const string TROOP_SCREEN_KID_PROHIBITED_VERB_KEY = "TROOP_SCREEN_KID_PROHIBITED_VERB";

		private const string TROOP_SCREEN_DISABLED_KEY = "TROOP_SCREEN_DISABLED";

		private const string TROOP_SCREEN_KID_DESC_KEY = "TROOP_SCREEN_KID_DESC";

		private const bool HIDE_SCREENS = false;

		public const string NAMETAG_PLAYER_PREF_KEY = "nameTagsOn";

		[OnEnterPlay_SetNull]
		public static volatile GorillaComputer instance;

		[OnEnterPlay_Set(false)]
		public static bool hasInstance = false;

		[OnEnterPlay_SetNull]
		private static Action<bool> onNametagSettingChangedAction;

		private bool tryGetTimeAgain;

		public Material unpressedMaterial;

		public Material pressedMaterial;

		public string offlineTextInitialString;

		public GorillaText screenText;

		public GorillaText functionSelectText;

		[Tooltip("Monospaced font the terminals use for the start and failure screens, so their border and face line up")]
		public TMP_FontAsset monospaceScreenFont;

		private readonly GorillaComputer.CachedLocalisedText _versionMismatchText = new GorillaComputer.CachedLocalisedText("VERSION_MISMATCH", "PLEASE UPDATE TO THE LATEST VERSION OF GORILLA TAG. YOU'RE ON AN OLD VERSION. FEEL FREE TO RUN AROUND, BUT YOU WON'T BE ABLE TO PLAY WITH ANYONE ELSE.", "Version Mismatch");

		private readonly GorillaComputer.CachedLocalisedText _unableToConnectText = new GorillaComputer.CachedLocalisedText("CONNECTION_ISSUE", "UNABLE TO CONNECT TO THE INTERNET. PLEASE CHECK YOUR CONNECTION AND RESTART THE GAME.", "Connection Issue");

		public Material wrongVersionMaterial;

		public MeshRenderer computerScreenRenderer;

		public long startupMillis;

		public DateTime startupTime;

		public GameModeType lastPressedGameModeType;

		public string lastPressedGameMode;

		public WatchableStringSO currentGameMode;

		public WatchableStringSO currentGameModeText;

		public int includeUpdatedServerSynchTest;

		public PhotonNetworkController networkController;

		public float updateCooldown = 1f;

		private float defaultUpdateCooldown;

		private float micUpdateCooldown = 0.01f;

		public float lastUpdateTime;

		public bool isConnectedToMaster;

		public bool internetFailure;

		public bool limitOnlineScreens;

		[Header("State vars")]
		public bool initialized;

		public List<GorillaComputer.StateOrderItem> OrderList = new List<GorillaComputer.StateOrderItem>
		{
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Room),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Name),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Language, "Lang"),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Turn),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Mic),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Queue),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Troop),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Group),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Voice),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.AutoMute, "Automod"),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Visuals, "Items"),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Credits),
			new GorillaComputer.StateOrderItem(GorillaComputer.ComputerState.Support)
		};

		public string Pointer = "<-";

		public int highestCharacterCount;

		public List<string> FunctionNames = new List<string>();

		public int FunctionsCount;

		[Tooltip("Pages shown at once in the terminals' function (sidebar) text. When set, the pages move down a line and the list scrolls, with the scroll indicators on their own lines above and below the pages (blank when the first/last page is visible), so the text needs room for this + 2 lines. 0 shows every page with no indicator lines.")]
		public int MaxVisibleFunctions;

		[Tooltip("Moving up past the first page goes to the last page and down past the last goes to the first. Off stops at the ends.")]
		public bool LoopFunctionSelection = true;

		public string ScrollUpIndicator = "^";

		public string ScrollDownIndicator = "v";

		private int _functionScrollOffset;

		[Header("Room vars")]
		public string roomToJoin;

		public bool roomFull;

		public bool roomNotAllowed;

		[Header("Mic vars")]
		public string pttType;

		private GorillaSpeakerLoudness speakerLoudness;

		private float micInputTestTimer;

		private float lastMicInputTestTime;

		public float micInputTestTimerThreshold = 10f;

		private const float MicAvailabilityCheckInterval = 1f;

		private float lastMicAvailabilityCheckTime = float.MinValue;

		private bool micPermissionGranted = true;

		private bool micDeviceFound = true;

		[Header("Automute vars")]
		public string autoMuteType;

		[Header("Queue vars")]
		public string currentQueue;

		public bool allowedInCompetitive;

		[Header("Group Vars")]
		public string groupMapJoin;

		public int groupMapJoinIndex;

		public GorillaFriendCollider friendJoinCollider;

		[Header("Troop vars")]
		public string troopName;

		public bool troopQueueActive;

		public string troopToJoin;

		private bool rememberTroopQueueState;

		[Header("Join Triggers")]
		public Dictionary<string, GorillaNetworkJoinTrigger> primaryTriggersByZone = new Dictionary<string, GorillaNetworkJoinTrigger>();

		public string voiceChatOn;

		public string buildDate;

		public string buildCode;

		[Header("Cosmetics")]
		public bool disableParticles;

		public float instrumentVolume;

		[Header("Subs")]
		public bool iobtMode;

		public bool isSubscribed;

		[Header("Credits")]
		public CreditsView creditsView;

		[Header("Handedness")]
		public bool leftHanded;

		[Header("Name State vars")]
		public string savedName;

		public string currentName;

		public TextAsset exactOneWeekFile;

		public TextAsset anywhereOneWeekFile;

		public TextAsset anywhereTwoWeekFile;

		private List<GorillaComputer.ComputerState> _filteredStates = new List<GorillaComputer.ComputerState>();

		private List<GorillaComputer.StateOrderItem> _activeOrderList = new List<GorillaComputer.StateOrderItem>();

		private Stack<GorillaComputer.ComputerState> stateStack = new Stack<GorillaComputer.ComputerState>();

		private GorillaComputer.ComputerState currentComputerState;

		private GorillaComputer.ComputerState previousComputerState;

		private int currentStateIndex;

		private int usersBanned;

		private float redValue;

		private float blueValue;

		private float greenValue;

		private int colorCursorLine;

		private string warningConfirmationInputString = string.Empty;

		private bool displaySupport;

		private string[] exactOneWeek;

		private string[] anywhereOneWeek;

		private string[] anywhereTwoWeek;

		private bool nameCheckRateLimited;

		private GorillaComputer.RedemptionResult redemptionResult;

		private string redemptionCode = string.Empty;

		private bool playerInVirtualStump;

		private string virtualStumpRoomPrepend = "";

		private string virtualStumpRoomModePrefix = "C";

		private WaitForSeconds waitLoadingDotStep = new WaitForSeconds(0.5f);

		private Coroutine LoadingRoutine;

		private List<string> topTroops = new List<string>();

		private bool hasRequestedInitialTroopPopulation;

		private int currentTroopPopulation = -1;

		private List<string> topVstumpMaps = new List<string>();

		private float lastCheckedWifi;

		private float checkIfDisconnectedSeconds = 10f;

		private float checkIfConnectedSeconds = 1f;

		private bool didInitializeGameMode;

		private static int sessionCount = -1;

		private const bool k_debug_shouldResetSessionCount = false;

		private const bool k_debug_shouldResetGameMode = false;

		private const string k_sessionCountKey = "sessionCount";

		internal const GameModeType k_defaultGameMode = GameModeType.SuperInfect;

		internal const GameModeType k_noobGameMode = GameModeType.Infection;

		private float troopPopulationCheckCooldown = 3f;

		private float nextPopulationCheckTime;

		private bool functionListTextDirty = true;

		private int functionListTextIndex = -1;

		private int functionListTextMaxVisible = -1;

		private string generalFailureText;

		public Action OnServerTimeUpdated;

		private static readonly Color OptionTextHighlightColor = Color.yellow;

		private static readonly bool optionKeyBodyColorsEnabled = false;

		private static readonly bool functionKeyColorsEnabled = false;

		public static readonly Color FunctionKeyColor = new Color(0.45f, 0.44f, 0.42f, 1f);

		public static readonly Color FunctionKeyTextColor = Color.white;

		private static readonly Color Option1Color = Color.green;

		private static readonly Color Option2Color = Color.cyan;

		private static readonly Color Option3Color = Color.yellow;

		private static readonly Color Option4Color = Color.magenta;

		private static readonly Color TurnSnapColor = GorillaComputer.Option1Color;

		private static readonly Color TurnSmoothColor = GorillaComputer.Option2Color;

		private static readonly Color TurnNoTurnColor = GorillaComputer.Option3Color;

		private static readonly Color MicAllChatColor = GorillaComputer.Option1Color;

		private static readonly Color MicPushToTalkColor = GorillaComputer.Option2Color;

		private static readonly Color MicPushToMuteColor = GorillaComputer.Option3Color;

		private static readonly Color VoiceHumanColor = GorillaComputer.Option1Color;

		private static readonly Color VoiceMonkeColor = GorillaComputer.Option2Color;

		private static readonly Color VoiceMuteAllColor = GorillaComputer.Option4Color;

		private static readonly Color AutomodAggressiveColor = GorillaComputer.Option1Color;

		private static readonly Color AutomodModerateColor = GorillaComputer.Option2Color;

		private static readonly Color AutomodOffColor = GorillaComputer.Option3Color;

		private static readonly Color RoomDisconnectColor = GorillaComputer.Option1Color;

		private static readonly Color NameNametagsColor = GorillaComputer.Option1Color;

		private static readonly Color QueueDefaultColor = GorillaComputer.Option1Color;

		private static readonly Color QueueMinigamesColor = GorillaComputer.Option2Color;

		private static readonly Color QueueCompetitiveColor = GorillaComputer.Option3Color;

		private static readonly Color ItemsParticlesOnColor = GorillaComputer.Option1Color;

		private static readonly Color ItemsParticlesOffColor = GorillaComputer.Option2Color;

		private static readonly Color ItemsIobtColor = GorillaComputer.Option3Color;

		private static readonly Color ItemsGoldNameTagColor = GorillaComputer.Option4Color;

		private static readonly Color TroopQueueColor = GorillaComputer.Option1Color;

		private static readonly Color TroopDefaultQueueColor = GorillaComputer.Option2Color;

		private static readonly Color TroopLeaveColor = GorillaComputer.Option4Color;

		private static readonly Dictionary<GorillaComputer.ComputerState, Dictionary<GorillaKeyboardBindings, Color>> pageKeyLabelColors = new Dictionary<GorillaComputer.ComputerState, Dictionary<GorillaKeyboardBindings, Color>>
		{
			{
				GorillaComputer.ComputerState.Turn,
				new Dictionary<GorillaKeyboardBindings, Color>
				{
					{
						GorillaKeyboardBindings.option1,
						GorillaComputer.TurnSnapColor
					},
					{
						GorillaKeyboardBindings.option2,
						GorillaComputer.TurnSmoothColor
					},
					{
						GorillaKeyboardBindings.option3,
						GorillaComputer.TurnNoTurnColor
					}
				}
			},
			{
				GorillaComputer.ComputerState.Mic,
				new Dictionary<GorillaKeyboardBindings, Color>
				{
					{
						GorillaKeyboardBindings.option1,
						GorillaComputer.MicAllChatColor
					},
					{
						GorillaKeyboardBindings.option2,
						GorillaComputer.MicPushToTalkColor
					},
					{
						GorillaKeyboardBindings.option3,
						GorillaComputer.MicPushToMuteColor
					}
				}
			},
			{
				GorillaComputer.ComputerState.Voice,
				new Dictionary<GorillaKeyboardBindings, Color>
				{
					{
						GorillaKeyboardBindings.option1,
						GorillaComputer.VoiceHumanColor
					},
					{
						GorillaKeyboardBindings.option2,
						GorillaComputer.VoiceMonkeColor
					},
					{
						GorillaKeyboardBindings.option4,
						GorillaComputer.VoiceMuteAllColor
					}
				}
			},
			{
				GorillaComputer.ComputerState.AutoMute,
				new Dictionary<GorillaKeyboardBindings, Color>
				{
					{
						GorillaKeyboardBindings.option1,
						GorillaComputer.AutomodAggressiveColor
					},
					{
						GorillaKeyboardBindings.option2,
						GorillaComputer.AutomodModerateColor
					},
					{
						GorillaKeyboardBindings.option3,
						GorillaComputer.AutomodOffColor
					}
				}
			},
			{
				GorillaComputer.ComputerState.Room,
				new Dictionary<GorillaKeyboardBindings, Color> { 
				{
					GorillaKeyboardBindings.option1,
					GorillaComputer.RoomDisconnectColor
				} }
			},
			{
				GorillaComputer.ComputerState.Name,
				new Dictionary<GorillaKeyboardBindings, Color> { 
				{
					GorillaKeyboardBindings.option1,
					GorillaComputer.NameNametagsColor
				} }
			},
			{
				GorillaComputer.ComputerState.Queue,
				new Dictionary<GorillaKeyboardBindings, Color>
				{
					{
						GorillaKeyboardBindings.option1,
						GorillaComputer.QueueDefaultColor
					},
					{
						GorillaKeyboardBindings.option2,
						GorillaComputer.QueueMinigamesColor
					},
					{
						GorillaKeyboardBindings.option3,
						GorillaComputer.QueueCompetitiveColor
					}
				}
			},
			{
				GorillaComputer.ComputerState.Visuals,
				new Dictionary<GorillaKeyboardBindings, Color>
				{
					{
						GorillaKeyboardBindings.option1,
						GorillaComputer.ItemsParticlesOnColor
					},
					{
						GorillaKeyboardBindings.option2,
						GorillaComputer.ItemsParticlesOffColor
					},
					{
						GorillaKeyboardBindings.option3,
						GorillaComputer.ItemsIobtColor
					},
					{
						GorillaKeyboardBindings.option4,
						GorillaComputer.ItemsGoldNameTagColor
					}
				}
			},
			{
				GorillaComputer.ComputerState.Troop,
				new Dictionary<GorillaKeyboardBindings, Color>
				{
					{
						GorillaKeyboardBindings.option1,
						GorillaComputer.TroopQueueColor
					},
					{
						GorillaKeyboardBindings.option2,
						GorillaComputer.TroopDefaultQueueColor
					},
					{
						GorillaKeyboardBindings.option4,
						GorillaComputer.TroopLeaveColor
					}
				}
			}
		};

		[OnEnterPlay_SetNull]
		private static Action onKeyLabelColorsChanged;

		private static bool optionTextAndKeyColorsEnabled = true;

		private GorillaComputer.ComputerState? keyLabelColorsState;

		private bool keyLabelColorsFailed;

		private ulong keyLabelColorsActiveKeys;

		private static readonly Regex sentenceEnd = new Regex("(?<=[.!?。！？])\\s*", RegexOptions.Compiled);

		private static readonly Regex optionNumber = new Regex("((?:(?![\u3040-ゟ一-鿿])\\p{L})+)[\\s\u00a0]?(\\d+)", RegexOptions.Compiled);

		private static readonly string[] numberKeysPhrases = new string[] { "NUMBER KEYS", "ZIFFERNTASTEN", "NUMMERNTASTEN", "TECLAS NUMÉRICAS", "TOUCHES NUMÉRIQUES", "数字キー" };

		private static readonly string[] enterKeyPhrases = new string[] { "ENTER", "EINGABE", "ENTRAR", "ENTRÉE" };

		private static readonly string[] volumeRangePhrases = new string[] { "1-10", "1 BIS 10", "1～10" };

		private static readonly string[] calibrateKeyPhrase = new string[] { "Q" };

		private static readonly string[] resetKeyPhrase = new string[] { "DELETE" };

		private static readonly Regex numberedEntry = new Regex("(?<![\\w])(\\d+)\\s?[:)]", RegexOptions.Compiled);

		private static readonly Dictionary<string, string> coloredSentencesCache = new Dictionary<string, string>();

		private const string MAIL_UNAVAILABLE_TITLE_KEY = "MAIL_UNAVAILABLE_TITLE";

		private const string MAIL_UNAVAILABLE_KEY = "MAIL_UNAVAILABLE";

		private const string MAIL_MESSAGE_NUMBER_KEY = "MAIL_MESSAGE_NUMBER";

		private const string MAIL_PAGE_NUMBER_KEY = "MAIL_PAGE_NUMBER";

		private const string MAIL_SENT_KEY = "MAIL_SENT";

		private const string MAIL_SUBJECT_KEY = "MAIL_SUBJECT";

		private const string MAIL_END_KEY = "MAIL_END";

		private const string MAIL_NEXT_HINT_KEY = "MAIL_NEXT_HINT";

		private const string MAIL_PAGE_HINT_KEY = "MAIL_PAGE_HINT";

		private const string MAIL_EXIT_HINT_KEY = "MAIL_EXIT_HINT";

		private const string MAIL_CHECKOUT_IN_PROGRESS_KEY = "MAIL_CHECKOUT_IN_PROGRESS";

		private const string MAIL_CHECKOUT_SUCCESS_KEY = "MAIL_CHECKOUT_SUCCESS";

		private const string MAIL_CHECKOUT_CANCEL_KEY = "MAIL_CHECKOUT_CANCEL";

		private const string MAIL_CHECKOUT_FAIL_KEY = "MAIL_CHECKOUT_FAIL";

		private const string MAIL_CHECKOUT_ALREADY_SUBSCRIBED_KEY = "MAIL_CHECKOUT_ALREADY_SUBSCRIBED";

		private const string MAIL_CHECKOUT_BUSY_KEY = "MAIL_CHECKOUT_BUSY";

		private const string MAIL_CHECKOUT_UNAVAILABLE_KEY = "MAIL_CHECKOUT_UNAVAILABLE";

		private const string MAIL_STEAM_WARNING_TITLE_KEY = "MAIL_STEAM_WARNING_TITLE";

		private const string MAIL_STEAM_WARNING_KEY = "MAIL_STEAM_WARNING";

		private const string MAIL_CONTINUE_HINT_KEY = "MAIL_CONTINUE_HINT";

		private const string MessagesScreenContext = "Messages Screen";

		private const string MailHeader = "BANAN@MAIL =";

		private static readonly string[][] mailHintKeyPhrases = new string[][]
		{
			new string[] { "BANANA" },
			new string[] { "UP/DOWN" },
			new string[] { "DELETE" },
			new string[] { "OPTION 1" }
		};

		private static readonly string[] MailEndBanana = new string[] { "                  *", "                   #*", "                   # #", "                   #  *", "                  #  #", "                 *  #", "                # #", "                #*" };

		private int mailIndex;

		private int mailPage;

		private int mailPageCount = 1;

		private GorillaComputer.MailCheckoutState mailCheckoutState;

		private FanClubCheckout.Result mailCheckoutResult;

		private bool mailCheckoutResultSeen;

		private readonly List<string> mailContentLines = new List<string>();

		private readonly List<string> mailHintLines = new List<string>();

		private readonly StringBuilder mailScreen = new StringBuilder();

		private const char MailKeepTogetherSpace = '\u001f';

		private static readonly string[] mailSinglePhrase = new string[1];

		private const bool AllowRoomInRankedOnBeta = false;

		private static readonly GorillaKeyboardBindings[] SnakeSecretCode = new GorillaKeyboardBindings[]
		{
			GorillaKeyboardBindings.option4,
			GorillaKeyboardBindings.option4,
			GorillaKeyboardBindings.option4
		};

		private const char SnakeBorderChar = '#';

		private const char SnakeBodyChar = '■';

		private const char SnakePelletChar = 'O';

		private const string SnakePelletString = "O";

		private const char SnakeWallChar = 'X';

		private static readonly Color SnakePelletColor = Color.yellow;

		private static readonly Color SnakeWallColor = Color.red;

		private static readonly string SnakeWallString = "<color=#" + ColorUtility.ToHtmlStringRGB(GorillaComputer.SnakeWallColor) + ">X</color>";

		private static readonly Color SnakeDeadColor = Color.red;

		private static readonly string SnakeDeadColorTag = "<color=#" + ColorUtility.ToHtmlStringRGB(GorillaComputer.SnakeDeadColor) + ">";

		private static readonly string[] SnakeBestScorePrefs = new string[] { "snakeBestScore", "snakeHardBestScore" };

		private static readonly string[] SnakeDifficultyNames = new string[] { "NORMAL", "HARD" };

		private const int SnakeHardPelletsPerWall = 2;

		private const int SnakeHardDoubleWallScore = 50;

		private const int SnakeWallClearSteps = 5;

		private const float SnakeRestartDelay = 0.5f;

		private const int SnakeColumns = 42;

		[Header("Snake")]
		[Tooltip("Seconds per snake step at the start of a game")]
		public float SnakeStartStepTime = 0.35f;

		[Tooltip("Each pellet eaten multiplies the step time by this, so the snake speeds up")]
		public float SnakeStepTimeMultiplier = 0.93f;

		[Tooltip("Fastest the snake gets, in seconds per step")]
		public float SnakeMinStepTime = 0.07f;

		[Tooltip("Hard mode starts this many times faster than normal (the start step time is divided by this)")]
		public float SnakeHardStartSpeedMultiplier = 1.5f;

		[Tooltip("Hard mode's step time multiplier per pellet eaten. Lower than the normal one, so it speeds up faster")]
		public float SnakeHardStepTimeMultiplier = 0.91f;

		[Tooltip("Fastest the snake gets in hard mode, in seconds per step. Lower than the normal one, so hard mode's top speed is higher")]
		public float SnakeHardMinStepTime = 0.06f;

		private static readonly int[] SnakeWinScores = new int[] { 400, 200 };

		private const string SnakeGameOverText = "GAME OVER";

		private const string SnakeWinText = "CONGRATULATIONS, YOU WIN!";

		[Tooltip("Line height of the Snake screen, as a percent of the font's normal line height. Lower packs the rows closer together, so the snake's cells look more square")]
		[Range(10f, 100f)]
		public int SnakeLineHeightPercent = 70;

		[Tooltip("The computer screen text's Line Spacing (TextMeshPro), which is added to every line on top of the line height. Used to work out how tall the Snake rows are, so vertical moves match horizontal ones")]
		public float SnakeScreenLineSpacing = 39.5f;

		private int _snakeSecretCodeProgress;

		private GorillaComputer.SnakeGameState _snakeGameState;

		private bool _snakeHardMode;

		private readonly List<Vector2Int> _snakeBody = new List<Vector2Int>();

		private Vector2Int _snakePellet;

		private Vector2Int _snakeDirection;

		private bool _snakePelletShown;

		private readonly HashSet<Vector2Int> _snakeWalls = new HashSet<Vector2Int>();

		private Vector2Int _snakeLastStepDirection;

		private int _snakeScore;

		private readonly int[] _snakeBestScores = new int[] { -1, -1 };

		private readonly int[] _snakeLastScores = new int[2];

		private bool _snakeNewBestScore;

		[Header("Snake Sounds")]
		[Tooltip("Snake opens (the secret code is entered)")]
		public AudioClip SnakeOpenClip;

		[Tooltip("The snake starts moving")]
		public AudioClip SnakeStartClip;

		[Tooltip("The snake eats a pellet")]
		public AudioClip SnakeEatClip;

		[Tooltip("The snake hits a wall or itself")]
		public AudioClip SnakeCrashClip;

		[Tooltip("Game over, played after the crash sound")]
		public AudioClip SnakeGameOverClip;

		[Tooltip("Game over with a new best score, played after the crash sound instead of the game over sound")]
		public AudioClip SnakeNewBestClip;

		[Range(0f, 1f)]
		public float SnakeSoundVolume = 0.5f;

		private AudioSource _snakeAudioSource;

		private Coroutine _snakeGameOverSoundRoutine;

		private static readonly string[] SnakeTitle = new string[] { " ____  _   _ _____ _  __", "/ ___|| \\ | | ____| |/ /", "\\___ \\|  \\| |  _| | ' / ", " ___) | |\\  | |___| . \\ ", "|____/|_| \\_|_____|_|\\_\\" };

		private const string SnakeVersionText = "V1.1";

		private static readonly string[] SnakeDifficultyLines = new string[] { "PRESS 1 FOR NORMAL", "PRESS 2 FOR HARD  " };

		private const int SnakeDifficultyNumberIndex = 6;

		private const string SnakeStartText = "PRESS WASD TO START";

		private const string SnakeNewBestText = "NEW HIGH SCORE";

		[Tooltip("Seconds NEW HIGH SCORE shows for, then hides for, while it blinks on the game over screen")]
		public float SnakeNewBestBlinkTime = 0.5f;

		private bool _shownSnakeNewBest;

		[Tooltip("Seconds the dead snake shows red for, then its normal color for, while it blinks on the game over screen")]
		public float SnakeDeadBlinkTime = 0.5f;

		private float _snakeGameOverTime;

		private bool _shownSnakeDeadRed;

		private bool _snakeCrashed;

		private bool _snakeWon;

		private float _snakeGameStartTime;

		private float _snakeGameDuration;

		[TupleElementNames(new string[] { "row", "start", "length" })]
		private readonly List<ValueTuple<int, int, int>> _snakeHighlights = new List<ValueTuple<int, int, int>>();

		private float _snakeStepTime;

		private float _snakeLastStepTime;

		private readonly StringBuilder _snakeScreen = new StringBuilder();

		private char[,] _snakeGrid;

		private int _snakeRows = 13;

		private float _snakeVerticalStepScale = 1f;

		private static readonly string[] StartupFace = new string[] { "           _______            ", "          /       \\           ", "         /  _____  \\          ", "        / / _   _ \\ \\         ", "       [ | (O) (O) | ]        ", "        | \\  . .  / |         ", " _______|  | _._ |  |_______  ", "/        \\  \\___/  /        \\ " };

		private const int StartupFaceEyesLine = 4;

		private const string StartupFaceEyesCentre = "       [ | (O) (O) | ]        ";

		private const string StartupFaceEyesLeft = "       [ |(O) (O)  | ]        ";

		private const string StartupFaceEyesRight = "       [ |  (O) (O)| ]        ";

		private const string StartupFaceEyesFailed = "       [ | (X) (X) | ]        ";

		private static readonly string[] StartupFaceLookCycle = new string[] { "       [ |(O) (O)  | ]        ", "       [ | (O) (O) | ]        ", "       [ |  (O) (O)| ]        ", "       [ | (O) (O) | ]        " };

		[Tooltip("Seconds each eye position shows for on the start screen's monkey face")]
		public float startupFaceFrameTime = 1.5f;

		[Tooltip("Seconds the start screen's monkey looks straight ahead after each look around")]
		public float startupFacePauseTime = 3f;

		private int shownStartupFaceFrame = -1;

		private static readonly char[] StartupFaceRareEyes = new char[] { '@', '$', '^' };

		[Tooltip("Chance (0-1) of each rare eye (@, $, ^) on the start screen's monkey, rolled once per look cycle")]
		public float startupFaceRareEyeChance = 0.05f;

		private int startupFaceEyeCycle = -1;

		private char startupFaceEye = 'O';

		[Tooltip("Seconds between flashes of the start screen's press-key line")]
		public float startupPressKeyFlashInterval = 3f;

		[Tooltip("Seconds the start screen's press-key line is hidden for on each flash")]
		public float startupPressKeyFlashOffTime = 0.5f;

		private bool shownStartupPressKey;

		[Tooltip("Seconds without a key press before the computer goes back to the start screen")]
		public float startupScreensaverTime = 120f;

		private float lastKeyPressTime;

		private const int BorderedScreenWidth = 44;

		private const int BorderedScreenHeight = 15;

		private static readonly string[] StartupDateTimeFormats = new string[] { "MM-dd HH:mm", "HH:mm" };

		private const string StartupPlayersSeparator = " ";

		private const string STARTUP_ROOM_IN_PUBLIC_KEY = "STARTUP_ROOM_IN_PUBLIC";

		private const string STARTUP_ROOM_IN_PRIVATE_KEY = "STARTUP_ROOM_IN_PRIVATE";

		private bool startupShowRoomCode;

		private readonly StringBuilder borderedScreen = new StringBuilder();

		private int borderedLineCount;

		private static readonly Dictionary<string, string> SupportPlatformKeys = new Dictionary<string, string>
		{
			{ "OCULUS PC", "PLATFORM_OCULUS_PC" },
			{ "STEAM", "PLATFORM_STEAM" },
			{ "PSVR", "PLATFORM_PSVR" },
			{ "PICO", "PLATFORM_PICO" },
			{ "QUEST", "PLATFORM_QUEST" }
		};

		private const string VISUALS_SCREEN_GOLD_NAME_TAG_KEY = "VISUALS_SCREEN_GOLD_NAME_TAG";

		private const string VOICE_CHAT_SCREEN_MUTE_ALL_KEY = "VOICE_CHAT_SCREEN_MUTE_ALL";

		private const string ENABLED_COLOR = "#85ffa5";

		private const string DISABLED_COLOR = "\"RED\"";

		private const string FAMILY_PORTAL_URL = "k-id.com/code";

		private float _updateAttemptCooldown = 15f;

		private float _nextUpdateAttemptTime;

		private bool _waitingForUpdatedSession;

		private GorillaComputer.EKidScreenState _currentScreenState = GorillaComputer.EKidScreenState.Show_OTP;

		private string[] _interestedPermissionNames = new string[] { "custom-username", "voice-chat", "join-groups" };

		private const string LANG_SCREEN_TITLE_KEY = "LANG_SCREEN_TITLE";

		private const string LANG_SCREEN_INSTRUCTIONS_KEY = "LANG_SCREEN_INSTRUCTIONS";

		private const string LANG_SCREEN_CURRENT_LANGUAGE_KEY = "LANG_SCREEN_CURRENT_LANGUAGE";

		private StringBuilder _languagesDisplaySB = new StringBuilder();

		private Locale _previousLocalisationSetting;

		private static readonly Dictionary<string, string> localisedTextCache = new Dictionary<string, string>();

		[OnEnterPlay_SetNull]
		private static Locale localisedTextCacheLocale;

		public enum ComputerState
		{
			Startup,
			Color,
			Name,
			Turn,
			Mic,
			Room,
			Queue,
			Group,
			Voice,
			AutoMute,
			Credits,
			Visuals,
			Time,
			NameWarning,
			Loading,
			Support,
			Troop,
			KID,
			Redemption,
			Language,
			Snake,
			Messages
		}

		private enum NameCheckResult
		{
			Success,
			Warning,
			Ban
		}

		public enum RedemptionResult
		{
			Empty,
			Invalid,
			Checking,
			AlreadyUsed,
			TooEarly,
			TooLate,
			AlreadyGranted,
			Success
		}

		[Serializable]
		public class StateOrderItem
		{
			public StateOrderItem()
			{
			}

			public StateOrderItem(GorillaComputer.ComputerState state)
			{
				this.State = state;
			}

			public StateOrderItem(GorillaComputer.ComputerState state, string overrideName)
			{
				this.State = state;
				this.OverrideName = overrideName;
			}

			public string GetName()
			{
				if (this._previousLocale == LocalizationSettings.SelectedLocale && !string.IsNullOrEmpty(this._cachedTranslation))
				{
					return this._cachedTranslation;
				}
				if (this.StringReference == null || this.StringReference.IsEmpty)
				{
					return this.GetPreLocalisedName();
				}
				this._previousLocale = LocalizationSettings.SelectedLocale;
				string localizedString = this.StringReference.GetLocalizedString();
				this._cachedTranslation = ((localizedString != null) ? localizedString.ToUpper() : null);
				if (string.IsNullOrEmpty(this._cachedTranslation))
				{
					if (LocalisationManager.ApplicationRunning)
					{
						string[] array = new string[5];
						array[0] = "[LOCALIZATION::STATE_ORDER_ITEM] Failed to get translation for selected locale [";
						int num = 1;
						Locale previousLocale = this._previousLocale;
						array[num] = ((previousLocale != null) ? previousLocale.LocaleName : null) ?? "NULL";
						array[2] = ", for item [";
						array[3] = this.State.GetName<GorillaComputer.ComputerState>();
						array[4] = "]";
						Debug.LogError(string.Concat(array));
					}
					this._cachedTranslation = "";
				}
				return this._cachedTranslation;
			}

			public string GetPreLocalisedName()
			{
				if (!string.IsNullOrEmpty(this.OverrideName))
				{
					return this.OverrideName.ToUpper();
				}
				return this.State.ToString().ToUpper();
			}

			public GorillaComputer.ComputerState State;

			[Tooltip("Case not important - ToUpper applied at runtime")]
			public string OverrideName = "";

			public LocalizedString StringReference;

			private Locale _previousLocale;

			private string _cachedTranslation = "";
		}

		private enum MailCheckoutState
		{
			None,
			SteamWarning,
			InProgress,
			Done,
			AlreadySubscribed,
			Busy,
			Unavailable
		}

		private enum SnakeGameState
		{
			Title,
			Waiting,
			Playing,
			GameOver
		}

		private enum EKidScreenState
		{
			Ready,
			Show_OTP,
			Show_Setup_Screen
		}

		private sealed class CachedLocalisedText
		{
			public CachedLocalisedText(string key, string fallback, string context)
			{
				this._key = key;
				this._fallback = fallback;
				this._context = context;
			}

			public string Value
			{
				get
				{
					Locale currentLanguage = LocalisationManager.CurrentLanguage;
					if (this._locale == null || this._locale != currentLanguage || string.IsNullOrEmpty(this._text))
					{
						this._text = GorillaComputer.GetLocalisedText(this._key, this._fallback, this._context);
						this._locale = currentLanguage;
					}
					return this._text;
				}
			}

			private readonly string _key;

			private readonly string _fallback;

			private readonly string _context;

			private Locale _locale;

			private string _text;
		}
	}
}
