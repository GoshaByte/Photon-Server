using System;
using System.Collections.Generic;
using System.Text;
using GorillaGameModes;
using GorillaNetworking;
using GorillaTagScripts;
using TMPro;
using UnityEngine;

public class GorillaScoreBoard : MonoBehaviour
{
	public bool IsDirty
	{
		get
		{
			return this._isDirty || string.IsNullOrEmpty(this.initialGameMode);
		}
	}

	public void SetSleepState(bool awake)
	{
		this.boardText.enabled = awake;
		this.buttonText.enabled = awake;
		if (this.linesParent != null)
		{
			this.linesParent.SetActive(awake);
		}
		this.ToggleRoomControlButtons();
	}

	private string GetBeginningString()
	{
		string text = string.Format(" ({0})", 10);
		if (NetworkSystem.Instance.SessionIsSubscription)
		{
			text = string.Format(" ({0})", 20);
		}
		string text2 = ((GorillaComputer.instance != null) ? GorillaComputer.instance.GetVStumpRoomDisplayName(NetworkSystem.Instance.RoomName) : NetworkSystem.Instance.RoomName);
		return string.Concat(new string[]
		{
			"ROOM ID: ",
			NetworkSystem.Instance.SessionIsPrivate ? "-PRIVATE- GAME: " : (text2 + "   GAME: "),
			this.RoomType(),
			text,
			"\n  PLAYER     COLOR   MUTE  REPORT"
		});
	}

	private string RoomType()
	{
		this.initialGameMode = RoomSystem.RoomGameMode;
		this.gmNames = GameMode.gameModeNames;
		this.gmName = "ERROR";
		int count = this.gmNames.Count;
		int num = this.initialGameMode.LastIndexOf('|');
		if (num >= 0)
		{
			this.tempGmName = this.initialGameMode.Substring(num + 1);
			for (int i = 0; i < count; i++)
			{
				if (this.tempGmName == this.gmNames[i])
				{
					this.gmName = this.tempGmName;
					break;
				}
			}
		}
		else
		{
			for (int j = 0; j < count; j++)
			{
				this.tempGmName = this.gmNames[j];
				if (this.initialGameMode.Contains(this.tempGmName))
				{
					this.gmName = this.tempGmName;
					break;
				}
			}
		}
		return this.gmName;
	}

	[ContextMenu("Toggle Room Controls")]
	public void ToggleRoomControls()
	{
		string text;
		if (!RoomControls.CanModerate(out text))
		{
			Debug.LogWarning("Cannot toggle room controls: " + text + ".");
			return;
		}
		this.roomControlsActive = !this.roomControlsActive;
		if (this.roomControlsActive)
		{
			this.weatherControlsActive = false;
		}
		this.SetDirty();
	}

	public void CleanupRoomControls()
	{
		this.roomControlsActive = false;
		this.weatherControlsActive = false;
		this.rightPanel.SetActive(false);
		this.weatherControlsParent.SetActive(false);
		for (int i = 0; i < this.lines.Count; i++)
		{
			this.lines[i].ToggleRoomControlButtons(false, true);
		}
	}

	private void ToggleRoomControlButtons()
	{
		bool flag = RoomControls.CanModerate();
		this.roomControlsToggle.gameObject.SetActive(flag);
		if (this.allowWeatherControls)
		{
			this.weatherControlsToggle.gameObject.SetActive(flag);
			return;
		}
		this.weatherControlsToggle.gameObject.SetActive(false);
	}

	[ContextMenu("Toggle Weather Controls")]
	public void ToggleWeatherControls()
	{
		string text;
		if (!RoomControls.CanModerate(out text))
		{
			Debug.LogWarning("Cannot toggle weather controls: " + text + ".");
			return;
		}
		this.weatherControlsActive = !this.weatherControlsActive;
		Debug.Log(string.Format("Weather controls active: {0}", this.weatherControlsActive));
		if (this.weatherControlsActive)
		{
			this.roomControlsActive = false;
		}
		this.SetDirty();
	}

