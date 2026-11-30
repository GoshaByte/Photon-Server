using System;
using GorillaExtensions;
using GorillaNetworking;
using GorillaTagScripts.VirtualStumpCustomMaps;
using Photon.Realtime;
using Photon.Voice.Unity;
using UnityEngine;
using UnityEngine.UI;

public class GorillaPlayerScoreboardLine : MonoBehaviour
{
	public void Start()
	{
		this.emptyRigCount = 0;
		this.reportedCheating = false;
		this.reportedHateSpeech = false;
		this.reportedToxicity = false;
	}

	public void InitializeLine()
	{
		this.currentNickname = string.Empty;
		this.UpdatePlayerText();
		if (this.linePlayer == NetworkSystem.Instance.LocalPlayer)
		{
			this.muteButton.gameObject.SetActive(false);
			this.reportButton.gameObject.SetActive(false);
			this.reportButtons.SetActive(false);
			return;
		}
		this.muteButton.gameObject.SetActive(true);
		if (GorillaScoreboardTotalUpdater.instance != null && GorillaScoreboardTotalUpdater.instance.reportDict.ContainsKey(this.playerActorNumber))
		{
			GorillaScoreboardTotalUpdater.PlayerReports playerReports = GorillaScoreboardTotalUpdater.instance.reportDict[this.playerActorNumber];
			this.reportedCheating = playerReports.cheating;
			this.reportedHateSpeech = playerReports.hateSpeech;
			this.reportedToxicity = playerReports.toxicity;
			this.reportInProgress = playerReports.pressedReport;
		}
		else
		{
			this.reportedCheating = false;
			this.reportedHateSpeech = false;
			this.reportedToxicity = false;
			this.reportInProgress = false;
		}
		this.reportButton.isOn = this.reportedCheating || this.reportedHateSpeech || this.reportedToxicity;
		this.reportButton.UpdateColor();
		this.SwapToReportState(this.reportInProgress);
		this.muteButton.gameObject.SetActive(true);
		this.isMuteManual = PlayerPrefs.HasKey(this.linePlayer.UserId);
		this.mute = PlayerPrefs.GetInt(this.linePlayer.UserId, 0);
		this.muteButton.isOn = this.mute != 0;
		this.muteButton.isAutoOn = false;
		this.muteButton.UpdateColor();
		if (this.rigContainer != null)
		{
			this.rigContainer.hasManualMute = this.isMuteManual;
			this.rigContainer.SetMuted(RigContainer.MuteReason.Manual, this.mute != 0);
		}
		this._parentConfirmButton = null;
		this._attemptingKick = false;
		this._attemptingBan = false;
	}

	public void SetLineData(NetPlayer netPlayer)
	{
		if (!netPlayer.InRoom || netPlayer == this.linePlayer)
		{
			return;
		}
		if (this.playerActorNumber != netPlayer.ActorNumber)
		{
			this.initTime = Time.time;
		}
		this.playerActorNumber = netPlayer.ActorNumber;
		this.linePlayer = netPlayer;
		this.playerNameValue = netPlayer.NickName ?? "";
		RigContainer rigContainer;
		if (VRRigCache.Instance.TryGetVrrig(netPlayer, out rigContainer))
		{
			this.rigContainer = rigContainer;
			this.playerVRRig = rigContainer.Rig;
		}
		this.InitializeLine();
	}

