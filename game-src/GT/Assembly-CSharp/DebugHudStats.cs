using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using GorillaLocomotion;
using GorillaNetworking;
using GorillaTag;
using GorillaUtil;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

public class DebugHudStats : MonoBehaviour
{
	public static DebugHudStats Instance { get; private set; }

	private void Awake()
	{
		if (DebugHudStats.Instance != null && DebugHudStats.Instance != this)
		{
			Object.Destroy(base.gameObject);
		}
		else
		{
			DebugHudStats.Instance = this;
			this._fixedWeathers = Enum.GetValues(typeof(BetterDayNightManager.WeatherType));
		}
		base.gameObject.SetActive(false);
	}

	private void OnDestroy()
	{
		if (DebugHudStats.Instance == this)
		{
			DebugHudStats.Instance = null;
			if (this._drawCallsRecorder.Valid)
			{
				this._drawCallsRecorder.Dispose();
			}
			if (this._trisRecorder.Valid)
			{
				this._trisRecorder.Dispose();
			}
		}
	}

	private void LateUpdate()
	{
		Camera main = Camera.main;
		if (main != null)
		{
			Vector3 vector = ((GTPlayerTransform.Instance != null) ? GTPlayerTransform.Instance.GravityUp : Vector3.up);
			base.transform.LookAt(main.transform.position, vector);
		}
		if (!ControllerInputPoller.HandTrackingActive())
		{
			if (this._currentState == DebugHudStats.State.TimeAdjust)
			{
				bool flag = ControllerInputPoller.PrimaryButtonPress(XRNode.RightHand);
				bool flag2 = ControllerInputPoller.SecondaryButtonPress(XRNode.RightHand);
				bool flag3 = ControllerInputPoller.TriggerFloat(XRNode.RightHand) > 0.5f;
				bool flag4 = ControllerInputPoller.GripFloat(XRNode.RightHand) > 0.5f;
				Vector2 vector2 = ControllerInputPoller.Primary2DAxis(XRNode.LeftHand);
				bool flag5 = vector2.x > 0.5f;
				bool flag6 = vector2.x < -0.5f;
				bool flag7 = vector2.y > 0.5f;
				bool flag8 = vector2.y < -0.5f;
				if (this._button1Down && !flag)
				{
					GorillaComputer.instance.AddServerTime(flag4 ? (-60) : 60);
				}
				if (this._button2Down && !flag2)
				{
					GorillaComputer.instance.AddServerTime(flag4 ? (-1) : 5);
				}
				if (this._button3Down && !flag3)
				{
					GorillaComputer.instance.AddServerTime(flag4 ? (-1440) : 1440);
				}
				if (!this._button5Down && flag5)
				{
					this.ChangeTOD(1);
				}
				if (!this._button6Down && flag6)
				{
					this.ChangeTOD(-1);
				}
				if (!this._button7Down && flag7)
				{
					this.ChangeWeather(1);
				}
				if (!this._button8Down && flag8)
				{
					this.ChangeWeather(-1);
				}
				this._button1Down = flag;
				this._button2Down = flag2;
				this._button3Down = flag3;
				this._button5Down = flag5;
				this._button6Down = flag6;
				this._button7Down = flag7;
				this._button8Down = flag8;
			}
			if (this._currentState == DebugHudStats.State.TitleDataMonitor || this._currentState == DebugHudStats.State.ShowLog || this._currentState == DebugHudStats.State.ShowError)
			{
				bool flag9 = ControllerInputPoller.PrimaryButtonPress(XRNode.RightHand);
				bool flag10 = ControllerInputPoller.SecondaryButtonPress(XRNode.RightHand);
				if (this._button1Down && !flag9)
				{
					this.logging.pageToDisplay = ((this.logging.pageToDisplay < this.logging.textInfo.pageCount) ? (this.logging.pageToDisplay + 1) : 1);
					this.UpdateLogTitle();
				}
				if (this._button2Down && !flag10)
				{
					this.logging.pageToDisplay = ((this.logging.pageToDisplay > 1) ? (this.logging.pageToDisplay - 1) : this.logging.textInfo.pageCount);
					this.UpdateLogTitle();
				}
				this._button1Down = flag9;
				this._button2Down = flag10;
			}
			bool flag11 = ControllerInputPoller.SecondaryButtonPress(XRNode.LeftHand);
			bool flag12 = ControllerInputPoller.PrimaryButtonPress(XRNode.LeftHand);
			if ((this._buttonDown && !flag11) || (this._buttonDownBack && !flag12))
			{
				this.NextState(this._buttonDown);
				if (this._currentState == DebugHudStats.State.ShowStats)
				{
					this._distanceMoved = (this._distanceSwam = 0f);
					PlayerGameEvents.OnPlayerMoved += this.OnPlayerMoved;
					PlayerGameEvents.OnPlayerSwam += this.OnPlayerSwam;
				}
				this.text.gameObject.SetActive(this._currentState > DebugHudStats.State.Inactive);
				if (RigidbodyHighlighter.Instance != null)
				{
					RigidbodyHighlighter.Instance.Active = this._currentState == DebugHudStats.State.ShowRBs;
				}
				this._btnDownTime = 0f;
			}
			this._buttonDown = flag11;
			this._buttonDownBack = flag12;
		}
		if (this._logDirty)
		{
			this._logDirty = false;
			this.RefreshLog();
		}
		if (this._firstAwake == 0f)
		{
			this._firstAwake = Time.time;
		}
		if (this._currentState == DebugHudStats.State.HandPrecision)
		{
			this.SampleHandPrecision();
		}
		if (this._updateTimer < this.delayUpdateRate)
		{
			this._updateTimer += Time.deltaTime;
			return;
		}
		int num = ((Time.smoothDeltaTime > 0f) ? Mathf.RoundToInt(1f / Time.smoothDeltaTime) : 0);
		if (num < DebugHudStats.FPS_THRESHOLD)
		{
			this._lowFps++;
		}
		else
		{
			this._lowFps = 0;
		}
		DebugHudStats.SetActiveIfChanged(this.fpsWarning.gameObject, this._lowFps > 5 && this._currentState == DebugHudStats.State.Inactive);
		if (this._currentState != DebugHudStats.State.Inactive)
		{
			this._builder.Clear();
			this._builder.Append("gt: ");
			this._builder.Append(GorillaComputer.instance.version);
			this._builder.Append(":");
			this._builder.Append(GorillaComputer.instance.buildCode);
			this._builder.AppendLine(this._spoofIds ? " <color=\"red\">*Spoofing IDs*</color>" : string.Empty);
			GorillaTagger instance = GorillaTagger.Instance;
			num = Mathf.Min(num, 90);
			this._builder.Append((num < DebugHudStats.FPS_THRESHOLD) ? "<color=\"red\">" : "<color=\"white\">");
			this._builder.Append(num);
			this._builder.Append(" fps / ");
			this._builder.Append(DebugHudStats.FPS_THRESHOLD + 1);
			this._builder.Append(" fps</color> ");
			GorillaTagger.FramerateHealthLevel framerateHealth = instance.FramerateHealth;
			this._builder.Append("sfps: ");
			this._builder.Append(instance.SmoothedFramerate);
			this._builder.Append(" (H: <color=");
			this._builder.Append(DebugHudStats.ColorFromFramerateHealth(framerateHealth));
			this._builder.Append('>');
			this._builder.Append(DebugHudStats.FramerateHealthName(framerateHealth));
			this._builder.AppendLine("</color>)");
			UniversalRenderPipelineAsset universalRenderPipelineAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
			this._builder.Append("draw calls: ");
			this._builder.Append(this._drawCallsRecorder.LastValue);
			this._builder.Append(" tris: ");
			this._builder.Append(this._trisRecorder.LastValue);
			this._builder.Append(" rs: ");
			this._builder.Append(XRSettings.eyeTextureResolutionScale);
			this._builder.Append('/');
			this._builder.Append(XRSettings.renderViewportScale);
			this._builder.Append('/');
			this._builder.Append((universalRenderPipelineAsset != null) ? universalRenderPipelineAsset.renderScale : 1f);
			this._builder.AppendLine(" ");
			this._builder.Append("Memory: ");
			this._builder.Append(Profiler.GetMonoUsedSizeLong() / 1048576L);
			this._builder.AppendLine("M");
			if (GorillaComputer.instance != null)
			{
				DateTime serverTime = GorillaComputer.instance.GetServerTime();
				this._builder.Append((serverTime.Year > 2020) ? "<color=#00FFAA>" : "<color=#FF3333>");
				this._builder.Append(serverTime.ToString());
				this._builder.AppendLine("</color>");
			}
			else
			{
				this._builder.AppendLine("<color=#FF3333>Server Time Unavailable</color>");
			}
			ZoneDef currentNode = instance.offlineVRRig.zoneEntity.currentNode;
			if (currentNode != null && (currentNode != this._lastZone || currentNode.zoneId != this._lastZoneId || currentNode.subZoneId != this._lastSubZoneId))
			{
				this._lastZone = currentNode;
				this._lastZoneId = currentNode.zoneId;
				this._lastSubZoneId = currentNode.subZoneId;
				this._zones = string.Format("{0}/{1}/{2}", currentNode.gameObject.name.ToUpperInvariant(), currentNode.zoneId, currentNode.subZoneId);
			}
			if (NetworkSystem.Instance.IsMasterClient)
			{
				this._builder.Append("H");
			}
			if (NetworkSystem.Instance.InRoom)
			{
				if (NetworkSystem.Instance.SessionIsPrivate)
				{
					this._builder.Append("Pri ");
				}
				else
				{
					this._builder.Append("Pub ");
				}
			}
			else
			{
				this._builder.Append("DC ");
			}
			this._builder.Append("z: <color=\"green\">");
			this._builder.Append(this._zones);
			this._builder.AppendLine("</color>");
			if (NetworkSystem.Instance.InRoom)
			{
				GorillaGameManager instance2 = GorillaGameManager.instance;
				if (instance2 != null)
				{
					GorillaTagCompetitiveManager gorillaTagCompetitiveManager = instance2 as GorillaTagCompetitiveManager;
					if (gorillaTagCompetitiveManager != null)
					{
						RankedMultiplayerScore scoring = gorillaTagCompetitiveManager.GetScoring();
						this._builder.Append("Ranked Mode ELO: ");
						this._builder.Append(scoring.Progression.GetEloScore());
						this._builder.Append("  Tier: ");
						this._builder.AppendLine(scoring.Progression.GetRankedProgressionTierName());
						RankedMultiplayerScore.PlayerScoreInRound inGameScoreForSelf = scoring.GetInGameScoreForSelf();
						this._builder.Append("Tags: ");
						this._builder.Append(inGameScoreForSelf.NumTags);
						this._builder.Append("  Defense: ");
						this._builder.Append(Mathf.RoundToInt(inGameScoreForSelf.PointsOnDefense));
						this._builder.Append("  Score: ");
						this._builder.Append(Mathf.RoundToInt(scoring.ComputeGameScore(inGameScoreForSelf.NumTags, inGameScoreForSelf.PointsOnDefense)));
						this._builder.AppendLine();
						if (gorillaTagCompetitiveManager.ShowDebugPing)
						{
							this._builder.AppendLine("Server MatchID Ping!");
						}
					}
				}
			}
			switch (this._currentState)
			{
			case DebugHudStats.State.ShowStats:
			{
				this._builder.AppendLine("\nStats:\n");
				Vector3 averagedVelocity = GTPlayer.Instance.AveragedVelocity;
				Vector3 headCenterPosition = GTPlayer.Instance.HeadCenterPosition;
				float magnitude = averagedVelocity.magnitude;
				this._groundVelocity = averagedVelocity;
				this._groundVelocity.y = 0f;
				this._builder.Append("v: ");
				this._builder.Append(magnitude.ToString("F1"));
				this._builder.Append(" m/s\t\todo: ");
				this._builder.Append(this._distanceMoved.ToString("F2"));
				this._builder.Append("m\tswam: ");
				this._builder.Append(this._distanceSwam.ToString("F2"));
				this._builder.AppendLine("m");
				this._builder.Append("ground: ");
				this._builder.Append(this._groundVelocity.magnitude.ToString("F1"));
				this._builder.Append(" m/s\thead: ");
				this._builder.AppendLine(headCenterPosition.ToString("F2"));
				break;
			}
			case DebugHudStats.State.HandPrecision:
				this.AppendHandPrecision();
				break;
			case DebugHudStats.State.ShowRBs:
				this._builder.AppendLine("\nRigid Body Locator\n");
				break;
			case DebugHudStats.State.TimeAdjust:
			{
				this._builder.AppendLine("\nAdjust Time\n");
				this._builder.AppendLine("Press [A] to advance one hour [+ R Grip to go back one hour]");
				this._builder.AppendLine("Press [B] to advance five minutes [+ R Grip to go back one minute]");
				this._builder.AppendLine("Press [R] Trigger to advance one day [+ R Grip to go back one day]");
				BetterDayNightManager instance3 = BetterDayNightManager.instance;
				this._builder.Append("\nAdjust Environment ");
				this._builder.Append(instance3.currentTimeIndex + 1);
				this._builder.Append('/');
				this._builder.Append(instance3.timeOfDayRange.Length);
				this._builder.Append(" : ");
				this._builder.Append(instance3.CurrentWeather().ToString());
				this._builder.AppendLine(" \n");
				this._builder.AppendLine("[L STICK L/R] to change Time Of Day. [L STICK U/D] to change Weather.");
				break;
			}
			case DebugHudStats.State.RecordingMode:
				this._builder.AppendLine("\nMo-Cap Recording:\n");
				break;
			}
			this.text.SetText(this._builder);
		}
		this._updateTimer = 0f;
		if (this._buttonDown && this._currentState != DebugHudStats.State.RecordingMode)
		{
			this._btnDownTime += Time.deltaTime / this.delayUpdateRate;
			if (this._btnDownTime >= 15f)
			{
				base.gameObject.SetActive(false);
			}
			this.dismiss.SetText("let go of that button in the next {0:1} seconds or the debug hud will vanish forever", 15f - this._btnDownTime);
		}
		DebugHudStats.SetActiveIfChanged(this.dismiss.gameObject, this._buttonDown && this._currentState != DebugHudStats.State.RecordingMode && this._btnDownTime > 5f);
	}

