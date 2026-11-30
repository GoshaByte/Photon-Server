using System;
using GorillaExtensions;
using GorillaNetworking;
using GorillaTag;
using Sirenix.OdinInspector;
using UnityEngine;

public class SynchedMusicController : MonoBehaviour, IGorillaSliceableSimple, IBuildValidation
{
	private void Awake()
	{
		if (this.audioSource != null && !this.audioSource.TryGetComponent<MusicSource>(out this.musicSource))
		{
			this.DestroyForInvalidSetup("`audioSource` (\"" + this.audioSource.name + "\") has no MusicSource.");
			return;
		}
		this.musicSourceArray = new MusicSource[this.audioSourceArray.Length];
		for (int i = 0; i < this.audioSourceArray.Length; i++)
		{
			if (!this.audioSourceArray[i].TryGetComponent<MusicSource>(out this.musicSourceArray[i]))
			{
				this.DestroyForInvalidSetup(string.Format("`{0}[{1}]` (\"{2}\") has no {3}.", new object[]
				{
					"audioSourceArray",
					i,
					this.audioSourceArray[i].name,
					"MusicSource"
				}));
				return;
			}
		}
		for (int j = 0; j < this.syncedSongs.Length; j++)
		{
			for (int k = 0; k < this.syncedSongs[j].songLayers.Length; k++)
			{
				this.syncedSongs[j].songLayers[k].musicSources = new MusicSource[this.syncedSongs[j].songLayers[k].audioSources.Length];
				for (int l = 0; l < this.syncedSongs[j].songLayers[k].audioSources.Length; l++)
				{
					if (!this.syncedSongs[j].songLayers[k].audioSources[l].TryGetComponent<MusicSource>(out this.syncedSongs[j].songLayers[k].musicSources[l]))
					{
						this.DestroyForInvalidSetup(string.Concat(new string[]
						{
							string.Format("`{0}[{1}].{2}[{3}]", new object[] { "syncedSongs", j, "songLayers", k }),
							string.Format(".{0}[{1}]` ", "audioSources", l),
							"(\"",
							this.syncedSongs[j].songLayers[k].audioSources[l].name,
							"\") has no MusicSource."
						}));
						return;
					}
				}
			}
		}
	}

	private void DestroyForInvalidSetup(string reason)
	{
		Debug.LogError(string.Concat(new string[]
		{
			"Destroying GameObject \"",
			base.name,
			"\" because its SynchedMusicController has an invalid setup: ",
			reason,
			" Path: ",
			base.transform.GetPathQ()
		}), this);
		Object.Destroy(base.gameObject);
	}