	public void UpdateLine()
	{
		if (this.linePlayer == null || this.rigContainer.IsNull() || this.playerVRRig.IsNull())
		{
			return;
		}
		if (this.playerVRRig.creator == null)
		{
			Debug.LogError("GorillaPlayerScoreboardLine: Rig.Creator is null");
			return;
		}
		if (this.playerNameVisible != this.playerVRRig.playerNameVisible)
		{
			this.UpdatePlayerText();
			this.parentScoreboard.SetDirty();
			if (this.playerVRRig.creator.IsMasterClient && GorillaComputer.instance.IsPlayerInVirtualStump())
			{
				CustomMapModeSelector.RefreshHostName();
			}
		}
		if (Time.time > this.initTime + this.emptyRigCooldown)
		{
			if (this.playerVRRig.netView != null)
			{
				this.emptyRigCount = 0;
			}
			else
			{
				this.emptyRigCount++;
				if (this.emptyRigCount > 30)
				{
					MonkeAgent.instance.SendReport("empty rig", this.linePlayer.UserId, this.linePlayer.NickName);
				}
			}
		}
		GorillaPlayerScoreboardLine.UpdateSwatch(this.playerSwatch, this.playerVRRig);
		if (this.myRecorder == null)
		{
			this.myRecorder = NetworkSystem.Instance.LocalRecorder;
		}
		if (this.playerVRRig != null)
		{
			if (this.playerVRRig.remoteUseReplacementVoice || this.playerVRRig.localUseReplacementVoice || GorillaComputer.instance.voiceChatOn == "FALSE")
			{
				this.speakerIcon.enabled = this.playerVRRig.SpeakingLoudness > this.playerVRRig.replacementVoiceLoudnessThreshold && !this.rigContainer.IsMutedFor(~RigContainer.MuteReason.Auto);
			}
			else if ((this.rigContainer.Voice != null && this.rigContainer.Voice.IsSpeaking) || (this.playerVRRig.rigSerializer != null && this.playerVRRig.rigSerializer.IsLocallyOwned && this.myRecorder != null && this.myRecorder.IsCurrentlyTransmitting))
			{
				this.speakerIcon.enabled = true;
			}
			else
			{
				this.speakerIcon.enabled = false;
			}
		}
		else
		{
			this.speakerIcon.enabled = false;
		}
		if (!this.isMuteManual)
		{
			bool isPlayerAutoMuted = this.rigContainer.GetIsPlayerAutoMuted();
			if (this.muteButton.isAutoOn != isPlayerAutoMuted)
			{
				this.muteButton.isAutoOn = isPlayerAutoMuted;
				this.muteButton.UpdateColor();
			}
		}
		bool flag = RoomControls.MutedPlayers.ContainsKey(this.linePlayer.UserId);
		if (this.muteForRoomButton.isOn != flag)
		{
			this.muteForRoomButton.isOn = flag;
			this.muteForRoomButton.UpdateColor();
		}
	}

	public static void UpdateSwatch(Image swatch, VRRig rig)
	{
		Material material = ((rig.setMatIndex == 0) ? rig.scoreboardMaterial : rig.materialsToChangeTo[rig.setMatIndex]);
		if (swatch.material != material)
		{
			swatch.material = material;
		}
		if (swatch.color != rig.materialsToChangeTo[0].color)
		{
			swatch.color = rig.materialsToChangeTo[0].color;
		}
	}

	private void UpdatePlayerText()
	{
		try
		{
			if (this.rigContainer.IsNull() || this.playerVRRig.IsNull())
			{
				this.playerNameVisible = this.NormalizeName(this.linePlayer.NickName != this.currentNickname, this.linePlayer.NickName);
				this.currentNickname = this.linePlayer.NickName;
			}
			else if (this.rigContainer.Initialized)
			{
				this.playerNameVisible = this.playerVRRig.playerNameVisible;
			}
			else if (this.currentNickname.IsNullOrEmpty() || GorillaComputer.instance.friendJoinCollider.playerIDsCurrentlyTouching.Contains(this.linePlayer.UserId))
			{
				this.playerNameVisible = this.NormalizeName(this.linePlayer.NickName != this.currentNickname, this.linePlayer.NickName);
			}
			this.currentNickname = this.linePlayer.NickName;
			this.playerName.text = (KIDManager.HasPermissionToUseFeature(EKIDFeatures.Custom_Nametags) ? this.playerNameVisible : this.linePlayer.DefaultName);
		}
		catch (Exception)
		{
			this.playerNameVisible = this.linePlayer.DefaultName;
			MonkeAgent.instance.SendReport("NmError", this.linePlayer.UserId, this.linePlayer.NickName);
		}
	}

