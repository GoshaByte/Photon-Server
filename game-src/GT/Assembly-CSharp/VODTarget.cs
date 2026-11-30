using System;
using GorillaNetworking;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Environment/VOD Target")]
public class VODTarget : ObservableBehavior, IBuildValidation
{
	public VODTarget.VODTargetAudioSettings AudioSettings
	{
		get
		{
			return this.audioSettings;
		}
	}

	public Renderer Renderer
	{
		get
		{
			return this.targetRenderer;
		}
	}

	public Material StandbyOverride
	{
		get
		{
			return this.standbyOverride;
		}
	}

	public VODPlayer.VODStream.VODStreamChannel[] Channel
	{
		get
		{
			if (this.channel.Length != 0)
			{
				return this.channel;
			}
			return new VODPlayer.VODStream.VODStreamChannel[1];
		}
	}

	public bool Unmutable
	{
		get
		{
			return this.unmutable;
		}
	}

	public void SetNext(VODPlayer.VODNextStreamData data)
	{
		this.upNextData = data;
		UnityEvent onFree = this.OnFree;
		if (onFree == null)
		{
			return;
		}
		onFree.Invoke();
	}

	public void ClearNext()
	{
		this.upNextData = default(VODPlayer.VODNextStreamData);
		UnityEvent onBusy = this.OnBusy;
		if (onBusy == null)
		{
			return;
		}
		onBusy.Invoke();
	}

	public bool VerifyChannel(VODPlayer.VODStream.VODStreamChannel ch)
	{
		if (this.channel.Length == 0 && ch == VODPlayer.VODStream.VODStreamChannel.DEFAULT)
		{
			return true;
		}
		for (int i = 0; i < this.channel.Length; i++)
		{
			if (this.channel[i] == ch)
			{
				return true;
			}
		}
		return false;
	}

	protected override void OnLostObservable()
	{
		if (!this.staticScreen.activeInHierarchy && VODTarget.AlertDisabled != null)
		{
			VODTarget.AlertDisabled(this);
		}
	}

	protected override void OnBecameObservable()
	{
		if (!this.staticScreen.activeInHierarchy && VODTarget.AlertEnabled != null)
		{
			VODTarget.AlertEnabled(this);
		}
		if (this.replayOnObservable && !this.staticScreen.activeInHierarchy && VODTarget.RequestReplay != null)
		{
			VODTarget.RequestReplay(this);
		}
	}

	bool IBuildValidation.BuildValidationCheck()
	{
		if (this.targetRenderer == null)
		{
			Debug.LogError("VODTarget " + base.name + " must set a Target Renderer");
			return false;
		}
		return true;
	}

	private void Start()
	{
		this.targetRenderer.material = ((this.standbyOverride == null) ? VODPlayer.StandbyMaterial : this.standbyOverride);
	}

	protected override void UnityOnEnable()
	{
		VODPlayer.OnCrash = (Action)Delegate.Combine(VODPlayer.OnCrash, new Action(this.VODPlayer_OnCrash));
		if (VODPlayer.state == VODPlayer.State.CRASHED)
		{
			this.staticScreen.SetActive(true);
		}
	}

	protected override void UnityOnDisable()
	{
		VODPlayer.OnCrash = (Action)Delegate.Remove(VODPlayer.OnCrash, new Action(this.VODPlayer_OnCrash));
	}

	private void OnDestroy()
	{
		VODPlayer.OnCrash = (Action)Delegate.Remove(VODPlayer.OnCrash, new Action(this.VODPlayer_OnCrash));
	}

	private void VODPlayer_OnCrash()
	{
		this.staticScreen.SetActive(true);
	}

	protected override void ObservableSliceUpdate()
	{
		if (this.upNext != null)
		{
			if (this.upNextData.Title.IsNullOrEmpty())
			{
				if (this.upNext.text.Length > 0)
				{
					this.upNext.text = string.Empty;
				}
				return;
			}
			if (GorillaComputer.instance == null)
			{
				return;
			}
			TimeSpan timeSpan = this.upNextData.StartTime - GorillaComputer.instance.GetServerTime();
			this.upNext.text = string.Format("next: {0} - {1:00}:{2:00}", this.upNextData.Title, timeSpan.Minutes, timeSpan.Seconds);
		}
	}

	public void ShowStatic(bool on)
	{
		this.staticScreen.SetActive(on);
		if (on)
		{
			if (this.observable && VODTarget.AlertDisabled != null)
			{
				VODTarget.AlertDisabled(this);
				return;
			}
		}
		else if (this.observable && VODTarget.AlertEnabled != null)
		{
			VODTarget.AlertEnabled(this);
		}
	}

	public void Replay(bool playOverStatic)
	{
		if (!this.observable)
		{
			return;
		}
		if (!playOverStatic && this.staticScreen.activeInHierarchy)
		{
			return;
		}
		if (VODTarget.RequestReplay != null)
		{
			VODTarget.RequestReplay(this);
		}
	}

	[SerializeField]
	private Renderer targetRenderer;

	[SerializeField]
	private Material standbyOverride;

	[SerializeField]
	private VODTarget.VODTargetAudioSettings audioSettings;

	[SerializeField]
	private TMP_Text upNext;

	[SerializeField]
	private VODPlayer.VODStream.VODStreamChannel[] channel;

	[SerializeField]
	private GameObject staticScreen;

	[SerializeField]
	private bool unmutable;

	[SerializeField]
	private bool replayOnObservable;

	[SerializeField]
	private UnityEvent OnBusy;

	[SerializeField]
	private UnityEvent OnFree;

	public static Action<VODTarget> AlertEnabled;

	public static Action<VODTarget> AlertDisabled;

	public static Action<VODTarget> RequestReplay;

	private VODPlayer.VODNextStreamData upNextData;

	[Serializable]
	public class VODTargetAudioSettings
	{
		[Range(0f, 1f)]
		public float volume;

		[Range(0f, 5f)]
		public float dopplerLevel = 1f;

		[Range(0f, 360f)]
		public float spread;

		public AudioRolloffMode rolloffMode;

		public float minDistance = 0.5f;

		public float maxDistance = 5f;
	}
}
