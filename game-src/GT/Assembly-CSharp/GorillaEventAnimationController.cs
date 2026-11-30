using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Animation))]
public class GorillaEventAnimationController : MonoBehaviour
{
	private void Awake()
	{
		this.totalTime = 0f;
		this.bakedAnimationData = new Dictionary<AnimationClip, Dictionary<GorillaEventAnimation, List<GorillaEventAnimationController.ControlledAnimationKeyframeData>>>();
		for (int i = 0; i < this.bakedAnimKeyframeData.Count; i++)
		{
			AnimationClip clip = this.bakedAnimKeyframeData[i].clip;
			this.bakedAnimationData.Add(clip, new Dictionary<GorillaEventAnimation, List<GorillaEventAnimationController.ControlledAnimationKeyframeData>>());
			for (int j = 0; j < this.bakedAnimKeyframeData[i].gEAKeyframeData.Count; j++)
			{
				this.bakedAnimationData[clip].Add(this.bakedAnimKeyframeData[i].gEAKeyframeData[j].gEA, this.bakedAnimKeyframeData[i].gEAKeyframeData[j].keyframeData);
			}
			this.totalTime += clip.length;
		}
	}

	private void Update()
	{
		AnimationState animationState = null;
		foreach (object obj in this.controllingAnimation)
		{
			AnimationState animationState2 = (AnimationState)obj;
			if (animationState2.weight == 1f)
			{
				animationState = animationState2;
				this.currentClip = animationState2.clip;
				break;
			}
		}
		if (!this.playAnimation)
		{
			if (this.controllingAnimation.isPlaying)
			{
				this.controllingAnimation.Stop();
			}
			return;
		}
		if (!this.controllingAnimation.enabled)
		{
			this.controllingAnimation.enabled = true;
		}
		if (this.lateStart > 0f || (this.currentClip != this.clips[this.animationClipIndex].clip && !this.controllingAnimation.isPlaying))
		{
			this.currentClip = this.clips[this.animationClipIndex].clip;
			this.currentClip.legacy = true;
			this.currentClip.wrapMode = WrapMode.Once;
			if (this.autoIncrementClipOnLateStart)
			{
				while (this.lateStart > 0f && this.currentClip.length < this.lateStart && this.animationClipIndex < this.clips.Count - 1)
				{
					this.lateStart -= this.currentClip.length;
					List<GorillaEventAnimationController.GTAnimationClip> list = this.clips;
					int num = this.animationClipIndex + 1;
					this.animationClipIndex = num;
					this.currentClip = list[num].clip;
					this.currentClip.legacy = true;
					this.currentClip.wrapMode = WrapMode.Once;
				}
			}
			this.controllingAnimation.Play(this.currentClip.name);
			animationState = this.controllingAnimation[this.currentClip.name];
			animationState.time = Math.Min(this.lateStart, this.currentClip.length);
			this.lateStart = 0f;
		}
		if (animationState == null)
		{
			switch (this.clips[this.animationClipIndex].onFinalFrame)
			{
			case GorillaEventAnimationController.GTAnimationClip.OnFinalFrame.Stop:
				this.playAnimation = false;
				return;
			case GorillaEventAnimationController.GTAnimationClip.OnFinalFrame.Repeat:
				this.controllingAnimation.Play(this.currentClip.name);
				animationState = this.controllingAnimation[this.currentClip.name];
				animationState.time = 0f;
				break;
			case GorillaEventAnimationController.GTAnimationClip.OnFinalFrame.NextClip:
				if (this.animationClipIndex < this.clips.Count - 1)
				{
					List<GorillaEventAnimationController.GTAnimationClip> list2 = this.clips;
					int num = this.animationClipIndex + 1;
					this.animationClipIndex = num;
					this.currentClip = list2[num].clip;
					this.currentClip.legacy = true;
					this.currentClip.wrapMode = WrapMode.Once;
				}
				this.controllingAnimation.Play(this.currentClip.name);
				animationState = this.controllingAnimation[this.currentClip.name];
				animationState.time = 0f;
				break;
			}
		}
		float time = animationState.time;
		if (!this.bakedAnimationData.ContainsKey(this.currentClip))
		{
			return;
		}
		foreach (KeyValuePair<GorillaEventAnimation, List<GorillaEventAnimationController.ControlledAnimationKeyframeData>> keyValuePair in this.bakedAnimationData[this.currentClip])
		{
			GorillaEventAnimation key = keyValuePair.Key;
			List<GorillaEventAnimationController.ControlledAnimationKeyframeData> value = keyValuePair.Value;
			int i = 0;
			while (i < value.Count)
			{
				if (value.Count < 2 || i == value.Count - 1 || time < value[i].startTime || time < value[i + 1].startTime)
				{
					bool flag = false;
					int num2 = value[i].animationClipIndex;
					float num3 = time - value[i].startTime + value[i].startOffset;
					if (key.enabled != value[i].animEnabled)
					{
						key.enabled = value[i].animEnabled;
						flag = value[i].animEnabled;
					}
					if (value[i].animEnabled && (key._clipIndex != value[i].animationClipIndex || !key._animation.IsPlaying(key.clips[num2].name)))
					{
						flag = true;
					}
					if (flag)
					{
						key.PlayClipByIndex(value[i].animationClipIndex, num3);
						break;
					}
					break;
				}
				else
				{
					i++;
				}
			}
		}
		if (this.animationTime < this.totalTime)
		{
			this.animationTime += Time.deltaTime;
		}
	}

