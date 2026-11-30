using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicSource : MonoBehaviour
{
	public float volume
	{
		get
		{
			return this.audioSource.volume;
		}
		set
		{
			this.audioSource.volume = value;
		}
	}

	public bool mute
	{
		get
		{
			return this.audioSource.mute;
		}
		set
		{
			this.audioSource.mute = value;
		}
	}

	public AudioClip clip
	{
		get
		{
			return this.audioSource.clip;
		}
		set
		{
			this.audioSource.clip = value;
		}
	}

	public float time
	{
		get
		{
			return this.audioSource.time;
		}
		set
		{
			this.audioSource.time = value;
		}
	}

	public float DefaultVolume
	{
		get
		{
			return this.defaultVolume;
		}
	}

	public bool VolumeOverridden
	{
		get
		{
			return this.volumeOverride != null;
		}
	}

	public bool isPlaying
	{
		get
		{
			return this.audioSource.isPlaying;
		}
	}

	private void Awake()
	{
		if (this.audioSource == null)
		{
			this.audioSource = base.GetComponent<AudioSource>();
		}
		if (this.setDefaultVolumeFromAudioSourceOnAwake)
		{
			this.defaultVolume = this.audioSource.volume;
		}
		this.audioSource.volume = (this.defaultVolume = Mathf.Max(0.05f, this.defaultVolume));
	}

	private void OnEnable()
	{
		if (MusicManager.Instance != null)
		{
			MusicManager.Instance.RegisterMusicSource(this);
		}
	}

	private void OnDisable()
	{
		if (MusicManager.Instance != null)
		{
			MusicManager.Instance.UnregisterMusicSource(this);
		}
	}

	public void SetVolumeOverride(float volume)
	{
		this.volumeOverride = new float?(volume);
		this.audioSource.volume = this.volumeOverride.Value;
	}

	public void UnsetVolumeOverride()
	{
		this.volumeOverride = null;
		this.audioSource.volume = this.defaultVolume;
	}

	internal void Lock(bool v)
	{
		if (v)
		{
			this.audioSource.Stop();
		}
		this.locked = v;
	}

	internal void Stop()
	{
		this.audioSource.Stop();
	}

	internal void PlayOneShot(AudioClip clip)
	{
		if (this.locked || this.audioSource.volume <= 0f)
		{
			return;
		}
		this.audioSource.PlayOneShot(clip, 1f / this.audioSource.volume);
	}

	internal void GTPlay()
	{
		if (this.locked)
		{
			return;
		}
		this.audioSource.GTPlay();
	}

	[SerializeField]
	private float defaultVolume = 1f;

	[SerializeField]
	private bool setDefaultVolumeFromAudioSourceOnAwake = true;

	private AudioSource audioSource;

	private float? volumeOverride;

	private bool locked;
}