	public bool IsLineActive()
	{
		return base.gameObject.activeInHierarchy;
	}

	public bool IsPlayerInRoom()
	{
		return this.linePlayer != null && this.linePlayer.InRoom;
	}

	public bool IsReportButtonActive()
	{
		return this.reportButton.isActiveAndEnabled;
	}

	public bool IsConfirmButtonsActive()
	{
		return this.confirmRoomControlButtons.activeInHierarchy;
	}

	public bool IsConfirmParentKick()
	{
		return this._parentConfirmButton == this.kickButton;
	}

	public bool IsConfirmParentBan()
	{
		return this._parentConfirmButton == this.banButton;
	}

	public void PressButton(bool isOn, GorillaPlayerLineButton.ButtonType buttonType)
	{
		switch (buttonType)
		{
		case GorillaPlayerLineButton.ButtonType.Mute:
			if (this.linePlayer != null && this.playerVRRig != null)
			{
				this.isMuteManual = true;
				this.muteButton.isAutoOn = false;
				this.mute = (isOn ? 1 : 0);
				PlayerPrefs.SetInt(this.linePlayer.UserId, this.mute);
				if (this.rigContainer != null)
				{
					this.rigContainer.hasManualMute = this.isMuteManual;
					this.rigContainer.SetMuted(RigContainer.MuteReason.Manual, this.mute != 0);
				}
				PlayerPrefs.Save();
				this.muteButton.UpdateColor();
				GorillaScoreboardTotalUpdater.ReportMute(this.linePlayer, this.mute);
				return;
			}
			break;
		case GorillaPlayerLineButton.ButtonType.Report:
			this.SetReportState(true, buttonType);
			return;
		case GorillaPlayerLineButton.ButtonType.Cancel:
			if (this._parentConfirmButton == null)
			{
				this.SetReportState(false, buttonType);
				return;
			}
			this.HideConfirmButtons();
			return;
		case GorillaPlayerLineButton.ButtonType.MuteAllRoom:
			Debug.Log("Pressed Mute Room Control button for player " + this.linePlayer.UserId);
			this.AttemptRoomControlMute();
			return;
		case GorillaPlayerLineButton.ButtonType.KickRoom:
			if (this._attemptingKick || this._attemptingBan)
			{
				Debug.Log("Ban or kick for player " + this.linePlayer.UserId + " is already in progress!");
				return;
			}
			Debug.Log("Pressed Kick Room Control button for player " + this.linePlayer.UserId);
			this.ShowConfirmButtons(this.kickButton);
			return;
		case GorillaPlayerLineButton.ButtonType.BanRoom:
			if (this._attemptingKick || this._attemptingBan)
			{
				Debug.Log("Ban or kick for player " + this.linePlayer.UserId + " is already in progress!");
				return;
			}
			Debug.Log("Pressed Ban Room Control button for player " + this.linePlayer.UserId);
			this.ShowConfirmButtons(this.banButton);
			return;
		case GorillaPlayerLineButton.ButtonType.Confirm:
			if (this.IsConfirmParentKick())
			{
				if (this.AttemptRoomControlKick())
				{
					this.HideConfirmButtons();
					return;
				}
			}
			else if (this.IsConfirmParentBan() && this.AttemptRoomControlBan())
			{
				this.HideConfirmButtons();
				return;
			}
			break;
		default:
			this.SetReportState(false, buttonType);
			break;
		}
	}