	public void StartPlaying(float secondsPast)
	{
		this.lateStart = secondsPast;
		this.animationTime = secondsPast;
		this.animationClipIndex = 0;
		this.playAnimation = true;
	}

	public void StartPlaying()
	{
		this.StartPlaying(0f);
	}

	public void SetAnimationClip(int clip)
	{
		this.animationClipIndex = clip;
	}

	public void StartPlayingClip(float secondsPast)
	{
		this.lateStart = secondsPast;
		this.animationTime = secondsPast;
		this.playAnimation = true;
	}

	public void StartPlayingClip()
	{
		this.StartPlayingClip(0f);
	}

	private void OnEnable()
	{
		if (this.suspended <= 0f)
		{
			return;
		}
		this.lateStart = this.animationTime + (Time.time - this.suspended);
		this.animationClipIndex = 0;
		this.playAnimation = true;
		this.suspended = 0f;
	}

	private void OnDisable()
	{
		if (!this.playAnimation)
		{
			return;
		}
		if (this.enableSuspensionHandling)
		{
			this.suspended = Time.time;
		}
		this.playAnimation = false;
		if (this.controllingAnimation.isPlaying)
		{
			this.controllingAnimation.Stop();
		}
	}

	public bool BuildValidationCheck()
	{
		bool flag = true;
		for (int i = 0; i < this.clips.Count; i++)
		{
			if (this.clips[i].clip == null)
			{
				Debug.LogError(string.Format("Clip on {0} at index {1} is null.", base.name, i));
				flag = false;
			}
			else if (this.clips[i].clip.wrapMode != WrapMode.Once)
			{
				Debug.LogError("Clip " + this.clips[i].clip.name + "'s Wrap Mode is not set to 'Once'. This will likely break the animation flow.");
				flag = false;
			}
		}
		return flag;
	}

	public Animation controllingAnimation;

	private bool playAnimation;

	private float lateStart;

	private float animationTime;

	private int animationClipIndex;

	public List<GorillaEventAnimationController.GTAnimationClip> clips;

	private AnimationClip currentClip;

	private float totalTime;

	private Dictionary<AnimationClip, Dictionary<GorillaEventAnimation, List<GorillaEventAnimationController.ControlledAnimationKeyframeData>>> bakedAnimationData;

	[SerializeField]
	[HideInInspector]
	private List<GorillaEventAnimationController.AnimToGEAKeyframeData> bakedAnimKeyframeData;

	[SerializeField]
	private bool enableSuspensionHandling = true;

	[SerializeField]
	private bool autoIncrementClipOnLateStart = true;

	private float suspended;

	[Serializable]
	public struct GTAnimationClip
	{
		public AnimationClip clip;

		public GorillaEventAnimationController.GTAnimationClip.OnFinalFrame onFinalFrame;

		public enum OnFinalFrame
		{
			Stop,
			Repeat,
			NextClip
		}
	}

	[Serializable]
	public struct AnimToGEAKeyframeData
	{
		public AnimationClip clip;

		public List<GorillaEventAnimationController.GEAKeyframeData> gEAKeyframeData;
	}

	[Serializable]
	public struct GEAKeyframeData
	{
		public GorillaEventAnimation gEA;

		public List<GorillaEventAnimationController.ControlledAnimationKeyframeData> keyframeData;
	}

	[Serializable]
	public struct ControlledAnimationKeyframeData
	{
		public ControlledAnimationKeyframeData(int _index, float _time, float _startOffset, bool _animEnabled)
		{
			this.animationClipIndex = _index;
			this.startTime = _time;
			this.startOffset = _startOffset;
			this.animEnabled = _animEnabled;
		}

		public int animationClipIndex;

		public float startTime;

		public float startOffset;

		public bool animEnabled;
	}
}