	private static void SetActiveIfChanged(GameObject go, bool active)
	{
		if (go.activeSelf != active)
		{
			go.SetActive(active);
		}
	}

	private void ChangeTOD(int v)
	{
		int num = (BetterDayNightManager.instance.currentTimeIndex + BetterDayNightManager.instance.timeOfDayRange.Length + v) % BetterDayNightManager.instance.timeOfDayRange.Length;
		BetterDayNightManager.instance.SetTimeOfDay(num, false);
		BetterDayNightManager.instance.SetOverrideIndex(num);
		BetterDayNightManager.instance.SetFixedWeather((BetterDayNightManager.WeatherType)this._fixedWeathers.GetValue(this._fixedWeatherIndex), false);
	}

	private void ChangeWeather(int v)
	{
		this._fixedWeatherIndex = (this._fixedWeatherIndex + this._fixedWeathers.Length + v) % this._fixedWeathers.Length;
		BetterDayNightManager.instance.SetFixedWeather((BetterDayNightManager.WeatherType)this._fixedWeathers.GetValue(this._fixedWeatherIndex), false);
	}

	private void NextState(bool fwd)
	{
		PlayerGameEvents.OnPlayerMoved -= this.OnPlayerMoved;
		PlayerGameEvents.OnPlayerSwam -= this.OnPlayerSwam;
		this.logging.gameObject.SetActive(false);
		this.logging.pageToDisplay = 1;
		if (this._currentState == DebugHudStats.State.TimeAdjust)
		{
			BetterDayNightManager.instance.ClearFixedWeather(false);
		}
		switch (this._currentState)
		{
		case DebugHudStats.State.Inactive:
			this._currentState = (fwd ? DebugHudStats.State.Active : DebugHudStats.State.TimeAdjust);
			break;
		case DebugHudStats.State.Active:
			this._currentState = (fwd ? DebugHudStats.State.ShowLog : DebugHudStats.State.Inactive);
			break;
		case DebugHudStats.State.ShowLog:
			this._currentState = (fwd ? DebugHudStats.State.ShowError : DebugHudStats.State.Active);
			break;
		case DebugHudStats.State.ShowError:
			this._currentState = (fwd ? DebugHudStats.State.ShowStats : DebugHudStats.State.ShowLog);
			break;
		case DebugHudStats.State.ShowStats:
			this._currentState = (fwd ? DebugHudStats.State.HandPrecision : DebugHudStats.State.ShowError);
			break;
		case DebugHudStats.State.HandPrecision:
			this._currentState = (fwd ? DebugHudStats.State.ShowRBs : DebugHudStats.State.ShowStats);
			break;
		case DebugHudStats.State.ShowRBs:
			this._currentState = (fwd ? DebugHudStats.State.TitleDataMonitor : DebugHudStats.State.HandPrecision);
			break;
		case DebugHudStats.State.TimeAdjust:
			this._currentState = (fwd ? DebugHudStats.State.Inactive : DebugHudStats.State.TitleDataMonitor);
			break;
		case DebugHudStats.State.RecordingMode:
			this._currentState = (fwd ? DebugHudStats.State.Inactive : DebugHudStats.State.TimeAdjust);
			break;
		case DebugHudStats.State.TitleDataMonitor:
			this._currentState = (fwd ? DebugHudStats.State.TimeAdjust : DebugHudStats.State.ShowRBs);
			break;
		}
		if (this._currentState == DebugHudStats.State.TimeAdjust)
		{
			BetterDayNightManager.instance.SetFixedWeather((BetterDayNightManager.WeatherType)this._fixedWeathers.GetValue(this._fixedWeatherIndex), false);
		}
		this.ResetHandPrecisionWindow();
		this.UpdateLog();
	}

