using System;
using GorillaNetworking;
using UnityEngine;
using UnityEngine.Playables;

public class SyncedTimelineStarter : MonoBehaviour, IGorillaSliceableSimple
{
	private bool HasAnchor
	{
		get
		{
			return this._anchorServerTime != DateTime.MinValue;
		}
	}

	private bool IsLooping
	{
		get
		{
			return this._director.extrapolationMode == DirectorWrapMode.Loop;
		}
	}

	public void PlayFromLateSeconds(float lateSeconds)
	{
		if (lateSeconds < 0f)
		{
			return;
		}
		DateTime dateTime;
		if (!SyncedTimelineStarter.TryGetServerNow(out dateTime))
		{
			this.SeekAndPlay((double)lateSeconds);
			return;
		}
		this._anchorServerTime = dateTime - TimeSpan.FromSeconds((double)lateSeconds);
		this.SeekToAnchor(dateTime);
	}

	public void PlayNow()
	{
		this.PlayFromLateSeconds(0f);
	}

	public void StopTimeline()
	{
		this._anchorServerTime = DateTime.MinValue;
		if (this._director != null)
		{
			this._director.Stop();
		}
	}

	private void OnEnable()
	{
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
		DateTime dateTime;
		if (this.HasAnchor && SyncedTimelineStarter.TryGetServerNow(out dateTime))
		{
			this.SeekToAnchor(dateTime);
		}
	}

	private void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
	}

	void IGorillaSliceableSimple.SliceUpdate()
	{
		if (this._resyncThreshold <= 0f || !this.HasAnchor || this._director == null || this._director.state != PlayState.Playing)
		{
			return;
		}
		DateTime dateTime;
		if (!SyncedTimelineStarter.TryGetServerNow(out dateTime))
		{
			return;
		}
		double num = this.ExpectedTime(dateTime);
		if (num < 0.0)
		{
			return;
		}
		double num2 = Math.Abs(this._director.time - num);
		if (this.IsLooping && this._director.duration > 0.0)
		{
			num2 = Math.Min(num2, this._director.duration - num2);
		}
		if (num2 > (double)this._resyncThreshold)
		{
			this._director.time = num;
			this._director.Evaluate();
		}
	}

	private void SeekToAnchor(DateTime now)
	{
		double totalSeconds = (now - this._anchorServerTime).TotalSeconds;
		this.SeekAndPlay(totalSeconds);
	}

	private void SeekAndPlay(double elapsed)
	{
		if (this._director == null || this._director.playableAsset == null)
		{
			Debug.LogError("SyncedTimelineStarter :: " + base.name + " :: no PlayableDirector or Timeline asset assigned.", this);
			return;
		}
		double duration = this._director.duration;
		if (!this.IsLooping && elapsed >= duration)
		{
			if (this._holdEndStateWhenLate)
			{
				if (this._director.state != PlayState.Playing)
				{
					this._director.Play();
				}
				this._director.time = duration;
				this._director.Evaluate();
				this._director.Pause();
			}
			this._anchorServerTime = DateTime.MinValue;
			return;
		}
		if (this._director.state != PlayState.Playing)
		{
			this._director.Play();
		}
		this._director.time = ((this.IsLooping && duration > 0.0) ? (elapsed % duration) : elapsed);
		this._director.Evaluate();
	}

	private double ExpectedTime(DateTime now)
	{
		double totalSeconds = (now - this._anchorServerTime).TotalSeconds;
		double duration = this._director.duration;
		if (this.IsLooping && duration > 0.0)
		{
			return totalSeconds % duration;
		}
		if (totalSeconds > duration)
		{
			return -1.0;
		}
		return totalSeconds;
	}

	private static bool TryGetServerNow(out DateTime now)
	{
		now = default(DateTime);
		if (GorillaComputer.instance == null)
		{
			return false;
		}
		now = GorillaComputer.instance.GetServerTime();
		return now.Year >= 2000;
	}

	[SerializeField]
	private PlayableDirector _director;

	[Tooltip("If the Timeline drifts further than this (seconds) from where server time says it should be, snap it back. Drift mainly comes from frame hitches longer than Time.maximumDeltaTime. 0 disables correction.")]
	[SerializeField]
	[Min(0f)]
	private float _resyncThreshold = 0.5f;

	[Tooltip("Non-looping Timeline started after it already ended: evaluate the final frame so late joiners see the end state (e.g. a door that is already open). If false, nothing happens.")]
	[SerializeField]
	private bool _holdEndStateWhenLate = true;

	private DateTime _anchorServerTime = DateTime.MinValue;
}
