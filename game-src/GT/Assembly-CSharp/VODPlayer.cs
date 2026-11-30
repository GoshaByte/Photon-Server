using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GorillaNetworking;
using KID.Model;
using Newtonsoft.Json;
using PlayFab;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Video;

[AddComponentMenu("GorillaTag/Environment/VOD Player")]
public class VODPlayer : MonoBehaviour, IGorillaSliceableSimple
{
	public static Material StandbyMaterial
	{
		get
		{
			return VODPlayer._standbyMaterial;
		}
	}

	private void Awake()
	{
		VODPlayer._standbyMaterial = this.standbyMaterial;
	}

	public async void OnEnable()
	{
		VODPlayer.state = VODPlayer.State.INITIALIZING;
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
		VODTarget.AlertEnabled = (Action<VODTarget>)Delegate.Combine(VODTarget.AlertEnabled, new Action<VODTarget>(this.VODTarget_AlertEnabled));
		VODTarget.AlertDisabled = (Action<VODTarget>)Delegate.Combine(VODTarget.AlertDisabled, new Action<VODTarget>(this.VODTarget_AlertDisabled));
		VODTarget.RequestReplay = (Action<VODTarget>)Delegate.Combine(VODTarget.RequestReplay, new Action<VODTarget>(this.VODTarget_RequestReplay));
		PlayerPrefFlags.OnFlagChange = (Action<PlayerPrefFlags.Flag, bool>)Delegate.Combine(PlayerPrefFlags.OnFlagChange, new Action<PlayerPrefFlags.Flag, bool>(this.PlayerPreFlagChange));
		this.playerPrefMuted = PlayerPrefFlags.Check(PlayerPrefFlags.Flag.GTV_MUTED);
		if (this.voiceChatPermRequiredList == null)
		{
			this.voiceChatPermRequiredList = new List<VODPlayer.VODStream.VODStreamChannel>(this.voiceChatPermRequired);
		}
		if (this.player == null)
		{
			this.player = base.GetComponent<VideoPlayer>();
			this.player.loopPointReached += this.Player_loopPointReached;
			this.audioSource = base.GetComponentInChildren<AudioSource>();
			while (PlayFabTitleDataCache.Instance == null)
			{
				await Task.Yield();
			}
			this.tdGot = 0;
			for (int i = 0; i < this.titleDataKey.Length; i++)
			{
				PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey[i], new Action<string>(this.onTD), new Action<PlayFabError>(this.onTDError), false);
			}
			this.waitOnServerTimeAndSchedule();
		}
	}

	private void VODTarget_RequestReplay(VODTarget target)
	{
		Debug.Log("VODTarget_RequestReplay");
		this.PlayPreviouStream(target, false);
	}

	private void PlayerPreFlagChange(PlayerPrefFlags.Flag flag, bool v)
	{
		if (flag == PlayerPrefFlags.Flag.GTV_MUTED)
		{
			this.playerPrefMuted = v;
		}
	}

	private async void waitOnServerTimeAndSchedule()
	{
		while (this.tdGot < this.titleDataKey.Length || GorillaComputer.instance == null || GorillaComputer.instance.GetServerTime().Year < 2000)
		{
			await Task.Yield();
		}
		if (this.schedule.hourly == null)
		{
			this.schedule.hourly = Array.Empty<VODPlayer.VODHourlyStream>();
		}
		if (this.schedule.hourly.Length == 0)
		{
			VODPlayer.state = VODPlayer.State.CRASHED;
			if (VODPlayer.OnCrash != null)
			{
				VODPlayer.OnCrash();
			}
			Debug.LogError("VOD :: CRASHED :: Nothing Scheduled");
			for (int i = 0; i < this.targets.Count; i++)
			{
				this.targets[i].ShowStatic(true);
			}
		}
		else
		{
			VODPlayer.state = VODPlayer.State.IDLE;
			for (int j = 0; j < this.targets.Count; j++)
			{
				this.targets[j].SetNext(this.GetNextStream(this.targets[j].Channel));
			}
			if (this.targets.Count > 0)
			{
				this.PlayPreviouStream();
			}
		}
	}

	private Material getStandby(VODTarget o)
	{
		if (!(o.StandbyOverride == null))
		{
			return o.StandbyOverride;
		}
		return this.standbyMaterial;
	}

	private void VODTarget_AlertEnabled(VODTarget o)
	{
		if (!this.targets.Contains(o))
		{
			if (VODPlayer.state == VODPlayer.State.CRASHED)
			{
				o.ShowStatic(true);
				return;
			}
			if (VODPlayer.state == VODPlayer.State.INITIALIZING)
			{
				this.targets.Add(o);
				o.Renderer.material = this.getStandby(o);
				return;
			}
			IEnumerable<VODPlayer.VODStream.VODStreamChannel> priorityChannelArray = this.getPriorityChannelArray();
			this.targets.Add(o);
			bool flag = !priorityChannelArray.SequenceEqual<VODPlayer.VODStream.VODStreamChannel>(this.getPriorityChannelArray());
			if (VODPlayer.state == VODPlayer.State.RUNNING && this.player.isPlaying && o.VerifyChannel(this.playerChannel))
			{
				o.Renderer.material = this.playBackMaterial;
				return;
			}
			o.Renderer.material = this.getStandby(o);
			o.SetNext(this.GetNextStream(o.Channel));
			if ((!this.player.isPlaying && this.targets.Count == 1) || flag)
			{
				this.PlayPreviouStream();
			}
		}
	}

	private void VODTarget_AlertDisabled(VODTarget o)
	{
		if (this.targets.Contains(o))
		{
			IEnumerable<VODPlayer.VODStream.VODStreamChannel> priorityChannelArray = this.getPriorityChannelArray();
			this.targets.Remove(o);
			bool flag = !priorityChannelArray.SequenceEqual<VODPlayer.VODStream.VODStreamChannel>(this.getPriorityChannelArray());
			o.Renderer.material = ((o.StandbyOverride == null) ? this.standbyMaterial : o.StandbyOverride);
			o.ClearNext();
			if (this.playerBusy)
			{
				return;
			}
			if (this.player.isPlaying && (this.targets.Count == 0 || flag))
			{
				this.player.Stop();
			}
			if (this.targets.Count > 0 && flag)
			{
				this.PlayPreviouStream();
			}
		}
	}

	private void Player_loopPointReached(VideoPlayer source)
	{
		if (!this.playerBusy)
		{
			this.player.Stop();
			for (int i = 0; i < this.targets.Count; i++)
			{
				this.targets[i].Renderer.material = this.getStandby(this.targets[i]);
				this.targets[i].SetNext(this.GetNextStream(this.targets[i].Channel));
			}
		}
	}

	public void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
		this.player.loopPointReached -= this.Player_loopPointReached;
		VODTarget.AlertEnabled = (Action<VODTarget>)Delegate.Remove(VODTarget.AlertEnabled, new Action<VODTarget>(this.VODTarget_AlertEnabled));
		VODTarget.AlertDisabled = (Action<VODTarget>)Delegate.Remove(VODTarget.AlertDisabled, new Action<VODTarget>(this.VODTarget_AlertDisabled));
		VODTarget.RequestReplay = (Action<VODTarget>)Delegate.Remove(VODTarget.RequestReplay, new Action<VODTarget>(this.VODTarget_RequestReplay));
		PlayerPrefFlags.OnFlagChange = (Action<PlayerPrefFlags.Flag, bool>)Delegate.Remove(PlayerPrefFlags.OnFlagChange, new Action<PlayerPrefFlags.Flag, bool>(this.PlayerPreFlagChange));
	}

	private void OnDestroy()
	{
		VODTarget.AlertEnabled = (Action<VODTarget>)Delegate.Remove(VODTarget.AlertEnabled, new Action<VODTarget>(this.VODTarget_AlertEnabled));
		VODTarget.AlertDisabled = (Action<VODTarget>)Delegate.Remove(VODTarget.AlertDisabled, new Action<VODTarget>(this.VODTarget_AlertDisabled));
		VODTarget.RequestReplay = (Action<VODTarget>)Delegate.Remove(VODTarget.RequestReplay, new Action<VODTarget>(this.VODTarget_RequestReplay));
		PlayerPrefFlags.OnFlagChange = (Action<PlayerPrefFlags.Flag, bool>)Delegate.Remove(PlayerPrefFlags.OnFlagChange, new Action<PlayerPrefFlags.Flag, bool>(this.PlayerPreFlagChange));
	}

	void IGorillaSliceableSimple.SliceUpdate()
	{
		switch (VODPlayer.state)
		{
		case VODPlayer.State.INITIALIZING:
		case VODPlayer.State.CRASHED:
			return;
		case VODPlayer.State.IDLE:
			if (this.targets.Count > 0)
			{
				VODPlayer.state = VODPlayer.State.RUNNING;
			}
			return;
		case VODPlayer.State.RUNNING:
		{
			if (this.targets.Count == 0)
			{
				if (!this.playerBusy)
				{
					this.player.Stop();
				}
				VODPlayer.state = VODPlayer.State.IDLE;
				return;
			}
			if (this.player.isPlaying)
			{
				this.PositionAudio();
			}
			DateTime serverTime = GorillaComputer.instance.GetServerTime();
			DayOfWeek dayOfWeek = serverTime.DayOfWeek;
			int hour = serverTime.Hour;
			int minute = serverTime.Minute;
			if (minute == this.lastCheck)
			{
				return;
			}
			this.lastCheck = minute;
			List<VODPlayer.VODStream> list = new List<VODPlayer.VODStream>();
			for (int i = 0; i < this.schedule.hourly.Length; i++)
			{
				if (this.schedule.hourly[i].minute - minute == 0 && this.schedule.hourly[i].IsDateInRange(serverTime))
				{
					list.Add(this.schedule.hourly[i].stream);
				}
			}
			if (list.Count == 0)
			{
				return;
			}
			if (list.Count == 1)
			{
				this.StartPlayback(list[0], 1.0);
				return;
			}
			List<VODPlayer.VODStream.VODStreamChannel> priorityChannels = this.getPriorityChannels();
			for (int j = 0; j < list.Count; j++)
			{
				if (priorityChannels.Contains(list[j].ch))
				{
					this.StartPlayback(list[j], 1.0);
					return;
				}
			}
			return;
		}
		default:
			return;
		}
	}

	private List<VODPlayer.VODStream.VODStreamChannel> getPriorityChannels()
	{
		return new List<VODPlayer.VODStream.VODStreamChannel>(this.getPriorityChannelArray());
	}

	private VODPlayer.VODStream.VODStreamChannel[] getPriorityChannelArray()
	{
		float num = float.MaxValue;
		VODTarget vodtarget = null;
		for (int i = 0; i < this.targets.Count; i++)
		{
			if (this.targets[i].Distance < num)
			{
				num = this.targets[i].Distance;
				vodtarget = this.targets[i];
			}
		}
		if (vodtarget != null)
		{
			return vodtarget.Channel;
		}
		return new VODPlayer.VODStream.VODStreamChannel[0];
	}

	private bool CheckForCachedFile(string fileId, string extension, out string filePath)
	{
		string text = string.Format("V{0:X}.{1}", fileId.GetHashCode(), extension);
		filePath = Path.Combine(Application.persistentDataPath, text);
		if (File.Exists(filePath))
		{
			return true;
		}
		string text2 = Path.Combine(Application.persistentDataPath, "GTv_Cache");
		if (!Directory.Exists(text2))
		{
			Directory.CreateDirectory(text2);
		}
		filePath = Path.Combine(text2, text);
		return File.Exists(filePath);
	}

	private async Task<string> GetCachedFile(string url, string fileId, string extension)
	{
		string filePath;
		string text;
		if (this.CheckForCachedFile(fileId, extension, out filePath))
		{
			text = filePath;
		}
		else
		{
			UnityWebRequest www = new UnityWebRequest(url);
			www.downloadHandler = new DownloadHandlerBuffer();
			await www.SendWebRequest();
			if (www.result != UnityWebRequest.Result.Success)
			{
				Debug.LogError("VOD :: error :: " + www.error);
				text = null;
			}
			else
			{
				File.WriteAllBytes(filePath, www.downloadHandler.data);
				this.cache.Add(filePath);
				PlayerPrefs.SetString("_VODCache_", JsonConvert.SerializeObject(this.cache));
				text = filePath;
			}
		}
		return text;
	}

	private void Start()
	{
		this.cache = new List<string>();
		string @string = PlayerPrefs.GetString("_VODCache_");
		if (@string.IsNullOrEmpty())
		{
			return;
		}
		List<string> list = JsonConvert.DeserializeObject<List<string>>(@string);
		for (int i = 0; i < list.Count; i++)
		{
			if (File.Exists(list[i]))
			{
				if ((DateTime.Now - File.GetCreationTime(list[i])).TotalDays > 30.0)
				{
					File.Delete(list[i]);
				}
				else
				{
					this.cache.Add(list[i]);
				}
			}
		}
		PlayerPrefs.SetString("_VODCache_", JsonConvert.SerializeObject(this.cache));
	}

	private void PositionAudio()
	{
		float num = float.MaxValue;
		VODTarget vodtarget = null;
		if (!MusicManager.Instance.Locked)
		{
			for (int i = 0; i < this.targets.Count; i++)
			{
				if ((!this.playerPrefMuted || this.targets[i].Unmutable) && this.targets[i].AudioSettings.volume > 0f && this.targets[i].VerifyChannel(this.playerChannel))
				{
					float sqrMagnitude = (VRRig.LocalRig.transform.position - this.targets[i].transform.position).sqrMagnitude;
					if (sqrMagnitude < num)
					{
						vodtarget = this.targets[i];
						num = sqrMagnitude;
					}
				}
			}
		}
		if (vodtarget == null)
		{
			this.audioSource.volume = 0f;
			return;
		}
		this.audioSource.transform.position = vodtarget.transform.position;
		if (this.voiceChatPerm == null)
		{
			this.voiceChatPerm = KIDManager.GetPermissionDataByFeature(EKIDFeatures.Voice_Chat);
		}
		this.audioSource.volume = ((!this.voiceChatPermRequiredList.Contains(this.playerChannel) || this.voiceChatPerm.Enabled) ? vodtarget.AudioSettings.volume : 0f);
		this.audioSource.dopplerLevel = vodtarget.AudioSettings.dopplerLevel;
		this.audioSource.rolloffMode = vodtarget.AudioSettings.rolloffMode;
		this.audioSource.minDistance = vodtarget.AudioSettings.minDistance;
		this.audioSource.maxDistance = vodtarget.AudioSettings.maxDistance;
	}

	private void PlayPreviouStream()
	{
		this.PlayPreviouStream(null, true);
	}

	private void PlayPreviouStream(VODTarget vTarget, bool timeSync)
	{
		DateTime serverTime = GorillaComputer.instance.GetServerTime();
		int hour = serverTime.Hour;
		int minute = serverTime.Minute;
		DateTime dateTime = new DateTime(serverTime.Year, serverTime.Month, serverTime.Day, hour, minute, 0);
		int num = -1;
		List<VODPlayer.VODStream.VODStreamChannel> list = ((vTarget == null) ? this.getPriorityChannels() : new List<VODPlayer.VODStream.VODStreamChannel>(vTarget.Channel));
		for (int i = 0; i < this.schedule.hourly.Length; i++)
		{
			if (list.Contains(this.schedule.hourly[i].stream.ch) && this.schedule.hourly[i].minute <= minute && (!timeSync || this.schedule.hourly[i].IsDateInRange(serverTime)))
			{
				num = i;
			}
		}
		if (num >= 0)
		{
			double num2 = 0.0;
			if (timeSync)
			{
				num2 = serverTime.Subtract(dateTime.AddMinutes((double)(this.schedule.hourly[num].minute - minute))).TotalSeconds;
			}
			this.StartPlayback(this.schedule.hourly[num].stream, num2);
		}
	}

	private void StartPlayback(VODPlayer.VODStream str, double time)
	{
		VODPlayer.VODStream.VODStreamType type = str.type;
		if (type != VODPlayer.VODStream.VODStreamType.VIDEO)
		{
			if (type != VODPlayer.VODStream.VODStreamType.IMAGE)
			{
				return;
			}
			if (str.id.IsNullOrEmpty())
			{
				this.StartImagePlayback(str.url, str.url, str.duration, str.ch, time, null);
				return;
			}
			string text;
			if (this.CheckForCachedFile(str.id, "mp4", out text))
			{
				this.StartImagePlayback(text, str.id, str.duration, str.ch, time, text);
				return;
			}
			MothershipClientApiUnity.GetDLCFileDetails(str.id, delegate(SharedDownloadableFileResult result)
			{
				this.StartImagePlayback(result.url, str.id, str.duration, str.ch, time, null);
			}, delegate(MothershipError error, int status)
			{
				Debug.Log(string.Concat(new string[] { "VOD: FILE FETCH FAILED Mothership Error: ", error.MothershipErrorCode, " Trace ID: ", error.TraceId, " Message: ", error.Message }));
				if (!str.url.IsNullOrEmpty())
				{
					this.StartImagePlayback(str.url, str.url, str.duration, str.ch, time, null);
				}
			});
			return;
		}
		else
		{
			if (str.id.IsNullOrEmpty())
			{
				this.StartVideoPlayback(str.url, str.url, str.ch, time, null, null);
				return;
			}
			string text2;
			if (this.CheckForCachedFile(str.id, "mp4", out text2))
			{
				this.StartVideoPlayback(text2, str.id, str.ch, time, text2, null);
				return;
			}
			MothershipClientApiUnity.GetDLCFileDetails(str.id, delegate(SharedDownloadableFileResult result)
			{
				this.StartVideoPlayback(result.url, str.id, str.ch, time, null, null);
			}, delegate(MothershipError error, int status)
			{
				Debug.Log(string.Concat(new string[] { "VOD: FILE FETCH FAILED Mothership Error: ", error.MothershipErrorCode, " Trace ID: ", error.TraceId, " Message: ", error.Message }));
				if (!str.url.IsNullOrEmpty())
				{
					this.StartVideoPlayback(str.url, str.url, str.ch, time, null, null);
				}
			});
			return;
		}
	}

	private async void StartImagePlayback(string url, string fileId, int duration, VODPlayer.VODStream.VODStreamChannel ch, double time, string cachedUrl)
	{
		duration -= (int)time;
		if (duration > 0)
		{
			List<VODTarget> imageTargets = new List<VODTarget>();
			for (int i = 0; i < this.targets.Count; i++)
			{
				if (this.targets[i].VerifyChannel(ch))
				{
					imageTargets.Add(this.targets[i]);
					this.targets[i].Renderer.material = this.busyMaterial;
					this.targets[i].ClearNext();
				}
			}
			if (cachedUrl == null)
			{
				string text = await this.GetCachedFile(url, fileId, "png");
				cachedUrl = text;
			}
			if (cachedUrl == null)
			{
				Debug.LogError("VOD :: cache error :: " + url);
				for (int j = 0; j < imageTargets.Count; j++)
				{
					imageTargets[j].Renderer.material = this.getStandby(imageTargets[j]);
				}
			}
			else
			{
				UnityWebRequest www = new UnityWebRequest(cachedUrl);
				DownloadHandlerTexture downloadHandlerTexture = new DownloadHandlerTexture();
				www.downloadHandler = downloadHandlerTexture;
				await www.SendWebRequest();
				if (www.result != UnityWebRequest.Result.Success)
				{
					Debug.LogError("VOD :: error :: " + www.error + " :: " + downloadHandlerTexture.error);
					for (int k = 0; k < imageTargets.Count; k++)
					{
						imageTargets[k].Renderer.material = this.getStandby(imageTargets[k]);
					}
				}
				else
				{
					this.imageMaterial.mainTexture = downloadHandlerTexture.texture;
					for (int l = 0; l < imageTargets.Count; l++)
					{
						imageTargets[l].Renderer.material = this.imageMaterial;
					}
					await Task.Delay(duration * 1000);
					for (int m = 0; m < imageTargets.Count; m++)
					{
						if (imageTargets[m].Renderer.material == this.imageMaterial)
						{
							imageTargets[m].Renderer.material = this.getStandby(imageTargets[m]);
						}
					}
				}
			}
		}
	}

	private async void StartVideoPlayback(string url, string fileId, VODPlayer.VODStream.VODStreamChannel ch, double time, string cachedUrl, List<VODTarget> vodTargets = null)
	{
		if (!this.playerBusy)
		{
			this.playerBusy = true;
			if (this.player.isPlaying || vodTargets != null)
			{
				if (!this.getPriorityChannels().Contains(ch))
				{
					this.playerBusy = false;
					return;
				}
				this.player.Stop();
			}
			if (vodTargets == null)
			{
				vodTargets = new List<VODTarget>();
				for (int i = 0; i < this.targets.Count; i++)
				{
					if (this.targets[i].VerifyChannel(ch))
					{
						vodTargets.Add(this.targets[i]);
					}
				}
			}
			if (vodTargets.Count == 0)
			{
				this.playerBusy = false;
			}
			else
			{
				for (int j = 0; j < vodTargets.Count; j++)
				{
					vodTargets[j].Renderer.material = this.busyMaterial;
					vodTargets[j].ClearNext();
				}
				try
				{
					if (cachedUrl == null)
					{
						string text = await this.GetCachedFile(url, fileId, "mp4");
						cachedUrl = text;
					}
					if (cachedUrl == null)
					{
						Debug.LogError("VOD :: cache error :: " + url);
						this.playerBusy = false;
						return;
					}
					this.player.url = cachedUrl;
					this.player.Prepare();
					while (!this.player.isPrepared && Application.isPlaying)
					{
						await Task.Yield();
					}
					if (time >= this.player.length || VODPlayer.state != VODPlayer.State.RUNNING)
					{
						this.playerBusy = false;
						for (int k = 0; k < vodTargets.Count; k++)
						{
							vodTargets[k].Renderer.material = this.getStandby(vodTargets[k]);
						}
						return;
					}
					if (time > 0.0)
					{
						this.player.time = time;
					}
					this.player.Play();
					this.playerChannel = ch;
					this.PositionAudio();
				}
				catch (Exception ex)
				{
					Debug.LogException(ex);
				}
				for (int l = 0; l < vodTargets.Count; l++)
				{
					vodTargets[l].Renderer.material = this.playBackMaterial;
				}
				this.playerBusy = false;
			}
		}
	}

	private void onTD(string s)
	{
		this.tdGot++;
		if (s.IsNullOrEmpty())
		{
			Debug.LogError("Crash(\"No schedule data\")");
			return;
		}
		VODPlayer.VODStreamSchedule vodstreamSchedule = default(VODPlayer.VODStreamSchedule);
		try
		{
			vodstreamSchedule = JsonConvert.DeserializeObject<VODPlayer.VODStreamSchedule>(s);
		}
		catch (Exception ex)
		{
			Debug.LogError("Crash(\"Malformed schedule data\") :: " + ex.Message + " :: " + s);
			return;
		}
		if (vodstreamSchedule.hourly == null)
		{
			Debug.LogError("Crash(\"Schedule data has no hourly entries\") :: " + s);
			return;
		}
		for (int i = 0; i < vodstreamSchedule.hourly.Length; i++)
		{
			vodstreamSchedule.hourly[i].ValidateDate();
		}
		this.schedule.Merge(vodstreamSchedule);
	}

	private void onTDError(PlayFabError error)
	{
		this.tdGot++;
		Debug.LogError("TD Error: " + error.ErrorMessage);
	}

	private VODPlayer.VODNextStreamData GetNextStream(VODPlayer.VODStream.VODStreamChannel[] ch)
	{
		return this.GetNextStream(ch, (GorillaComputer.instance == null || GorillaComputer.instance.GetServerTime().Year < 2000) ? DateTime.UtcNow : GorillaComputer.instance.GetServerTime());
	}

	private VODPlayer.VODNextStreamData GetNextStream(VODPlayer.VODStream.VODStreamChannel[] ch, DateTime now)
	{
		List<VODPlayer.VODStream.VODStreamChannel> list = new List<VODPlayer.VODStream.VODStreamChannel>(ch);
		for (int i = 0; i < this.schedule.hourly.Length; i++)
		{
			if (!this.schedule.hourly[i].stream.hideUpNext && list.Contains(this.schedule.hourly[i].stream.ch) && this.schedule.hourly[i].minute > now.Minute)
			{
				DateTime dateTime = new DateTime(now.Year, now.Month, now.Day, now.Hour, this.schedule.hourly[i].minute, 0);
				return new VODPlayer.VODNextStreamData(this.schedule.hourly[i].stream.name, dateTime);
			}
		}
		for (int j = 0; j < this.schedule.hourly.Length; j++)
		{
			if (!this.schedule.hourly[j].stream.hideUpNext && list.Contains(this.schedule.hourly[j].stream.ch) && this.schedule.hourly[j].minute < now.Minute)
			{
				DateTime dateTime2 = new DateTime(now.Year, now.Month, now.Day, now.Hour, this.schedule.hourly[j].minute, 0).AddHours(1.0);
				return new VODPlayer.VODNextStreamData(this.schedule.hourly[j].stream.name, dateTime2);
			}
		}
		return new VODPlayer.VODNextStreamData(string.Empty, DateTime.MinValue);
	}

	public static string[] GetSchedule(VODPlayer.VODStreamSchedule schedule, VODPlayer.VODStream.VODStreamChannel[] ch)
	{
		return VODPlayer.GetSchedule(schedule, ch, (GorillaComputer.instance == null || GorillaComputer.instance.GetServerTime().Year < 2000) ? DateTime.UtcNow : GorillaComputer.instance.GetServerTime());
	}

	public static string[] GetSchedule(VODPlayer.VODStreamSchedule schedule, VODPlayer.VODStream.VODStreamChannel[] ch, DateTime now)
	{
		List<string> list = new List<string>();
		List<VODPlayer.VODStream.VODStreamChannel> list2 = new List<VODPlayer.VODStream.VODStreamChannel>(ch);
		for (int i = 0; i < schedule.hourly.Length; i++)
		{
			if (!schedule.hourly[i].stream.hideUpNext && list2.Contains(schedule.hourly[i].stream.ch) && schedule.hourly[i].minute > now.Minute)
			{
				DateTime dateTime = new DateTime(now.Year, now.Month, now.Day, now.Hour, schedule.hourly[i].minute, 0);
				list.Add(dateTime.ToShortTimeString() + " --- " + schedule.hourly[i].stream.name);
			}
		}
		for (int j = 0; j < schedule.hourly.Length; j++)
		{
			if (!schedule.hourly[j].stream.hideUpNext && list2.Contains(schedule.hourly[j].stream.ch) && schedule.hourly[j].minute < now.Minute)
			{
				list.Add(new DateTime(now.Year, now.Month, now.Day, now.Hour, schedule.hourly[j].minute, 0).AddHours(1.0).ToShortTimeString() + " --- " + schedule.hourly[j].stream.name);
			}
		}
		return list.ToArray();
	}

	public static Dictionary<VODPlayer.VODStream.VODStreamChannel, List<string>> GetSchedule(VODPlayer.VODStreamSchedule schedule)
	{
		return VODPlayer.GetSchedule(schedule, (GorillaComputer.instance == null || GorillaComputer.instance.GetServerTime().Year < 2000) ? DateTime.UtcNow : GorillaComputer.instance.GetServerTime());
	}

	public static Dictionary<VODPlayer.VODStream.VODStreamChannel, List<string>> GetSchedule(VODPlayer.VODStreamSchedule schedule, DateTime now)
	{
		Dictionary<VODPlayer.VODStream.VODStreamChannel, List<string>> dictionary = new Dictionary<VODPlayer.VODStream.VODStreamChannel, List<string>>();
		for (int i = 0; i < schedule.hourly.Length; i++)
		{
			if (!schedule.hourly[i].stream.hideUpNext && schedule.hourly[i].minute > now.Minute)
			{
				DateTime dateTime = new DateTime(now.Year, now.Month, now.Day, now.Hour, schedule.hourly[i].minute, 0);
				if (!dictionary.ContainsKey(schedule.hourly[i].stream.ch))
				{
					dictionary.Add(schedule.hourly[i].stream.ch, new List<string>());
				}
				dictionary[schedule.hourly[i].stream.ch].Add(dateTime.ToShortTimeString() + " --- " + schedule.hourly[i].stream.name);
			}
		}
		for (int j = 0; j < schedule.hourly.Length; j++)
		{
			if (!schedule.hourly[j].stream.hideUpNext && schedule.hourly[j].minute < now.Minute)
			{
				DateTime dateTime2 = new DateTime(now.Year, now.Month, now.Day, now.Hour, schedule.hourly[j].minute, 0).AddHours(1.0);
				if (!dictionary.ContainsKey(schedule.hourly[j].stream.ch))
				{
					dictionary.Add(schedule.hourly[j].stream.ch, new List<string>());
				}
				dictionary[schedule.hourly[j].stream.ch].Add(dateTime2.ToShortTimeString() + " --- " + schedule.hourly[j].stream.name);
			}
		}
		return dictionary;
	}

	private static Material _standbyMaterial;

	private const string PlayerPrefKey_Cache = "_VODCache_";

	public static Action OnCrash;

	public static VODPlayer.State state;

	private VideoPlayer player;

	private AudioSource audioSource;

	private VODPlayer.VODStreamSchedule schedule;

	[SerializeField]
	private string[] titleDataKey;

	[SerializeField]
	private Material standbyMaterial;

	[SerializeField]
	private Material playBackMaterial;

	[SerializeField]
	private Material busyMaterial;

	[SerializeField]
	private Material imageMaterial;

	[SerializeField]
	private VODPlayer.VODStream.VODStreamChannel[] voiceChatPermRequired;

	private List<VODTarget> targets = new List<VODTarget>();

	private List<VODPlayer.VODStream.VODStreamChannel> voiceChatPermRequiredList;

	private int lastCheck;

	private List<string> cache = new List<string>();

	private bool playerBusy;

	private VODPlayer.VODStream.VODStreamChannel playerChannel;

	private int tdGot;

	private Permission voiceChatPerm;

	private bool playerPrefMuted;

	public enum State
	{
		INITIALIZING,
		IDLE,
		RUNNING,
		CRASHED
	}

	public struct VODNextStreamData
	{
		public VODNextStreamData(string title, DateTime startTime)
		{
			this.Title = title;
			this.StartTime = startTime;
		}

		public string Title;

		public DateTime StartTime;
	}

	[Serializable]
	public struct VODStreamSchedule
	{
		internal void Merge(VODPlayer.VODStreamSchedule subSchedule)
		{
			List<VODPlayer.VODHourlyStream> list = new List<VODPlayer.VODHourlyStream>();
			if (this.hourly != null)
			{
				list.AddRange(this.hourly);
			}
			for (int i = 0; i < subSchedule.hourly.Length; i++)
			{
				list.Add(subSchedule.hourly[i]);
				int num = 0;
				while (subSchedule.hourly[i].repeats != null && num < subSchedule.hourly[i].repeats.Length)
				{
					VODPlayer.VODHourlyStream vodhourlyStream = default(VODPlayer.VODHourlyStream);
					vodhourlyStream.stream = subSchedule.hourly[i].stream;
					vodhourlyStream.minute = subSchedule.hourly[i].repeats[num];
					vodhourlyStream.startDateTime = subSchedule.hourly[i].startDateTime;
					vodhourlyStream.endDateTime = subSchedule.hourly[i].endDateTime;
					vodhourlyStream.ValidateDate();
					list.Add(vodhourlyStream);
					num++;
				}
			}
			list.Sort();
			this.hourly = list.ToArray();
		}

		public VODPlayer.VODHourlyStream[] hourly;
	}

	[Serializable]
	public struct VODStream
	{
		public string displayTitle
		{
			get
			{
				if (!this.hideUpNext)
				{
					return this.name;
				}
				return string.Empty;
			}
		}

		public string name;

		public bool hideUpNext;

		public string id;

		[Obsolete]
		public string url;

		public VODPlayer.VODStream.VODStreamType type;

		public int duration;

		public VODPlayer.VODStream.VODStreamChannel ch;

		public enum VODStreamType
		{
			VIDEO,
			IMAGE
		}

		public enum VODStreamChannel
		{
			DEFAULT,
			VIM,
			MM,
			GCORP,
			EVENT,
			FEATURED,
			MOTD
		}
	}

	[Serializable]
	public struct VODHourlyStream : IComparable<VODPlayer.VODHourlyStream>
	{
		public int CompareTo(VODPlayer.VODHourlyStream other)
		{
			return this.minute - other.minute;
		}

		public void ValidateDate()
		{
			try
			{
				this.startDT = DateTime.Parse(this.startDateTime);
			}
			catch
			{
				this.startDT = DateTime.Parse("1/1/0001");
			}
			try
			{
				this.endDT = DateTime.Parse(this.endDateTime);
			}
			catch
			{
				this.endDT = DateTime.Parse("1/1/3001");
			}
			this.startDateTime = this.startDT.ToString();
			this.endDateTime = this.endDT.ToString();
		}

		internal bool IsDateInRange(DateTime serverTime)
		{
			return serverTime >= this.startDT && serverTime <= this.endDT;
		}

		internal DateTime ClampedDateTime(DateTime dateTime)
		{
			if (dateTime < this.startDT)
			{
				return this.startDT;
			}
			if (dateTime > this.endDT)
			{
				return this.endDT;
			}
			return dateTime;
		}

		public VODPlayer.VODStream stream;

		[Range(0f, 59f)]
		public int minute;

		[Range(0f, 59f)]
		public int[] repeats;

		public string startDateTime;

		private DateTime startDT;

		public string endDateTime;

		private DateTime endDT;
	}
}