	private void SampleHandPrecision()
	{
		GTPlayer instance = GTPlayer.Instance;
		if (instance == null)
		{
			return;
		}
		if (instance.AveragedVelocity.magnitude > 0.1f * instance.scale)
		{
			return;
		}
		Vector3 position = instance.headCollider.transform.position;
		this.AddHandPrecisionSample(instance.DebugHandPrecisionErrorLeft, instance.GetHandFollower(true).position - position);
		this.AddHandPrecisionSample(instance.DebugHandPrecisionErrorRight, instance.GetHandFollower(false).position - position);
	}

	private void AddHandPrecisionSample(double error, Vector3 cameraToHand)
	{
		if (error < 0.0)
		{
			return;
		}
		this._handErrSumSq += error * error;
		this._handErrMax = Math.Max(this._handErrMax, error);
		this._handErrCount++;
		float magnitude = cameraToHand.magnitude;
		if (magnitude > 0f)
		{
			this._handAngleMax = Math.Max(this._handAngleMax, error / (double)magnitude * 57.29577951308232 * 60.0);
		}
	}

	private void ResetHandPrecisionWindow()
	{
		this._handErrSumSq = 0.0;
		this._handErrMax = 0.0;
		this._handAngleMax = 0.0;
		this._handErrCount = 0;
	}