	public void RedrawPlayerLines()
	{
		this.stringBuilder.Clear();
		this.stringBuilder.Append(this.GetBeginningString());
		this.buttonStringBuilder.Clear();
		bool flag = KIDManager.HasPermissionToUseFeature(EKIDFeatures.Custom_Nametags);
		int num = 0;
		for (int i = 0; i < this.lines.Count; i++)
		{
			if (this.lines[i].gameObject.activeInHierarchy)
			{
				num++;
			}
		}
		if (this.roomControlsActive || this.weatherControlsActive)
		{
			this.leftPanel.transform.localScale = new Vector3(0.7f, 1f, 1f);
			this.leftPanel.transform.localPosition = new Vector3(this.leftPanelRoomControlXOffset, 0f);
			this.rightPanel.SetActive(true);
			if (this.roomControlsActive)
			{
				this.roomControlsText.gameObject.SetActive(true);
				this.weatherControlsParent.SetActive(false);
			}
			else if (this.weatherControlsActive)
			{
				this.roomControlsText.gameObject.SetActive(false);
				this.weatherControlsParent.SetActive(true);
			}
		}
		else
		{
			this.leftPanel.transform.localScale = Vector3.one;
			this.leftPanel.transform.localPosition = Vector3.zero;
			this.rightPanel.SetActive(false);
		}
		if (num > 10)
		{
			this.linesParent.transform.localScale = new Vector3(1f, 0.5f, 1f);
			this.linesParent.transform.localPosition = new Vector3(0f, this.bigRoomYOffset, 0f);
			this.textsParent.transform.localScale = new Vector3(1f, 0.5f, 1f);
		}
		else
		{
			this.linesParent.transform.localScale = Vector3.one;
			this.linesParent.transform.localPosition = Vector3.zero;
			this.textsParent.transform.localScale = Vector3.one;
		}
		for (int j = 0; j < this.lines.Count; j++)
		{
			if (this.lines[j].IsLineActive())
			{
				this.linesRTs[j].localPosition = new Vector3(0f, (float)(this.startingYValue - this.lineHeight * j), 0f);
				if (this.lines[j].IsPlayerInRoom())
				{
					this.stringBuilder.Append("\n ");
					SubscriptionManager.SubscriptionDetails subscriptionDetails = SubscriptionManager.GetSubscriptionDetails(this.lines[j].linePlayer);
					if (subscriptionDetails.active && subscriptionDetails.tier > 0)
					{
						this.stringBuilder.Append("<color=#ffc600>");
					}
					else
					{
						this.stringBuilder.Append("<color=#ffffff>");
					}
					this.stringBuilder.Append(flag ? this.lines[j].playerNameVisible : this.lines[j].linePlayer.DefaultName);
					this.stringBuilder.Append("</color>");
					if (this.lines[j].linePlayer != NetworkSystem.Instance.LocalPlayer)
					{
						bool flag2 = this.lines[j].IsReportButtonActive();
						if (flag2)
						{
							if (!this.roomControlsActive)
							{
								this.buttonStringBuilder.Append("MUTE                                REPORT\n");
							}
							else if (!this.lines[j].IsConfirmButtonsActive())
							{
								this.buttonStringBuilder.Append("MUTE                                REPORT                              SILENCE                      KICK                      BLOCK\n");
							}
							else if (this.lines[j].IsConfirmParentKick())
							{
								this.buttonStringBuilder.Append("MUTE                                REPORT                              SILENCE           CONFIRM            CANCEL\n");
							}
							else
							{
								this.buttonStringBuilder.Append("MUTE                                REPORT                              SILENCE                                      CONFIRM            CANCEL\n");
							}
						}
						else
						{
							this.buttonStringBuilder.Append("MUTE                HATE SPEECH    TOXICITY     CHEATING       CANCEL\n");
						}
						this.lines[j].ToggleRoomControlButtons(this.roomControlsActive && flag2, false);
					}
					else
					{
						this.buttonStringBuilder.Append("\n");
					}
				}
			}
		}
		this.boardText.text = this.stringBuilder.ToString();
		this.buttonText.text = this.buttonStringBuilder.ToString();
		this.UpdateWeatherText();
		this._isDirty = false;
	}

	private void Awake()
	{
		this.linesRTs.Clear();
		for (int i = 0; i < this.lines.Count; i++)
		{
			this.linesRTs.Add(this.lines[i].GetComponent<RectTransform>());
		}
	}

	private void Start()
	{
		GorillaScoreboardTotalUpdater.RegisterScoreboard(this);
		this.CheckZoneForControls();
	}

	private void CheckZoneForControls()
	{
		ZoneDef zoneDef = ZoneGraphBSP.Instance.FindZoneAtPoint(base.transform.position);
		this.allowWeatherControls = false;
		for (int i = 0; i < this.allowedWeatherControlZones.Length; i++)
		{
			if (zoneDef.zoneId == this.allowedWeatherControlZones[i])
			{
				this.allowWeatherControls = true;
				return;
			}
		}
	}