	public void SetReportState(bool reportState, GorillaPlayerLineButton.ButtonType buttonType)
	{
		this.canPressNextReportButton = buttonType != GorillaPlayerLineButton.ButtonType.Toxicity && buttonType != GorillaPlayerLineButton.ButtonType.Report;
		this.reportInProgress = reportState;
		this.SwapToReportState(reportState);
		if (!reportState && this.linePlayer != null && buttonType != GorillaPlayerLineButton.ButtonType.Cancel)
		{
			if ((!this.reportedHateSpeech && buttonType == GorillaPlayerLineButton.ButtonType.HateSpeech) || (!this.reportedToxicity && buttonType == GorillaPlayerLineButton.ButtonType.Toxicity) || (!this.reportedCheating && buttonType == GorillaPlayerLineButton.ButtonType.Cheating))
			{
				GorillaPlayerScoreboardLine.ReportPlayer(this.linePlayer.UserId, buttonType, this.playerNameVisible);
				this.doneReporting = true;
			}
			this.reportedCheating = this.reportedCheating || buttonType == GorillaPlayerLineButton.ButtonType.Cheating;
			this.reportedToxicity = this.reportedToxicity || buttonType == GorillaPlayerLineButton.ButtonType.Toxicity;
			this.reportedHateSpeech = this.reportedHateSpeech || buttonType == GorillaPlayerLineButton.ButtonType.HateSpeech;
			this.reportButton.isOn = true;
			this.reportButton.UpdateColor();
		}
		if (GorillaScoreboardTotalUpdater.instance != null)
		{
			GorillaScoreboardTotalUpdater.instance.UpdateLineState(this);
		}
		this.parentScoreboard.RedrawPlayerLines();
	}

	public static void ReportPlayer(string PlayerID, GorillaPlayerLineButton.ButtonType buttonType, string OtherPlayerNickName)
	{
		if (OtherPlayerNickName.Length > 12)
		{
			OtherPlayerNickName.Remove(12);
		}
		WebFlags webFlags = new WebFlags(3);
		NetEventOptions netEventOptions = new NetEventOptions
		{
			Flags = webFlags,
			TargetActors = GorillaPlayerScoreboardLine.targetActors
		};
		byte b = 50;
		object[] array = new object[]
		{
			PlayerID,
			buttonType,
			OtherPlayerNickName,
			NetworkSystem.Instance.LocalPlayer.NickName,
			!NetworkSystem.Instance.SessionIsPrivate,
			NetworkSystem.Instance.RoomStringStripped()
		};
		NetworkSystemRaiseEvent.RaiseEvent(b, array, netEventOptions, true);
	}

	public void ToggleRoomControlButtons(bool toggle, bool hideConfirm = true)
	{
		this.roomControlButtons.gameObject.SetActive(toggle);
		if (hideConfirm && !toggle)
		{
			this.HideConfirmButtons();
		}
	}

	public void ShowConfirmButtons(GorillaPlayerLineButton parentButton)
	{
		this.kickButton.gameObject.SetActive(false);
		this.banButton.gameObject.SetActive(false);
		this.confirmRoomControlButtons.SetActive(true);
		this.confirmRoomControlButton.SetTouchTime(0.5f);
		this.cancelRoomControlButton.SetTouchTime(0.5f);
		this.confirmRoomControlButtons.transform.localPosition = new Vector2(parentButton.transform.localPosition.x, 0f);
		this._parentConfirmButton = parentButton;
		this.parentScoreboard.RedrawPlayerLines();
	}

	public void HideConfirmButtons()
	{
		this.kickButton.gameObject.SetActive(true);
		this.banButton.gameObject.SetActive(true);
		this.confirmRoomControlButtons.SetActive(false);
		this._parentConfirmButton = null;
		this.parentScoreboard.RedrawPlayerLines();
	}

	private string NormalizeName(bool doIt, string text)
	{
		if (doIt)
		{
			int length = text.Length;
			text = new string(Array.FindAll<char>(text.ToCharArray(), (char c) => Utils.IsASCIILetterOrDigit(c)));
			int length2 = text.Length;
			if (length2 > 0 && length == length2 && GorillaComputer.instance.CheckAutoBanListForName(text))
			{
				if (text.Length > 12)
				{
					text = text.Substring(0, 12);
				}
				text = text.ToUpper();
			}
			else
			{
				text = "BADGORILLA";
				MonkeAgent.instance.SendReport("evading the name ban", this.linePlayer.UserId, this.linePlayer.NickName);
			}
		}
		return text;
	}

	public void ResetData()
	{
		this.emptyRigCount = 0;
		this.playerActorNumber = -1;
		this.linePlayer = null;
		this.playerNameValue = string.Empty;
		this.currentNickname = string.Empty;
	}