	private void AppendHandPrecision()
	{
		GTPlayer instance = GTPlayer.Instance;
		this._builder.AppendLine("\nHand Precision");
		Vector3 position = instance.headCollider.transform.position;
		float num = Mathf.Max(Mathf.Abs(position.x), Mathf.Max(Mathf.Abs(position.y), Mathf.Abs(position.z)));
		double num2 = ((num > 0f) ? Math.Pow(2.0, Math.Floor(Math.Log((double)num, 2.0)) - 23.0) : 0.0);
		float scale = instance.scale;
		this._builder.Append("scale: ");
		this._builder.Append(scale.ToString("F3"));
		this._builder.Append("  |pos|: ");
		this._builder.Append(num.ToString("F0"));
		this._builder.Append("m  float step: ");
		this._builder.Append((num2 * 1000000.0).ToString("F1"));
		this._builder.AppendLine("um");
		if (this._handErrCount == 0)
		{
			this._builder.AppendLine("no samples (hands touching or player moving)");
		}
		else
		{
			double num3 = Math.Sqrt(this._handErrSumSq / (double)this._handErrCount);
			this._builder.Append("hand err rms: ");
			this._builder.Append((num3 * 1000000.0).ToString("F1"));
			this._builder.Append("um  max: ");
			this._builder.Append((this._handErrMax * 1000000.0).ToString("F1"));
			this._builder.Append("um (");
			this._builder.Append(((num2 > 0.0) ? (this._handErrMax / num2) : 0.0).ToString("F1"));
			this._builder.AppendLine(" steps)");
			this._builder.Append("max angle: ");
			this._builder.Append(this._handAngleMax.ToString("F2"));
			this._builder.AppendLine("' (1px ~ 2.4' on Quest 3)");
			this._builder.Append("at normal size: rms ");
			this._builder.Append((num3 / (double)scale * 1000.0).ToString("F2"));
			this._builder.Append("mm  max ");
			this._builder.Append((this._handErrMax / (double)scale * 1000.0).ToString("F2"));
			this._builder.AppendLine("mm");
		}
		this._builder.AppendLine("Measures the hand target only; rig/IK/GPU error is on top of this.");
		this.ResetHandPrecisionWindow();
	}

