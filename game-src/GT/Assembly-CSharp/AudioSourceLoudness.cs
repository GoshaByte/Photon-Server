using System;
using UnityEngine;

public class AudioSourceLoudness : MonoBehaviour, ISpeakerLoudness
{
	public bool IsSpeaking
	{
		get
		{
			return this.audioSource != null && this.audioSource.isPlaying;
		}
	}

	public float Loudness
	{
		get
		{
			return this.loudness;
		}
	}

	public bool IsMicEnabled
	{
		get
		{
			return true;
		}
	}

	private void Awake()
	{
		if (this.audioSource == null)
		{
			this.audioSource = base.GetComponent<AudioSource>();
		}
		this.sampleBuffer = new float[Mathf.Max(1, this.sampleWindow)];
	}

	private void Update()
	{
		if (this.audioSource == null || !this.audioSource.isPlaying)
		{
			this.loudness = 0f;
			return;
		}
		this.audioSource.GetOutputData(this.sampleBuffer, 0);
		float num = 0f;
		for (int i = 0; i < this.sampleBuffer.Length; i++)
		{
			num += Mathf.Abs(this.sampleBuffer[i]);
		}
		this.loudness = num / (float)this.sampleBuffer.Length;
	}

	[SerializeField]
	private AudioSource audioSource;

	[Tooltip("Number of output samples averaged per frame to compute loudness.")]
	[SerializeField]
	private int sampleWindow = 256;

	private float loudness;

	private float[] sampleBuffer;
}