	private void Start()
	{
		if (this.usingNewSyncedSongsCode)
		{
			this.New_Start();
			return;
		}
		this.totalLoopTime = 0L;
		MusicSource[] array = this.musicSourceArray;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].mute = PlayerPrefs.GetInt(this.locationName + "Muted", 0) != 0;
		}
		this.musicSource.mute = PlayerPrefs.GetInt(this.locationName + "Muted", 0) != 0;
		this.muteButton.isOn = this.musicSource.mute;
		this.muteButton.UpdateColor();
		for (int j = 0; j < this.muteButtons.Length; j++)
		{
			this.muteButtons[j].isOn = this.musicSource.mute;
			this.muteButtons[j].UpdateColor();
		}
		this.randomNumberGenerator = new Random(this.mySeed);
		this.GenerateSongStartRandomTimes();
		if (this.twoLayer)
		{
			array = this.musicSourceArray;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].clip.LoadAudioData();
			}
		}
	}

	public void SliceUpdate()
	{
		if (this.usingNewSyncedSongsCode)
		{
			this.New_Update();
			return;
		}
		if (GorillaComputer.instance.startupMillis == 0L || this.totalLoopTime == 0L || this.songStartTimes.Length == 0)
		{
			return;
		}
		this.isPlayingCurrently = this.musicSource.isPlaying;
		if (this.testPlay)
		{
			this.testPlay = false;
			if (this.usingMultipleSources && this.usingMultipleSongs)
			{
				this.musicSource = this.musicSourceArray[Random.Range(0, this.musicSourceArray.Length)];
				this.musicSource.clip = this.songsArray[Random.Range(0, this.songsArray.Length)];
				this.musicSource.time = 0f;
			}
			if (this.twoLayer)
			{
				this.StartPlayingSongs(0L, 0L);
			}
			else if (this.musicSource.volume != 0f)
			{
				this.musicSource.GTPlay();
			}
		}
		if (GorillaComputer.instance == null)
		{
			return;
		}
		this.currentTime = (GorillaComputer.instance.startupMillis + (long)(Time.realtimeSinceStartup * 1000f)) % this.totalLoopTime;
		if (!this.musicSource.isPlaying)
		{
			if (this.lastPlayIndex >= 0 && this.songStartTimes[this.lastPlayIndex % this.songStartTimes.Length] < this.currentTime && this.currentTime < this.songStartTimes[(this.lastPlayIndex + 1) % this.songStartTimes.Length])
			{
				if (this.twoLayer)
				{
					if (this.songStartTimes[this.lastPlayIndex] + (long)(this.musicSource.clip.length * 1000f) > this.currentTime)
					{
						this.StartPlayingSongs(this.songStartTimes[this.lastPlayIndex], this.currentTime);
						return;
					}
				}
				else if (this.usingMultipleSongs && this.usingMultipleSources)
				{
					if (this.songStartTimes[this.lastPlayIndex] + (long)(this.songsArray[this.audioClipsForPlaying[this.lastPlayIndex]].length * 1000f) > this.currentTime)
					{
						this.StartPlayingSong(this.songStartTimes[this.lastPlayIndex], this.currentTime, this.songsArray[this.audioClipsForPlaying[this.lastPlayIndex]], this.musicSourceArray[this.audioSourcesForPlaying[this.lastPlayIndex]]);
						return;
					}
				}
				else if (this.songStartTimes[this.lastPlayIndex] + (long)(this.musicSource.clip.length * 1000f) > this.currentTime)
				{
					this.StartPlayingSong(this.songStartTimes[this.lastPlayIndex], this.currentTime);
					return;
				}
			}
			else
			{
				for (int i = 0; i < this.songStartTimes.Length; i++)
				{
					if (this.songStartTimes[i] > this.currentTime)
					{
						this.lastPlayIndex = (i - 1) % this.songStartTimes.Length;
						return;
					}
				}
			}
		}
	}

	private void StartPlayingSong(long timeStarted, long currentTime)
	{
		if (this.musicSource.volume != 0f)
		{
			this.musicSource.GTPlay();
		}
		this.musicSource.time = (float)(currentTime - timeStarted) / 1000f;
	}

	private void StartPlayingSongs(long timeStarted, long currentTime)
	{
		foreach (MusicSource musicSource in this.musicSourceArray)
		{
			if (musicSource.volume != 0f)
			{
				musicSource.GTPlay();
			}
			musicSource.time = (float)(currentTime - timeStarted) / 1000f;
		}
	}

	private void StartPlayingSong(long timeStarted, long currentTime, AudioClip clipToPlay, MusicSource sourceToPlay)
	{
		this.musicSource = sourceToPlay;
		sourceToPlay.clip = clipToPlay;
		if (sourceToPlay.isActiveAndEnabled && sourceToPlay.volume != 0f)
		{
			sourceToPlay.GTPlay();
		}
		sourceToPlay.time = (float)(currentTime - timeStarted) / 1000f;
	}

	private void GenerateSongStartRandomTimes()
	{
		this.songStartTimes = new long[500];
		this.audioSourcesForPlaying = new int[500];
		this.audioClipsForPlaying = new int[500];
		this.songStartTimes[0] = this.minimumWait + (long)this.randomNumberGenerator.Next(this.randomInterval);
		for (int i = 1; i < this.songStartTimes.Length; i++)
		{
			this.songStartTimes[i] = this.songStartTimes[i - 1] + this.minimumWait + (long)this.randomNumberGenerator.Next(this.randomInterval);
		}
		if (this.usingMultipleSources)
		{
			for (int j = 0; j < this.audioSourcesForPlaying.Length; j++)
			{
				this.audioSourcesForPlaying[j] = this.randomNumberGenerator.Next(this.musicSourceArray.Length);
			}
		}
		if (this.usingMultipleSongs)
		{
			for (int k = 0; k < this.audioClipsForPlaying.Length; k++)
			{
				this.audioClipsForPlaying[k] = this.randomNumberGenerator.Next(this.songsArray.Length);
			}
		}
		if (this.usingMultipleSongs)
		{
			this.totalLoopTime = this.songStartTimes[this.songStartTimes.Length - 1] + (long)(this.songsArray[this.audioClipsForPlaying[this.audioClipsForPlaying.Length - 1]].length * 1000f);
			return;
		}
		if (this.musicSource.clip != null)
		{
			this.totalLoopTime = this.songStartTimes[this.songStartTimes.Length - 1] + (long)(this.musicSource.clip.length * 1000f);
		}
	}

	public void MuteAudio(GorillaPressableButton pressedButton)
	{
		MusicSource[] array;
		if (this.musicSource.mute)
		{
			PlayerPrefs.SetInt(this.locationName + "Muted", 0);
			PlayerPrefs.Save();
			this.musicSource.mute = false;
			array = this.musicSourceArray;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].mute = false;
			}
			pressedButton.isOn = false;
			pressedButton.UpdateColor();
			for (int j = 0; j < this.muteButtons.Length; j++)
			{
				if (this.muteButtons[j] != null)
				{
					this.muteButtons[j].isOn = false;
					this.muteButtons[j].UpdateColor();
				}
			}
			return;
		}
		PlayerPrefs.SetInt(this.locationName + "Muted", 1);
		PlayerPrefs.Save();
		this.musicSource.mute = true;
		array = this.musicSourceArray;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].mute = true;
		}
		pressedButton.isOn = true;
		pressedButton.UpdateColor();
		for (int k = 0; k < this.muteButtons.Length; k++)
		{
			if (this.muteButtons[k] != null)
			{
				this.muteButtons[k].isOn = true;
				this.muteButtons[k].UpdateColor();
			}
		}
	}

	protected void New_Start()
	{
		string text = this.New_Validate();
		if (text.Length > 0)
		{
			Debug.LogError(string.Concat(new string[]
			{
				"Disabling SynchedMusicController on \"",
				base.name,
				"\" due to invalid setup: ",
				text,
				" Path: ",
				base.transform.GetPathQ()
			}), this);
			base.enabled = false;
		}
		if (this.usingMultipleSources && this.musicSource == null)
		{
			this.musicSource = this.musicSourceArray[0];
		}
		this.totalLoopTime = 0L;
		bool flag = PlayerPrefs.GetInt(this.locationName + "Muted", 0) != 0;
		if (this.muteButton == null && this.muteButtons.Length >= 1 && this.muteButtons[0] != null)
		{
			this.muteButton = this.muteButtons[0];
		}
		if (this.musicSource != null)
		{
			this.musicSource.mute = flag;
			this.muteButton.isOn = this.musicSource.mute;
		}
		foreach (MusicSource musicSource in this.musicSourceArray)
		{
			musicSource.mute = flag;
			this.muteButton.isOn = musicSource.mute || this.muteButton.isOn;
		}
		for (int j = 0; j < this.muteButtons.Length; j++)
		{
			if (!(this.muteButtons[j] == null))
			{
				this.muteButtons[j].isOn = this.muteButton.isOn;
				this.muteButtons[j].UpdateColor();
			}
		}
		this.muteButton.UpdateColor();
		this.randomNumberGenerator = new Random(this.mySeed);
		this.New_GeneratePlaylistArrays();
		foreach (SynchedMusicController.SyncedSongInfo syncedSongInfo in this.syncedSongs)
		{
			if (syncedSongInfo.songLayers.Length > 1)
			{
				SynchedMusicController.SyncedSongLayerInfo[] songLayers = syncedSongInfo.songLayers;
				for (int k = 0; k < songLayers.Length; k++)
				{
					songLayers[k].audioClip.LoadAudioData();
				}
			}
		}
	}

	public void OnEnable()
	{
		this.lastPlayIndex = -1;
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	public void OnDisable()
	{
		this.StopAllAudioSources();
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	private void StopAllAudioSources()
	{
		if (this.musicSourceArray == null)
		{
			return;
		}
		for (int i = 0; i < this.musicSourceArray.Length; i++)
		{
			if (!(this.musicSourceArray[i] == null))
			{
				this.musicSourceArray[i].Stop();
			}
		}
	}

	private void New_Update()
	{
		if (!GorillaComputer.hasInstance)
		{
			return;
		}
		if (GorillaComputer.instance.startupMillis == 0L || this.totalLoopTime <= 0L || this.songStartTimes.Length == 0)
		{
			return;
		}
		long startupMillis = GorillaComputer.instance.startupMillis;
		if (startupMillis <= 0L)
		{
			return;
		}
		long num = startupMillis + (long)(Time.realtimeSinceStartup * 1000f);
		long num2 = ((this.totalLoopTime > 0L) ? (num % this.totalLoopTime) : 0L);
		bool flag = false;
		if (this.lastPlayIndex < 0)
		{
			flag = true;
			for (int i = 1; i < 256; i++)
			{
				if (this.songStartTimes[i] > num2)
				{
					this.lastPlayIndex = (i - 1) % 256;
					break;
				}
			}
			if (this.lastPlayIndex < 0)
			{
				this.lastPlayIndex = 255;
			}
		}
		int num3 = (this.lastPlayIndex + 1) % 256;
		if (this.songStartTimes[num3] < num2)
		{
			this.lastPlayIndex = num3;
			flag = true;
		}
		if (!flag)
		{
			return;
		}
		long num4 = this.songStartTimes[this.lastPlayIndex];
		SynchedMusicController.SyncedSongInfo syncedSongInfo = this.syncedSongs[this.audioClipsForPlaying[this.lastPlayIndex]];
		float length = syncedSongInfo.songLayers[0].audioClip.length;
		float num5 = (float)(num2 - num4) / 1000f;
		if (num5 < 0f || length < num5)
		{
			return;
		}
		for (int j = 0; j < syncedSongInfo.songLayers.Length; j++)
		{
			SynchedMusicController.SyncedSongLayerInfo syncedSongLayerInfo = syncedSongInfo.songLayers[j];
			if (syncedSongLayerInfo.audioSourcePickMode == SynchedMusicController.AudioSourcePickMode.All)
			{
				foreach (MusicSource musicSource in this.musicSourceArray)
				{
					musicSource.clip = syncedSongLayerInfo.audioClip;
					if (musicSource.volume > 0f)
					{
						musicSource.GTPlay();
					}
					musicSource.time = num5;
				}
			}
			else if (syncedSongLayerInfo.audioSourcePickMode == SynchedMusicController.AudioSourcePickMode.Shuffle)
			{
				MusicSource musicSource2 = this.musicSourceArray[this.audioSourcesForPlaying[this.lastPlayIndex]];
				musicSource2.clip = syncedSongLayerInfo.audioClip;
				if (musicSource2.volume > 0f)
				{
					musicSource2.GTPlay();
				}
				musicSource2.time = num5;
			}
			else if (syncedSongLayerInfo.audioSourcePickMode == SynchedMusicController.AudioSourcePickMode.Specific)
			{
				foreach (MusicSource musicSource3 in syncedSongLayerInfo.musicSources)
				{
					musicSource3.clip = syncedSongLayerInfo.audioClip;
					if (musicSource3.volume > 0f)
					{
						musicSource3.GTPlay();
					}
					musicSource3.time = num5;
				}
			}
		}
	}

	private string New_Validate()
	{
		if (this.syncedSongs == null)
		{
			return "syncedSongs array cannot be null.";
		}
		if (this.syncedSongs.Length == 0)
		{
			return "syncedSongs array cannot be empty.";
		}
		for (int i = 0; i < this.syncedSongs.Length; i++)
		{
			SynchedMusicController.SyncedSongInfo syncedSongInfo = this.syncedSongs[i];
			if (syncedSongInfo.songLayers == null)
			{
				return string.Format("Song {0}'s songLayers array is null.", i);
			}
			if (syncedSongInfo.songLayers.Length == 0)
			{
				return string.Format("Song {0}'s songLayers array is empty.", i);
			}
			for (int j = 0; j < syncedSongInfo.songLayers.Length; j++)
			{
				SynchedMusicController.SyncedSongLayerInfo syncedSongLayerInfo = syncedSongInfo.songLayers[j];
				if (syncedSongLayerInfo.audioClip == null)
				{
					return string.Format("Song {0}'s song layer {1} does not have an audio clip.", i, j);
				}
				if (syncedSongLayerInfo.audioSourcePickMode == SynchedMusicController.AudioSourcePickMode.Specific)
				{
					if (syncedSongLayerInfo.musicSources == null || syncedSongLayerInfo.musicSources.Length == 0)
					{
						return string.Format("Song {0}'s song layer {1} has audioSourcePickMode set to {2} ", i, j, syncedSongLayerInfo.audioSourcePickMode) + "but layer's audioSources array is empty or null.";
					}
				}
				else if (this.musicSourceArray == null || this.musicSourceArray.Length == 0)
				{
					return string.Format("{0} is null or empty, while Song {1}'s song layer {2} has ", "musicSourceArray", i, j) + string.Format("audioSourcePickMode set to {0}, which uses the ", syncedSongLayerInfo.audioSourcePickMode) + "component's musicSourceArray.";
				}
			}
		}
		return string.Empty;
	}

	private void New_GeneratePlaylistArrays()
	{
		if (this.syncedSongs == null || this.syncedSongs.Length == 0)
		{
			return;
		}
		this.songStartTimes = new long[256];
		this.songStartTimes[0] = this.minimumWait + (long)this.randomNumberGenerator.Next(this.randomInterval);
		for (int i = 1; i < this.songStartTimes.Length; i++)
		{
			this.songStartTimes[i] = this.songStartTimes[i - 1] + this.minimumWait + (long)this.randomNumberGenerator.Next(this.randomInterval);
		}
		this.audioSourcesForPlaying = new int[256];
		bool flag = false;
		SynchedMusicController.SyncedSongInfo[] array = this.syncedSongs;
		for (int j = 0; j < array.Length; j++)
		{
			SynchedMusicController.SyncedSongLayerInfo[] songLayers = array[j].songLayers;
			for (int k = 0; k < songLayers.Length; k++)
			{
				if (songLayers[k].audioSourcePickMode == SynchedMusicController.AudioSourcePickMode.Shuffle)
				{
					flag = true;
					break;
				}
			}
		}
		if (flag)
		{
			for (int l = 0; l < this.audioSourcesForPlaying.Length; l++)
			{
				this.audioSourcesForPlaying[l] = this.randomNumberGenerator.Next(this.musicSourceArray.Length);
			}
		}
		this.audioClipsForPlaying = new int[256];
		for (int m = 0; m < this.audioClipsForPlaying.Length; m++)
		{
			if (this.shufflePlaylist)
			{
				this.audioClipsForPlaying[m] = this.randomNumberGenerator.Next(this.syncedSongs.Length);
			}
			else
			{
				this.audioClipsForPlaying[m] = this.syncedSongs.Length - 1;
			}
		}
		SynchedMusicController.SyncedSongInfo[] array2 = this.syncedSongs;
		int[] array3 = this.audioClipsForPlaying;
		long num = (long)array2[array3[array3.Length - 1]].songLayers[0].audioClip.length * 1000L;
		long[] array4 = this.songStartTimes;
		long num2 = array4[array4.Length - 1];
		this.totalLoopTime = num + num2;
	}

	bool IBuildValidation.BuildValidationCheck()
	{
		if (this.audioSource != null && !this.audioSource.TryGetComponent<MusicSource>(out this.musicSource))
		{
			Debug.LogError("SynchedMusicController on " + base.gameObject.GetFullPath() + " is using audiosources without musicSource components. That's bad.");
			return false;
		}
		this.musicSourceArray = new MusicSource[this.audioSourceArray.Length];
		for (int i = 0; i < this.audioSourceArray.Length; i++)
		{
			if (!this.audioSourceArray[i].TryGetComponent<MusicSource>(out this.musicSourceArray[i]))
			{
				Debug.LogError("SynchedMusicController on " + base.gameObject.GetFullPath() + " is using audiosources without musicSource components. That's bad.");
				return false;
			}
		}
		for (int j = 0; j < this.syncedSongs.Length; j++)
		{
			for (int k = 0; k < this.syncedSongs[j].songLayers.Length; k++)
			{
				this.syncedSongs[j].songLayers[k].musicSources = new MusicSource[this.syncedSongs[j].songLayers[k].audioSources.Length];
				for (int l = 0; l < this.syncedSongs[j].songLayers[k].audioSources.Length; l++)
				{
					if (!this.syncedSongs[j].songLayers[k].audioSources[l].TryGetComponent<MusicSource>(out this.syncedSongs[j].songLayers[k].musicSources[l]))
					{
						Debug.LogError("SynchedMusicController on " + base.gameObject.GetFullPath() + " is using audiosources without musicSource components. That's bad.");
						return false;
					}
				}
			}
		}
		return true;
	}

	[SerializeField]
	private bool usingNewSyncedSongsCode;

	[SerializeField]
	private bool shufflePlaylist = true;

	[SerializeField]
	private SynchedMusicController.SyncedSongInfo[] syncedSongs;

	[Tooltip("This should be unique per sound post. Sound posts that share the same seed and the same song count will play songs a the same times.")]
	public int mySeed;

	private Random randomNumberGenerator = new Random();

	[Tooltip("In milliseconds.")]
	public long minimumWait = 900000L;

	[Tooltip("In milliseconds. A random value between 0 and this will be picked. The max wait time is randomInterval + minimumWait.")]
	public int randomInterval = 600000;

	[DebugReadout]
	public long[] songStartTimes;

	[DebugReadout]
	public int[] audioSourcesForPlaying;

	[DebugReadout]
	public int[] audioClipsForPlaying;

	public AudioSource audioSource;

	private MusicSource musicSource;

	public AudioSource[] audioSourceArray;

	private MusicSource[] musicSourceArray;

	public AudioClip[] songsArray;

	[DebugReadout]
	public int lastPlayIndex;

	[DebugReadout]
	public long currentTime;

	[DebugReadout]
	public long totalLoopTime;

	public GorillaPressableButton muteButton;

	public GorillaPressableButton[] muteButtons;

	public bool usingMultipleSongs;

	public bool usingMultipleSources;

	[DebugReadout]
	public bool isPlayingCurrently;

	[DebugReadout]
	public bool testPlay;

	public bool twoLayer;

	[Tooltip("Used to store the muted sound posts in player prefs.")]
	public string locationName;

	private const int kPlaylistLength = 256;

	[Serializable]
	public struct SyncedSongInfo
	{
		[Tooltip("A layer for a song. For no layers, just add a single entry.")]
		[RequiredListLength(1, null)]
		public SynchedMusicController.SyncedSongLayerInfo[] songLayers;
	}

	[Serializable]
	public struct SyncedSongLayerInfo
	{
		[Tooltip("The clip that will be played.")]
		public AudioClip audioClip;

		public SynchedMusicController.AudioSourcePickMode audioSourcePickMode;

		[Tooltip("The audio sources that should play the audio clip.")]
		public AudioSource[] audioSources;

		public MusicSource[] musicSources;
	}

	public enum AudioSourcePickMode
	{
		All,
		Shuffle,
		Specific
	}
}