	private void DisplayLog(List<string> log)
	{
		this.logging.gameObject.SetActive(true);
		this._logBuilder.Clear();
		for (int i = log.Count - 1; i >= 0; i--)
		{
			this._logBuilder.Append(log[i]);
			this._logBuilder.Append('\n');
		}
		this.logging.SetText(this._logBuilder);
		this.UpdateLogTitle();
	}

	private async void UpdateLogTitle()
	{
		await Task.Yield();
		this._logTitleBuilder.Clear();
		this._logTitleBuilder.Append(this.LogTitleFromState(this._currentState));
		this._logTitleBuilder.Append(" <<[B] turn page [A]>> (");
		this._logTitleBuilder.Append(this.logging.pageToDisplay);
		this._logTitleBuilder.Append('/');
		this._logTitleBuilder.Append(this.logging.textInfo.pageCount);
		this._logTitleBuilder.Append(')');
		this.logPage.SetText(this._logTitleBuilder);
	}

	private string LogTitleFromState(DebugHudStats.State s)
	{
		if (s == DebugHudStats.State.ShowLog)
		{
			return "Debug Log";
		}
		if (s == DebugHudStats.State.ShowError)
		{
			return "Error Log";
		}
		if (s != DebugHudStats.State.TitleDataMonitor)
		{
			return string.Empty;
		}
		return "Title Data Log";
	}