	private void OnEnable()
	{
		GorillaScoreboardTotalUpdater.RegisterSL(this);
	}

	private void OnDisable()
	{
		GorillaScoreboardTotalUpdater.UnregisterSL(this);
	}

	private void SwapToReportState(bool reportInProgress)
	{
		this.reportButton.gameObject.SetActive(!reportInProgress);
		this.reportButtons.SetActive(reportInProgress);
	}

	private bool AttemptRoomControlMute()
	{
		string text;
		if (!RoomControls.CanModerate(out text))
		{
			Debug.LogWarning("Cannot mute player in room: " + text + ".");
			return false;
		}
		if (RoomControls.MutedPlayers.ContainsKey(this.linePlayer.UserId))
		{
			Debug.Log("Attempting UNMUTE in room for player " + this.linePlayer.UserId);
			RoomControls.UnmutePlayer(this.linePlayer.UserId);
		}
		else
		{
			Debug.Log("Attempting MUTE in room for player " + this.linePlayer.UserId);
			RoomControls.MutePlayer(this.linePlayer.ActorNumber, -1);
		}
		return true;
	}

	private bool AttemptRoomControlKick()
	{
		string text;
		if (!RoomControls.CanModerate(out text))
		{
			Debug.LogWarning("Cannot kick player from room: " + text + ".");
			return false;
		}
		Debug.Log("Attempting KICK from room for player " + this.linePlayer.UserId);
		RoomControls.KickPlayer(this.linePlayer.ActorNumber);
		this._attemptingKick = true;
		return true;
	}

	private bool AttemptRoomControlBan()
	{
		string text;
		if (!RoomControls.CanModerate(out text))
		{
			Debug.LogWarning("Cannot ban player from room: " + text + ".");
			return false;
		}
		Debug.Log("Attempting BAN from room for player " + this.linePlayer.UserId);
		RoomControls.KickAndBlockPlayer(this.linePlayer.ActorNumber, -1);
		this._attemptingBan = true;
		return true;
	}

	private static int[] targetActors = new int[] { -1 };

	public Text playerName;

	public Text playerLevel;

	public Text playerMMR;

	public Image playerSwatch;

	public Texture infectedTexture;

	public NetPlayer linePlayer;

	public VRRig playerVRRig;

	public string playerLevelValue;

	public string playerMMRValue;

	public string playerNameValue;

	public string playerNameVisible;

	public int playerActorNumber;

	public GorillaPlayerLineButton muteButton;

	public GorillaPlayerLineButton reportButton;

	[Space]
	public GameObject reportButtons;

	public GameObject hateSpeechButton;

	public GameObject toxicityButton;

	public GameObject cheatingButton;

	public GameObject cancelButton;

	[Space]
	public GameObject roomControlButtons;

	public GorillaPlayerLineButton muteForRoomButton;

	public GorillaPlayerLineButton kickButton;

	public GorillaPlayerLineButton banButton;

	[Space]
	public GameObject confirmRoomControlButtons;

	public GorillaPlayerLineButton confirmRoomControlButton;

	public GorillaPlayerLineButton cancelRoomControlButton;

	[Space]
	public SpriteRenderer speakerIcon;

	public bool canPressNextReportButton = true;

	public Text[] texts;

	public SpriteRenderer[] sprites;

	public MeshRenderer[] meshes;

	public Image[] images;

	private Recorder myRecorder;

	private bool isMuteManual;

	private int mute;

	private int emptyRigCount;

	public GameObject myRig;

	public bool reportedCheating;

	public bool reportedToxicity;

	public bool reportedHateSpeech;

	public bool reportInProgress;

	private string currentNickname;

	public bool doneReporting;

	public bool lastVisible = true;

	private GorillaPlayerLineButton _parentConfirmButton;

	private bool _attemptingKick;

	private bool _attemptingBan;

	public GorillaScoreBoard parentScoreboard;

	public float initTime;

	public float emptyRigCooldown = 10f;

	internal RigContainer rigContainer;
}
