using System;
using System.Collections.Generic;
using UnityEngine;

public class MultiSourceLoudness : MonoBehaviour, ISpeakerLoudness
{
	public bool IsSpeaking { get; private set; }

	public float Loudness { get; private set; }

	public bool IsMicEnabled { get; private set; }

	private void Awake()
	{
		this.RebuildSources();
	}

	public void RebuildSources()
	{
		this.sources.Clear();
		for (int i = 0; i < this.sourceBehaviours.Count; i++)
		{
			ISpeakerLoudness speakerLoudness = this.sourceBehaviours[i] as ISpeakerLoudness;
			if (speakerLoudness != null && speakerLoudness != this)
			{
				this.sources.Add(speakerLoudness);
			}
		}
	}

	public void AddSource(ISpeakerLoudness source)
	{
		if (source != null && source != this && !this.sources.Contains(source))
		{
			this.sources.Add(source);
		}
	}

	public void RemoveSource(ISpeakerLoudness source)
	{
		this.sources.Remove(source);
	}

	private void Update()
	{
		bool flag = false;
		bool flag2 = false;
		float num = 0f;
		for (int i = 0; i < this.sources.Count; i++)
		{
			ISpeakerLoudness speakerLoudness = this.sources[i];
			flag2 |= speakerLoudness.IsMicEnabled;
			if (speakerLoudness.IsSpeaking)
			{
				flag = true;
				if (speakerLoudness.Loudness > num)
				{
					num = speakerLoudness.Loudness;
				}
			}
		}
		this.IsSpeaking = flag;
		this.IsMicEnabled = flag2;
		this.Loudness = (flag ? (num * this.loudnessMultiplier) : 0f);
	}

	[Tooltip("Sources to combine. Each must be a component implementing ISpeakerLoudness (e.g. AudioSourceLoudness or GorillaSpeakerLoudness).")]
	[SerializeField]
	private List<MonoBehaviour> sourceBehaviours = new List<MonoBehaviour>();

	[Tooltip("Scales the combined loudness before it is reported. Use to tune the result onto the scale GorillaMouthFlap's volume thresholds expect.")]
	[SerializeField]
	private float loudnessMultiplier = 1f;

	private readonly List<ISpeakerLoudness> sources = new List<ISpeakerLoudness>();
}