	private string ColorFromState(DebugHudStats.State s)
	{
		switch (s)
		{
		case DebugHudStats.State.ShowLog:
			return "\"yellow\"";
		case DebugHudStats.State.ShowError:
			return "\"orange\"";
		case DebugHudStats.State.ShowStats:
			return "\"green\"";
		case DebugHudStats.State.ShowRBs:
			return "\"red\"";
		case DebugHudStats.State.RecordingMode:
			return "\"purple\"";
		case DebugHudStats.State.TitleDataMonitor:
			return "#00ffff";
		}
		return "#ffffff";
	}

	private static string ColorFromFramerateHealth(GorillaTagger.FramerateHealthLevel health)
	{
		switch (health)
		{
		case GorillaTagger.FramerateHealthLevel.Good:
			return "\"green\"";
		case GorillaTagger.FramerateHealthLevel.Fair:
			return "\"yellow\"";
		case GorillaTagger.FramerateHealthLevel.Weak:
			return "#ff8080";
		case GorillaTagger.FramerateHealthLevel.Poor:
			return "#ff0000";
		default:
			return "#ffffff";
		}
	}

	private static string FramerateHealthName(GorillaTagger.FramerateHealthLevel health)
	{
		switch (health)
		{
		case GorillaTagger.FramerateHealthLevel.Good:
			return "Good";
		case GorillaTagger.FramerateHealthLevel.Fair:
			return "Fair";
		case GorillaTagger.FramerateHealthLevel.Weak:
			return "Weak";
		case GorillaTagger.FramerateHealthLevel.Poor:
			return "Poor";
		default:
			return "Unknown";
		}
	}