	private void OnEnable()
	{
		GorillaScoreboardTotalUpdater.RegisterScoreboard(this);
		this.SetDirty();
		SubscriptionManager.OnSubscriptionData = (Action)Delegate.Remove(SubscriptionManager.OnSubscriptionData, new Action(this.OnSubscribeReady));
		SubscriptionManager.OnSubscriptionData = (Action)Delegate.Combine(SubscriptionManager.OnSubscriptionData, new Action(this.OnSubscribeReady));
		NetworkSystem.Instance.OnMasterClientSwitchedEvent -= this.OnMasterClientSwitched;
		NetworkSystem.Instance.OnMasterClientSwitchedEvent += this.OnMasterClientSwitched;
		RoomControls.OnRoomControlsEnabledChanged -= new Action<bool>(this.OnRoomControlsEnabledChanged);
		RoomControls.OnRoomControlsEnabledChanged += new Action<bool>(this.OnRoomControlsEnabledChanged);
		this.roomControlsToggle.gameObject.SetActive(false);
		this.weatherControlsToggle.gameObject.SetActive(false);
	}

	private void OnDisable()
	{
		GorillaScoreboardTotalUpdater.UnregisterScoreboard(this);
		SubscriptionManager.OnSubscriptionData = (Action)Delegate.Remove(SubscriptionManager.OnSubscriptionData, new Action(this.OnSubscribeReady));
		NetworkSystem.Instance.OnMasterClientSwitchedEvent -= this.OnMasterClientSwitched;
		RoomControls.OnRoomControlsEnabledChanged -= new Action<bool>(this.OnRoomControlsEnabledChanged);
	}

	private void OnSubscribeReady()
	{
		this.RefreshRoomControlUI();
	}

	private void OnMasterClientSwitched(NetPlayer newMasterClient)
	{
		this.RefreshRoomControlUI();
	}

	private void OnRoomControlsEnabledChanged(bool enabled)
	{
		this.RefreshRoomControlUI();
	}

	private void RefreshRoomControlUI()
	{
		if (this.roomControlsActive && !RoomControls.CanModerate())
		{
			this.roomControlsActive = false;
		}
		this.SetDirty();
		this.ToggleRoomControlButtons();
	}

	public void SetTimeOfDay(int timeOfDay)
	{
		BetterDayNightManager.instance.SetTimeOfDayNetworked(timeOfDay);
	}

	public void SetWeatherClear()
	{
		this.SetWeather(BetterDayNightManager.WeatherType.None);
	}

	public void SetWeatherRain()
	{
		this.SetWeather(BetterDayNightManager.WeatherType.Raining);
	}

	private void SetWeather(BetterDayNightManager.WeatherType weather)
	{
		BetterDayNightManager.instance.SetFixedWeatherNetworked(weather);
	}

	private void UpdateWeatherText()
	{
		this.weatherControlsText.text = "TIME OF DAY: " + BetterDayNightManager.instance.GetTimeOfDayString() + "   WEATHER: " + BetterDayNightManager.instance.GetWeatherString();
	}

	public void SetDirty()
	{
		this._isDirty = true;
	}

	public GameObject scoreBoardLinePrefab;

	public int startingYValue;

	public int lineHeight;

	public bool includeMMR;

	public bool isActive;

	public GameObject leftPanel;

	public float leftPanelRoomControlXOffset = -36f;

	public GameObject rightPanel;

	[Space]
	public GameObject linesParent;

	public float bigRoomYOffset = 32.5f;

	[SerializeField]
	public List<GorillaPlayerScoreboardLine> lines;

	private List<RectTransform> linesRTs = new List<RectTransform>();

	public GameObject textsParent;

	public GTZone[] allowedWeatherControlZones;

	public GameObject weatherControlsParent;

	public TextMeshPro boardText;

	public TextMeshPro buttonText;

	public TextMeshPro roomControlsText;

	public TextMeshPro weatherControlsText;

	public GameObject roomControlsToggle;

	public GameObject weatherControlsToggle;

	public bool needsUpdate;

	public TextMeshPro notInRoomText;

	public string initialGameMode;

	private bool roomControlsActive;

	private bool allowWeatherControls = true;

	private bool weatherControlsActive;

	private string tempGmName;

	private string gmName;

	private const string error = "ERROR";

	private List<string> gmNames;

	private bool _isDirty = true;

	private StringBuilder stringBuilder = new StringBuilder(220);

	private StringBuilder buttonStringBuilder = new StringBuilder(720);
}
