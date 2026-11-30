using System;
using UnityEngine;

public class GorillaEventAnimation : MonoBehaviour
{
	private void Awake()
	{
		if (this._animation == null)
		{
			this._animation = base.GetComponentInChildren<Animation>();
		}
		this._animation.playAutomatically = false;
		for (int i = 0; i < this.clips.Length; i++)
		{
			this.clips[i].legacy = true;
		}
	}

	private void OnDisable()
	{
		this._animation.enabled = false;
	}

	public void PlayClipByIndex(int index, float startTime)
	{
		if (index < 0 || index >= this.clips.Length)
		{
			return;
		}
		if (!this._animation.enabled)
		{
			this._animation.enabled = true;
		}
		AnimationClip animationClip = this.clips[index];
		if (this._animation.GetClip(animationClip.name) == null)
		{
			this._animation.AddClip(animationClip, animationClip.name);
		}
		this._animation.Play(animationClip.name);
		this._animation[animationClip.name].time = startTime;
		this._clipIndex = index;
	}

	public Animation _animation;

	public float offsetTime;

	public int animationClipIndex;

	public AnimationClip[] clips;

	[NonSerialized]
	public int _clipIndex;
}