	private void OnPlayerSwam(float distance, float speed)
	{
		if (distance > 0.005f)
		{
			this._distanceSwam += distance;
		}
	}

	private void OnPlayerMoved(float distance, float speed)
	{
		if (distance > 0.005f)
		{
			this._distanceMoved += distance;
		}
	}

	private void OnEnable()
	{
		Application.logMessageReceived += this.LogMessageReceived;
		PlayFabTitleDataCache.OnValueRetieved = (Action<string, string>)Delegate.Combine(PlayFabTitleDataCache.OnValueRetieved, new Action<string, string>(this.TDValueRetrieved));
		PlayFabTitleDataCache.OnCachedValueRetieved = (Action<string, string>)Delegate.Combine(PlayFabTitleDataCache.OnCachedValueRetieved, new Action<string, string>(this.TDCachedValueRetrieved));
	}

	private void TDValueRetrieved(string arg1, string arg2)
	{
		this._logTD.Add(string.Format(" >{0:F2}> TitleData[ <color=#ffaaff>{1}</color> ] = {2}", Time.realtimeSinceStartup, arg1, arg2));
		if (this._logTD.Count > 1000)
		{
			this._logTD.RemoveAt(0);
		}
		this.UpdateLog();
	}

	private void TDCachedValueRetrieved(string arg1, string arg2)
	{
		this._logTD.Add(string.Format(" >{0:F2}> TitleData[ <color=#00ffff>{1}</color> ] = {2}", Time.realtimeSinceStartup, arg1, arg2));
		if (this._logTD.Count > 1000)
		{
			this._logTD.RemoveAt(0);
		}
		this.UpdateLog();
	}

	private void OnDisable()
	{
		PlayFabTitleDataCache.OnValueRetieved = (Action<string, string>)Delegate.Remove(PlayFabTitleDataCache.OnValueRetieved, new Action<string, string>(this.TDValueRetrieved));
		PlayFabTitleDataCache.OnCachedValueRetieved = (Action<string, string>)Delegate.Remove(PlayFabTitleDataCache.OnCachedValueRetieved, new Action<string, string>(this.TDCachedValueRetrieved));
		Application.logMessageReceived -= this.LogMessageReceived;
	}

	private void LogMessageReceived(string condition, string stackTrace, LogType type)
	{
		string text = string.Format(" >{0:F2}> {1}{2}</color>", Time.realtimeSinceStartup, DebugHudStats.GetColorStringFromLogType(type), condition);
		if (this._pLog != condition)
		{
			this._logMessage.Add(text);
		}
		else
		{
			this._logMessage[this._logMessage.Count - 1] = text;
		}
		this._pLog = condition;
		if (this._logMessage.Count > 100)
		{
			this._logMessage.RemoveAt(0);
		}
		if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
		{
			this._logError.Add(text + "\n" + stackTrace);
			if (this._logError.Count > 100)
			{
				this._logError.RemoveAt(0);
			}
		}
		this.UpdateLog();
	}

	private void UpdateLog()
	{
		this._logDirty = true;
	}

	private void RefreshLog()
	{
		DebugHudStats.State currentState = this._currentState;
		if (currentState == DebugHudStats.State.ShowLog)
		{
			this.DisplayLog(this._logMessage);
			return;
		}
		if (currentState == DebugHudStats.State.ShowError)
		{
			this.DisplayLog(this._logError);
			return;
		}
		if (currentState != DebugHudStats.State.TitleDataMonitor)
		{
			return;
		}
		this.DisplayLog(this._logTD);
	}

	private static string GetColorStringFromLogType(LogType type)
	{
		switch (type)
		{
		case LogType.Error:
		case LogType.Assert:
		case LogType.Exception:
			return "<color=\"red\">";
		case LogType.Warning:
			return "<color=\"yellow\">";
		}
		return "<color=\"white\">";
	}

	private void OnZoneChanged(ZoneData[] zoneData)
	{
		this._zones = string.Empty;
		for (int i = 0; i < zoneData.Length; i++)
		{
			if (zoneData[i].active)
			{
				this._zones = this._zones + zoneData[i].zone.ToString().ToUpper() + "; ";
			}
		}
	}

	public static int FPS_THRESHOLD = 89;

	[SerializeField]
	public TMP_Text text;

	[SerializeField]
	public TMP_Text logging;

	[SerializeField]
	public TMP_Text logPage;

	[SerializeField]
	private TMP_Text fpsWarning;

	[SerializeField]
	private TMP_Text dismiss;

	[SerializeField]
	private float delayUpdateRate = 0.25f;

	private float _updateTimer;

	private float _firstAwake;

	private bool _leftHandTracked;

	private bool _rightHandTracked;

	private StringBuilder _builder;

	private StringBuilder _logBuilder = new StringBuilder(4096);

	private StringBuilder _logTitleBuilder = new StringBuilder(64);

	private Vector3 _averagedVelocity;

	private Vector3 _groundVelocity;

	private Vector3 _centerHeadPos;

	private float _distanceMoved;

	private float _distanceSwam;

	private List<string> _logMessage = new List<string>();

	private List<string> _logError = new List<string>();

	private List<string> _logTD = new List<string>();

	private bool _buttonDown;

	private bool _buttonDownBack;

	private bool _spoofIds;

	private int _lowFps;

	private string _zones;

	private GroupJoinZoneAB _lastGroupJoinZone;

	private ZoneDef _lastZone;

	private GTZone _lastZoneId;

	private GTSubZone _lastSubZoneId;

	private DebugHudStats.State _currentState = DebugHudStats.State.Active;

	private ProfilerRecorder _drawCallsRecorder;

	private ProfilerRecorder _trisRecorder;

	private string _pLog;

	private bool _logDirty;

	private bool _button1Down;

	private bool _button2Down;

	private bool _button3Down;

	private bool _button5Down;

	private bool _button6Down;

	private bool _button7Down;

	private bool _button8Down;

	private double _handErrSumSq;

	private double _handErrMax;

	private double _handAngleMax;

	private int _handErrCount;

	[SerializeField]
	private StringTable betaTitleDataOveride;

	private Array _fixedWeathers;

	private int _fixedWeatherIndex;

	private float _btnDownTime;

	private enum State
	{
		Inactive,
		Active,
		ShowLog,
		ShowError,
		ShowStats,
		HandPrecision,
		ShowRBs,
		TimeAdjust,
		RecordingMode,
		TitleDataMonitor
	}
}
